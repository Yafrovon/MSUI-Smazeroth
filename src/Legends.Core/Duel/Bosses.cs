using Legends.Core;
namespace Legends.Duel;

/// <summary>One thing a boss does: from how near to how far it makes sense (between the two bodies), how long until it comes again, from which part of the fight on, and what follows at once.</summary>
public sealed record Feat(Attack What, float Near, float Far, float Wait) { public int From; public float Weight = 1; public string? Then, Say; /* only as the second half of something else */ public bool Follow; }

/// <summary>
/// A boss of the campaign. `Look` is the client's number for its body, `Tall` how high it stands here in yards: a hero is about two. `Bars` is how many full bars of a hero's health it has.
/// A `Fixed` one never leaves its place. Its fight is about the ground: one moves around what it does.
/// </summary>
public sealed record Boss(string Key, string Name, string Place, int Act, int Look)
{
    public float Tall = 4.6f, Girth = 1.3f, Bars = 5, Might = 1, Pace = .66f, Keep = .8f, /* how little it rests between two moves */ Haste = 1; /// <summary>A second body of the client out of which it rises.</summary>
    public int Under; /// <summary>How much larger it is drawn than its height says, and which parts of the client's model are left out: a pillar of light around it, a pool below it.</summary>
    public float Grown = 1; public string[] Sheds = []; public bool Fixed; string? room; /// <summary>Where it lives. Most rooms are named after whoever does.</summary>
    public string Realm { get => room ?? Key; init => room = value; } public string Title = ""; /// <summary>The weapons it has in WoW, right hand first.</summary>
    public int[] Held => Bosses.Arms.GetValueOrDefault(Key, []); public string[] Cries = []; public Feat[] Feats = [];
    /// <summary>Whether somebody has already made its fight.</summary>
    public bool Ready => Feats.Length > 0;
}

/// <summary>Seven acts, one for every tier of armour from 0 to 6, and in them every raid of the game at least once.</summary>
public static partial class Bosses
{
    public static readonly (string Name, string Text)[] Acts =
    [
        ("Old Dungeons", "Azeroth's old strongholds, one lord after the other."), ("The Molten Core", "Under Blackrock Mountain, and in the jungle of Zul'Gurub."), ("Dragons and Old Gods", "Onyxia, Blackwing Lair and the sands of Ahn'Qiraj."), ("Naxxramas", "The dead city in the sky."),
        ("Through the Dark Portal", "Heroic Outland, Karazhan, Gruul and Magtheridon."), ("Coilfang and the Tempest", "Serpentshrine Cavern and Tempest Keep."), ("The Black Temple", "Zul'Aman, Mount Hyjal, Illidan and the Sunwell."),
    ];
    /// <summary>Who holds what, as the game has it. Whoever is not in here has no weapon there either, or it is part of the body.</summary>
    public static readonly Dictionary<string, int[]> Arms = new()
    {
        ["vancleef"] = [2179, 2147], ["arugal"] = [6322], ["herod"] = [7612], ["thaurissan"] = [11369], ["gandling"] = [13622], ["rivendare"] = [2181], ["drakkisath"] = [12755], ["lucifron"] = [10614], ["majordomo"] = [12063], ["mandokir"] = [13316], ["broodlord"] = [12403], ["veklor"] = [21796],
        ["faerlina"] = [23743], ["attumen"] = [11591], ["magtheridon"] = [28365], ["kazzak"] = [13623], ["leotheras"] = [30208, 30209], ["vashj"] = [23481, 31325], ["zuljin"] = [33975], ["azgalor"] = [32924], ["gorefiend"] = [32507], ["illidan"] = [32632, 32633],
    };
    static readonly string[] Chop = ["Attack2H", "Attack1H", "AttackUnarmed"], Back = ["Attack2HL", "AttackOff", "Attack1H", "AttackUnarmed"], Great = ["Special2H", "Special1H", "Attack2H", "Attack1H", "AttackUnarmed"], Spin = ["Whirlwind", "SpellCastOmni"], Roar = ["BattleRoar", "EmoteRoar", "SpellCastOmni", "SpellCastDirected"], Hand = ["SpellCastDirected", "SpellCast", "AttackUnarmed"], Sky = ["SpellCastOmni", "SpellCastArea", "SpellCastDirected"], Stomp = ["DragonStomp", "SpellCastOmni", "Special1H", "AttackUnarmed"], Ride = ["Run", "Special1H"], Stab = ["Attack1HPierce", "Special1H", "Attack1H", "AttackUnarmed"];
    const float Deg = MathF.PI / 180;
    static Attack Hit(string name, Way way, float lead, float rest, float damage, float reach, float arc, string[] clip) => new(name, way, lead, rest, damage, reach, arc, clip) { Heavy = damage > 9, Stun = damage > 9 ? .55f : .38f, Push = damage > 9 ? 8 : 4, Crush = damage > 9 ? 30 : 14, Chip = .12f, High = 3 };
    static Attack Floor(string name, School school, float lead, float rest, float damage, string[] clip, params Patch[] ground) => new(name, Way.Floor, lead, rest, damage, 40, 360, clip) { School = school, Ground = ground, Heavy = true, Stun = .5f, Up = 6, Away = 5, Spell = null };
    static Patch[] Wider(Patch[] p, float reach) => [.. p.Select(x => x with { Reach = reach })]; static Patch[] Waves(int many, float reach) => [.. Grounds.Shock(many, reach).Select(x => x with { Warn = .8f })];

    static Boss[]? all; /// <summary>Put together when somebody first asks, because the words the fights are written in have to be there before.</summary>
    public static Boss[] All => all ??= [.. Everybody().Select(b => Fights.TryGetValue(b.Key, out var f) ? f(b) : b).Select(b => Measured.TryGetValue(b.Key, out var m) ? b with { Might = m.Might, Haste = m.Haste, Bars = m.Bars } : b)];
    static Boss[] Everybody() =>
    [
        // ───── 1: tier 0 ─────
        new("vancleef", "Edwin VanCleef", "The Deadmines", 1, 2029), new("arugal", "Archmage Arugal", "Shadowfang Keep", 1, 2353),
        new("herod", "Herod", "Scarlet Monastery", 1, 2041)
        {
            Title = "The Scarlet Champion", Realm = "monastery", Tall = 4.4f, Girth = 1.15f, Bars = 4.4f, Pace = .74f, Cries = ["Blades of Light!", "You will not leave this armory!"], Feats =
            [
                new(Hit("Cleave", Way.Swing, .55f, .16f, 9, 4.6f, 120, Chop), 0, 2.6f, .5f) { Weight = 2, Then = "Backswing" }, new(Hit("Backswing", Way.Swing, .40f, .55f, 9, 4.6f, 130, Back), 0, 9, 0) { Follow = true },
                new(Hit("Overhead chop", Way.Cone, .80f, .75f, 19, 6.8f, 46, Great) with { Up = 7, Away = 6, Low = true, Crush = 60 }, 0, 4, 5) { Weight = 1.2f },
                new(Hit("Rushing Charge", Way.Rush, .75f, .70f, 16, 19, 60, Great) with { Speed = 25, Up = 6, Away = 10 }, 3.5f, 30, 6) { Weight = 2.4f },
                new(Hit("Whirlwind", Way.Round, 1.0f, 1.7f, 9, 3.7f, 360, Spin) with { Count = 7, Gap = .40f, Walks = true, Up = 5, Away = 9 }, 0, 9, 14) { Weight = 2, Say = "Blades of Light!" },
                new(Floor("Splitting blow", School.Steel, .5f, .9f, 18, Great, Grounds.Split(3, 38)), 1, 20, 12) { From = 1, Weight = 2 },
                new(Floor("Shock waves", School.Steel, .45f, 1.5f, 15, Stomp, Waves(3, 22)), 0, 20, 13) { From = 1, Weight = 1.6f },
                new(Hit("Second charge", Way.Rush, .45f, .8f, 16, 19, 60, Great) with { Speed = 27, Up = 6, Away = 10 }, 0, 40, 9) { From = 2, Weight = 2 },
            ],
        },
        new("theradras", "Princess Theradras", "Maraudon", 1, 12292), new("thaurissan", "Emperor Dagran Thaurissan", "Blackrock Depths", 1, 8807), new("gandling", "Darkmaster Gandling", "Scholomance", 1, 11070),
        new("rivendare", "Baron Rivendare", "Stratholme", 1, 10729)
        {
            Title = "Lord of the Dead City", Realm = "stratholme", Tall = 5.4f, Girth = 1.6f, Bars = 5.2f, Might = 1.18f, Pace = .80f, Cries = ["Rise, and hold them for me!", "I have died before. You have not."], Feats =
            [
                new(Hit("Runeblade", Way.Swing, .55f, .20f, 9, 5, 110, Chop), 0, 2.8f, .5f) { Weight = 2, Then = "Backhand cut" }, new(Hit("Backhand cut", Way.Swing, .42f, .6f, 9, 5, 130, Back), 0, 9, 0) { Follow = true },
                new(Hit("Ride down", Way.Rush, .85f, .35f, 17, 24, 60, Great) with { Speed = 28, Up = 7, Away = 8 }, 3, 40, 7) { Weight = 2.4f, Then = "Ride back" }, new(Hit("Ride back", Way.Rush, .65f, .9f, 17, 24, 60, Great) with { Speed = 28, Up = 7, Away = 8 }, 0, 60, 0) { Follow = true },
                new(Floor("Hands of the dead", School.Shadow, .4f, .8f, 14, Hand, Grounds.Heels(5, 2.8f, .5f)), 2, 40, 9) { Weight = 2, Say = "Take hold of them." },
                new(Hit("Shadow Bolt", Way.Shot, .5f, .45f, 10, 34, 0, Hand) with { Speed = 20, Wide = .8f, Count = 3, Gap = .22f, School = School.Shadow, Spell = "Shadow Bolt" }, 6, 40, 6) { Weight = 1.6f },
                new(Floor("Death Pact", School.Shadow, .6f, 2.6f, 26, Sky, Grounds.Tide(3)), 0, 40, 18) { From = 1, Weight = 3, Say = "Nothing lives here but what I allow." },
                new(Floor("Unholy walls", School.Shadow, .6f, 2.2f, 19, Sky, Wider(Grounds.Walls(2), 24)), 0, 40, 17) { From = 2, Weight = 3 },
            ],
        },
        new("drakkisath", "General Drakkisath", "Upper Blackrock Spire", 1, 10115)
        {
            Title = "Right Hand of Nefarian", Realm = "spire", Tall = 5.6f, Girth = 1.9f, Bars = 6.0f, Might = 1.46f, Pace = .62f, Cries = ["For Lord Blackwing!", "Burn! All of you, burn!"], Feats =
            [
                new(Hit("Cleave", Way.Swing, .60f, .20f, 10, 5.6f, 130, Chop), 0, 3, .6f) { Weight = 2, Then = "Thrust" }, new(Hit("Thrust", Way.Cone, .55f, .6f, 14, 8.5f, 34, Stab) with { Push = 12 }, 0, 12, 0) { Follow = true },
                new(Hit("Tail sweep", Way.Round, .70f, .7f, 14, 5.4f, 360, Great) with { Up = 6, Away = 11, High = 1.2f, Low = true }, 0, 3, 7) { Weight = 1.5f },
                new(Floor("Conflagration", School.Fire, .5f, .8f, 15, Hand, Grounds.Heels(4, 3.6f, .62f, 2.6f)), 2, 40, 9) { Weight = 2 },
                new(Floor("Flame breath", School.Fire, .5f, 1.6f, 17, Hand, new Patch(Figure.Fan, 14) { Wide = 74 * Deg, Warn = 1.05f, Lasts = 1.2f }), 0, 13, 8) { Weight = 2 },
                new(Hit("Bull rush", Way.Rush, .85f, .8f, 18, 20, 60, Great) with { Speed = 24, Up = 6, Away = 10 }, 4, 40, 9) { Weight = 1.8f },
                new(Floor("Far fire, near fire", School.Fire, .6f, 2.4f, 20, Sky, Grounds.InAndOut()), 0, 40, 16) { From = 1, Weight = 3, Say = "The floor is mine!" },
                new(Floor("Burning plates", School.Fire, .6f, 2.6f, 19, Sky, Grounds.Plates(3)), 0, 40, 17) { From = 2, Weight = 3 },
            ],
        },
        // ───── 2: tier 1 ─────
        new("lucifron", "Lucifron", "Molten Core", 2, 13031), new("magmadar", "Magmadar", "Molten Core", 2, 10193), new("geddon", "Baron Geddon", "Molten Core", 2, 12129), new("golemagg", "Golemagg the Incinerator", "Molten Core", 2, 11986), new("majordomo", "Majordomo Executus", "Molten Core", 2, 12029), new("mandokir", "Bloodlord Mandokir", "Zul'Gurub", 2, 11288), new("hakkar", "Hakkar", "Zul'Gurub", 2, 15295),
        new("ragnaros", "Ragnaros", "Molten Core", 2, 11121)
        {
            Title = "The Firelord", Realm = "moltencore", Tall = 13, Girth = 11.2f, Bars = 6.4f, Might = 1.05f, Fixed = true, Cries = ["By fire be purged!", "Now for you, insects!"], Feats =
            [
                // The hammer always comes down where one stood. What it leaves behind is what one has to walk around.
                new(Floor("Sulfuras falls", School.Fire, .75f, .9f, 21, Great, new Patch(Figure.Lane, 34) { Wide = 5.4f, Warn = 1.25f, Lasts = 1.6f }), 0, 60, 4) { Weight = 2.4f },
                new(Floor("Wrath of Ragnaros", School.Fire, .7f, .9f, 20, Back, new Patch(Figure.Fan, 19) { Wide = 150 * Deg, Warn = 1.15f }) with { Up = 8, Away = 15 }, 0, 6.5f, 6) { Weight = 4, Say = "Taste the flames of Sulfuron!" },
                new(Floor("Magma blasts", School.Fire, .5f, .8f, 14, Hand, Grounds.Heels(6, 3.2f, .48f, 1.8f)), 2, 60, 7) { Weight = 2 },
                new(Hit("Lava burst", Way.Shot, .6f, .6f, 11, 60, 0, Hand) with { Speed = 21, Wide = 1, Count = 5, Gap = .24f, School = School.Fire, Spell = "Fireball" }, 7, 60, 7) { Weight = 1.8f },
                new(Floor("Lava rolls out", School.Fire, .6f, 2, 14, Great, Waves(3, 40)), 0, 60, 12) { Weight = 1.8f },
                new(Floor("Fire on every second stone", School.Fire, .7f, 2.4f, 17, Sky, [.. Wider(Grounds.Plates(4), 44).Select(p => p with { Wide = 5.2f })]), 0, 60, 19) { From = 1, Weight = 3 },
                new(Floor("Walls of fire", School.Fire, .7f, 2.6f, 20, Sky, [.. Wider(Grounds.Walls(3, 28), 40).Select(p => p with { Inner = 5, Speed = 8.4f, Gap = 26 * Deg, GapAt = p.GapAt * .22f })]), 0, 60, 19) { From = 1, Weight = 3, Say = "By fire be purged!" },
                new(Floor("The core rises", School.Fire, .8f, 3.2f, 28, Sky, Grounds.Tide(3)[0] with { Reach = 44, Hole = 3.4f, Warn = 2.5f, Lasts = 2.8f }), 0, 60, 24) { From = 2, Weight = 3, Say = "Come forth, my servants! Drown them!" },
            ],
        },
        // ───── 3: tier 2 ─────
        new("onyxia", "Onyxia", "Onyxia's Lair", 3, 8570), new("vaelastrasz", "Vaelastrasz the Corrupt", "Blackwing Lair", 3, 13992), new("broodlord", "Broodlord Lashlayer", "Blackwing Lair", 3, 14308), new("chromaggus", "Chromaggus", "Blackwing Lair", 3, 14367), new("nefarian", "Nefarian", "Blackwing Lair", 3, 11380), new("ossirian", "Ossirian the Unscarred", "Ruins of Ahn'Qiraj", 3, 15432), new("veklor", "Emperor Vek'lor", "Temple of Ahn'Qiraj", 3, 15778), new("cthun", "C'Thun", "Temple of Ahn'Qiraj", 3, 15556) { Fixed = true },
        // ───── 4: tier 3 ─────
        new("azuregos", "Azuregos", "Azshara", 4, 11460), new("anubrekhan", "Anub'Rekhan", "Naxxramas", 4, 15931), new("faerlina", "Grand Widow Faerlina", "Naxxramas", 4, 15940), new("patchwerk", "Patchwerk", "Naxxramas", 4, 16174), new("thaddius", "Thaddius", "Naxxramas", 4, 16137), new("sapphiron", "Sapphiron", "Naxxramas", 4, 16033), new("kelthuzad", "Kel'Thuzad", "Naxxramas", 4, 15945),
        // ───── 5: tier 4 ─────
        new("kargath", "Warchief Kargath Bladefist", "The Shattered Halls, heroic", 5, 19799), new("aeonus", "Aeonus", "The Black Morass, heroic", 5, 20510), new("murmur", "Murmur", "Shadow Labyrinth, heroic", 5, 18839) { Fixed = true }, new("attumen", "Attumen the Huntsman", "Karazhan", 5, 16040), new("curator", "The Curator", "Karazhan", 5, 16958), new("malchezaar", "Prince Malchezaar", "Karazhan", 5, 19274), new("gruul", "Gruul the Dragonkiller", "Gruul's Lair", 5, 18698), new("magtheridon", "Magtheridon", "Magtheridon's Lair", 5, 18527),
        // ───── 6: tier 5 ─────
        new("kazzak", "Doom Lord Kazzak", "Hellfire Peninsula", 6, 17887), new("hydross", "Hydross the Unstable", "Serpentshrine Cavern", 6, 20162), new("leotheras", "Leotheras the Blind", "Serpentshrine Cavern", 6, 20514), new("vashj", "Lady Vashj", "Serpentshrine Cavern", 6, 20748), new("alar", "Al'ar", "Tempest Keep", 6, 18945), new("voidreaver", "Void Reaver", "Tempest Keep", 6, 18951), new("kaelthas", "Kael'thas Sunstrider", "Tempest Keep", 6, 20023),
        // ───── 7: tier 6 ─────
        new("zuljin", "Zul'jin", "Zul'Aman", 7, 21899), new("winterchill", "Rage Winterchill", "Mount Hyjal", 7, 17444), new("azgalor", "Azgalor", "Mount Hyjal", 7, 18526), new("archimonde", "Archimonde", "Mount Hyjal", 7, 20939), new("gorefiend", "Teron Gorefiend", "Black Temple", 7, 21262), new("shahraz", "Mother Shahraz", "Black Temple", 7, 21252), new("illidan", "Illidan Stormrage", "Black Temple", 7, 21135), new("brutallus", "Brutallus", "Sunwell Plateau", 7, 22711), new("felmyst", "Felmyst", "Sunwell Plateau", 7, 22838), new("kiljaeden", "Kil'jaeden", "Sunwell Plateau", 7, 23200) { Fixed = true },
    ];
    public static Boss Of(string key) => All.First(b => b.Key == key); public static IEnumerable<Boss> In(int act) => All.Where(b => b.Act == act);
}
