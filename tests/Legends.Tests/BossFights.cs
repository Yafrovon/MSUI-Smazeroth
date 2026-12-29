using System.Numerics;
using Legends.Core;
using Legends.Duel;
using Xunit;
using Way = Legends.Duel.Way;
namespace Legends.Tests;

/// <summary>The rules of a fight against something much larger.</summary>
public class BossFights
{
    static (Bout Bout, Duelist Me, Duelist It, List<Event> Heard) Two(string cls = "Warrior", string boss = "herod", float gap = 1)
    {
        var a = new Duelist(0, Kit.Of(cls)); var b = new Duelist(1, Bosses.Of(boss)); var bout = new Bout(a, b, Stage.Nagrand) { IntroTime = 0, Goal = 1, Endless = true }; var heard = new List<Event>(); bout.Heard = heard.Add; bout.Tick(); bout.Tick(); if (!b.Boss!.Fixed) b.Pos = new(0, 6); b.Yaw = MathF.PI; a.Pos = b.Pos - new Vector2(0, b.Girth + a.Girth + gap); a.Yaw = 0; return (bout, a, b, heard);
    }
    static void Run(Bout b, float t) { for (float s = 0; s < t; s += Bout.Step) b.Tick(); }
    static Attack Floor(params Patch[] p) => new("test", Way.Floor, .1f, .3f, 20, 40, 360, []) { Ground = p, Heavy = true, Stun = .5f };

    [Fact] public void There_are_forty_to_sixty_of_them_and_every_raid_has_one()
    {
        Assert.InRange(Bosses.All.Length, 40, 60); Assert.Equal(Bosses.All.Length, Bosses.All.Select(b => b.Key).Distinct().Count()); Assert.Equal(Bosses.All.Length, Bosses.All.Select(b => b.Look).Distinct().Count()); Assert.All(Bosses.All, b => Assert.InRange(b.Act, 1, Bosses.Acts.Length));
        foreach (string raid in new[] { "Molten Core", "Zul'Gurub", "Onyxia's Lair", "Blackwing Lair", "Ruins of Ahn'Qiraj", "Temple of Ahn'Qiraj", "Naxxramas", "Karazhan", "Gruul's Lair", "Magtheridon's Lair", "Serpentshrine Cavern", "Tempest Keep", "Mount Hyjal", "Black Temple", "Zul'Aman", "Sunwell Plateau" }) Assert.Contains(Bosses.All, b => b.Place == raid);
        for (int act = 1; act <= Bosses.Acts.Length; act++) Assert.InRange(Bosses.In(act).Count(), 6, 11);
    }
    [Fact] public void What_a_boss_says_it_does_next_is_there()
    {
        foreach (var b in Bosses.All.Where(b => b.Ready)) { Assert.InRange(b.Cries.Length, 2, 3); foreach (var f in b.Feats) { if (f.Then is not null) Assert.Contains(b.Feats, x => x.What.Name == f.Then); if (f.What.Way == Way.Floor) Assert.NotEmpty(f.What.Ground!); if (f.What.Damage > 12) Assert.True(f.What.Lead + (f.What.Ground?.Min(p => p.Warn) ?? 0) >= .45f, $"{b.Name}: {f.What.Name} comes without a warning"); if (b.Fixed) Assert.True(f.What.Way is Way.Floor or Way.Shot or Way.Swing or Way.Round, f.What.Name); if (f.Follow) Assert.Contains(b.Feats, x => x.Then == f.What.Name); } }
    }
    [Fact] public void A_boss_does_not_reel_but_loses_health() { var (b, x, y, _) = Two(); x.Press("L"); Run(b, .3f); Assert.True(y.Health < 100); Assert.Equal(Act.Free, y.Now); Assert.True(100 - y.Health < 2); }
    [Fact] public void A_blow_reaches_the_side_of_a_large_body() { var (b, x, y, _) = Two("Warrior", "ragnaros"); y.Pos = new(0, 12); x.Pos = new(0, 12 - y.Girth - 1.6f); x.Press("L"); Run(b, .3f); Assert.True(y.Health < 100); }
    [Fact] public void Enough_blows_break_it_open_and_then_they_hurt_more() { var (b, x, y, heard) = Two(); for (int i = 0; i < 60 && y.Now != Act.Dazed; i++) { x.Pos = y.Pos - new Vector2(0, y.Girth + 1.4f); x.Free(0); x.Press("H"); Run(b, .32f); } Assert.Equal(Act.Dazed, y.Now); Assert.Contains(heard, e => e.What == What.Cracks); }
    [Fact] public void At_each_third_it_roars_and_the_hero_gets_something_back() { var (b, x, y, heard) = Two(); x.Health = 40; y.Health = 67; for (int i = 0; i < 12 && y.Part == 0; i++) { x.Pos = y.Pos - new Vector2(0, y.Girth + 1.4f); x.Free(0); x.Press("H"); Run(b, .32f); } Assert.Equal(1, y.Part); Assert.Equal(40 + b.Relief, x.Health, 1f); Assert.Contains(heard, e => e.What == What.Rages); }
    [Fact] public void Nobody_throws_a_giant() { var (b, x, y, _) = Two(); x.Press("G"); Run(b, 1.2f); Assert.Equal(100, y.Health); Assert.NotEqual(Act.Held, y.Now); }
    [Fact] public void The_floor_warns_first_and_then_strikes() { var (b, x, y, heard) = Two(); y.Unleash(Floor(new Patch(Figure.Disc, 9) { Warn = 1 })); Run(b, .9f); Assert.Equal(100, x.Health); Assert.Contains(heard, e => e.What == What.Lays); Run(b, .5f); Assert.True(x.Health < 90); }
    [Fact] public void Who_walks_out_of_it_is_not_struck() { var (b, x, y, _) = Two(); y.Unleash(Floor(new Patch(Figure.Disc, 5) { Warn = 1 })); x.Wish = new(0, -1); Run(b, 1.6f); Assert.Equal(100, x.Health); }
    [Fact] public void A_guard_does_not_help_against_the_floor() { var (b, x, y, _) = Two(); x.WantGuard = true; y.Unleash(Floor(new Patch(Figure.Disc, 9) { Warn = .6f })); Run(b, 1.2f); Assert.True(x.Health < 90); }
    [Theory] [InlineData(3f)] [InlineData(8f)] [InlineData(14f)] public void One_can_jump_over_a_low_wave(float gap)
    {
        foreach (bool jumps in new[] { true, false }) { var (b, x, y, _) = Two("Warrior", "herod", gap); y.Unleash(Floor(new Patch(Figure.Wave, 30) { Inner = 1.5f, Speed = 8.5f, Wide = 1.7f, Warn = .8f })); for (int i = 0; i < 60 * 5; i++) { if (jumps && b.Floors.Any(f => f.Bad(x.Pos, .2f))) x.Press("J"); b.Tick(); } if (jumps) Assert.Equal(100, x.Health); else Assert.True(x.Health < 90); }
    }
    [Fact] public void A_boss_that_never_moves_never_moves() { var (b, x, y, _) = Two("Mage", "ragnaros"); var at = y.Pos; var it = new Overlord(y, 1, 4); var me = new Brain(x, 1, 3); for (int i = 0; i < 60 * 20; i++) { it.Tick(Bout.Step); me.Tick(Bout.Step); b.Tick(); } Assert.Equal(at, y.Pos); }
    [Fact] public void A_run_goes_where_it_was_shown_and_not_after_the_hero() { var (b, x, y, _) = Two("Warrior", "herod", 8); y.Unleash(Bosses.Of("herod").Feats.First(f => f.What.Way == Way.Rush).What); Run(b, .5f); x.Pos += new Vector2(6, 0); Run(b, 1.4f); Assert.Equal(100, x.Health); }
    [Fact] public void Great_moves_hurt_bosses_even_those_that_would_carry_somebody_away()
    {
        foreach (var s in Supers.All.Where(s => s.Fit != Fit.No)) { var (b, x, y, _) = Two(s.Class, "herod", Math.Clamp(2, s.Least, s.Most)); x.Supers = [s, s, s]; x.Meter = 300; x.Press("1"); Run(b, 7); float took = (100 - y.Health) * y.Boss!.Bars; Assert.True(took > s.Damage * .45f, $"{s.Key} {s.Name}: {took:0} of {s.Damage}"); Assert.NotEqual(Act.Held, y.Now); }
    }
    [Fact] public void Every_boss_that_is_ready_can_be_beaten_and_can_win()
    {
        Assert.All(Bosses.All, b => Assert.True(b.Ready, b.Name)); Parallel.ForEach(Bosses.All, new ParallelOptions { MaxDegreeOfParallelism = 12 }, boss => { int won = 0; for (int seed = 0; seed < 8; seed++) { var a = new Duelist(0, Kit.Of("Paladin")) { Takes = .5f }; var c = new Duelist(1, boss); var bout = new Bout(a, c, Stage.Of(boss.Realm)) { Goal = 1, Endless = true }; var me = new Brain(a, 1.6f, seed); var it = new Overlord(c, 1, seed + 50); for (int i = 0; i < 60 * 400 && bout.Phase != Phase.Over; i++) { me.Tick(Bout.Step); it.Tick(Bout.Step); bout.Tick(); Assert.False(float.IsNaN(a.Pos.X + c.Pos.X)); } Assert.Equal(Phase.Over, bout.Phase); if (bout.Winner == a) won++; } Assert.True(won > 0, boss.Name); });
    }
    /// <summary>What a boss throws is drawn and heard by its school, and a boss is nobody's class.</summary>
    [Fact]
    public void Whatever_a_boss_throws_says_what_it_is_made_of()
    {
        foreach (var b in Bosses.All.Where(b => b.Ready)) { foreach (var f in b.Feats.Where(f => f.What.Way == Way.Shot)) { Assert.NotNull(f.What.Spell); if (f.What.School == School.Steel) Assert.Contains(f.What.Spell, new[] { "Deadly Throw", "Heroic Throw", "Multi-Shot", "Throw Rock" }); } Assert.Null(Skills.Find(b.Name, "Fireball")); }
    }
    /// <summary>Everybody named in the list of weapons is a boss, and what they hold is taken out of the client with the rest.</summary>
    [Fact]
    public void Every_weapon_belongs_to_a_boss_and_is_taken_along()
    {
        foreach (string key in Bosses.Arms.Keys) Assert.Contains(Bosses.All, b => b.Key == key); foreach (var b in Bosses.All) { Assert.InRange(b.Held.Length, 0, 2); foreach (int i in b.Held) Assert.Contains(i, Wardrobe.Everything); } Assert.Equal([7612], Bosses.Of("herod").Held);
    }
    // ───── what the fights of the campaign brought along ─────
    static Attack Leap(bool blinks = false) => new("leap", Way.Leap, 1, .5f, 20, 4, 360, []) { High = 2, Up = 6, Heavy = true, Stun = .5f, Blinks = blinks };
    [Theory] [InlineData(false)] [InlineData(true)] public void It_comes_down_where_the_hero_stood_when_it_began(bool blinks)
    {
        foreach (bool goes in new[] { false, true }) { var (b, x, y, _) = Two("Warrior", "herod", 9); var was = x.Pos; y.Unleash(Leap(blinks)); if (goes) x.Wish = new(1, 0); Run(b, 1.4f); Assert.True(Vector2.Distance(y.Pos, was) < 2.5f, $"{y.Pos} instead of {was}"); if (goes) Assert.Equal(100, x.Health); else Assert.True(x.Health < 90); Run(b, 1.5f); Assert.Equal(0, y.High); }
    }
    [Fact] public void Nobody_reaches_a_dragon_in_the_air_and_it_comes_down_again()
    {
        var (b, x, y, _) = Two(); y.Unleash(Floor(new Patch(Figure.Lane, 1) { Off = new(20, 20), Warn = 2 }) with { Aloft = 8, Rest = 3 }); Run(b, 1); Assert.True(y.High > 6); x.Press("L"); Run(b, .4f); Assert.Equal(100, y.Health); Run(b, 3.5f); Assert.Equal(0, y.High); x.Pos = y.Pos - new Vector2(0, y.Girth + 1.4f); x.Free(0); x.Press("L"); Run(b, .4f); Assert.True(y.Health < 100);
    }
    [Fact] public void What_draws_everybody_in_does_not_hurt_by_itself_and_one_can_walk_out_of_it()
    {
        var pull = new Patch(Figure.Disc, .1f) { Pull = 3.4f, Hole = 20, Warn = 2 }; var (b, x, y, _) = Two("Warrior", "herod", 8); float far = x.Apart; y.Unleash(Floor(pull)); Run(b, 1.6f); Assert.True(x.Apart < far - 2.5f); Assert.Equal(100, x.Health);
        (b, x, y, _) = Two("Warrior", "herod", 8); far = x.Apart; y.Unleash(Floor(pull)); for (int i = 0; i < 100; i++) { x.Wish = Vector2.Normalize(x.Pos - y.Pos); b.Tick(); } Assert.True(x.Apart > far + 1);
    }
    [Fact] public void A_volley_strikes_once_in_full()
    {
        var one = new Attack("one", Way.Shot, .1f, .3f, 10, 40, 0, []) { Speed = 20, Wide = 1, School = School.Fire, Spell = "Fireball" }; var (b, x, y, _) = Two("Warrior", "herod", 6); y.Unleash(one); Run(b, 1.2f); float single = 100 - x.Health; (b, x, y, _) = Two("Warrior", "herod", 6); y.Unleash(one with { Count = 5, Gap = .05f }); Run(b, 1.6f); Assert.InRange(100 - x.Health, single, single * 1.95f);
    }
    [Fact] public void Some_shots_turn_after_the_hero_but_a_dodge_shakes_them_off()
    {
        var shot = new Attack("shot", Way.Shot, .1f, .3f, 10, 60, 0, []) { Speed = 12, Wide = .5f, School = School.Fire, Spell = "Fireball" }; float Took(float homes) { var (b, x, y, _) = Two("Warrior", "herod", 14); y.Unleash(shot with { Homes = homes }); x.Wish = new(1, 0); Run(b, 3); return 100 - x.Health; } Assert.Equal(0, Took(0)); Assert.True(Took(70) > 5);
    }
    /// <summary>Every room is there, whoever lives in it fits, and whoever comes in sees them.</summary>
    [Fact] public void Every_boss_has_a_room_with_a_place_for_both()
    {
        foreach (var b in Bosses.All) { var s = Stage.Of(b.Realm); Assert.True(s != Stage.Nagrand, $"{b.Name} has no room"); Assert.True(s.Room(s.Door!.Value, out _) > .5f, $"{b.Name}: the door is in the wall"); if (b.Fixed) continue; Assert.True(s.Room(s.Post!.Value, out _) > b.Girth * .6f, $"{b.Name} does not fit: {s.Room(s.Post!.Value, out _):0.0}"); Assert.True(s.Sees(s.Post.Value, s.Door.Value), $"{b.Name} is not in sight"); Assert.InRange(Vector2.Distance(s.Post.Value, s.Door.Value), b.Girth + 3, 24); }
    }
    [Fact] public void Whatever_is_said_belongs_to_somebody_and_to_something_they_do()
    {
        foreach (var (key, lines) in Bosses.Lines) { var b = Bosses.Of(key); foreach (var (what, words) in lines) { Assert.True(what is "aggro" or "slay" or "rage1" or "rage2" or "death" || b.Feats.Any(f => f.What.Name == what), $"{b.Name}: {what}"); Assert.NotEmpty(words); } }
    }
}
