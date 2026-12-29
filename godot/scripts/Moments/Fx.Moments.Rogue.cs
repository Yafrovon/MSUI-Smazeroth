using Arpg.Client.Vfx;
using Godot;
namespace Legends;

public static partial class Fx
{
    // ───────────── postures that the four later classes share ─────────────
    const string Low_ = "H 0 -.22 .02 B 30 0 0 T 0 0 0 R .30 .40 -.22 L -.26 .46 .24 r .14 0 -.24 l -.13 0 .20 N -20 0 0 W 0 .1 1 t 0 0 0", CutR = "R -.24 .62 .42 L -.34 .50 -.20 T 0 -40 0 B 14 -10 0 N 0 20 0 H 0 -.14 .08 r .12 0 -.28 l -.14 0 .24 W -.9 0 .4 t 0 0 0", CutL = "R .46 .60 .30 L -.10 .58 .36 T 0 44 0 B 14 10 0 N 0 -20 0 H 0 -.14 .08 r .16 0 .20 l -.12 0 -.26 W .9 0 .4 t 0 0 0", Rise_ = "R .14 1.12 .26 L -.30 .44 -.10 T 0 0 0 B -14 0 0 N -20 0 0 H 0 .03 0 r .12 0 -.06 l -.12 0 .10 W 0 1 .2 t 34 34 0", Down_ = "R .04 .34 .46 L -.24 .42 .10 T 0 0 0 B 34 0 0 N -10 0 0 H 0 -.22 .06 r .16 0 -.28 l -.13 0 .24 W 0 -.5 .9 t 0 0 0", Wide_ = "R .50 .80 .02 L -.50 .80 .02 T 0 0 0 B -8 0 0 N -8 0 0 H 0 -.04 0 r .15 0 -.10 l -.15 0 .10 W .8 .4 0 E .3 .2 -.6 F -.3 .2 -.6 t 0 0 0", Sky_ = "R .26 1.10 .10 L -.26 1.10 .10 T 0 0 0 B -14 0 0 N -26 0 0 H 0 .01 0 r .13 0 -.10 l -.13 0 .12 W 0 1 .1 t 16 16 0", Push_ = "R .14 .76 .54 L -.14 .76 .54 T 0 0 0 B 14 0 0 N -8 0 0 H 0 -.12 .06 r .14 0 -.28 l -.13 0 .22 W 0 .5 .8 t 0 0 0", Tuck_ = "H 0 0 0 r .10 .24 .06 l -.10 .30 .10 R .20 .70 .30 L -.20 .70 .30 B 22 0 0 N -10 0 0 t 40 40 0";
    /// <summary>Where nobody else moves it, the body goes the way the rules would take it.</summary>
    static void Walk(Moment m) { if (m.Run is not null) return; int nr = Duel.Supers.All.First(s => s.Class == m.Class && s.Name == m.Name).Nr; var s = Duel.Supers.Of(m.Class, nr); m.While(0, m.Long, _ => { var g = s.Gone(m.Clock); m.Extra = new(g.X, g.Y, g.Z); }); }
    /// <summary>A thick cut through somebody, with everything that belongs to it.</summary>
    static void Gash(Moment m, VfxPalette p, float when, Func<Vector3> at, float size, float roll, bool back = false, float time = .5f, float shake = .25f, bool blood = true) => m.On(when, () => { var a = at(); var n = Node(a, m.Yaw); Edge(n, p, default, size, roll, 0, time, 1.9f, back); Edge(n, Light, default, size * .82f, roll + 4, .03f, time * .8f, 1.2f, back); Star(n, p, default, size * 1.8f); Streaks(n, p, default, new Basis(Vector3.Back, Mathf.DegToRad(-roll)) * Vector3.Right * (back ? -1 : 1), 60, 26, 15, .8f, .4f, 6); if (blood) Blood(a, m.Ahead, 9); FxLights.Add(a, p.Mid, 3, 7, .3f); Ripple(a, size, .04f, .34f); m.Shake(shake); });
    /// <summary>A knife that is only light and edge, cheap enough to have dozens of. Its point is up on +Y.</summary>
    static Node3D Knife_(VfxPalette p, float tall, float glow = 1.9f) { var a = new Node3D(); var blade = VfxBuild.SolidMaterial(0, p.Mid, p.Hot, glow); var dark = VfxBuild.SolidMaterial(0, new(.14f, .11f, .16f), p.Mid, glow * .4f); void Put(Mesh mesh, Material x, Vector3 at, Vector3 size) { var i = VfxBuild.Instance(mesh, x, at * tall, size * tall); i.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; a.AddChild(i); } Put(VfxBuild.Cone, blade, new(0, .22f, 0), new(.105f, .60f, .030f)); Put(VfxBuild.Box, dark, new(0, -.10f, 0), new(.30f, .05f, .07f)); Put(VfxBuild.Rod, dark, new(0, -.26f, 0), new(.035f, .28f, .035f)); return a; }
    /// <summary>Night falls around a place: what lies behind the two is dark, they themselves are not.</summary>
    static void Night(Moment m, float when, float time, float r, Func<Vector3> at, Color? c = null) => m.On(when, () => { var paint = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, CullMode = BaseMaterial3D.CullModeEnum.Front, AlbedoColor = (c ?? new Color(.015f, .008f, .03f)) with { A = 0 }, DisableFog = true, RenderPriority = -5 }; var n = Free(at()); var b = new MeshInstance3D { Mesh = ball, MaterialOverride = paint, Scale = Vector3.One * r, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; n.Add(b, 0, time, null, (x, t) => { float s = t * time; paint.AlbedoColor = paint.AlbedoColor with { A = .90f * Math.Min(Math.Clamp(s / .22f, 0, 1), Math.Clamp((time - s) / .22f, 0, 1)) }; x.Node.Scale = Vector3.One * r * (.7f + .3f * Out(s / .3f)); }); });
    static void Puff_(Vector3 at, float yaw, float size = 1) { var n = Node(at, yaw); Mist(n, new(.11f, .05f, .17f, .7f), Vector3.Up * .8f, Vector3.Up, 170, (int)(18 * size), 4 * size, 1.7f * size, .7f); Floor(n, 0, Wraith, 2.2f * size, 0, .4f, 1.2f); Motes(n, Wraith, .8f * size, 12, .9f, 2.4f); }

    static IEnumerable<Moment> Rogues()
    {
        // ── Five times through somebody. He puts the daggers away, and only then it hurts.
        yield return new("Rogue", "A thousand cuts", 4.3f, "Ready1H", "18849 0 6", $"""
            0.0 s  {One}
            0.40 s {Low_}
            1.10 s H 0 -.30 -.02 B 40 0 0 R .36 .36 -.30 L -.32 .42 -.24 r .15 0 -.34 l -.13 0 .22
            1.30 l {CutR}
            1.52 l {CutL}
            1.74 l {CutR}
            1.96 l {CutL}
            2.18 l {CutR} S 0 -120 0
            2.42 s H 0 -.06 0 B 6 0 0 T 0 0 0 N 0 0 0 R .22 .74 .34 L -.22 .74 .34 r .12 0 -.10 l -.12 0 .10 W -.6 .2 .4 S 0 -180 0
            2.92 s R .14 .54 .16 L -.14 .54 .16 H 0 -.04 0 N 8 0 0
            3.5 s  N 0 0 0
            4.1 s  {One} S 0 -180 0
            """, """
            0.0 110 7 6.0 1.3 1.0 46
            1.1 96 6 7.6 1.4 3.6 50
            2.2 60 9 9.4 1.5 5.0 52
            2.9 24 6 6.4 1.4 4.0 46
            4.3 30 10 8.0 1.4 5.0 48
            """, m =>
        {
            Walk(m); (float T, float R0, float F0, float R1, float F1, float Roll)[] cuts = [(1.18f, 0, 0, 0, 8.8f, 16), (1.42f, 0, 8.8f, 2.6f, 3.8f, -56), (1.64f, 2.6f, 3.8f, -2.6f, 7.6f, 66), (1.86f, -2.6f, 7.6f, 2.5f, 7.8f, -10), (2.08f, 2.5f, 7.8f, -.6f, 3, 44)]; m.On(.1f, () => { m.Say("attack", -4); m.Sound("spell/Vanish/cast", 1); }); m.On(1.05f, () => { m.Say("strong", 2); m.Sound("spell/Shadowstep/cast", 2); });
            m.While(.25f, 1.15f, k => { if (!m.Nth(3)) return; var n = Node(m.Feet); Mist(n, new(.12f, .05f, .18f, .6f), Vector3.Up * .3f, Vector3.Up, 80, 3, 2, 1.4f, .7f); Motes(n, Wraith, .9f, 3, .8f, 2.6f, .11f); }); Night(m, 1.0f, 2.1f, 15, () => m.P(0, 1, 6));
            for (int i = 0; i < cuts.Length; i++)
            {
                var q = cuts[i]; int nr = i; Vector3 A() => m.P(q.R0, 1.1f, q.F0); Vector3 B() => m.P(q.R1, 1.1f, q.F1); m.On(q.T, () => { Puff_(m.P(q.R0, 0, q.F0), m.Yaw, .9f); m.Sound("swing/2", 3); }); Ray(m, Wraith, q.T, .28f, .55f, A, B, 1.6f); Ray(m, Gore, q.T + .06f, 2.98f - q.T, .055f, A, B, 2.6f); Gash(m, nr % 2 == 0 ? Gore : Wraith, q.T + .12f, () => m.Foe.Chest, 2.0f, q.Roll, nr % 2 == 1, .5f, .3f); m.On(q.T + .12f, () => { m.Sound("crit/7/flesh", 2); m.Foe.Hit(); });
                Copy(m, Wraith, q.T, .42f, s => Put(m.P(Mathf.Lerp(q.R0, q.R1, .35f), 0, Mathf.Lerp(q.F0, q.F1, .35f)), new Basis(Vector3.Up, m.Yaw)), null, 1.3f, .5f);
            }
            m.On(2.93f, () => { m.Sound("parry/metal", 4); m.Sound("spell/Eviscerate/hit", 6); m.Sound("spell/Mortal Strike/hit", 4); m.Slowly(.3f, .15f); m.Shake(1); var at = m.Foe.Chest; Blood(at, Vector3.Up, 40); foreach (var q in cuts) { var n = Node(at, m.Yaw); Edge(n, Gore, default, 3.1f, q.Roll, GD.Randf() * .05f, .6f, 2.1f, q.Roll < 0); } var g = Flat(m, 0, 0, 6); Star(Node(at), Gore, default, 8); Dome(g, Gore, 3.4f, 0, .5f, 1.2f, from: .1f); Floor(g, 0, Gore, 6, 0, .6f, 1.6f); Floor(g, 3, Wraith, 3, 0, 2, 1.5f); Streaks(Node(at), Gore, default, Vector3.Up, 150, 80, 20, 1, .5f, 7); FxLights.Add(at, Gore.Mid, 5, 13, .5f); Ripple(at, 5, .08f, .5f); m.Foe.Fling(m.D(new(0, 9, 8)), new(5, 0, 2)); });
        });
        // ── A dagger as long as a man. It passes by, turns, and comes from behind.
        yield return new("Rogue", "The blade that comes back", 3.6f, "Ready1H", "18849 0 12", $"""
            0.0 s  {One}
            0.40 s H 0 -.16 -.06 B 6 40 0 T 0 40 0 N 0 -40 0 R .46 .86 -.30 L -.16 .72 .40 W .4 .8 -.3 r .15 0 -.26 l -.13 0 .22
            0.82 s H 0 -.20 -.10 T 0 56 0 R .44 .94 -.40
            0.98 i {CutR} R -.20 .66 .50
            1.40 s H 0 -.10 .02
            2.10 s {One} L -.10 .60 .30
            2.60 s R .34 .96 .40 H 0 -.06 0 B -4 0 0 T 0 10 0 W 0 1 0
            2.78 i R .40 .66 -.10 T 0 40 0 H 0 -.14 -.04 B 0 14 0
            3.4 s  {One}
            """, """
            0.0 40 8 5.6 1.4 .6 46
            0.9 24 7 7.0 1.5 2.6 50
            1.6 14 12 10.6 1.6 7.0 54
            2.4 20 11 11.0 1.5 7.4 52
            3.6 30 8 7.0 1.4 3.0 46
            """, m =>
        {
            Walk(m); m.On(.15f, () => { m.Say("attack", -2); m.Sound("spell/Shadowstep/cast", 1); }); m.While(.3f, .92f, k => { if (m.Nth(2)) { Star(Node(m.Hand), Wraith, default, .8f + 1.6f * k); FxLights.Add(m.Hand, Wraith.Mid, 2.4f, 6, .1f); } }); Vector3 from = default, far = default;
            m.On(.95f, () => { from = m.Hand; m.Say("strong", 3); m.Sound("swing/2", 5); far = m.P(-1.5f, 1.5f, Math.Min(m.Clear(19) - 1, 18)); var n = Node(m.Hand, m.Yaw); Star(n, Wraith, default, 4); Dome(n, Wraith, 1.8f, 0, .35f, 1.3f, from: .1f); });
            Vector3 At(float c) { var foe = m.Foe.Chest; if (c < 1.42f) return from.Lerp(foe, (c - .95f) / .47f); if (c < 1.85f) return foe.Lerp(far, Out((c - 1.42f) / .43f)); if (c < 2.35f) { float k = Ease((c - 1.85f) / .5f); var side = m.Right * 4.5f; return far.Lerp(foe, k) + side * MathF.Sin(k * Mathf.Pi) * .8f; } return foe.Lerp(m.Hand, Ease((c - 2.35f) / .42f)); }
            Lead(m, .95f, 1.82f, () => Arms(Fang, Wraith, 3.0f, 2.2f, true), s => new Transform3D(new Basis(Vector3.Up, -s * 27) * new Basis(Vector3.Right, 1.45f), At(.95f + s)), Wraith, 1.1f); m.While(.95f, 2.77f, k => { if (!m.Nth(2)) return; var at = At(m.Clock); var n = Free(at); Cut(n, m.Nth(4) ? Violet : Wraith, 1.7f, 350, 0, 0, .22f, 1.2f, 0, .55f); Motes(n, Wraith, .5f, 2, .8f, .6f, .12f); FxLights.Add(at, Wraith.Mid, 2.6f, 7, .12f); }); m.While(.95f, 2.7f, k => { if (m.Nth(5)) m.Sound("swing/0", 1); });
            Gash(m, Gore, 1.42f, () => m.Foe.Chest, 2.3f, 6, false, .5f, .4f); m.On(1.42f, () => { m.Sound("crit/7/flesh", 4); m.Foe.Hit(); }); Gash(m, Gore, 2.35f, () => m.Foe.Chest, 2.9f, -8, true, .6f, .7f); Gash(m, Wraith, 2.37f, () => m.Foe.Chest, 2.6f, 172, false, .55f, .5f);
            m.On(2.35f, () => { m.Sound("spell/Eviscerate/hit", 6); m.Slowly(.2f, .2f); var g = Node(m.Foe.At, m.Yaw); Floor(g, 0, Wraith, 5, 0, .6f, 1.5f); Dome(g, Wraith, 2.6f, 0, .45f, 1.2f, from: .1f); Blood(m.Foe.Chest, -m.Ahead, 26); m.Foe.Fling(m.D(new(0, 8, 4)), new(-5, 0, 2)); }); m.On(2.77f, () => { m.Sound("parry/metal", 2); Star(Node(m.Hand), Wraith, default, 3.4f); Streaks(Node(m.Hand), Wraith, default, -m.Ahead, 60, 18, 9, .6f, .3f); });
        });
        // ── He falls into the ground and comes up under somebody else, behind two blades that close.
        yield return new("Rogue", "The trapdoor", 4.4f, "Ready1H", "18849 0 7", $"""
            0.0 s  {One}
            0.40 s {Sky_} R .20 1.0 .24 L -.20 1.0 .24
            0.62 i H 0 -.30 .02 B 44 0 0 R .20 .14 .34 L -.20 .14 .34 N -10 0 0 r .16 0 -.16 l -.16 0 .16
            0.90 s H 0 -.10 0 B 0 0 0 R .16 1.0 .10 L -.16 1.0 .10
            1.50 s {Low_}
            2.80 s {Low_} R .24 .30 -.20
            3.02 o {Rise_} L -.20 .96 .20
            3.30 s B -20 0 0 R .22 1.14 -.06 L -.26 .90 -.10
            3.62 i {Down_}
            4.2 s  {One}
            """, """
            0.0 64 8 6.0 1.3 .6 46
            0.9 58 14 7.4 .8 2.4 50
            1.6 44 13 8.8 1.0 5.6 52
            2.4 38 10 9.0 1.6 6.6 54
            3.1 36 -2 9.6 3.0 6.6 58
            4.4 36 10 9.0 1.4 6.4 48
            """, m =>
        {
            Walk(m); m.On(.2f, () => { m.Say("attack", -4); m.Sound("spell/Vanish/cast", 2); }); m.On(.62f, () => { Pit(m.P(0, 0, 0), m.Yaw, 1.25f, Wraith, 1.5f); m.Sound("spell/Shadow Nova/pre", 4); m.Shake(.35f); Puff_(m.P(0, 0, 0), m.Yaw, 1.2f); });
            for (int i = 0; i < 8; i++) { int k = i; m.On(1.04f + .058f * k, () => { var at = m.P(.35f * MathF.Sin(k * 2.1f), 0, .9f + .78f * k); Heave(at, m.Yaw + k, .5f + .05f * k, 1.2f); var g = Node(at, m.Yaw); Lay(g, 3, Wraith, 1.5f, 0, .9f, 1.3f); Mist(g, new(.10f, .04f, .16f, .7f), Vector3.Up * .1f, Vector3.Up, 60, 7, 2.4f, 1.5f, .7f); m.Shake(.12f); if (k % 2 == 0) m.Sound("spell/Mind Flay/cast", -2); }); }
            Vector3 Hole() => m.P(0, 0, 7); m.On(1.55f, () => { Pit(Hole(), m.Yaw, 1.9f, Wraith, 2.35f, 3); m.Shake(.6f); m.Sound("spell/Shadow Nova/hit", 4); m.Foe.Led(.35f, k => Hole() + Vector3.Down * .8f * k); m.Foe.Pose("R .50 .92 .10 L -.50 .92 .10 B -8 0 0 N -20 0 0", 1.4f); var g = Node(Hole(), m.Yaw); Floor(g, 0, Wraith, 5, 0, .6f, 1.5f); FxLights.Add(Hole() + Vector3.Up, Wraith.Mid, 4, 9, .6f); }); for (int i = 0; i < 5; i++) { int k = i; m.On(1.62f + .03f * k, () => { float a = k * Mathf.Tau / 5; var way = new Vector3(MathF.Sin(a), 0, MathF.Cos(a)); Lash(Shade, Hole() + way * 1.3f, -way * .5f, 2.1f, .17f, 1.35f, k * 1.7f, 1.2f, 1, .16f); }); }
            // The jaws of the trap.
            foreach (int side in new[] { -1, 1 }) { int q = side; Lead(m, 1.75f, 1.35f, () => Arms(Glaive, q < 0 ? Gore : Wraith, 4.6f, 2.2f), s => { float up = Out(s / .4f), shut = In((s - .46f) / .14f), after = MathF.Exp(-Math.Max(0, s - .6f) * 12) * MathF.Sin(Math.Max(0, s - .6f) * 70) * .05f; float a = Mathf.Lerp(1.05f, -.62f, shut) + after; return new Transform3D(new Basis(m.Ahead, 0) * Along(m.Right * q * MathF.Sin(a) + Vector3.Up * MathF.Cos(a)), Hole() + m.Right * q * 1.75f + Vector3.Up * (-4.4f * (1 - up) - .2f) + m.Ahead * q * .22f); }); }
            m.On(2.2f, () => m.Sound("swing/2", 5)); Gash(m, Gore, 2.35f, () => Hole() + Vector3.Up * 1.1f, 2.9f, 42, false, .55f, .7f); Gash(m, Wraith, 2.36f, () => Hole() + Vector3.Up * 1.1f, 2.9f, -42, true, .55f, .5f); m.On(2.35f, () => { m.Sound("parry/heavy", 5); m.Sound("spell/Mortal Strike/hit", 5); m.Slowly(.16f, .25f); m.Foe.Hit(); });
            m.On(2.98f, () => { m.Say("strong", 5); m.Sound("spell/Shadowstep/cast", 5); m.Sound("spell/Eviscerate/hit", 6); m.Slowly(.3f, .15f); m.Shake(1.1f); var g = Node(Hole(), m.Yaw); Post(g, Wraith, 1.0f, 12, 0, .5f, 1.5f); Star(g, Wraith, Vector3.Up * 1.4f, 7); Dome(g, Wraith, 3.4f, 0, .5f, 1.3f, from: .1f); Floor(g, 0, Wraith, 6.5f, 0, .7f, 1.7f); Streaks(g, Gore, Vector3.Up * .4f, Vector3.Up, 26, 70, 26, 1.2f, .6f, 9); Boulders(g, Wraith, 18, 2.4f, 5, .4f, 0, 1.5f); Mist(g, new(.12f, .05f, .18f, .7f), Vector3.Up * .3f, Vector3.Up, 50, 40, 12, 2.6f, 1.2f); for (int i = 0; i < 4; i++) Edge(g, i % 2 == 0 ? Gore : Wraith, Vector3.Up * (1.6f + .5f * i), 3.2f, -84 + 8 * i, .04f * i, .6f, 2.0f, true, 0, i * 40 - 60); FxLights.Add(Hole() + Vector3.Up * 2, Wraith.Mid, 6, 14, .6f); Ripple(Hole() + Vector3.Up * 1.4f, 5.5f, .08f, .55f); Blood(Hole() + Vector3.Up * 1.4f, Vector3.Up, 34); m.Foe.Fling(m.D(new(0, 13, 3)), new(6, 0, 2)); });
        });
        // ── One turn in the air, knives to all sides. Then they come home.
        yield return new("Rogue", "Ring of knives", 3.1f, "Ready1H", "18849 0 3", $"""
            0.0 s  {One}
            0.38 s {Low_} R -.10 .60 .34 L .10 .60 .34
            0.85 o {Tuck_} R -.16 .74 .34 L .16 .74 .34 S 0 220 0
            1.02 i {Wide_} t 40 40 0 S 0 400 0
            1.25 s S 0 460 0 r .14 .06 -.10 l -.14 .10 .10
            1.55 i {Low_} S 0 720 0 R .40 .30 .10 L -.40 .30 .10
            1.80 s {Wide_} S 0 720 0 H 0 -.10 0
            1.98 i R .10 .70 .36 L -.10 .70 .36 B 12 0 0 H 0 -.14 0
            2.9 s  {One} S 0 720 0
            """, """
            0.0 60 8 6.4 1.4 1.0 48
            0.9 52 -4 8.0 2.4 .6 54
            1.5 48 16 11.0 1.4 .4 54
            2.0 44 18 11.0 1.2 .4 52
            3.1 40 10 8.0 1.4 1.0 48
            """, m =>
        {
            Walk(m); m.On(.35f, () => { Dust(m.Feet, 2); m.Say("attack", 1); m.Sound("swing/2", 2); }); m.While(.45f, 1.0f, k => { if (m.Nth(2)) { var n = Node(m.Body); Cut(n, Blade, 1.5f + .5f * k, 340, 8, 0, .24f, 1.2f, 0, .55f, m.Nth(4)); } }); const int many = 16; var mid = Vector3.Zero;
            m.On(1.0f, () => { mid = m.Feet with { Y = m.P(0, 0, 0).Y }; m.Say("strong", 3); m.Sound("spell/Blade Flurry/cast", 4); m.Sound("swing/2", 6); m.Shake(.5f); var n = Node(m.Body); Star(n, Blade, default, 6); Dome(n, Blade, 3, 0, .36f, 1.3f, from: .1f); for (int i = 0; i < 6; i++) Edge(n, i % 2 == 0 ? Blade : Silver, new Basis(Vector3.Up, i * Mathf.Tau / 6) * new Vector3(0, -.3f, -3.4f), 3.6f, 0, .012f * i, .5f, 1.9f, false, 84, -i * 60); Ripple(m.Body, 6, .07f, .5f); });
            for (int i = 0; i < many; i++) { float a = i * Mathf.Tau / many + .13f; int k = i; var way = new Vector3(MathF.Sin(a), 0, MathF.Cos(a)); float far = 5.2f + .9f * (k % 3); Lead(m, 1.0f, 1.02f, () => (Knife_(k % 3 == 0 ? Wraith : Blade, 1.35f), null), s => { var from = mid + Vector3.Up * 2.8f + way * .6f; var spot = Grounded(mid + way * far) + Vector3.Up * .42f; float back = In((s - .66f) / .28f); if (s < .17f) { float q = s / .17f; return Put(from.Lerp(spot, q), spot - from); } if (s < .66f) { float shiver = MathF.Exp(-(s - .17f) * 14) * MathF.Sin((s - .17f) * 90) * .12f, lift = Ease((s - .48f) / .18f); return new Transform3D(Along((way * .5f + Vector3.Down).Normalized()) * new Basis(Vector3.Right, shiver) * new Basis(Vector3.Right, lift * 2.2f), spot + Vector3.Up * lift * .7f); } var goal = m.Body; return Put((spot + Vector3.Up * .7f).Lerp(goal, back), goal - spot); }, k % 3 == 0 ? Wraith : Blade, .30f); }
            m.On(1.18f, () => { m.Sound("hit/7/plate", 3); for (int i = 0; i < 8; i++) { float a = i * Mathf.Tau / 8; Dust(mid + new Vector3(MathF.Sin(a), 0, MathF.Cos(a)) * 5.6f, .8f); } }); m.On(1.62f, () => { m.Sound("spell/Shadowstep/cast", 2); Lay(Node(mid, m.Yaw), 5, Wraith, 6.5f, 0, .5f, 1.2f); });
            m.On(1.95f, () => { m.Sound("crit/7/flesh", 5); m.Sound("spell/Eviscerate/hit", 4); m.Slowly(.2f, .2f); m.Shake(.8f); var n = Node(m.Body); Star(n, Wraith, default, 6); Dome(n, Wraith, 3.4f, 0, .45f, 1.3f, from: .1f); var g = Node(mid, m.Yaw); Floor(g, 0, Wraith, 8, 0, .6f, 1.7f); for (int i = 0; i < 8; i++) Edge(n, i % 2 == 0 ? Wraith : Blade, new Basis(Vector3.Up, i * Mathf.Tau / 8) * new Vector3(0, -.1f + .1f * (i % 3), -2.6f), 2.9f, 0, .01f * i, .5f, 1.9f, true, 80, -i * 45); Streaks(n, Blade, default, new(1, 0, 0), 180, 70, 20, 1, .4f, 3); Blood(m.Foe.Chest, m.Ahead, 24); FxLights.Add(m.Body, Wraith.Mid, 5, 12, .5f); Ripple(m.Body, 6, .08f, .5f); m.Foe.Hit(); m.Foe.Fling(m.D(new(0, 8, 7)), new(5, 0, 2)); });
        });
        // ── One bottle. What is in it has teeth.
        yield return new("Rogue", "The alchemist", 4.2f, "Ready1H", "18849 0 8.5", $"""
            0.0 s  {One}
            0.40 s L -.10 .78 .34 R .30 .60 .10 N -10 0 0 H 0 -.06 0
            0.80 s R .46 .96 -.30 L -.20 .66 .34 T 0 44 0 B -4 24 0 N 0 -40 0 H 0 -.14 -.08 r .15 0 -.26 l -.13 0 .20
            1.14 i {CutR} R -.10 .60 .52 H 0 -.12 .08
            1.60 s {One} N -8 0 0
            2.20 s R .26 .74 .36 L -.26 .74 .36 H 0 -.06 0
            3.05 s {Rise_} R .16 1.02 .30
            3.14 i R .10 .56 .48 H 0 -.12 .06 B 16 0 0
            4.0 s  {One}
            """, """
            0.0 40 8 5.8 1.4 .6 46
            1.1 34 8 7.2 1.6 3.0 50
            1.8 30 6 10.0 2.2 6.4 54
            3.1 26 8 11.0 2.2 7.4 56
            4.2 30 10 10.0 1.6 6.6 50
            """, m =>
        {
            Walk(m); m.On(.3f, () => { m.Say("attack", -5); m.Sound("spell/Envenom/pre", 2); }); Vector3 from = default; Vector3 There_() => m.P(0, 0, 8.5f); m.While(.35f, 1.14f, k => { if (m.Nth(3)) { Star(Node(m.Hand), Venom, default, 1.2f); Motes(Node(m.Hand), Venom, .2f, 2, .8f, .8f, .09f, 0); FxLights.Add(m.Hand, Venom.Mid, 2, 5, .12f); } });
            m.On(1.14f, () => { from = m.Hand; m.Sound("swing/2", 2); }); Lead(m, 1.14f, .48f, () => { var h = new Node3D(); void P(Mesh q, Color c, Color g, float e, Vector3 at, Vector3 s) { var x = VfxBuild.Instance(q, VfxBuild.SolidMaterial(0, c, g, e), at, s); x.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; h.AddChild(x); } P(VfxBuild.Ball, Venom.Mid, Venom.Hot, 2.6f, default, Vector3.One * .26f); P(VfxBuild.Rod, new(.5f, .8f, .4f), Venom.Mid, .8f, Vector3.Up * .30f, new(.08f, .22f, .08f)); P(VfxBuild.Rod, new(.4f, .26f, .14f), Venom.Mid, 0, Vector3.Up * .44f, new(.09f, .09f, .09f)); return (h, null); }, s => { float k = s / .48f; return Put(from.Lerp(There_() + Vector3.Up * .2f, k) + Vector3.Up * MathF.Sin(k * Mathf.Pi) * 2.6f, new Basis(Vector3.Right, -s * 20)); }, Venom, .5f);
            void Cloud_(float size, float time) { var g = Node(There_(), m.Yaw); Mist(g, new(.30f, .52f, .08f, .55f), Vector3.Up * .5f, Vector3.Up, 85, 34, 5 * size, 2.8f * size, time, ring: 1); Mist(g, new(.12f, .26f, .04f, .6f), Vector3.Up * .2f, Vector3.Right, 180, 24, 6 * size, 2.4f * size, time * .8f); Motes(g, Venom, 2.6f * size, 60, time, 1.8f, .15f, 0); Lay(g, 2, Venom, 3.6f * size, 0, time, 1.0f); }
            m.On(1.62f, () => { m.Sound("spell/Acid Spit/hit", 5); m.Sound("spell/Poison Bolt/hit", 5); m.Shake(.4f); Cloud_(1, 1.7f); var g = Node(There_(), m.Yaw); Star(g, Venom, Vector3.Up * .5f, 5); Dome(g, Venom, 3.4f, 0, .5f, 1.2f, squash: .6f, from: .1f); Floor(g, 0, Venom, 5, 0, .6f, 1.5f); Shards(g, Leaf, Vector3.Up * .3f, Vector3.Up, 80, 34, 9, .2f, .8f, 14); FxLights.Add(There_() + Vector3.Up, Venom.Mid, 4, 10, .6f); m.Foe.Hit(); });
            // Three snakes out of the cloud. Each has a time to strike, and the last strike is that of all three.
            float[] bites = [2.3f, 2.62f, 3.1f]; for (int i = 0; i < 3; i++) { int k = i; m.On(1.68f + .07f * k, () => { float a = k * Mathf.Tau / 3 + .5f; var out_ = m.Right * MathF.Sin(a) + m.Ahead * MathF.Cos(a); var root = Grounded(There_() + out_ * 1.9f); float born = 1.68f + .07f * k; Vector3 Head(float c) { var rest = root + Vector3.Up * (3.3f + .3f * k) + out_ * .5f + m.Right * MathF.Sin(c * 5 + k * 2) * .5f; var foe = m.Foe.Chest + Vector3.Up * .1f; float hit = 0; foreach (float t in new[] { bites[k], 3.1f }) hit = Math.Max(hit, c < t ? In((c - t + .16f) / .16f) : 1 - Ease((c - t - .08f) / .35f)); return rest.Lerp(foe, hit); } var l = new Limb(Venom, 3.75f - born, (s, t) => { float c = born + s; var h = Head(c); var up = root + Vector3.Up * 2.9f + out_ * 1.1f; float q = 1 - t; var p = root * q * q + up * 2 * q * t + h * t * t; return p + m.Right * MathF.Sin(t * 7 - s * 7 + k) * .22f * MathF.Sin(t * Mathf.Pi); }, (s, t) => Vector3.Down + out_ * -.6f, t => { float r = .30f * (t < .82f ? .75f + .35f * MathF.Sin(t * 3) : t < .95f ? 1.35f : .55f); return new(r * (t > .82f ? 1.25f : 1), r * (t > .82f ? .8f : 1)); }, 0, 1.5f, .30f, .4f, root.Y); World.AddChild(l); m.Sound("voice/14559/aggro", 2); }); }
            foreach (float t in bites[..2]) m.On(t, () => { m.Sound("voice/14559/attack", 4); m.Sound("spell/Rend/hit", 3); var n = Node(m.Foe.Chest, m.Yaw); Jaws(n, Venom, Venom, default, 1.3f, 0, .3f); Dome(n, Venom, 1.7f, 0, .35f, 1.2f, from: .1f); Blood(m.Foe.Chest, Vector3.Up, 12); m.Shake(.35f); m.Foe.Hit(); });
            m.On(3.1f, () => { m.Say("strong", 4); m.Sound("voice/14559/attack", 6); m.Sound("spell/Shadow Nova/hit", 6); m.Sound("spell/Envenom/hit", 6); m.Slowly(.25f, .18f); Crash(m, There_(), Venom, 4.2f, new(.20f, .26f, .12f), 1); Cloud_(1.4f, 1.3f); var n = Node(m.Foe.Chest, m.Yaw); Jaws(n, Venom, Venom, default, 2.2f, 0, .5f); Star(n, Venom, default, 8); Dome(n, Venom, 3.6f, 0, .5f, 1.4f, from: .1f); m.Foe.Fling(m.D(new(0, 9, 5)), new(5, 0, -2)); });
        });
        // ── A noose, a jerk, and somebody hangs high up over a bed of blades.
        yield return new("Rogue", "The snare", 3.6f, "Ready1H", "18849 0 6.5", $"""
            0.0 s  {One}
            0.36 s R .46 .92 -.24 L -.14 .70 .34 T 0 40 0 B 0 20 0 N 0 -34 0 H 0 -.12 -.06 r .15 0 -.24 l -.13 0 .20
            0.80 i R .02 .62 .54 T 0 -30 0 B 16 -8 0 N 0 20 0 H 0 -.14 .08
            1.02 s R .10 .80 .50 L -.04 .72 .44 B 6 0 0 T 0 0 0 N 0 0 0
            1.40 i R .16 .46 -.10 L .04 .44 -.06 H 0 -.28 -.14 B -10 20 0 r .15 0 .20 l -.15 0 -.16
            2.05 s R .14 .50 -.06 L -.34 1.0 -.10 H 0 -.22 -.10 T 0 -30 0
            2.22 i L -.04 .70 .52 T 0 20 0 B 10 0 0
            2.42 s H 0 -.18 0
            3.4 s  {One}
            """, """
            0.0 44 8 6.0 1.4 1.0 48
            1.0 40 4 8.0 2.0 3.6 52
            1.6 34 -4 10.0 3.4 4.8 58
            2.5 34 6 10.0 2.0 5.2 54
            3.6 34 10 8.6 1.5 4.6 48
            """, m =>
        {
            Walk(m); Vector3 Beam_() => m.P(0, 7.4f, 5.6f); m.On(.2f, () => m.Say("attack", -3)); m.On(.78f, () => { m.Sound("swing/2", 3); m.Sound("spell/Garrote/cast", 3); });
            Vector3 Foot() => m.Foe.At + Vector3.Up * (m.Foe.Tall * .52f); m.On(.8f, () => { World.AddChild(new Limb(Smoke, 1.52f, (s, t) => { float c = .8f + s; var h = m.Hand; if (c < 1.06f) { var end = m.Hand.Lerp(Foot(), Out(s / .22f)); return h.Lerp(end, t) + Vector3.Up * MathF.Sin(t * Mathf.Pi) * (1.3f - 3.0f * s) + m.Right * MathF.Sin(t * 16 - s * 34) * .24f * t; } float k = Ease((c - 1.06f) / .28f); var top = h.Lerp(Foot(), .5f).Lerp(Beam_(), k); return t < .5f ? h.Lerp(top, t * 2) + Vector3.Down * MathF.Sin(t * Mathf.Tau) * .3f * (1 - k) : top.Lerp(Foot(), t * 2 - 1); }, (_, _) => Vector3.Forward, _ => new(.055f, .055f), 2, 1.9f, .14f, .14f)); });
            for (int i = 0; i < 3; i++) { int k = i; m.On(1.04f + .02f * k, () => World.AddChild(new Limb(Smoke, 1.32f, (s, t) => { float a = t * Mathf.Tau * 1.04f; return Foot() + new Vector3(MathF.Sin(a), -.10f + .16f * k, MathF.Cos(a)) * new Vector3(.36f, 1, .36f); }, (_, _) => Vector3.Forward, _ => new(.05f, .05f), 2, 1.9f, .08f, .08f))); }
            m.On(1.02f, () => { m.Sound("spell/Kidney Shot/hit", 3); Star(Node(m.Foe.Chest), Wraith, default, 3.4f); m.Shake(.3f); m.Foe.Hit(); m.Foe.Led(.48f, k => m.P(0, 3.3f * Ease(k), Mathf.Lerp(6.5f, 5.6f, k))); }); m.On(1.36f, () => { m.Say("strong", 2); m.Sound("spell/Garrote/hit", 3); var n = Free(Beam_()); Star(n, Wraith, default, 3); Lay(Flat(m, 0, 0, 5.6f), 3, Wraith, 3, 0, 1.6f, 1.2f); }); m.While(1.4f, 2.18f, k => { m.Foe.Pose($"R .30 1.12 .10 L -.34 1.08 -.06 B {-10 + 14 * MathF.Sin(m.Clock * 9):0} 0 0 N -24 0 0 r .12 {.10 + .08 * MathF.Sin(m.Clock * 13):0.00} .16 l -.12 {.10 - .08 * MathF.Sin(m.Clock * 13):0.00} -.10 t 40 40 0".Replace(',', '.'), .2f); });
            for (int i = 0; i < 9; i++) { int k = i; float a = k * 2.4f, r = k == 0 ? 0 : .5f + .16f * k; Lead(m, 1.62f + .035f * k, 1.55f - .035f * k, () => (Knife_(k % 2 == 0 ? Gore : Wraith, 2.3f, 2.1f), null), s => { var at = m.P(MathF.Sin(a) * r, -1.7f + 2.3f * Out(s / .18f) - 2.4f * In((s - 1.25f) / .3f), 5.6f + MathF.Cos(a) * r); return new Transform3D(Along((Vector3.Up * 3 + m.Right * MathF.Sin(a) * .9f + m.Ahead * MathF.Cos(a) * .9f).Normalized()), at); }); m.On(1.62f + .035f * k, () => { Dust(m.P(MathF.Sin(a) * r, 0, 5.6f + MathF.Cos(a) * r), .9f); if (k % 3 == 0) m.Sound("parry/metal", -3); }); }
            Vector3 throwFrom = default; m.On(2.18f, () => { throwFrom = m.Off; m.Sound("swing/0", 4); }); Lead(m, 2.18f, .10f, () => (Knife_(Silver, .9f), null), s => Put(throwFrom.Lerp(Beam_().Lerp(Foot(), .35f), s / .10f), Beam_() - throwFrom), Silver, .3f); m.On(2.27f, () => { m.Sound("parry/metal", 3); Star(Free(Beam_().Lerp(Foot(), .3f)), Silver, default, 3); m.Foe.Led(.15f, k => m.P(0, 3.4f * (1 - k * k), 5.6f)); });
            m.On(2.42f, () => { m.Sound("spell/Eviscerate/hit", 6); m.Sound("crit/7/flesh", 5); m.Slowly(.26f, .16f); Crash(m, m.P(0, 0, 5.6f), Gore, 3.4f, new(.24f, .18f, .20f), .9f); var n = Node(m.P(0, 1, 5.6f), m.Yaw); for (int i = 0; i < 5; i++) Edge(n, i % 2 == 0 ? Gore : Wraith, default, 2.4f, -90 + (i - 2) * 24, .01f * i, .5f, 1.9f, i % 2 == 1, 0, i * 30); Blood(n.Position, Vector3.Up, 40); m.Foe.Fall(); });
        });
        // ── It gets dark. Something moves in there, and it has two knives.
        yield return new("Rogue", "The dark dance", 5.0f, "Ready1H", "18849 0 5", $"""
            0.0 s  {One}
            0.50 s {Low_} R -.06 .66 .36 L .06 .66 .36
            1.20 s {Rise_} R .20 1.04 .10 L -.20 1.04 .10
            1.45 i {Low_}
            1.76 l {CutL}
            1.95 o {CutR}
            2.20 o {CutL}
            2.45 o {CutR}
            2.70 o {CutL}
            2.95 o {CutR}
            3.12 s {Low_} R .40 .50 -.34 L -.36 .52 -.30 H 0 -.28 -.06
            3.46 s R .44 .56 -.40
            3.62 i {CutR} R -.34 .56 .40 L -.44 .62 .10 H 0 -.24 .10
            4.0 s  H 0 -.22 .06
            4.8 s  {One}
            """, """
            0.0 40 6 6.4 1.4 1.6 48
            1.3 30 5 8.6 1.6 3.4 52
            2.0 60 7 9.0 1.5 4.6 52
            2.8 110 6 8.6 1.4 4.8 50
            3.5 76 3 9.4 1.5 5.4 52
            5.0 60 10 10.0 1.5 5.4 48
            """, m =>
        {
            Walk(m); m.On(.3f, () => { m.Say("attack", -5); m.Sound("spell/Vanish/cast", 3); }); m.On(1.2f, () => { m.Sound("spell/Shadow Nova/pre", 6); m.Sound("spell/Psychic Scream/cast", 1); }); Night(m, 1.05f, 2.62f, 17, () => m.P(0, 1, 4)); m.While(.3f, 3.5f, k => { if (!m.Nth(3)) return; float a = GD.Randf() * Mathf.Tau, r = 2 + GD.Randf() * 5; var g = Flat(m, MathF.Sin(a) * r, 0, 4 + MathF.Cos(a) * r); Mist(g, new(.06f, .025f, .11f, .75f), Vector3.Up * .2f, Vector3.Right, 180, 3, 2.4f, 2.6f, 1.2f); });
            m.On(1.6f, () => { var g = Flat(m, 0, 0, 0); Dome(g, Wraith, 9, 0, .5f, 1.2f, squash: .6f, from: .1f); Floor(g, 0, Wraith, 9.5f, 0, .6f, 1.4f); Lay(g, 3, Wraith, 8.4f, 0, 2.0f, 1.0f); m.Shake(.5f); m.Sound("spell/Shadowstep/cast", 5); m.Foe.Hit(); m.Foe.Pose("R .34 .84 .20 L -.34 .84 .20 B 10 0 0 H 0 -.08 0 N 10 0 0", 2.0f); }); (float T, float R, float F, float Roll)[] steps = [(1.9f, 1.6f, 5, 24), (2.15f, -.6f, 6.6f, -52), (2.4f, 1.4f, 3.7f, 72), (2.65f, -.3f, 3.2f, -18), (2.9f, -1.8f, 5.3f, 40)];
            for (int i = 0; i < 5; i++) { var q = steps[i]; int k = i; m.On(q.T - .12f, () => Puff_(m.Feet, m.Yaw, .7f)); Gash(m, k % 2 == 0 ? Violet : Gore, q.T, () => m.Foe.Chest, 2.6f, q.Roll, k % 2 == 1, .6f, .4f); Gash(m, Silver, q.T + .05f, () => m.Foe.Chest, 2.0f, q.Roll + 88, k % 2 == 0, .45f, .2f, false); m.On(q.T, () => { m.Sound("crit/7/flesh", 3); m.Sound("swing/2", 2); m.Foe.Hit(); m.Foe.Body.Shake(1); }); Copy(m, Wraith, q.T + .03f, .55f, s => Put(m.P(q.R * 1.2f, 0, q.F), new Basis(Vector3.Up, m.Yaw + k)), null, 1.4f, .45f); }
            // Two eyes in the dark, and then all of it at once.
            m.On(3.12f, () => { m.Sound("spell/Shadowstep/cast", 3); foreach (int q in new[] { -1, 1 }) VfxBuild.Glow(Node(m.P(q * .11f, 1.35f, 2.55f)), Gore, default, .34f, 0, .5f, 3); }); Ray(m, Wraith, 3.52f, .26f, 1.0f, () => m.P(0, 1.1f, 2.4f), () => m.P(0, 1.1f, 7.4f), 2);
            m.On(3.60f, () => { m.Say("strong", 6); m.Sound("spell/Eviscerate/hit", 7); m.Sound("spell/Mortal Strike/hit", 5); m.Sound("spell/Shadow Nova/hit", 5); m.Slowly(.34f, .13f); m.Shake(1.3f); var at = m.Foe.Chest; var n = Node(at, m.Yaw); Edge(n, Gore, default, 5.2f, 28, 0, .8f, 2.2f); Edge(n, Violet, default, 4.8f, -32, .04f, .8f, 2.2f, true); Edge(n, Silver, default, 4.2f, 90, .08f, .7f, 1.9f); Star(n, Gore, default, 10); Dome(n, Wraith, 5, 0, .55f, 1.5f, from: .1f); Shards(n, Smoke, default, Vector3.Up, 160, 70, 14, .5f, 1.1f, 8); Streaks(n, Gore, default, Vector3.Up, 160, 100, 26, 1.3f, .55f, 5); var g = Flat(m, 0, 0, 5); Floor(g, 0, Gore, 9, 0, .8f, 1.8f); Floor(g, 3, Wraith, 5, 0, 2.6f, 1.7f); Boulders(g, Wraith, 12, 2.6f, 3, .34f, 0, 1.3f); Blood(at, m.Ahead, 46); FxLights.Add(at, Gore.Mid, 7, 16, .7f); Ripple(at, 8, .10f, .6f); m.Foe.Fling(m.D(new(0, 11, 9)), new(6, 1, 3)); });
        });
        // ── He turns. After a while one no longer sees him, only steel, and it walks.
        yield return new("Rogue", "The steel whirl", 3.9f, "Ready1H", "18849 0 6", $"""
            0.0 s  {One}
            0.40 s {Low_} T 0 60 0 R .44 .60 -.30 L -.10 .60 .36
            0.70 s {Wide_} W 1 0 0 S 0 -200 0
            1.15 l S 0 -760 0 H 0 -.10 0
            2.55 l S 0 -3280 0 H 0 -.08 0
            2.70 i {Rise_} S 0 -3600 0 L -.16 1.08 .20
            3.2 s  {Low_} S 0 -3600 0
            3.7 s  {One} S 0 -3600 0
            """, """
            0.0 70 8 6.6 1.4 1.0 48
            1.0 64 7 8.4 1.5 2.6 52
            2.0 56 9 9.6 1.7 5.2 54
            2.8 46 2 10.4 2.8 5.8 58
            3.9 44 10 9.0 1.5 5.6 48
            """, m =>
        {
            Walk(m); m.On(.4f, () => { m.Say("attack", 1); m.Sound("spell/Slice and Dice/cast", 3); }); m.On(1.0f, () => m.Say("strong", 3)); m.While(.6f, 2.68f, k => { if (m.Nth(4)) m.Sound("swing/2", 1 + 2 * k); if (!m.Nth(1)) return; var n = Node(m.Feet, GD.Randf() * Mathf.Tau); float high = .35f + GD.Randf() * 2.1f, r = 1.5f + .55f * high * k; Edge(n, m.Nth(2) ? Blade : m.Nth(3) ? Silver : Wraith, new(0, high, -r), r * 1.12f, 0, 0, .30f, 1.7f, false, 84 + GD.Randf() * 12); if (m.Nth(3)) { Cut(n, Blade, r * 1.4f, 350, GD.Randf() * 12 - 6, 0, .26f, 1.1f, high, .6f); Mist(n, new(.58f, .46f, .38f, .34f), Vector3.Up * .15f, new(1, .1f, 0), 180, 5, 7, 1.6f, .7f); Streaks(n, Silver, Vector3.Up * high, new(1, 0, 0), 180, 5, 13, .7f, .3f, 2); } if (m.Nth(5)) FxLights.Add(m.Body, Blade.Mid, 2.6f, 8, .16f); m.Shake(.12f); });
            for (int i = 0; i < 8; i++) { int k = i; Lead(m, .95f + .05f * k, 1.78f - .05f * k, () => (Knife_(k % 2 == 0 ? Silver : Wraith, 1.5f), null), s => { float a = k * Mathf.Tau / 8 - s * 15, r = 1.9f * Out(s / .35f) + .25f * MathF.Sin(s * 5 + k), h = .5f + .30f * k * Math.Min(1, s * 2); var way = new Vector3(MathF.Sin(a), 0, MathF.Cos(a)); return Put(m.Feet + way * r + Vector3.Up * h, new Vector3(-way.Z, .15f, way.X)); }, k % 2 == 0 ? Silver : Wraith, .34f); }
            for (float t = 1.15f; t < 2.45f; t += .25f) { float w = t; m.On(w, () => { m.Sound("hit/7/flesh", 2); var a = m.Foe.Chest; Blood(a, Vector3.Up, 10); Star(Node(a), Blade, default, 2.6f); m.Foe.Hit(); }); }
            m.On(2.68f, () => { m.Say("strong", 5); m.Sound("spell/Blade Flurry/cast", 5); m.Sound("crit/7/flesh", 5); m.Slowly(.24f, .18f); m.Shake(1); var g = Node(m.Feet, m.Yaw); Post(g, Blade, .9f, 11, 0, .42f, 1.4f); for (int i = 0; i < 10; i++) Edge(g, i % 3 == 0 ? Wraith : i % 3 == 1 ? Blade : Silver, new Basis(Vector3.Up, i * Mathf.Tau / 10) * new Vector3(0, .4f + .42f * i, -2.1f - .05f * i), 2.9f, i % 2 == 0 ? 14 : -14, .012f * i, .6f, 2.0f, i % 2 == 1, 70, -i * 36); Star(g, Blade, Vector3.Up * 1.4f, 8); Dome(g, Blade, 3.8f, 0, .5f, 1.3f, from: .1f); Floor(g, 0, Blade, 7, 0, .7f, 1.7f); Streaks(g, Silver, Vector3.Up, Vector3.Up, 50, 90, 24, 1.1f, .55f, 8); Boulders(g, Blade, 12, 2.2f, 3.6f, .3f, 0, 1.3f); Blood(m.Foe.Chest, Vector3.Up, 34); FxLights.Add(m.Body, Blade.Mid, 5.5f, 13, .5f); Ripple(m.Body, 5.5f, .08f, .5f); m.Foe.Fling(m.D(new(0, 11, 6)), new(5, 2, 2)); });
        });
        // ── Behind them at once. What he pulls out of their back shines.
        yield return new("Rogue", "The stolen light", 3.6f, "Ready1H", "18849 0 5", $"""
            0.0 s  {One}
            0.40 s {Low_}
            0.68 s H 0 -.30 0 B 44 0 0
            0.73 l {Low_} S 0 180 0 R .30 .60 -.10 L -.30 .66 -.20 H 0 -.12 -.04 B 4 0 0
            0.92 i L -.02 .72 .58 T 0 30 0 B 14 0 0 H 0 -.10 .08
            1.30 s L -.06 .76 .44 T 0 10 0 H 0 -.12 0
            1.62 i L -.20 .86 -.10 T 0 -44 0 B -8 -10 0 H 0 -.16 -.12
            2.02 s L -.10 1.02 .22 R .28 .52 .06 T 0 0 0 B -6 0 0 N -14 0 0 H 0 -.06 0
            2.12 i L -.08 .90 .30 B 4 0 0
            2.6 s  L -.24 .60 .10 N 0 0 0
            3.4 s  {One} S 0 180 0
            """, """
            0.0 60 8 6.0 1.4 1.0 48
            0.8 96 5 6.8 1.4 4.8 48
            1.5 112 4 6.4 1.4 5.8 46
            2.2 120 6 7.6 1.5 6.0 50
            3.6 110 10 8.4 1.5 6.0 48
            """, m =>
        {
            Walk(m); m.On(.35f, () => m.Say("attack", -4)); m.On(.69f, () => { Puff_(m.Feet, m.Yaw, 1.1f); m.Sound("spell/Shadowstep/cast", 4); }); m.On(.73f, () => { Puff_(m.Feet, m.Yaw, 1.1f); Star(Node(m.Body), Wraith, default, 3); }); Vector3 Heart() { float c = m.Clock; var inside = m.Foe.Chest; return c < 1.0f ? inside : inside.Lerp(m.Off, Ease((c - 1.0f) / .62f)); }
            m.On(.92f, () => { m.Sound("crit/7/flesh", 3); m.Sound("spell/Kidney Shot/hit", 4); var n = Node(m.Foe.Chest); Star(n, Gold, default, 5); Dome(n, Gold, 1.6f, 0, .4f, 1.3f, from: .1f); Blood(m.Foe.Chest, m.Ahead, 14); m.Shake(.45f); m.Slowly(.12f, .3f); m.Foe.Hit(); m.Foe.Pose("R .44 .70 -.24 L -.44 .70 -.24 B -30 0 0 N -34 0 0 r .10 .04 -.14 l -.10 0 .06 t 30 30 0", 1.2f); m.Foe.Led(.55f, k => m.P(0, .5f * Ease(k), 5)); });
            Ball(m, Gold, .98f, 1.12f, .52f, s => Heart(), s => .35f + .65f * Ease(s / .5f) + .10f * MathF.Sin(s * 26), 1); for (int i = 0; i < 7; i++) { int k = i; Rope(m, k % 2 == 0 ? Gold : Amber, .98f, 1.0f, .07f, (s, t) => m.Foe.Chest.Lerp(Heart(), t) + (m.Right * MathF.Sin(t * 8 + s * 15 + k * 1.3f) + Vector3.Up * MathF.Cos(t * 7 + s * 12 + k * 2)) * .32f * MathF.Sin(t * Mathf.Pi), 22, 2.2f, false, false); } m.While(1.0f, 2.08f, k => { if (m.Nth(2)) { Streaks(Free(Heart()), Gold, default, Vector3.Up, 180, 3, 4, .3f, .3f, 0); FxLights.Add(Heart(), Gold.Mid, 3.4f, 8, .1f); } if (m.Nth(9)) m.Sound("spell/Mind Flay/hit", -2 + 4 * k); });
            m.On(1.55f, () => { m.Say("strong", 0); m.Sound("spell/Vampiric Touch/cast", 4); });
            m.On(2.08f, () => { m.Sound("spell/Holy Shock/hit", 5); m.Sound("spell/Eviscerate/hit", 5); m.Slowly(.24f, .17f); m.Shake(.9f); var n = Free(m.Off); Star(n, Gold, default, 8); Dome(n, Gold, 2.6f, 0, .45f, 1.4f, from: .1f); Shards(n, Gold, default, Vector3.Up, 160, 60, 11, .24f, .9f, 10); Streaks(n, Gold, default, Vector3.Up, 170, 60, 18, .9f, .45f, 5); Ripple(m.Off, 4, .07f, .45f); FxLights.Add(m.Off, Gold.Mid, 6, 13, .5f); var g = Node(m.Foe.Chest, m.Yaw); Star(g, Wraith, default, 6); Dome(g, Wraith, 2.8f, .03f, .45f, 1.3f, from: .1f); for (int i = 0; i < 3; i++) Edge(g, i == 1 ? Gore : Wraith, default, 2.8f, i * 60 - 40, .02f * i, .55f, 2, i == 1); Floor(Node(m.Foe.At, m.Yaw), 0, Wraith, 5, 0, .6f, 1.6f); Drain(Node(m.Off), Gold, () => m.Off, () => m.Body, 22, .06f, .6f, .10f); m.Foe.Free(); m.Foe.Fling(m.D(new(0, 8, -8)), new(-5, 0, 2)); }); m.On(2.5f, () => { m.Say("cheer", 0); Motes(Node(m.Feet), Gold, 1, 30, 1.2f, 2.6f, .13f, 4); });
        });
        // ── A sign over somebody's head, and knives that stand still around them until he snaps his fingers.
        yield return new("Rogue", "Marked", 4.6f, "Ready1H", "18849 0 8", $"""
            0.0 s  {One}
            0.45 s L -.06 .78 .50 N 0 0 0 T 0 20 0 H 0 -.06 0
            1.10 s L -.02 .84 .54 R .34 .54 -.10
            1.45 i L -.30 .92 .30 T 0 -14 0
            1.70 s {Wide_} R .40 1.0 .10 L -.40 1.0 .10
            2.40 s R .34 1.12 .06 L -.34 1.12 .06 N -10 0 0
            3.20 s L -.10 .86 .42 R .30 .60 0 N 0 0 0 T 0 10 0 H 0 -.06 0
            3.52 s L -.10 .92 .44
            3.60 i L -.16 .80 .40 H 0 -.09 0
            4.4 s  {One}
            """, """
            0.0 32 7 5.6 1.4 .6 46
            1.4 26 6 7.4 1.6 3.4 50
            2.4 24 4 10.6 2.2 6.6 56
            3.4 20 5 11.0 2.0 7.0 56
            4.6 28 10 10.0 1.6 6.6 50
            """, m =>
        {
            Walk(m); m.On(.3f, () => { m.Say("attack", -5); m.Sound("spell/Shadow Word: Pain/cast", 2); }); m.On(.45f, () => { var n = Node(m.Foe.At + Vector3.Up * (m.Foe.Tall + .9f)); n.Persistent = true; n.Update = (x, _) => { x.GlobalPosition = m.Foe.At + Vector3.Up * (m.Foe.Tall + .9f); if (m.Clock > 3.6f || m.Broken) x.Release(.1f); }; Sign(n, 2, Gore, default, .95f, 0, 3.3f, 1.5f); Lay(Node(m.Foe.At, m.Yaw), 4, Gore, 2.2f, 0, 1.2f, 1.2f); });
            Vector3 Mid() => m.Foe.Chest; m.On(1.6f, () => { m.Sound("spell/Vanish/cast", 4); m.Sound("spell/Shadow Nova/pre", 4); var g = Flat(m, 0, 0, 8); Floor(g, 0, Wraith, 6, 0, .6f, 1.5f); Lay(g, 3, Wraith, 4, 0, 2.2f, 1.2f); m.Shake(.35f); m.Foe.Hit(); m.Foe.Led(.4f, k => m.P(0, .9f * Ease(k), 8)); m.Foe.Pose("R .52 .84 .04 L -.52 .84 .04 B -12 0 0 N -22 0 0 r .12 .04 -.06 l -.12 .02 .06 t 40 40 0", 2.0f); }); Night(m, 1.5f, 2.2f, 14, () => m.P(0, 1.5f, 8));
            const int many = 42; for (int i = 0; i < many; i++)
            {
                int k = i; float y = 1 - 2 * (k + .5f) / many * .92f, a = k * 2.39996f, r = MathF.Sqrt(Math.Max(0, 1 - y * y)); var way = new Vector3(MathF.Sin(a) * r, y * .82f + .12f, MathF.Cos(a) * r).Normalized(); int wave = k % 10 < 4 ? k % 4 : 4; float born = 1.62f + .018f * k, flies = wave < 4 ? 2.33f + .2f * wave : 3.52f; float far = 3.7f + .5f * (k % 3); var p = k % 5 == 0 ? Gore : k % 2 == 0 ? Wraith : Silver;
                Lead(m, born, flies + .12f - born, () => (Knife_(p, 1.25f, 2.1f), null), s => { float c = born + s, come = Out(s / .16f), go = In((c - flies) / .11f), back = .35f * Ease((c - flies + .16f) / .14f); var at = Mid() + way * ((far + back) * (1 - go) + .3f + 2.4f * (1 - come)); return new Transform3D(Along(-way) * new Basis(Vector3.Up, s * 3) * Basis.FromScale(Vector3.One * Math.Max(.03f, come)), at); }, k % 3 == 0 ? p : null, .22f); if (k % 6 == 0) m.On(born, () => m.Sound("parry/metal", -9));
            }
            for (int w = 0; w < 4; w++) { int k = w; m.On(2.45f + .2f * k, () => { m.Sound("crit/7/flesh", 3); m.Sound("swing/0", 2); var n = Node(Mid(), m.Yaw); Edge(n, k % 2 == 0 ? Gore : Wraith, default, 1.9f, k * 50 - 60, 0, .45f, 1.9f, k % 2 == 1); Star(n, Gore, default, 3.4f); Blood(Mid(), Vector3.Up, 12); m.Shake(.3f); m.Foe.Hit(); m.Foe.Body.Shake(1); }); }
            m.On(3.52f, () => { m.Sound("parry/metal", 4); Star(Free(m.Off), Gore, default, 3); Ripple(m.Off, 1.6f, .05f, .3f); });
            m.On(3.62f, () => { m.Say("strong", 4); m.Sound("spell/Eviscerate/hit", 7); m.Sound("spell/Mortal Strike/hit", 5); m.Slowly(.32f, .14f); m.Shake(1.2f); var n = Node(Mid(), m.Yaw); for (int i = 0; i < 6; i++) Edge(n, i % 3 == 0 ? Gore : i % 3 == 1 ? Wraith : Silver, default, 3.4f, i * 60, .012f * i, .7f, 2.1f, i % 2 == 1); Star(n, Gore, default, 10); Dome(n, Gore, 4.2f, 0, .5f, 1.4f, from: .1f); Shards(n, Silver, default, Vector3.Up, 170, 60, 14, .34f, 1, 9); Streaks(n, Gore, default, Vector3.Up, 170, 100, 24, 1.1f, .5f, 5); var g = Flat(m, 0, 0, 8); Floor(g, 0, Gore, 8, 0, .7f, 1.8f); Floor(g, 3, Wraith, 4, 0, 2.4f, 1.6f); Blood(Mid(), Vector3.Up, 50); FxLights.Add(Mid(), Gore.Mid, 6.5f, 15, .6f); Ripple(Mid(), 7, .09f, .55f); m.Foe.Free(); m.Foe.Fling(m.D(new(0, 10, 8)), new(6, 0, 3)); });
        });
    }
}
