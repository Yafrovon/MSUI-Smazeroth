using System.Numerics; using System.Text.Json; using Legends.Core; using Xunit; using Xunit.Abstractions;
namespace Legends.Tests;

[Collection("goods")] public class Country(ITestOutputHelper log)
{
    const float Dt = 1 / 60f; static readonly Dictionary<int, Creature> kinds = JsonSerializer.Deserialize<Dictionary<int, Creature>>(File.ReadAllText(Path.Combine(Data.Game, "kinds.json")))!; static Country() => Data.Ready();
    static int[] Held(Creature c) => [.. c.held.Select(h => Goods.All.TryGetValue(int.Parse(h[5..]), out var b) ? b.slot : 13)]; static IEnumerable<(int Id, Creature C, Breed B)> Foes() => kinds.Where(k => k.Value.side == "foe" && k.Value.type is not (8 or 10)).Select(k => (k.Key, k.Value, Wild.For(k.Key, k.Value, Held(k.Value), false)));
    [RpgFact] public void Everybody_hostile_does_something_and_can_be_read() { foreach (var (id, c, b) in Foes()) { var f = new Foe(id, b, 9000, 100, 5) { Home = Vector2.Zero, At = Vector2.Zero }; f.Wake(); int n = 0; f.Lands = _ => n++; var hero = new Vector2(0, b.Keep > 0 ? 10 : 5); for (float t = 0; t < 10; t += Dt) { f.Think(Dt, hero, true, true, false); f.At += f.Want * Dt; } Assert.True(n >= 2, $"{c.name} {n}"); foreach (var m in b.Moves) { if (m.Then is { } then) Assert.Contains(b.Moves, x => x.Name == then); if (m.Heavy && m.Way is Way.Swing or Way.Rush or Way.Leap or Way.Ring && m.Heavy) Assert.True(m.Tell >= .35f, $"{c.name}: {m.Name}"); } } }
    [RpgFact] public void Named_ones_have_more_moves_than_their_kind() { foreach (var (id, c, _) in Foes().Where(f => f.C.name is "Warlord Morkh" or "Arazzius the Cruel" or "Avruu")) { var one = Wild.For(id, c, Held(c), true); Assert.True(one.Boss && one.Small, c.name); Assert.True(one.Moves.Length > Wild.For(id, c, Held(c), false).Moves.Length); } }
    /// <summary>One ordinary enemy lasts a few seconds, never one blow and never half a minute.</summary>
    [RpgFact] public void Ordinary_enemies_last_a_few_seconds() { var many = JsonDocument.Parse(File.ReadAllText(Path.Combine(Data.Game, "spawns.json"))).RootElement.EnumerateArray().Where(x => x.GetProperty("map").GetInt32() == 530).GroupBy(x => x.GetProperty("kind").GetInt32()).Where(g => g.Count() > 2).Select(g => g.Key).ToHashSet(); foreach (var (id, c, b) in Foes().Where(f => many.Contains(f.Id) && f.C.rank == 0 && f.C.high is > 56 and < 65)) { var (_, health, damage) = Wild.Strength(c, b, 60, false); Assert.True(health is > 700 and < 5600, $"{c.name}: {health:F0} health"); Assert.True(damage is > 120 and < 800, $"{c.name}: {damage:F0} damage"); } log.WriteLine(string.Join("\n", Foes().Where(f => f.C.high < 65).Select(f => (f.C.name, S: Wild.Strength(f.C, f.B, 60, false))).OrderBy(x => x.S.Health).Select(x => $"{x.name} {x.S.Health:F0} / {x.S.Damage:F0}"))); }

    /// <summary>With the real numbers of the bosses and of the heroes as they begin: what a boss announces takes a good part of a full bar, but no single blow is the end of anybody.</summary>
    [RpgTheory] [InlineData("Warrior")] [InlineData("Paladin")] [InlineData("Shaman")] [InlineData("Mage")] [InlineData("Priest")] public void No_single_blow_of_a_boss_kills_and_the_announced_ones_count(string who)
    {
        var hero = Calling.New(who, "Test"); hero.Level = 62; var sheet = hero.Sheet(); foreach (int kind in new[] { 17306, 17308, 17537, 17536, 17381, 17380, 17377 })
        {
            var b = Breeds.All[kind]; float damage = Wild.Strength(kinds[kind], b, 62, true).Item3; var all = b.Moves.Where(m => m.Power > 0).Select(m => (m, Share: damage * m.Power * b.Weight(m) * 1.1f * (1 - (m.School == School.Steel ? sheet.Mitigation : sheet.Mitigation * .5f)) / sheet.Most, Big: b.Weight(m) == Tune.BossBig)).OrderByDescending(x => x.Share).ToArray();
            log.WriteLine($"{who} {b.Name}: {string.Join(", ", all.Take(4).Select(x => $"{x.m.Name} {x.Share:P0}"))}; ordinary at most {all.Where(x => !x.Big).Max(x => x.Share):P0}"); Assert.All(all, x => Assert.True(x.Share < .8f, $"{b.Name}, {x.m.Name}: {x.Share:P0} of the {who}")); Assert.True(all.Where(x => x.Big).Max(x => x.Share) > .15f, b.Name); Assert.True(all.Where(x => x.Big).Max(x => x.Share) > all.Where(x => !x.Big).Max(x => x.Share) * 1.5f, b.Name);
        }
    }
    // ───────────── quests ─────────────
    static Dictionary<int, Quest> Quests() => JsonSerializer.Deserialize<Dictionary<int, Quest>>(File.ReadAllText(Path.Combine(Data.Game, "quests.json")))!; static JsonElement Doc(string n) => JsonDocument.Parse(File.ReadAllText(Path.Combine(Data.Game, n + ".json"))).RootElement;
    /// <summary>Everything a quest can want has to be somewhere: somebody stands there, carries it, or an errand brings it.</summary>
    [RpgFact] public void Every_goal_of_every_quest_can_be_had()
    {
        var stand = Doc("spawns").EnumerateArray().Select(x => x.GetProperty("kind").GetInt32()).ToHashSet(); foreach (var e in Errand.All) stand.UnionWith(e.Who); foreach (var g in Errand.Guests) stand.Add(g.Kind); var objects = Doc("objects"); var there = objects.GetProperty("spawns").EnumerateArray().Select(x => x.GetProperty("kind").GetInt32()).ToHashSet(); var loot = Doc("loot"); var items = new HashSet<int>();
        void Table(string t, string id) { if (loot.GetProperty(t).TryGetProperty(id, out var l)) foreach (var r in l.EnumerateArray()) if (r.TryGetProperty("item", out var i)) items.Add(i.GetInt32()); } foreach (int k in stand) if (kinds.TryGetValue(k, out var c)) Table("creatures", c.loot.ToString()); foreach (int o in there) Table("objects", objects.GetProperty("kinds").GetProperty(o.ToString()).GetProperty("data")[1].GetInt32().ToString()); foreach (var c in Errand.Carried) items.Add(c.Item); foreach (var e in Errand.All) items.Add(e.Gives); foreach (var v in Errand.Sold) items.Add(v.Item);
        var credit = Doc("kinds").EnumerateObject().Where(k => stand.Contains(int.Parse(k.Name))).SelectMany(k => k.Value.GetProperty("credit").EnumerateArray().Select(c => c.GetInt32())).Concat(Errand.Same.Values).Concat(Errand.All.Select(e => e.Gives)).ToHashSet(); var log = new QuestLog(new Life(), Quests()); var bad = new List<string>();
        foreach (var q in log.All.Values)
        {
            foreach (var w in q.wants) { bool ok = w.kind switch { "item" => w.id == q.gives || items.Contains(w.id), "kill" => stand.Contains(w.id) || credit.Contains(w.id), "event" => Errand.All.Any(e => e.Quest == q.Id), _ => w.on == "object" ? there.Contains(w.id) : stand.Contains(w.id) }; if (!ok) bad.Add($"{q.Id} {q.title}: {w.kind} {w.id} {(w.kind == "item" ? Goods.Name(w.id) : "")}"); }
            foreach (var (who, end) in q.start.Select(x => (x, false)).Concat(q.end.Select(x => (x, true)))) { int id = ((JsonElement)who[1]).GetInt32(); string on = ((JsonElement)who[0]).GetString()!; if (!(on == "creature" ? stand.Contains(id) : on == "object" ? there.Contains(id) : items.Contains(id)) && !(Errand.First.Contains(q.Id) && !end)) { if ((end ? q.end : q.start).Length == 1) bad.Add($"{q.Id} {q.title}: {(end ? "taker" : "giver")} {on} {id}"); } }
        }
        Assert.True(bad.Count == 0, string.Join("\n", bad));
    }
    /// <summary>One hero takes and finishes everything there is, in whatever order it opens. Nothing may stay behind a door that never opens.</summary>
    [RpgTheory] [InlineData("Warrior")] [InlineData("Paladin")] [InlineData("Mage")] [InlineData("Shaman")] [InlineData("Priest")] public void One_hero_can_finish_everything(string c)
    {
        var life = new Life { Class = c }; var log = new QuestLog(life, Quests()); var dice = new Random(4); int count = 0; foreach (int f in Errand.First) Assert.Null(log.Take(log.All[f])); for (bool more = true; more;) { more = false; foreach (var q in log.All.Values.ToArray()) { if (!log.Has(q.Id) && (!log.Offered(q) || log.Take(q) is not null)) continue; foreach (var w in q.wants) for (int i = 0; i < w.count && !log.Ready(q); i++) switch (w.kind) { case "item": life.Add(w.id); break; case "kill": log.Killed(w.id, []); break; case "event": log.Happened(w.id); break; default: log.Used(w.on!, w.id); break; } life.Gear.Clear(); Assert.Null(log.Finish(q, q.choice.Length > 0 ? dice.Next(q.choice.Length) : -1, dice)); count++; more = true; } }
        var left = log.All.Values.Where(q => !log.Done(q.Id) && !(q.group > 0 && log.All.Values.Any(o => o != q && o.group == q.group && log.Done(o.Id)))).Select(q => $"{q.Id} {q.title} (needs {q.before}, level {q.min})").ToArray(); Assert.True(left.Length == 0, string.Join("\n", left)); Assert.InRange(life.Level, 62, 66); Assert.True(count > 130, count.ToString());
    }
    [RpgFact] public void What_people_say_fits_what_is_asked()
    {
        static Quest Q(params int[] n) => new("t", 60, 58, "both", 0, "", "", "", "", [.. n.Select((c, i) => new Want("kill", i + 1, c, null, null))], 0, 0, 0, 0, 0, 0, 0, [], [], false, 0, [], []);
        Assert.Equal("Bring me 4 beads. Four, no less!", QuestLog.Worded("Bring me 10 beads. Ten, no less!", Q(10))); Assert.Equal("Kill 7 peons and 3 overseers.", QuestLog.Worded("Kill 20 peons and 5 overseers.", Q(20, 5))); Assert.Equal("Kill 3 of them.", QuestLog.Worded("Kill 3 of them.", Q(3))); Assert.Equal("Ten years ago", QuestLog.Worded("Ten years ago", Q(1)));
    }
}
