using Arpg.Client.Vfx;
using Godot;
namespace Legends;

public static partial class Fx
{
    const string Beckon = "R .16 .98 .36 L -.30 .52 .10 G 0 T 0 -8 0 B 4 0 0 N -6 0 0 H 0 -.03 0 r .12 0 -.12 l -.11 0 .12 W .10 1 .12 t 0 0 0", Raise_ = "R .30 1.16 .16 L -.32 1.10 .16 G 0 T 0 0 0 B -16 0 0 N -26 0 0 H 0 .01 0 r .13 0 -.08 l -.13 0 .10 W .10 1 .12 t 20 20 0", Slam_ = "R .20 .30 .50 L -.24 .30 .50 G 0 T 0 0 0 B 38 0 0 N -14 0 0 H 0 -.24 .06 r .15 0 -.26 l -.14 0 .22 W .1 .5 .9 t 0 0 0", Fling_ = "R .26 .58 .10 L -.06 .80 .60 G 0 T 0 26 0 B 14 6 0 N 0 -20 0 H 0 -.10 .08 r .13 0 -.26 l -.12 0 .24 W .10 1 .12 t 0 0 0", Gather_ = "R .30 .62 .24 L -.34 .84 -.14 G 0 T 0 -34 0 B -4 -8 0 N 0 26 0 H 0 -.10 -.04 r .14 0 .20 l -.13 0 -.20 W .10 1 .12 t 0 0 0", Both_ = "R .20 .74 .40 L -.22 .74 .40 G 0 T 0 0 0 B 8 0 0 N -8 0 0 H 0 -.08 0 r .13 0 -.14 l -.12 0 .14 W .10 1 .12 t 0 0 0";
    /// <summary>A stone that comes out of the sky, with a tail of fire as long as its way.</summary>
    static void Meteor(Moment m, VfxPalette p, float lands, float fall, float size, Func<Vector3> to, Vector3 from, Action? hit = null, float tail = 1)
    {
        Lead(m, lands - fall, fall, () => Rock(p, size, 1.9f), s => { float k = s / fall; return Put(to() + from * (1 - k * (.55f + .45f * k)), new Basis(new Vector3(.6f, .3f, .7f).Normalized(), s * 7)); }, p, size * tail); m.While(lands - fall, lands, k => { if (!m.Nth(size > 1.4f ? 1 : 2)) return; var n = Free(to() + from * (1 - k * (.55f + .45f * k))); Fires(n, p, default, size * .5f, 5, size * 1.9f, 2.4f, .5f); if (m.Nth(4)) Mist(n, new(.14f, .11f, .10f, .5f), default, Vector3.Up, 90, 3, 2, size * 1.8f, 1.2f); FxLights.Add(n.Position, p.Mid, 2 + size, 6 + 4 * size, .12f); }); if (hit is not null) m.On(lands, hit);
    }
    /// <summary>A door that stands in the air: a rim of burning stone, and behind it another place.</summary>
    static void Gate_(Moment m, VfxPalette p, float from, float to, float r, Func<Vector3> at)
    {
        m.On(from, () => { var hold = new Node3D(); var depth = new ShaderMaterial { Shader = new Shader { Code = "shader_type spatial; render_mode unshaded, cull_disabled, shadows_disabled; uniform vec3 mid; uniform vec3 hot; float h(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); } float n(vec2 p) { vec2 i = floor(p), f = fract(p); f = f * f * (3.0 - 2.0 * f); return mix(mix(h(i), h(i + vec2(1, 0)), f.x), mix(h(i + vec2(0, 1)), h(i + vec2(1, 1)), f.x), f.y); } void fragment() { vec2 q = UV * 2.0 - 1.0; float r = length(q), a = atan(q.y, q.x); if (r > .98) discard; float run = a * 1.6 + 5.0 / (r + .22) + TIME * 3.4; float v = n(vec2(run, r * 6.0 - TIME * 2.0)) * .6 + n(vec2(run * 2.3, r * 11.0)) * .4; float arm = smoothstep(.52, .86, v); vec3 c = mix(vec3(.004, .010, .004), mid * .55, arm * smoothstep(.05, .8, r)); c += mix(mid, hot, .5) * pow(smoothstep(.62, .98, r), 3.0) * 1.5 + hot * arm * arm * r * .25; ALBEDO = c; }" } }; Vector3 V(Color c) => new(c.R, c.G, c.B); depth.SetShaderParameter("mid", V(p.Mid)); depth.SetShaderParameter("hot", V(p.Hot)); hold.AddChild(new MeshInstance3D { Mesh = new QuadMesh { Size = Vector2.One * 2 }, MaterialOverride = depth, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }); for (int i = 0; i < 17; i++) { float a = i * Mathf.Tau / 17; var b = VfxBuild.Instance(VfxBuild.Boulder, VfxBuild.SolidMaterial(0, new(.10f, .09f, .08f), p.Mid, 1.0f), new Vector3(MathF.Sin(a), MathF.Cos(a), 0) * 1.04f, new Vector3(.17f, .24f, .22f) * (.8f + .4f * GD.Randf())); b.Rotation = new(GD.Randf(), GD.Randf(), -a); b.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; hold.AddChild(b); } var n = Node(at(), m.Yaw); n.Add(hold, 0, to - from, null, (x, t) => { float s = t * (to - from), open = Out(s / .4f) * (1 - Ease((s - (to - from) + .3f) / .3f)); x.Node.Scale = new Vector3(Math.Max(.02f, open), Math.Max(.02f, Out(s / .25f) * (s > to - from - .15f ? open : 1)), 1) * r; }); });
        m.While(from, to, k => { if (!m.Nth(2)) return; float a = GD.Randf() * Mathf.Tau; var rim = at() + (m.Right * MathF.Sin(a) + Vector3.Up * MathF.Cos(a)) * r; Fires(Free(rim), p, default, .2f, 3, 1.0f, 2.4f, .6f); if (m.Nth(6)) FxLights.Add(at() - m.Ahead, p.Mid, 3.4f, 9, .2f); });
    }
    static IEnumerable<Moment> Warlocks()
    {
        // ── A green star, a hole, and what climbs out of the hole.
        yield return new("Warlock", "The infernal", 4.4f, "ReadySpellOmni", "18849 0 8.5", $"""
            0.0 s  {Mage_}
            0.55 s {Beckon}
            1.25 s {Raise_}
            1.80 s {Raise_} B -20 0 0
            2.02 i {Slam_}
            2.45 s {Both_}
            2.85 s {Beckon} R .24 1.12 .10
            3.08 i {Fling_} R -.04 .60 .58 L -.30 .56 .06 T 0 -24 0
            4.2 s  {Mage_}
            """, """
            0.0 40 6 6.0 1.4 .6 46
            1.3 28 -10 9.0 3.4 2.4 60
            1.9 26 2 13.0 4.4 6.4 60
            2.4 26 7 12.4 2.4 7.6 56
            3.2 34 5 12.0 2.4 8.0 56
            4.4 34 11 11.0 1.7 7.8 50
            """, m =>
        {
            Walk(m); Vector3 Hole() => m.P(0, 0, 8.5f); m.On(.4f, () => { m.Say("attack", -3); m.Sound("spell/Inferno/pre", 4); }); m.On(.6f, () => Lay(Flat(m, 0, 0, 8.5f), 4, Fel, 4.2f, 0, 1.5f, 1.2f)); m.On(1.2f, () => { m.Say("strong", 1); m.Sound("spell/Inferno/cast", 5); var n = Free(Hole() + new Vector3(0, 15, 0) - m.Ahead * 5); Star(n, Fel, default, 12); }); m.While(.8f, 2f, k => { if (m.Nth(3)) Post(Flat(m, GD.Randf() * 5 - 2.5f, 0, 8.5f + GD.Randf() * 5 - 2.5f), Fel, .05f, 9, 0, .4f, 1.2f); });
            Meteor(m, Fel, 2.05f, .78f, 1.9f, () => Hole() + Vector3.Up * .8f, m.Ahead * -10 + Vector3.Up * 17 + m.Right * 3, () => { m.Sound("spell/Inferno/hit", 8); m.Sound("spell/Pyroblast/hit", 5); m.Slowly(.22f, .18f); Crash(m, Hole(), Fel, 4.4f, new(.17f, .20f, .14f), 1.5f); Pit(Hole(), m.Yaw, 1.8f, Fel, 2.1f); var g = Node(Hole(), m.Yaw); Fires(g, Fel, Vector3.Up * .3f, 2.4f, 54, 2.4f, 11, 1.1f); Post(g, Fel, 1.0f, 12, 0, .5f, 1.4f); m.Foe.Hit(); m.Foe.Pose("R .50 .60 -.10 L -.50 .60 -.10 B -30 0 0 N -10 0 0 H 0 -.24 0 r .14 0 -.30 l -.14 0 .26", 1.0f); });
            Phantom(m, Fel, 2.35f, 1.95f, 169, ["Attack1H", "AttackUnarmed", "Stand"], 4.6f, s => { float up = Out(s / .5f), down = Ease((s - 1.55f) / .4f), hop = MathF.Sin(Math.Clamp((s - .42f) / .33f, 0, 1) * Mathf.Pi); return (0, -4.6f * (1 - up) - 4.6f * down + 1.0f * hop, 10.6f - 1.5f * Ease((s - .45f) / .3f), 180); }, 1.4f, speed: 1.0f, solid: .95f); m.On(2.4f, () => { m.Sound("voice/169/aggro", 8); m.Shake(.5f); }); m.While(2.4f, 4f, k => { if (m.Nth(2)) Fires(Flat(m, GD.Randf() * 2 - 1, .4f + GD.Randf() * 3, 9.4f), Fel, default, .4f, 4, 1.3f, 3, .6f); });
            m.On(2.85f, () => m.Sound("voice/169/attack", 7)); m.On(3.1f, () => { m.Say("strong", 4); m.Sound("spell/Thunder Clap/cast", 8); m.Sound("spell/Fel Fire/hit", 6); m.Slowly(.3f, .15f); Crash(m, m.P(0, 0, 8.2f), Fel, 4.8f, new(.17f, .20f, .14f), 1.4f); var g = Flat(m, 0, 0, 8.2f); Fires(g, Fel, Vector3.Up * .3f, 1.6f, 40, 2, 13, .9f); for (int i = 0; i < 6; i++) { float a = i * Mathf.Tau / 6; for (int k = 1; k < 5; k++) Fires(g, Fel, new Vector3(MathF.Sin(a), .06f, MathF.Cos(a)) * 1.2f * k, .3f, 4, 1.0f, 3, .7f, .04f * k); } m.Foe.Fling(m.D(new(0, 10, -5)), new(-5, 0, 2)); });
        });
        // ── A skull that laughs, and follows.
        yield return new("Warlock", "The screaming skull", 3.0f, "ReadySpellOmni", "18849 0 11", $"""
            0.0 s  {Mage_}
            0.40 s {Both_} R .16 .70 .30 L -.18 .70 .30
            1.05 s {Gather_} L -.26 1.02 -.10
            1.20 i {Fling_}
            1.75 s {Fling_} L -.10 .78 .52
            2.8 s  {Mage_}
            """, """
            0.0 40 6 5.8 1.4 .6 46
            1.1 32 5 7.2 1.8 2.0 50
            1.6 20 6 11.0 2.2 7.0 56
            2.0 26 7 11.0 1.9 9.0 56
            3.0 32 10 10.0 1.6 8.6 50
            """, m =>
        {
            Walk(m); m.On(.3f, () => { m.Say("attack", -4); m.Sound("spell/Death Coil/pre", 4); }); Vector3 Above() => m.Body + Vector3.Up * 1.9f + m.Front * .3f; Vector3 from = default; m.On(1.18f, () => { from = Above(); m.Say("strong", 3); m.Sound("spell/Death Coil/cast", 6); m.Sound("spell/Psychic Scream/cast", 4); Star(Free(from), Fel, default, 6); m.Shake(.4f); }); Vector3 At(float c) { if (c < 1.18f) return Above() + Vector3.Up * .12f * MathF.Sin(c * 9); float k = Math.Clamp((c - 1.18f) / .57f, 0, 1); return from.Lerp(m.Foe.Chest, k * (.5f + .5f * k)) + m.Right * MathF.Sin(k * 9) * 1.3f * (1 - k) + Vector3.Up * MathF.Sin(k * 7) * .8f * (1 - k); }
            Lead(m, .42f, 1.34f, () => (Skull_(Fel), null), s => { float c = .42f + s, size = 1.55f * Out(s / .55f) + .5f * In((c - 1.5f) / .25f); var way = c < 1.18f ? m.Front : At(c + .03f) - At(c); return new Transform3D(Turned(way) * Basis.FromScale(Vector3.One * Math.Max(.04f, size)), At(c)); }, Fel, 1.4f); m.While(.5f, 1.75f, k => { if (!m.Nth(1)) return; var n = Free(At(m.Clock) - m.Front * .3f); Fires(n, Fel, default, .5f * k + .1f, 5, 1.5f, 3.2f, .5f); if (m.Nth(3)) Mist(n, new(.05f, .10f, .03f, .6f), default, Vector3.Up, 90, 3, 2, 2, .8f); FxLights.Add(n.Position, Fel.Mid, 3.6f, 9, .12f); }); m.While(1.2f, 1.7f, k => { if (m.Nth(6)) { m.Sound("spell/Fel Fire/cast", 1); Dome(Free(At(m.Clock)), Fel, 1.8f, 0, .3f, 1.0f, from: .3f); } });
            m.On(1.75f, () => { m.Sound("spell/Death Coil/hit", 7); m.Sound("spell/Shadow Nova/hit", 6); m.Sound("spell/Howl of Terror/cast", 3); m.Slowly(.28f, .15f); m.Shake(1.1f); var a = m.Foe.Chest; var n = Node(a, m.Yaw); Star(n, Fel, default, 9); Dome(n, Fel, 4.0f, 0, .5f, 1.4f, from: .1f); Dome(n, Wraith, 2.8f, .06f, .5f, 1.3f, from: .1f); Fires(n, Fel, default, 1.3f, 50, 2.3f, 8, .9f); Jaws(n, Fel, Wraith, default, 2.4f, 0, .5f); Streaks(n, Fel, default, Vector3.Up, 170, 80, 20, 1.1f, .5f, 5); for (int i = 0; i < 7; i++) { float t = i * Mathf.Tau / 7; var small = Skull_(Fel); var way = new Vector3(MathF.Sin(t), .55f, MathF.Cos(t)); n.Add(small, 0, .8f, null, (x, q) => { x.Node.Position = way * 6.5f * Out(q) + Vector3.Up * MathF.Sin(q * 9 + t) * .4f; x.Node.Basis = Turned(way) * Basis.FromScale(Vector3.One * .5f * Math.Max(.03f, 1 - q * q)); }); } var g = Node(m.Foe.At, m.Yaw); Floor(g, 0, Fel, 7, 0, .7f, 1.7f); Floor(g, 3, Fel, 4, 0, 2.6f, 1.7f); FxLights.Add(a, Fel.Mid, 6.5f, 14, .6f); Ripple(a, 6, .08f, .55f); m.Foe.Fling(m.D(new(0, 8, 9)), new(6, 0, 2)); });
        });
        // ── First it only rains stones. Then the shadow on the ground gets very wide.
        yield return new("Warlock", "The burning sky", 4.6f, "ReadySpellOmni", "18849 0 8", $"""
            0.0 s  {Mage_}
            0.50 s {Both_}
            1.30 s {Raise_}
            2.40 s {Raise_} B -20 0 0 R .34 1.14 .10
            3.05 s {Raise_} B -24 0 0 R .22 1.18 .06 L -.24 1.16 .06
            3.33 i {Slam_}
            4.4 s  {Mage_}
            """, """
            0.0 44 6 6.0 1.4 .6 46
            1.3 34 -8 9.4 3.4 2.6 60
            2.1 30 4 13.4 4.2 6.8 60
            2.9 28 -4 14.6 5.4 7.0 64
            3.5 30 9 14.0 2.6 7.6 60
            4.6 34 13 12.6 1.7 7.6 52
            """, m =>
        {
            Walk(m); m.On(.3f, () => { m.Say("attack", -4); m.Sound("spell/Rain of Fire/pre", 4); }); Night(m, .7f, 3.4f, 28, () => m.P(0, 1, 7), new(.10f, .02f, .01f)); m.On(1.25f, () => { m.Say("strong", 0); m.Sound("spell/Rain of Fire/cast", 5); Heaven(Flat(m, 0, 0, 8), Flame_, 16, 10, 2.4f); }); m.While(1.2f, 3.6f, k => { if (m.Nth(2)) Motes(Flat(m, GD.Randf() * 16 - 8, 7 + GD.Randf() * 4, 7 + GD.Randf() * 14 - 7), Flame_, .6f, 2, 2, -.6f, .16f, 0); });
            (float T, float R, float F)[] small = [(1.9f, 0, 8), (2.1f, -2.8f, 6.6f), (2.3f, 2.8f, 9.4f), (2.5f, 1.4f, 5.4f), (2.7f, -1.6f, 10)]; foreach (var q in small) { Vector3 To() => m.P(q.R, .5f, q.F); m.On(q.T - .55f, () => Lay(Flat(m, q.R, 0, q.F), 4, Flame_, 2.3f, 0, .6f, 1.2f)); Meteor(m, Flame_, q.T, .6f, 1.0f, To, m.Ahead * -5 + Vector3.Up * 14 + m.Right * q.R, () => { m.Sound("spell/Fire Blast/hit", 5); m.Sound("spell/Thunder Clap/cast", 1); var g = Flat(m, q.R, 0, q.F); Star(g, Flame_, Vector3.Up * .6f, 6); Dome(g, Flame_, 2.5f, 0, .42f, 1.3f, squash: .7f, from: .1f); Floor(g, 3, Flame_, 2.5f, 0, 3, 1.8f); Floor(g, 0, Flame_, 4, 0, .5f, 1.5f); Fires(g, Flame_, Vector3.Up * .2f, 1.2f, 24, 1.7f, 9, .8f); Boulders(g, Ember_, 8, 1.4f, 2.6f, .26f, 0, 1.1f, 1.4f); VfxBuild.Spikes(g, 0, new(.24f, .16f, .12f), Flame_.Mid, 1, Crown(8, 1.4f, .8f, .7f), 0, 2, .006f, outward: true); FxLights.Add(g.Position + Vector3.Up, Flame_.Mid, 5, 11, .5f); m.Shake(.5f); if (q.F is > 6 and < 9) m.Foe.Hit(); }); }
            m.On(2.75f, () => { m.Sound("spell/Pyroblast/fly", 7); Floor(Flat(m, 0, 0, 8), 1, Flame_, 5, 0, .7f, 1.5f); }); Meteor(m, Flame_, 3.35f, .85f, 3.6f, () => m.P(0, 1.6f, 8), m.Ahead * -7 + Vector3.Up * 20, () => { m.Sound("spell/Pyroblast/hit", 9); m.Sound("spell/Thunder Clap/cast", 8); m.Slowly(.36f, .12f); Crash(m, m.P(0, 0, 8), Flame_, 5.6f, new(.26f, .17f, .13f), 1.8f); var g = Flat(m, 0, 0, 8); Fires(g, Flame_, Vector3.Up * .4f, 3.6f, 80, 3.0f, 14, 1.2f); Post(g, Flame_, 1.6f, 15, 0, .7f, 1.5f); Boulders(g, Ember_, 26, 3.6f, 6, .7f, 0, 1.8f, 1.5f); Mist(g, new(.15f, .11f, .10f, .6f), Vector3.Up, Vector3.Up, 70, 50, 9, 4, 2.2f, .1f); FxLights.Add(m.P(0, 3, 8), Flame_.Mid, 9, 22, 1); m.Foe.Fling(m.D(new(0, 10, 6)), new(5, 1, 2)); }, .8f);
        });
        // ── What he pulls out of somebody looks like them, and it does not want to go.
        yield return new("Warlock", "The stolen soul", 3.6f, "ReadySpellOmni", "18849 0 7", $"""
            0.0 s  {Mage_}
            0.45 s {Gather_}
            0.80 s {Fling_} L -.08 .86 .60
            1.08 s {Fling_} L -.12 .90 .54
            1.72 s {Gather_} L -.26 .82 .06 B -10 0 0 T 0 -28 0
            2.30 s {Gather_} L -.30 .98 .12 R .24 .90 .30 T 0 -16 0
            2.55 s {Gather_} L -.34 1.0 -.14
            2.70 i {Fling_}
            3.4 s  {Mage_}
            """, """
            0.0 40 6 5.8 1.4 .6 46
            1.0 34 5 8.0 1.6 3.6 50
            1.8 30 4 8.6 1.7 3.6 52
            2.6 26 6 9.6 1.8 4.6 54
            3.6 32 10 9.0 1.6 5.6 50
            """, m =>
        {
            Walk(m); m.On(.35f, () => { m.Say("attack", -4); m.Sound("spell/Drain Soul/cast", 5); }); Ray(m, Wraith, .80f, .32f, .5f, () => m.Off, () => m.Foe.Chest, 2);
            m.On(1.05f, () => { m.Sound("spell/Drain Life/cast", 5); m.Sound("spell/Shadow Word: Pain/hit", 4); Star(Node(m.Foe.Chest), Wraith, default, 5); Dome(Node(m.Foe.Chest), Wraith, 1.8f, 0, .4f, 1.3f, from: .1f); m.Shake(.35f); m.Foe.Hit(); m.Foe.Pose("R .40 .66 -.16 L -.40 .66 -.16 B -22 0 0 N -34 0 0 r .10 0 -.06 l -.10 .02 .06 t 40 40 0", 1.6f); m.Foe.Led(.5f, k => m.P(0, .6f * Ease(k), 7)); });
            Vector3 Soul(float c) { var home = m.Foe.At; var mine = m.P(-.2f, .8f, 1.9f); if (c < 1.7f) return home.Lerp(home.Lerp(mine, .22f), Ease((c - 1.1f) / .6f)); if (c < 2.5f) return home.Lerp(mine, .22f + .78f * Ease((c - 1.7f) / .45f)) + Vector3.Up * .1f * MathF.Sin(c * 12); return mine.Lerp(home, In((c - 2.5f) / .2f)); }
            Double(m, Fel, 1.1f, 1.6f, s => { float c = 1.1f + s; bool back = c > 2.5f; return new Transform3D(new Basis(Vector3.Up, m.Yaw + (back ? 0 : Mathf.Pi) + MathF.Sin(c * 14) * .16f) * new Basis(Vector3.Right, back ? -.9f : .22f * MathF.Sin(c * 9)), Soul(c)); }, s => Stance.Rest.With($"R .46 {.96 + .1 * MathF.Sin(s * 13):0.00} .18 L -.46 {.96 + .1 * MathF.Cos(s * 15):0.00} .18 B 14 0 0 N -20 0 0 r .10 .10 -.10 l -.10 .06 .08 t 50 50 0".Replace(',', '.')));
            for (int i = 0; i < 6; i++) { int k = i; Rope(m, k % 2 == 0 ? Fel : Wraith, 1.1f, 1.45f, .06f, (s, t) => m.Foe.Chest.Lerp(Soul(1.1f + s) + Vector3.Up * 1.1f, t) + (m.Right * MathF.Sin(t * 9 + s * 11 + k) + Vector3.Up * MathF.Cos(t * 7 + s * 9 + k * 2)) * .34f * MathF.Sin(t * Mathf.Pi), 22, 2, false, false); Rope(m, Violet, 1.1f, 1.45f, .05f, (s, t) => m.Off.Lerp(Soul(1.1f + s) + Vector3.Up * 1.2f, t) + (m.Right * MathF.Sin(t * 8 - s * 12 + k) + Vector3.Up * MathF.Cos(t * 6 - s * 10 + k * 2)) * .24f * MathF.Sin(t * Mathf.Pi), 18, 2, false, false); }
            m.On(1.7f, () => { m.Sound("spell/Drain Soul/channel", 5); m.Sound("spell/Fear/hit", 3); Bangs(m.Foe.Chest, Wraith, 1.6f); m.Shake(.3f); m.Foe.Hit(); }); m.While(1.7f, 2.4f, k => { if (m.Nth(3)) Drain(Node(m.Body), Fel, () => Soul(m.Clock) + Vector3.Up * 1.1f, () => m.Body, 3, 0, .4f, .12f); if (m.Nth(6)) FxLights.Add(Soul(m.Clock) + Vector3.Up, Fel.Mid, 3.4f, 8, .2f); }); m.On(2.5f, () => { m.Say("strong", 4); m.Sound("spell/Death Coil/cast", 5); Star(Node(m.Off), Fel, default, 5); m.Shake(.3f); }); Ray(m, Fel, 2.52f, .28f, .9f, () => m.Off, () => m.Foe.Chest, 2);
            m.On(2.7f, () => { m.Sound("spell/Shadow Nova/hit", 7); m.Sound("spell/Death Coil/hit", 7); m.Slowly(.28f, .15f); m.Shake(1); var a = m.Foe.Chest; var n = Node(a, m.Yaw); Star(n, Fel, default, 9); Dome(n, Fel, 3.8f, 0, .5f, 1.4f, from: .1f); Dome(n, Wraith, 2.6f, .05f, .5f, 1.4f, from: .1f); Streaks(n, Fel, default, Vector3.Forward, 60, 70, 24, 1.2f, .5f, 4); Motes(n, Fel, 1.6f, 50, 1.5f, 3, .16f, 4); Shards(n, Violet, default, Vector3.Up, 150, 40, 11, .34f, 1, 9); var g = Node(m.Foe.At, m.Yaw); Floor(g, 0, Fel, 6.5f, 0, .7f, 1.7f); Lay(g, 3, Wraith, 4, 0, 1.6f, 1.3f); FxLights.Add(a, Fel.Mid, 6, 14, .6f); Ripple(a, 6, .08f, .55f); m.Foe.Free(); m.Foe.Fling(m.D(new(0, 9, 6)), new(6, 0, 2)); });
        });
        // ── A door in the air behind somebody. The arm that comes out is longer than they are.
        yield return new("Warlock", "The gate below", 4.7f, "ReadySpellOmni", "18849 0 8", $"""
            0.0 s  {Mage_}
            0.50 s {Slam_} R .30 .30 .30
            1.10 s {Both_} L -.36 .84 .34 R .34 .84 .34
            1.75 s {Raise_} L -.50 .90 .20 R .50 .90 .20 B -8 0 0
            2.12 i {Beckon} R .10 .74 .54
            2.80 s {Beckon} R .16 .92 .40
            3.20 s {Beckon} R .22 1.18 .10 B -10 0 0
            3.52 i {Slam_}
            4.5 s  {Mage_}
            """, """
            0.0 44 6 6.0 1.4 .6 46
            1.2 32 3 9.0 2.2 3.8 54
            2.0 28 0 11.4 2.9 6.6 58
            2.9 26 -2 11.8 3.2 7.0 58
            3.6 30 8 12.0 2.2 6.8 56
            4.7 34 11 11.0 1.7 6.6 50
            """, m =>
        {
            Walk(m); Vector3 Door() => m.P(0, 2.7f, 11.6f); m.On(.4f, () => { m.Say("attack", -4); m.Sound("spell/Shadowfury/pre", 3); }); m.On(.55f, () => { Lay(Flat(m, 0, 0, 0), 4, Fel, 2.6f, 0, 1.3f, 1.2f); for (int i = 0; i < 9; i++) Fires(Flat(m, 0, 0, 1 + i * 1.15f), Fel, Vector3.Up * .1f, .3f, 9, 1.2f, 3, .8f, .05f * i); }); m.On(1.05f, () => { m.Sound("spell/Summon Felsteed/pre", 5); m.Sound("spell/Shadow Nova/pre", 6); Floor(Flat(m, 0, 0, 11.2f), 1, Fel, 4, 0, 1.2f, 1.4f); m.Shake(.5f); }); Gate_(m, Fel, 1.1f, 4.0f, 2.9f, Door);
            Phantom(m, Fel, 1.78f, 2.1f, 1912, ["AttackUnarmed", "Attack1H", "Stand"], 6.0f, s => { float c = 1.78f + s, come = Out((c - 1.78f) / .3f), back = Ease((c - 3.62f) / .24f), slam = In((c - 3.3f) / .2f) * (1 - back); return (0, -.5f - .5f * slam, 13.4f - 2.1f * come - .8f * slam + 2.4f * back, 180); }, 1.4f, speed: .9f, solid: .95f); m.On(1.8f, () => m.Sound("voice/1912/aggro", 8));
            Vector3 Arm_(float c) { var seen = m.Foe.Chest; var rest = Door() - m.Ahead * 1.4f + Vector3.Up * .6f; return c < 2.1f ? rest.Lerp(seen, In((c - 1.86f) / .24f)) : c < 3.55f ? seen : seen.Lerp(rest, Ease((c - 3.55f) / .3f)); } m.On(1.84f, () => World.AddChild(new Limb(Fel, 2.05f, (s, t) => { var a = Door() + m.Ahead * .7f + m.Right * .9f; var b = Arm_(1.84f + s); return a.Lerp(b, t) + Vector3.Up * MathF.Sin(t * Mathf.Pi) * .55f; }, (_, _) => Vector3.Down, t => { float r = .46f - .16f * MathF.Sin(t * Mathf.Pi); return new(r, r * .92f); }, 0, 1.1f, .06f, .2f))); Claw? claw = null; m.On(1.84f, () => claw = new Claw(Fel, 2.05f, 1, 1.35f)); m.While(1.84f, 3.88f, k => { if (claw is not { } c) return; float t = m.Clock; c.Gone = t > 3.66f ? Ease((t - 3.66f) / .2f) : 0; float shut = Mathf.Lerp(.10f, .78f, Ease((t - 2.05f) / .12f)) * (1 - Ease((t - 3.5f) / .1f)); for (int f = 0; f < 5; f++) c.Curl[f] = shut * (f == 4 ? .9f : 1); /* The palm looks at whom it takes, the fingers reach around them. */ var way = (Arm_(Math.Min(t, 3.5f)) - Door()).Normalized(); var b = Basis.LookingAt(-way, Vector3.Up); c.Grip = new(b, Arm_(t) - way * .95f + Vector3.Up * .28f); });
            m.On(2.1f, () => { m.Sound("voice/1912/attack", 7); m.Sound("spell/Shadowfury/hit", 5); m.Slowly(.12f, .3f); Star(Node(m.Foe.Chest), Fel, default, 6); m.Shake(.7f); m.Foe.Hit(); m.Foe.Led(.4f, k => m.P(0, 2.6f * Ease(k), 8 + .4f * k)); m.Foe.Pose("R .40 .80 .20 L -.40 .80 .20 B -16 0 0 N -30 0 0 r .10 .10 .10 l -.10 .02 .16 t 40 40 0", 1.6f); }); m.On(2.8f, () => { m.Sound("spell/Kidney Shot/hit", 6); m.Sound("spell/Fel Fire/hit", 4); Bangs(m.Foe.Chest, Fel, 2.0f); m.Shake(.5f); m.Foe.Hit(); }); m.On(3.2f, () => { m.Say("strong", 4); m.Foe.Led(.32f, k => m.P(0, 3.0f * (1 - k * k) + .8f * MathF.Sin(k * Mathf.Pi), Mathf.Lerp(8.4f, 6.4f, k))); });
            m.On(3.52f, () => { m.Sound("spell/Thunder Clap/cast", 8); m.Sound("spell/Shadow Nova/hit", 7); m.Slowly(.32f, .14f); Crash(m, m.P(0, 0, 6.4f), Fel, 5, new(.17f, .20f, .14f), 1.5f); var g = Flat(m, 0, 0, 6.4f); Fires(g, Fel, Vector3.Up * .3f, 2.2f, 44, 2.2f, 10, 1); m.Foe.Fall(); }); m.On(3.95f, () => { m.Sound("spell/Shadowstep/cast", 5); Star(Free(Door()), Fel, default, 9); Ripple(Door(), 5, .07f, .45f); });
        });
        // ── He points. Somebody with a very large axe steps out of nothing.
        yield return new("Warlock", "The felguard", 3.2f, "ReadySpellOmni", "18849 0 5.2", $"""
            0.0 s  {Mage_}
            0.40 s {Gather_}
            0.72 i {Fling_} L -.12 .88 .58
            1.35 s {Fling_} L -.14 .84 .56
            1.70 s {Beckon} R .22 1.14 .12
            1.93 i {Fling_} R -.02 .58 .58 L -.32 .56 .06 T 0 -26 0
            3.0 s  {Mage_}
            """, """
            0.0 48 7 5.8 1.4 .6 46
            0.8 42 3 8.0 2.0 2.4 54
            1.5 38 1 9.6 2.4 4.0 56
            2.0 38 6 10.0 2.0 5.0 56
            3.2 38 10 9.0 1.6 4.8 50
            """, m =>
        {
            Walk(m); m.On(.3f, () => m.Say("attack!", 0)); m.On(.6f, () => { m.Sound("spell/Summon Felsteed/hit", 6); m.Sound("voice/14255/aggro", 8); var g = Flat(m, -.9f, 0, 2.6f); Floor(g, 1, Wraith, 2.6f, 0, .8f, 1.4f); Post(g, Wraith, 1.2f, 8, 0, .4f, 1.5f); Fires(g, Fel, Vector3.Up * .2f, 1.3f, 30, 1.8f, 8, .8f); Star(g, Fel, Vector3.Up * 1.6f, 7); m.Shake(.5f); });
            Beast(m, Wraith, .62f, 2.9f, 14255, 3.8f, c => (-.9f, .7f * MathF.Sin(Math.Clamp((c - 1.5f) / .45f, 0, 1) * Mathf.Pi), 1.6f + 1.4f * Ease((c - .62f) / .4f) + .2f * Ease((c - 1.5f) / .4f), 8), [(.62f, ["Attack2H", "Attack1H", "AttackUnarmed"], 1.25f), (1.46f, ["Attack2HL", "Attack2H", "Attack1H"], 1.25f)]);
            void Swing(float t, float roll, bool back, float size) { Stroke(m, Fel, t - .06f, 5.6f, 210, roll, 1.5f, back, .45f, 1.5f, .5f); Gash(m, Fel, t, () => m.Foe.Chest, size, roll, back, .6f, .6f); m.On(t, () => { m.Sound("swing/2", 6); m.Sound("crit/7/plate", 5); m.Sound("spell/Cleave/hit", 6); m.Slowly(.12f, .3f); m.Foe.Hit(); }); } Swing(1.05f, 14, false, 3.4f); m.On(1.6f, () => m.Sound("voice/14255/attack", 8));
            m.On(1.95f, () => { m.Say("strong", 4); m.Sound("spell/Mortal Strike/hit", 8); m.Sound("spell/Thunder Clap/cast", 7); m.Slowly(.3f, .14f); Crash(m, m.P(0, 0, 5.4f), Fel, 4.4f, new(.17f, .20f, .14f), 1.4f); var n = Node(m.Foe.Chest, m.Yaw); Edge(n, Fel, default, 5.0f, 86, 0, .7f, 2.1f); Edge(n, Wraith, Vector3.Back * .3f, 4.4f, 80, .04f, .7f, 1.9f); Blood(m.Foe.Chest, m.Ahead, 36); for (int i = 1; i < 6; i++) { var g = Flat(m, 0, 0, 5 + 1.3f * i); Heave(g.Position, m.Yaw + i, .9f - .1f * i, 1.6f); Fires(g, Fel, Vector3.Up * .1f, .3f, 10, 1.4f, 5, .8f, .04f * i); } m.Foe.Fling(m.D(new(0, 10, 7)), new(6, 0, 2)); });
        });
        // ── The ground around him burns, further out each time.
        yield return new("Warlock", "Rings of hellfire", 4.0f, "ReadySpellOmni", "18849 0 3.4", $"""
            0.0 s  {Mage_}
            0.45 s {Slam_} L -.20 .36 .40
            0.85 s {Both_} t 34 34 0
            1.33 i {Both_} L -.50 .66 .10 R .50 .66 .10 t 34 34 0
            1.70 s {Both_} L -.20 .70 .36 R .20 .70 .36 t 34 34 0
            2.03 i {Both_} L -.54 .74 .06 R .54 .74 .06 B -8 0 0 t 34 34 0
            2.60 s {Raise_} t 34 34 0
            2.84 i {Slam_}
            3.8 s  {Mage_}
            """, """
            0.0 40 8 6.4 1.4 .8 48
            1.2 34 12 9.6 1.6 1.2 54
            2.1 30 16 12.4 1.6 1.4 58
            2.9 28 20 15.0 1.4 1.8 60
            4.0 34 14 12.0 1.6 1.6 52
            """, m =>
        {
            Walk(m); m.On(.35f, () => { m.Say("attack", -2); m.Sound("spell/Hellfire/cast", 5); }); m.On(.5f, () => Floor(Flat(m, 0, 0, 0), 1, Fel, 3, 0, 2.6f, 1.4f)); m.While(.8f, 2.9f, k => { if (m.Nth(2)) { float a = GD.Randf() * Mathf.Tau; Fires(Node(m.At), Fel, new Vector3(MathF.Sin(a), .05f, MathF.Cos(a)) * 1.1f, .2f, 3, 1.1f, 3.4f, .6f); Motes(Node(m.At), Fel, 1.2f, 3, 1.4f, 3, .12f, 0); } if (m.Nth(8)) FxLights.Add(m.Body, Fel.Mid, 3.4f, 9, .2f); });
            void Ring_(float t, float r, VfxPalette p, float high, float shake) { m.On(t, () => { m.Sound("spell/Hellfire/hit", 5 + shake * 2); m.Sound("spell/Blast Wave/cast", 4 + shake * 2); m.Shake(shake); var g = Flat(m, 0, 0, 0); Floor(g, 0, p, r * 1.12f, 0, .6f, 1.9f); Floor(g, 3, p, r * .8f, 0, 2, 1.4f); Dome(g, p, r * .55f, 0, .4f, 1.2f, squash: .5f, from: .15f); int many = (int)(r * 6); for (int i = 0; i < many; i++) { float a = i * Mathf.Tau / many; var way = new Vector3(MathF.Sin(a), 0, MathF.Cos(a)); foreach (float k in new[] { .45f, .72f, 1f }) if ((i + (int)(k * 10)) % 2 == 0 || k > .9f) Fires(g, p, way * r * k + Vector3.Up * .1f, .25f, k > .9f ? 6 : 3, high * (.5f + .5f * k), 5 * high, .55f + .2f * k, .16f * k); } VfxBuild.Spikes(g, 0, new(.16f, .18f, .13f), p.Mid, 1.3f, Crown((int)(r * 5), r * .93f, high * .75f, .5f), .12f, .8f, .002f, outward: true); FxLights.Add(m.Body, p.Mid, 5 + shake, r * 2.4f, .5f); Ripple(m.Body, r, .06f, .5f); if ((m.Foe.At - m.At with { Y = m.Foe.At.Y }).Length() < r + .5f) m.Foe.Hit(); }); }
            Ring_(1.35f, 4, Fel, 1.3f, .6f); Ring_(2.05f, 7, Fel, 1.6f, .8f); m.On(2.5f, () => m.Say("strong", 5)); Ring_(2.85f, 10, Fel, 1.6f, 1.4f); m.On(2.85f, () => { m.Slowly(.28f, .15f); m.Sound("spell/Pyroblast/hit", 7); var g = Flat(m, 0, 0, 0); Post(g, Fel, 1.4f, 12, 0, .5f, 1.5f); Star(g, Fel, Vector3.Up * 1.2f, 9); Boulders(g, Fel, 22, 5, 4, .45f, .05f, 1.4f, 1.2f); m.Foe.Fling(m.D(new(0, 9, 9)), new(6, 0, 2)); });
        });
        // ── He grows horns, and wings, and is not himself for a while.
        yield return new("Warlock", "The demon within", 4.8f, "ReadySpellOmni", "18849 0 8", $"""
            0.0 s  {Mage_}
            0.50 s {Slam_} R .30 .60 .20 L -.30 .60 .20 B 46 0 0
            1.30 s {Slam_} R .20 .74 .16 L -.20 .74 .16 B 50 0 0 H 0 -.30 0
            1.55 i {Raise_} B -26 0 0 R .56 .96 -.10 L -.56 .96 -.10
            2.10 s {Raise_}
            2.52 i {Slam_}
            4.05 s {Slam_} H 0 -.28 0
            4.6 s  {Mage_}
            """, """
            0.0 34 5 5.6 1.4 .4 46
            1.3 28 0 6.4 1.8 .2 52
            1.9 34 -6 11.6 3.8 3.2 60
            2.5 38 8 12.0 2.2 6.6 58
            3.2 46 5 11.0 2.2 7.4 56
            3.8 40 6 12.0 2.2 8.0 58
            4.8 38 11 11.0 1.7 7.4 50
            """, m =>
        {
            Walk(m); m.On(.4f, () => { m.Say("attack", -4); m.Sound("spell/Shadowform/hit", 5); m.Sound("spell/Shadow Nova/pre", 5); }); m.While(.4f, 1.55f, k => { if (m.Nth(2)) { var g = Node(m.Feet); Fires(g, Wraith, Vector3.Up * (.2f + 1.4f * GD.Randf()), .5f, 5, 1.2f + k, 4, .6f); if (m.Nth(4)) Drain(g, Wraith, () => m.Body + new Vector3(GD.Randf() - .5f, GD.Randf(), GD.Randf() - .5f) * 7, () => m.Body, 3, 0, .4f, .14f); FxLights.Add(m.Body, Wraith.Mid, 2 + 3 * k, 8, .1f); } if (m.Nth(10)) m.Shake(.2f + .3f * k); }); m.On(1.5f, () => { m.Say("strong", 4); m.Sound("spell/Shadow Nova/hit", 8); m.Sound("voice/21322/attack", 8); m.Slowly(.2f, .2f); m.Shake(1.1f); var g = Node(m.Feet, m.Yaw); Post(g, Wraith, 1.5f, 13, 0, .6f, 1.7f); Dome(g, Wraith, 4, 0, .5f, 1.4f, from: .1f); Star(g, Wraith, Vector3.Up * 1.6f, 10); Floor(g, 0, Wraith, 7, 0, .7f, 1.7f); Floor(g, 3, Fel, 4, 0, 2.6f, 1.6f); Fires(g, Fel, Vector3.Up * .3f, 1.8f, 40, 2, 9, .9f); Ripple(m.Body, 6, .08f, .55f); });
            m.Hide(1.52f, 4.05f);
            // He is the demon for as long as this lasts; it goes wherever he goes.
            Beast(m, Wraith, 1.52f, 4.08f, 21322, 1.9f, _ => { var at = m.Feet - m.At; return (at.Dot(m.Right), at.Y, at.Dot(m.Ahead), 0); }, [(1.52f, ["Birth", "Roar", "Stand"], 1.2f), (2.10f, ["Fly", "JumpStart", "Jump", "Run"], 1.2f), (2.56f, ["Attack1H", "AttackUnarmed"], 1.6f), (3.12f, ["Attack2H", "Attack1H", "AttackUnarmed"], 1.05f)]); m.While(1.6f, 4.05f, k => { if (m.Nth(2)) Fires(Node(m.Feet), k > .4f ? Fel : Wraith, new(GD.Randf() * 1.6f - .8f, .1f, GD.Randf() * 1.2f - .6f), .3f, 3, 1.2f, 3.4f, .6f); if (m.Nth(5)) FxLights.Add(m.Body, Wraith.Mid, 3.4f, 9, .16f); });
            m.On(2.0f, () => { m.Sound("voice/21322/wing", 7); Mist(Flat(m, 0, 0, 0), new(.4f, .32f, .3f, .5f), Vector3.Up * .2f, Vector3.Right, 180, 30, 10, 2.2f, .9f, ring: 1); }); m.On(2.55f, () => { m.Sound("spell/Thunder Clap/cast", 8); m.Sound("spell/Fel Fire/hit", 6); m.Slowly(.16f, .25f); Crash(m, m.P(0, 0, 7.4f), Wraith, 4.6f, new(.20f, .16f, .24f), 1.3f); Fires(Flat(m, 0, 0, 7.4f), Fel, Vector3.Up * .2f, 3, 50, 2, 8, .9f); m.Foe.Hit(); m.Foe.Pose("R .40 .50 .20 L -.40 .50 .20 B 30 0 0 H 0 -.26 0 r .14 0 -.24 l -.14 0 .20", 1.0f); });
            m.On(3.05f, () => { m.Sound("voice/21322/attack", 7); m.Sound("crit/7/flesh", 5); m.Slowly(.1f, .35f); var n = Node(m.Foe.Chest, m.Yaw); Paw(n, Fel, Wraith, default, 3.4f, 24, 0, false, .6f); Star(n, Fel, default, 6); Blood(m.Foe.Chest, m.Right, 20); m.Shake(.7f); m.Foe.Hit(); }); m.On(3.65f, () => { m.Say("strong", 6); m.Sound("voice/21322/attack", 9); m.Sound("spell/Mortal Strike/hit", 7); m.Sound("spell/Shadow Nova/hit", 7); m.Slowly(.32f, .13f); m.Shake(1.4f); var n = Node(m.Foe.Chest, m.Yaw); foreach (int q in new[] { -1, 1 }) Edge(n, q > 0 ? Fel : Wraith, default, 5.2f, 40 * q, 0, .8f, 2.2f, q < 0); Star(n, Fel, default, 10); Dome(n, Wraith, 4.6f, 0, .5f, 1.4f, from: .1f); Fires(n, Fel, default, 1.4f, 50, 2.2f, 9, 1); Streaks(n, Fel, default, Vector3.Forward, 70, 90, 26, 1.2f, .5f, 5); var g = Flat(m, 0, 0, 8); Floor(g, 0, Fel, 8, 0, .8f, 1.8f); Floor(g, 3, Wraith, 4.6f, 0, 3, 1.7f); Blood(m.Foe.Chest, m.Ahead, 44); FxLights.Add(m.Foe.Chest, Fel.Mid, 7, 16, .7f); Ripple(m.Foe.Chest, 7, .1f, .6f); m.Foe.Fling(m.D(new(0, 10, 11)), new(6, 0, 2)); }); m.On(4.05f, () => { m.Sound("spell/Shadowform/hit", 5); Puff_(m.Feet, m.Yaw, 1.6f); Star(Node(m.Body), Wraith, default, 6); });
        });
        // ── She stands beside him. Her whip is longer than it looks.
        yield return new("Warlock", "The whip", 3.2f, "ReadySpellOmni", "18849 0 7", $"""
            0.0 s  {Mage_}
            0.38 s {Beckon}
            0.72 i {Fling_} L -.12 .86 .58
            1.10 s {Both_}
            1.48 s {Beckon} R .10 .84 .50
            1.92 i {Gather_} L -.30 .66 -.06 B -8 0 0
            2.08 s {Gather_} L -.36 .90 -.20 T 0 -44 0
            2.30 i {Fling_}
            3.0 s  {Mage_}
            """, """
            0.0 46 7 5.8 1.4 .4 46
            0.8 40 5 7.6 1.7 3.0 50
            1.4 34 5 8.6 1.7 4.0 52
            2.0 38 5 7.4 1.6 1.8 50
            2.5 32 7 9.6 1.8 5.0 54
            3.2 34 10 9.0 1.6 5.4 50
            """, m =>
        {
            Walk(m); m.On(.3f, () => { m.Say("attack!", 0); m.Sound("voice/4162/aggro", 7); var g = Flat(m, 1.3f, 0, -.1f); Post(g, Violet, .8f, 6, 0, .4f, 1.4f); Floor(g, 1, Violet, 1.8f, 0, .7f, 1.4f); Star(g, Violet, Vector3.Up * 1.3f, 5); Motes(g, Violet, .8f, 26, 1.2f, 2.8f, .14f, 4); }); Beast(m, Violet, .32f, 2.95f, 4162, 2.5f, c => (1.3f, 0, .1f - .4f * Ease((c - 1.5f) / .3f) + .6f * Ease((c - 1.98f) / .3f), -6), [(.32f, ["Stand"], 1), (.58f, ["Attack1H", "AttackUnarmed", "Stand"], 1.5f), (1.36f, ["AttackUnarmed", "Attack1H", "Stand"], 1.1f), (1.98f, ["Attack1H", "Stand"], 1.6f)]);
            Vector3 Grip() => m.P(1.05f, 1.75f, .7f); m.On(.86f, () => { m.Sound("swing/2", 6); World.AddChild(new Limb(Violet, 1.62f, (s, t) => { float c = .86f + s; var h = Grip(); if (c < 1.02f) { var tip = h.Lerp(m.Foe.Chest, Out(s / .15f)); return h.Lerp(tip, t) + Vector3.Up * MathF.Sin(t * 9 - s * 40) * .5f * t * (1 - t) * 3 + m.Right * MathF.Sin(t * 7 - s * 30) * .5f * t * (1 - t) * 3; } if (c < 2.12f) { if (t < .72f) return h.Lerp(m.Foe.Chest, t / .72f) + Vector3.Down * MathF.Sin(t / .72f * Mathf.Pi) * (c < 1.5f ? .45f * (1 - (c - 1.02f) * 2) : 0) + Vector3.Up * MathF.Sin(t * 20 - s * 60) * .03f; float a = (t - .72f) / .28f * Mathf.Tau * 1.8f; return m.Foe.Chest + (new Vector3(MathF.Sin(a), 0, MathF.Cos(a)) * .36f + Vector3.Up * (.22f - .44f * (t - .72f) / .28f)); } float q = Math.Clamp((c - 2.12f) / .18f, 0, 1); var back = h - m.Ahead * 3.4f * t + Vector3.Up * (2.6f * t); var hit = h.Lerp(m.Foe.Chest + Vector3.Up * .2f, t) + Vector3.Up * MathF.Sin(t * Mathf.Pi) * 1.6f * (1 - q); return back.Lerp(hit, In(q)); }, (_, _) => Vector3.Forward, t => { float r = .075f * (1 - .55f * t); return new(r, r); }, 2, 2.0f, .05f, .2f)); });
            m.On(1.0f, () => { m.Sound("spell/Rend/hit", 5); m.Sound("shoot", 6); Star(Node(m.Foe.Chest), Violet, default, 5); Streaks(Node(m.Foe.Chest), Violet, default, Vector3.Up, 160, 24, 13, .7f, .4f); Ripple(m.Foe.Chest, 2.4f, .05f, .35f); m.Shake(.4f); m.Foe.Hit(); m.Foe.Pose("R .16 .62 .14 L -.16 .62 .14 B 6 0 0 N -14 0 0 H 0 -.04 0", 1.3f); }); m.On(1.5f, () => { m.Sound("voice/4162/attack", 6); m.Sound("swing/1", 4); m.Foe.Led(.45f, k => m.P(0, .5f * MathF.Sin(k * Mathf.Pi), Mathf.Lerp(6.9f, 2.4f, k * k))); }); m.While(1.5f, 1.95f, k => { if (m.Nth(3)) Dust(m.Foe.At, 1); });
            foreach (int q in new[] { 0, 1, 2 }) { int k = q; m.On(1.96f + .03f * k, () => { m.Sound("spell/Searing Pain/hit", 1); Star(Node(m.Foe.Chest + Vector3.Up * (.4f - .4f * k)), Pink, default, 2.6f); }); }
            m.On(2.3f, () => { m.Say("strong", 5); m.Sound("shoot", 9); m.Sound("spell/Mortal Strike/hit", 7); m.Sound("spell/Shadow Nova/hit", 5); m.Slowly(.28f, .15f); m.Shake(1); var a = m.Foe.Chest; var n = Node(a, m.Yaw); Edge(n, Violet, default, 3.6f, 62, 0, .6f, 2.1f); Edge(n, Pink, default, 3.2f, -28, .03f, .6f, 2, true); Star(n, Violet, default, 9); Dome(n, Violet, 3.2f, 0, .45f, 1.4f, from: .1f); Streaks(n, Violet, default, Vector3.Forward, 60, 60, 24, 1.1f, .5f, 4); Shards(n, Pink, default, Vector3.Up, 140, 30, 10, .26f, .9f, 9); var g = Node(m.Foe.At, m.Yaw); Floor(g, 0, Violet, 6, 0, .6f, 1.7f); Floor(g, 3, Violet, 3, 0, 2, 1.4f); Blood(a, m.Ahead, 30); FxLights.Add(a, Violet.Mid, 6, 13, .5f); Ripple(a, 5, .08f, .5f); m.Foe.Fling(m.D(new(0, 11, 9)), new(6, 0, 2)); });
        });
        // ── A seed no larger than an apple. Then everything goes to it.
        yield return new("Warlock", "The black seed", 4.8f, "ReadySpellOmni", "18849 0 9", $"""
            0.0 s  {Mage_}
            0.45 s {Both_} L -.06 .74 .40 R .06 .74 .40
            1.40 s {Gather_}
            1.62 i {Fling_}
            2.05 s {Both_} L -.36 .82 .36 R .36 .82 .36
            3.40 s {Both_} L -.22 .80 .50 R .22 .80 .50 H 0 -.14 0
            3.80 s {Both_} L -.06 .78 .54 R .06 .78 .54 H 0 -.18 0
            3.95 i {Raise_} L -.56 .90 .10 R .56 .90 .10
            4.6 s  {Mage_}
            """, """
            0.0 44 6 5.6 1.4 .4 46
            1.5 34 5 8.0 1.7 2.6 50
            2.2 28 4 11.6 2.6 7.4 56
            3.7 22 2 9.6 2.6 8.2 52
            4.0 24 6 13.6 2.8 8.4 60
            4.8 32 11 12.0 1.8 8.0 52
            """, m =>
        {
            Walk(m); Vector3 Heart() => m.P(0, 2.9f, 9); m.On(.35f, () => { m.Say("attack", -5); m.Sound("spell/Seed of Corruption/pre", 5); }); Ball(m, Wraith, .5f, 1.12f, .28f, s => (m.Hand + m.Off) / 2, s => Out(s / .6f), -1, false, true); m.While(.5f, 1.6f, k => { if (m.Nth(3)) Drain(Node(m.Body), Wraith, () => m.Body + new Vector3(GD.Randf() - .5f, GD.Randf() - .3f, GD.Randf() - .5f) * 5, () => (m.Hand + m.Off) / 2, 3, 0, .4f, .10f); }); Vector3 from = default; m.On(1.6f, () => { from = m.Off; m.Say("strong", 0); m.Sound("spell/Seed of Corruption/cast", 5); }); Ball(m, Wraith, 1.6f, .34f, .32f, s => from.Lerp(Heart(), Ease(s / .34f)), null, -1, true, true);
            float Big(float c) => c < 3.72f ? .5f + 1.15f * Ease((c - 1.95f) / 1.6f) + .06f * MathF.Sin(c * 22) : 1.65f * (1 - Ease((c - 3.72f) / .2f)) + .12f; Ball(m, Wraith, 1.92f, 2.02f, 1, s => Heart(), s => Big(1.92f + s), -1, false, true); m.On(1.95f, () => { m.Sound("spell/Shadow Nova/pre", 7); m.Sound("spell/Mind Flay/channel", 5); var n = Free(Heart()); Star(n, Wraith, default, 7); m.Shake(.4f); m.Foe.Hit(); m.Foe.Led(.6f, k => m.P(0, 2.0f * Ease(k), 9)); m.Foe.Pose("R .46 1.0 .06 L -.46 1.0 .06 B -14 0 0 N -30 0 0 r .16 .10 -.10 l -.16 .06 .10 t 50 50 0", 2.2f); });
            for (int i = 0; i < 5; i++) { int k = i; Rope(m, k % 2 == 0 ? Wraith : Violet, 2.0f, 1.8f, .10f, (s, t) => { float a = t * Mathf.Tau * .82f + s * (5 + k) + k * 1.3f, r = (1.7f + .5f * k) * (1 - .35f * s); var tilt = new Basis(new Vector3(MathF.Sin(k * 2f), .3f, MathF.Cos(k * 2f)).Normalized(), .5f + .3f * k); return Heart() + tilt * new Vector3(MathF.Sin(a), 0, MathF.Cos(a)) * r; }, 30, 2.1f, false, false); } for (int i = 0; i < 26; i++) { int k = i; float a = k * 2.4f, r = 3.0f + 3.2f * GD.Randf(), size = .22f + .34f * GD.Randf(), born = 2.0f + 1.2f * GD.Randf(); Lead(m, born, 3.85f - born, () => Rock(Wraith, size, .5f), s => { float q = In(s / (3.85f - born)), t = a + 6 * q * q; var floor_ = m.P(MathF.Sin(a) * r, 0, 9 + MathF.Cos(a) * r); var in_ = Heart() + (m.Right * MathF.Sin(t) + m.Ahead * MathF.Cos(t)) * r * (1 - q); return new Transform3D(new Basis(new Vector3(.4f, .7f, .5f).Normalized(), s * 5) * Basis.FromScale(Vector3.One * (1 - .6f * q)), (floor_ with { Y = Mathf.Lerp(floor_.Y, Heart().Y, Ease(s / (3.85f - born))) }).Lerp(in_, q)); }); m.On(born, () => { if (k % 4 == 0) Dust(m.P(MathF.Sin(a) * r, 0, 9 + MathF.Cos(a) * r), 1); }); }
            m.While(2.0f, 3.85f, k => { if (m.Nth(2)) { float a = GD.Randf() * Mathf.Tau, r = 5 + 2 * GD.Randf(); var at = Heart() + new Vector3(MathF.Sin(a) * r, GD.Randf() * 4 - 2.6f, MathF.Cos(a) * r); Streaks(Free(at), Wraith, default, (Heart() - at).Normalized(), 4, 3, 15, .8f, .36f, 0); } if (m.Nth(5)) { FxLights.Add(Heart(), Wraith.Mid, 3 + 3 * k, 10, .2f); m.Shake(.14f + .24f * k); Ripple(Heart(), 3 + 2 * k, -.04f - .04f * k, .4f); } }); foreach (float t in new[] { 2.6f, 3.1f }) m.On(t, () => { m.Sound("spell/Mind Blast/hit", 4); Bangs(m.Foe.Chest, Wraith, 1.7f); m.Foe.Hit(); }); m.On(3.72f, () => { m.Sound("spell/Shadowstep/cast", 7); Dome(Free(Heart()), Violet, 5, 0, .22f, 1.2f, from: 5); m.Slowly(.12f, .3f); });
            m.On(3.95f, () => { m.Say("strong", 6); m.Sound("spell/Shadow Nova/hit", 9); m.Sound("spell/Thunder Clap/cast", 8); m.Sound("spell/Mind Blast/hit", 6); m.Slowly(.36f, .12f); m.Shake(1.7f); var n = Node(Heart(), m.Yaw); Star(n, Violet, default, 14); for (int i = 0; i < 3; i++) Dome(n, i % 2 == 0 ? Wraith : Violet, 4.0f + 1.6f * i, .05f * i, .55f, 1.4f, from: .06f); for (int i = 0; i < 8; i++) Edge(n, i % 2 == 0 ? Wraith : Violet, default, 4.6f, i * 45, .012f * i, .8f, 2, i % 2 == 1); Shards(n, Wraith, default, Vector3.Up, 175, 90, 17, .6f, 1.2f, 8); Streaks(n, Violet, default, Vector3.Up, 175, 120, 28, 1.4f, .55f, 4); Boulders(n, Wraith, 24, 2.6f, 3, .5f, 0, 1.5f); var g = Flat(m, 0, 0, 9); Floor(g, 0, Violet, 11, 0, .9f, 1.8f); Floor(g, 3, Wraith, 6, 0, 3.2f, 1.9f); VfxBuild.Spikes(g, 0, new(.18f, .13f, .22f), Wraith.Mid, 1.1f, Crown(18, 3.6f, 1.7f, .7f), 0, 2.2f, .005f, outward: true); FxLights.Add(Heart(), Violet.Mid, 9, 22, .9f); Ripple(Heart(), 9, .12f, .7f); m.Foe.Free(); m.Foe.Fling(m.D(new(0, 10, 10)), new(6, 1, 3)); });
        });
    }
    static void Bangs(Vector3 a, VfxPalette p, float size) { var n = Free(a); Star(n, p, default, size * 2); Dome(n, p, size, 0, .4f, 1.3f, from: .15f); Streaks(n, p, default, Vector3.Up, 180, (int)(12 * size), 9 * size, .6f, .35f, 4); FxLights.Add(a, p.Mid, 3, size * 5, .4f); Ripple(a, size * 1.4f, .05f, .4f); }
    static Basis Turned(Vector3 way) { if (way.LengthSquared() < 1e-6f) way = Vector3.Forward; way = way.Normalized(); return Basis.LookingAt(way, Math.Abs(way.Y) > .97f ? Vector3.Right : Vector3.Up); }
    /// <summary>A skull of bone and fire, a yard tall. It looks along -Z.</summary>
    static Node3D Skull_(VfxPalette p)
    {
        var h = new Node3D(); var bone = VfxBuild.SolidMaterial(0, new(.62f, .66f, .46f), p.Mid, .5f); var dark = VfxBuild.SolidMaterial(0, new(.02f, .04f, .01f), p.Mid, .1f); var fire = VfxBuild.SolidMaterial(0, p.Mid, p.Hot, 3.4f); void P(Mesh q, Material mt, Vector3 at, Vector3 s, float turn = 0) { var x = VfxBuild.Instance(q, mt, at, s); x.Rotation = new(turn, 0, 0); x.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; h.AddChild(x); }
        P(VfxBuild.Ball, bone, new(0, .16f, .06f), new(.40f, .38f, .46f)); P(VfxBuild.Ball, bone, new(0, .02f, -.20f), new(.29f, .25f, .24f)); foreach (int q in new[] { -1, 1 }) { P(VfxBuild.Ball, dark, new(.145f * q, .09f, -.34f), new(.115f, .125f, .11f)); P(VfxBuild.Ball, fire, new(.145f * q, .08f, -.40f), new(.052f, .052f, .05f)); P(VfxBuild.Ball, bone, new(.25f * q, -.06f, -.20f), new(.11f, .08f, .16f)); P(VfxBuild.Cone, bone, new(.33f * q, .50f, .10f), new(.09f, .46f, .09f), .5f); } P(VfxBuild.Cone, dark, new(0, -.03f, -.42f), new(.055f, .12f, .05f)); P(VfxBuild.Ball, dark, new(0, -.24f, -.22f), new(.19f, .13f, .16f)); for (int i = 0; i < 6; i++) { float x = (i - 2.5f) * .064f; P(VfxBuild.Cone, bone, new(x, -.17f, -.37f + .5f * x * x * 4), new(.03f, .10f, .03f), Mathf.Pi); P(VfxBuild.Cone, bone, new(x, -.35f, -.33f + .5f * x * x * 4), new(.03f, .10f, .03f)); } P(VfxBuild.Ball, bone, new(0, -.40f, -.17f), new(.22f, .08f, .22f)); return h;
    }
}
