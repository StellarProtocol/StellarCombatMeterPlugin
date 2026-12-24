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

    /// <summary>Catalog key of the player-facing name for a region wire code (<c>IGameEnvironment.RegionCode</c>), shown
    /// in the "uploads aren't available for your game region ({0})" notice: global / cn / tw / unknown (and a blank
    /// code, which reads as unknown). Null = no translated name → show <see cref="RawDisplayName"/> instead. Matched on
    /// the trimmed code, case-insensitive, so a newer framework's casing can't fall through to the raw code.</summary>
    internal static string? DisplayNameKey(string? code)
    {
        var c = code?.Trim();
        if (string.IsNullOrEmpty(c) || Is(c, "unknown")) return "cfg.region.name.unknown";
        if (Is(c, "global")) return "cfg.region.name.global";
        if (Is(c, "cn")) return "cfg.region.name.cn";
        if (Is(c, "tw")) return "cfg.region.name.tw";
        return null;
    }

    /// <summary>Fallback name for a code with no catalog entry: the code itself, trimmed and upper-cased ("kr" → "KR").</summary>
    internal static string RawDisplayName(string? code) => (code ?? "").Trim().ToUpperInvariant();

    private static bool Is(string code, string wire) => string.Equals(code, wire, StringComparison.OrdinalIgnoreCase);
}
