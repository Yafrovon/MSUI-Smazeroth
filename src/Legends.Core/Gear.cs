using System.Text.Json.Serialization;
namespace Legends.Core;

/// <summary>An item as the database knows it, with everything it gives already turned into numbers by tools/zone.py. The keys of `stats` are WoW's own stat numbers, and `ap`, `sp`, `heal`, `mp5`.</summary>
public sealed record Base(string name, int cls, int sub, int display, int quality, int slot, int level, int need, int buy, int count, int sell, int stack, int classes, int races, int set, Dictionary<string, int> stats, float low, float high, int delay, int armor, int block, int[][] spells, int random, string? text, int quest)
{
    public Dictionary<string, int[]>? use { get; init; } [JsonIgnore] public int Id;
    public bool Gear => cls is 2 or 4 && Slots.Of(slot) != Slot.None; public bool Weapon => cls == 2; public bool TwoHanded => slot == 17; public bool Shield => slot == 14; public float Dps => delay > 0 ? (low + high) / 2 / (delay / 1000f) : 0; public bool Potion => cls == 0 && use is { Count: > 0 };
}
public enum Slot { None, Head, Neck, Shoulder, Back, Chest, Wrist, Hands, Waist, Legs, Feet, Ring, Ring2, Trinket, Trinket2, Main, Off, Ranged }
public static class Slots
{
    public static Slot Of(int kind) => kind switch { 1 => Slot.Head, 2 => Slot.Neck, 3 => Slot.Shoulder, 16 => Slot.Back, 5 or 20 => Slot.Chest, 9 => Slot.Wrist, 10 => Slot.Hands, 6 => Slot.Waist, 7 => Slot.Legs, 8 => Slot.Feet, 11 => Slot.Ring, 12 => Slot.Trinket, 13 or 17 or 21 => Slot.Main, 14 or 22 or 23 => Slot.Off, 15 or 25 or 26 or 28 => Slot.Ranged, _ => Slot.None };
    /// <summary>How much of an item's level its stats may come to, by where it is worn.</summary>
    public static float Share(int kind) => kind switch { 1 or 5 or 20 or 7 or 17 => .44f, 3 or 10 or 6 or 8 or 12 => .33f, 15 or 25 or 26 or 28 => .15f, _ => .25f };
}

/// <summary>The classes: what they begin with, what they may wear and which stat their blows come from.</summary>
public sealed record Calling(string Name, float Str, float Agi, float Sta, float Int, float Spi, float Health, bool Rage, bool Caster, int Armor, int[] Weapons, bool Shields, int Bit)
{
    /// <summary>Whoever fights close has to leave the enemy whenever the floor burns. What they lose by that they get back with harder blows.</summary>
    public float Blows { get; init; } = 1;
    public static readonly Dictionary<string, Calling> All = new[]
    {
        //                 Str  Agi  Sta  Int  Spi  life          armour weapon kinds (WoW's numbers)
        new Calling("Warrior", 120, 80, 110, 30, 45, 2450, true, false, 4, [0, 1, 4, 5, 6, 7, 8, 10, 13, 15], true, 1) { Blows = 1.35f },
        new Calling("Paladin", 105, 65, 100, 70, 75, 2400, false, false, 4, [0, 1, 4, 5, 6, 7, 8], true, 2) { Blows = .75f },
        new Calling("Mage", 30, 35, 45, 125, 120, 2740, false, true, 1, [7, 10, 15, 19], false, 128),
        new Calling("Shaman", 95, 60, 95, 90, 100, 2400, false, false, 3, [0, 1, 4, 5, 10, 13, 15], true, 64) { Blows = 1.3f },
        new Calling("Priest", 35, 40, 50, 120, 130, 2700, false, true, 1, [4, 10, 15, 19], false, 16),
        new Calling("Rogue", 90, 130, 85, 30, 40, 2350, false, false, 2, [4, 7, 13, 15], false, 8),
        new Calling("Hunter", 60, 130, 85, 60, 60, 2500, false, true, 3, [0, 1, 6, 7, 8, 10, 13, 15], false, 4),
        new Calling("Warlock", 35, 40, 65, 120, 115, 2720, false, true, 1, [7, 10, 15, 19], false, 256),
        new Calling("Druid", 85, 85, 90, 85, 95, 2420, false, false, 2, [4, 5, 10, 13, 15], false, 1024),
    }.ToDictionary(c => c.Name);
    /// <summary>What each class has on when it steps through the portal: the first dungeon set of WoW without its last pieces, and an honest weapon. The Paladin comes in the armour of a Field Marshal with the Grand Marshal's Battle Hammer. The second weapon lies in the bags.</summary>
    public static readonly Dictionary<string, int[]> Begins = new()
    {
        ["Warrior"] = [16730, 16731, 16732, 16733, 16734, 16735, 16736, 16737, 18348, 12602, 17076], ["Paladin"] = [16473, 16474, 16475, 16476, 16472, 16469, 16470, 16471, 18867, 20666, 12602], ["Mage"] = [16682, 16683, 16684, 16685, 16687, 16688, 16689, 18842],
        ["Shaman"] = [16666, 16667, 16668, 16669, 16670, 16671, 16672, 16673, 19104, 12602, 18531], ["Priest"] = [16690, 16691, 16692, 16694, 16695, 16696, 16697, 22335],
        ["Rogue"] = [16707, 16708, 16721, 16713, 16709, 16711, 16710, 16712, 13368, 13218], ["Hunter"] = [16677, 16679, 16674, 16680, 16678, 16675, 16681, 16676, 18680], ["Warlock"] = [16698, 16701, 16700, 16702, 16699, 16704, 16703, 16705, 13372], ["Druid"] = [16720, 16718, 16706, 16716, 16719, 16715, 16714, 16717, 13161],
    };
    /// <summary>Who may be what, as in WoW. The first is who stands there when the class is chosen.</summary>
    public static readonly Dictionary<string, string[]> Peoples = new() { ["Warrior"] = ["Human", "Orc", "Dwarf", "Night Elf", "Undead", "Tauren", "Gnome", "Troll", "Draenei"], ["Paladin"] = ["Human", "Dwarf", "Draenei", "Blood Elf"], ["Mage"] = ["Blood Elf", "Human", "Gnome", "Undead", "Troll", "Draenei"], ["Shaman"] = ["Orc", "Tauren", "Troll", "Draenei"], ["Priest"] = ["Undead", "Human", "Dwarf", "Night Elf", "Troll", "Draenei", "Blood Elf"], ["Rogue"] = ["Undead", "Human", "Orc", "Dwarf", "Night Elf", "Gnome", "Troll", "Blood Elf"], ["Hunter"] = ["Night Elf", "Orc", "Dwarf", "Tauren", "Troll", "Draenei", "Blood Elf"], ["Warlock"] = ["Orc", "Human", "Undead", "Gnome", "Blood Elf"], ["Druid"] = ["Tauren", "Night Elf"] };
    public static Life New(string cls, string name, string? race = null, string sex = "Male", int[]? look = null)
    {
        var l = new Life { Class = cls, Name = name, Race = race ?? Peoples[cls][0], Sex = sex, Look = look ?? [1, 1, 1, 1, 1] }; foreach (int id in Begins[cls]) { var b = Goods.All[id]; var i = new Item { Id = id, Stats = new(b.stats), New = false }; var s = Slots.Of(b.slot); if (cls == "Rogue" && s == Slot.Main && l.Worn.ContainsKey(s)) s = Slot.Off; if (l.Worn.ContainsKey(s)) l.Gear.Add(i); else l.Worn[s] = i; }
        if (cls is "Paladin" or "Shaman" && l.Worn[Slot.Main].Base.TwoHanded && l.Worn.Remove(Slot.Off, out var shield)) l.Gear.Add(shield); l.Add(3928, 40); if (!All[cls].Rage) l.Add(6149, 40); l.Add(21877, 12); return l;
    }
    public bool Wears(Base b) => b.Gear && (b.classes <= 0 || (b.classes & Bit) != 0) && (b.Weapon ? Weapons.Contains(b.sub) : b.slot is 2 or 11 or 12 or 16 or 23 || (b.sub == 6 ? Shields : b.sub is >= 1 and <= 4 && b.sub <= Armor)) && !(b.Weapon && Slots.Of(b.slot) == Slot.Ranged && b.sub != 19) && Slots.Of(b.slot) != Slot.Ranged;
    /// <summary>What a stat is worth to this class. Only decides which drops are likelier and which arrow the bags show.</summary>
    public float Worth(string stat) => stat switch { "4" or "ap" => Caster ? 0 : stat == "ap" ? .5f : 1, "3" => Caster ? .3f : .9f, "7" => .65f, "5" => Caster ? 1 : Rage ? 0 : .35f, "6" => Caster ? .6f : .4f, "sp" => Caster ? 1.1f : Rage ? 0 : .5f, "heal" => 0, "mp5" => Rage ? 0 : .9f, "18" or "21" or "30" => Caster ? .9f : 0, _ => Caster ? .4f : .9f };
}

/// <summary>One piece that somebody owns: a base and what was rolled on it.</summary>
public sealed class Item
{
    public int Id { get; set; } public int Tier { get; set; } public Dictionary<string, int> Stats { get; set; } = []; public float Edge { get; set; } = 1; public string? Of { get; set; } public bool New { get; set; } = true;
    public static readonly string[] Tiers = ["", "Improved", "of Power", "of Glory", "Legendary"]; [JsonIgnore] public Base Base => Goods.All[Id];
    /// <summary>The better of the real quality and what was rolled: a legendary roll glows orange, whatever it began as.</summary>
    [JsonIgnore] public int Quality => Tier == 4 ? 5 : Math.Min(4, Base.quality + (Tier == 3 ? 1 : 0));
    [JsonIgnore] public string Name { get { string n = Of is null ? Base.name : $"{Base.name} {Of}"; return Tier switch { 1 => "Improved " + n, 4 => "Legendary " + n, 2 or 3 => Of is null ? $"{n} {Tiers[Tier]}" : $"{(Tier == 2 ? "Powerful" : "Glorious")} {n}", _ => n }; } }
    [JsonIgnore] public float Dps => Base.Dps * Edge; [JsonIgnore] public int Price => (int)(Math.Max(Base.sell, 1) * (1 + Tier * .4f));
    public int Get(string stat) => Stats.GetValueOrDefault(stat);
    /// <summary>One number to compare two pieces for one class.</summary>
    public float Score(Calling c) => Stats.Sum(s => s.Value * c.Worth(s.Key)) + (Base.Weapon ? Dps * (c.Caster ? .7f : 2.2f) : 0) + Base.armor * Edge * .012f;
}

/// <summary>Every item there is. Filled once from the zone's data.</summary>
public static class Goods
{
    public static Dictionary<int, Base> All = []; public static string Name(int id) => All.TryGetValue(id, out var b) ? b.name : "#" + id;
    public static void Fill(Dictionary<int, Base> all) { foreach (var (id, b) in all) b.Id = id; All = all; }
}

/// <summary>
/// Rolls items. The ladder is that of the MSUI Lootifier: the real lines of an item always stay, and a better roll adds 10 to 20, 20 to 30, 30 to 45 or 55 to 75 percent of its stat budget, about half onto the lines that are there and half as a new one.
/// </summary>
public static class Forge
{
    static readonly (float Low, float High, float Edge)[] boost = [(0, 0, 1), (.10f, .20f, 1.08f), (.20f, .30f, 1.105f), (.30f, .45f, 1.215f), (.55f, .75f, 1.30f)];
    /// <summary>Of a hundred drops, how many are of which kind. Luck moves them upward.</summary>
    static readonly float[] odds = [46, 34, 13, 5.5f, 1.5f];
    static float Cost(string s) => s switch { "7" => .6667f, "ap" => .5f, "sp" => .86f, "heal" => .45f, "mp5" => 2, _ => 1 };
    static readonly (string Of, string A, string B)[] pairs = [("of the Bear", "4", "7"), ("of the Tiger", "4", "3"), ("of the Monkey", "3", "7"), ("of the Eagle", "5", "7"), ("of the Owl", "5", "6"), ("of the Falcon", "3", "5"), ("of the Boar", "4", "6"), ("of the Whale", "7", "6"), ("of the Wolf", "3", "6"), ("of the Gorilla", "4", "5")];
    static readonly string[] body = ["3", "4", "7", "31", "32", "36", "13", "14", "37"], mind = ["5", "6", "7", "18", "21", "30", "sp"];
    public static float Budget(Dictionary<string, int> s) => s.Sum(x => x.Value * Cost(x.Key));
    public static int Tier(Random dice, float luck = 0) { float sum = 0; var w = odds.Select((o, i) => o * MathF.Pow(1 + Math.Max(0, luck), i)).ToArray(); float roll = dice.NextSingle() * w.Sum(); for (int i = 0; i < w.Length; i++) if ((sum += w[i]) >= roll) return i; return 0; }
    public static Item Make(int id, Random dice, int tier = 0, Calling? forWhom = null)
    {
        var b = Goods.All[id]; var item = new Item { Id = id, Tier = b.Gear ? tier : 0, Stats = new(b.stats) }; if (!b.Gear) return item;
        // Pieces whose stats WoW decides when they drop have none in the database. They get a pair of the old names, fitting the class in seven of ten cases.
        if (item.Stats.Count == 0 && b.quality >= 2)
        {
            var from = forWhom is not null && dice.NextSingle() < .7f ? pairs.Where(p => forWhom.Worth(p.A) + forWhom.Worth(p.B) >= 1.2f).ToArray() : pairs; var p = from[dice.Next(from.Length)]; float have = b.level * Slots.Share(b.slot); item.Of = p.Of;
            foreach (var s in new[] { p.A, p.B }) item.Stats[s] = Math.Max(1, (int)MathF.Round(have / 2 / Cost(s)));
        }
        var (low, high, edge) = boost[item.Tier]; item.Edge = edge; if (item.Tier == 0) return item;
        float budget = Math.Max(4, Math.Max(Budget(item.Stats), b.level * Slots.Share(b.slot) * .5f)), more = Math.Max(1.5f * item.Tier, budget * (low + dice.NextSingle() * (high - low))), split = item.Stats.Count == 0 ? 0 : .3f + dice.NextSingle() * .4f;
        bool caster = item.Stats.Keys.Any(k => k is "5" or "sp" or "18" or "21" or "30" or "mp5"), steel = item.Stats.Keys.Any(k => k is "3" or "4" or "ap" or "31" or "32"); var fit = (caster && !steel ? mind : steel && !caster ? body : [.. body, .. mind]).Where(k => !item.Stats.ContainsKey(k)).Distinct().ToArray(); if (fit.Length == 0) split = 1;
        float lines = item.Stats.Keys.Sum(Cost); foreach (var k in item.Stats.Keys.ToArray()) item.Stats[k] += (int)MathF.Round(more * split * Cost(k) / lines / Cost(k)); if (split < 1) { var k = fit[dice.Next(fit.Length)]; item.Stats[k] = Math.Max(1, (int)MathF.Round(more * (1 - split) / Cost(k))); } return item;
    }
}

/// <summary>What all the stats of a hero come to. Everything a stat does stands here and is written on the character page in the same words.</summary>
public sealed class Sheet
{
    public float Str, Agi, Sta, Int, Spi, Power, Magic, Armor, Most, Pool, Hit, Speed, Crit, CritPower, Stagger, LifePerHit, ManaPerHit, ParryWindow, DodgeRefill, Guard, Mitigation, BlockShare, Regen; public int Level; public string Weapon = "";
    public static float Scale(int level) => 1 + (level - 60) * .035f;
    public static Sheet Of(Calling c, int level, IEnumerable<Item> worn, Func<string, float>? perk = null)
    {
        perk ??= _ => 0; var all = worn.ToArray(); float S(params string[] k) => k.Sum(x => all.Sum(i => (float)i.Get(x))); int up = level - 60; var main = all.FirstOrDefault(i => i.Base.Weapon && Slots.Of(i.Base.slot) == Slot.Main); bool two = main?.Base.TwoHanded == true; float every = 1 + perk("all stats");
        var s = new Sheet { Level = level, Str = (c.Str + up * (c.Caster ? .6f : 2.6f) + S("4")) * (every + perk("strength")), Agi = (c.Agi + up * (c.Caster ? .7f : 1.7f) + S("3")) * (every + perk("agility")), Sta = (c.Sta + up * 2.2f + S("7")) * (every + perk("stamina")), Int = (c.Int + up * (c.Caster ? 2.7f : 1) + S("5")) * (every + perk("intellect")), Spi = (c.Spi + up * (c.Caster ? 2.5f : 1.1f) + S("6")) * (every + perk("spirit")) };
        s.Power = s.Str * 2 + S("ap"); s.Magic = s.Int * .5f + S("sp"); s.Armor = (all.Sum(i => i.Base.armor * i.Edge) + S("armor") + s.Agi * 2) * (1 + perk("armor")); s.Most = MathF.Round((c.Health + up * 170 + s.Sta * 10 + S("1")) * (1 + perk("health"))); s.Pool = c.Rage ? 100 + perk("rage pool") : MathF.Round(c.Caster ? 220 + s.Int + up * 12 : 260 + s.Int * 1.1f + up * 10);
        float dps = main?.Dps ?? 18; s.Weapon = main?.Name ?? "Bare hands"; float off = c.Caster ? s.Magic / 7 : s.Power / 14 + (c.Rage ? 0 : s.Magic / 18); s.Hit = (dps + off) * (two && !c.Caster ? 2.49f : 2.12f) * (1 + perk("damage")) * c.Blows * Tune.Heroic;
        // Working values. A rating point is worth less with every level, as in WoW.
        float r = 1 / Scale(level); s.Speed = Math.Clamp(1 + Math.Max(0, s.Agi - (c.Caster ? 40 : 110)) * .0009f + S("36", "30", "28") * .0011f * r + perk("speed"), 1, 1.4f); s.Crit = Math.Clamp((c.Caster ? .10f : .06f) + s.Agi * .00055f + S("32", "21", "19") * .0009f * r + perk("crit"), 0, .6f); s.CritPower = Tune.CritPower + perk("crit power");
        s.Stagger = (1 + Math.Max(0, s.Str - 150) / 500) * (1 + S("31", "18", "37", "16") * .005f * r + perk("stagger")); s.LifePerHit = s.Spi * .10f * (1 + perk("life per hit")); s.ManaPerHit = (c.Caster ? Tune.ManaPerHit : 19) + s.Spi * .03f; s.Regen = Tune.ManaBack + S("mp5") * .35f + s.Spi * .01f;
        s.ParryWindow = Tune.ParryWindow + Math.Min(.12f, S("14") * .0015f * r) + perk("parry window"); s.DodgeRefill = Tune.DodgeRefill / (1 + Math.Min(.6f, S("13") * .008f * r) + perk("dodge refill")); s.BlockShare = Math.Min(.97f, (all.Any(i => i.Base.Shield) ? Tune.ShieldBlock : Tune.WeaponBlock) + S("15") * .0012f * r + perk("block"));
        s.Mitigation = s.Armor / (s.Armor + 14000 * Scale(level)) + Math.Min(.12f, S("12", "35") * .0008f * r); return s;
    }
}
