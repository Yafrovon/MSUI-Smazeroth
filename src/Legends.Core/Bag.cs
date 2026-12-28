using System.Text.Json; using System.Text.Json.Serialization;
namespace Legends.Core;

/// <summary>Level, money and everything the hero carries. This is what a saved game holds.</summary>
public sealed class Life
{
    public string Class { get; set; } = "Warrior"; public string Name { get; set; } = "Hero"; /// <summary>Which people, which of the two bodies, and skin, face, hair, its colour and what else is on the face.</summary>
    public string Race { get; set; } = "Human"; public string Sex { get; set; } = "Male"; public int[] Look { get; set; } = [1, 3, 4, 2, 3]; public int Level { get; set; } = 60; public int Xp { get; set; } public int Gold { get; set; } = 25000; public int Points { get; set; } = 10; public Dictionary<Slot, Item> Worn { get; set; } = []; public List<Item> Gear { get; set; } = []; public Dictionary<int, int> Things { get; set; } = [];
    public Dictionary<string, int> Talents { get; set; } = []; /// <summary>Which skill ends which string, where the player has chosen. The key is the string.</summary>
    public Dictionary<string, string> Ends { get; set; } = []; public Dictionary<int, QuestState> Quests { get; set; } = []; public HashSet<int> Done { get; set; } = []; public HashSet<int> Opened { get; set; } = []; public HashSet<string> Flights { get; set; } = []; public HashSet<int> Felled { get; set; } = []; /// <summary>Which hints for beginners have been shown.</summary>
    public HashSet<string> Learned { get; set; } = [];
    public string Map { get; set; } = "hellfire"; public float[]? At { get; set; } public string Inn { get; set; } = "portal"; /// <summary>Where in a dungeon the hero may rest and wakes up: where the last boss fell.</summary>
    public float[]? Camp { get; set; } public double Played { get; set; } public int Track { get; set; } public int Version { get; set; } = 1; public DateTime Saved { get; set; } public int HealthPotion { get; set; } public int ManaPotion { get; set; }
    public const int Stack = 100, Room = 120, LastLevel = 70; [JsonIgnore] public Calling Calling => Calling.All[Class]; [JsonIgnore] public Action<int>? Rose;

    // ───────────── levels ─────────────
    /// <summary>WoW's own experience for each level from 60 on.</summary>
    static readonly int[] need = [494000, 517000, 550000, 587000, 632000, 684000, 745000, 815000, 895000, 988000]; public int Need => Level >= LastLevel ? int.MaxValue : need[Level - 60];
    public void Learn(int xp) { if (Level >= LastLevel) return; Xp += xp; while (Level < LastLevel && Xp >= Need) { Xp -= Need; Level++; Points += 2; Rose?.Invoke(Level); } if (Level >= LastLevel) Xp = 0; }
    /// <summary>Experience for one enemy, from WoW's rule for Outland. Kill counts in quests are cut to a third, so each one gives more.</summary>
    public int ForFoe(int level, bool elite, bool boss) { int b = Level * 5 + 235, d = level - Level; float k = d >= 0 ? b * (1 + .05f * Math.Min(d, 4)) : d > -9 ? b * (1 + d / 9f) : 0; return (int)(k * 2.6f * (boss ? 6 : elite ? 2 : 1)); }
    /// <summary>Experience for a quest, worked out backwards from the money WoW gives at level 70.</summary>
    public int ForQuest(int level, int money) { float full = money / (level >= 65 ? 6 : level == 64 ? 4.8f : level == 63 ? 3.6f : level == 62 ? 2.4f : level == 61 ? 1.2f : .6f); int over = Level - level; return (int)(full * (over <= 5 ? 1 : over == 6 ? .8f : over == 7 ? .6f : over == 8 ? .4f : over == 9 ? .2f : .1f)); }

    // ───────────── bags ─────────────
    public int Count(int id) => Things.GetValueOrDefault(id) + Gear.Count(g => g.Id == id);
    /// <summary>Puts something away. Gear takes a place each, everything else lies in stacks of a hundred. Says how many found room.</summary>
    public int Add(int id, int n = 1) { int have = Things.GetValueOrDefault(id), put = Math.Clamp(Stack - have, 0, n); if (put > 0) Things[id] = have + put; return put; }
    public bool Take(int id, int n = 1) { if (Count(id) < n) return false; int have = Things.GetValueOrDefault(id), from = Math.Min(have, n); if (from == have) Things.Remove(id); else Things[id] = have - from; for (int i = from; i < n; i++) Gear.Remove(Gear.First(g => g.Id == id)); return true; }
    public bool Add(Item i) { if (Gear.Count >= Room) return false; Gear.Add(i); return true; }
    public IEnumerable<Item> Wearing => Worn.Values;
    public Slot Fits(Item i) { var s = Slots.Of(i.Base.slot); float Now(Slot x) => Worn.TryGetValue(x, out var w) ? w.Score(Calling) : -1; return s == Slot.Ring && Now(Slot.Ring2) < Now(Slot.Ring) ? Slot.Ring2 : s == Slot.Trinket && Now(Slot.Trinket2) < Now(Slot.Trinket) ? Slot.Trinket2 : s; }
    public string? Wear(Item i, Slot? into = null)
    {
        if (!Calling.Wears(i.Base)) return "Your class cannot use this."; if (i.Base.need > Level) return $"Needs level {i.Base.need}."; var s = into ?? Fits(i); bool two = i.Base.TwoHanded, off = s == Slot.Off && Worn.TryGetValue(Slot.Main, out var m) && m.Base.TwoHanded; if (Gear.Count - 1 + (Worn.ContainsKey(s) ? 1 : 0) + (two && Worn.ContainsKey(Slot.Off) ? 1 : 0) + (off ? 1 : 0) > Room) return "Your bags are full.";
        Gear.Remove(i); void Off(Slot x) { if (Worn.Remove(x, out var old)) Gear.Add(old); } Off(s); if (two) Off(Slot.Off); if (off) Off(Slot.Main); Worn[s] = i; i.New = false; return null;
    }
    public string? Bare(Slot s) { if (!Worn.TryGetValue(s, out var i)) return null; if (s == Slot.Main) return "You need a weapon."; if (!Add(i)) return "Your bags are full."; Worn.Remove(s); return null; }
    /// <summary>How much better or worse a piece would make the hero. Counts what has to come off for it.</summary>
    public float Better(Item i) { if (!Calling.Wears(i.Base)) return float.NegativeInfinity; var s = Fits(i); float now = Worn.TryGetValue(s, out var w) ? w.Score(Calling) : 0; if (i.Base.TwoHanded && Worn.TryGetValue(Slot.Off, out var o)) now += o.Score(Calling); return i.Score(Calling) - now; }
    public Sheet Sheet(Func<string, float>? perk = null) => Core.Sheet.Of(Calling, Level, Wearing, perk);

    // ───────────── trading ─────────────
    public string? Buy(int id, int n) { long cost = Shop.Price(id) * (long)n; if (Gold < cost) return "You cannot afford that."; if (Goods.All[id].Gear) { if (Gear.Count + n > Room) return "Your bags are full."; for (int i = 0; i < n; i++) Gear.Add(new Item { Id = id, Stats = new(Goods.All[id].stats) }); } else { if (Count(id) + n > Stack) return $"You can carry {Stack} of these."; Add(id, n); } Gold -= (int)cost; return null; }
    public int Sell(Item i) { if (!Gear.Remove(i)) return 0; Gold += i.Price; return i.Price; }
    public int Sell(int id, int n) { n = Math.Min(n, Things.GetValueOrDefault(id)); if (n < 1) return 0; Take(id, n); int g = Goods.All[id].sell * n; Gold += g; return g; }

    // ───────────── potions ─────────────
    /// <summary>The potion a press drinks: the one chosen, or the weakest one that is there, so that the good ones last.</summary>
    public int Potion(string kind) { int chosen = kind == "health" ? HealthPotion : ManaPotion; if (chosen > 0 && Count(chosen) > 0) return chosen; return Things.Keys.Where(k => Goods.All.TryGetValue(k, out var b) && b.Potion && b.use!.ContainsKey(kind) && b.need <= Level).OrderBy(k => Goods.All[k].use![kind][0]).FirstOrDefault(); }
}
public sealed class QuestState { public int[] Have { get; set; } = []; public double Since { get; set; } }

/// <summary>Prices and what every general vendor of the zone has besides his real goods.</summary>
public static class Shop
{
    /// <summary>Potions are how the hero gets through a hard fight, so there have to be enough: every vendor with supplies has them. Copper each.</summary>
    public static readonly Dictionary<int, int> Potions = new() { [3928] = 900, [13446] = 4000, [22829] = 14000, [6149] = 700, [13444] = 3000, [22832] = 11000 };
    public static long Price(int id) => Potions.TryGetValue(id, out int p) ? p : Math.Max(1, Goods.All[id].buy / Math.Max(1, Goods.All[id].count));
}

/// <summary>What falls from whom.</summary>
public sealed class Loot(Dictionary<int, Loot.Line[]> creatures, Dictionary<int, Loot.Line[]> objects, Dictionary<int, Loot.Line[]> shared)
{
    public sealed record Line(int item, int @ref, float chance, bool quest, int group, int low, int high, int times);
    public Dictionary<int, Line[]> Creatures => creatures; public Dictionary<int, Line[]> Objects => objects; public Dictionary<int, Line[]> Shared => shared;
    IEnumerable<(int Item, float Chance)> Flat(Line[] lines, float k = 1, int deep = 0) { foreach (var l in lines) { if (l.quest) continue; float c = l.chance <= 0 ? 100f / Math.Max(1, lines.Count(x => x.group == l.group && x.chance <= 0)) : l.chance; if (l.@ref > 0) { if (deep < 4 && shared.TryGetValue(l.@ref, out var s)) foreach (var x in Flat(s, k * c / 100, deep + 1)) yield return x; } else yield return (l.item, k * c); } }
    static Base[]? pool; static int seen; /// <summary>Pieces that are only given for honour in battlegrounds: they lie nowhere.</summary>
    static readonly System.Text.RegularExpressions.Regex Honor = new("^(Senior |First |Master )?Sergeant|Knight-|Lieutenant|Marshal\'s|Blood Guard|Stone Guard|Centurion|Legionnaire|Champion\'s|Warlord\'s|Gladiator|Defiler|Highlander|Outrider|Frostwolf|Stormpike|Sentinel\'s|Warsong|Arathor|^General\'s (Silk|Leather|Mail|Plate|Dragonhide|Chain)", System.Text.RegularExpressions.RegexOptions.Compiled);
    /// <summary>One ordinary enemy in eight drops a piece of gear; an elite and a boss always do. Real drops of that enemy come first, otherwise something of the right level. `luck` comes from the style of the fight.</summary>
    public List<Item> Gear(int table, int level, bool elite, bool boss, Calling who, float luck, Random dice)
    {
        var got = new List<Item>(); int n = boss ? 3 : elite ? 1 : dice.NextSingle() < .125f * (1 + luck * .5f) ? 1 : 0; if (n == 0) return got; var real = creatures.TryGetValue(table, out var t) ? Flat(t).Where(x => Goods.All.TryGetValue(x.Item, out var b) && b.Gear && b.quality is >= 2 and <= 4).ToArray() : [];
        for (int i = 0; i < n; i++)
        {
            int id = 0; bool own = dice.NextSingle() < (boss ? .85f : .5f); if (real.Length > 0 && own) { var fit = real.Where(x => dice.NextSingle() < .35f || who.Wears(Goods.All[x.Item])).ToArray(); if (fit.Length == 0) fit = real; float sum = fit.Sum(x => MathF.Pow(x.Chance, .6f)), roll = dice.NextSingle() * sum; foreach (var x in fit) if ((roll -= MathF.Pow(x.Chance, .6f)) <= 0) { id = x.Item; break; } }
            if (id == 0) { int q = boss ? 3 : elite && dice.NextSingle() < .3f ? 3 : dice.NextSingle() < .06f ? 3 : 2; id = Random(level, q, dice.NextSingle() < .75f ? who : null, dice); } if (id > 0) got.Add(Forge.Make(id, dice, Math.Max(boss ? 1 : 0, Forge.Tier(dice, luck + (boss ? .8f : elite ? .3f : 0))), who));
        }
        return got;
    }
    public static int Random(int level, int quality, Calling? who, Random dice) { if (pool is null || seen != Goods.All.Count) { seen = Goods.All.Count; pool = [.. Goods.All.Values.Where(b => b.Gear && b.quality is 2 or 3 && b.need is >= 55 and <= 66 && b.sell >= 1500 && !Honor.IsMatch(b.name))]; } var fit = pool.Where(b => b.quality == quality && b.need <= level && b.need >= level - 4 && (who is null || who.Wears(b) && (b.Weapon || b.slot is 2 or 11 or 12 or 16 or 23 || b.sub == 6 || b.sub == who.Armor))).ToArray(); return fit.Length == 0 ? quality > 2 ? Random(level, 2, who, dice) : 0 : fit[dice.Next(fit.Length)].Id; }
    /// <summary>What a quest wants of this enemy. Real chances are for a game with other players, so nothing is rarer here than two in five.</summary>
    public IEnumerable<int> Wanted(int table, Func<int, bool> wanted, Random dice) { if (!creatures.TryGetValue(table, out var t)) yield break; foreach (var l in t) if (l.@ref == 0 && wanted(l.item) && dice.NextSingle() * 100 < Math.Max(40, l.chance)) yield return l.item; }
    /// <summary>Cloth, leather, motes and the like: they pay for talents.</summary>
    public IEnumerable<int> Stuff(int table, Random dice) { if (!creatures.TryGetValue(table, out var t)) yield break; int n = 0; foreach (var (item, chance) in Flat(t)) if (n < 2 && Goods.All.TryGetValue(item, out var b) && b.cls is 7 or 0 or 3 or 5 && b.quality is >= 1 and <= 3 && !(b.cls == 0 && !b.Potion) && dice.NextSingle() * 100 < chance) { n++; yield return item; } }
    public static int Coins(int level, bool elite, bool boss, Random dice) => (int)((level - 45) * 22 * (.7f + .6f * dice.NextSingle()) * (boss ? 40 : elite ? 3 : 1));
}

/// <summary>Saved games. A new file is written beside the old one and only then takes its place, so a crash never costs a game.</summary>
public static class Saves
{
    static readonly JsonSerializerOptions how = new() { WriteIndented = false, Converters = { new JsonStringEnumConverter() } }; public static string Write(Life l) => JsonSerializer.Serialize(l, how); public static Life Read(string text) => JsonSerializer.Deserialize<Life>(text, how) ?? throw new InvalidDataException("empty");
    public static void Keep(string folder, int slot, Life l) { Directory.CreateDirectory(folder); l.Saved = DateTime.UtcNow; string f = Path.Combine(folder, $"hero{slot}.json"); File.WriteAllText(f + ".new", Write(l)); if (File.Exists(f)) File.Replace(f + ".new", f, f + ".old"); else File.Move(f + ".new", f); }
    /// <summary>Reads a slot. If the file is broken, the one before it is used.</summary>
    public static Life? Open(string folder, int slot) { string f = Path.Combine(folder, $"hero{slot}.json"); foreach (var x in new[] { f, f + ".old" }) try { if (File.Exists(x)) return Read(File.ReadAllText(x)); } catch (Exception e) when (e is JsonException or InvalidDataException or IOException) { } return null; }
}
