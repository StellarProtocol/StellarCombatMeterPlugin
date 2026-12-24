using Stellar.Abstractions.Services;
using Stellar.CombatMeter.LogUpload;

namespace Stellar.CombatMeter;

public sealed partial class Plugin
{
    // Latched once on the main thread (scene change), read from upload threads. The game's channel never changes in a session.
    private volatile int _publishChannel = GameServer.Unset;
    private bool _warnedUnknownRegion;

    /// <summary>The region every upload is filed under: the game's own server, never the framework's region setting.</summary>
    private string UploadRegion => GameServer.RegionOf(_publishChannel) ?? "unknown";

    /// <summary>Main thread, on each scene change; a no-op once known.</summary>
    private void LatchGameServer(string? _)
    {
        if (_publishChannel != GameServer.Unset) return;
        _publishChannel = GameServer.ReadChannel(StellarInterop.FindType);
        if (_publishChannel != GameServer.Unset)
            _services.Log.Info($"[CombatMeter.SP1] game server: publishChannel={_publishChannel} uploadRegion={UploadRegion}");
    }

    /// <summary>
    /// Withholds uploads unless the game itself says it is on a supported server (owner 2026-12-25: SEA and Japan/Korea
    /// only for now). The run is kept on disk either way. Tells the player once per session.
    /// </summary>
    private bool RegionKnownOrWarn()
    {
        if (GameServer.RegionOf(_publishChannel) is not null) return true;
        if (_warnedUnknownRegion) return false;
        _warnedUnknownRegion = true;
        _services.Log.Warning($"[CombatMeter.SP1] uploads withheld: game server not supported (publishChannel={_publishChannel}; 0 = could not be read)");
        RaiseContentKindsNotice("upload.serverUnsupported", ok: false);
        return false;
    }
}
