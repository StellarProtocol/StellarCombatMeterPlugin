using System.Collections.Generic;
using Stellar.Abstractions.Domain;
using Stellar.CombatMeter;
using Stellar.CombatMeter.LogUpload;
using Xunit;

namespace Stellar.CombatMeter.Tests;

/// <summary>Effective healing per skill (DevKit spec 2026-12-24). The rule under test: "never measured" is absent,
/// never 0, all the way from capture to the upload.</summary>
public sealed class EffectiveHealTests
{
    private static readonly EntityId Healer = new(123L << 16);

    private static Plugin.EncounterHistoryEntry EntryWith(SkillStats skill) => new()
    {
        CombatDurationMs = 10_000,
        Stats = new() { [Healer] = new SourceStats { TotalHealing = skill.HealTotal, BySkill = new() { [7] = skill } } },
    };

    [Fact]
    public void AddHeal_sums_the_healing_that_restored_hp()
    {
        var sk = new SkillStats();
        sk.AddHeal(1000, 0, isCrit: false, isLucky: false);
        sk.AddHeal(3000, 250, isCrit: true, isLucky: true);
        Assert.Equal(4000, sk.HealTotal);
        Assert.Equal(250, sk.HealEffective);
        Assert.Equal((2, 1, 1, 3000L), (sk.HealHits, sk.HealCrits, sk.HealLuckys, sk.HealTop));
    }

    [Fact]
    public void A_skill_restored_without_the_measurement_stays_unknown()
    {
        var sk = new SkillStats { HealTotal = 5000, HealHits = 3 };   // restored from disk
        sk.AddHeal(1000, 900, isCrit: false, isLucky: false);
        Assert.Equal(6000, sk.HealTotal);
        Assert.Null(sk.HealEffective);
    }

    /// <summary>Released readers reject an unknown key inside a skill row, so the saved bytes must not change; the
    /// restored skill is then "not known".</summary>
    [Fact]
    public void Saved_history_is_unchanged_and_restores_as_unknown()
    {
        var with = HistoryStore.SerializeEntry(EntryWith(new SkillStats { HealTotal = 1000, HealHits = 2, HealEffective = 250 }));
        Assert.Equal(HistoryStore.SerializeEntry(EntryWith(new SkillStats { HealTotal = 1000, HealHits = 2 })), with);
        Assert.True(HistoryStore.TryDeserializeEntry(with, out var back));
        Assert.Null(back!.Stats[Healer].BySkill[7].HealEffective);
    }

    [Fact]
    public void Upload_rows_carry_it_on_heals_only()
    {
        var d = DerivedBuilder.Build(EntryWith(new SkillStats { Total = 9000, Hits = 3, HealTotal = 1000, HealHits = 2, HealEffective = 0 }), false);
        var key = Healer.Value.ToString();
        Assert.Equal(0, d.PerActorHealSkills[key][0].Effective);
        Assert.Null(d.PerActorSkills[key][0].Effective);
    }

    [Theory]
    [InlineData(250L, true)]
    [InlineData(0L, true)]
    [InlineData(null, false)]
    public void Upload_json_writes_eff_only_when_measured(long? eff, bool written)
    {
        var w = new JsonWriter();
        CombatLogWriter.WriteSkillRows(w, new List<SkillAgg> { new(7, 1000, 2, 0, Effective: eff) });
        Assert.Equal(written, w.ToString().Contains($"\"eff\":{eff ?? 0}"));
        Assert.Equal(written, w.ToString().Contains("eff"));
    }
}
