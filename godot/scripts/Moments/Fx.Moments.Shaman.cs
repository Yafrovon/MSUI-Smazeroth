using Arpg.Client.Vfx;
using Godot;
namespace Legends;

public static partial class Fx
{
    static IEnumerable<Moment> Shamans()
    {
        // ── The lightning goes into the mace first. Then into everybody else.
        yield return new("Shaman", "The storm's anvil", 4.9f, "Ready1H", "18849 0 4.6,18849 -3 6.4,18849 3 6.6,18849 -1.4 9,18849 1.8 9.4", $"""
            0.0 s  {One}
            0.45 s H 0 -.10 0 B 14 0 0 R .28 .40 .10 W .2 .2 .9
            0.80 o R .14 1.18 .04 W .05 1 .05 L -.36 .66 .04 B -14 0 0 N -26 0 0 H 0 .02 0 t 22 22 0
            1.30 s B -10 0 0
            1.42 q B 10 0 0 H 0 -.08 0 t 0 0 0 R .14 1.14 .08
            1.90 s R .13 1.17 .02 B -14 0 0 H 0 0 0 N -10 0 0
            2.30 s R .10 1.13 -.12 W 0 .5 -.9 B -28 0 0 L -.10 1.02 .06 t 26 26 0
            2.50 i R .05 .30 .44 W 0 -.35 .94 L -.20 .40 .30 B 44 0 0 T 14 0 0 H 0 -.29 .04 N -22 0 0 t 0 0 0 l -.14 0 .24 r .15 0 -.24
            3.4 s  B 40 0 0
            4.3 s  {One}
            """, """
            0.0 34 6 5.4 1.4 .4 46
            0.9 26 -13 7.6 3.4 .4 58
            1.4 24 -10 8.4 3.2 .6 58
            2.3 36 2 8.6 2.2 1.4 54
            2.7 42 13 11.0 1.6 4.4 56
            4.9 42 14 11.5 1.4 5.0 50
            """, m =>
        {
            m.On(.8f, () => { m.Sound("spell/Lightning Bolt/pre", 4); m.Say("attack", 0); Cloud(Node(m.P(0, 0, .5f), m.Yaw), Storm, 9.4f, 3.6f, 3.4f); }); foreach (float t in new[] { 1.40f, 1.58f, 1.76f }) m.On(t, () => { var tip = m.Hand + m.Way * .8f; var n = Free(tip); VfxBuild.Lightning(n, Storm, new Vector3(GD.Randf() * 3 - 1.5f, 8.2f, GD.Randf() * 2 - 1), default, .30f, 0, .26f, 2.4f, 4); Star(n, Bolt_, default, 3); Streaks(n, Storm, default, Vector3.Up, 180, 26, 12, .7f, .35f, 4); FxLights.Add(tip, Storm.Mid, 6, 16, .25f); m.Sound("spell/Lightning Bolt/hit", 4); m.Shake(.5f); Floor(Flat(m, 0, 0, 0), 0, Storm, 2.6f, 0, .4f, 1.3f); }); m.Glow(1.4f, 1.6f, Storm.Mid); m.Blade(2.32f, 2.55f, Storm.Mid);
            m.While(1.45f, 2.48f, k => { if (!m.Nth(2)) return; var tip = m.Hand + m.Way * .8f; var n = Free(tip); float a = GD.Randf() * Mathf.Tau; VfxBuild.Lightning(n, Storm, default, new Vector3(MathF.Cos(a), GD.Randf() - .5f, MathF.Sin(a)) * (.8f + .7f * k), .10f, 0, .14f, 2.4f, 1); VfxBuild.Glow(n, Storm, default, .5f + .3f * k, 0, .1f, 1); FxLights.Add(tip, Storm.Mid, 2.5f, 9, .1f); }); m.On(2.34f, () => { m.Say("strong", 5); m.Sound("swing/2", 5); });
            m.On(2.50f, () => { m.Sound("spell/Thunder Clap/cast", 6); m.Sound("spell/Chain Lightning/cast", 5); m.Slowly(.32f, .15f); Crash(m, m.P(0, 0, 1.6f), Storm, 3.6f, new(.28f, .28f, .40f), 1.3f); var g = Flat(m, 0, 0, 1.6f); for (int i = 0; i < 14; i++) { float a = (i + GD.Randf()) / 14 * Mathf.Tau; VfxBuild.Lightning(g, i % 3 == 0 ? Bolt_ : Storm, Vector3.Up * .2f, new Vector3(MathF.Sin(a), .02f, MathF.Cos(a)) * (5 + 3 * GD.Randf()), .16f, .02f * (i % 4), .42f, 1.1f, 3); } VfxBuild.Lightning(g, Storm, new Vector3(1, 11, 0), default, .34f, 0, .35f, 1.6f, 5); });
            Vector3 last = default; int[] order = [0, 1, 3, 4, 2]; for (int i = 0; i < 5; i++) { int k = order[i], q = i; m.On(2.56f + .11f * i, () => { var from = q == 0 ? m.P(0, .3f, 1.6f) : last; var to = m.Foes[k].Chest; last = to; var n = Free(from); for (int z = 0; z < 2; z++) VfxBuild.Lightning(n, z == 0 ? Storm : Bolt_, default, to - from, .22f, .03f * z, .30f, 2.1f, 3); var e = Free(to); Star(e, Storm, default, 5); Dome(e, Storm, 1.3f, 0, .3f, 1.3f, from: .2f); m.Sound("spell/Chain Lightning/hit", 4); FxLights.Add(to, Storm.Mid, 5, 11, .3f); m.Shake(.35f); var d = (m.Foes[k].At - m.At) with { Y = 0 }; m.Foes[k].Fling(d.Normalized() * 5 + Vector3.Up * 8, new(4, 5, k - 2)); }); }
        });
        // ── Stamp by stamp the four elements fall round the enemies, and meet in the middle.
        yield return new("Shaman", "Four pillars", 5.8f, "Ready1H", "18849 0 8,18849 -1.3 9.2,18849 1.4 9", $"""
            0.0 s  {One}
            0.40 s H .02 -.04 0 l -.14 .22 .12 T 0 0 8 L -.40 .80 .14 R .36 .60 .10 B -4 0 0
            0.55 i H 0 -.16 0 l -.15 0 .12 T 0 0 0 B 18 0 0 L -.34 .44 .20
            0.90 s H -.02 -.04 0 r .16 .22 .06 T 0 0 -8 R .42 .92 .10 L -.30 .54 .20 B -4 0 0
            1.05 i H 0 -.16 0 r .16 0 -.02 T 0 0 0 B 18 0 0 R .36 .44 .24
            1.40 s H .02 -.04 0 l -.14 .22 .12 T 0 0 8 L -.40 .92 .14 B -4 0 0
            1.55 i H 0 -.16 0 l -.15 0 .12 T 0 0 0 B 18 0 0 L -.34 .44 .20
            1.90 s H -.02 -.04 0 r .16 .22 .06 T 0 0 -8 R .42 .92 .10 B -4 0 0
            2.05 i H 0 -.16 0 r .16 0 -.02 T 0 0 0 B 18 0 0 R .36 .44 .24
            2.60 s H 0 0 0 R .40 .92 .0 L -.40 .92 .0 W .4 1 0 B -14 0 0 N -16 0 0 t 20 20 0
            2.95 i R .08 .74 .42 L -.06 .74 .44 W .1 1 .2 B 14 0 0 N -4 0 0 H 0 -.12 .04 t 0 0 0
            4.2 s  B 8 0 0
            5.0 s  {One}
            """, """
            0.0 26 7 6.6 1.4 1.6 48
            0.6 24 10 10.0 1.8 4.4 54
            2.2 30 12 11.5 1.8 5.4 54
            2.7 34 8 12.0 2.6 5.6 56
            3.6 38 8 13.0 3.0 6.6 56
            5.8 40 13 13.0 1.8 7.2 50
            """, m =>
        {
            (float T, float X, float Z, VfxPalette P, bool Fire, string Sound)[] four = [(.55f, -3.2f, 5.6f, Flame_, true, "spell/Searing Totem/cast"), (1.05f, 3.2f, 5.6f, Water_, false, "spell/Earthbind Totem/cast"), (1.55f, -3.2f, 11.8f, Leaf, false, "spell/Earthbind Totem/cast"), (2.05f, 3.2f, 11.8f, Storm, true, "spell/Magma Totem/cast")];
            foreach (var x in four) { var f = x; m.On(f.T, () => { m.Say("attack", -5); Dust(m.Feet, 1.6f); m.Shake(.3f); m.Sound("spell/War Stomp/cast", -2); Totem(Flat(m, f.X, 0, f.Z), f.Fire, f.P, 3.0f, .16f, 3.75f - f.T); }); m.On(f.T + .16f, () => { m.Sound(f.Sound, 4); m.Shake(.5f); var g = Flat(m, f.X, 0, f.Z); Floor(g, 0, f.P, 3, 0, .5f, 1.5f); Floor(g, 3, f.P, 1.7f, 0, 3.4f, 1.8f); Shards(g, f.P, Vector3.Up * .2f, Vector3.Up, 65, 22, 9); Boulders(g, f.P, 7, 1.2f, 1.7f, .22f, 0, .9f); Light_(m.P(f.X, 1.2f, f.Z), f.P, 3.5f, 9, .5f); if (f.P == Flame_) Fires(g, Flame_, Vector3.Up * .1f, .8f, 20, 1.3f, 6, .9f); if (f.P == Storm) Struck(g, Storm, default, 2, .5f, 4, 2.2f); if (f.P == Water_) Lay(g, 2, Water_, 2.6f, 0, 2.4f, 1); if (f.P == Leaf) VfxBuild.Spikes(g, 0, new(.36f, .29f, .22f), Leaf.Mid, 1, Crown(8, 1.2f, 1.2f, .5f), 0, 2, .01f, outward: true); }); }
            for (int i = 0; i < 4; i++) { var a = four[new[] { 0, 1, 3, 2 }[i]]; var b = four[new[] { 1, 3, 2, 0 }[i]]; Ray(m, a.P, 2.35f + .06f * i, 1.4f - .06f * i, .32f, () => m.P(a.X, 1.9f, a.Z), () => m.P(b.X, 1.9f, b.Z), 1.7f); } m.On(2.35f, () => { m.Sound("spell/Lightning Shield/cast", 4); foreach (var f in m.Foes) { f.Hit(); f.Pose("B 12 30 0 N 0 -50 0 R .30 .70 .24 L -.30 .70 .24 H 0 -.10 0", 1.0f); } });
            foreach (var x in four) { var f = x; Ray(m, f.P, 2.96f, .82f, .9f, () => m.P(f.X, 2.0f, f.Z), () => m.P(0, 1.2f, 8.7f), 1.9f); } m.On(2.95f, () => { m.Say("strong", 4); m.Sound("spell/Chain Lightning/cast", 4); m.Shake(.5f); }); m.While(3.0f, 3.7f, k => { m.Shake(.3f); if (!m.Nth(2)) return; var g = Flat(m, 0, 0, 8.7f); var p = four[(int)(k * 11) % 4].P; Cut(g, p, 1.2f + 2.4f * k, 330, 0, 0, .3f, 1.4f, .4f + 2.4f * GD.Randf(), .6f, GD.Randf() < .5f); Star(g, p, Vector3.Up * 1.2f, 3 + 3 * k); }); m.On(3.02f, () => { foreach (var f in m.Foes) { var a = f.At; f.Free(); f.Pose("B -26 0 0 N -24 0 0 R .42 .90 -.10 L -.42 .90 -.10 r .12 .06 .1 l -.12 .02 -.06 t 40 40 0", .8f); f.Led(.7f, t => a.Lerp(m.P(0, 0, 8.7f), .5f * t) + Vector3.Up * 1.7f * Out(t)); } });
            m.On(3.74f, () => { m.Sound("spell/Pyroblast/hit", 5); m.Sound("spell/Thunder Clap/cast", 6); m.Slowly(.34f, .14f); var g = Flat(m, 0, 0, 8.7f); float d = 0; foreach (var f in four) { Post(g, f.P, 2.6f - 9 * d, 14, d, .9f, .62f); Dome(g, f.P, 4 + 16 * d, d, .6f, .8f, from: .1f); Floor(g, 0, f.P, 5 + 18 * d, d, .8f, 1.5f); Streaks(g, f.P, Vector3.Up, Vector3.Up, 60, 34, 26, 1.3f, .7f, 8, d); d += .06f; } Crash(m, m.P(0, 0, 8.7f), Stone_, 5, new(.34f, .26f, .20f), 1.4f); Struck(g, Storm, default, 3, .45f, 8, 2.6f); Fires(g, Flame_, Vector3.Up * .2f, 3, 40, 2, 10, 1); Scatter(m, m.P(0, 0, 8.7f), 8, 10); });
        });
        // ── An arm of rock grows out of the ground and does what the hero's arm does.
        yield return new("Shaman", "The mountain's fist", 5.0f, "ReadyUnarmed", "18849 0 7.4,18849 -1.6 8.4,18832 .4 10.4 .8", $"""
            0.0 s  {One}
            0.50 s H 0 -.20 0 B 26 0 0 R .30 .20 .16 L -.24 .56 .26 N -6 0 0 T 0 20 0 W 0 1 0
            1.15 s R .36 .84 -.06 H 0 -.06 0 B -4 0 0 T 0 30 0 N 0 -30 0
            1.55 s R .36 1.02 -.10 B -8 16 0 L -.20 .74 .30
            2.00 s R .34 .82 -.34 T 0 44 0 B -8 26 0 N 0 -60 0 H .03 -.12 -.06 r .14 0 -.24 l -.13 0 .18
            2.25 i R .02 .78 .50 T 4 -26 0 B 12 -26 0 N 0 40 0 H 0 -.14 .12 l -.12 0 .36 L -.34 .56 -.16
            2.75 s R .04 .76 .48
            3.05 s R .30 1.16 .16 T 0 10 0 B -14 0 0 N -10 0 0 H 0 -.02 0
            3.25 i R .20 .34 .44 B 34 -6 0 T 10 0 0 N -14 0 0 H 0 -.22 .06
            4.0 s  B 30 0 0
            4.7 s  {One}
            """, """
            0.0 58 7 6.0 1.4 .8 48
            1.0 66 2 9.6 2.6 1.6 56
            1.9 74 0 11.5 3.0 2.2 58
            2.4 64 6 12.5 2.6 5.2 58
            3.1 60 2 13.0 3.4 5.2 60
            3.4 56 10 12.5 2.0 6.0 56
            5.0 52 12 12.5 1.6 6.4 50
            """, m =>
        {
            m.Bare(); Vector3 root = m.P(2.6f, -.6f, .6f); Vector3 Fist() { var h = m.Now.R - new Vector3(.12f, .80f, .0f); float c = m.Clock, near = Ease((c - 2.02f) / .22f) * (1 - Ease((c - 2.75f) / .3f)), down = In((c - 3.06f) / .19f); var hold = m.P(2.6f + h.X * 5, 4.2f + h.Y * 6.5f, .6f + h.Z * 7); hold = hold.Lerp(m.P(0, 1.5f, 7.6f), near); return hold.Lerp(m.P(.2f, .9f, 8.6f), down); }
            Vector3 fist = root; m.While(.55f, 4.95f, k => { var want = Fist(); if (m.Clock < 1.15f) want = root.Lerp(want, Out((m.Clock - .6f) / .55f)); fist = want; }); Vector3 Along_(float k) { var a = root; var b = fist; var bend = (b - a).Cross(m.Right).Normalized() * -.9f * MathF.Sin(k * Mathf.Pi) + Vector3.Up * .7f * MathF.Sin(k * Mathf.Pi); return a.Lerp(b, k) + bend; } float Gone(float s) => 1 - Ease((s + .6f - 4.0f) / .45f);
            for (int i = 0; i < 13; i++) { int k = i; float at = k / 14f, big = .52f + .26f * MathF.Sin(at * 3) + .10f * (k % 3); var axis = new Vector3(k % 3 - 1, 1, k % 2).Normalized(); Lead(m, .60f + .02f * k, 4.0f, () => Rock(Stone_, big, 1.25f), s => Put(Along_(at) + new Vector3(MathF.Sin(k * 2.4f), MathF.Cos(k * 1.7f), MathF.Sin(k * 3.1f)) * .20f, new Basis(axis, k * 1.3f + s * .25f), Out(s / .3f) * Gone(s))); }
            Vector3[] hand = [new(0, 0, 0), new(.62f, .30f, .42f), new(.24f, .42f, .58f), new(-.22f, .42f, .58f), new(-.62f, .30f, .42f), new(-.70f, -.30f, .30f), new(0, -.45f, .3f), new(.4f, -.35f, .4f)]; for (int i = 0; i < hand.Length; i++) { int k = i; Lead(m, .85f, 3.75f, () => Rock(Stone_, k == 0 ? 1.15f : .58f, 1.35f), s => { var way = (fist - Along_(.8f)).Normalized(); var b = Along(way); var o = hand[k]; return Put(fist + (b.X * o.X + b.Y * o.Z + b.Z * o.Y) * 1.25f, b * new Basis(Vector3.One.Normalized(), k), Out(s / .3f) * Gone(s + .25f)); }); }
            m.On(.6f, () => { m.Sound("spell/Earth Shock/cast", 4); m.Say("attack"); m.Shake(.6f); var g = Node(root + Vector3.Up * .6f, m.Yaw); Floor(g, 3, Stone_, 3, 0, 4, 1.9f); Floor(g, 0, Stone_, 3.6f, 0, .6f, 1.4f); Boulders(g, Stone_, 14, 1.8f, 3, .3f, 0, 1.3f); Mist(g, new(.5f, .42f, .34f, .6f), Vector3.Up * .2f, Vector3.Up, 70, 30, 7, 2.4f, 1.3f, ring: 1.2f); VfxBuild.Spikes(g, 0, new(.36f, .29f, .22f), Stone_.Mid, .9f, Crown(10, 1.7f, 1.3f, .5f), 0, 3.4f, .01f, outward: true); }); m.On(2.05f, () => { m.Say("strong", 4); m.Sound("swing/2", 6); });
            m.On(2.25f, () => { m.Sound("spell/War Stomp/cast", 5); m.Sound("spell/Shield Slam/hit", 5); m.Slowly(.2f, .18f); var n = Node(m.P(0, 1.5f, 7.6f), m.Yaw); Star(n, Stone_, default, 10); Dome(n, Stone_, 3.4f, 0, .4f, 1.3f, from: .1f); Cut(n, Stone_, 3.6f, 358, 0, 0, .4f, 1.5f, 0, .8f, false, 90); Streaks(n, Stone_, default, Vector3.Forward, 80, 50, 24, 1.1f, .5f); Ripple(m.P(0, 1.5f, 7.4f), 6, .10f, .5f); m.Shake(1); m.Foes[0].Fling(m.D(new(1, 6, 15)), new(-9, 0, 1)); m.Foes[1].Fling(m.D(new(-7, 7, 9)), new(-5, 0, 5)); m.Foes[2].Hit(); var a = m.Foes[2].At; m.Foes[2].Led(.4f, t => a + m.Ahead * -1.4f * t); });
            m.On(3.25f, () => { m.Sound("spell/Thunder Clap/cast", 6); m.Sound("spell/Earth Shock/hit", 5); m.Slowly(.30f, .15f); Crash(m, m.P(.2f, 0, 8.6f), Stone_, 5.4f, new(.36f, .29f, .22f), 1.5f); m.Foes[2].Fall(); });
        });
        // ── A howl. The pack hears it.
        yield return new("Shaman", "The pack", 5.2f, "Ready1H", "18849 0 10,18849 -2.4 11,18849 2.4 10.8,18849 .6 13.6", $"""
            0.0 s  {One}
            0.55 s H 0 -.26 .02 B 30 0 0 N 10 0 0 R .26 .22 .22 L -.26 .22 .22 W .4 0 1 r .16 0 -.24 l -.15 0 .14 t 36 0 0
            1.05 o H 0 -.12 .02 B -26 0 0 T -8 0 0 N -44 0 0 R .36 .42 -.20 L -.36 .42 -.20 W .6 -.4 -.4
            2.00 s B -30 0 0 N -48 0 0
            2.30 i H 0 -.18 .08 B 34 0 0 T 6 0 0 N -20 0 0 R .34 .52 .20 L -.10 .74 .46 W .6 .2 .6 l -.14 0 .34
            3.6 s  B 28 0 0
            4.5 s  {One}
            """, """
            0.0 40 6 5.4 1.3 .6 46
            1.0 62 -6 5.8 2.0 .4 52
            1.9 66 -8 7.6 2.4 .4 56
            2.5 40 6 10.5 1.8 3.8 58
            3.4 24 9 13.0 1.6 6.2 58
            5.2 22 11 13.0 1.5 6.0 54
            """, m =>
        {
            m.On(1.0f, () => { m.Sound("voice/9562/aggro", 6); m.Sound("spell/Ghost Wolf/cast", 5); var n = Node(m.P(0, 5.2f, -3.5f), m.Yaw); VfxBuild.Glow(n, VfxPaletteMoon, default, 2.6f, 0, 2.6f, .8f); Cut(n, Spirit, 2.2f, 358, 0, 0, 2.6f, 1.1f, 0, .90f, false, 90); for (int i = 0; i < 4; i++) Cut(Node(m.On_(0, m.Me.Tall * .92f, .3f), m.Yaw), Spirit, 1.2f + 1.1f * i, 358, 0, .12f * i, .8f, 1.0f, 0, .92f, false, 60); Ripple(m.Body + Vector3.Up, 6, .06f, .9f); Mist(Flat(m, 0, 0, -2), new(.6f, .76f, 1, .45f), Vector3.Up * .3f, Vector3.Right, 180, 40, 6, 3, 2.4f, ring: 4); }); m.On(1.7f, () => m.Sound("voice/9562/attack", 4)); m.On(2.25f, () => { m.Say("charge", 5); m.Sound("voice/9562/strong", 5); });
            (float X, float Late, float Tall)[] pack = [(0, 0, 3.0f), (-1.6f, .08f, 2.3f), (1.7f, .10f, 2.3f), (-3.1f, .20f, 2.1f), (3.2f, .18f, 2.1f), (-.9f, .34f, 2.0f), (1.1f, .38f, 2.0f), (-2.4f, .48f, 1.9f), (2.5f, .50f, 1.9f)]; foreach (var w in pack) { var x = w; float born = 1.35f + x.Late; Phantom(m, x.X == 0 ? Storm : Spirit, born, 3.7f - born + x.Late * .5f, 9562, ["Run"], x.Tall, s => { float c = s + born, run = Math.Max(0, c - 2.25f - x.Late * .6f), f = -6.5f + 1.2f * Math.Min(1, s) + 14.5f * run; float side = x.X == 0 ? 1.2f * MathF.Max(0, 1 - MathF.Abs(f) / 3.2f) : 0; return (x.X + side, .25f * MathF.Abs(MathF.Sin(run * 11 + x.X)), f, 0); }, 1.5f, speed: 1.9f, solid: .62f); } m.While(2.3f, 3.6f, k => { if (m.Nth(3)) { m.Shake(.18f); Dust(m.P(GD.Randf() * 6 - 3, 0, -4 + 18 * k), 1.5f); m.Sound("step/human-male", 0); } });
            for (int i = 0; i < 4; i++) { int k = i; float t = 2.25f + (m.Foes[k].Home - m.At).Dot(m.Ahead) / 14.5f + .40f + .05f * k; m.On(t, () => { var g = Node(m.Foes[k].Chest, m.Yaw); foreach (int r in new[] { 20, 160, -40 }) Face(g, Spirit, default, 1.5f, r, .03f * MathF.Abs(r) / 40, .34f, .55f); Star(g, Spirit, default, 2.4f); Sign(g, 4, Storm, default, 2.4f, 0, .6f); m.Sound("voice/9562/attack", 4); m.Sound("spell/Rend/hit", 4); m.Shake(.4f); m.Foes[k].Fling(m.D(new((k - 1.5f) * 2, 5, 10)), new(-5, 3, 0)); if (k == 3) m.Slowly(.16f, .2f); }); }
        });
        // ── The sea rises behind the hero, takes him up on its crest and falls on the enemies with him.
        yield return new("Shaman", "The wave", 5.2f, "ReadyUnarmed", "18849 0 8.6,18849 -2.6 9.4,18849 2.6 9.2,18849 -1 11.6,18849 1.6 11.8", $"""
            0.0 s  {One}
            0.60 s H 0 -.14 -.04 T 0 30 0 B 0 30 0 N 0 -20 0 R .42 .56 -.26 L .10 .62 .10 W .3 1 0 r .15 0 -.20 l -.14 0 .16
            1.10 s R .44 .50 -.34 L .16 .54 -.10 H .02 -.20 -.08
            1.70 s R .36 .92 -.24 L .02 .98 -.06 B -8 26 0 H .02 -.12 -.06
            2.10 s R .28 1.10 -.06 L -.08 1.12 .04 T 0 10 0 B -14 10 0 N -10 0 0 H 0 -.02 0
            2.38 i H 0 -.26 .04 B 26 0 0 R .30 .40 -.20 L -.30 .40 -.20 N -14 0 0 l -.15 0 .16 r .15 0 -.14
            2.62 o H 0 -.12 0 T 0 50 0 B 8 20 0 N -4 -60 0 R .52 .78 .30 L -.50 .70 -.26 l -.24 .06 .20 r .24 .02 -.22
            2.95 s H 0 -.20 0 T 0 56 0 B 14 16 0 R .56 .62 .34 L -.54 .84 -.18
            3.30 s H 0 -.24 0 B 18 10 0 T 0 40 0 R .40 1.02 .10 L -.40 1.02 .10 N -10 -30 0
            3.72 i T 0 0 0 H 0 -.36 .08 B 44 0 0 N -26 0 0 R .24 .16 .44 L -.24 .16 .44 l -.20 0 .22 r .20 0 -.16
            4.2 s  H 0 -.30 .06 B 34 0 0
            4.8 s  {One}
            """, """
            0.0 48 7 6.4 1.4 .8 48
            0.9 60 5 8.6 1.8 .2 54
            1.9 66 2 11.0 2.8 .4 58
            2.5 62 5 13.0 3.0 3.2 58
            3.4 40 7 14.0 2.6 7.6 58
            5.2 28 12 14.0 1.6 8.0 54
            """, m =>
        {
            // How far ahead its crest is, for the clock of the move. A wall holds it up, and there it breaks.
            const float High = 4.7f, Wide = 13; float room = 99; float Runs(float c) => c < 2.2f ? -4.6f + .5f * MathF.Sin(c * 2) : -4.4f + 21f * Ease((c - 2.2f) / 1.45f) * .92f; float stop = 3.36f; float Z(float c) => Math.Min(Runs(c), room);
            Swell At(float c) => new(Ease((c - .75f) / 1.35f), Math.Clamp(.10f + .34f * Ease((c - 1.4f) / .8f) + .62f * Ease((c - 2.35f) / .75f), 0, 1), Ease((c - stop) / .42f), Ease((c - Math.Max(3.9f, stop + .5f)) / .75f));
            m.On(2.12f, () => { room = m.Clear(17.5f) - 1.6f; for (float c = 2.2f; c < 3.36f; c += .01f) if (Runs(c) > room) { stop = c; break; } });
            var white = Pal(new(.86f, .97f, 1)); m.Bare(); m.On(.5f, () => { m.Sound("sea/rise", 2); m.Sound("spell/Healing Wave/pre", 2); m.Say("attack", -3); Flood(m.P(0, 0, 0), m.Yaw, Wide, 4.7f, s => { float c = s + .5f; return (c < 2.3f ? -6.2f - 3 * Ease(s / 1.2f) : Mathf.Lerp(-9.2f, 1, Ease((c - 2.4f) / 1.8f)), c < 2.2f ? -6.0f + 5.2f * Ease(s / 1.4f) : Z(c) + 3.0f + 6.5f * Out((c - stop) / .9f), 1 - .85f * Ease((c - stop) / .8f), Ease((c - 4.0f) / 1.15f)); }); });
            Lead(m, .75f, 4.0f, () => { var (body, set) = Breaker(Wide, High, Water_); return (body, t => set(t * 4, At(t * 4 + .75f))); }, s => { float c = s + .75f; return new Transform3D(new Basis(Vector3.Up, m.Yaw), m.P(0, 0, Z(c)) + Vector3.Down * .1f); });
            // Out of the ground first in jets, then as one.
            for (int i = 0; i < 6; i++) { int k = i; m.On(.62f + .09f * i, () => { var g = Flat(m, (k % 2 == 0 ? 1 : -1) * (.8f + k * .95f), 0, -4.4f - .5f * (k % 3)); Streaks(g, white, default, Vector3.Up, 14, 26, 13, .9f, .8f, 16); Mist(g, new(.84f, .97f, 1, .5f), Vector3.Up * .2f, Vector3.Up, 24, 14, 7, 1.3f, .9f); m.Sound("sea/step", -2); m.Shake(.14f); }); }
            m.While(.95f, 3.36f, k => { if (!m.Nth(1)) return; float c = m.Clock; var w = At(c); float side = GD.Randf() * 2 - 1, tall = High * w.Rise * MathF.Pow(1 - MathF.Pow(Math.Abs(side), 2.8f), .62f), z = Z(c) - side * side * 2.6f; var g = Flat(m, side * Wide * .46f, 0, z); Mist(g, new(.88f, .98f, 1, .42f), new(0, tall, -(.3f + 1.0f * w.Curl) * High * .5f), Vector3.Back + Vector3.Up * .5f, 46, 3, 5, 1.5f, .7f); Streaks(g, white, new(0, tall * .98f, -w.Curl * High * .8f), Vector3.Forward + Vector3.Up * .7f, 50, 5, 7, .45f, .7f, 16);
                if (c > 2.2f) { Mist(g, new(.90f, 1, 1, .55f), new(0, .5f, -High * .95f), Vector3.Forward + Vector3.Up * .8f, 70, 6, 7, 2.0f, .6f); Streaks(g, white, new(0, .3f, -High * .8f), Vector3.Forward + Vector3.Up, 56, 5, 10, .5f, .6f, 18); m.Shake(.20f); } if (m.Nth(4)) FxLights.Add(m.P(0, 2.6f, Z(c) + 2), Water_.Mid, 1.5f, 11, .16f); });
            m.On(1.15f, () => m.Sound("sea/roar", -2)); m.On(1.7f, () => m.Sound("spell/Healing Wave/cast", 1)); m.On(2.36f, () => { m.Say("strong", 5); m.Sound("sea/crash", -1); m.Sound("sea/roar", 2); }); m.While(2.3f, 3.4f, k => { if (m.Nth(6)) m.Sound("sea/step", 1); });
            if (m.Run is null) m.While(2.3f, 3.8f, k => { var g = Duel.Supers.Of("Shaman", 5).Gone(m.Clock); m.Extra = new(g.X, g.Y, g.Z); });
            for (int i = 0; i < 5; i++) { int k = i; float far = (m.Foes[k].Home - m.At).Dot(m.Ahead); float t = 2.2f; while (Runs(t) < far - 1.6f && t < 3.5f) t += .01f; m.On(t, () => { var f = m.Foes[k]; var a = f.At; m.Sound("sea/hit", 3); m.Shake(.4f); var g = Node(f.Chest, m.Yaw); Star(g, white, default, 2.6f); Mist(g, new(.9f, 1, 1, .6f), default, Vector3.Forward + Vector3.Up, 70, 22, 9, 1.6f, .8f); Streaks(g, white, default, Vector3.Up, 75, 18, 12, .7f, .5f, 14); f.Hit(); f.Pose("B -30 20 0 N -20 0 0 R .44 .96 .10 L -.40 .80 -.20 r .18 .16 .16 l -.16 .10 -.16 t 40 40 0", 1.6f); f.Led(Math.Max(.2f, 3.55f - t), q => m.P((a - m.At).Dot(m.Right), 1.6f * MathF.Sin(Math.Min(1, q * 1.6f) * Mathf.Pi * .5f) + .4f * MathF.Sin(q * 14 + k), Z(m.Clock) + 1.6f)); }); }
            // It comes down: a wall of spray as wide as the wave, and what is left runs on over the floor.
            bool fell = false; m.While(2.3f, 3.9f, _ => { if (fell || m.Clock < stop + .06f) return; fell = true; m.Sound("sea/crash", 6); m.Sound("spell/Thunder Clap/cast", 1); m.Shake(1); float z = Z(m.Clock) + High * 1.35f; for (int i = -4; i <= 4; i++) { float bow = i * i * .20f; var g = Flat(m, i * 1.45f, 0, z - bow); Streaks(g, white, Vector3.Up * .2f, Vector3.Up + Vector3.Forward * .35f, 20, 26, 17 - Math.Abs(i), 1, .9f, 17, .015f * Math.Abs(i)); Mist(g, new(.9f, .99f, 1, .75f), Vector3.Up * .5f, Vector3.Up + Vector3.Forward * .25f, 30, 26, 14 - Math.Abs(i), 2.6f, 1.2f); } var mid = Flat(m, 0, 0, z); Mist(mid, new(.88f, .98f, 1, .55f), Vector3.Up * .3f, Vector3.Forward, 80, 46, 9, 2.6f, 1.4f, ring: 5); Ripple(m.P(0, 1.2f, z), 7, .08f, .6f); FxLights.Add(m.P(0, 2, z), Water_.Hot, 2.4f, 14, .4f); });
            m.On(3.62f, () => { m.Sound("sea/hit", 5); m.Slowly(.24f, .18f); int i = 0; foreach (var f in m.Foes) { var g = Node(f.Chest, m.Yaw); Streaks(g, white, default, Vector3.Up, 60, 24, 15, .8f, .7f, 15); Mist(g, new(.9f, 1, 1, .6f), default, Vector3.Up, 60, 18, 9, 1.8f, 1); f.Fling(m.D(new((i - 2) * 1.6f, 7, 6)), new(-5, 1, i - 2)); i++; } });
            m.While(3.9f, 4.7f, k => { if (m.Nth(3)) Mist(Flat(m, GD.Randf() * 10 - 5, 0, Z(9) + GD.Randf() * 9 - 2), new(.85f, .97f, 1, .3f), Vector3.Up * .1f, Vector3.Up, 70, 3, 1.4f, 1.6f, 1.1f); });
        });
        // ── A foot comes down, and the crack runs to them.
        yield return new("Shaman", "The volcano", 5.0f, "Ready1H", "18849 0 9.6,18849 -1.8 10.4,18849 1.7 10.6", $"""
            0.0 s  {One}
            0.60 s H .02 .0 -.03 l -.14 .36 .20 t 0 0 0 T -6 0 6 B -10 0 0 R .40 .88 .06 L -.40 .88 .06 W .5 .8 0 N 0 0 0
            0.85 s l -.14 .40 .20 B -14 0 0
            1.02 i H 0 -.24 .03 l -.16 0 .24 T 8 0 0 B 24 0 0 R .36 .40 .22 L -.36 .40 .22 W .4 .1 .9 N -12 0 0
            1.70 s B 28 0 0 R .22 .24 .30 L -.22 .24 .30 H 0 -.27 .02
            2.05 o H 0 .02 0 B -18 0 0 T 0 0 0 N -24 0 0 R .34 1.12 .04 L -.34 1.12 .04 W .2 1 0 t 24 24 0
            3.4 s  B -14 0 0 t 0 0 0 H 0 0 0
            4.3 s  {One}
            """, """
            0.0 44 6 5.6 1.3 .6 46
            0.9 56 2 6.0 1.4 .8 48
            1.4 46 10 10.5 1.5 4.0 54
            1.9 40 4 12.0 2.2 5.6 56
            2.5 34 -2 14.5 3.6 6.4 60
            5.0 36 10 13.5 1.9 7.4 50
            """, m =>
        {
            m.On(1.02f, () => { m.Say("strong", 4); m.Sound("spell/War Stomp/cast", 6); m.Shake(.9f); var g = Flat(m, -.3f, 0, .5f); Floor(g, 0, Ember_, 4, 0, .6f, 1.6f); Floor(g, 3, Ember_, 2.4f, 0, 3.6f, 2); Shards(g, Ember_, Vector3.Up * .2f, Vector3.Up, 70, 30, 10); Ripple(m.P(0, .6f, .5f), 5, .09f, .5f); }); for (int i = 0; i < 10; i++) { int k = i; m.On(1.08f + .06f * i, () => { float side = .45f * MathF.Sin(k * 2.1f); var g = Flat(m, side, 0, 1.2f + .92f * k); Floor(g, 3, Ember_, 1.3f + .06f * k, 0, 3.4f, 2.2f); VfxBuild.Spikes(g, 0, new(.24f, .15f, .12f), Ember_.Mid, 1.5f, Crown(6, .8f, .8f + .06f * k, .6f), 0, 2.8f, .006f, outward: true); Fires(g, Flame_, Vector3.Up * .1f, .4f, 7, .9f, 5, .7f); if (k % 2 == 0) m.Sound("spell/Earth Shock/hit", 1); m.Shake(.25f); }); } m.On(1.6f, () => { foreach (var f in m.Foes) f.Pose("B 26 0 0 N 30 0 0 H 0 -.08 0 R .30 .54 .24 L -.30 .54 .24", .5f); });
            m.On(1.75f, () => { m.Sound("spell/Magma Totem/cast", 4); var g = Flat(m, 0, 0, 10.2f); Floor(g, 3, Flame_, 4.6f, 0, 3.4f, 2.2f); VfxBuild.Spikes(g, 0, new(.22f, .14f, .11f), Ember_.Mid, 1.4f, Crown(20, 3.0f, 2.2f, -.5f), 0, 2.7f, .008f); VfxBuild.Spikes(g, 0, new(.22f, .14f, .11f), Ember_.Mid, 1.4f, Crown(16, 4.0f, 1.3f, -.6f), .05f, 2.6f, .008f); m.Shake(.6f); }); m.On(2.05f, () => { m.Sound("spell/Pyroblast/hit", 6); m.Sound("spell/Thunder Clap/cast", 5); m.Slowly(.26f, .18f); m.Shake(1.3f); var g = Flat(m, 0, 0, 10.2f); Post(g, Flame_, 1.8f, 14, 0, 1.7f, 1.8f); Dome(g, Flame_, 5, 0, .5f, 1.4f, from: .1f); Star(g, Light, Vector3.Up * 1.4f, 12); Floor(g, 0, Flame_, 7, 0, .7f, 1.7f); Ripple(m.P(0, 2, 10), 8, .1f, .6f); Light_(m.P(0, 3, 9), Flame_, 7, 26, 1.8f); Scatter(m, m.P(0, 0, 10.4f), 5, 17); });
            m.While(2.05f, 3.6f, k => { m.Shake(.35f * (1 - k)); if (!m.Nth(1)) return; var g = Flat(m, 0, 0, 10.2f); Fires(g, Flame_, Vector3.Up * .4f, 1.0f, 7, 2.6f, 16 * (1 - .4f * k), 1.1f); if (m.Nth(3)) { float a = GD.Randf() * Mathf.Tau, far = 3 + GD.Randf() * 6, high = 6 + 4 * GD.Randf(), long_ = 1.0f + .3f * GD.Randf(), big = .25f + .35f * GD.Randf(); var to = new Vector3(MathF.Sin(a) * far, 0, MathF.Cos(a) * far); var hold = new Node3D(); hold.AddChild(VfxBuild.Instance(VfxBuild.Boulder, VfxBuild.SolidMaterial(0, new(.20f, .09f, .06f), Flame_.Mid, 2.2f), default, Vector3.One * big)); var n = Flat(m, 0, 0, 10.2f); n.Add(hold, 0, long_, null, (x, t) => { x.Node.Position = to * t + Vector3.Up * (1 + 4 * high * t * (1 - t)); x.Node.Rotation = new(t * 9, t * 6, 0); }); At(n, long_, () => { var e = Node(n.ToGlobal(to)); Fires(e, Flame_, Vector3.Up * .2f, .4f, 10, 1.4f, 5, .7f); Floor(e, 3, Ember_, 1.1f, 0, 1.6f, 2); }); } });
        });
        // ── Three beats on the ground, and with every one more of them stand round the hero.
        yield return new("Shaman", "The ancestors' drum", 5.6f, "ReadyUnarmed", "18849 0 7,18849 -4.6 5.2,18849 4.6 5.4,18849 -2.6 8.6,18849 2.7 8.4", $"""
            0.0 s  {One}
            0.50 s H 0 -.30 -.02 r .11 0 -.32 l -.12 0 .18 t 48 0 0 R .30 .92 .12 L -.30 .92 .12 B 0 0 0 N -8 0 0
            0.70 i R .20 .14 .34 L -.20 .14 .34 B 40 0 0
            1.15 s R .32 .98 .08 L -.32 .98 .08 B -6 0 0
            1.35 i R .20 .14 .34 L -.20 .14 .34 B 42 0 0
            1.80 s R .32 1.02 .06 L -.32 1.02 .06 B -10 0 0
            2.00 i R .20 .14 .34 L -.20 .14 .34 B 42 0 0
            2.70 s H 0 -.02 0 r .15 0 -.06 l -.15 0 .08 t 26 26 0 R .24 1.16 -.02 L -.24 1.16 -.02 B -24 0 0 N -26 0 0
            2.95 s B -28 0 0
            3.15 i H 0 -.32 .02 r .15 0 -.30 l -.15 0 .20 t 48 0 0 R .16 .12 .38 L -.16 .12 .38 B 50 0 0 N -10 0 0
            4.1 s  B 46 0 0
            5.0 s  {One}
            """, """
            0.0 154 7 6.0 1.3 .4 48
            0.9 150 12 9.0 1.4 .4 52
            1.9 158 16 11.5 1.5 .6 54
            2.9 170 9 12.0 2.2 .6 58
            3.4 32 18 14.0 1.4 2.4 58
            5.6 34 18 14.0 1.3 2.8 52
            """, m =>
        {
            m.Bare(); (float T, int Many, float R, VfxPalette P)[] beats = [(.70f, 3, 2.9f, Spirit), (1.35f, 5, 3.2f, Storm), (2.00f, 9, 4.6f, Spirit)]; int b = 0; foreach (var x in beats) { var q = x; int nr = b++; m.On(q.T, () => { m.Sound("spell/War Stomp/cast", 3 + nr); m.Say("attack", -4); m.Shake(.4f + .15f * nr); var g = Flat(m, 0, 0, .5f); Floor(g, 0, q.P, 4 + 2 * nr, 0, .7f, 1.5f); Lay(g, 4, q.P, 3 + .9f * nr, 0, 1.0f, 1.2f); Ripple(m.P(0, .4f, .5f), 5 + nr * 2, .08f, .6f); Dust(m.P(0, 0, .7f), 1.8f); foreach (var f in m.Foes) f.Hit(); });
                for (int i = 0; i < q.Many; i++) { int k = i; float a = (k + .5f * nr) * Mathf.Tau / q.Many + nr * .3f, r = q.R; float rx = MathF.Sin(a) * r, rz = MathF.Cos(a) * r, until = 3.75f; Phantom(m, k % 2 == 0 ? q.P : Ember_, q.T + .05f, until - q.T, k % 3 == 2 ? 21026 : 18849, ["EmoteRoar", "BattleRoar", "Ready1H", "ReadyUnarmed", "Stand"], 2.6f + .35f * nr, s => { float c = s + q.T + .05f, hop = 0; foreach (float t in new[] { 1.35f, 2.0f, 3.15f }) if (c < t && c > t - .42f) hop = Math.Max(hop, (t > 3 ? 1.7f : .7f) * MathF.Sin((c - t + .42f) / .42f * Mathf.Pi)); return (rx, -2.8f * (1 - Out(s / .3f)) + hop, rz, Mathf.RadToDeg(a)); }, 1.3f, speed: .8f, solid: .5f); } }
            m.On(2.6f, () => { m.Say("cheer", 5); m.Sound("spell/Battle Shout/cast", 3); m.Sound("spell/Heroism/cast", 4); }); m.On(3.0f, () => { foreach (var f in m.Foes) f.Pose("B -14 0 0 N -10 0 0 R .34 .80 .24 L -.34 .80 .24 H 0 -.08 -.06", .3f); }); m.On(3.15f, () => { m.Say("strong", 5); m.Sound("spell/Thunder Clap/cast", 6); m.Sound("spell/War Stomp/cast", 6); m.Slowly(.34f, .14f); Crash(m, m.P(0, 0, .5f), Spirit, 4.6f, new(.32f, .30f, .34f), 1.5f); var g = Flat(m, 0, 0, .5f); foreach (var (r, d, p) in new[] { (6f, 0f, Storm), (9f, .08f, Spirit), (12f, .16f, Ember_) }) { Floor(g, 0, p, r, d, .9f, 1.6f); Dome(g, p, r * .8f, d, .6f, 1.1f, squash: .5f, from: .1f); } Boulders(g, Stone_, 26, 6.5f, 3, .34f, .1f, 1.4f); Scatter(m, m.P(0, 0, 0), 8, 10); });
        });
        // ── A finger stirs the air, and the air takes everybody along.
        yield return new("Shaman", "The tornado", 5.4f, "Ready1H", "18849 0 8,18849 -2.2 9.2,18849 2.2 9,18849 .4 10.8", $"""
            0.0 s  {One}
            0.45 s R .14 1.10 .14 W .1 1 .2 L -.36 .64 .10 B -8 0 0 N -20 0 0
            0.65 l R -.02 1.12 .06 W -.4 1 0
            0.85 l R .08 1.10 -.10 W 0 1 -.4
            1.05 l R .26 1.08 .02 W .4 1 0
            1.25 l R .10 1.14 .14 W .1 1 .3
            1.42 l R -.04 1.14 .02 W -.4 1 0
            1.59 l R .10 1.12 -.12 W 0 1 -.4
            1.76 l R .26 1.10 .02 W .4 1 0
            1.95 s R .10 1.12 .20 W .1 1 .4 L -.30 .80 .26 B -4 0 0
            2.90 s R .16 1.16 .10 L -.24 1.12 .10 B -16 0 0 N -26 0 0 t 24 24 0
            3.20 s R .14 1.16 -.02 L -.14 1.14 -.02 B -24 0 0 G .14
            3.40 i R .06 .32 .44 W 0 -.3 .95 B 42 0 0 T 10 0 0 H 0 -.26 .04 N -16 0 0 t 0 0 0 l -.14 0 .24 r .15 0 -.22
            4.2 s  B 38 0 0
            4.9 s  {One}
            """, """
            0.0 34 6 5.4 1.4 .4 46
            1.0 28 -8 7.6 2.6 .8 56
            2.0 30 -2 12.0 3.4 5.0 58
            3.1 26 -7 14.0 5.0 5.6 62
            3.6 38 9 13.0 2.2 6.4 58
            5.4 40 13 12.5 1.6 7.0 50
            """, m =>
        {
            Vector3 Eye(float c) => m.P(.5f * MathF.Sin(c * 1.7f), 0, 9 + .4f * MathF.Cos(c * 1.3f)); m.While(.5f, 1.9f, k => { if (!m.Nth(4)) return; var n = Node(m.Hand + m.Way * .6f, m.Yaw); Cut(n, Spirit, .8f + 1.2f * k, 340, 6, 0, .34f, 1.2f, 0, .6f, true); m.Sound("swing/0", 1); }); m.On(.6f, () => m.Sound("spell/Windfury Weapon/cast", 4)); m.On(1.5f, () => { m.Say("attack", 1); m.Sound("spell/Whirlwind/cast", 4); Lay(Flat(m, 0, 0, 9), 5, Spirit, 5, 0, 2.1f, 1.3f); });
            for (int i = 0; i < 9; i++) { int k = i; Rope(m, k % 3 == 0 ? Storm : k % 3 == 1 ? Spirit : Silver, 1.5f + .03f * k, 1.95f, .10f + .05f * (k % 3), (s, q) => { float c = s + 1.5f, grown = Ease(s / .7f), high = 8.5f * grown, y = q * high, r = (.5f + 2.7f * MathF.Pow(q, 1.35f)) * (.4f + .6f * grown) * (.8f + .08f * k % 3), a = k * Mathf.Tau / 9 * 2.1f + q * (5.5f + k % 4) - c * (11 + k % 3); var o = Eye(c); return o + new Vector3(MathF.Sin(a) * r + .5f * MathF.Sin(c * 3 + q * 3) * q, y + .1f, MathF.Cos(a) * r); }, 46, .42f, thin: false); } m.While(1.55f, 3.4f, k => { if (!m.Nth(2)) return; var g = Node(Eye(m.Clock), m.Yaw); for (int z = 0; z < 5; z++) { float q = (z + GD.Randf()) / 5, turn = GD.Randf() * Mathf.Tau, r = .5f + 2.6f * MathF.Pow(q, 1.35f); Mist(g, z % 2 == 0 ? new(.86f, .76f, .68f, .70f) : new(.80f, .84f, .92f, .60f), new Vector3(MathF.Sin(turn) * r, 8.0f * q * Ease(k * 3) + .3f, MathF.Cos(turn) * r), new Vector3(-MathF.Cos(turn), .35f, MathF.Sin(turn)), 14, 3, 7, 1.5f + 1.5f * q, .5f, ring: .3f); } Cut(g, Spirit, 1.4f + GD.Randf() * 1.6f, 330, 8, 0, .3f, .9f, GD.Randf() * 6, .7f, true); m.Shake(.16f); if (m.Nth(4)) Boulders(g, Stone_, 3, 2, 4, .22f, 0, .9f); });
            for (int i = 0; i < 4; i++) { int k = i; m.On(1.85f + .08f * i, () => { var f = m.Foes[k]; var a = f.At; m.Sound("voice/18849/hurt", 0); f.Hit(); f.Pose("B -10 30 0 R .46 .90 .10 L -.46 .86 -.10 r .24 .14 .14 l -.22 .10 -.18 t 30 30 0 S 0 0 0", 1.7f); float start = Mathf.Atan2((a - Eye(m.Clock)).X, (a - Eye(m.Clock)).Z), t0 = m.Clock; f.Led(3.36f - 1.85f - .08f * k, t => { float c = m.Clock, r = Mathf.Lerp((a - Eye(t0)).Length(), 1.5f + .25f * k, Ease(t * 2)), g_ = start - (c - t0) * 8.5f; f.Hold.Basis = new Basis(Vector3.Up, g_) * new Basis(Vector3.Right, .5f * Ease(t * 2)); return Eye(c) + new Vector3(MathF.Sin(g_) * r, Mathf.Lerp(0, 4.4f + 1.1f * (k % 3), Ease(t * 1.1f)), MathF.Cos(g_) * r); }); }); }
            m.On(3.22f, () => { m.Say("strong", 5); m.Sound("swing/2", 6); }); m.Glow(2.9f, .8f, Spirit.Mid, .3f); m.On(3.38f, () => { for (int i = 0; i < 4; i++) { var f = m.Foes[i]; var a = f.At; var to = m.P((i - 1.5f) * 1.3f, 0, 8.4f + .6f * (i % 2)); f.Free(); f.Led(.15f, t => a.Lerp(to, t * t)); } }); m.On(3.53f, () => { m.Sound("spell/Thunder Clap/cast", 6); m.Sound("spell/Slam/hit", 5); m.Slowly(.30f, .15f); foreach (var f in m.Foes) { f.Hold.Basis = Basis.Identity; f.Fall(); } Crash(m, m.P(0, 0, 8.7f), Spirit, 5, new(.34f, .30f, .32f), 1.4f); var g = Flat(m, 0, 0, 8.7f); for (int i = 0; i < 5; i++) Cut(g, Spirit, 3 + i * 1.3f, 358, 0, .04f * i, .5f, 1.5f, .3f + .25f * i, .8f, i % 2 == 0); });
        });
        // ── Arms become wings, and something enormous has the same wings.
        yield return new("Shaman", "The thunderbird", 5.4f, "ReadyUnarmed", "18849 0 9.4,18849 -2.4 10.4,18849 2.4 10.2,18849 0 12.4", $"""
            0.0 s  {One}
            0.50 s H 0 -.22 0 B 28 0 0 N 6 0 0 R .20 .46 .28 L -.20 .46 .28 W 0 1 .1
            1.00 o H 0 .01 0 B -12 0 0 N -16 0 0 R .50 .92 .0 L -.50 .92 .0 t 20 20 0 E .3 .6 -.6 F -.3 .6 -.6
            1.35 s R .44 .56 .06 L -.44 .56 .06 H 0 -.06 0 t 0 0 0
            1.70 s R .48 1.02 -.02 L -.48 1.02 -.02 H 0 .01 0 t 20 20 0
            2.05 s R .44 .56 .06 L -.44 .56 .06 H 0 -.06 0 t 0 0 0
            2.45 s R .42 1.08 -.10 L -.42 1.08 -.10 B -22 0 0 N -26 0 0 H 0 .01 0 t 24 24 0
            2.80 i R .24 .52 .44 L -.24 .52 .44 B 30 0 0 N -10 0 0 H 0 -.18 .08 t 0 0 0 l -.13 0 .30 r .14 0 -.22
            3.8 s  B 24 0 0
            4.8 s  {One}
            """, """
            0.0 26 6 6.0 1.4 .4 48
            1.0 14 -14 9.0 4.4 .2 62
            2.3 20 -15 11.5 6.0 1.4 64
            2.9 34 -4 13.0 4.0 5.4 62
            3.3 40 8 14.0 2.4 7.4 58
            5.4 40 12 13.5 1.7 8.0 50
            """, m =>
        {
            m.Bare(); m.On(.9f, () => { m.Sound("spell/Lightning Shield/cast", 3); m.Sound("voice/18736/aggro", 6); m.Say("attack"); Cloud(Node(m.P(0, 0, 0), m.Yaw), Storm, 10.4f, 4.4f, 2.6f); var g = Flat(m, 0, 0, 0); Lay(g, 4, Storm, 3.4f, 0, 2.4f, 1.1f); }); Phantom(m, Storm, .95f, 2.95f, 18736, ["Fly", "Hover", "Run", "Stand"], 5.2f, s => { float c = s + .95f, up = Out(s / .9f), flap = .5f * MathF.Sin((c - 1.0f) * 9), dive = Math.Clamp((c - 2.55f) / .47f, 0, 1), after = Out((c - 3.02f) / .8f); return (0, Mathf.Lerp(1.2f, 6.4f, up) + flap * (1 - dive) - 5.6f * In(dive) + 9 * after, Mathf.Lerp(-3.5f, -1.0f, up) + 11.4f * dive * dive + 6 * after, 0); }, 1.7f, speed: 1.5f, solid: .55f); foreach (float t in new[] { 1.35f, 2.05f }) m.On(t, () => { m.Sound("swing/2", 5); Mist(Flat(m, 0, 0, 0), new(.6f, .66f, .9f, .4f), Vector3.Up * .2f, Vector3.Right, 180, 26, 11, 2.2f, .8f, ring: 1); m.Shake(.25f); });
            m.While(1.1f, 2.8f, k => { if (!m.Nth(4)) return; var g = Flat(m, 0, 0, 0); float a = GD.Randf() * Mathf.Tau; VfxBuild.Lightning(g, Storm, new Vector3(MathF.Sin(a) * 2.6f, 8.4f, MathF.Cos(a) * 2.6f), new Vector3(MathF.Sin(a + 1) * 2, 6.2f, 1), .16f, 0, .18f, 2.4f, 2); FxLights.Add(m.P(0, 6, 0), Storm.Mid, 3, 14, .1f); }); m.On(2.55f, () => { m.Say("strong", 5); m.Sound("voice/18736/strong", 6); }); m.On(2.4f, () => Floor(Flat(m, 0, 0, 10.2f), 1, Storm, 4.4f, 0, .8f, 1.3f));
            m.While(2.6f, 3.05f, k => { if (!m.Nth(1)) return; var g = Flat(m, 0, 0, -1 + 11.4f * k * k); VfxBuild.Lightning(g, Storm, Vector3.Up * (6 - 5 * k), new Vector3(GD.Randf() * 4 - 2, .1f, -GD.Randf() * 2), .24f, 0, .16f, 2.6f, 2); Streaks(g, Storm, Vector3.Up * (6 - 5 * k), Vector3.Back, 30, 5, 14, 1.2f, .35f, 0); }); m.On(3.02f, () => { m.Sound("spell/Lightning Bolt/hit", 6); m.Sound("spell/Thunder Clap/cast", 6); m.Slowly(.32f, .15f); var g = Flat(m, 0, 0, 10.2f); Crash(m, m.P(0, 0, 10.2f), Storm, 5.4f, new(.28f, .28f, .40f), 1.5f); Struck(g, Storm, default, 4, .5f, 12, 3.0f); foreach (bool left in new[] { false, true }) for (int i = 0; i < 3; i++) Face(g, i == 1 ? Bolt_ : Storm, new(left ? -1.6f : 1.6f, 2.6f, 0), 4.4f - .7f * i, left ? 215 - 16 * i : -35 + 16 * i, .05f * i, .8f, 1.5f, !left, 120, .5f, 10); Feathers(g, Storm, 3, 26, 3); Scatter(m, m.P(0, 0, 9.6f), 9, 9); });
        });
        // ── The shot-put, with a stone that has not cooled down yet.
        yield return new("Shaman", "Shot-put", 4.8f, "ReadyUnarmed", "18849 0 13,18849 -1.8 14.2,18849 1.9 14", $"""
            0.0 s  {One}
            0.45 s R .16 .34 .34 L -.16 .34 .34 B 20 0 0 H 0 -.14 0 W 0 1 0
            0.95 s R .14 .66 .36 L -.14 .66 .36 B 0 0 0 H 0 -.04 0
            1.30 s R .20 .92 .02 L -.30 .90 .20 S 0 140 0 B 24 0 -6 H 0 -.16 0 N 0 0 0
            1.60 s S 0 170 0 B 40 0 0 H .02 -.26 -.02 r .10 0 0 l -.06 .06 -.36 L -.26 .84 .30
            1.85 l J 0 0 1.0 r .10 .03 .08 l -.08 .02 -.34 S 0 160 0
            2.05 l J 0 0 1.8 r .12 0 .10 l -.12 0 -.24 S 0 100 0 B 24 0 0 L -.40 .82 .06
            2.25 i J 0 .15 2.3 S 0 -30 0 B -14 0 0 R .16 1.14 .30 L -.34 .60 -.10 H 0 .03 .04 N -14 0 0 t 40 10 0 r .10 0 -.12 l -.10 0 .14
            2.45 o S 0 -70 0 R .10 .96 .42 J 0 .1 2.5 r .08 .10 -.26
            2.80 s J 0 0 2.6 S 0 -40 0 r .10 .20 -.30 B 16 0 0 R .20 .70 .36
            3.4 s  S 0 0 0 {One} J 0 0 2.6
            """, """
            0.0 40 6 5.2 1.3 .6 46
            1.0 52 4 5.2 1.4 .6 46
            1.7 72 5 6.0 1.4 1.2 48
            2.25 70 3 7.0 1.6 3.0 50
            2.6 34 9 11.5 2.6 7.0 58
            3.2 20 9 13.0 1.9 8.0 56
            4.8 18 11 13.0 1.7 8.0 54
            """, m =>
        {
            m.Bare(); m.On(.4f, () => { m.Sound("spell/Earth Shock/cast", 2); var g = Flat(m, 0, 0, .7f); Floor(g, 3, Flame_, 1.6f, 0, 2.4f, 2.1f); Boulders(g, Flame_, 8, 1.0f, 1.4f, .2f, 0, .9f, 1.4f); m.Shake(.25f); }); Vector3 Held(float c) => c < 1.0f ? m.Hand.Lerp(m.Off, .5f) + Vector3.Down * .06f : (m.Hand.Lerp(m.Off, .5f) + Vector3.Down * .06f).Lerp(m.Hand + Vector3.Up * .22f, Ease((c - 1.0f) / .25f)); Vector3 let = default; Vector3 Fly(float t) => (let == default ? let = m.Hand + Vector3.Up * .2f : let).Lerp(m.P(0, .4f, 13.2f), t) + Vector3.Up * 3.4f * MathF.Sin(t * Mathf.Pi); m.On(2.25f, () => let = m.Hand + Vector3.Up * .2f);
            Lead(m, .45f, 2.40f, () => Rock(Flame_, .42f, 2.3f), s => { float c = s + .45f; return Put(c < 2.25f ? Held(c) : Fly(Math.Min(1, (c - 2.25f) / .58f)), new Basis(Vector3.One.Normalized(), s * (c < 2.25f ? 2 : 11)), Out(s / .4f) * (1 + .5f * Ease((c - 2.25f) / .3f))); }, Flame_, .9f); m.While(.5f, 2.83f, k => { if (!m.Nth(2)) return; float c = m.Clock; var at = c < 2.25f ? Held(c) : Fly(Math.Min(1, (c - 2.25f) / .58f)); var n = Free(at); Fires(n, Flame_, default, .22f, c < 2.25f ? 2 : 6, c < 2.25f ? .6f : 1.5f, .7f, .45f); FxLights.Add(at, Flame_.Mid, c < 2.25f ? 1.8f : 4, 9, .12f); });
            m.On(1.75f, () => { m.Sound("step/human-male", 2); Dust(m.Feet, 1.2f); }); m.On(2.05f, () => { Dust(m.Feet, 1.4f); m.Shake(.2f); }); m.On(2.15f, () => m.Say("strong", 5)); m.On(2.25f, () => { m.Sound("swing/2", 5); m.Sound("spell/Fireball/cast", 4); var n = Node(m.Hand, m.Yaw); Star(n, Flame_, default, 4); Ripple(m.Hand, 3, .06f, .4f); m.Shake(.4f); }); m.On(2.0f, () => Floor(Flat(m, 0, 0, 13.4f), 1, Flame_, 3.6f, 0, .9f, 1.2f));
            m.On(2.83f, () => { m.Sound("spell/Pyroblast/hit", 6); m.Sound("spell/Thunder Clap/cast", 5); m.Slowly(.30f, .15f); Crash(m, m.P(0, 0, 13.4f), Flame_, 4.6f, new(.30f, .20f, .15f), 1.4f); var g = Flat(m, 0, 0, 13.4f); Fires(g, Flame_, Vector3.Up * .2f, 2.8f, 50, 2.2f, 10, 1.1f); Dome(g, Flame_, 4.6f, 0, .5f, 1.4f, from: .1f); Scatter(m, m.P(0, 0, 13), 8, 9); });
        });
    }
    static readonly VfxPalette VfxPaletteMoon = new(new(.96f, .98f, 1), new(.74f, .84f, 1), new(.30f, .40f, .80f));
}
