using System;
using System.Globalization;
using System.Reflection;

namespace Stellar.CombatMeter.LogUpload;

/// <summary>
/// Which regional server the running game belongs to, read from the game itself (<c>Panda.Core.GameContext.PublishChannel</c>).
/// The framework's region is only a hint: it comes from the executable name or a hand-set config value, and a Global run
/// once reached the SEA rankings that way (2026-12-25). It lives in the plugin because only the logs site needs it.
/// </summary>
internal static class GameServer
{
    // Panda.Core.PublishChannel: InnerTest 0 (also "not set yet"), Tencent 1, HaoPlay 2, HaoPlayNEA 3, HaoPlaySEA 4, APJ 5.
    internal const int Unset = 0;

    private const string TypeName = "Panda.Core.GameContext";
    private const string QualifiedTypeName = TypeName + ", Panda.AOT.Context";   // loads the interop assembly if nothing has yet

    /// <summary>The site's region key, or null for a server it does not accept (yet).</summary>
    internal static string? RegionOf(int channel) => channel switch
    {
        4 => "sea",
        3 => "jp",   // Northeast Asia: Japan and Korea
        _ => null,
    };

    /// <summary>The raw channel, or <see cref="Unset"/> when it cannot be read. Main thread. Never throws.</summary>
    internal static int ReadChannel(Func<string, Type?> findType)
    {
        try
        {
            var type = findType(TypeName) ?? Type.GetType(QualifiedTypeName, throwOnError: false);
            var value = type?.GetProperty("PublishChannel", BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
            return value is null ? Unset : Convert.ToInt32(value, CultureInfo.InvariantCulture);
        }
        catch (Exception)
        {
            return Unset;
        }
    }
}
