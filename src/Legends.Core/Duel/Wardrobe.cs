using System.Text.Json.Serialization;
using Legends.Core;
namespace Legends.Duel;

/// <summary>What somebody wears into a fight: eight pieces in the order of `Wardrobe.Places`, then what is in the hands.</summary>
public sealed record Outfit(int Tier, string Name, int[] Armour, int[] Arms);

/// <summary>
/// The sets of the game from plain cloth up to tier 6, for every class that can be played. Tier 4 and 5 have five pieces in WoW; belt, boots and bracers come from the same raids.
/// In a duel they are only looks. In the campaign every piece makes its wearer a little stronger.
/// </summary>
public static class Wardrobe
{
    public static readonly string[] Places = ["Head", "Shoulders", "Chest", "Belt", "Legs", "Boots", "Bracers", "Gloves"];
    public const int Tiers = 7, Pieces = 8;
    static readonly Dictionary<string, Outfit[]> all = new()
    {
        ["Warrior"] =
        [
            new(-1, "Banded mail", [9842, 9836, 9840, 9841, 10409, 9837, 9839], [2520, 2446]), new(0, "Battlegear of Valor", [16731, 16733, 16730, 16736, 16732, 16734, 16735, 16737], [15806, 12602]), new(1, "Battlegear of Might", [16866, 16868, 16865, 16864, 16867, 16862, 16861, 16863], [18348, 19348]), new(2, "Battlegear of Wrath", [16963, 16961, 16966, 16960, 16962, 16965, 16959, 16964], [19352, 19349]),
            new(3, "Dreadnaught's Battlegear", [22418, 22419, 22416, 22422, 22417, 22420, 22423, 22421], [23577, 23043]), new(4, "Warbringer Battlegear", [29021, 29023, 29019, 30032, 29022, 30031, 30057, 29020], [28749, 28606]), new(5, "Destroyer Battlegear", [30120, 30122, 30118, 30915, 30121, 32268, 30861, 30119], [30058, 28825]), new(6, "Onslaught Battlegear", [30972, 30979, 30975, 34546, 30977, 34569, 34441, 30969], [30874, 32375]),
        ],
        ["Paladin"] =
        [
            new(-1, "Jazeraint mail", [9904, 9897, 9901, 9903, 9895, 9896, 9900], [2525]), new(0, "Lightforge Armor", [16727, 16729, 16726, 16723, 16728, 16725, 16722, 16724], [18717]), new(1, "Lawbringer Armor", [16854, 16856, 16853, 16858, 16855, 16859, 16857, 16860], [17182]), new(2, "Judgement Armor", [16955, 16953, 16958, 16952, 16954, 16957, 16951, 16956], [19357]),
            new(3, "Redemption Armor", [22428, 22429, 22425, 22431, 22427, 22430, 22424, 22426], [22798]), new(4, "Justicar Battlegear", [29073, 29075, 29071, 29965, 29074, 30027, 32515, 29072], [28800]), new(5, "Crystalforge Battlegear", [30131, 30133, 30129, 30897, 30132, 32243, 30862, 30130], [30090]), new(6, "Lightbringer Battlegear", [30989, 30997, 30990, 34485, 30993, 34561, 34431, 30982], [32332]),
        ],
        ["Shaman"] =
        [
            new(-1, "Thick scale", [15553, 15546, 15549, 15551, 15544, 15545, 15548], [766, 2446]), new(0, "The Elements", [16667, 16669, 16666, 16673, 16668, 16670, 16671, 16672], [22315, 12602]), new(1, "The Earthfury", [16842, 16844, 16841, 16838, 16843, 16837, 16840, 16839], [17105, 19348]), new(2, "The Ten Storms", [16947, 16945, 16950, 16944, 16946, 16949, 16943, 16948], [19360, 19349]),
            new(3, "The Earthshatterer", [22466, 22467, 22464, 22470, 22465, 22468, 22471, 22469], [23056, 22819]), new(4, "Cyclone Harness", [29040, 29043, 29038, 30044, 29042, 30043, 30047, 29039], [28771, 28754]), new(5, "Cataclysm Harness", [30190, 30194, 30185, 32276, 30192, 32242, 30869, 30189], [30108, 30882]), new(6, "Skyshatter Harness", [31015, 31024, 31018, 34545, 31021, 34567, 34439, 31011], [32500, 30909]),
        ],
        ["Priest"] =
        [
            new(-1, "Elder's cloth", [7367, 7369, 7370, 7368, 7354, 7355, 7366], [854]), new(0, "Vestments of the Devout", [16693, 16695, 16690, 16696, 16694, 16691, 16697, 16692], [13249]), new(1, "Vestments of Prophecy", [16813, 16816, 16815, 16817, 16814, 16811, 16819, 16812], [18608]), new(2, "Vestments of Transcendence", [16921, 16924, 16923, 16925, 16922, 16919, 16926, 16920], [19356]),
            new(3, "Vestments of Faith", [22514, 22515, 22512, 22518, 22513, 22516, 22519, 22517], [22589]), new(4, "Incarnate Regalia", [29058, 29060, 29056, 30036, 29059, 30035, 32516, 29057], [28604]), new(5, "Avatar Regalia", [30161, 30163, 30159, 30895, 30162, 30885, 30871, 30160], [32344]), new(6, "Absolution Regalia", [31064, 31070, 31065, 34528, 31067, 34563, 34434, 31061], [32374]),
        ],
        ["Rogue"] =
        [
            new(-1, "Forest leather", [4709, 3055, 6382, 3056, 3057, 3202, 3058], [2139, 2137]), new(0, "Shadowcraft Armor", [16707, 16708, 16721, 16713, 16709, 16711, 16710, 16712], [13368, 13218]), new(1, "Nightslayer Armor", [16821, 16823, 16820, 16827, 16822, 16824, 16825, 16826], [18805, 17071]), new(2, "Bloodfang Armor", [16908, 16832, 16905, 16910, 16909, 16906, 16911, 16907], [18816, 19346]),
            new(3, "Bonescythe Armor", [22478, 22479, 22476, 22482, 22477, 22480, 22483, 22481], [22802, 22804]), new(4, "Netherblade", [29044, 29047, 29045, 28750, 29046, 28545, 28514, 29048], [28768, 28524]), new(5, "Deathmantle", [30146, 30149, 30144, 30106, 30148, 30060, 29966, 30145], [30103, 29962]), new(6, "Slayer's Armor", [31027, 31030, 31028, 34558, 31029, 34575, 34448, 31026], [32837, 32838]),
        ],
        ["Hunter"] =
        [
            new(-1, "Battleforge mail", [6597, 6592, 6594, 6596, 6590, 6591, 6595], [2506]), new(0, "Beaststalker Armor", [16677, 16679, 16674, 16680, 16678, 16675, 16681, 16676], [18680]), new(1, "Giantstalker Armor", [16846, 16848, 16845, 16851, 16847, 16849, 16850, 16852], [17069]), new(2, "Dragonstalker Armor", [16939, 16937, 16942, 16936, 16938, 16941, 16935, 16940], [18713]),
            new(3, "Cryptstalker Armor", [22438, 22439, 22436, 22442, 22437, 22440, 22443, 22441], [22811]), new(4, "Demon Stalker Armor", [29081, 29084, 29082, 28656, 29083, 28746, 28454, 29085], [28772]), new(5, "Rift Stalker Armor", [30141, 30143, 30139, 30046, 30142, 30045, 30026, 30140], [30105]), new(6, "Gronnstalker's Armor", [31003, 31006, 31004, 34549, 31005, 34570, 34443, 31001], [32336]),
        ],
        ["Warlock"] =
        [
            new(-1, "Ivycloth", [9796, 9791, 9799, 9797, 9792, 9793, 9795], [1159]), new(0, "Dreadmist Raiment", [16698, 16701, 16700, 16702, 16699, 16704, 16703, 16705], [13372]), new(1, "Felheart Raiment", [16808, 16807, 16809, 16806, 16810, 16803, 16804, 16805], [19884]), new(2, "Nemesis Raiment", [16929, 16932, 16931, 16933, 16930, 16927, 16934, 16928], [21273]),
            new(3, "Plagueheart Raiment", [22506, 22507, 22504, 22510, 22505, 22508, 22511, 22509], [22630]), new(4, "Voidheart Raiment", [28963, 28967, 28964, 28654, 28966, 28670, 28515, 28968], [28658]), new(5, "Corruptor Raiment", [30212, 30215, 30214, 30064, 30213, 30050, 30870, 30211], [33494]), new(6, "Malefic Raiment", [31051, 31054, 31052, 34541, 31053, 34564, 34436, 31050], [34337]),
        ],
        ["Druid"] =
        [
            new(-1, "Rigid leather", [15116, 15118, 15110, 15117, 15111, 15112, 15115], [5393]), new(0, "Wildheart Raiment", [16720, 16718, 16706, 16716, 16719, 16715, 16714, 16717], [13161]), new(1, "Cenarion Raiment", [16834, 16836, 16833, 16828, 16835, 16829, 16830, 16831], [20069]), new(2, "Stormrage Raiment", [16900, 16902, 16897, 16903, 16901, 16898, 16904, 16899], [20581]),
            new(3, "Dreamwalker Raiment", [22490, 22491, 22488, 22494, 22489, 22492, 22495, 22493], [22632]), new(4, "Malorne Harness", [29098, 29100, 29096, 28655, 29099, 28752, 28453, 29097], [28782]), new(5, "Nordrassil Harness", [30228, 30230, 30222, 30042, 30229, 30041, 30062, 30223], [30021]), new(6, "Thunderheart Harness", [31039, 31048, 31042, 34556, 31044, 34573, 34444, 31034], [30883]),
        ],
        ["Mage"] =
        [
            new(-1, "Sorcerer's cloth", [22068, 22069, 22062, 22067, 22064, 22063, 22066], [2527]), new(0, "Magister's Regalia", [16686, 16689, 16688, 16685, 16687, 16682, 16683, 16684], [13937]), new(1, "Arcanist Regalia", [16795, 16797, 16798, 16802, 16796, 16800, 16799, 16801], [18842]), new(2, "Netherwind Regalia", [16914, 16917, 16916, 16818, 16915, 16912, 16918, 16913], [19356]),
            new(3, "Frostfire Regalia", [22498, 22499, 22496, 22502, 22497, 22500, 22503, 22501], [22589]), new(4, "Aldor Regalia", [29076, 29079, 29077, 30038, 29078, 30037, 29918, 29080], [28633]), new(5, "Tirisfal Regalia", [30206, 30210, 30196, 32256, 30207, 32239, 32270, 30205], [29988]), new(6, "Tempest Regalia", [31056, 31059, 31057, 34557, 31058, 34574, 34447, 31055], [30908]),
        ],
    };
    /// <summary>What a weapon or shield is in WoW's numbers. The client does not say it; how it is held depends on it.</summary>
    static readonly Dictionary<int, int> sorts = new() { [2520] = 7, [15806] = 7, [18348] = 7, [19352] = 7, [23577] = 7, [28749] = 7, [30058] = 4, [30874] = 7, [2525] = 5, [18717] = 5, [17182] = 5, [19357] = 5, [22798] = 5, [28800] = 5, [30090] = 5, [32332] = 5, [766] = 4, [22315] = 4, [17105] = 4, [19360] = 4, [23056] = 4, [28771] = 4, [30108] = 4, [32500] = 4, [854] = 10, [13249] = 10, [18608] = 10, [19356] = 10, [22589] = 10, [28604] = 10, [32344] = 10, [32374] = 10, [2527] = 10, [13937] = 10, [18842] = 10, [28633] = 10, [29988] = 10, [30908] = 10,
        [2139] = 15, [2137] = 15, [13368] = 15, [13218] = 15, [18805] = 15, [17071] = 15, [18816] = 15, [19346] = 15, [22802] = 15, [22804] = 15, [28768] = 15, [28524] = 15, [30103] = 15, [29962] = 15, [32837] = 7, [32838] = 7, [2506] = 2, [18680] = 2, [17069] = 2, [18713] = 2, [22811] = 2, [28772] = 2, [30105] = 2, [32336] = 2,
        [1159] = 10, [13372] = 10, [19884] = 10, [21273] = 10, [22630] = 10, [28658] = 10, [33494] = 10, [34337] = 10, [5393] = 10, [13161] = 10, [20069] = 10, [20581] = 10, [22632] = 10, [28782] = 10, [30021] = 10, [30883] = 10 };
    public static int Sort(int item) => sorts.GetValueOrDefault(item, 0); public static Outfit Of(string cls, int tier) => all[cls].First(o => o.Tier == tier); public static bool Has(string cls) => all.ContainsKey(cls);
    /// <summary>Everything that has to be taken out of the client for it, with what the bosses hold.</summary>
    public static IEnumerable<int> Everything => all.Values.SelectMany(l => l).SelectMany(o => o.Armour.Concat(o.Arms)).Concat(Bosses.All.SelectMany(b => b.Held)).Distinct();
    /// <summary>What is worn when so many pieces of a set have been won: those, and below them the last whole set.</summary>
    public static int[] Worn(string cls, int tier, int pieces)
    {
        var top = Of(cls, tier); if (tier < 0 || pieces >= Pieces) return [.. top.Armour, .. top.Arms]; var under = Of(cls, tier - 1); int[] low = tier == 0 ? [0, .. under.Armour] : under.Armour; return [.. Enumerable.Range(0, Pieces).Select(i => i < pieces ? top.Armour[i] : low[i]).Where(i => i > 0), .. pieces * 2 >= Pieces ? top.Arms : under.Arms];
    }
}

/// <summary>How far somebody has come with one class: which bosses are down, and at what strength.</summary>
public sealed class Road
{
    /// <summary>The name of a boss, and the hardest way in which it was beaten: 0 easy, 1 normal, 2 hard.</summary>
    public Dictionary<string, int> Down { get; set; } = []; public Dictionary<string, float> Best { get; set; } = []; public int Tries { get; set; }
    [JsonIgnore] public int Count => Down.Count;
    public static Boss[] Act(int act) => [.. Bosses.In(act).Where(b => b.Ready)];
    /// <summary>An act is open when the one before it is done. Acts of which nothing is made yet stand in nobody's way.</summary>
    public bool Open(int act) => act == 1 || Act(act).Length > 0 && Enumerable.Range(1, act - 1).All(Done); public bool Done(int act) => Act(act).All(b => Down.ContainsKey(b.Key));
    /// <summary>One boss after the other. Whoever is beaten can be fought again at any time.</summary>
    public bool Open(Boss b) => b.Ready && Open(b.Act) && (Down.ContainsKey(b.Key) || Act(b.Act).TakeWhile(x => x != b).All(x => Down.ContainsKey(x.Key)));
    /// <summary>How many pieces of a tier are won. Each boss of an act gives its share, the last one the rest.</summary>
    public int Pieces(int tier) { if (tier < 0) return Wardrobe.Pieces; var act = Act(tier + 1); if (act.Length == 0) return 0; int beaten = act.Count(b => Down.ContainsKey(b.Key)); return beaten * Wardrobe.Pieces / act.Length; }
    /// <summary>The best tier of which anything is won, and how many pieces of it.</summary>
    [JsonIgnore] public (int Tier, int Pieces) Wears { get { for (int t = Wardrobe.Tiers - 1; t >= 0; t--) if (Pieces(t) is > 0 and var n) return (t, n); return (-1, Wardrobe.Pieces); } }
    /// <summary>Which sets may be worn in a duel: whole ones only.</summary>
    public bool Owns(int tier) => tier < 0 || Pieces(tier) >= Wardrobe.Pieces;
    /// <summary>What the armour does in the campaign: harder blows, and less that hurts. A whole tier is worth a tenth of the first and a twentieth of the second.</summary>
    [JsonIgnore] public float Force { get { var (t, n) = Wears; return t < 0 ? 1 : 1 + .10f * (t + (float)n / Wardrobe.Pieces); } } [JsonIgnore] public float Takes { get { var (t, n) = Wears; return t < 0 ? 1 : 1 / (1 + .055f * (t + (float)n / Wardrobe.Pieces)); } }
    /// <summary>A boss is beaten. Says which pieces are new.</summary>
    public (int Tier, int From, int To) Beat(Boss b, int how, float seconds) { int t = b.Act - 1, from = Pieces(t); Down[b.Key] = Math.Max(how, Down.GetValueOrDefault(b.Key, -1)); if (!Best.TryGetValue(b.Key, out float was) || seconds < was) Best[b.Key] = seconds; return (t, from, Pieces(t)); }
}
