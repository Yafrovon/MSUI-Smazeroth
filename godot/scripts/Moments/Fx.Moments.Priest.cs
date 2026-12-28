using Arpg.Client.Vfx;
using Godot;
namespace Legends;

public static partial class Fx
{
    static IEnumerable<Moment> Priests()
    {
        // ── A scythe taller than the hero. Three cuts like a dance, and what is cut off comes to the hero.
        yield return new("Priest", "The harvest", 5.0f, "Ready1H", "18849 -1.9 2.9,18849 1.9 2.9,18849 0 4.0,18849 -2.9 4.8,18849 2.9 4.9", $"""
            0.0 s  {Mage_}
            0.50 s R .16 .74 .28 G .20 W .1 1 -.1 L .02 .56 .28 B -4 0 0
            0.85 s R .34 .74 -.10 W .7 .5 -.5 T 0 34 0 B 0 34 0 N 0 -50 0 H .02 -.12 -.03
            1.20 i S 0 -200 0 R -.10 .60 .42 W .2 -.1 1 T 0 0 0 B 6 -20 0 N 0 10 0 H 0 -.14 0 J 0 0 .4
            1.42 o S 0 -370 0 R -.30 .66 .24 W -.9 .1 .3 B 4 -36 0
            1.80 s S 0 -360 0 R -.32 .80 -.02 W -.7 .5 -.5 B 0 -36 0 N 0 46 0
            2.12 i S 0 -170 0 R .10 .58 .42 W -.2 -.1 1 B 6 20 0 N 0 -10 0 J 0 0 .9
            2.32 o S 0 10 0 R .34 .66 .20 W .9 .1 .3 B 4 34 0
            2.70 s S 0 0 0 R .10 1.14 -.06 W .1 .8 -.6 B -24 0 0 N -4 0 0 T 0 0 0 H 0 .01 0 t 22 22 0
            2.98 i R .02 .46 .44 W 0 -.3 .95 B 34 0 0 T 8 0 0 N -14 0 0 H 0 -.22 .06 t 0 0 0 l -.13 0 .28 r .14 0 -.24
            3.7 s  B 28 0 0
            4.3 s  {Mage_} S 0 0 0 L -.36 .84 .16 J 0 0 .9
            """, """
            0.0 40 7 5.6 1.4 .8 48
            1.0 48 14 8.6 1.5 1.8 54
            2.2 34 15 8.8 1.5 2.0 54
            2.9 44 2 8.6 2.0 2.0 56
            3.4 60 8 9.5 1.7 2.4 54
            4.2 84 6 8.0 1.7 1.8 52
            5.0 92 6 7.0 1.6 1.4 48
            """, m =>
        {
            m.Bare(); m.On(.35f, () => { m.Sound("spell/Shadowform/cast", 4); var n = Node(m.Body, m.Yaw); Star(n, Wraith, default, 4); Mist(n, new(.12f, .02f, .2f, .7f), Vector3.Down, Vector3.Right, 180, 26, 5, 2, 1.2f, ring: .5f); }); Wield(m, Scythe, Wraith, 3.3f, .4f, 4.2f, .30f, 1.7f, grow: .45f); foreach (var (t, back, roll) in new[] { (1.12f, true, 6f), (2.04f, false, -6f) }) { bool b = back; float r = roll; m.On(t, () => { var n = Node(m.Feet, m.Yaw); m.Sound("swing/2", 6); m.Sound("spell/Shadow Word: Death/cast", 3); m.Say("attack", 0); Cut(n, Wraith, 4.4f, 350, r, 0, .5f, 1.8f, 1.15f, .42f, b); Cut(n, Petal, 3.6f, 330, r, .05f, .45f, 1.0f, 1.25f, .55f, b); Mist(n, new(.12f, .02f, .2f, .6f), Vector3.Up * .1f, Vector3.Right, 180, 30, 10, 2, .8f, ring: 1.4f); m.Shake(.35f); }); }
            for (int i = 0; i < 3; i++) { int k = i; m.On(1.24f + .06f * i, () => { m.Foes[k].Hit(); Bang(m, m.Clock, Wraith, () => m.Foes[k].Chest, .7f, .2f); var a = m.Foes[k].At; var d = ((a - m.At) with { Y = 0 }).Normalized(); m.Foes[k].Led(.3f, t => a + d * .7f * Out(t)); }); } for (int i = 0; i < 5; i++) { int k = i; m.On(2.16f + .04f * i, () => { Bang(m, m.Clock, Wraith, () => m.Foes[k].Chest, .7f, .2f); m.Foes[k].Hit(); m.Foes[k].Pose("B 20 0 0 N 24 0 0 H 0 -.10 0 R .20 .60 .30 L -.20 .60 .30", .8f); }); }
            m.On(2.90f, () => { m.Say("strong", 4); m.Sound("swing/2", 6); var n = Node(m.Feet, m.Yaw); Cut(n, Wraith, 4.6f, 190, 90, 0, .5f, 2, 1.4f, .45f); }); m.On(3.0f, () => { m.Sound("spell/Shadow Word: Death/hit", 5); m.Sound("spell/Shadow Nova/hit", 4); m.Slowly(.32f, .16f); var g = Flat(m, 0, 0, 3.4f); Floor(g, 0, Wraith, 6, 0, .7f, 1.6f); Lay(g, 3, Wraith, 5, 0, 2, 1.3f); Star(g, Wraith, Vector3.Up, 9); Ripple(m.P(0, 1, 3.4f), 6, .09f, .5f); m.Shake(1); foreach (var f in m.Foes) f.Fall(); });
            for (int i = 0; i < 5; i++) { int k = i; Phantom(m, k % 2 == 0 ? Wraith : Petal, 3.15f + .05f * i, 1.35f, 18849, ["Fly", "Stand"], 2.1f, s => { var a = m.Foes[k].Home - m.At; float r = a.Dot(m.Right), f = a.Dot(m.Ahead), go = In((s - .35f) / .8f); return (Mathf.Lerp(r, 0, go), .4f + 1.7f * Out(s / .5f) - .9f * go, Mathf.Lerp(f, .9f, go), 180); }, 1.4f, solid: .3f); } m.On(4.35f, () => { m.Sound("spell/Heal/hit", 4); var n = Node(m.Body, m.Yaw); Star(n, Wraith, default, 5); Cut(n, Petal, 1.8f, 358, 0, 0, .5f, 1.3f, 0, .7f); Motes(n, Petal, .8f, 40, 1.2f, 3, .13f, 4, 0, 0); });
        });
        // ── Something with black wings stands behind them and folds its wings.
        yield return new("Priest", "The black angel", 5.4f, "ReadySpellOmni", "18849 0 7.6,18849 -1.1 8.4,18849 1.1 8.4", $"""
            0.0 s  {Mage_}
            0.50 s R .22 .64 .26 L -.22 .64 .26 B 10 0 0 N 20 0 0
            1.10 s R .46 .84 .04 L -.46 .84 .04 B -14 0 0 N -14 0 0 W .4 1 0
            2.05 s R .48 .90 -.02 L -.48 .90 -.02 B -18 0 0
            2.50 i R .06 .66 .34 L -.06 .68 .36 B 18 0 0 N 20 0 0 H 0 -.06 0 W 0 1 .2 E .9 -.1 0 F -.9 -.1 0
            3.10 s R .02 .62 .30 L -.02 .64 .32 B 22 0 0
            3.35 o R .44 .70 .16 L -.44 .70 .16 B -8 0 0 N -10 0 0 H 0 0 0
            4.4 s  {Mage_}
            """, """
            0.0 34 6 5.6 1.4 .6 46
            1.0 30 -4 9.5 2.6 2.4 56
            2.0 26 -8 10.5 3.4 4.4 58
            2.7 22 -2 9.0 2.6 4.8 56
            3.5 30 6 12.0 2.4 5.8 56
            5.4 34 10 12.5 1.8 6.6 50
            """, m =>
        {
            m.Bare(); m.On(.8f, () => { m.Sound("spell/Shadowform/cast", 4); m.Sound("spell/Psychic Scream/pre", 2); var g = Flat(m, 0, 0, 9.4f); Lay(g, 3, Shade, 5.4f, 0, 3, 1.3f); Mist(g, new(.06f, .01f, .10f, .85f), Vector3.Up * .3f, Vector3.Up, 80, 50, 6, 3.4f, 2.4f, ring: 2.4f); m.Shake(.4f); }); Phantom(m, Wraith, .85f, 2.75f, 5233, ["Fly", "Stand"], 7.2f, s => (0, -5.5f * (1 - Out(s / 1.0f)) - .2f + .15f * MathF.Sin(s * 2.4f), 10.0f - .9f * Ease((s - 1.45f) / .4f), 180), 1.1f, speed: .6f, solid: .85f); m.On(1.2f, () => { foreach (var f in m.Foes) f.Pose("N -34 0 0 B -14 0 0 R .30 .62 .20 L -.30 .62 .20 H 0 -.06 -.04", 1.4f); }); m.On(1.6f, () => { m.Sound("spell/Fear/cast", 3); m.Say("attack", -4); });
            for (int side = -1; side <= 1; side += 2) for (int i = 0; i < 9; i++) { int q = side, k = i; Rope(m, Shade, 1.55f + .02f * k, 1.95f, .42f - .025f * k, (s, t) => { float c = s + 1.55f, shut = Ease((c - 2.35f) / .22f), burst = Ease((c - 3.32f) / .2f), open = 1 - .92f * shut + 1.2f * burst; float a = (.25f + .20f * k) * open + .06f * MathF.Sin(c * 5 + k), len = (5.0f - .28f * k) * Out(s / .4f) * (1 - .35f * shut); var root = m.P(q * .5f, 4.6f, 9.6f); var tip = root + m.D(new Vector3(q * MathF.Sin(a) * len, MathF.Cos(a) * len * (1 - 1.7f * shut) - 1.2f * shut, -1.1f * shut - .2f * k * shut)); var bow = m.D(new Vector3(q * 1.5f * shut, 1.0f * (1 - shut), -.9f * shut)) * MathF.Sin(t * Mathf.Pi); return root.Lerp(tip, t) + bow + Vector3.Down * .5f * t * t; }, 18, 1.6f, true); }
            m.On(2.48f, () => { m.Sound("spell/Shadow Bolt/hit", 4); m.Sound("swing/2", 5); m.Shake(.7f); var g = Flat(m, 0, 0, 8); Dome(g, Shade, 2.8f, 0, .9f, 1.2f, 0, 1.4f, from: .8f); Mist(g, new(.05f, .01f, .09f, .95f), Vector3.Up * 1.4f, Vector3.Up, 180, 40, 2, 2.8f, .95f, ring: 1); foreach (var f in m.Foes) { f.Pose("B 40 0 0 N 30 0 0 H 0 -.24 0 R .16 .86 .16 L -.16 .86 .16", .9f); var a = f.At; f.Led(.25f, t => a.Lerp(m.P(0, 0, 8.1f), .6f * t)); } }); m.While(2.55f, 3.3f, k => { m.Shake(.12f + .2f * k); if (!m.Nth(4)) return; var g = Flat(m, 0, 1.4f, 8); VfxBuild.Lightning(g, Wraith, new(GD.Randf() * 3 - 1.5f, GD.Randf() * 2 - 1, -1), new(GD.Randf() * 3 - 1.5f, GD.Randf() * 2 - 1, -1.2f), .14f, 0, .16f, 2, 1); });
            m.On(3.34f, () => { m.Say("strong", 4); m.Sound("spell/Shadow Nova/cast", 5); m.Sound("spell/Mind Blast/hit", 5); m.Slowly(.32f, .15f); Crash(m, m.P(0, 0, 8), Wraith, 5, new(.22f, .16f, .28f), 1.3f); var g = Flat(m, 0, 0, 8); Feathers(g, Shade, 3, 70, 3, 2.4f, .6f); Dome(g, Wraith, 6, 0, .6f, 1.4f, from: .1f); Star(g, Wraith, Vector3.Up * 1.5f, 12); Scatter(m, m.P(0, 0, 8), 8, 9); });
        });
        // ── A thousand feathers hang still. Then they are knives.
        yield return new("Priest", "A thousand feathers", 5.2f, "ReadySpellOmni", "18849 0 8.4,18849 -2.2 9.4,18849 2.3 9.2,18849 .2 11", $"""
            0.0 s  {Mage_}
            0.55 s H 0 -.14 0 B 20 0 0 N 16 0 0 R .10 .60 .28 L -.10 .60 .28 E .8 0 0 F -.8 0 0
            1.05 o H 0 .02 0 J 0 1.4 0 B -18 0 0 N -22 0 0 R .50 .98 -.04 L -.50 .98 -.04 W .5 1 0 t 44 44 0 r .06 .02 -.06 l -.05 .08 .02
            2.10 s J 0 1.8 0 R .48 1.02 -.08 L -.48 1.02 -.08
            2.35 s R .40 .90 -.20 L -.40 .90 -.20 B -22 0 0
            2.55 i R .14 .74 .46 L -.14 .74 .46 B 16 0 0 N -4 0 0
            3.5 s  R .16 .72 .44 L -.16 .72 .44 J 0 1.5 0
            4.2 s  J 0 0 0 {Mage_}
            """, """
            0.0 26 6 5.8 1.4 .4 46
            1.1 12 -6 7.6 2.8 .2 56
            2.2 10 -8 9.0 3.2 .8 58
            2.8 40 5 11.5 2.4 4.6 58
            3.7 40 8 12.5 2.0 6.6 54
            5.2 36 10 12.5 1.7 6.8 50
            """, m =>
        {
            m.Bare(); m.On(1.0f, () => { m.Sound("spell/Holy Nova/cast", 4); m.Sound("spell/Avenging Wrath/cast", 1); var n = Node(m.Body, m.Yaw); Star(n, Petal, default, 6); Feathers(n, Petal, 1.6f, 40, .4f, 2.4f); Floor(Flat(m, 0, 0, 0), 0, Petal, 4, 0, .6f, 1.4f); Ripple(m.Body, 4, .07f, .5f); foreach (bool left in new[] { false, true }) for (int i = 0; i < 3; i++) Face(Node(m.On_(left ? -.6f : .6f, 1.7f, -.3f), m.Yaw), i == 1 ? Light : Petal, default, 2.6f - .4f * i, left ? 215 - 16 * i : -35 + 16 * i, .06f * i, 1.5f, .55f, !left, 120, .5f, 10); });
            for (int i = 0; i < 64; i++) { int k = i; float a = k * 2.39996f, r = 1.1f + 2.5f * MathF.Sqrt(k / 64f), born = 1.15f + .010f * k, goes = 2.55f + .017f * (k * 7 % 64), x = MathF.Cos(a) * r * 1.35f, y = 2.7f + MathF.Sin(a) * r * .8f, z = -.7f - .5f * MathF.Sin(k * 1.7f); var tone = k % 4 == 0 ? Silver : Petal; Vector3 At_(float c) => m.P(x, y + .10f * MathF.Sin(c * 2 + k), z); var aim = new Vector3(MathF.Sin(k * 1.9f) * 2.8f, .3f + .9f * (k % 3) * .5f, 9.6f + 2 * MathF.Cos(k * 2.7f)); Lead(m, born, goes - born + .26f, () => Quill(tone), s => { float c = s + born, fly = Math.Clamp((c - goes) / .24f, 0, 1), turn = Ease((c - 2.2f) / .2f); var from = At_(Math.Min(c, goes)); var to = m.P(aim.X, aim.Y, aim.Z); var way = Vector3.Up.Lerp((to - from).Normalized(), turn).Normalized(); if (way.LengthSquared() < .2f) way = m.Ahead; return new Transform3D(Along(way) * new Basis(Vector3.Up, (1 - turn) * (c * 1.4f + k)) * Basis.FromScale(Vector3.One * Out(s / .2f) * (1 + fly)), from.Lerp(to, fly)); }); if (k % 3 == 0) m.On(goes + .24f, () => { var n = Free(m.P(aim.X, aim.Y, aim.Z)); Star(n, tone, default, 1.7f); Streaks(n, tone, default, Vector3.Up, 90, 5, 8, .45f, .25f, 6); if (k % 9 == 0) { m.Sound("spell/Smite/hit", 1); foreach (var f in m.Foes) f.Hit(); m.Shake(.2f); } }); }
            m.On(2.5f, () => { m.Say("strong", 3); m.Sound("spell/Holy Fire/cast", 4); }); foreach (float t in new[] { 2.6f, 2.85f, 3.1f, 3.35f }) m.On(t, () => m.Sound("swing/0", 5)); m.On(3.86f, () => { m.Sound("spell/Holy Nova/hit", 5); m.Slowly(.24f, .18f); var g = Flat(m, 0, 0, 9.6f); Dome(g, Petal, 4.6f, 0, .55f, 1.4f, from: .1f); Post(g, Petal, 1.8f, 12, 0, .7f, 1.4f); Lay(g, 1, Petal, 5, 0, 1.6f, 1.4f); Feathers(g, Petal, 3.4f, 60, 2, 2, .5f); Star(g, Light, Vector3.Up * 1.2f, 10); m.Shake(.9f); Scatter(m, m.P(0, 0, 8.6f), 7, 8); });
        });
        // ── The hero puts both hands into their own shadow, and it has more hands than two.
        yield return new("Priest", "Hands from below", 5.4f, "ReadySpellOmni", "18849 -2.2 7.4,18849 0 8.4,18849 2.2 7.6,18849 .6 10.6", $"""
            0.0 s  {Mage_}
            0.60 s H 0 -.31 .02 r .12 0 -.30 l -.12 0 .18 t 48 0 0 B 38 0 0 R .16 .10 .36 L -.16 .10 .36 N -10 0 0 W .4 .4 .8
            1.70 s B 42 0 0 N -20 0 0
            2.10 s R .26 .56 .30 L -.26 .56 .30 B 10 0 0 N -8 0 0 E .8 .2 0 F -.8 .2 0
            2.90 s R .24 .60 .28 L -.24 .60 .28
            3.15 i R .14 .06 .34 L -.14 .06 .34 B 46 0 0 N -6 0 0
            4.0 s  B 42 0 0
            4.8 s  {Mage_}
            """, """
            0.0 40 7 5.6 1.3 .6 46
            0.8 58 4 5.4 1.0 .8 48
            1.6 40 12 10.0 1.4 4.4 54
            2.4 30 8 10.5 1.8 5.4 56
            3.3 32 10 10.5 1.4 5.8 54
            5.4 36 14 12.0 1.2 6.2 50
            """, m =>
        {
            m.Bare(); int many = m.By is null ? m.Foes.Count : 1; Vector3 Under(int f) => m.By is null ? m.Foes[f].Home : m.P(0, 0, 8.4f);
            m.On(.6f, () => { m.Sound("spell/Shadow Word: Pain/cast", 4); m.Say("attack", -4); m.Shake(.25f); Pit(m.P(0, 0, .8f), m.Yaw, .55f, Shade, 2.3f, 1.4f); for (int i = 0; i < 3; i++) Lash(Shade, m.P((i - 1) * .30f, 0, .85f), m.Ahead * .5f + m.Right * (i - 1) * .4f, .9f + .2f * i, .09f, 1.3f, i * 2, 1, 1, .2f); });
            // Something runs along below the floor and throws the slabs up on its way.
            for (int i = 0; i < 9; i++) { int k = i; m.On(.72f + .072f * k, () => { var at = m.P(.30f * MathF.Sin(k * 2.4f), 0, 1.5f + .72f * k); Heave(at, m.Yaw, .42f + .03f * k, 1.5f); Lash(Shade, at, m.Ahead * .8f, .75f + .10f * k, .10f + .006f * k, .62f, k * 1.7f, 1, 1, .12f); m.Shake(.10f); if (k % 3 == 0) m.Sound("spell/Shadow Nova/pre", 1); }); }
            for (int i = 0; i < many; i++)
            {
                int f = i; var foe = m.Foes[f]; m.On(1.38f, () => { Pit(Under(f), m.Yaw, 1.45f, Wraith, 3.5f); FxLights.Add(Under(f) + Vector3.Up * .8f, Wraith.Mid, 4, 7, .8f); Ripple(Under(f) + Vector3.Up * .4f, 3, .05f, .5f); m.Shake(.45f); m.Sound("spell/Shadow Nova/hit", 1); });
                for (int j = 0; j < 5; j++) { int q = j; float born = 1.42f + .025f * q; m.On(born, () => { float a = q * Mathf.Tau / 5 + .5f; var root = Under(f) + new Vector3(MathF.Sin(a), 0, MathF.Cos(a)) * .95f; float tall = foe.Tall / 2.1f; float[] low = [.20f, .62f, .95f, 1.22f, .42f], high = [.58f, .98f, .72f, 1.52f, .20f], turns = [1.3f, -1.4f, 1.3f, -1.1f, -1.2f]; Snare(Shade, root, () => foe.At, low[q] * tall, high[q] * tall, turns[q], (q == 3 ? .26f : .36f) * tall, .19f, 3.56f - born, 1.74f - born, q * 1.3f, 1.05f, .20f, .12f); }); }
                m.On(1.74f, () => { m.Sound("spell/Mind Flay/cast", 0); m.Shake(.3f); foe.Hit(); foe.Pose("B -14 24 0 N -26 0 0 R .22 1.02 .16 L -.24 .96 .10 r .06 0 .04 l -.06 0 -.04", 2.2f); Mist(Free(foe.Chest), new(.10f, .03f, .16f, .6f), default, Vector3.Up, 180, 14, 3.4f, 1.1f, .7f); });
            }
            if (m.By is null) m.While(1.8f, 3.1f, k => { foreach (var f in m.Foes) f.Hold.GlobalPosition = f.Home + new Vector3(MathF.Sin(m.Clock * 21 + f.Home.X) * .05f, -.35f * k, MathF.Sin(m.Clock * 17 + f.Home.Z) * .05f); }); foreach (float t in new[] { 2.1f, 2.6f }) m.On(t, () => { m.Sound("spell/Fear/hit", 2); m.Shake(.18f); for (int f = 0; f < many; f++) FxLights.Add(m.Foes[f].Chest, Wraith.Mid, 3, 5, .3f); });
            m.On(3.08f, () => { m.Say("strong", 4); m.Sound("spell/Shadow Word: Death/cast", 5); }); m.On(3.15f, () => { m.Slowly(.18f, .25f); m.Shake(.9f); foreach (var f in m.Foes) { var a = f.At; f.Led(.42f, t => a + Vector3.Down * 3.2f * t * t); } });
            // The ground spits out what it swallowed.
            m.On(3.56f, () =>
            {
                m.Sound("spell/Shadow Nova/hit", 5); m.Sound("spell/Mind Blast/hit", 4); m.Slowly(.26f, .16f); m.Shake(1.1f);
                for (int f = 0; f < many; f++) { var at = Under(f); if (m.By is null) m.Foes[f].Hold.Visible = false; var g = Node(at, m.Yaw); Post(g, Wraith, .8f, 9, 0, .5f, 1.3f); Floor(g, 0, Wraith, 3.6f, 0, .6f, 1.4f); Dome(g, Shade, 2.2f, 0, .45f, 1.2f, from: .1f); Streaks(g, Wraith, Vector3.Up * .2f, Vector3.Up, 24, 24, 18, 1, .6f, 8); for (int i = 0; i < 7; i++) { float a = i * Mathf.Tau / 7 + .2f; var way = new Vector3(MathF.Sin(a), 0, MathF.Cos(a)); Lash(Shade, at + way * 1.0f, way * (1.3f + .5f * (i % 2)), 3.0f + .9f * (i % 3), .24f, 1.15f, i * 1.4f, 1.1f, .8f, .13f); if (i % 2 == 0) Heave(at + way * 1.9f, m.Yaw + a, .6f, 1.3f); } }
                Ripple(m.P(0, 1, 8.4f), 7, .09f, .6f);
            });
        });
        // ── Ten threads, and three puppets that fight each other.
        yield return new("Priest", "The puppeteer", 6.0f, "ReadySpellOmni", "18849 0 6.6", $"""
            0.0 s  {Mage_}
            0.50 s R .24 .74 .36 L -.24 .74 .36 W .3 1 .2 B 6 0 0
            0.90 s R .28 .98 .28 L -.28 .98 .28 B -6 0 0 N 6 0 0
            1.60 s R .24 1.02 .28 L -.32 .90 .30 B -4 0 6
            2.00 s R .36 .90 .30 L -.20 1.04 .26 B -4 0 -6
            2.40 s R .44 .94 .24 L -.44 .94 .24 B 0 0 0
            2.62 i R .06 .88 .38 L -.06 .88 .38 B 8 0 0
            3.00 s R .42 .92 .24 L -.42 .92 .24 B -2 0 0
            3.22 i R .06 .88 .38 L -.06 .88 .38 B 8 0 0
            3.65 s R .28 1.16 .16 L -.28 1.16 .16 B -14 0 0 N -14 0 0 H 0 .01 0 t 20 20 0
            4.10 s R .28 1.18 .12 L -.28 1.18 .12 B -16 0 0
            4.30 q R .40 .60 .30 L -.40 .60 .30 B 14 0 0 N 0 0 0 H 0 -.08 0 t 0 0 0
            5.2 s  {Mage_}
            """, """
            0.0 160 6 5.4 1.4 .4 46
            0.9 176 1 6.4 1.8 .6 50
            1.7 58 7 8.4 1.9 4.4 54
            3.0 48 6 8.0 1.9 4.8 54
            4.1 40 1 9.6 3.0 4.4 60
            4.6 30 8 11.0 2.0 4.8 56
            6.0 32 10 11.0 1.7 5.2 50
            """, m =>
        {
            m.Bare(); var foe = m.Foes[0]; var claws = new Claw[2]; var over = Vector3.Zero; float then = 0, ground = 0; m.On(.5f, () => { m.Sound("spell/Mind Flay/pre", 3); foreach (var at in new[] { m.Hand, m.Off }) { Star(Free(at), Wraith, default, 1.1f); Mist(Free(at), new(.12f, .03f, .20f, .6f), default, Vector3.Up, 120, 8, 1.6f, .6f, .7f); } });
            var last = new Vector3[5]; Vector3 Part(int j) { if (!GodotObject.IsInstanceValid(foe.Hold) || !foe.Hold.IsInsideTree()) return last[j]; var b = foe.Hold.GlobalTransform; float t = foe.Tall; var o = j switch { 0 => new Vector3(0, .92f, 0), 1 => new(-.30f, .66f, .1f), 2 => new(.30f, .66f, .1f), 3 => new(-.12f, .30f, .12f), _ => new(.12f, .30f, .12f) }; /* Hands, knees and head as the client has marked them on every body. */ return last[j] = (foe.Real?.Rig ?? foe.Body).Socket(j switch { 0 => 18, 3 => 7, 4 => 8, _ => j }) is { } s && s.IsInsideTree() ? s.GlobalPosition : b * (o * t); }
            // Two hands of shadow, far larger than anybody, reach down from both sides and do what the Priest's own hands do.
            m.On(.72f, () => { over = foe.At; ground = m.At.Y; then = m.Clock; for (int h = 0; h < 2; h++) claws[h] = new(Shade, 4.7f, h == 0 ? 1 : -1, 1.32f); m.Sound("spell/Shadow Nova/pre", 3); });
            m.While(.72f, 5.45f, _ =>
            {
                float c = m.Clock, dt = Math.Max(0, c - then); then = c; over = over.Lerp(foe.At, c < 1.36f ? 1 : 1 - MathF.Exp(-dt * 13)); float come = Ease((c - .74f) / .5f), dance = Ease((c - 1.40f) / .2f) * Ease((3.50f - c) / .15f), slam = In((c - 4.32f) / .22f), open = Ease((c - 4.20f) / .08f) * (1 - Ease((c - 4.32f) / .10f)), shut = Ease((c - 4.34f) / .12f), high = Math.Max(ground + 3.55f, over.Y + 2.75f);
                for (int h = 0; h < 2; h++)
                {
                    if (claws[h] is not { } claw) continue; float g = h == 0 ? -1 : 1, bob = MathF.Sin(c * 9 + h * Mathf.Pi) * .42f * dance; var wrist = new Vector3(over.X, high + 1.25f + (1 - come) * 1.6f + bob, over.Z) + m.Ahead * g * (1.72f + .15f * bob); var fingers = (m.Ahead * -g * .74f + Vector3.Down * (.67f - bob * .35f)).Normalized();
                    if (slam > 0 || shut > 0) { var to = new Vector3(foe.At.X, Math.Max(ground + .25f, foe.At.Y) + 1.25f, foe.At.Z) + m.Ahead * g * .62f; wrist = wrist.Lerp(to, slam); fingers = fingers.Lerp((Vector3.Down + m.Ahead * -g * .12f).Normalized(), Math.Max(slam, shut * .4f)).Normalized(); }
                    var back = (m.Ahead * g * .45f + Vector3.Up).Normalized(); back = (back - fingers * back.Dot(fingers)).Normalized(); claw.Grip = new(new Basis(back.Cross(fingers), back, fingers), wrist); claw.Gone = Math.Max(1 - come, Ease((c - 4.78f) / .6f)); if (m.Nth(3) && claw.Gone < .4f) { var far_ = Free(claw.Root); Mist(far_, new(.07f, .02f, .13f, .85f), default, -fingers, 120, 6, 1.3f, 1.7f, .75f); Mist(far_, new(.34f, .12f, .55f, .35f), default, -fingers, 160, 3, 2.2f, 1.1f, .6f); }
                    for (int f = 0; f < 5; f++) claw.Curl[f] = Mathf.Lerp((f == 4 ? .30f : .24f) + dance * .26f * MathF.Sin(c * 11 + f * 1.5f + h * 2), .02f, open) * (1 - shut) + shut * (f == 4 ? .8f : 1.02f);
                }
            });
            (int Hand, int Finger, int Part)[] ties = [(0, 0, 1), (0, 1, 0), (0, 3, 3), (1, 0, 2), (1, 1, 0), (1, 3, 4)]; for (int i = 0; i < ties.Length; i++) { int k = i; var (h, f, j) = ties[k]; float born = 1.10f + .02f * k; m.On(born, () => String(Violet, 4.30f - born, .013f, (s, t) => { var a = claws[h].Tip(f); var b = Part(j); float c = born + s, shake = MathF.Exp(-MathF.Max(0, (c - 1.36f) % .7f) * 6) * (c > 1.36f ? .05f : 0); return a.Lerp(b, t) + m.Ahead * MathF.Sin(t * Mathf.Pi * 3) * MathF.Sin(c * 60 + k) * shake; }, 1.15f, .22f, .16f)); }
            m.On(1.34f, () => { m.Sound("spell/Mind Flay/cast", 3); m.Say("attack", -5); foreach (int j in new[] { 0, 1, 2 }) { int q = j; String(Violet, 2.95f, .024f, (s, t) => { float a = t * Mathf.Tau * 1.02f, r = q == 0 ? .21f : .13f; return Part(q) + new Vector3(MathF.Sin(a) * r, q == 0 ? -.30f : 0, MathF.Cos(a) * r); }, 1.7f, .10f, .08f); Star(Free(Part(q)), Violet, default, .8f); } });
            string[] dance_ = ["R .30 1.06 .10 L -.34 .50 .20 r .16 .24 .12 l -.08 0 0 B 0 20 8 N 0 0 14 H 0 0 0", "L -.30 1.06 .10 R .34 .50 .20 l -.16 .24 .12 r .08 0 0 B 0 -20 -8 N 0 0 -14 H 0 0 0"]; m.On(1.35f, () => { var a = foe.Home; foe.Led(1.1f, t => a + Vector3.Up * (.35f * MathF.Abs(MathF.Sin(t * 9)))); foe.Pose(dance_[0], .5f); }); m.On(1.80f, () => foe.Pose(dance_[1], .48f)); m.On(2.24f, () => foe.Pose(dance_[0], .3f));
            for (int i = 0; i < 2; i++) { float t = i == 0 ? 2.50f : 3.10f, side = i == 0 ? -1 : 1; m.On(t, () => { var a = foe.At; foe.Pose("R .02 .84 .50 L -.30 .60 -.10 B 20 -20 0 H 0 -.06 .08 l -.12 0 .3 r .12 .1 -.3", .45f); foe.Led(.3f, q => a.Lerp(m.P(side * 1.7f, .2f, 6.9f), Out(q))); m.Sound("swing/2", 3); }); m.On(t + .14f, () => { Bang(m, m.Clock, Violet, () => foe.Chest, .8f, .35f); m.Sound("crit/0/flesh", 6); m.Sound("spell/Pummel/hit", 4); foe.Body.Flash(.8f); }); }
            m.On(3.48f, () => { m.Sound("spell/Mind Flay/pre", 5); foe.Pose("R .34 1.08 0 L -.34 1.08 0 r .08 .04 .06 l -.08 .02 -.04 B -10 0 0 N 30 0 0 t 60 60 0", .85f); var a = foe.At; foe.Led(.8f, q => a.Lerp(m.P(0, 4.8f, 7.2f), Ease(q))); });
            // The strings are let go, the hands close, and both fists come down after whoever falls.
            m.On(4.28f, () => { m.Sound("swing/1", 6); m.Sound("spell/Shadow Word: Death/hit", 4); m.Say("strong", 2); m.Slowly(.16f, .2f); foe.Free(); var a = foe.At; foe.Led(.24f, q => a.Lerp(a with { Y = m.At.Y }, q * q)); });
            m.On(4.54f, () => { m.Sound("spell/Thunder Clap/cast", 5); m.Slowly(.18f, .2f); foe.Fall(); Crash(m, m.P(0, 0, 7.2f), Wraith, 3.6f, new(.34f, .27f, .24f), 1.1f, false); });
        });
        // ── The sun in one hand, the night in the other.
        yield return new("Priest", "The eclipse", 5.6f, "ReadySpellOmni", "18849 0 9,18849 -1.3 10.6,18849 1.3 10.8,18832 0 13.4 .8", $"""
            0.0 s  {Mage_}
            0.55 s R .44 .72 .12 L -.44 .72 .12 B -4 0 0 W .4 1 0
            1.05 s R .46 .82 .06 L -.46 .82 .06 B -8 0 0 N 0 0 0
            1.70 s R .30 1.10 .06 L -.30 1.10 .06 B -14 0 0 N -26 0 0 t 18 18 0
            2.05 i R .08 1.12 .08 L -.08 1.12 .08 B -10 0 0
            2.60 s R .22 .56 -.14 L .10 .54 -.16 T 0 34 0 B -4 34 0 N 0 -56 0 H .02 -.18 -.06 t 0 0 0 r .14 0 -.22 l -.13 0 .18
            3.05 s R .24 .54 -.18 L .12 .52 -.20 H .02 -.21 -.08
            3.22 i R .06 .72 .48 L -.06 .72 .48 T 4 0 0 B 14 0 0 N -2 0 0 H 0 -.15 .10 l -.13 0 .34 r .14 0 -.26
            4.35 l R .06 .73 .47 L -.06 .73 .47 B 12 0 0
            5.0 s  {Mage_}
            """, """
            0.0 160 6 5.2 1.4 .2 46
            1.0 176 3 5.4 1.6 .0 48
            1.9 172 -7 7.0 2.4 .0 52
            2.7 88 4 5.6 1.4 .6 48
            3.1 80 4 5.6 1.4 1.0 48
            3.5 60 6 13.0 2.0 6.4 56
            4.4 54 8 14.0 1.9 7.4 54
            5.6 48 11 13.0 1.7 7.6 50
            """, m =>
        {
            m.Bare(); Vector3 Both(float c) => c < 2.0f ? default : m.Hand.Lerp(m.Off, .5f) + (c < 2.3f ? Vector3.Up * .5f * (1 - Ease((c - 2.0f) / .4f)) : default); Vector3 Sun(float c) => c < 1.7f ? m.Hand + Vector3.Up * .32f : (m.Hand + Vector3.Up * .32f).Lerp(m.Hand.Lerp(m.Off, .5f) + Vector3.Up * .5f, Ease((c - 1.7f) / .35f)); Vector3 Moon(float c) => c < 1.7f ? m.Off + Vector3.Up * .32f : (m.Off + Vector3.Up * .32f).Lerp(m.Hand.Lerp(m.Off, .5f) + Vector3.Up * .5f, Ease((c - 1.7f) / .35f)); Ball(m, Light, .6f, 1.46f, .34f, s => Sun(s + .6f), s => .3f + .7f * Ease(s / .6f), 1, false); Ball(m, Violet, .6f, 1.46f, .34f, s => Moon(s + .6f), s => .3f + .7f * Ease(s / .6f), -1, false, true); m.On(.6f, () => { m.Sound("spell/Holy Light/pre", 3); m.Sound("spell/Shadow Bolt/pre", 3); });
            m.On(2.05f, () => { m.Sound("spell/Holy Shock/hit", 5); m.Sound("spell/Shadow Nova/cast", 3); var n = Node(Both(2.05f), m.Yaw); Star(n, Light, default, 9); Dome(n, Violet, 2.4f, 0, .4f, 1.4f, from: .1f); Ripple(Both(2.05f), 6, .10f, .6f); m.Shake(.6f); for (int i = 0; i < 3; i++) Cut(n, i == 1 ? Violet : Light, 1.4f + i * .7f, 358, 0, .06f * i, .5f, 1.5f, 0, .88f, false, 90); }); Ball(m, Light, 2.05f, 1.2f, .42f, s => Both(s + 2.05f), s => .7f + .35f * s + .05f * MathF.Sin(s * 40), 3, false, true); Hurried(m, 2.3f, 3.15f, () => Both(m.Clock), Light); m.While(2.2f, 3.2f, k => m.Shake(.10f + .22f * k)); m.On(2.5f, () => m.Say("attack", -2)); m.On(3.16f, () => { m.Say("strong", 6); m.Sound("spell/Holy Wrath/cast", 5); m.Sound("spell/Shadow Bolt/cast", 5); });
            Vector3 Mouth() => m.Hand.Lerp(m.Off, .5f) + m.Ahead * .35f; Ray(m, Light, 3.22f, 1.15f, 2.0f, Mouth, () => m.P(0, 1.3f, 30), 1.6f); Ray(m, Violet, 3.24f, 1.12f, 3.0f, Mouth, () => m.P(0, 1.3f, 30), .9f); for (int i = 0; i < 2; i++) { int k = i; Rope(m, k == 0 ? Light : Wraith, 3.24f, 1.12f, .16f, (s, t) => { var a = Mouth(); float far = 26 * Math.Min(1, s / .12f) * t, w = t * 26 - s * 30 + k * Mathf.Pi, r = 1.1f * Math.Min(1, t * 6); return a + m.Ahead * far + m.Right * MathF.Sin(w) * r + Vector3.Up * MathF.Cos(w) * r; }, 90, 2.4f, thin: false); } m.On(3.22f, () => { m.Slowly(.16f, .2f); var n = Node(Mouth(), m.Yaw); Star(n, Light, default, 9); Ripple(Mouth(), 6, .10f, .5f); Floor(Flat(m, 0, 0, 0), 0, Light, 5, 0, .6f, 1.5f); Mist(Flat(m, 0, 0, 0), new(.6f, .5f, .46f, .5f), Vector3.Up * .1f, Vector3.Right, 180, 40, 10, 2.2f, .9f, ring: 1); m.Shake(1); });
            m.While(3.25f, 4.35f, k => { m.Shake(.40f); if (!m.Nth(3)) return; var n = Node(m.P(0, 1.3f, 3 + 16 * GD.Randf()), m.Yaw); Streaks(n, GD.Randf() < .5f ? Light : Wraith, default, Vector3.Forward, 16, 5, 30, 1.4f, .4f, 0); Floor(Flat(m, 0, 0, 2 + 16 * GD.Randf()), 3, Light, 1.8f, 0, 1.8f, 1.6f); FxLights.Add(m.P(0, 2, 4 + 9 * k), Light.Mid, 4.5f, 16, .14f); }); for (int i = 0; i < 4; i++) { int k = i; m.On(3.34f + .05f * i, () => { var f = m.Foes[k]; var a = f.At; f.Hit(); f.Pose("B -20 0 0 N -10 0 0 R .30 .90 .30 L -.30 .90 .30 H 0 -.10 -.10 l -.12 0 .3 r .14 0 .24", .9f); f.Led(.85f, t => a + m.Ahead * 3.5f * t * t); }); m.On(4.22f + .05f * i, () => { Bang(m, m.Clock, k % 2 == 0 ? Light : Wraith, () => m.Foes[k].Chest, 1.6f, .4f); m.Sound("spell/Holy Shock/hit", 3); m.Foes[k].Fling(m.D(new((k - 1.5f) * 2.4f, 8, 12)), new(-7, 1, k - 1.5f)); }); }
        });
        // ── The hero takes the halo off and throws it.
        yield return new("Priest", "The halo", 4.8f, "ReadySpellDirected", "18849 -3.4 8.6,18849 -.4 12,18849 3.2 9.4,18849 1.2 7", $"""
            0.0 s  {Mage_}
            0.55 s R .16 .74 .30 L -.16 .74 .30 B 8 0 0 N 18 0 0 E .9 0 0 F -.9 0 0
            1.00 s R .20 .76 .28 L -.20 .76 .28 N 0 0 0 B -2 0 0
            1.35 s R .10 1.14 .04 L -.30 .70 .16 N -20 0 0 B -8 0 0 E .7 .2 -.2
            1.70 s R .36 .88 -.28 L -.14 .76 .36 T 0 38 0 B 0 38 0 N 0 -62 0 H .03 -.14 -.05 r .14 0 -.16 l -.13 0 .16
            1.95 i R -.14 .78 .42 T 0 -20 0 B 10 -28 0 N 0 32 0 H 0 -.10 .10 l -.12 0 .32 L -.34 .56 -.12
            2.45 s R -.10 .70 .36
            2.95 s R .18 1.10 .22 T 0 0 0 B -6 0 0 N -14 0 0 H 0 0 0 l -.11 0 .10
            3.15 o R .20 1.08 .06 B -14 10 0 H 0 -.06 -.06
            3.60 s R .08 1.12 .04 B -2 0 0 N 0 0 0 H 0 0 0
            4.3 s  {Mage_}
            """, """
            0.0 164 5 5.0 1.5 .2 46
            1.0 172 2 4.8 1.7 .2 46
            1.7 140 4 5.6 1.6 .6 48
            2.1 44 8 10.5 2.0 5.0 58
            2.9 24 8 10.0 2.0 4.4 56
            3.5 170 4 6.6 1.8 .4 48
            4.8 172 4 5.6 1.7 .2 46
            """, m =>
        {
            m.Bare(); m.On(.6f, () => { m.Sound("spell/Heal/cast", 3); m.Sound("spell/Blessing of Might/cast", 0); }); (Node3D, Action<float>?)? Halo_() { var hold = new Node3D(); foreach (var (r, thick, p) in new[] { (.46f, .035f, Light), (.38f, .016f, Petal) }) hold.AddChild(new MeshInstance3D { Mesh = new TorusMesh { InnerRadius = r - thick, OuterRadius = r + thick, Rings = 48, RingSegments = 8 }, MaterialOverride = VfxBuild.SolidMaterial(0, p.Mid, p.Hot, 2.8f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }); for (int i = 0; i < 12; i++) { float a = i * Mathf.Tau / 12; hold.AddChild(new MeshInstance3D { Mesh = VfxBuild.Cone, MaterialOverride = VfxBuild.SolidMaterial(0, Light.Mid, Light.Hot, 2.6f), Position = new(MathF.Sin(a) * .56f, 0, MathF.Cos(a) * .56f), Basis = new Basis(new Vector3(MathF.Cos(a), 0, -MathF.Sin(a)), Mathf.Pi / 2) * Basis.FromScale(new(.03f, i % 2 == 0 ? .20f : .12f, .03f)), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }); } return (hold, null); }
            Vector3 Over() => m.On_(0, m.Me.Tall * 1.09f, -.02f); Transform3D Worn(float c) { float take = Ease((c - 1.12f) / .24f); var at = Over().Lerp(m.Hand, take); return new(m.Turned * new Basis(Vector3.Right, .18f) * new Basis(Vector3.Up, c * 1.4f) * Basis.FromScale(Vector3.One * (1 + .5f * take)), at); } Lead(m, .62f, 1.32f, Halo_, s => { var t = Worn(s + .62f); return new(t.Basis * Basis.FromScale(Vector3.One * Out(s / .4f)), t.Origin); }); m.While(.65f, 1.9f, k => { if (m.Nth(3)) { Motes(Free(Worn(m.Clock).Origin), Light, .4f, 3, .8f, .8f, .09f, 4, 0, 0); FxLights.Add(Worn(m.Clock).Origin, Light.Mid, 2, 6, .14f); } }); m.On(.62f, () => { var n = Node(Over(), m.Yaw); Star(n, Light, default, 3); Post(Flat(m, 0, 0, 0), Light, .5f, 9, 0, .7f, 1); });
            Vector3 let = default; m.On(1.90f, () => { let = m.Hand; m.Say("strong", 2); m.Sound("swing/2", 5); m.Sound("spell/Avenger's Shield/cast", 3); Star(Free(let), Light, default, 4); m.Shake(.25f); }); int[] order = [3, 2, 1, 0]; float[] legs = [.24f, .20f, .24f, .24f, .34f]; Vector3 Fly(float s) { int i = 0; while (i < 4 && s > legs[i]) { s -= legs[i]; i++; } var a = i == 0 ? let : m.Foes[order[i - 1]].Home + Vector3.Up * 1.3f; var b = i == 4 ? m.Hand : m.Foes[order[i]].Home + Vector3.Up * 1.3f; float k = Math.Clamp(s / legs[i], 0, 1); return a.Lerp(b, k) + (b - a).Cross(Vector3.Up).Normalized() * MathF.Sin(k * Mathf.Pi) * (i == 4 ? .8f : .6f); } float sum = legs.Sum(); Lead(m, 1.90f, sum, Halo_, s => Put(Fly(s), new Basis(m.Right, .2f) * new Basis(Vector3.Up, s * 30), 2.3f), Light, 1.3f); m.While(1.9f, 1.9f + sum, k => { if (!m.Nth(1)) return; var at = Fly(m.Clock - 1.9f); var n = Node(at, m.Yaw); if (m.Nth(2)) Cut(n, Light, 1.5f, 358, 8, 0, .16f, 1.1f, 0, .7f); FxLights.Add(at, Light.Mid, 3.4f, 10, .1f); });
            float when = 1.9f; for (int i = 0; i < 4; i++) { when += legs[i]; int k = order[i], q = i; Bang(m, when, Light, () => m.Foes[k].Chest, 1.1f, .4f); m.On(when, () => { m.Sound("spell/Avenger's Shield/hit", 4); m.Sound("spell/Smite/hit", 3); Sign(Free(m.Foes[k].Chest), 1, Light, default, 2.4f, 0, .5f); m.Foes[k].Fling(m.D(new((k - 1.5f) * 2.4f, 7, 7)), new(4, 8, 0)); if (q == 3) m.Slowly(.12f, .25f); }); }
            m.On(1.9f + sum, () => { m.Sound("spell/Heal/hit", 4); Star(Free(m.Hand), Light, default, 3.4f); }); Lead(m, 1.9f + sum, 1.62f, Halo_, s => { float c = s; float on = Ease((c - .30f) / .30f); return new(m.Turned * new Basis(Vector3.Right, .18f) * new Basis(Vector3.Up, c * 3) * Basis.FromScale(Vector3.One * (1.5f - .5f * on)), m.Hand.Lerp(Over(), on)); });
        });
        // ── A hymn. With every line another pillar of light steps towards them.
        yield return new("Priest", "The choir", 6.0f, "ReadySpellOmni", "18849 0 9.4,18849 -2.4 10.4,18849 2.4 10.4,18849 0 12", $"""
            0.0 s  {Mage_}
            0.60 s R .16 .66 .32 L -.16 .66 .32 B 4 0 0 N 6 0 0 E .9 -.2 0 F -.9 -.2 0
            1.20 s R .34 .86 .20 L -.34 .86 .20 B -10 0 0 N -20 0 0
            1.75 s R .24 .66 .32 L -.24 .66 .32 B 0 0 0 N -8 0 0
            2.10 s R .38 .92 .16 L -.38 .92 .16 B -12 0 0 N -22 0 0
            2.55 s R .24 .68 .32 L -.24 .68 .32 B 0 0 0 N -8 0 0
            2.90 s R .42 1.00 .10 L -.42 1.00 .10 B -14 0 0 N -24 0 0 H 0 .01 0 t 14 14 0
            3.35 s R .26 .72 .30 L -.26 .72 .30 B 0 0 0 N -8 0 0
            3.85 s R .34 1.14 .02 L -.34 1.14 .02 B -20 0 0 N -30 0 0 t 26 26 0
            4.30 s R .32 1.16 -.02 L -.32 1.16 -.02 B -22 0 0
            4.55 i R .22 .58 .44 L -.22 .58 .44 B 20 0 0 N -4 0 0 H 0 -.10 .04 t 0 0 0
            5.5 s  {Mage_}
            """, """
            0.0 164 6 5.4 1.5 .2 48
            1.2 170 -4 9.0 3.4 -.6 56
            2.4 178 -5 10.5 3.8 -.2 58
            3.0 26 8 12.0 3.0 3.2 58
            4.3 22 0 14.0 4.4 4.0 60
            4.8 26 7 14.0 3.0 6.0 58
            6.0 30 11 13.5 2.0 7.0 50
            """, m =>
        {
            m.Bare(); (float T, float X, float Z, VfxPalette P)[] sing = [(1.0f, 0, -1.8f, Light), (1.85f, -2.5f, -1.0f, Petal), (2.65f, 2.5f, -1.0f, Silver)]; foreach (var a in sing) { var x = a; Phantom(m, x.P, x.T - .1f, 4.75f - x.T, 5233, ["Fly", "Stand"], x.X == 0 ? 3.8f : 3.2f, s => (x.X, Mathf.Lerp(8, 2.5f, Out(s / .7f)) + .16f * MathF.Sin(s * 3 + x.X), x.Z, 0), 1.4f, speed: .8f, solid: .5f); m.On(x.T, () => { m.Sound("spell/Heal/cast", 4); Feathers(Flat(m, x.X, 0, x.Z), x.P, 1.4f, 20, 4); Post(Flat(m, x.X, 0, x.Z), x.P, .7f, 11, 0, 1, 1); }); }
            (float T, float Z)[] steps = [(1.20f, 1.8f), (2.10f, 4.0f), (2.90f, 6.4f)]; int nr = 0; foreach (var a in steps) { var x = a; int k = nr++; m.On(x.T, () => { m.Sound(k == 0 ? "spell/Holy Light/cast" : k == 1 ? "spell/Flash of Light/cast" : "spell/Holy Nova/cast", 4); m.Say("cheer", -9); m.Shake(.25f); for (int i = -1; i <= 1; i++) { var g = Flat(m, i * (1.6f + .5f * k), 0, x.Z); Post(g, i == 0 ? Light : Petal, .8f, 13, .05f * Math.Abs(i), 1.0f, 1.3f); Floor(g, 0, Light, 2.2f, .05f * Math.Abs(i), .7f, 1.3f); Lay(g, 1, i == 0 ? Light : Petal, 1.5f, 0, 1.6f, 1.2f); Motes(g, Light, .8f, 20, 1.6f, 4); } for (int i = 0; i < 3; i++) Cut(Node(m.P(0, 2.4f, 0), m.Yaw), Light, 1.6f + 1.2f * i, 358, 0, .08f * i, .7f, .9f, 0, .92f, false, 90); }); }
            m.On(2.95f, () => { foreach (var f in m.Foes) f.Pose("N -30 0 0 B -10 0 0 R .26 .92 .34 L -.20 .60 .20 H 0 -.06 -.04", 1.6f); }); m.On(3.85f, () => { m.Sound("spell/Holy Wrath/pre", 4); m.Sound("spell/Holy Light/pre", 4); Heaven(Flat(m, 0, 0, 10.4f), Gold, 11.5f, 5.0f, 1.9f); Floor(Flat(m, 0, 0, 10.4f), 1, Light, 5, 0, 1.0f, 1.3f); }); m.On(4.45f, () => m.Say("strong", 3)); m.On(4.58f, () => { m.Sound("spell/Holy Wrath/cast", 5); m.Sound("spell/Holy Nova/hit", 5); m.Slowly(.36f, .16f); var g = Flat(m, 0, 0, 10.4f); Post(g, Light, 4.2f, 15, 0, 1.2f, 1.6f); Post(g, Petal, 2.4f, 15, .04f, 1.1f, 1.4f); Post(g, Light, 1, 15, .06f, 1.0f, 2.2f); Dome(g, Light, 6, 0, .7f, 1.3f, from: .1f); Lay(g, 1, Light, 6, 0, 1.5f, 1.4f); Floor(g, 0, Light, 8, 0, .8f, 1.6f); Feathers(g, Light, 4, 70, 6, 2.4f, .5f); Star(g, Light, Vector3.Up * 1.6f, 14); Ripple(m.P(0, 1.5f, 10), 9, .10f, .7f); Light_(m.P(0, 3, 9), Light, 7, 26, 1); m.Shake(1.1f); Scatter(m, m.P(0, 0, 10.4f), 5, 12); });
        });
        // ── The hero draws two fingers across their eyes, and the sky opens its own.
        yield return new("Priest", "The eye of the void", 5.6f, "ReadySpellOmni", "18849 -2.6 9,18849 0 10.2,18849 2.6 9.2,18849 -1 12.2,18849 1.4 12.4", $"""
            0.0 s  {Mage_}
            0.55 s R -.10 .92 .16 L -.22 .54 .14 N 14 0 0 B 6 0 0 E .7 -.2 .5
            0.85 s R -.09 .93 .17
            1.20 s R .16 .93 .15 N 8 0 0
            1.50 s R .40 .90 .16 N -10 0 0 B -6 0 0
            2.10 s R .30 1.10 .16 L -.40 .60 .06 N -22 0 0 B -10 0 0
            2.65 s R .24 1.14 .10 B -14 0 0
            2.90 i R .10 .76 .48 B 12 -8 0 N -8 0 0 H 0 -.08 .06 l -.12 0 .26
            3.4 l  R -.10 .76 .47 B 12 -20 0
            4.2 l  R .22 .76 .46 B 12 12 0
            4.9 s  {Mage_}
            """, """
            0.0 166 4 4.6 1.6 .2 46
            0.9 176 1 3.2 1.75 .2 42
            1.4 178 0 3.6 1.8 .1 44
            2.0 20 -12 12.0 5.4 1.6 64
            2.7 20 -8 14.0 5.4 2.4 64
            3.2 30 0 16.5 4.6 4.6 64
            4.3 26 2 16.5 4.2 5.4 62
            5.6 30 10 13.5 2.0 7.0 50
            """, m =>
        {
            m.Bare(); m.On(.8f, () => m.Sound("spell/Mind Blast/pre", 3)); m.While(.85f, 1.2f, k => { if (!m.Nth(1)) return; var n = Free(m.Hand + m.Ahead * .05f); Streaks(n, Wraith, default, Vector3.Right, 180, 3, 1.4f, .22f, .3f, 0); FxLights.Add(m.Hand, Wraith.Mid, 2, 3, .15f); }); m.While(1.15f, 5.0f, k => { if (!m.Nth(3)) return; foreach (float x in new[] { -.075f, .075f }) { var n = Free(m.On_(x, m.Me.Tall * .925f, .13f)); VfxBuild.Glow(n, Wraith, default, .10f, 0, .14f, 2); } });
            Vector3 Sky() => m.P(0, 8.2f, 2.0f); m.On(1.7f, () => { m.Sound("spell/Shadowform/cast", 5); m.Sound("spell/Psychic Scream/cast", 3); m.Say("attack", -3); m.Shake(.5f); var n = Node(Sky(), m.Yaw); Mist(n, new(.07f, .01f, .12f, .95f), default, new Vector3(1, .02f, 0), 180, 60, 11, 4.4f, 3.4f, ring: 3); for (int i = 0; i < 3; i++) Cut(n, i == 1 ? Shade : Wraith, 3.4f + 1.1f * i, 358, 0, .1f * i, 3.2f - .1f * i, 1.1f, 0, .86f, i == 1, 78); Sign(n, 2, Wraith, new(0, 0, -.3f), 6.0f, .1f, 3.2f, .62f); Ripple(Sky(), 9, .10f, .9f); }); m.On(1.9f, () => { foreach (var f in m.Foes) f.Pose("N -36 0 0 B -16 0 0 R .30 .60 .20 L -.30 .60 .20 H 0 -.08 -.06", 1.3f); }); m.On(2.86f, () => { m.Say("strong", 4); m.Sound("spell/Mind Flay/cast", 5); m.Sound("spell/Shadow Bolt/cast", 5); m.Shake(.7f); });
            Vector3 Look_(float c) { float k = Math.Clamp((c - 2.95f) / 1.2f, 0, 1); return k < .42f ? m.P(Mathf.Lerp(0, -3.4f, Ease(k / .42f)), .1f, 9.4f) : m.P(Mathf.Lerp(-3.4f, 3.6f, Ease((k - .42f) / .58f)), .1f, 9.4f + 2.6f * MathF.Sin((k - .42f) / .58f * Mathf.Pi)); } Ray(m, Wraith, 2.92f, 1.35f, 1.5f, () => Sky() + m.Ahead * .6f, () => Look_(m.Clock), 2.0f); Ray(m, Petal, 2.94f, 1.32f, .55f, () => Sky() + m.Ahead * .6f, () => Look_(m.Clock), 1.8f); m.While(2.95f, 4.25f, k => { m.Shake(.30f); if (!m.Nth(1)) return; var at = Look_(m.Clock); var g = Node(at, m.Yaw); if (m.Nth(2)) { Floor(g, 3, Wraith, 1.7f, 0, 2, 2); Fires(g, Shade, Vector3.Up * .1f, .5f, 7, 1.4f, 7, .8f); Shards(g, Wraith, Vector3.Up * .2f, Vector3.Up, 50, 6, 11); Mist(g, new(.10f, .02f, .16f, .7f), Vector3.Up * .2f, Vector3.Up, 60, 3, 5, 1.8f, .9f); } FxLights.Add(at + Vector3.Up, Wraith.Mid, 5, 12, .1f); foreach (var f in m.Foes) if (!f.Flying && !f.Lies && ((f.At - at) with { Y = 0 }).Length() < 1.7f) { Bang(m, m.Clock, Wraith, () => f.Chest, 1.2f, .3f); m.Sound("spell/Mind Blast/hit", 3); f.Fling(((f.At - m.P(0, 0, 8)) with { Y = 0 }).Normalized() * 5 + Vector3.Up * 10, new(4, 3, 2)); } });
            m.On(4.30f, () => { m.Sound("spell/Shadow Nova/hit", 5); m.Slowly(.24f, .18f); foreach (var f in m.Foes) if (!f.Flying && !f.Lies) f.Fling(m.D(new(0, 9, 5)), new(4, 1, 1)); for (int i = 0; i < 7; i++) { var at = Look_(2.95f + .17f * i + .1f); var g = Node(at, m.Yaw); At(g, .03f * i, () => { Post(g, Wraith, .8f, 8, 0, .5f, 1.5f); Dome(g, Shade, 1.9f, 0, .45f, 1.4f, from: .1f); Streaks(g, Wraith, Vector3.Up * .3f, Vector3.Up, 40, 18, 17, 1, .5f); }); } m.Shake(1); });
        });
        // ── The hero burns to the ground. That was the plan.
        yield return new("Priest", "The phoenix", 6.0f, "ReadySpellOmni", "18849 0 3.4,18849 -2.6 2.6,18849 2.6 2.8,18849 -1.7 5.4,18849 1.8 5.4", $"""
            0.0 s  {Mage_}
            0.45 s H 0 -.10 0 B 20 10 0 N 20 0 0 R .10 .60 .24 L -.24 .46 .10
            0.95 s H 0 -.33 0 r .10 0 -.30 l -.12 0 .14 t 48 0 0 B 34 0 0 N 34 0 0 R .22 .16 .30 L -.22 .16 .30
            1.50 s B 52 0 0 N 40 0 0 H 0 -.34 -.02 R .10 .26 .26 L -.10 .26 .26
            2.15 s B 56 0 0 H 0 -.36 -.02
            2.45 o J 0 1.6 0 H 0 0 0 T 0 0 0 B -22 0 0 N -26 0 0 R .50 .98 -.04 L -.50 .98 -.04 r .07 .0 -.08 l -.06 .06 .0 t 50 50 0
            3.40 s J 0 2.3 0 R .50 1.00 -.02 L -.50 1.00 -.02 B -18 0 0
            3.70 s J 0 2.4 0 R .40 1.10 -.10 L -.40 1.10 -.10 B -24 0 0
            3.92 i J 0 0 0 R .24 .40 .34 L -.24 .40 .34 B 30 0 0 N -10 0 0 H 0 -.24 0 r .15 0 -.18 l -.14 0 .18 t 0 0 0
            4.6 s  B 24 0 0
            5.4 s  {Mage_}
            """, """
            0.0 40 7 5.6 1.3 .6 46
            1.0 48 10 5.8 .9 .4 46
            1.9 44 14 5.6 .6 .3 46
            2.5 26 -8 9.5 3.6 .6 60
            3.4 20 -10 11.0 5.0 .8 62
            4.0 34 14 12.0 1.6 1.4 58
            6.0 38 14 11.0 1.3 1.6 50
            """, m =>
        {
            m.Bare(); m.On(.25f, () => { m.Sound("voice/18849/attack", 3); m.Say("hurt", 3); m.Foes[0].Pose("R .02 .84 .50 B 20 -20 0 H 0 -.06 .08 L -.3 .6 0", .5f); Star(Node(m.Body, m.Yaw), Crimson, new(0, 0, -.3f), 2.4f); }); m.On(.95f, () => { Dust(m.Feet, 1.4f); m.Sound("spell/Fire Blast/cast", 0); }); m.While(1.0f, 2.35f, k => { if (!m.Nth(2)) return; var g = Flat(m, 0, 0, .1f); Fires(g, Dawn, Vector3.Up * .1f, .5f, 3 + (int)(8 * k), .7f + 1.0f * k, 2 + 4 * k, .7f); FxLights.Add(m.Body, Dawn.Mid, 1 + 3 * k, 6, .12f); }); m.On(1.4f, () => { m.Sound("spell/Holy Fire/pre", 4); Floor(Flat(m, 0, 0, 0), 3, Dawn, 2.6f, 0, 4, 2); foreach (var f in m.Foes) { var a = f.At; f.Body.Go(f.Body.First(["Walk", "Run"])!, .8f); f.Led(.85f, t => a.Lerp(m.At, .22f * t)); } });
            m.On(2.35f, () => { foreach (var f in m.Foes) f.Body.Go(f.Body.First(["Ready1H", "ReadyUnarmed", "Stand"])!); m.Say("cheer", 6); m.Sound("voice/16880/aggro", 6); m.Sound("spell/Holy Nova/cast", 5); m.Sound("spell/Pyroblast/hit", 5); m.Slowly(.24f, .18f); m.Shake(1.2f); var g = Flat(m, 0, 0, 0); Fires(g, Dawn, Vector3.Up * .3f, 1.4f, 40, 1.9f, 13, .8f); Post(g, Dawn, 1.6f, 14, 0, .9f, 1.1f); Dome(g, Dawn, 5, 0, .5f, 1.4f, from: .1f); Star(g, Light, Vector3.Up * 1.4f, 13); Floor(g, 0, Dawn, 6, 0, .7f, 1.7f); Ripple(m.P(0, 1.4f, 0), 8, .11f, .6f); foreach (var f in m.Foes) { f.Hit(); var a = f.At; var d = ((a - m.At) with { Y = 0 }).Normalized(); f.Pose("B -14 0 0 R .16 .92 .30 L -.16 .92 .30 N 10 0 0 H 0 -.12 -.08", 1.4f); f.Led(.5f, t => a + d * 1.6f * Out(t)); } });
            Phantom(m, Dawn, 2.32f, 2.35f, 16880, ["Fly", "Run"], 7.4f, s => { float c = s + 2.32f, up = Out(s / .8f), ring = Math.Max(0, c - 3.92f); return (0, 1 + 3.8f * up + .3f * MathF.Sin(c * 6) - 2.6f * In((c - 3.7f) / .22f) + 26 * ring * ring, -.7f + 4 * ring, 0); }, 1.5f, speed: 1.7f, solid: .8f); m.While(2.4f, 3.9f, k => { if (!m.Nth(5)) return; foreach (int side in new[] { -1, 1 }) { var n = Free(m.On_(side * (.5f + 2.4f * GD.Randf()), 2.6f + .8f * GD.Randf(), -.6f)); Fires(n, Dawn, default, .3f, 2, .8f, -1.6f, .6f); } Motes(Node(m.Feet), Dawn, 1.4f, 5, 1.6f, -2, .13f); FxLights.Add(m.Body + Vector3.Up, Dawn.Mid, 4.5f, 14, .12f); }); foreach (float t in new[] { 2.7f, 3.2f }) m.On(t, () => m.Sound("swing/2", 4)); m.On(3.78f, () => { m.Say("strong", 5); m.Sound("voice/16880/attack", 6); });
            m.On(3.92f, () => { m.Sound("spell/Pyroblast/hit", 6); m.Sound("spell/Thunder Clap/cast", 6); m.Slowly(.34f, .14f); Crash(m, m.P(0, 0, 0), Dawn, 5.6f, new(.34f, .22f, .16f), 1.5f); var g = Flat(m, 0, 0, 0); for (int i = 0; i < 24; i++) { float a = i * Mathf.Tau / 24; Fires(g, Dawn, new Vector3(MathF.Sin(a), .05f, MathF.Cos(a)) * 3.2f, .5f, 8, 1.9f, 9, 1.0f, .04f * (i % 3)); } Dome(g, Light, 7, 0, .7f, 1.3f, from: .1f); Feathers(g, Dawn, 4, 60, 3, 2.4f, .5f); Lay(g, 1, Dawn, 5.4f, 0, 1.8f, 1.3f); Scatter(m, m.At, 9, 9); }); m.On(4.7f, () => { m.Sound("spell/Renew/cast", 3); Motes(Flat(m, 0, 0, 0), Light, 1.2f, 50, 2, 3.4f); });
        });
    }
    static ArrayMesh? quill; static readonly Dictionary<VfxPalette, Material> plumes = [];
    /// <summary>One feather as a blade: a narrow leaf with a rib, bent a little.</summary>
    static (Node3D, Action<float>?)? Quill(VfxPalette p)
    {
        if (quill is null) { var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); const int n = 9; for (int i = 0; i <= n; i++) { float t = i / (float)n, w = .085f * MathF.Pow(MathF.Sin(Mathf.Pi * MathF.Pow(t, .75f)), .7f) + .004f, y = t * .95f - .475f, z = -.10f * MathF.Pow(t - .5f, 2); st.AddVertex(new(-w, y, z)); st.AddVertex(new(0, y, z + .02f)); st.AddVertex(new(w, y, z)); } for (int i = 0; i < n; i++) { int a = i * 3; foreach (int k in new[] { a, a + 1, a + 3, a + 1, a + 4, a + 3, a + 1, a + 2, a + 4, a + 2, a + 5, a + 4 }) st.AddIndex(k); } st.GenerateNormals(); quill = st.Commit(); }
        if (!plumes.TryGetValue(p, out var m)) plumes[p] = m = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, CullMode = BaseMaterial3D.CullModeEnum.Disabled, AlbedoColor = p.Mid.Lerp(p.Hot, .80f) * 1.02f }; var hold = new Node3D(); hold.AddChild(new MeshInstance3D { Mesh = quill, MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }); return (hold, null);
    }
}
