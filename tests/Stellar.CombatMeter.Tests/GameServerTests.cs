using System;
using Stellar.CombatMeter.LogUpload;
using Xunit;

namespace Stellar.CombatMeter.Tests;

/// <summary>Uploads are filed under the server the GAME reports (2026-12-25: a Global run reached the SEA rankings
/// because the region was the executable name or a hand-set value).</summary>
public class GameServerTests
{
    private enum Channel { InnerTest, Tencent, HaoPlay, HaoPlayNEA, HaoPlaySEA, APJ }
    private static class Sea { public static Channel PublishChannel => Channel.HaoPlaySEA; }
    private static class Global { public static Channel PublishChannel => Channel.APJ; }
    private static class Broken { public static Channel PublishChannel => throw new InvalidOperationException(); }

    [Theory]
    [InlineData(4, "sea")]
    [InlineData(3, "jp")]
    [InlineData(0, null)]
    [InlineData(1, null)]
    [InlineData(2, null)]
    [InlineData(5, null)]
    [InlineData(6, null)]
    public void Only_sea_and_northeast_asia_have_a_region(int channel, string? region)
        => Assert.Equal(region, GameServer.RegionOf(channel));

    [Theory]
    [InlineData(typeof(Sea), 4)]
    [InlineData(typeof(Global), 5)]
    [InlineData(typeof(Broken), 0)]   // the getter threw
    [InlineData(typeof(string), 0)]   // the property is gone after a game patch
    [InlineData(null, 0)]             // the type is gone
    public void Reads_the_games_own_value_and_never_throws(Type? type, int channel)
        => Assert.Equal(channel, GameServer.ReadChannel(n => n == "Panda.Core.GameContext" ? type : null));
}
