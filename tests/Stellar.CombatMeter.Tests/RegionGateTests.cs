using Stellar.Abstractions.Domain;
using Stellar.CombatMeter.LogUpload;
using Xunit;

namespace Stellar.CombatMeter.Tests;

/// <summary>
/// Region allowlist pins (fix 2026-12-25). The log server accepts exactly `sea` and `jp`; the old gate was
/// "region != Unknown", so a Global client (or one following the old `environment.region` hint) uploaded
/// tagged `sea`. The gate is now an ALLOWLIST — anything the framework reports beyond Sea/Jp, including
/// enum values this build can't name yet (Global/Cn/Tw), must fail safe. NEVER weaken to a deny-list.
/// </summary>
public class RegionGateTests
{
    [Theory]
    [InlineData(GameRegion.Sea)]
    [InlineData(GameRegion.Jp)]
    public void Sea_and_Jp_may_upload(GameRegion region)
        => Assert.True(RegionGate.IsUploadable(region));

    [Fact]
    public void Unknown_is_withheld()
        => Assert.False(RegionGate.IsUploadable(GameRegion.Unknown));

    [Theory]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(99)]
    public void Future_framework_regions_are_withheld(int raw)
        // Stands in for Global/Cn/Tw: values a newer framework can return that this package can't name.
        => Assert.False(RegionGate.IsUploadable((GameRegion)raw));

    [Theory]
    [InlineData("sea")]
    [InlineData("SEA")]
    [InlineData("jp")]
    [InlineData("Jp")]
    public void Stored_sea_and_jp_payloads_may_reupload(string code)
        => Assert.True(RegionGate.IsUploadableCode(code));

    [Theory]
    [InlineData("unknown")]
    [InlineData("global")]
    [InlineData("cn")]
    [InlineData("tw")]
    [InlineData("")]
    [InlineData(" sea")]
    [InlineData(null)]
    public void Other_stored_payload_regions_are_refused(string? code)
        => Assert.False(RegionGate.IsUploadableCode(code));

    // Region name in the Settings "uploads aren't available for your game region ({0})" notice (option B, 2026-12-25).
    [Theory]
    [InlineData("global", "cfg.region.name.global")]
    [InlineData("GLOBAL", "cfg.region.name.global")]
    [InlineData("cn", "cfg.region.name.cn")]
    [InlineData("tw", "cfg.region.name.tw")]
    [InlineData(" Tw ", "cfg.region.name.tw")]
    [InlineData("unknown", "cfg.region.name.unknown")]
    [InlineData("", "cfg.region.name.unknown")]
    [InlineData("  ", "cfg.region.name.unknown")]
    [InlineData(null, "cfg.region.name.unknown")]
    public void Known_region_codes_map_to_a_catalog_name(string? code, string key)
        => Assert.Equal(key, RegionGate.DisplayNameKey(code));

    [Theory]
    [InlineData("kr")]
    [InlineData("sea")]
    [InlineData("jp")]
    public void Other_region_codes_have_no_catalog_name(string code)
        => Assert.Null(RegionGate.DisplayNameKey(code));

    [Theory]
    [InlineData("kr", "KR")]
    [InlineData(" eu ", "EU")]
    [InlineData(null, "")]
    public void Raw_region_name_is_the_upper_cased_code(string? code, string expected)
        => Assert.Equal(expected, RegionGate.RawDisplayName(code));
}
