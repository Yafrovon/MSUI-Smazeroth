using Arpg.Client.Vfx;
using Arpg.Client.World;
using Godot;
using Legends.Core;
namespace Legends;

/// <summary>What happens in a dungeon beyond everybody standing in his place: who comes out of the sky, which cells open when, and where one may rest once a boss is down.</summary>
public sealed class Stage(Game g)
{
    readonly List<DoorBody> doors = []; Flyer? flyer; int act; float wait; int wave; bool pulled; Spot[][] cells = []; Node3D? fire; const float Fly = 14; public const int Lever = 181982, Prize = 185168, Prize2 = 185169; static readonly Vector3 none = default; readonly Life life = g.Life;
    /// <summary>What the Ramparts and the Furnace only show: demons far below the floor, and those who come later by themselves.</summary>
    public static readonly int[] Later = [17536, 17537, 17307, 21174, 17256];
    bool Dead(int kind) => life.Felled.Contains(kind); IEnumerable<Spot> Of(int kind) => g.Place.Spots.Where(s => s.Kind == kind); static bool Down(Spot s) => s.Back > 1e8 || s.Foe is { } f && (f.Rules.Dead || f.Gone);
    public void Begin()
    {
        if (g.Realm.Name == "bloodfurnace")
        {
            foreach (var d in Data.Lying.Where(d => d.map == 542 && Data.Things[d.kind].name == "Prison Cell Door")) { var b = new DoorBody(Data.Things[d.kind], g.Local(d.at[0], d.at[1], d.at[2]), d.turn + Mathf.Pi / 2); doors.Add(b); g.World.AddChild(b); }
            // The prisoners behind the four doors of the last hall wait for the lever. Those on the upper floors only rattle at their bars.
            var hall = Of(17380).FirstOrDefault()?.At ?? none; var near = doors.Where(d => d.Position.DistanceTo(hall) < 135).OrderBy(d => d.Position.DistanceTo(hall)).ToArray(); var foes = g.Place.Spots.Where(s => s.Kind is 17429 or 17398 && s.Spawn.at[0] > 400).ToArray(); foreach (var s in foes) s.Held = true; cells = [.. near.Select(d => foes.Where(s => Math.Abs(s.At.Y - d.Position.Y) < 6 && new Vector2(s.At.X - d.Position.X, s.At.Z - d.Position.Z).Length() < 17 && near.MinBy(o => o.Position.DistanceTo(s.At)) == d).ToArray())]; gates = [.. near.Where((_, i) => cells[i].Length > 0)]; cells = [.. cells.Where(c => c.Length > 0)]; foreach (var s in Of(17380).Concat(Of(17377))) s.Held = true; GD.Print($"[stage] {doors.Count} cell doors, waves of {string.Join(", ", cells.Select(c => c.Length))}");
        }
        Camp();
    }
    /// <summary>For films: the last fight of the Ramparts is already with the dragon.</summary>
    public void Skip() => act = 3; DoorBody[] gates = [];
    public void Reset() { act = 0; wave = 0; pulled = false; wait = 0; flyer?.QueueFree(); flyer = null; foreach (var d in doors) d.Shut(); }
    public void End() { Reset(); foreach (var d in doors) d.QueueFree(); doors.Clear(); fire?.QueueFree(); fire = null; }
    public bool Shows(int thing) => thing is not (Prize or Prize2) || Dead(17536) && Dead(17537);
    public bool CanPull => g.Realm.Name == "bloodfurnace" && !pulled && !Dead(17380); public void Pull() { pulled = true; wave = 0; wait = 1; Sounds.Play("spell/Thunder Clap/cast", null, 0); g.Shake(.4f); g.Tell("The cells are opening", 3); }
    /// <summary>A boss has fallen. In a dungeon one may rest where it lies.</summary>
    public void Fell(FoeBody f) { if (!g.Realm.Dungeon || f.Rules.Breed.Small) return; life.Felled.Add(f.Rules.Kind); if (f.Rules.Kind == 17537 && !Dead(17536)) return; var (x, y, z) = g.Global(f.GlobalPosition); life.Camp = [x, y, z]; Camp(); if (f.Rules.Kind is 17536) g.Tell("The Ramparts are yours", 4); if (f.Rules.Kind == 17377) g.Tell("The furnace goes cold", 4); }
    void Camp() { fire?.QueueFree(); fire = null; if (!g.Realm.Dungeon || life.Camp is not { } c) return; fire = Cast.Thing(199) ?? new Node3D(); fire.Position = g.Local(c[0], c[1], c[2]); g.World.AddChild(fire); fire.AddChild(new OmniLight3D { LightColor = new(1, .62f, .3f), LightEnergy = 2.2f, OmniRange = 11, Position = Vector3.Up * 1.4f }); }
    public Vector3? Rest => g.Realm.Dungeon && life.Camp is { } c ? g.Local(c[0], c[1], c[2]) : null;
    public void Tick(float dt) { if (g.Realm.Name == "ramparts") Ramparts(dt); else if (g.Realm.Name == "bloodfurnace") Furnace(dt); }
    void Ramparts(float dt)
    {
        if (Dead(17536) && Dead(17537)) { flyer?.QueueFree(); flyer = null; return; } var me = g.Me.GlobalPosition; var mid = g.Local(-1406, 1752, 82.2f); float far = me.DistanceTo(mid); if (far > 170) { if (flyer is not null && act == 0) { flyer.QueueFree(); flyer = null; } return; }
        if (flyer is null && act < 3) { flyer = new Flyer(act == 0 ? 17307 : 17536, mid + Vector3.Up * Fly, act == 0 ? 34 : 24, act == 0 ? 11 : 13); g.World.AddChild(flyer); } if (g.Me.Rules.Dead) return;
        switch (act)
        {
            case 0: if (far < 75 && Of(17517).All(Down) && !g.Foes.Any(f => f.Rules.Awake && !f.Rules.Dead)) { act = 1; wait = 2.4f; g.Hud.Say("Vazruden", "My watch, dead on the floor. Then I will do it myself. Nazan, stay up and keep them running!"); Sounds.Play("voice/18407/aggro", mid, 5); } break;
            case 1: wait -= dt; if (wait > 0) break; act = 2; wait = 3; flyer?.QueueFree(); flyer = new Flyer(17536, mid + Vector3.Up * Fly, 24, 13); g.World.AddChild(flyer); Call(17537, mid); break;
            case 2:
                var v = g.Foes.FirstOrDefault(f => f.Rules.Kind == 17537); if (v is not null && !v.Rules.Dead && !v.Rules.Awake && v.Rules.Mood == Mood.Still && Near(v.GlobalPosition, v)) v.Rules.Wake(); if (v?.Rules.Awake == true) wait -= dt; if (wait <= 0 && flyer is { } n) { wait = 4.2f; Spit(n); } if (v is null || v.Rules.Dead || v.Rules.Share < .2f) { act = 3; g.Hud.Say("Vazruden", "Nazan! Come down and burn them!"); var at = mid; flyer?.QueueFree(); flyer = null; Call(17536, at + (at - me with { Y = at.Y }).Normalized() * 6); } break;
            case 3: var z = g.Foes.FirstOrDefault(f => f.Rules.Kind == 17536); if (z is null && !Dead(17536)) Call(17536, mid); else if (z is { Rules: { Dead: false, Awake: false, Mood: Mood.Still } } && Near(z.GlobalPosition, z)) z.Rules.Wake(); break;
        }
    }
    void Spit(Flyer n)
    {
        var me = g.Me; var at = me.GlobalPosition + me.Velocity with { Y = 0 } * .35f; if (g.Floor(at + Vector3.Up * 2, 9) is { } y) at.Y = y; var from = n.Mouth; float time = 1.15f; float hit = g.Foes.FirstOrDefault(f => f.Rules.Kind == 17537)?.Rules.Damage ?? 300; Sounds.Play("spell/Fireball/cast", from, 5); g.World.AddChild(new Bolt(false, from, (at - from).Normalized(), from.DistanceTo(at) / time, 60, .01f, "Fireball", School.Fire, null, null));
        g.World.AddChild(new Zone(at, 4.2f, time, 5, School.Fire, false, "Flamestrike") { Lands = () => { if (Close(at, 4.2f)) { me.Blame = "Nazan's fire"; me.Hurt(new Blow(hit * 1.1f, School.Fire, Heavy: true), at, null); } }, Burns = () => { if (Close(at, 4.2f)) { me.Blame = "Nazan's fire"; me.Hurt(new Blow(hit * .4f, School.Fire), at, null); } } });
    }
    bool Close(Vector3 at, float r) { var d = g.Me.GlobalPosition - at; return Math.Abs(d.Y) < 3 && new Vector2(d.X, d.Z).Length() < r; }
    void Call(int kind, Vector3 at) { if (g.Floor(at + Vector3.Up * 4, 14) is { } y) at.Y = y; var d = g.Me.GlobalPosition - at; var f = g.Place.Add(g, kind, at, Mathf.Atan2(d.X, d.Z), kind, []); f.Dress(); if (Near(at, f)) f.Rules.Wake(); Fx.Dust(at, 4); Fx.Ring(at, 7, new(1, .5f, .25f), .5f); g.Shake(.9f); Sounds.Play("spell/Thunder Clap/cast", at, 3); }
    /// <summary>Whether the hero stands where the ring will be. Before that nobody the scene brings in begins to fight.</summary>
    bool Near(Vector3 at, FoeBody f) => new Vector2(g.Me.GlobalPosition.X - at.X, g.Me.GlobalPosition.Z - at.Z).Length() < f.Rules.Breed.Arena - 2;
    /// <summary>For the tests: how far the cells are.</summary>
    public string Cells => $"pulled {pulled}, wave {wave}, wait {wait:0.0}: {string.Join(" | ", cells.Select(c => string.Join(",", c.Select(s => $"{(s.Held ? "held " : "")}{(Down(s) ? "down" : s.Foe is { } f ? $"{f.Rules.Mood} {f.Rules.Share:P0} {f.GlobalPosition.DistanceTo(g.Me.GlobalPosition):0}yd{(f.Rules.Held ? " HELD" : "")}" : $"none back {s.Back:0}")}"))))}; Broggok {string.Join(",", Of(17380).Select(s => $"held {s.Held} {s.Foe?.Rules.Mood}"))}";
    void Furnace(float dt)
    {
        // The five who feed the last one. Once they are gone, he turns round.
        foreach (var s in Of(17377)) if (s.Held && Of(17653).All(Down)) { s.Held = false; if (s.Foe is { } f) { f.Rules.Held = false; f.Rules.Wake(); } g.Hud.Say("Keli'dan the Breaker", "Who opens my circle? You will take their place in it."); }
        if (!pulled || Dead(17380) || g.Me.Rules.Dead) return; wait -= dt; if (wait > 0) return;
        if (wave < cells.Length) { bool clear = wave == 0 || cells[wave - 1].All(Down) || (wait < -38); if (!clear) return; gates[wave].Open(); foreach (var s in cells[wave]) { s.Held = false; if (s.Foe is { } f) { f.Rules.Held = false; f.Rules.Wake(); } } wave++; wait = 1.6f; g.Tell($"Cell {wave} of {cells.Length}", 2); Sounds.Play("spell/Thunder Clap/cast", gates[wave - 1].Position, 2); return; }
        if (wave == cells.Length && cells[^1].All(Down)) { wave++; foreach (var s in Of(17380)) { s.Held = false; if (s.Foe is { } f) { f.Rules.Held = false; if (Near(f.GlobalPosition, f)) f.Rules.Wake(); } } g.Hud.Say("Broggok", "Hhhungry..."); }
    }
}

/// <summary>A cell door with bars. It holds until it slides into the ground.</summary>
public partial class DoorBody : Node3D
{
    readonly Data.Thing what; readonly Vector3 home; float down, want; StaticBody3D? wall; public DoorBody(Data.Thing t, Vector3 at, float yaw) { what = t; Position = home = at; Rotation = new(0, yaw, 0); }
    public override void _Ready() { if (Cast.Thing(what.display) is not { } n) return; n.Scale *= what.size; AddChild(n); Aabb? all = null; foreach (var m in PackGltf.FindNodes<MeshInstance3D>(n)) { var b = GlobalTransform.AffineInverse() * m.GlobalTransform * m.GetAabb(); all = all is { } a ? a.Merge(b) : b; } if (all is not { } box) return; wall = new StaticBody3D(); wall.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = box.Size.Max(new Vector3(.4f, 1, .4f)) }, Position = box.GetCenter() }); AddChild(wall); }
    public void Open() => want = 1; public void Shut() { want = down = 0; Position = home; if (wall is not null) wall.ProcessMode = ProcessModeEnum.Inherit; }
    public override void _Process(double delta) { if (down >= want) return; down = Math.Min(want, down + (float)delta / 1.3f); Position = home + Vector3.Down * down * 9; }
}

/// <summary>The dragon in the sky, with or without its rider.</summary>
public partial class Flyer(int kind, Vector3 mid, float wide, float fast) : Node3D
{
    Rig? rig; float turn = GD.Randf() * Mathf.Tau; public Vector3 Mouth => GlobalPosition + Vector3.Up * 1.5f + new Vector3(Mathf.Sin(rig?.Yaw ?? 0), 0, Mathf.Cos(rig?.Yaw ?? 0)) * 4;
    public override void _Ready() { PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; var c = Data.Kinds[kind]; if (Cast.Creature(c.displays[0], []) is { } a) { rig = new Rig(a); AddChild(rig); rig.Go(rig.First(["Fly", "FlyRun", "Run", "Walk", "Stand"])!); } Place(); }
    void Place() { Position = mid + new Vector3(Mathf.Cos(turn), Mathf.Sin(turn * 2) * .12f, Mathf.Sin(turn)) * wide; if (rig is not null) rig.Yaw = Mathf.Atan2(-Mathf.Sin(turn), Mathf.Cos(turn)); }
    public override void _Process(double delta) { turn += (float)delta * fast / wide; Place(); }
}
