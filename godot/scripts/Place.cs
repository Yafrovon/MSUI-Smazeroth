using Godot;
using Legends.Core;
namespace Legends;

/// <summary>One of the worlds the hero can be in: the open zone or a dungeon.</summary>
public sealed record Realm(string Name, string Title, int Map, bool Dungeon, float[] Start, float Turn, float View, Color Sky, /* how far away the piece of map may lie that holds the building one stands in */ float Near = 90)
{
    /// <summary>Several rooms can lie in one and the same piece of the client.</summary>
    public string? Pack; public string Folder => Pack ?? Name; /// <summary>The piece of the map that brings the building along, where that is not the one the room lies in.</summary>
    public (int Col, int Row)? Hold; /// <summary>How far above and below the start its floor may lie. Under the open sky more than between walls.</summary>
    public float Rise = 3.2f, Drop = 9.8f;
    public static readonly Dictionary<string, Realm> All = new Realm[]
    {
        new("hellfire", "Hellfire Peninsula", 530, false, [-248.1f, 935, 84.4f], 1.571f, 420, new(.42f, .21f, .15f)),
        new("ramparts", "Hellfire Ramparts", 543, true, [-1355.2f, 1641.1f, 68.2f], .669f, 340, new(.42f, .21f, .15f)),
        new("bloodfurnace", "The Blood Furnace", 542, true, [-4, 14.6f, -44.8f], 4.889f, 260, new(.10f, .07f, .05f)),
        new("nagrand", "Nagrand Arena", 559, true, [4055.5f, 2919.7f, 13.6f], 0, 420, new(.62f, .44f, .34f)),
        new("bladesedge", "Blade's Edge Arena", 562, true, [6238.9f, 262.9f, 1.2f], 0, 420, new(.32f, .28f, .40f)),
        new("lordaeron", "Ruins of Lordaeron", 572, true, [1285.8f, 1645.9f, 35.6f], 0, 420, new(.16f, .20f, .22f)),
        // The rooms of the campaign. A boss stands where the client's own server puts it.
        new("monastery", "Scarlet Monastery", 189, true, [1965.1f, -431.6f, 6.3f], 0, 480, new(.12f, .07f, .06f), 460) { Drop = 3.2f },
        new("stratholme", "Stratholme", 329, true, [4035.8f, -3336.3f, 115.1f], 0, 480, new(.20f, .10f, .06f), 460) { Drop = 3.2f },
        new("spire", "Upper Blackrock Spire", 229, true, [34.8f, -285.3f, 111.1f], 0, 300, new(.12f, .05f, .03f)) { Drop = 3.2f },
        new("moltencore", "The Molten Core", 409, true, [838.5f, -829.8f, -232], 0, 420, new(.22f, .07f, .02f)) { Rise = 3.6f, Drop = 3.2f },
        // And one for every other boss, named after whoever lives there.
        new("vancleef", "The Deadmines", 36, true, [-87.4f, -819.9f, 39.3f], 0, 200, new(.05f, .06f, .08f), 90) { Pack = "deadmines" },
        new("arugal", "Shadowfang Keep", 33, true, [-76.8f, 2152.4f, 155.8f], 0, 200, new(.06f, .07f, .13f), 90) { Pack = "shadowfang" },
        new("theradras", "Maraudon", 349, true, [27.9f, 83.2f, -124.5f], 0, 480, new(.12f, .09f, .16f), 460) { Pack = "maraudon" },
        new("thaurissan", "Blackrock Depths", 230, true, [1380.2f, -831.6f, -87.6f], 0, 480, new(.13f, .06f, .03f), 460) { Pack = "depths" },
        new("gandling", "Scholomance", 289, true, [180.7f, -9.4f, 75.6f], 0, 200, new(.07f, .09f, .08f), 90) { Pack = "scholomance" },
        new("lucifron", "The Molten Core", 409, true, [1000.2f, -955.4f, -179.6f], 0, 480, new(.22f, .07f, .02f), 460) { Pack = "moltencore" },
        new("magmadar", "The Molten Core", 409, true, [1144.6f, -1020.5f, -185.7f], 0, 480, new(.22f, .07f, .02f), 460) { Pack = "moltencore" },
        new("geddon", "The Molten Core", 409, true, [747.5f, -981.7f, -178.4f], 0, 480, new(.22f, .07f, .02f), 460) { Pack = "moltencore" },
        new("golemagg", "The Molten Core", 409, true, [793.2f, -998.3f, -206.8f], 0, 480, new(.22f, .07f, .02f), 460) { Pack = "moltencore" },
        new("majordomo", "The Molten Core", 409, true, [758, -1176.7f, -118.6f], 0, 480, new(.22f, .07f, .02f), 460) { Pack = "moltencore" },
        new("mandokir", "Zul'Gurub", 309, true, [-12196.3f, -1948.4f, 130.4f], 0, 480, new(.3f, .4f, .36f), 90) { Pack = "zulgurub", Hold = (34, 54) },
        new("hakkar", "Zul'Gurub", 309, true, [-11787.4f, -1649.3f, 54.1f], 0, 480, new(.26f, .2f, .18f), 90) { Pack = "zulgurub" },
        new("onyxia", "Onyxia's Lair", 249, true, [-20, -214, -86.7f], 0, 480, new(.14f, .06f, .05f), 460) { Pack = "onyxia" },
        new("vaelastrasz", "Blackwing Lair", 469, true, [-7483.8f, -1016, 408.7f], 0, 200, new(.12f, .05f, .05f), 90) { Pack = "blackwing" },
        new("broodlord", "Blackwing Lair", 469, true, [-7573.9f, -1035.2f, 449.2f], 0, 200, new(.12f, .05f, .05f), 90) { Pack = "blackwing" },
        new("chromaggus", "Blackwing Lair", 469, true, [-7515.3f, -1029.6f, 476.7f], 0, 200, new(.12f, .06f, .05f), 90) { Pack = "blackwing" },
        new("nefarian", "Blackwing Lair", 469, true, [-7545, -1245, 476.8f], 0, 480, new(.16f, .08f, .06f), 90) { Pack = "blackwing", Hold = (33, 46) },
        new("ossirian", "Ruins of Ahn'Qiraj", 509, true, [-9343, 1932, 85.6f], 0, 480, new(.62f, .46f, .28f), 90) { Pack = "ruins" },
        new("veklor", "Temple of Ahn'Qiraj", 531, true, [-8874.1f, 1204.7f, -104.2f], 0, 200, new(.12f, .1f, .05f), 90) { Pack = "temple", Hold = (28, 48) },
        new("cthun", "Temple of Ahn'Qiraj", 531, true, [-8579, 1986, 100.4f], 0, 200, new(.13f, .07f, .12f), 90) { Pack = "temple" },
        new("azuregos", "Azshara", 1, true, [2622.2f, -5977.9f, 100.8f], 0, 480, new(.6f, .42f, .34f), 90) { Pack = "azshara", Rise = 22, Drop = 14 },
        new("anubrekhan", "Naxxramas", 533, true, [3285, -3476, 287.1f], 0, 200, new(.05f, .09f, .07f), 90) { Pack = "naxxramas", Hold = (38, 26) },
        new("faerlina", "Naxxramas", 533, true, [3353.2f, -3620.6f, 261.2f], 0, 200, new(.05f, .09f, .07f), 90) { Pack = "naxxramas", Hold = (38, 26) },
        new("patchwerk", "Naxxramas", 533, true, [3308.5f, -3232.1f, 294.2f], 0, 200, new(.06f, .1f, .05f), 90) { Pack = "naxxramas", Hold = (38, 26) },
        new("thaddius", "Naxxramas", 533, true, [3508, -2931.3f, 303], 0, 200, new(.06f, .09f, .11f), 90) { Pack = "naxxramas", Hold = (38, 26) },
        new("sapphiron", "Naxxramas", 533, true, [3521.5f, -5234.9f, 137.6f], 0, 200, new(.08f, .12f, .17f), 90) { Pack = "naxxramas" },
        new("kelthuzad", "Naxxramas", 533, true, [3716.4f, -5106.4f, 141.3f], 0, 200, new(.06f, .08f, .16f), 90) { Pack = "naxxramas" },
        new("kargath", "The Shattered Halls", 540, true, [231.2f, -83.6f, 5], 0, 480, new(.16f, .07f, .05f), 460) { Pack = "shattered" },
        new("aeonus", "The Black Morass", 269, true, [-2085, 7125, 30], 0, 480, new(.16f, .22f, .2f), 90) { Pack = "morass" },
        new("murmur", "Shadow Labyrinth", 555, true, [-157.9f, -440, 17.1f], 0, 480, new(.1f, .07f, .15f), 460) { Pack = "labyrinth" },
        new("attumen", "Karazhan", 532, true, [-11126.3f, -1929.1f, 49.3f], 0, 200, new(.1f, .09f, .15f), 90) { Pack = "karazhan" },
        new("curator", "Karazhan", 532, true, [-11196.2f, -1873, 153.6f], 0, 200, new(.1f, .09f, .15f), 90) { Pack = "karazhan" },
        new("malchezaar", "Karazhan", 532, true, [-10926.3f, -2011.5f, 275.7f], 0, 480, new(.12f, .09f, .24f), 90) { Pack = "karazhan" },
        new("gruul", "Gruul's Lair", 565, true, [239.9f, 359.1f, -4.7f], 0, 480, new(.12f, .08f, .06f), 460) { Pack = "gruul" },
        new("magtheridon", "Magtheridon's Lair", 544, true, [-18.7f, 2.2f, -0.3f], 0, 480, new(.15f, .06f, .05f), 460) { Pack = "magtheridon" },
        new("kazzak", "Hellfire Peninsula", 530, true, [943.5f, 2269.8f, 306.7f], 0, 480, new(.42f, .21f, .15f), 90) { Pack = "doom", Rise = 22, Drop = 14 },
        new("hydross", "Serpentshrine Cavern", 548, true, [-239.8f, -366.5f, -0.7f], 0, 480, new(.05f, .13f, .17f), 460) { Pack = "serpentshrine" },
        new("leotheras", "Serpentshrine Cavern", 548, true, [376.5f, -438.6f, 29.6f], 0, 480, new(.05f, .13f, .17f), 460) { Pack = "serpentshrine" },
        new("vashj", "Serpentshrine Cavern", 548, true, [30, -922.4f, 43], 0, 480, new(.05f, .14f, .19f), 460) { Pack = "serpentshrine" },
        new("alar", "Tempest Keep", 550, true, [331, 0.01f, -2.4f], 0, 480, new(.16f, .1f, .22f), 460) { Pack = "tempest" },
        new("voidreaver", "Tempest Keep", 550, true, [423.3f, 408, 14.9f], 0, 480, new(.14f, .1f, .22f), 460) { Pack = "tempest" },
        new("kaelthas", "Tempest Keep", 550, true, [770, -0.5f, 48.7f], 0, 480, new(.18f, .1f, .2f), 460) { Pack = "tempest" },
        new("zuljin", "Zul'Aman", 568, true, [120, 705, 45.1f], 0, 480, new(.34f, .42f, .4f), 90) { Pack = "zulaman" },
        new("winterchill", "Mount Hyjal", 534, true, [5012, -1763, 1325], 0, 480, new(.22f, .28f, .36f), 90) { Pack = "hyjal", Rise = 22, Drop = 14 },
        new("azgalor", "Mount Hyjal", 534, true, [5495, -2690, 1481], 0, 480, new(.32f, .22f, .18f), 90) { Pack = "hyjal", Rise = 22, Drop = 14 },
        new("archimonde", "Mount Hyjal", 534, true, [5603.8f, -3445.3f, 1576.6f], 0, 480, new(.22f, .3f, .3f), 90) { Pack = "hyjal", Rise = 22, Drop = 14 },
        new("gorefiend", "The Black Temple", 564, true, [575, 401, 191], 0, 200, new(.08f, .11f, .09f), 90) { Pack = "blacktemple", Hold = (30, 32) },
        new("shahraz", "The Black Temple", 564, true, [945.3f, 170, 196], 0, 200, new(.14f, .07f, .1f), 90) { Pack = "blacktemple", Hold = (30, 32) },
        new("illidan", "The Black Temple", 564, true, [676, 305, 353.2f], 0, 480, new(.1f, .18f, .12f), 90) { Pack = "blacktemple", Hold = (30, 32) },
        new("brutallus", "Sunwell Plateau", 580, true, [1463.8f, 611.5f, 21.6f], 0, 480, new(.46f, .38f, .3f), 90) { Pack = "sunwell" },
        new("felmyst", "Sunwell Plateau", 580, true, [1470, 590, 21.6f], 0, 480, new(.24f, .34f, .26f), 90) { Pack = "sunwell" },
        new("kiljaeden", "Sunwell Plateau", 580, true, [1698.4f, 628, 28.2f], 0, 480, new(.24f, .17f, .14f), 90) { Pack = "sunwell" },
    }.ToDictionary(r => r.Name);
    public static Realm Of(int map) => All.Values.First(r => r.Map == map);
}

/// <summary>Somebody who belongs somewhere, with or without a body at the moment.</summary>
public sealed class Spot { public required Data.Spawn Spawn; public required Creature Who; public int Kind; public Vector3 At; public FoeBody? Foe; public FolkBody? Folk; public double Back = -1; public bool Only, /* stands there and takes no part yet */ Held; public int Display; public Vector3[] Path = []; public int[]? While; }
public sealed class Lying { public required Data.Lies Lies; public required Data.Thing What; public Vector3 At; public ThingBody? Body; public double Back = -1; }

/// <summary>Who and what is in the world around the hero. Only what is near has a body; everything else is a line in a list.</summary>
public sealed class Place(Realm realm)
{
    public readonly Realm Realm = realm; public readonly List<Spot> Spots = []; public readonly List<Lying> Lying = []; public (Vector3 At, float Turn) Start => (new(Realm.Start[0], Realm.Start[1], Realm.Start[2]), Realm.Turn); double look; const float Far = 92, Gone = 128, Again = 420;
    static int[] Held(Creature c) => [.. c.held.Select(h => Cast.Items.TryGetValue(h, out var i) ? i.kind : 13)];
    public static Breed BreedOf(int kind, bool only) => Wild.For(kind, Data.Kinds[kind], Held(Data.Kinds[kind]), only);
    public void Fill(Game g)
    {
        var count = Data.Spawns.GroupBy(s => s.kind).ToDictionary(x => x.Key, x => x.Count());
        void Add(Data.Spawn s, int[]? when = null) { var c = Data.Kinds[s.kind]; if (c.side == "mark" || c.type == 8 && c.npc == 0 && s.guid % 3 != 0 || Stage.Later.Contains(s.kind) || c.displays.Length == 0) return; int d = c.displays[s.guid % c.displays.Length]; if (!Cast.Known(d)) { d = c.displays.FirstOrDefault(Cast.Known); if (d == 0) return; } Spots.Add(new() { Spawn = s, Who = c, Kind = s.kind, At = g.Local(s.at[0], s.at[1], s.at[2]), Only = count.GetValueOrDefault(s.kind) == 1, Display = d, Path = [.. s.path.Select(p => g.Local(p[0], p[1], p[2]))], While = when }); }
        foreach (var s in Data.Spawns.Where(s => s.map == Realm.Map && Data.Kinds.ContainsKey(s.kind))) Add(s); if (Realm.Map == 530) foreach (var x in Errand.Guests) Add(new(-x.Kind, x.Kind, 530, [x.X, x.Y, x.Z], x.Turn, 0, 0, []), x.While);
        foreach (var o in Data.Lying.Where(o => o.map == Realm.Map)) { var k = Data.Things[o.kind]; if (ThingBody.Matters(k)) Lying.Add(new() { Lies = o, What = k, At = g.Local(o.at[0], o.at[1], o.at[2]) }); }
        GD.Print($"[place] {Realm.Title}: {Spots.Count(s => s.Who.side == "foe")} enemies, {Spots.Count(s => s.Who.side != "foe")} others, {Lying.Count} things");
    }
    /// <summary>Puts an enemy into the world that no list knows: called by a quest or by a boss.</summary>
    public FoeBody Add(Game g, int kind, Vector3 at, float yaw, int seed, Vector3[] path, Spot? spot = null)
    {
        var c = Data.Kinds[kind]; bool only = spot?.Only ?? false; var b = BreedOf(kind, only || spot is null && c.rank == 0 && Errand.All.Any(e => e.How is "call" or "turn" && e.Who.Contains(kind) && e.Count == 1)); var (level, health, damage) = Wild.Strength(c, b, g.Me.Rules.Life.Level, Realm.Dungeon); var f = new FoeBody(c, spot?.Display ?? c.displays.FirstOrDefault(Cast.Known), new Foe(kind, b, health, damage * Math.Clamp(c.swing / 1.7f, .85f, 1.15f), seed) { Level = level }, at, yaw, path) { Spot = spot }; g.Foes.Add(f); g.World.AddChild(f); return f;
    }
    /// <summary>Bodies are made one after the other as the hero comes near, and taken away far behind. At most one each frame, so that walking stays smooth.</summary>
    double guests; public void Wake(Game g)
    {
        var me = g.Me.GlobalPosition; double now = g.Clock; if (now < look) return; look = now + (g.Foes.Count == 0 ? 0 : .03); Spot? next = null, soon = null; float least = Far, sooner = Far; var life = g.Me.Rules.Life;
        // Whoever was called and then left behind is gone.
        foreach (var f in g.Foes.ToArray()) if (f.Spot is null && !Realm.Dungeon && !f.Rules.Dead && f.GlobalPosition.DistanceTo(me) > 75) { g.Foes.Remove(f); f.QueueFree(); }
        foreach (var s in Spots)
        {
            float dx = s.At.X - me.X, dz = s.At.Z - me.Z; if (Math.Abs(dx) > Gone + 90 || Math.Abs(dz) > Gone + 90) { if (s.Foe is null && s.Folk is null) continue; } float far = s.Foe is { } f ? f.GlobalPosition.DistanceTo(me) : s.Folk is { } o ? o.GlobalPosition.DistanceTo(me) : MathF.Sqrt(dx * dx + dz * dz);
            if (s.Foe is { } foe) { if (foe.Gone) { g.Foes.Remove(foe); foe.QueueFree(); s.Foe = null; s.Back = now + (s.Only || Realm.Dungeon ? 1e9 : Again); } else if (far > Gone && !foe.Rules.Awake) { g.Foes.Remove(foe); foe.QueueFree(); s.Foe = null; } continue; }
            bool here = s.While is null || s.While.Any(q => g.Log.Has(q) || g.Asks("creature", s.Kind).Any(a => !a.End && a.Quest.Id == q && g.Log.Offered(a.Quest))); if (s.Folk is { } folk) { if (far > Gone || !here) { g.Folk.Remove(folk); folk.QueueFree(); s.Folk = null; } continue; }
            // Nobody comes back while the hero stands there and looks.
            if (!here || s.Back > now || s.Back > 0 && far < 45 || far >= least) continue; if (!Cast.Ready_(s.Display)) { if (far < sooner) { sooner = far; soon = s; } continue; } least = far; next = s;
        }
        if (soon is not null) Cast.Soon(soon.Display); else if (now > guests) { guests = now + 1; IEnumerable<int> who = Realm.Dungeon ? Realm.Name == "ramparts" ? [17537, 17536] : [17398] : Errand.All.Where(e => e.How is "call" or "rite" or "turn" && g.Log.Has(e.Quest)).SelectMany(e => e.Who.Take(2)); foreach (int k in who) if (Data.Kinds.TryGetValue(k, out var c)) Cast.Soon(c.displays.FirstOrDefault(Cast.Known), 1); }
        if (next is not null) { next.Back = -1; if (next.Who.side == "foe") { next.Foe = Add(g, next.Kind, next.At, next.Spawn.turn + Mathf.Pi, next.Spawn.guid, next.Path, next); next.Foe.Rules.Held = next.Held; next.Foe.Dress(); } else { next.Folk = new FolkBody(next); g.Folk.Add(next.Folk); g.World.AddChild(next.Folk); } return; }
        foreach (var l in Lying) { float far = new Vector2(l.At.X - me.X, l.At.Z - me.Z).Length(); if (l.Body is { } b) { if (far > Gone || b.Empty) { if (b.Empty) l.Back = now + 240; b.QueueFree(); g.Things.Remove(b); l.Body = null; } continue; } if (far > Far || l.Back > now || life.Opened.Contains(l.Lies.guid) || !g.Stage.Shows(l.Lies.kind)) continue; l.Body = new ThingBody(l); g.Things.Add(l.Body); g.World.AddChild(l.Body); return; }
    }
    /// <summary>Everybody back to where he belongs. After dying in a dungeon the beaten ones stay down, except for those who belong to the fight with a boss that still stands.</summary>
    public void Reset(Game g, bool fallen = false)
    {
        bool Stays(Spot s) => fallen && Realm.Dungeon && (s.Back > 0 || s.Foe is { } f && f.Rules.Dead) && !(s.Kind is 17380 or 17429 || s.Kind == 17398 && s.Spawn.at[0] > 400) && s.Kind is not (17377 or 17653 or 17306 or 17308 or 17517 or 17381); var down = Spots.Where(Stays).ToHashSet(); foreach (var f in g.Foes.ToArray()) { if (f.Spot is { } s) s.Foe = null; f.QueueFree(); } g.Foes.Clear(); foreach (var s in Spots) s.Back = Realm.Dungeon && (g.Life.Felled.Contains(s.Kind) || down.Contains(s)) ? 1e9 : -1; g.Stage?.Reset(); if (Realm.Dungeon) foreach (var s in Spots) if (s.Kind is 17380 or 17377 or 17429 || s.Kind == 17398 && s.Spawn.at[0] > 400) s.Held = true; g.Hud.Boss = null; g.Locked = null;
    }
    public void Clear(Game g) { Reset(g); foreach (var f in g.Folk) f.QueueFree(); g.Folk.Clear(); foreach (var t in g.Things) t.QueueFree(); g.Things.Clear(); Spots.Clear(); Lying.Clear(); }
    /// <summary>How many bodies are still missing right around a point.</summary>
    public int Missing(Vector3 at, float r) => Spots.Count(s => s.Foe is null && s.Folk is null && s.Back < 0 && s.While is null && new Vector2(s.At.X - at.X, s.At.Z - at.Z).Length() < r);
}
