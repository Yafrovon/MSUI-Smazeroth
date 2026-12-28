using System.Text.Json; using Legends.Core; using Xunit;
namespace Legends.Tests;

/// <summary>Stats, items, bags, levels and saving. They need the zone's data in _work; without it there is nothing to test against and they say so.</summary>
[Collection("goods")] public class Things
{
    static readonly string game = Data.Game;
    static Things() => Data.Ready();
    static Loot Table() { using var d = JsonDocument.Parse(File.ReadAllText(Path.Combine(game, "loot.json"))); Dictionary<int, Loot.Line[]> P(string n) => d.RootElement.GetProperty(n).Deserialize<Dictionary<int, Loot.Line[]>>()!; return new(P("creatures"), P("objects"), P("shared")); }
    static readonly Dictionary<string, int[]> first = new() { ["Warrior"] = [16730, 16731, 16732, 16733, 16734, 16735, 16736, 16737, 18348, 12602], ["Mage"] = [16682, 16683, 16684, 16685, 16687, 16688, 16689, 18842] };
    static Life Someone(string c) { var l = new Life { Class = c }; foreach (int i in first[c]) if (Goods.All.TryGetValue(i, out var b)) l.Worn[Slots.Of(b.slot)] = new Item { Id = i, Stats = new(b.stats) }; return l; }
    /// <summary>The fights were liked as they were, so the stats have to come out where the heroes stood before there were any.</summary>
    [RpgTheory] [InlineData("Warrior", 5200, 278)] [InlineData("Mage", 3900, 195)] public void At_sixty_the_heroes_are_as_strong_as_before(string c, float health, float hit) { var s = Someone(c).Sheet(); Assert.InRange(s.Most, health * .93f, health * 1.07f); Assert.InRange(s.Hit, hit * .92f, hit * 1.08f); }
    [Theory] [InlineData("4")] [InlineData("3")] [InlineData("7")] [InlineData("6")] [InlineData("12")] [InlineData("13")] [InlineData("14")] [InlineData("31")] [InlineData("32")] [InlineData("36")] [InlineData("ap")] public void Every_stat_does_something(string k) { var l = Someone("Warrior"); string A() => JsonSerializer.Serialize(l.Sheet(), new JsonSerializerOptions { IncludeFields = true }); var was = A(); l.Worn[Slot.Chest].Stats[k] = l.Worn[Slot.Chest].Get(k) + 30; Assert.NotEqual(was, A()); }
    [RpgFact] public void Better_rolls_are_better_and_keep_the_real_lines() { var dice = new Random(3); foreach (var b in Goods.All.Values.Where(b => b.Gear && b.quality is 2 or 3 && b.stats.Count > 0 && b.need >= 55).Take(400)) { float last = -1; for (int t = 0; t < 5; t++) { var many = Enumerable.Range(0, 12).Select(_ => Forge.Make(b.Id, dice, t)).ToArray(); foreach (var i in many) foreach (var (k, v) in b.stats) Assert.True(i.Get(k) >= v, b.name); float mean = many.Average(i => Forge.Budget(i.Stats)); Assert.True(mean >= last - .01f, $"{b.name} {t}: {mean} < {last}"); last = mean; } } }
    [RpgFact] public void Pieces_without_stats_get_a_pair() { var dice = new Random(5); var b = Goods.All.Values.First(b => b.Gear && b.quality == 2 && b.stats.Count == 0 && b.random != 0 && b.need >= 57); var i = Forge.Make(b.Id, dice); Assert.Equal(2, i.Stats.Count); Assert.Contains(" of the ", i.Name); }
    [RpgFact] public void One_ordinary_enemy_in_eight_drops_gear_and_bosses_always() { var t = Table(); var dice = new Random(9); var who = Calling.All["Paladin"]; int id = t.Creatures.Keys.First(); int n = 0, fits = 0; for (int i = 0; i < 8000; i++) foreach (var g in t.Gear(id, 61, false, false, who, 0, dice)) { n++; if (who.Wears(g.Base)) fits++; } Assert.InRange(n / 8000f, .115f, .135f); Assert.True(fits > n * .6f, $"{fits} of {n}"); for (int i = 0; i < 50; i++) Assert.Equal(3, t.Gear(id, 62, true, true, who, 0, dice).Count); }
    [RpgTheory] [InlineData("Warrior")] [InlineData("Paladin")] [InlineData("Mage")] [InlineData("Shaman")] [InlineData("Priest")] public void Every_class_finds_something_for_every_place(string c) { var who = Calling.All[c]; var found = Goods.All.Values.Where(b => who.Wears(b) && b.quality >= 2 && b.need is >= 57 and <= 63).Select(b => Slots.Of(b.slot)).ToHashSet(); foreach (var s in Enum.GetValues<Slot>()) if (s is not (Slot.None or Slot.Ring2 or Slot.Trinket2 or Slot.Ranged)) Assert.Contains(s, found); }
    [RpgFact] public void A_hundred_potions_fit_and_no_more() { var l = Someone("Warrior"); Assert.Equal(100, l.Add(13446, 130)); Assert.Equal(100, l.Count(13446)); Assert.NotNull(l.Buy(13446, 1)); Assert.True(l.Take(13446, 60)); int cost = (int)Shop.Price(13446) * 50; l.Gold = cost + 100; Assert.Null(l.Buy(13446, 50)); Assert.Equal(100, l.Gold); Assert.Equal(90, l.Count(13446)); }
    [RpgFact] public void The_weakest_potion_goes_first_unless_one_is_chosen() { var l = Someone("Warrior"); l.Add(22829, 3); l.Add(3928, 3); Assert.Equal(3928, l.Potion("health")); l.HealthPotion = 22829; Assert.Equal(22829, l.Potion("health")); l.Take(22829, 3); Assert.Equal(3928, l.Potion("health")); }
    [RpgFact] public void A_two_handed_weapon_takes_the_shield_off_and_nothing_is_lost() { var l = Someone("Warrior"); int all = l.Worn.Count; var two = new Item { Id = 17076, Stats = new(Goods.All[17076].stats) }; l.Add(two); Assert.Null(l.Wear(two)); Assert.False(l.Worn.ContainsKey(Slot.Off)); Assert.Equal(all + 1, l.Worn.Count + l.Gear.Count); var shield = l.Gear.First(g => g.Base.Shield); Assert.Null(l.Wear(shield)); Assert.False(l.Worn.ContainsKey(Slot.Main)); Assert.Equal(all + 1, l.Worn.Count + l.Gear.Count); }
    [Fact] public void Levels_bring_two_points_each() { var l = new Life(); int up = 0; l.Rose = _ => up++; l.Learn(494000 + 517000 + 5); Assert.Equal((62, 5, 2, 14), (l.Level, l.Xp, up, l.Points)); l.Learn(int.MaxValue / 4); Assert.Equal(70, l.Level); }
    [RpgFact] public void A_saved_game_comes_back_whole_even_when_the_file_breaks()
    {
        string f = Path.Combine(Path.GetTempPath(), "legends-test-" + Guid.NewGuid().ToString("N")); try { var l = Someone("Mage"); l.Name = "Tess"; l.Add(13446, 12); l.Add(Forge.Make(Loot.Random(61, 2, l.Calling, new(1)), new(2), 3)); l.Quests[9340] = new() { Have = [3, 1] }; l.Done.Add(10119); l.Talents["x"] = 2; string was = Saves.Write(l); Assert.Equal(was, Saves.Write(Saves.Read(was)));
            Saves.Keep(f, 1, l); l.Gold = 77; Saves.Keep(f, 1, l); Assert.Equal(77, Saves.Open(f, 1)!.Gold); File.WriteAllText(Path.Combine(f, "hero1.json"), "{\"Class\":"); Assert.Equal("Tess", Saves.Open(f, 1)!.Name); Assert.Null(Saves.Open(f, 2)); } finally { if (Directory.Exists(f)) Directory.Delete(f, true); }
    }
}

// The legacy campaign checks use a separate, optional server database export.
sealed class RpgFactAttribute : FactAttribute
{
    public RpgFactAttribute() { if (!Data.HasZone) Skip = "Requires the Hellfire RPG data export."; }
}
sealed class RpgTheoryAttribute : TheoryAttribute
{
    public RpgTheoryAttribute() { if (!Data.HasZone) Skip = "Requires the Hellfire RPG data export."; }
}

static class Data
{
    public static readonly string Game = Find(); static bool done; static string Find() { var d = new DirectoryInfo(AppContext.BaseDirectory); while (d is not null && !File.Exists(Path.Combine(d.FullName, "godot", "project.godot"))) d = d.Parent; return Path.Combine(d?.FullName ?? "", "_work/game/hellfire"); }
    public static bool HasZone => File.Exists(Path.Combine(Game, "items.json"));
    static Base Thing(int slot, int cls, int sub) => new("thing", cls, sub, 0, 2, slot, 60, 60, 100, 1, 10, 1, -1, -1, 0, [], 90, 110, 2000, 0, 0, [], 0, null, 0);
    public static void Ready() { lock (Game) { if (done) return; var all = HasZone ? JsonSerializer.Deserialize<Dictionary<int, Base>>(File.ReadAllText(Path.Combine(Game, "items.json")))! : new Dictionary<int, Base>();
        // Combat tests only need a sword, shield, staff, potion and two types of chest armour.
        all.TryAdd(16688, Thing(20, 4, 1));
        all.TryAdd(16730, Thing(5, 4, 4));
        all[900001] = Thing(13, 2, 7); all[900002] = Thing(14, 4, 6); all[900003] = Thing(17, 2, 10); all[900009] = Thing(0, 0, 1) with { need = 1, use = new() { ["health"] = [500, 500] } }; Goods.Fill(all); done = true; } }
}

[Collection("goods")] public class Boards
{
    static Boards() => Data.Ready(); static readonly string[] heroes = ["Warrior", "Paladin", "Mage", "Shaman", "Priest"];
    /// <summary>What the body of the hero looks at itself. Everything else has to change the rules, or the test below fails.</summary>
    static readonly string[] body = ["wave", "kill speed", "parry burst", "spread", "burst", "versus frozen", "extra bolts", "bolt damage", "after dodge", "air damage"], onSkill = ["pull", "echo", "reset", "burst", "follow", "chain", "push", "chance", "crit"];
    static readonly string[] asked = ["heavy damage", "light damage", "drop damage", "combo stun", "lift", "rage gain", "steady", "drain", "parry power", "less damage", "last chance", "mana gain", "healing", "parry heal", "style damage", "dodge power", "regen", "shadow drain", "dodges", "all costs", "Seal of Command:damage"];
    [Fact] public void Every_board_has_three_paths_of_nine() { foreach (var h in heroes) { var b = Talents.Board(h); Assert.Equal(27, b.Length); Assert.Equal(27, b.Select(n => n.Name).Distinct().Count()); Assert.Equal(3, Talents.Paths(h).Length); Assert.Equal(36, b.Sum(n => n.Points)); } }
    [Fact] public void Every_node_changes_something()
    {
        foreach (var h in heroes) foreach (var n in Talents.Board(h)) foreach (var (k, v) in n.Gives)
        {
            var life = new Life { Class = h }; life.Worn[Slot.Main] = new() { Id = 900001, Stats = new() { ["6"] = 50, ["4"] = 100 } }; life.Worn[Slot.Off] = new() { Id = 900002 }; life.Worn[Slot.Chest] = new() { Id = h is "Mage" or "Priest" ? 16688 : 16730, Stats = new() }; string Now() { var x = new Hero(life); return JsonSerializer.Serialize(x.Sheet, new JsonSerializerOptions { IncludeFields = true }) + string.Join("|", Skills.Of(h).Select(s => x.Tuned(s).ToString())); }
            if (body.Contains(k) || asked.Contains(k)) continue; int at = k.LastIndexOf(':'); if (at > 0) { string s = k[..at], what = k[(at + 1)..]; bool school = Enum.TryParse<School>(s, out _); Assert.True(school || Skills.Find(h, s) is not null, $"{h}: {n.Name} speaks of {s}"); if (onSkill.Contains(what)) continue; } var was = Now(); life.Talents[n.Id] = 1; Assert.True(was != Now(), $"{h}: {n.Name} ({k}) changes nothing");
        }
    }
    [Fact] public void A_node_needs_the_one_before_points_and_things()
    {
        var l = new Life { Class = "Warrior" }; var b = Talents.Board("Warrior"); Assert.NotNull(Talents.Take(l, b[1])); Assert.Null(Talents.Take(l, b[0])); Assert.Equal(9, l.Points); Assert.Equal("Needs 3 cloth.", Talents.Take(l, b[1])); l.Add(21877, 2); l.Add(14047, 2); Assert.Null(Talents.Take(l, b[1])); Assert.Equal(1, l.Count(21877) + l.Count(14047)); l.Gold = 50000; Assert.Null(Talents.Forget(l)); Assert.Equal(10, l.Points); Assert.Empty(l.Talents);
    }
    [RpgFact] public void A_board_never_swallows_better_gear() { var l = new Life { Class = "Warrior" }; var good = Goods.All.Values.First(x => x.quality == 2 && l.Calling.Wears(x) && x.slot == 1 && x.stats.Count > 0); l.Add(new Item { Id = good.Id, Stats = new(good.stats) }); Assert.Equal(0, Talents.Have(l, "green")); l.Worn[Slot.Head] = new() { Id = good.Id, Stats = good.stats.ToDictionary(s => s.Key, s => s.Value * 2), Edge = 1.2f }; Assert.Equal(1, Talents.Have(l, "green")); }
    [Fact] public void Every_skill_on_oneself_does_something() { foreach (var h in heroes) { foreach (var s in Skills.Of(h)) Assert.True(s.Form != Form.Self || s.Mark is not null || s.Heals > 0, s.Name); } }
    [Fact] public void Seals_strike_again_and_only_one_is_carried() { var h = new Hero(new Life { Class = "Paladin" }); h.Power = 260; h.Press("*Seal of Command"); for (int i = 0; i < 30; i++) h.Tick(1 / 60f); Assert.True(h.Has("command")); Assert.Single(h.Extras(1, true)); Assert.Empty(h.Extras(1, false)); h.Power = 260; h.Press("*Seal of Light"); for (int i = 0; i < 30; i++) h.Tick(1 / 60f); Assert.True(h.Has("light")); Assert.False(h.Has("command")); }
}
