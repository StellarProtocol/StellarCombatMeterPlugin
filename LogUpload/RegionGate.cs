using System;
using Stellar.Abstractions.Domain;

namespace Stellar.CombatMeter.LogUpload;

/// <summary>
/// Which game regions may POST to the log server / site. The worker's <c>parseRegion</c> allowlist accepts
/// exactly <c>sea</c> and <c>jp</c> and 400s everything else, so the plugin withholds every other region up front.
///
/// <para>An ALLOWLIST, never "not Unknown": the framework is moving region detection to the game's runtime
/// identity, so <see cref="GameRegion"/> grows Global/Cn/Tw values this build cannot name. A "!= Unknown" gate
/// would wave a Global client through — which is how Global-client logs reached the SEA server tagged
/// <c>sea</c> (KB Plugin-HTTP-Region-and-VPN.md). Compare against Sea/Jp only, so an unknown future enum value
/// fails safe without a package bump.</para>
///
/// Pure + static so both rules pin headless (<c>RegionGateTests</c>).
/// </summary>
internal static class RegionGate
{
    /// <summary>True only for the regions the log server accepts (Sea, Jp).</summary>
    internal static bool IsUploadable(GameRegion region) => region is GameRegion.Sea or GameRegion.Jp;

    /// <summary>Same rule for a stored wire code (a retained re-upload payload's <c>region</c>): <c>sea</c> or
    /// <c>jp</c>, case-insensitive. A payload captured as <c>unknown</c> (or a future <c>global</c>/<c>cn</c>/<c>tw</c>)
    /// is refused locally instead of being sent for a guaranteed 400.</summary>
    internal static bool IsUploadableCode(string? code)
        => string.Equals(code, "sea", StringComparison.OrdinalIgnoreCase)
        || string.Equals(code, "jp", StringComparison.OrdinalIgnoreCase);
}
