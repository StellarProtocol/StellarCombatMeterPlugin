using Stellar.Abstractions.Domain;

namespace Stellar.CombatMeter;

public sealed partial class Plugin
{
    private bool _warnedUnknownRegion;

    /// <summary>
    /// Withholds uploads unless the game itself says it is on a supported server (framework 2.42.0
    /// <c>IGameEnvironment.PublishChannel</c>; owner 2026-12-25: SEA and Japan/Korea only for now). The run is kept on
    /// disk either way. Tells the player once per session; the notice is drained on the main thread.
    /// </summary>
    private bool RegionKnownOrWarn()
    {
        var env = _services.GameEnvironment;
        if (env.Region != GameRegion.Unknown) return true;
        if (_warnedUnknownRegion) return false;
        _warnedUnknownRegion = true;
        _services.Log.Warning($"[CombatMeter.SP1] uploads withheld: game server not supported (publishChannel={env.PublishChannel?.ToString() ?? "unreadable"})");
        RaiseContentKindsNotice("upload.serverUnsupported", ok: false);
        return false;
    }
}
