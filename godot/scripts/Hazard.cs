using Arpg.Client.Vfx;
using Godot;
using Legends.Core;
namespace Legends;

/// <summary>What a piece of dangerous floor is made of, and how it is drawn. Everything that threatens the hero from the ground goes through here, so all warnings speak one language: a sharp red border means get out.</summary>
public sealed class Strike
{
    static Shader? floor, wall; static readonly BoxMesh box = new() { Size = Vector3.One }; static readonly CylinderMesh tube = new() { TopRadius = 1, BottomRadius = 1, Height = 1, RadialSegments = 72, Rings = 1, CapTop = false, CapBottom = false }; static ArrayMesh? sheet;
    public readonly int Matter; public readonly VfxPalette Tone; readonly ShaderMaterial paint; readonly Patch p; public readonly MeshInstance3D Mark; readonly List<(MeshInstance3D Node, ShaderMaterial Paint, int Arm)> walls = [];
    static readonly VfxPalette Lava = new(new(1, .74f, .28f), new(1, .25f, .02f), new(.50f, .03f, 0)), Slime = new(new(.86f, 1, .52f), new(.36f, .86f, .10f), new(.05f, .30f, .03f)), Storm = new(new(.93f, .97f, 1), new(.34f, .58f, 1), new(.10f, .12f, .86f)), Rock = new(new(1, .84f, .55f), new(1, .38f, .08f), new(.45f, .07f, .01f));
    public static (int, VfxPalette) Of(School s, string look) => s switch { School.Fire => (0, Lava), School.Shadow => (1, Fx.Of("shadow")), School.Nature => look.Contains("Acid") || look.Contains("Poison") || look.Contains("Slime") || look == "Web" ? (2, Slime) : (4, Storm), School.Holy => (4, Fx.Of("light")), School.Arcane => (4, Fx.Of("arcane")), School.Frost => (5, Fx.Of("ice")), _ => (3, Rock) };
    static Vector3 V(Color c) => new(c.R, c.G, c.B);
    public Strike(Patch p, School school, string look, float tall = 2.2f)
    {
        this.p = p; (Matter, Tone) = Of(school, look); paint = new() { Shader = floor ??= GD.Load<Shader>("res://shaders/strike.gdshader"), RenderPriority = -1 }; float far = p.Reach + p.Off.Length() + .6f; var size = new Vector3(far * 2, tall, far * 2); void S(string k, Variant v) => paint.SetShaderParameter(k, v);
        S("figure", (int)p.Figure); S("matter", Matter); S("size", size / 2); S("off", new Vector2(p.Off.X, p.Off.Y)); S("reach", p.Reach); S("wide", p.Wide); S("inner", p.Inner); S("turn", p.Turn); S("gap", p.Gap); S("gap_at", p.GapAt); S("arms", p.Arms); S("odd", p.Odd); S("hole", p.Hole); S("hole_count", p.Holes.Length); var h = new Vector2[4]; for (int i = 0; i < Math.Min(4, p.Holes.Length); i++) h[i] = new(p.Holes[i].X, p.Holes[i].Y); S("holes", h); S("front", p.Inner); S("seed", GD.Randf() * 40); S("hot", V(Tone.Hot)); S("mid", V(Tone.Mid)); S("cool", V(Tone.Cool));
        Mark = new() { Mesh = box, MaterialOverride = paint, Scale = size, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
    }
    /// <summary>`full`: how much of the warning is over. `live`: how strongly it burns. `hit`: the flash of the strike.</summary>
    public void Set(float full, float live, float hit, float age, float t) { paint.SetShaderParameter("full", full); paint.SetShaderParameter("live", live); paint.SetShaderParameter("hit", hit); paint.SetShaderParameter("age", age); if (p.Figure == Figure.Wave) paint.SetShaderParameter("front", p.Front(t)); if (p.Figure == Figure.Spokes) paint.SetShaderParameter("turn", p.Turn + p.Spin * Math.Max(0, t)); foreach (var (n, m, arm) in walls) { n.Visible = live > .01f; m.SetShaderParameter("live", live); m.SetShaderParameter("age", age); if (p.Figure == Figure.Wave) { float r = p.Front(t); n.Scale = n.Scale with { X = r, Z = r }; m.SetShaderParameter("around", Mathf.Tau * r); } if (p.Figure == Figure.Spokes) Arm(n, arm, t); } }
    void Arm(MeshInstance3D n, int i, float t) { float a = p.Turn + p.Spin * Math.Max(0, t) + i * Mathf.Tau / p.Arms; float high = n.GetMeta("high").AsSingle(); n.Transform = new Transform3D(new Basis(Vector3.Up, a) * Basis.FromScale(new(1, high, p.Reach - p.Inner)), new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * (p.Reach + p.Inner) / 2 + Vector3.Up * high / 2); }
    /// <summary>The walls that stand on it while it burns.</summary>
    public void Walls(Node3D on)
    {
        MeshInstance3D Add(Mesh m, float high, float around, bool ring, int arm = 0) { var k = new ShaderMaterial { Shader = wall ??= GD.Load<Shader>("res://shaders/curtain.gdshader") }; k.SetShaderParameter("matter", Matter); k.SetShaderParameter("hot", V(Tone.Hot)); k.SetShaderParameter("mid", V(Tone.Mid)); k.SetShaderParameter("cool", V(Tone.Cool)); k.SetShaderParameter("around", around); k.SetShaderParameter("high", high); k.SetShaderParameter("ring", ring); k.SetShaderParameter("gap", p.Figure == Figure.Wave ? p.Gap : 0f); k.SetShaderParameter("gap_at", p.Turn + p.GapAt); var n = new MeshInstance3D { Mesh = m, MaterialOverride = k, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false }; n.SetMeta("high", high); on.AddChild(n); walls.Add((n, k, arm)); return n; }
        void Ring(float r, float high, Vector2 at) => Add(tube, high, Mathf.Tau * r, true).Transform = new Transform3D(Basis.FromScale(new(r, high, r)), new(at.X, high / 2, at.Y)); var mid = new Vector2(p.Off.X, p.Off.Y); if (sheet is null) { sheet = new(); var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = new Vector3[] { new(0, -.5f, -.5f), new(0, .5f, -.5f), new(0, .5f, .5f), new(0, -.5f, .5f) }; a[(int)Mesh.ArrayType.Index] = new[] { 0, 1, 2, 0, 2, 3 }; sheet.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a); }
        switch (p.Figure)
        {
            case Figure.Wave: Ring(1, p.High ? 4.2f : 1.15f, mid); Ring(1, p.High ? 2.4f : .7f, mid); break;
            case Figure.Spokes: for (int i = 0; i < p.Arms; i++) { Add(sheet, 1.5f, p.Reach - p.Inner, false, i); } break;
            case Figure.Lane: foreach (float side in new[] { -.42f, .42f }) { var b = new Basis(Vector3.Up, p.Turn); Add(sheet, 1.1f, p.Reach, false).Transform = new Transform3D(b * Basis.FromScale(new(1, 1.1f, p.Reach)), b * new Vector3(side * p.Wide, .55f, p.Reach / 2)); } break;
            case Figure.Ring: Ring(p.Reach - .1f, 1.1f, mid); Ring(p.Inner + .1f, 1.3f, mid); break;
            case Figure.Haven: foreach (var h in p.Holes) Ring(p.Hole + .08f, 1.5f, new(h.X, h.Y)); break;
            case Figure.Disc when p.Reach > 1.5f: Ring(p.Reach - .1f, 1.1f, mid); break;
        }
    }
}

/// <summary>Dangerous floor in a boss fight: warns, strikes, burns, and goes. What it covers is said by the rules, see `Patch`.</summary>
public partial class Hazard : Node3D
{
    /// <summary>All that lie or are about to lie on the ground.</summary>
    public static readonly List<Hazard> All = []; static Game G => Game.It; readonly Patch p; readonly FoeBody? by; readonly float facing; readonly School school; readonly string look; readonly Action<bool, Vector3> strikes; readonly Strike skin; float clock, sore, puff, gone; bool struck, passed;
    /// <summary>`strikes` is told whether it is the first blow or only the burning after it, and where it comes from.</summary>
    public Hazard(Patch p, Vector3 at, float facing, School school, string look, FoeBody? by, Action<bool, Vector3> strikes) { this.p = p; this.by = by; this.facing = facing; this.school = school; this.look = look; this.strikes = strikes; clock = -p.After; Position = at; PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; skin = new(p, school, look, (p.Follows ? 4 : 2.2f) + p.Reach * .06f); }
    /// <summary>A boss lets the floor work: one node for each piece.</summary>
    public static void Lay(FoeBody by, Move m, Action<bool, Vector3> strikes) { var dice = new Random((int)GD.Randi()); var me = Game.It.Me.GlobalPosition; foreach (var p in m.Ground!) { var at = p.OnHero ? me : by.GlobalPosition; if (Game.It.Floor(at + Vector3.Up * 1.5f, 5) is { } y) at.Y = y; var d = me - at; float f = by.Rules.Facing; bool Dry(System.Numerics.Vector2 q) { var w = at + new Vector3(q.X * Mathf.Cos(f) + q.Y * Mathf.Sin(f), 1.2f, -q.X * Mathf.Sin(f) + q.Y * Mathf.Cos(f)); return Arena.Fits(w, p.Hole * .7f) && Game.It.Floor(w + Vector3.Up, 4) is not null && Game.It.Ray(me + Vector3.Up * 1.2f, w) is null; } var mine = p.Filled(dice, new(d.X * Mathf.Cos(f) - d.Z * Mathf.Sin(f), d.X * Mathf.Sin(f) + d.Z * Mathf.Cos(f)), Dry); Game.It.World.AddChild(new Hazard(mine, at, f, m.School, m.Fx ?? m.Name, by, strikes)); } }
    public override void _Ready() { All.Add(this); if (p.OnHero && p.After > 0) { Visible = false; return; } Settle(); }
    bool settled; void Settle()
    {
        settled = true; if (p.OnHero && p.After > 0) { var at = G.Me.GlobalPosition + G.Me.Velocity with { Y = 0 } * .15f; if (G.Floor(at + Vector3.Up * 1.5f, 5) is { } y) at.Y = y; else at = G.Me.GlobalPosition; Position = at; } var slope = Fx.Slope(Position, p.Reach, out float lift); skin.Mark.Transform = new Transform3D(slope * new Basis(Vector3.Up, facing) * Basis.FromScale(skin.Mark.Scale), Vector3.Up * lift); AddChild(skin.Mark); var stand = new Node3D { Transform = new Transform3D(slope * new Basis(Vector3.Up, facing), Vector3.Up * lift) }; AddChild(stand); skin.Walls(stand); Visible = false; }
    public override void _ExitTree() => All.Remove(this);
    System.Numerics.Vector2 Here(Vector3 at) { var d = at - GlobalPosition; float c = Mathf.Cos(facing), s = Mathf.Sin(facing); return new(d.X * c - d.Z * s, d.X * s + d.Z * c); }
    Vector3 There(System.Numerics.Vector2 q) { float c = Mathf.Cos(facing), s = Mathf.Sin(facing); return GlobalPosition + new Vector3(q.X * c + q.Y * s, 0, -q.X * s + q.Y * c); }
    /// <summary>Seconds until it strikes, below nought once it has.</summary>
    public float Until => p.Warn - clock; public bool Runs => p.Figure == Figure.Wave; public bool High => p.High; public bool Over => gone > 0 || passed || !settled;
    /// <summary>Whether a place is or will be struck within `soon` seconds. For the test player.</summary>
    public bool Bad(Vector3 at, float soon) { if (Over) return false; var q = Here(at); float t = clock - p.Warn; if (Runs) { if (t + soon < 0) return false; for (float s = 0; s <= soon; s += .1f) if (t + s >= 0 && t + s <= p.Life && p.Depth(q, t + s) < .35f) return true; return false; } if (Until > soon) return false; for (float s = 0; s <= soon; s += .15f) if (t + s <= p.Life && p.Depth(q, Math.Max(0, t + s)) < .35f) return true; return false; }
    public bool Turns => p.Figure == Figure.Spokes; /// <summary>The middle between two turning arms, as far out as somebody stands and a little ahead of the turn.</summary>
    public Vector3 Between(Vector3 at) { var q = Here(at); float r = Math.Max(3.4f, q.Length()), k = MathF.Tau / p.Arms, turn = p.Turn + p.Spin * (Math.Max(0, clock - p.Warn) + .35f) + k / 2, a = MathF.Atan2(q.X, q.Y); a = turn + MathF.Round((a - turn) / k) * k; return There(new(MathF.Sin(a) * r, MathF.Cos(a) * r)); }
    /// <summary>Where the hole of a high wall is, as far out as somebody stands now.</summary>
    public Vector3 Hole(Vector3 at) { float r = Here(at).Length(); return There(new(MathF.Sin(p.Turn + p.GapAt) * r, MathF.Cos(p.Turn + p.GapAt) * r)); }
    public override void _Process(double delta)
    {
        float dt = (float)delta; clock += dt; if (clock < 0) return; if (!settled) Settle(); Visible = true; if (p.Follows && by is not null && IsInstanceValid(by) && !by.Rules.Dead) { var to_ = by.GetGlobalTransformInterpolated().Origin; GlobalPosition = to_ with { Y = Mathf.Lerp(GlobalPosition.Y, to_.Y, 1 - MathF.Exp(-dt * 6)) }; } float t = clock - p.Warn; bool ended = by is not null && (!IsInstanceValid(by) || by.Rules.Dead || by.Rules.Mood is Mood.Home or Mood.Still) || G.Me.Rules.Dead; if (ended || t > p.Life) gone += dt / (ended ? .3f : .5f); if (gone >= 1) { QueueFree(); return; }
        float live = t < 0 ? 0 : Math.Min(1, t / .08f + .25f) * (1 - gone); skin.Set(Math.Clamp(clock / p.Warn, 0, 1), live, Math.Clamp(1 - t / .35f, 0, 1), clock, t); if (t < 0) { if (ended) QueueFree(); return; }
        bool now = !struck; if (now) { struck = true; Break(); } if (gone > 0 && !now) return; var me = G.Me; float up = me.GlobalPosition.Y - GlobalPosition.Y; bool on = Math.Abs(up) < 3 && (me.IsOnFloor() || p.High && up < 3); sore -= dt; if (on && !passed && sore <= 0 && p.Covers(Here(me.GlobalPosition), t)) { bool first = Runs || now; sore = .5f; if (Runs) passed = true; strikes(first, Runs ? GlobalPosition : me.GlobalPosition - me.Ahead * .1f); }
        // Small things that jump out of it, wherever it is.
        puff -= dt; for (int i = 0; puff <= 0 && i < 40; i++) { float a = GD.Randf() * Mathf.Tau, r = Runs ? p.Front(t) : MathF.Sqrt(GD.Randf()) * p.Reach; var q = p.Off + new System.Numerics.Vector2(MathF.Sin(a), MathF.Cos(a)) * r; if (!p.Covers(q, t)) continue; Fx.Spout(There(q), skin.Matter, skin.Tone); puff += Runs ? .025f : Math.Clamp(5f / (p.Reach * p.Reach), .02f, .12f); }
        if (Engine.GetProcessFrames() % 12 == 0) { var near = me.GlobalPosition; FxLights.Add(near.Lerp(GlobalPosition, .35f) + Vector3.Up * 1.4f, skin.Tone.Mid, 1.0f, 9, .3f); }
    }
    /// <summary>The moment in which it breaks out.</summary>
    void Break()
    {
        G.Shake(Runs ? .28f : .4f); FxLights.Add(GlobalPosition + Vector3.Up * 2, skin.Tone.Mid, 2.2f, p.Reach * 1.4f, .5f); string call = skin.Matter switch { 0 => "spell/Flamestrike/cast", 1 => "spell/Shadow Nova/cast", 2 => "spell/Acid Spit/cast", 3 => "spell/Thunder Clap/cast", 4 => "spell/Lightning Bolt/cast", _ => "spell/Frost Nova/cast" }; Sounds.Play(call, GlobalPosition, 2); if (Runs) { Fx.Ripple(GlobalPosition + Vector3.Up, 6, .05f, .5f); return; }
        for (int i = 0, n = 0; i < 160 && n < 18; i++) { float a = GD.Randf() * Mathf.Tau, r = MathF.Sqrt(GD.Randf()) * p.Reach; var q = p.Off + new System.Numerics.Vector2(MathF.Sin(a), MathF.Cos(a)) * r; if (!p.Covers(q)) continue; n++; Fx.Spout(There(q), skin.Matter, skin.Tone, 1.7f); }
    }
}
