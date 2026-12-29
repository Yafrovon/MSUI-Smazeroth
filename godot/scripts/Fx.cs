using Arpg.Client.Vfx;
using Arpg.Client.World;
using Godot;
using Legends.Core;
namespace Legends;

/// <summary>Puts things into the world that only want to be seen. Spells come from the client's own effects; the rest is small and ours.</summary>
public static partial class Fx
{
    static Node3D World => Game.It.World; public static readonly VfxPalette Steel = VfxPalette.For("Physical");
    /// <summary>Lightning is blue, poison green, though both are nature.</summary>
    static readonly string[] foul = ["acid", "poison", "slime", "web", "scarab", "swarm", "stomach", "toxic", "vile", "widow"];
    /// <summary>Nature is lightning, or else venom. The name of an attack says which.</summary>
    public static bool Foul(string look) => foul.Any(w => look.Contains(w, StringComparison.OrdinalIgnoreCase));
    public static Color Tone(School s, string? look) => s == School.Nature && look is not null && (Foul(look)) ? new(.45f, .95f, .25f) : Colour(s);
    public static Color Colour(School s) => s switch { School.Fire => new(1, .52f, .16f), School.Frost => new(.42f, .72f, 1), School.Arcane => new(.78f, .48f, 1), School.Shadow => new(.62f, .32f, .92f), School.Holy => new(1, .87f, .45f), School.Nature => new(.62f, .82f, 1), _ => new(.86f, .84f, .80f) };
    static string Word(School s) => s switch { School.Steel => "Physical", School.Holy => "Holy", School.Nature => "Lightning", _ => s.ToString() };

    // ───────────── the client's effects ─────────────
    static int Socket(string place) => place switch { "left" => 21, "right" => 22, "chest" => 34, "base" => 19, "head" => 20, "breath" => 17, _ => -1 };
    /// <summary>How much more a spell shows at the end of a string: more sparks, brighter and larger. The client's own effect stays what it is, there is only more of it. 0 is as always.</summary>
    public static float Juice; /// <summary>The colour in which the client's effect is drawn now, and how strong. Every spell with a picture of its own dyes it, so that it carries the picture and does not cover it.</summary>
    static (Color Tone, float Power)? stain; static WowFx Stained(WowFx fx) { if (stain is not { } s) return fx; fx.Dye = new(s.Tone.R, s.Tone.G, s.Tone.B); fx.Energy *= s.Power; fx.More *= .5f + .5f * s.Power; return fx; }
    static WowFx? Put(Rig r, Wow.Part part, bool hold, float size, float most = float.MaxValue, Vector3? at = null)
    {
        if (Wow.Get(Wow.Stronger(part.Effect, .5f)) is not { } shape) return null; int socket = Socket(part.Place); var last = Transform3D.Identity; bool hand = socket is 21 or 22;
        Transform3D Where()
        {
            if (!GodotObject.IsInstanceValid(r) || !r.IsInsideTree()) return last; var turn = new Basis(Vector3.Up, r.Yaw - Mathf.Pi / 2); if (at is { } p) return last = new(turn, p); if (socket < 0) return last = new(turn, r.GlobalPosition); if (r.Socket(socket) is { } n && n.IsInsideTree()) return last = hand ? n.GlobalTransform : new(turn, n.GlobalPosition);
            return last = new(turn, r.GlobalPosition + Vector3.Up * r.Tall * (part.Place switch { "chest" => .6f, "head" => 1.05f, "breath" => .85f, "base" => .02f, _ => .6f }));
        }
        var fx = new WowFx(shape, hold) { PhysicsInterpolationMode = Node3D.PhysicsInterpolationModeEnum.Off, Follow = Where, Most = most, Scale = Vector3.One * size * (1 + .32f * Juice), Energy = 1.15f - .12f * Juice, More = 1 + .8f * Juice }; World.AddChild(Stained(fx)); return fx;
    }
    static Wow.Part[] Of(Wow.Spell s, string kind) => kind switch { "pre" => s.Pre, "cast" => s.Cast, "hit" => s.Hit, "state" => s.State, "channel" => s.Channel, _ => s.Area };
    /// <summary>What glows in the hands while a spell is made.</summary>
    public static WowFx[] Hands(Rig r, string spell, float time) => (stain = Dyed(spell)) is var _ && Wow.Look(spell) is { } s ? [.. s.Pre.Select(p => Put(r, p, true, 1.1f, time * 1000)).OfType<WowFx>()] : [];
    /// <summary>What shows on whoever casts, at the moment of casting.</summary>
    public static void Spell(Rig r, string spell, Vector3 at, float yaw) { stain = Dyed(spell); if (Wow.Look(spell) is not { } s) return; foreach (var p in s.Cast) Put(r, p, false, 1.15f, at: p.Place == "world" ? at : null); }
    public static void Hit(Rig r, string spell, float size) { stain = Dyed(spell); if (Wow.Look(spell) is not { } s) return; float big = size * Math.Clamp(r.Tall / 2.1f, .8f, 1.8f); foreach (var p in s.Hit) if (spell != "Judgement") Put(r, p, false, big); }
    /// <summary>The best a spell has to show on somebody it is good for.</summary>
    public static void On(Rig r, string spell, Node3D _, float size) { stain = Dyed(spell); if (Wow.Look(spell) is not { } s) return; foreach (var p in s.Hit.Length > 0 ? s.Hit : s.Cast.Length > 0 ? s.Cast : s.State) Put(r, p, false, size * Math.Clamp(r.Tall / 2.1f, .8f, 2), 2500); }
    /// <summary>What stays on somebody for as long as something lasts.</summary>
    public static void Stay(Node owner, Rig r, string spell, Func<bool> lasts)
    {
        string key = "stay_" + spell.Replace(' ', '_').Replace(":", "").Replace("\'", ""); stain = Dyed(spell); if (r.HasMeta(key) || Wow.Look(spell) is not { } s) return; var all = s.State.Select(p => Put(r, p, true, Math.Clamp(r.Tall / 2.1f, .8f, 2))).OfType<WowFx>().ToArray(); if (all.Length == 0) return; r.SetMeta(key, true); var watch = new Watch { While = lasts, Over = () => { foreach (var f in all) if (GodotObject.IsInstanceValid(f)) f.End(); if (GodotObject.IsInstanceValid(r)) r.RemoveMeta(key); } }; r.AddChild(watch);
    }
    /// <summary>The picture of a spell in flight.</summary>
    public static WowFx? Missile(string spell, Node3D on, float size) { stain = Dyed(spell); if (Wow.Look(spell) is not { Missile.Length: > 0 } s || Wow.Get(Wow.Stronger(s.Missile, .5f)) is not { } shape) return null; var last = Transform3D.Identity; var fx = new WowFx(shape, true) { PhysicsInterpolationMode = Node3D.PhysicsInterpolationModeEnum.Off, Follow = () => GodotObject.IsInstanceValid(on) && on.IsInsideTree() ? last = on.GlobalTransform : last, Scale = Vector3.One * size, Energy = 1.15f - .12f * Juice, More = 1 + .8f * Juice }; World.AddChild(Stained(fx)); return fx; }
    /// <summary>A spell's hit where nobody stands, on a wall or the ground.</summary>
    public static void Burst(string spell, Vector3 at, float size) { stain = Dyed(spell); if (Wow.Look(spell) is not { } s) return; foreach (var p in s.Hit) if (Wow.Get(Wow.Stronger(p.Effect, .5f)) is { } shape) World.AddChild(Stained(new WowFx(shape) { PhysicsInterpolationMode = Node3D.PhysicsInterpolationModeEnum.Off, Position = at, Scale = Vector3.One * size })); }
    /// <summary>An effect of the area a spell covers.</summary>
    public static WowFx? Area(string spell, Vector3 at, float size, bool hold) { stain = Dyed(spell); if (Wow.Look(spell) is not { } s) return null; WowFx? first = null; foreach (var p in s.Area) if (Wow.Get(p.Effect) is { } shape) { var fx = new WowFx(shape, hold) { PhysicsInterpolationMode = Node3D.PhysicsInterpolationModeEnum.Off, Position = at, Scale = Vector3.One * size, Energy = .4f }; World.AddChild(Stained(fx)); first ??= fx; } return first; }

    // ───────────── ours ─────────────
    static VfxNode Node(Vector3 at, float yaw = 0) { var n = new VfxNode { PhysicsInterpolationMode = Node3D.PhysicsInterpolationModeEnum.Off, Position = at, Rotation = new(0, yaw + Mathf.Pi, 0) }; World.AddChild(n); if (VfxNode.Making is Moment.Tie t) t.Of.Keep(n, at); return n; }
    public static VfxPalette Pal(Color c) => new(c.Lightened(.65f), c, c.Darkened(.55f)); 
    public static void Ring(Vector3 at, float radius, Color c, float time) { var n = Node(at); VfxBuild.Shockwave(n, Pal(c), radius, 0, time, 1.7f, .16f, .12f); FxLights.Add(at + Vector3.Up, c, 1.3f, radius * 1.2f, time); }
    public static void Sweep(Doer me, float reach, float arc, VfxPalette pal, float time) { var n = Node(me.GlobalPosition, me.Yaw); n.Update = (x, _) => { if (GodotObject.IsInstanceValid(me)) x.GlobalPosition = me.GlobalPosition; }; VfxBuild.Slash(n, pal, reach, arc, 0, time, 2.2f, .42f, 1.15f, .06f); VfxBuild.Slash(n, pal, reach * .82f, arc, .05f, time, 1.4f, .5f, .85f, -.08f); }
    public static void Cone(Doer me, float reach, float arc, School s) => Cone(me.GlobalPosition, me.Yaw, me.Chest, me.Ahead, reach, arc, s, new(.85f, .95f, 1));
    public static void Cone(Vector3 at, float yaw, Vector3 mouth, Vector3 ahead, float reach, float arc, School s, Color spray, string? look = null) { var c = Tone(s, look); var n = Node(at, yaw); for (int i = 0; i < 3; i++) VfxBuild.Slash(n, Pal(c), reach * (.45f + .27f * i), arc, i * .05f, .34f, 1.8f, .55f, .8f + i * .15f, 0, mode: 3); Spray(mouth, ahead, arc * .42f, 46, spray, 8, reach * 1.6f + 3, .5f, .14f, 0); FxLights.Add(mouth + ahead * 3, c, 2, 9, .4f); }
    static void Spray(Vector3 at, Vector3 way, float spread, int count, Color c, float slow, float fast, float life, float size, float gravity, int shape = 0, bool body = false, float wide = 0) { var n = Node(at); n.Rotation = Vector3.Zero; VfxBuild.Particles(n, body ? new(c, c, c.Darkened(.3f)) : Pal(c), new Arpg.Client.Vfx.Burst { Amount = count, Lifetime = life, Direction = way.LengthSquared() < .01f ? Vector3.Up : way.Normalized(), Spread = spread, VelocityMin = slow, VelocityMax = fast, Gravity = gravity, Size = size, SizeEnd = 0, Shape = shape, Damping = 2, Mix = body, Energy = body ? 1 : 2.5f, EmitRadius = wide }, Vector3.Zero, 0, life); }
    public static void Sparks(Vector3 at, int count) { Spray(at, Vector3.Up, 100, count, new(1, .84f, .45f), 4, 12, .38f, .10f, 14); FxLights.Add(at, new(1, .8f, .45f), 1.5f, 4, .16f); }
    public static void Blood(Vector3 at, Vector3 way, int count) => Spray(at, way.LengthSquared() < .01f ? Vector3.Up : way.Normalized() + Vector3.Up * .5f, 42, count, new(.62f, .05f, .03f), 2, 7, .42f, .13f, 16, body: true, wide: .12f);
    public static void Dust(Vector3 at, float size) => Spray(at + Vector3.Up * .15f, Vector3.Up, 86, (int)(8 * size) + 4, new(.42f, .31f, .25f, .5f), .6f, 2.4f * size, .6f, .55f * size, 1, body: true, wide: .45f * size);
    static readonly QuadMesh card = new() { Size = Vector2.One };
    /// <summary>A wave of pressure from pocket: it bends the picture behind it and draws nothing itself. Only for blows that end something, otherwise nobody sees the enemies' warnings any more.</summary>
    public static void Ripple(Vector3 at, float radius, float strength, float time) { var n = Node(at); var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/spell_ripple.gdshader"), RenderPriority = -10 }; m.SetShaderParameter("strength", strength); n.Add(new MeshInstance3D { Mesh = card, MaterialOverride = m, Scale = Vector3.One * radius, ExtraCullMargin = radius * 3, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }, 0, time, m); }
    /// <summary>The ground breaks: cracks that glow and cool, lumps of earth, dust along the ground and a wave of pressure. `arc`: only before somebody who looks along `yaw`.</summary>
    public static void Smash(Vector3 at, float r, Color c, float yaw = 0, float arc = 360)
    {
        var ground = new Scar { Position = at, Rotation = new(0, yaw, 0), Wide = r, Tone = c, Arc = arc }; World.AddChild(ground); for (int i = 0; i < 2; i++) { var n = Node(at); VfxBuild.Shockwave(n, Pal(c), r * (1 - .22f * i), i * .06f, .46f, 1.6f, .15f); }
        for (int i = 0; i < 9; i++) { float a = arc >= 360 ? GD.Randf() * Mathf.Tau : yaw + (GD.Randf() - .5f) * Mathf.DegToRad(arc), far = r * (.25f + .5f * GD.Randf()); World.AddChild(new Clod { Position = at + new Vector3(Mathf.Sin(a) * far, .15f, Mathf.Cos(a) * far), Way = new Vector3(Mathf.Sin(a) * 2.2f, 4.2f + GD.Randf() * 3.6f, Mathf.Cos(a) * 2.2f), Size = .07f + GD.Randf() * .13f }); }
        var d = Node(at + Vector3.Up * .1f); var earth = new Color(.62f, .40f, .30f, .34f); VfxBuild.Particles(d, new(earth, earth, earth.Darkened(.2f)), new Arpg.Client.Vfx.Burst { Amount = 26, Lifetime = .75f, Ring = true, EmitRadius = r * .28f, Direction = Vector3.Up, Spread = 88, VelocityMin = r * .5f, VelocityMax = r * 1.3f, Damping = 5, Gravity = -.4f, Size = .5f, SizeEnd = .95f, Mix = true, Energy = 1 }, Vector3.Zero, 0, .75f);
        Ripple(at + Vector3.Up * .7f, r * 1.45f, .06f, .5f); FxLights.Add(at + Vector3.Up, c, 2.6f, r * 2, .4f);
    }
    /// <summary>Light that is drawn together at a place that moves, for as long as something gathers.</summary>
    public static void Gather(Func<Vector3> at, Color c, float time) { for (int i = 0; i < 3; i++) { var n = Node(at()); float turn = i * 2.1f; n.Update = (x, _) => x.GlobalPosition = at(); VfxBuild.Glow(n, new(c.Lightened(.3f), c, c.Darkened(.5f)), Vector3.Zero, .22f + .20f * i, i * time * .3f, time * (1 - i * .3f) + .04f, .42f); } for (int i = 0; i < 16; i++) World.AddChild(new Mote { To = at, Tone = c, Wait = time * .7f * GD.Randf(), From = new Vector3(GD.Randf() - .5f, GD.Randf() - .35f, GD.Randf() - .5f).Normalized() * (1.6f + GD.Randf() * 1.4f), Lives = time * .4f }); FxLights.Add(at(), c, 1.8f, 7, time + .1f); }
    public static void Ember(Vector3 at) => Spray(at, Vector3.Up, 40, 7, new(1, .5f, .12f), 1, 3, .5f, .17f, -3, wide: .3f);
    /// <summary>Flames that shoot up over a circle.</summary>
    public static void Blaze(Vector3 at, float radius) { var n = Node(at); VfxBuild.Particles(n, VfxPalette.For("Fire"), new Arpg.Client.Vfx.Burst { Amount = 34, Lifetime = .75f, Direction = Vector3.Up, Spread = 14, VelocityMin = 5, VelocityMax = 13, Size = 1.5f, SizeEnd = .3f, Shape = Arpg.Client.Vfx.Burst.Fire, Soot = .25f, EmitRadius = radius * .7f, Ring = true, RingInner = 0, Damping = 5 }, Vector3.Up * .3f, 0, .75f); }
    /// <summary>A crooked line of light from one to the next.</summary>
    public static void Arc(Vector3 a, Vector3 b, Color c, float time)
    {
        var mesh = new ImmediateMesh(); var paint = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, BlendMode = BaseMaterial3D.BlendModeEnum.Add, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, CullMode = BaseMaterial3D.CullModeEnum.Disabled, VertexColorUseAsAlbedo = true, DisableFog = true }; var n = new MeshInstance3D { Mesh = mesh, MaterialOverride = paint, TopLevel = true, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, PhysicsInterpolationMode = Godot.Node.PhysicsInterpolationModeEnum.Off, CustomAabb = new(-Vector3.One * 900, Vector3.One * 1800) }; World.AddChild(n); n.GlobalTransform = Transform3D.Identity; FxLights.Add((a + b) / 2, c, 2, 8, time); float age = 0, next = 0; Vector3[] way = [];
        n.AddChild(new Watch { While = () => { float dt = (float)n.GetProcessDeltaTime(); age += dt; next -= dt; if (next <= 0) { next = .045f; way = [.. Enumerable.Range(0, 9).Select(i => a.Lerp(b, i / 8f) + (i is 0 or 8 ? Vector3.Zero : new Vector3(GD.Randf() - .5f, GD.Randf() - .5f, GD.Randf() - .5f) * .9f))]; } mesh.ClearSurfaces(); if (age > time) return false; var eye = Game.It.Eye.GlobalPosition; for (int pass = 0; pass < 2; pass++) { float wide = pass == 0 ? .26f : .07f; var tone = pass == 0 ? c with { A = .5f * (1 - age / time) } : new Color(1, 1, 1, 1 - age / time); mesh.SurfaceBegin(Mesh.PrimitiveType.TriangleStrip); for (int i = 0; i < way.Length; i++) { var d = (way[Math.Min(i + 1, way.Length - 1)] - way[Math.Max(0, i - 1)]).Normalized(); var side = d.Cross(eye - way[i]).Normalized() * wide; mesh.SurfaceSetColor(tone); mesh.SurfaceAddVertex(way[i] - side); mesh.SurfaceSetColor(tone); mesh.SurfaceAddVertex(way[i] + side); } mesh.SurfaceEnd(); } return true; }, Over = () => { if (GodotObject.IsInstanceValid(n)) n.QueueFree(); } });
    }
    /// <summary>A small light that says: there is something here. Tall ones for things worth walking to.</summary>
    public static Node3D Spark(Color c, float high = 1.1f, float wide = .16f)
    {
        var n = new Node3D(); var paint = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, BlendMode = BaseMaterial3D.BlendModeEnum.Add, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = c with { A = .75f }, BillboardMode = BaseMaterial3D.BillboardModeEnum.FixedY, AlbedoTexture = beam ??= Beam(), DisableFog = true, CullMode = BaseMaterial3D.CullModeEnum.Disabled }; n.AddChild(new MeshInstance3D { Mesh = new QuadMesh { Size = new(wide * 3.4f, high * 1.9f) }, MaterialOverride = paint, Position = new(0, high * .95f, 0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }); return n;
    }
    static Texture2D? beam; static ImageTexture Beam() { var i = Image.CreateEmpty(32, 64, false, Image.Format.Rgba8); for (int y = 0; y < 64; y++) for (int x = 0; x < 32; x++) { float a = MathF.Pow(Math.Max(0, 1 - Math.Abs(x - 15.5f) / 15.5f), 2.4f) * MathF.Pow(y / 63f, 1.3f) * (y > 58 ? (63 - y) / 5f : 1); i.SetPixel(x, y, new(1, 1, 1, a)); } return ImageTexture.CreateFromImage(i); }
    /// <summary>The sign before a heavy blow: white can be parried, red has to be dodged.</summary>
    public static void Glint(Rig r, Color c, float size) { var n = Node(r.Hand); n.Update = (x, _) => { if (GodotObject.IsInstanceValid(r) && r.IsInsideTree()) x.GlobalPosition = r.Hand + Vector3.Up * .25f; }; VfxBuild.Glow(n, Pal(c), Vector3.Zero, 1.7f * size, 0, .34f, 3.2f); VfxBuild.Glow(n, Pal(c), Vector3.Zero, .7f * size, .02f, .40f, 5); FxLights.Add(r.Hand, c, 1.8f, 5, .35f, r); }
}
/// <summary>Waits until something is over.</summary>
public partial class Watch : Node { public Func<bool> While = null!; public Action Over = null!; bool done; public override void _Process(double delta) { if (While()) return; End(); QueueFree(); } void End() { if (done) return; done = true; Over(); } public override void _ExitTree() => End(); }

/// <summary>Broken ground after a heavy blow. It glows, cools and is gone after two seconds.</summary>
public partial class Scar : Node3D
{
    public float Wide = 5, Arc = 360; public Color Tone; MeshInstance3D mark = null!; float age; const float Lives = 2.2f;
    public override void _Ready() { PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; mark = Round.Mark(5, new(Wide * 2, 2.6f, Wide * 2), Tone with { A = .3f + GD.Randf() * .7f }); Round.Set(mark, "arc", Arc >= 360 ? 9f : Mathf.DegToRad(Arc / 2)); AddChild(mark); if (Arc >= 360) Round.Lay(mark, Position, Wide); }
    public override void _Process(double delta) { age += (float)delta; if (age > Lives) { QueueFree(); return; } Round.Set(mark, "full", age / Lives); }
}
/// <summary>A lump of earth that flies up and falls back.</summary>
public partial class Clod : Node3D
{
    public Vector3 Way; public float Size = .1f; float age; Vector3 spin; static Material? earth; MeshInstance3D lump = null!;
    public override void _Ready() { PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; spin = new Vector3(GD.Randf() - .5f, GD.Randf() - .5f, GD.Randf() - .5f) * 16; AddChild(lump = new MeshInstance3D { Mesh = VfxBuild.Boulder, MaterialOverride = earth ??= new StandardMaterial3D { AlbedoColor = new(.34f, .17f, .12f), Roughness = 1 }, Scale = Vector3.One * Size, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }); }
    public override void _Process(double delta) { float dt = (float)delta; age += dt; Way.Y -= 17 * dt; Position += Way * dt; lump.Rotation += spin * dt; if (age > .5f) lump.Scale = Vector3.One * Size * Math.Max(.01f, 1 - (age - .5f) / .45f); if (age > .95f) QueueFree(); }
}
/// <summary>A spark that is pulled into a weapon.</summary>
public partial class Mote : Node3D
{
    public Func<Vector3> To = null!; public Vector3 From; public Color Tone; public float Wait, Lives = .2f; float age; MeshInstance3D dot = null!; static readonly Dictionary<Color, StandardMaterial3D> paints = []; static readonly QuadMesh card = new() { Size = Vector2.One };
    public override void _Ready() { PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; if (!paints.TryGetValue(Tone, out var p)) paints[Tone] = p = new() { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, BlendMode = BaseMaterial3D.BlendModeEnum.Add, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled, BillboardKeepScale = true, AlbedoColor = Tone.Lightened(.3f), AlbedoTexture = Soft(), DisableFog = true }; AddChild(dot = new MeshInstance3D { Mesh = card, MaterialOverride = p, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }); }
    public override void _Process(double delta) { Wait -= (float)delta; if (Wait > 0) return; age += (float)delta; float k = age / Lives; if (k >= 1) { QueueFree(); return; } dot.Visible = true; dot.Scale = Vector3.One * (.05f + .13f * k); GlobalPosition = To() + From.Rotated(Vector3.Up, k * 1.6f) * (1 - k * k); }
    static ImageTexture? soft; static ImageTexture Soft() { if (soft is not null) return soft; var i = Image.CreateEmpty(32, 32, false, Image.Format.Rgba8); for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++) { float r = new Vector2(x - 15.5f, y - 15.5f).Length() / 15.5f; i.SetPixel(x, y, new(1, 1, 1, MathF.Pow(Math.Max(0, 1 - r), 1.8f))); } return soft = ImageTexture.CreateFromImage(i); }
}

/// <summary>Marks on the ground.</summary>
public static class Round
{
    static Shader? code; static readonly BoxMesh box = new() { Size = Vector3.One };
    public static MeshInstance3D Mark(int kind, Vector3 size, Color c) { var m = new ShaderMaterial { Shader = code ??= GD.Load<Shader>("res://shaders/ground_mark.gdshader"), RenderPriority = kind == 0 ? -2 : -1 }; m.SetShaderParameter("kind", kind); m.SetShaderParameter("colour", c); m.SetShaderParameter("size", size / 2); return new() { Mesh = box, MaterialOverride = m, Scale = size, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; }
    /// <summary>Tilts a mark so that it lies on a slope instead of cutting into it.</summary>
    public static MeshInstance3D Lay(MeshInstance3D m, Vector3 at, float r)
    {
        var g = Game.It; float Y(float x, float z) => g.Floor(at + new Vector3(x, 2.2f + r * .5f, z), 4.4f + r) is { } y && Math.Abs(y - at.Y) < r * .9f ? y : at.Y; r *= .7f; float e = Y(r, 0), w = Y(-r, 0), s = Y(0, r), n = Y(0, -r); var up = new Vector3(w - e, 4 * r * .5f, n - s).Normalized(); var x = Vector3.Right.Slide(up).Normalized(); m.Basis = new Basis(x, up, x.Cross(up)).Scaled(Vector3.One) * Basis.FromScale(m.Scale); m.Position = Vector3.Up * ((e + w + s + n) / 4 - at.Y) * .5f; return m;
    }
    public static MeshInstance3D Shadow(float wide) => Mark(0, new(wide * 1.25f, .9f, wide * 1.25f), new(.02f, .0f, .01f, .85f)); public static void Set(MeshInstance3D m, string key, Variant v) => ((ShaderMaterial)m.MaterialOverride).SetShaderParameter(key, v);
}

/// <summary>The light behind a blade. It follows the real tip of the real weapon, so it always fits the movement.</summary>
public partial class Trail(Rig rig) : Node3D
{
    readonly ImmediateMesh mesh = new(); readonly MeshInstance3D node = new() { TopLevel = true, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new(-Vector3.One * 900, Vector3.One * 1800) }; readonly ShaderMaterial paint = new() { Shader = GD.Load<Shader>("res://shaders/blade.gdshader") }; readonly List<(Vector3 A, Vector3 B, float Age)> way = []; Vector3 low, tip; Node3D? hand; float wait, left; const float Lives = .13f;
    public override void _Ready() { node.Mesh = mesh; node.MaterialOverride = paint; AddChild(node); node.GlobalTransform = Transform3D.Identity; }
    /// <summary>Finds how long the weapon in the hand is.</summary>
    public void Fit(int socket)
    {
        hand = null; if (rig.Socket(socket) is not { } s) return; Aabb? all = null; foreach (var m in PackGltf.FindNodes<MeshInstance3D>(s)) { var x = Transform3D.Identity; for (Node n = m; n != s && n is Node3D d; n = n.GetParent()) x = d.Transform * x; var b = x * m.GetAabb(); all = all is { } a ? a.Merge(b) : b; } if (all is not { } box || box.Size.Length() < .2f) return; hand = s; int axis = box.Size.X >= box.Size.Y && box.Size.X >= box.Size.Z ? 0 : box.Size.Y >= box.Size.Z ? 1 : 2; var mid = box.GetCenter(); Vector3 p = mid, q = mid; p[axis] = box.Position[axis]; q[axis] = box.End[axis]; /* The client's weapons all point along x. The lower end of a staff is often the longer one. */ (low, tip) = axis == 0 || p.Length() < q.Length() ? (p, q) : (q, p); rig.Holds(low, tip, s, Both); low = low.Lerp(tip, .45f);
    }
    /// <summary>Whether the left hand is free to take hold of the weapon as well.</summary>
    public bool Both;
    public void Swing(float from, float to, bool strong, Color? c = null) { wait = from; left = to - from; paint.SetShaderParameter("colour", (c ?? new Color(.78f, .86f, 1)) * (c is not null ? 1.6f : strong ? 1.35f : .8f)); }
    /// <summary>Where the tip of the weapon is.</summary>
    public Vector3 Tip => hand is { } h && IsInstanceValid(h) && h.IsInsideTree() ? h.GlobalTransform * tip : rig.Hand;
    public void Off() { left = 0; way.Clear(); mesh.ClearSurfaces(); }
    public override void _Process(double delta)
    {
        float dt = (float)delta; for (int i = way.Count - 1; i >= 0; i--) { var p = way[i]; p.Age += dt; if (p.Age > Lives) way.RemoveAt(i); else way[i] = p; } if (wait > 0) wait -= dt; else if (left > 0) { left -= dt; if (hand is { } h && IsInstanceValid(h) && h.IsInsideTree()) way.Add((h.GlobalTransform * low, h.GlobalTransform * tip, 0)); }
        mesh.ClearSurfaces(); if (way.Count < 2) return; mesh.SurfaceBegin(Mesh.PrimitiveType.TriangleStrip); const int fine = 4; int n = (way.Count - 1) * fine; for (int i = 0; i <= n; i++) { int k = Math.Min(i / fine, way.Count - 2); float t = i / (float)fine - k; (Vector3, Vector3, float) P(int j) => way[Math.Clamp(j, 0, way.Count - 1)]; var (a0, b0, _) = P(k - 1); var (a1, b1, g1) = P(k); var (a2, b2, g2) = P(k + 1); var (a3, b3, _) = P(k + 2); float u = i / (float)n; var c = new Color(1, 1, 1, 1 - Mathf.Lerp(g1, g2, t) / Lives); mesh.SurfaceSetColor(c); mesh.SurfaceSetUV(new(u, 0)); mesh.SurfaceAddVertex(a1.CubicInterpolate(a2, a0, a3, t)); mesh.SurfaceSetColor(c); mesh.SurfaceSetUV(new(u, 1)); mesh.SurfaceAddVertex(b1.CubicInterpolate(b2, b0, b3, t)); } mesh.SurfaceEnd();
    }
}

/// <summary>Something that flies. The hero's turn a little toward their mark; the enemies' fly straight, so that a step aside is enough.</summary>
public partial class Bolt : Node3D
{
    readonly bool mine; Vector3 way; readonly float speed, radius; float left; readonly string look; readonly School school; readonly FoeBody? on; readonly Action<FoeBody>? hit; public Action? Hits; public FoeBody? By; public float Burst, Size = 1; /// <summary>It ends a string and bursts accordingly.</summary>
    public bool Last; public Action<FoeBody>? Splash; WowFx? fx; VfxNode? comet; /// <summary>One of so many that a boss throws at once. 0: nobody's who is worth more than the client's own bolt.</summary>
    public int Boss; static Game G => Game.It; public override void _ExitTree() { if (comet is { } c && IsInstanceValid(c)) c.Release(.22f); comet = null; }
    public Bolt(bool mine, Vector3 from, Vector3 way, float speed, float range, float radius, string look, School school, FoeBody? on, Action<FoeBody>? hit) { this.mine = mine; this.way = way; this.speed = speed; left = range; this.radius = radius; this.look = look; this.school = school; this.on = on; this.hit = hit; Position = from; PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; }
    public override void _Ready() { Point(); Fx.Juice = Last ? 1 : 0; if (mine && Fx.Thrown(look) is { } thing) AddChild(thing); else fx = Fx.Missile(look, this, (school == School.Steel ? 1.2f : 1) * Size); Fx.Juice = 0; if (Boss > 0 && school != School.Steel) comet = Fx.Comet(this, school, look, Boss > 4 ? .8f : 1.15f, Boss > 4); Sounds.Play($"spell/{look}/fly", GlobalPosition, -8); }
    void Point() { var x = way.Normalized(); var z = x.Cross(Vector3.Up).Normalized(); GlobalBasis = new Basis(x, z.Cross(x), z); }
    public override void _Process(double delta)
    {
        float dt = Math.Min(.05f, (float)delta); if (dt <= 0) return; if (on is { } o && IsInstanceValid(o) && !o.Rules.Dead) { var to = (o.Chest - GlobalPosition).Normalized(); if (to.Dot(way) > .2f) way = way.Slerp(to, Math.Min(1, dt * 7)).Normalized(); } var a = GlobalPosition; var b = a + way * speed * dt; left -= speed * dt; var wall = G.Ray(a, b + way * .1f); GlobalPosition = b; Point(); if (school != School.Steel && Engine.GetProcessFrames() % 3 == 0) FxLights.Add(b, Fx.Tone(school, look), .9f, 5, .14f);
        if (mine) { foreach (var f in G.Foes.ToArray()) if (!f.Rules.Dead && f.Shown && Touch(a, b, f.GlobalPosition, f.Tall, f.Wide * .5f + radius)) { hit?.Invoke(f); End(f); return; } }
        else if (!G.Me.Rules.Dead && Touch(a, b, G.Me.GlobalPosition, 1.9f, .38f + radius)) { bool through = G.Me.Rules.Safe; Hits?.Invoke(); if (!through) { End(null); return; } Hits = null; }
        if (wall is { } w) { GlobalPosition = w.At + w.Normal * .15f; End(null, true); } else if (left <= 0) End(null, Burst > 0);
    }
    static bool Touch(Vector3 a, Vector3 b, Vector3 feet, float tall, float wide) { var ab = new Vector2(b.X - a.X, b.Z - a.Z); var p = new Vector2(feet.X - a.X, feet.Z - a.Z); float t = Math.Clamp(p.Dot(ab) / Math.Max(.0001f, ab.LengthSquared()), 0, 1), y = Mathf.Lerp(a.Y, b.Y, t) - feet.Y; return (p - ab * t).Length() < wide && y > -.5f && y < tall + .4f; }
    void End(FoeBody? struck, bool wall = false) { fx?.End(); if (Boss > 0 && school != School.Steel) Fx.Burst_(GlobalPosition, school, look, Boss > 4 ? .8f : 1.15f, Boss > 4); if (Last) Fx.Arrive(look, GlobalPosition, Burst > 0 ? Burst : 2); if (Last) { Fx.Ripple(GlobalPosition, Burst > 0 ? Burst * 1.25f : 1.7f, Burst > 0 ? .055f : .035f, .45f); G.Shake(.2f); } if (Burst > 0) { Fx.Ring(GlobalPosition, Burst, Fx.Tone(school, look), .28f); if (Splash is { } s) foreach (var f in G.Foes.ToArray()) if (f != struck && !f.Rules.Dead && f.Shown && f.GlobalPosition.DistanceTo(GlobalPosition) < Burst + f.Wide) s(f); } if (wall && look != "Arcane Missiles" && school != School.Steel) { Fx.Burst(look, GlobalPosition, .8f); Sounds.Play($"spell/{look}/hit", GlobalPosition, -6); } else if (school != School.Steel) FxLights.Add(GlobalPosition, Fx.Tone(school, look), 1.6f, 6, .25f); QueueFree(); }
}

/// <summary>A piece of ground where something is about to happen, or goes on happening.</summary>
public partial class Zone : Node3D
{
    readonly float radius, delay, lasts; readonly School school; readonly Color tone; readonly bool mine; /// <summary>Everything on the ground that would hurt the hero.</summary>
    public static readonly List<Zone> Bad = []; public float Radius => radius; public float Until => delay - clock; public override void _ExitTree() => Bad.Remove(this);  static Game G => Game.It; readonly string look; public Action? Lands, Burns; public Node3D? Follow; float clock, tick; bool landed; MeshInstance3D? warn, fire; Strike? skin;
    public Zone(Vector3 at, float radius, float delay, float lasts, School school, bool mine, string look) { Position = at; this.radius = radius; this.delay = delay; this.lasts = lasts; this.school = school; tone = Fx.Tone(school, look); this.mine = mine; this.look = look; PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; }
    public override void _Ready() { if (!mine) { Bad.Add(this); skin = new(new(Figure.Disc, radius) { Warn = delay, Lasts = lasts }, school, look, 1.7f); Round.Lay(skin.Mark, Position, radius); AddChild(skin.Mark); if (lasts > 0) skin.Walls(this); return; } AddChild(warn = Round.Lay(Round.Mark(1, new(radius * 2, 1.5f, radius * 2), mine ? tone with { A = .55f } : new(1, .20f, .10f, .9f)), Position, radius)); }
    public override void _Process(double delta)
    {
        float dt = (float)delta; clock += dt; if (Follow is { } f && IsInstanceValid(f)) GlobalPosition = f.GlobalPosition; if (warn is not null) Round.Set(warn, "full", Math.Clamp(clock / delay, 0, 1)); float past = clock - delay; skin?.Set(Math.Clamp(clock / Math.Max(.01f, delay), 0, 1), past < 0 ? 0 : Math.Min(1, past / .1f + .2f) * Math.Clamp((Math.Max(.35f, lasts) - past) / .4f, 0, 1), Math.Clamp(1 - past / .35f, 0, 1), clock, past);
        if (!landed && clock >= delay) { landed = true; warn?.QueueFree(); warn = null; Lands?.Invoke(); if (Lands is not null) { if (mine) Fx.Arrive(look, Position, radius); Fx.Area(look, Position, Math.Max(1, radius / 4), false); if (mine && school == School.Fire) Fx.Blaze(Position, radius); Fx.Ring(Position, radius, tone, .35f); FxLights.Add(Position + Vector3.Up * 1.5f, tone, 2.4f, radius * 2.4f, .5f); Sounds.Play($"spell/{look}/{(look == "Flamestrike" ? "cast" : "channel")}", Position, -2); } if (skin is not null) for (int i = 0; i < radius * 3; i++) { float a = GD.Randf() * Mathf.Tau, r = MathF.Sqrt(GD.Randf()) * radius * .9f; Fx.Spout(Position + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r), skin.Matter, skin.Tone, 1.5f); } if (lasts > 0 && skin is null) { AddChild(fire = Round.Lay(Round.Mark(3, new(radius * 2, 1.1f, radius * 2), tone), Position, radius)); } else if (skin is null) { QueueFree(); return; } }
        if (landed) { tick += dt; float over = clock - delay; if (fire is not null) Round.Set(fire, "power", Math.Clamp((lasts - over) / .5f, 0, 1)); if (tick >= .5f && over < lasts) { tick -= .5f; Burns?.Invoke(); for (int i = 0; i < 2; i++) { float a = GD.Randf() * Mathf.Tau, r = MathF.Sqrt(GD.Randf()) * radius * .85f; var spot = Position + new Vector3(Mathf.Cos(a) * r, .1f, Mathf.Sin(a) * r); if (skin is null) Fx.Ember(spot); else Fx.Spout(spot, skin.Matter, skin.Tone); } } if (over >= Math.Max(lasts, skin is null ? 0 : .35f)) QueueFree(); }
    }
}
/// <summary>The ground that a breath or a charge is about to fill. It turns with the boss until he has made up his mind.</summary>
public partial class Aim(FoeBody by, Move move) : Node3D
{
    float clock; readonly Strike skin = new(move.Way == Way.Cone ? new(Figure.Fan, move.Reach) { Wide = Mathf.DegToRad(move.Arc) } : new(Figure.Lane, 26) { Wide = by.Wide * 1.5f }, move.School, move.Fx ?? move.Name, 5);
    public override void _Ready() { PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; skin.Mark.Position = new(0, .5f, 0); AddChild(skin.Mark); }
    public override void _Process(double delta) { clock += (float)delta; if (!IsInstanceValid(by) || by.Rules.Doing != move || by.Rules.Mood != Mood.Telling) { QueueFree(); return; } GlobalPosition = by.GlobalPosition; Rotation = new(0, by.Rules.Facing, 0); skin.Set(Math.Clamp(clock / move.Tell, 0, 1), 0, 0, clock, 0); }
}
