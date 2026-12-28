using System.Text.Json;
using Legends.Duel;
using Xunit;
namespace Legends.Tests;

/// <summary>What one wins in the campaign, and what stays closed until then.</summary>
public class CampaignRoad
{
    [Fact]
    public void Every_class_has_every_tier_with_weapons_that_say_how_they_are_held()
    {
        foreach (string cls in Kit.Classes) for (int t = -1; t < Wardrobe.Tiers; t++) { var o = Wardrobe.Of(cls, t); Assert.Equal(t < 0 ? 7 : 8, o.Armour.Length); Assert.Equal(o.Armour.Length, o.Armour.Distinct().Count()); Assert.NotEmpty(o.Arms); Assert.NotEqual(0, Wardrobe.Sort(o.Arms[0])); }
        Assert.Equal(Wardrobe.Pieces, Wardrobe.Places.Length);
    }
    [Fact]
    public void A_set_that_is_not_whole_is_worn_over_the_one_before()
    {
        foreach (string cls in Kit.Classes) for (int t = 0; t < Wardrobe.Tiers; t++) for (int n = 1; n <= 8; n++) { var worn = Wardrobe.Worn(cls, t, n); Assert.Equal(n, worn.Intersect(Wardrobe.Of(cls, t).Armour).Count()); int armour = worn.Length - (n >= 4 ? Wardrobe.Of(cls, t) : Wardrobe.Of(cls, t - 1)).Arms.Length; Assert.Equal(8, armour); }
    }
    [Fact]
    public void Bosses_open_one_after_the_other_and_the_last_one_completes_the_set()
    {
        var road = new Road(); var act = Road.Act(1); Assert.True(act.Length >= 3); Assert.False(road.Open(2)); Assert.Equal((-1, Wardrobe.Pieces), road.Wears); Assert.Equal(1, road.Force);
        for (int i = 0; i < act.Length; i++) { Assert.True(road.Open(act[i])); foreach (var later in act.Skip(i + 1)) Assert.False(road.Open(later)); var (tier, from, to) = road.Beat(act[i], 1, 60); Assert.Equal(0, tier); Assert.True(to > from); }
        Assert.Equal(Wardrobe.Pieces, road.Pieces(0)); Assert.True(road.Owns(0)); Assert.False(road.Owns(1)); Assert.True(road.Open(2)); Assert.True(road.Force > 1.09f); Assert.True(road.Takes < .96f);
    }
    [Fact]
    public void Beating_somebody_again_gives_nothing_new_but_remembers_the_best()
    {
        var road = new Road(); var herod = Bosses.Of("herod"); road.Beat(herod, 2, 70); var (_, from, to) = road.Beat(herod, 0, 50); Assert.Equal(from, to); Assert.Equal(2, road.Down["herod"]); Assert.Equal(50, road.Best["herod"]); road.Beat(herod, 0, 90); Assert.Equal(50, road.Best["herod"]);
    }
    [Fact]
    public void Progress_survives_being_written_down()
    {
        var road = new Road { Tries = 4 }; foreach (var b in Road.Act(1)) road.Beat(b, 1, 44.5f); var back = JsonSerializer.Deserialize<Road>(JsonSerializer.Serialize(road))!; Assert.Equal(road.Wears, back.Wears); Assert.Equal(4, back.Tries); Assert.Equal(44.5f, back.Best["herod"]); Assert.True(back.Open(2));
    }
    [Fact]
    public void A_boss_that_nobody_has_built_yet_cannot_be_fought()
    {
        var road = new Road(); foreach (var b in Bosses.All.Where(b => b.Ready)) road.Beat(b, 1, 1); foreach (var b in Bosses.All.Where(b => !b.Ready)) Assert.False(road.Open(b));
    }
}
