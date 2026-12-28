using Godot;
using Legends.Core;
namespace Legends;

/// <summary>One of the worlds the hero can be in: the open zone or a dungeon.</summary>
public sealed record Realm(string Name, string Title, int Map, bool Dungeon, float[] Start, float Turn, float View, Color Sky, /* how far away the piece of map may lie that holds the building one stands in */ float Near = 90)
{
    public static readonly Dictionary<string, Realm> All = new Realm[]
    {
        new("hellfire", "Hellfire Peninsula", 530, false, [-248.1f, 935, 84.4f], 1.571f, 420, new(.42f, .21f, .15f)),
        new("ramparts", "Hellfire Ramparts", 543, true, [-1355.2f, 1641.1f, 68.2f], .669f, 340, new(.42f, .21f, .15f)),
        new("bloodfurnace", "The Blood Furnace", 542, true, [-4, 14.6f, -44.8f], 4.889f, 260, new(.10f, .07f, .05f)),
        new("nagrand", "Nagrand Arena", 559, true, [4055.5f, 2919.7f, 13.6f], 0, 420, new(.62f, .44f, .34f)),
        new("bladesedge", "Blade's Edge Arena", 562, true, [6238.9f, 262.9f, 1.2f], 0, 420, new(.32f, .28f, .40f)),
        new("lordaeron", "Ruins of Lordaeron", 572, true, [1285.8f, 1667.9f, 40.2f], 0, 420, new(.16f, .20f, .22f)),
        // The rooms of the campaign. A boss stands where the client's own server puts it.
        new("monastery", "Scarlet Monastery", 189, true, [1965.1f, -431.6f, 6.3f], 0, 480, new(.12f, .07f, .06f), 460),
        new("stratholme", "Stratholme", 329, true, [4035.8f, -3336.3f, 115.1f], 0, 480, new(.20f, .10f, .06f), 460),
        new("spire", "Upper Blackrock Spire", 229, true, [34.8f, -285.3f, 111.1f], 0, 300, new(.12f, .05f, .03f)),
        new("moltencore", "The Molten Core", 409, true, [838.5f, -829.8f, -232], 0, 420, new(.22f, .07f, .02f)),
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
