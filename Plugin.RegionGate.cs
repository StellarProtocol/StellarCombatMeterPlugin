using System.Collections.Generic;
using Stellar.CombatMeter.LogUpload;

namespace Stellar.CombatMeter;

// Region gate for everything that POSTs to the log server / site (summary, chunks, positions, portraits,
// master score, manual + re-upload). Split out of Plugin.LogUpload.cs, which sits over the file-size cap.
// The rule itself (Sea/Jp allowlist) is the pure RegionGate; this partial owns the per-session state.
public sealed partial class Plugin
{
    private bool _warnedUnsupportedRegion;
    private bool _warnedDiscordRegion;

    /// <summary>Discord webhook gate (user decision 2026-12-25): on a client the log server doesn't accept, the
    /// Uploads tab (which holds the webhook settings) is replaced by the region notice, so a webhook saved earlier
    /// must not keep posting where the player can no longer see or change it. Nothing is posted; the saved URL is
    /// kept, so a Sea/Jp client posts again. Warns once per session.</summary>
    private bool DiscordRegionAllowedOrWarn()
    {
        if (CurrentRegionUploadable) return true;
        if (!_warnedDiscordRegion)
        {
            _warnedDiscordRegion = true;
            _services.Log.Warning($"[CombatMeter.SP1] Game region '{_services.GameEnvironment.RegionCode}' is not supported by StellarLogs — Discord webhook posts withheld.");
        }
        return false;
    }

    // Archives whose hand push was refused THIS session because the region was unsupported — the current
    // client's, or the region baked into the retained payload. Read by RefreshUploadBlock (~10 Hz) so the
    // row reads "Not uploaded · <region>" instead of offering a pill that can never work. Main thread only
    // (UploadHistoryEntry + the history rebuild); deliberately not persisted — the persisted Skipped phase
    // keeps the row eligible for a push from a client whose region IS supported.
    private readonly HashSet<EncounterHistoryEntry> _regionRefused = new();

    /// <summary>Whether the CURRENT client's region may upload. Cheap: the framework latches the region.</summary>
    private bool CurrentRegionUploadable => RegionGate.IsUploadable(_services.GameEnvironment.Region);

    /// <summary>Spec §2: withhold every upload unless the client's region is one the log server accepts
    /// (Sea/Jp). Warns once per session. (The old hint to set <c>environment.region</c> is gone: that config
    /// key is being removed from the framework, and following it on a Global client tagged Global logs
    /// <c>sea</c>.)</summary>
    private bool RegionUploadableOrWarn()
    {
        if (CurrentRegionUploadable) return true;
        if (!_warnedUnsupportedRegion)
        {
            _warnedUnsupportedRegion = true;
            _services.Log.Warning($"[CombatMeter.SP1] Game region '{_services.GameEnvironment.RegionCode}' is not supported by the log server — uploads withheld.");
        }
        return false;
    }

    /// <summary>Refuses a hand push (manual / Upload all / re-upload) on region grounds: nothing is sent.
    /// Phase becomes <see cref="UploadPhase.Skipped"/> — the existing "withheld, retry can't help" phase, never
    /// the misleading retryable Failed — except that a Done row keeps its Done + link. <paramref name="storedRegion"/>
    /// is the retained payload's region when THAT is what failed the gate, else null (the current client's).</summary>
    private void RefuseUploadForRegion(EncounterHistoryEntry entry, string? storedRegion)
    {
        if (UploadStateFor(entry) != UploadPhase.Done)
        {
            _uploadStatus.Set(entry, UploadPhase.Skipped);
            MarkUploadStateDirty(entry);
        }
        _regionRefused.Add(entry);
        _services.Log.Warning(storedRegion is null
            ? $"[CombatMeter.SP1] Upload refused: game region '{_services.GameEnvironment.RegionCode}' is not supported by the log server (levelUuid={entry.LevelUuid})."
            : $"[CombatMeter.SP1] Re-upload refused: run was recorded with region '{storedRegion}', which the log server does not accept (levelUuid={entry.LevelUuid}).");
    }
}
