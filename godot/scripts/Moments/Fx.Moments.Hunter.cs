using Arpg.Client.Vfx;
using Godot;
namespace Legends;

public static partial class Fx
{
    const string Draw_ = "L -.02 .80 .58 R .20 .84 .20 T 0 40 0 B 0 8 0 N 0 -44 0 H 0 -.07 0 r .15 0 -.22 l -.13 0 .22 W 0 1 .1 t 0 0 0", Drawn = "L -.02 .82 .60 R .28 .86 -.20 T 0 58 0 B -2 12 0 N 0 -62 0 H 0 -.12 -.04 r .16 0 -.28 l -.14 0 .24 W 0 1 .1 t 0 0 0", Loosed = "L -.04 .80 .58 R .46 .82 -.26 T 0 64 0 B -4 12 0 N 0 -64 0 H 0 -.10 -.02 r .16 0 -.28 l -.14 0 .24 t 0 0 0", Skyward = "L -.04 1.18 .34 R .22 .84 .02 T 0 44 0 B -18 8 0 N -30 -30 0 H 0 -.08 0 r .15 0 -.20 l -.13 0 .22 t 0 0 0", Call_ = "R .34 .96 .44 L -.24 .62 .10 T 0 -10 0 B 8 0 0 N 0 6 0 H 0 -.06 .04 r .14 0 -.20 l -.12 0 .20 t 0 0 0", Horn = "L -.05 .92 .20 R .05 .92 .22 B -14 0 0 N -24 0 0 T 0 0 0 H 0 0 0 r .13 0 -.08 l -.13 0 .12 t 0 0 0";
    /// <summary>An arrow flies from one place to another, and something happens where it arrives.</summary>
    static void Loose_(Moment m, VfxPalette p, float tall, float when, float time, Func<Vector3> from, Func<Vector3> to, Action? lands = null, float arc = 0, float stays = 0, float tail = .4f, float glow = 2)
    {
        Vector3 a = default; m.On(when, () => a = from()); Lead(m, when, time + stays, () => (Arrow_(p, tall, glow), null), s => { float k = Math.Min(1, s / time); Vector3 At(float q) => a.Lerp(to(), q) + Vector3.Up * MathF.Sin(q * Mathf.Pi) * arc; var way = At(Math.Min(1, k + .03f)) - At(Math.Max(0, k - .03f)); float shiver = k >= 1 ? MathF.Exp(-(s - time) * 14) * MathF.Sin((s - time) * 80) * .10f : 0; return new Transform3D(Along(way) * new Basis(Vector3.Right, shiver), At(k) - way.Normalized() * tall * (k >= 1 ? .34f : .45f)); }, p, tail); if (lands is not null) m.On(when + time, lands);
    }
    /// <summary>A bow as tall as a man, in the left hand, with a string that goes back to the right.</summary>
    static void Great(Moment m, VfxPalette p, float tall, float from, float to, float looses, Func<float, float>? pull = null)
    {
        Wield(m, Stars, p, tall, from, to, .5f, 1.9f, () => (m.Off, (Vector3.Up + m.Right * .12f).Normalized()), .3f); Vector3 End(int q) => m.Off + (Vector3.Up + m.Right * .12f).Normalized() * tall * .47f * q - m.Front * tall * .10f; foreach (int q in new[] { -1, 1 }) { int z = q; Rope(m, p, from + .2f, to - from - .2f, .035f, (s, t) => { float c = from + .2f + s; var hold = c < looses ? m.Hand : End(-1).Lerp(End(1), .5f) + m.Front * .3f * MathF.Exp(-(c - looses) * 9) * MathF.Sin((c - looses) * 90); return End(z).Lerp(hold, t); }, 8, 2.6f, false, false); }
        Lead(m, from + .25f, looses - from - .25f, () => (Arrow_(p, tall * .72f, 2.2f), null), s => { var way = (m.Off - m.Hand).Normalized(); return new Transform3D(Along(way) * Basis.FromScale(Vector3.One * Math.Max(.05f, Out(s / .3f))), m.Hand + way * tall * .34f); }); m.While(from + .2f, looses, k => { if (!m.Nth(2)) return; var at = m.Off; Star(Node(at), p, default, 1 + 2.2f * k); FxLights.Add(at, p.Mid, 2 + 2 * k, 6 + 4 * k, .1f); float a = GD.Randf() * Mathf.Tau; var way = new Vector3(MathF.Sin(a), GD.Randf() * 1.2f - .5f, MathF.Cos(a)) * 3; Streaks(Node(at + way), p, default, m.At - m.At - way, 8, 2, 9, .5f, .3f, 0); });
    }
    static IEnumerable<Moment> Hunters()
    {
        // ── The bow of a star, drawn once. The arrow does not stop.
        yield return new("Hunter", "The star's arrow", 3.4f, "ReadyBow", "18849 0 14", $"""
            0.0 s  {Draw_}
            0.45 s {Draw_} L .04 .66 .50 R .16 .62 .30 H 0 -.12 0
            0.80 s {Draw_}
            1.70 s {Drawn}
            1.88 s {Drawn} R .30 .87 -.26 H 0 -.14 -.05
            1.94 o {Loosed}
            2.5 s  {Loosed} H 0 -.06 0
            3.3 s  {Draw_} L -.10 .60 .30 R .20 .60 .10
            """, """
            0.0 118 6 5.4 1.3 .4 44
            1.4 104 4 6.2 1.4 1.4 44
            1.9 70 5 7.2 1.4 4.0 50
            2.2 30 8 9.6 1.6 10 54
            3.4 36 9 9.6 1.5 11 48
            """, m =>
        {
            Walk(m); m.Bare(); m.On(.3f, () => { m.Say("attack", -5); m.Sound("spell/Arcane Shot/pre", 4); m.Sound("spell/Starfire/pre", 2); }); Great(m, Gold, 4.4f, .35f, 2.5f, 1.92f); m.On(1.2f, () => { m.Sound("spell/Arcane Explosion/cast", -2); Floor(Flat(m, 0, 0, 0), 1, Gold, 2.6f, 0, .8f, 1.4f); }); m.On(1.86f, () => m.Say("strong", 4));
            m.On(1.93f, () => { m.Sound("spell/Aimed Shot/cast", 6); m.Sound("spell/Aimed Shot/fly", 7); m.Sound("spell/Thunder Clap/cast", 3); m.Shake(1.1f); var n = Node(m.Off, m.Yaw); Star(n, Gold, default, 8); Dome(n, Gold, 2.6f, 0, .4f, 1.4f, from: .1f); Ripple(m.Off, 4.5f, .09f, .5f); var g = Flat(m, 0, 0, 0); Floor(g, 0, Gold, 5, 0, .6f, 1.7f); Dust(m.Feet, 2.4f); float far = m.Clear(40); for (int i = 0; i < 9; i++) { float z = 1.4f + far / 9 * i; Cut(Flat(m, 0, 0, z), i % 2 == 0 ? Gold : Dawn, 1.5f - .06f * i, 358, 0, .014f * i, .5f, 1.5f, 1.25f, .62f, i % 2 == 1, 90); Floor(Flat(m, 0, 0, z), 3, Gold, 1.4f, .014f * i, 1.7f, 1.6f); Mist(Flat(m, 0, 0, z), new(.62f, .5f, .4f, .45f), Vector3.Up * .2f, Vector3.Up, 70, 7, 5, 1.7f, .9f, .014f * i); } });
            Loose_(m, Gold, 4.2f, 1.93f, .17f, () => m.Off, () => m.P(0, 1.25f, m.Clear(40) - .5f), () => { var at = m.P(0, 1.25f, m.Clear(40) - .5f); Crash(m, at with { Y = Grounded(at).Y }, Gold, 3.4f, new(.34f, .26f, .18f), .5f); Star(Free(at), Gold, default, 8); }, 0, .6f, 1.4f, 2.6f); Ray(m, Gold, 1.93f, .55f, .8f, () => m.P(0, 1.25f, 1), () => m.P(0, 1.25f, m.Clear(40) - .5f), 2.4f); Ray(m, Light, 1.93f, .34f, 1.7f, () => m.P(0, 1.25f, 1), () => m.P(0, 1.25f, m.Clear(40) - .5f), .9f);
            m.On(1.98f, () => { m.Slowly(.24f, .17f); var a = m.Foe.Chest; var n = Node(a, m.Yaw); Star(n, Gold, default, 6); Streaks(n, Gold, default, Vector3.Forward, 40, 50, 24, 1.1f, .45f, 4); Blood(a, m.Ahead, 30); m.Foe.Fling(m.D(new(0, 7, 14)), new(6, 0, 1)); });
        });
        // ── The horn sounds, and everything with hooves and teeth comes.
        yield return new("Hunter", "The stampede", 4.6f, "ReadyBow", "18849 0 9", $"""
            0.0 s  {Draw_} L -.10 .60 .30 R .20 .60 .10 T 0 0 0 N 0 0 0
            0.45 s {Horn} H 0 -.14 0 B 12 0 0
            0.80 s {Horn}
            1.45 s {Horn} B -18 0 0 N -30 0 0
            1.75 i {Call_} R .20 .94 .56
            2.4 s  {Call_} R .20 .90 .54
            4.0 s  {Draw_} L -.10 .60 .30 R .20 .60 .10
            """, """
            0.0 34 7 6.2 1.4 .6 48
            1.0 24 9 8.2 1.7 1.2 52
            1.9 16 15 12.0 2.2 3.2 58
            3.0 20 16 13.6 2.0 7.0 60
            4.6 26 13 12.6 1.6 7.4 54
            """, m =>
        {
            Walk(m); m.On(.75f, () => { m.Sound("voice/19585/aggro", 5); m.Sound("spell/Battle Shout/cast", 4); m.Say("strong", 0); var n = Node(m.Body + Vector3.Up * .6f, m.Yaw); for (int i = 0; i < 3; i++) Dome(n, Amber, 2.6f + 1.3f * i, .12f * i, .7f, 1.0f, from: .1f); Floor(Flat(m, 0, 0, 0), 0, Amber, 6, 0, .7f, 1.2f); }); m.While(1.1f, 3.9f, k => { if (m.Nth(5)) { m.Shake(.16f + .2f * MathF.Sin(k * Mathf.Pi)); m.Sound("voice/19585/step", 3); } }); m.On(1.7f, () => m.Say("charge", 5));
            void Row_(float start, float end, (int Display, float R, float Tall, float Late)[] who, VfxPalette p)
            {
                float Z(float c, float late) => Mathf.Lerp(-6.5f, 18.5f, (c - start + .12f) / (end - start + .12f)) - late; for (int i = 0; i < who.Length; i++) { var w = who[i]; int k = i; float born = start - .28f; Phantom(m, k % 2 == 0 ? p : Ember_, born, end + .25f - born, w.Display, ["Run", "Walk"], w.Tall, s => (w.R, .10f * MathF.Abs(MathF.Sin((born + s) * 11 + k)), Z(born + s, w.Late), 0), 1.25f, speed: 1.9f, solid: .9f); }
                m.While(start - .1f, end + .1f, q => { if (!m.Nth(1)) return; var w = who[(int)(GD.Randi() % who.Length)]; var g = Flat(m, w.R + GD.Randf() - .5f, 0, Z(m.Clock, w.Late) - 1); Mist(g, new(.60f, .46f, .32f, .55f), Vector3.Up * .3f, Vector3.Back + Vector3.Up * .8f, 50, 4, 4, 2.3f, 1.0f); if (m.Nth(3)) { Boulders(g, Stone_, 3, .8f, 1.5f, .24f, 0, .9f); Floor(g, 3, Amber, 1.6f, 0, 1.4f, 1.1f); } });
                float far = 9, hits = start + (far - 1.4f + 6.5f) / 25 * (end - start); m.On(hits, () => { m.Sound("spell/Charge/hit", 5); m.Sound("voice/19585/attack", 4); var a = m.Foe.Chest; var n = Node(a, m.Yaw); Star(n, p, default, 5.5f); Dome(n, p, 2.4f, 0, .42f, 1.3f, from: .1f); Streaks(n, p, default, Vector3.Forward + Vector3.Up * .4f, 60, 50, 20, 1, .45f, 6); Blood(a, m.Ahead, 18); m.Shake(.7f); m.Foe.Hit(); });
            }
            Row_(1.95f, 3.1f, [(20007, -5.6f, 2.3f, .8f), (616, -3.3f, 2.4f, 0), (20007, -1.1f, 2.5f, .5f), (616, 1.2f, 2.4f, .2f), (20007, 3.3f, 2.4f, .9f), (616, 5.6f, 2.3f, .3f)], Amber); Row_(2.5f, 3.7f, [(19585, -4.2f, 2.1f, .6f), (19585, -.3f, 2.6f, 0), (19585, 3.9f, 2.2f, .8f)], Gold);
            m.On(3.02f, () => { m.Slowly(.2f, .2f); m.Foe.Fling(m.D(new(1, 9, 11)), new(6, 1, 2)); });
        });
        // ── One arrow goes up. The sky sends them all back.
        yield return new("Hunter", "Rain of arrows", 4.7f, "ReadyBow", "18849 0 10", $"""
            0.0 s  {Draw_}
            0.50 s {Skyward}
            1.28 s {Skyward} R .28 .74 -.10 B -26 8 0
            1.36 o {Skyward} R .48 .70 -.20 B -24 8 0
            1.90 s {Draw_} L -.08 .66 .40 R .26 .60 .10
            2.4 s  L -.10 .60 .30 R .20 .60 .10 T 0 0 0 N 0 0 0
            4.4 s  {Draw_} L -.10 .60 .30 R .20 .60 .10 T 0 0 0 N 0 0 0
            """, """
            0.0 60 6 5.8 1.4 .4 46
            1.2 44 -10 7.4 2.6 1.0 56
            1.9 30 -6 10.6 5.0 5.6 62
            2.6 28 8 12.0 3.0 8.4 58
            3.8 30 12 12.0 2.0 9.0 56
            4.7 34 12 11.0 1.6 8.6 50
            """, m =>
        {
            Walk(m); Vector3 Spot(float r = 0, float f = 0) => m.P(r, 0, 10 + f); m.On(.4f, () => { m.Say("attack", -5); m.Sound("spell/Volley/pre", 3); }); m.While(.6f, 1.34f, k => { if (m.Nth(2)) { Star(Node(m.Off + Vector3.Up * .5f), Gold, default, 1 + 1.6f * k); FxLights.Add(m.Off, Gold.Mid, 2.4f, 7, .1f); } }); Loose_(m, Gold, 2.4f, 1.34f, .42f, () => m.Off, () => m.P(0, 15, 7), null, 0, 0, .8f, 2.6f);
            m.On(1.34f, () => { m.Sound("spell/Aimed Shot/cast", 5); m.Sound("spell/Multi-Shot/cast", 4); var n = Node(m.Off, m.Yaw); Star(n, Gold, default, 5); Dome(n, Gold, 1.8f, 0, .36f, 1.3f, from: .1f); m.Shake(.35f); Floor(Flat(m, 0, 0, 0), 0, Gold, 3, 0, .45f, 1.3f); }); m.On(1.74f, () => { m.Sound("spell/Arcane Explosion/cast", 3); Heaven(Node(Spot(), m.Yaw), Gold, 12, 5, 2.3f); Lay(Node(Spot(), m.Yaw), 4, Gold, 4.6f, 0, 1.9f, 1.1f); FxLights.Add(Spot() + Vector3.Up * 9, Gold.Mid, 5, 18, .8f); });
            for (int i = 0; i < 46; i++) { int k = i; float t = 2.02f + .03f * k; m.On(t, () => { float a = k * 2.4f + GD.Randf() * .5f, r = 4.2f * MathF.Sqrt((k * 7 % 46 + .5f) / 46); var g = Node(Grounded(Spot(MathF.Sin(a) * r, MathF.Cos(a) * r)), m.Yaw); Falling(g, k % 3 == 0 ? Lime : Gold, default, 2.0f + .5f * GD.Randf(), 0, .13f, 1.75f - .02f * k, 8 + GD.Randf() * 16, GD.Randf() * 360); if (k % 3 == 0) m.Sound("shoot", -4); if (k % 5 == 0) m.Sound("hit/7/plate", -6); m.Shake(.12f); }); } m.While(2.1f, 3.4f, k => { if (m.Nth(6)) { m.Foe.Hit(); Blood(m.Foe.Chest, Vector3.Down, 5); Star(Node(m.Foe.Chest), Gold, default, 1.8f); } });
            m.On(3.42f, () => m.Sound("spell/Aimed Shot/fly", 7)); Lead(m, 3.42f, 1.15f, () => (Arrow_(Dawn, 7, 2.4f), null), s => { float k = Math.Min(1, s / .22f), sink = Ease((s - .9f) / .25f) * 4; return Put(Spot() + Vector3.Up * (2.2f + 16 * (1 - k) - sink) + m.Ahead * -2.4f * (1 - k), Vector3.Down * 7 + m.Ahead); }, Dawn, 1.6f);
            m.On(3.64f, () => { m.Sound("spell/Thunder Clap/cast", 6); m.Sound("spell/Aimed Shot/hit", 6); m.Slowly(.28f, .16f); Crash(m, Spot(), Gold, 4.6f, new(.34f, .26f, .18f), 1.2f); var g = Node(Spot(), m.Yaw); Post(g, Gold, .9f, 13, 0, .5f, 1.5f); for (int i = 0; i < 12; i++) { float a = i * Mathf.Tau / 12; var fly = Arrow_(Gold, 1.7f); var way = new Vector3(MathF.Sin(a), 1.5f, MathF.Cos(a)); g.Add(fly, 0, .9f, null, (x, t) => { x.Node.Position = way * (1 + 9 * t) + Vector3.Down * 14 * t * t; x.Node.Rotation = new(t * 11 + a, a, t * 7); }); } m.Foe.Fling(m.D(new(0, 9, 5)), new(5, 0, 2)); });
        });
        // ── He only points. What stands up behind them has been there all along.
        yield return new("Hunter", "The great bear", 3.6f, "ReadyBow", "18849 0 5.5", $"""
            0.0 s  {Draw_} L -.10 .60 .30 R .20 .60 .10 T 0 0 0 N 0 0 0
            0.35 s R .10 .98 .20 L -.24 .60 .10 N -8 0 0
            0.72 i {Call_}
            1.6 s  {Call_} R .30 .92 .48
            2.05 s R .30 1.16 .10 B -10 0 0 N -14 0 0 H 0 0 0
            2.38 i R .20 .50 .50 B 24 0 0 H 0 -.14 .08 N -6 0 0
            3.4 s  {Draw_} L -.10 .60 .30 R .20 .60 .10 T 0 0 0 N 0 0 0
            """, """
            0.0 58 7 5.6 1.4 .8 46
            .9 44 2 8.0 2.0 3.6 52
            1.8 38 -2 9.6 2.6 4.8 56
            2.5 36 6 10.4 2.2 5.2 56
            3.6 38 10 9.0 1.6 5.0 50
            """, m =>
        {
            Walk(m); m.On(.35f, () => m.Sound("spell/Kill Command/cast", 4)); m.On(.4f, () => { m.Say("attack!", 3); m.Sound("spell/Bestial Wrath/cast", 3); }); m.On(.7f, () => { m.Sound("voice/9492/aggro", 7); var g = Node(m.Foe.At + m.Ahead * 2, m.Yaw); Floor(g, 0, Amber, 4, 0, .6f, 1.5f); Floor(g, 3, Amber, 3, 0, 2, 1.5f); Boulders(g, Stone_, 12, 1.8f, 2.4f, .3f, 0, 1.2f); m.Shake(.5f); });
            float Up_(float c) => .55f * Out((c - .7f) / .3f) + 1.6f * Ease((c - 2.0f) / .22f) * (1 - In((c - 2.25f) / .15f)); float Lean(float c) => 8.3f - 1.0f * (MathF.Exp(-MathF.Pow((c - 1.12f) * 7, 2)) + MathF.Exp(-MathF.Pow((c - 1.62f) * 7, 2))) - 1.8f * In((c - 2.2f) / .2f); Phantom(m, Amber, .66f, 2.6f, 9492, ["AttackUnarmed", "Attack1H", "Stand"], 5.0f, s => { float c = .66f + s; return (0, Up_(c) - 3.2f * (1 - Out(s / .3f)), Lean(c), 180); }, 1.35f, speed: 1.35f, solid: .9f);
            foreach (var (t, roll, back) in new[] { (1.12f, 36f, false), (1.62f, -40f, true) }) m.On(t, () => { m.Sound("voice/9492/attack", 6); m.Sound("spell/Maul/hit", 6); m.Sound("spell/Rend/hit", 3); m.Slowly(.1f, .35f); var a = m.Foe.Chest; var n = Node(a + Vector3.Up * .2f, m.Yaw); Paw(n, Amber, Gore, default, 3.2f, roll, 0, back, .6f); Star(n, Amber, default, 6); Dome(n, Amber, 2.4f, 0, .4f, 1.3f, from: .1f); Blood(a, m.Right * (back ? 1 : -1), 24); Floor(Node(m.Foe.At, m.Yaw), 0, Amber, 4.4f, 0, .5f, 1.5f); FxLights.Add(a, Amber.Mid, 4.4f, 10, .4f); Ripple(a, 4, .06f, .45f); m.Shake(.7f); m.Foe.Hit(); });
            m.On(2.05f, () => m.Sound("voice/9492/strong", 8)); m.On(2.39f, () => { m.Say("strong", 4); m.Sound("spell/Thunder Clap/cast", 6); m.Sound("spell/Maul/hit", 7); m.Slowly(.28f, .16f); Crash(m, m.P(0, 0, 5.7f), Amber, 4.4f, new(.34f, .25f, .16f), 1.2f); var n = Node(m.Foe.Chest, m.Yaw); foreach (int q in new[] { -1, 1 }) Paw(n, Amber, Gore, new(q * .9f, .4f, 0), 3.4f, 84 * q, 0, q < 0, .7f); Blood(m.Foe.Chest, Vector3.Down, 40); m.Foe.Fling(m.D(new(0, 9, -6)), new(-5, 0, 2)); });
        });
        // ── The wyvern takes him up, and where its shadow falls, fire falls too.
        yield return new("Hunter", "On wings", 4.6f, "ReadyBow", "18849 0 9", $"""
            0.0 s  {Draw_} L -.10 .60 .30 R .20 .60 .10 T 0 0 0 N 0 0 0
            0.35 s {Horn}
            0.68 i H 0 -.26 0 B 24 0 0 R .24 .40 .20 L -.24 .40 .20 N -10 0 0
            1.0 o  H 0 0 0 r .26 .22 .06 l -.26 .22 .10 B 10 0 0 t 30 30 0 L -.04 .56 .52 R .20 .66 .10
            1.8 s  L -.06 .34 .56 R .26 .74 -.10 T 0 40 0 B 26 0 0 N 10 -30 0
            2.9 s  L -.06 .30 .58 R .30 .76 -.16
            3.0 o  R .46 .70 -.20
            3.4 s  T 0 0 0 N 0 0 0 B 10 0 0 L -.20 .60 .30 R .22 .60 .20
            3.75 i {Low_}
            4.5 s  {Draw_} L -.10 .60 .30 R .20 .60 .10 T 0 0 0 N 0 0 0
            """, """
            0.0 50 7 6.0 1.4 .6 48
            1.0 54 -6 8.6 3.0 1.0 56
            1.9 58 4 11.4 4.2 3.6 60
            2.9 46 10 13.4 3.6 7.6 60
            3.5 40 12 13.0 2.4 9.4 56
            4.6 40 12 11.0 1.6 10.4 50
            """, m =>
        {
            Walk(m); m.On(.35f, () => { m.Say("charge", 2); m.Sound("voice/20964/aggro", 5); }); m.On(.95f, () => { m.Sound("spell/Shadowstep/cast", 6); Mist(Flat(m, 0, 0, 0), new(.6f, .48f, .36f, .5f), Vector3.Up * .2f, Vector3.Right, 180, 30, 9, 2, .9f, ring: 1); m.Shake(.3f); }); Vector3 Rider() => m.Run is { } ? m.Feet : m.Feet; Phantom(m, Leaf, .62f, 3.15f, 20964, ["Run", "Fly", "Stand"], 4.2f, s => { float c = .62f + s; var at = Rider() - m.At; float away = Ease((c - 3.15f) / .55f); return (at.Dot(m.Right) + away * 3, at.Y - 1.35f + 9 * away - 2.2f * (1 - Out(s / .35f)), at.Dot(m.Ahead) - .3f + 7 * away, 0); }, 1.3f, speed: 1.6f, solid: .9f); m.While(1.0f, 3.3f, k => { if (m.Nth(12)) m.Sound("spell/Shadowstep/cast", 3); if (m.Nth(3)) Motes(Node(m.Feet), Leaf, 1.4f, 3, 1.2f, .4f, .26f, 7); });
            for (int i = 0; i < 5; i++) { int k = i; float t = 1.85f + .16f * k, z = 2.5f + 1.76f * k; Loose_(m, Flame_, 1.8f, t - .13f, .13f, () => m.Off, () => m.P(0, .2f, z), () => { var g = Flat(m, 0, 0, z); Star(g, Flame_, Vector3.Up * .5f, 5); Dome(g, Flame_, 2.1f, 0, .4f, 1.3f, from: .1f); Fires(g, Flame_, Vector3.Up * .2f, 1.0f, 20, 1.6f, 9, .75f); Floor(g, 3, Flame_, 2.2f, 0, 2.2f, 1.7f); Floor(g, 0, Flame_, 3.4f, 0, .5f, 1.5f); Shards(g, Ember_, Vector3.Up * .3f, Vector3.Up, 70, 14, 10, .22f, .8f, 14); FxLights.Add(g.Position + Vector3.Up, Flame_.Mid, 4, 9, .4f); m.Shake(.35f); m.Sound("spell/Fire Blast/hit", 3); }, 0, 0, .5f, 2.4f); m.On(t - .13f, () => m.Sound("shoot", 2)); }
            m.On(2.75f, () => { m.Say("strong", 4); Lay(Flat(m, 0, 0, 9.2f), 4, Flame_, 4.2f, 0, .4f, 1.4f); }); Loose_(m, Dawn, 3.6f, 2.8f, .19f, () => m.Off, () => m.P(0, .3f, 9.2f), null, 0, .3f, 1.1f, 2.8f); m.On(2.8f, () => m.Sound("spell/Aimed Shot/cast", 6)); m.On(2.99f, () => { m.Sound("spell/Pyroblast/hit", 6); m.Sound("spell/Thunder Clap/cast", 5); m.Slowly(.26f, .17f); Crash(m, m.P(0, 0, 9.2f), Flame_, 4.6f, new(.30f, .20f, .15f), 1.2f); var g = Flat(m, 0, 0, 9.2f); Fires(g, Flame_, Vector3.Up * .3f, 2.4f, 50, 2.2f, 12, 1); Post(g, Flame_, 1.0f, 10, 0, .45f, 1.4f); m.Foe.Fling(m.D(new(0, 9, 7)), new(5, 0, 2)); });
        });
        // ── A trap that is only a disc, and the block of ice that jumps out of it.
        yield return new("Hunter", "The ice trap", 4.0f, "ReadyBow", "18849 0 7.5", $"""
            0.0 s  {Draw_} L -.10 .60 .30 R .20 .60 .10 T 0 0 0 N 0 0 0
            0.40 s {CutL} R .44 .46 -.24 H 0 -.24 -.04 B 24 10 0
            0.95 i R .10 .30 .56 T 0 -24 0 B 34 0 0 H 0 -.26 .08
            1.40 s {Draw_}
            2.10 s {Drawn}
            2.17 o {Loosed}
            2.27 s {Drawn}
            2.34 o {Loosed}
            2.44 s {Drawn}
            2.51 o {Loosed}
            2.95 s {Drawn} H 0 -.16 -.05 R .30 .87 -.26
            3.04 o {Loosed}
            3.9 s  {Draw_} L -.10 .60 .30 R .20 .60 .10 T 0 0 0 N 0 0 0
            """, """
            0.0 44 7 5.8 1.4 .6 46
            1.0 34 5 7.6 1.3 3.4 50
            1.7 28 5 9.6 1.7 5.4 52
            2.6 24 5 10.0 1.8 6.0 52
            3.2 30 7 10.4 1.9 7.0 56
            4.0 34 10 10.0 1.6 7.0 50
            """, m =>
        {
            Walk(m); m.On(.3f, () => m.Say("attack", -5)); Vector3 from = default; m.On(.93f, () => { from = m.Hand; m.Sound("swing/0", 3); }); Lead(m, .93f, .50f, () => { var h = new Node3D(); void P(Mesh q, Material mt, Vector3 at, Vector3 s) { var x = VfxBuild.Instance(q, mt, at, s); x.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; h.AddChild(x); } P(VfxBuild.Plate, VfxBuild.SolidMaterial(0, new(.26f, .28f, .32f), Ice_.Mid, .6f), default, new(.42f, .10f, .42f)); P(VfxBuild.Ball, VfxBuild.SolidMaterial(0, Ice_.Mid, Ice_.Hot, 2.8f), Vector3.Up * .07f, Vector3.One * .17f); for (int i = 0; i < 6; i++) { float a = i * Mathf.Tau / 6; P(VfxBuild.Cone, VfxBuild.SolidMaterial(0, Frozen, Ice_.Mid, 1), new Vector3(MathF.Sin(a) * .42f, .14f, MathF.Cos(a) * .42f), new(.05f, .24f, .05f)); } return (h, null); }, s => { float k = s / .50f; return Put(from.Lerp(m.P(0, .08f, 7.5f), k) + Vector3.Up * MathF.Abs(MathF.Sin(k * Mathf.Pi * 1.5f)) * .7f * (1 - k), new Basis(Vector3.Up, s * 16)); }, Ice_, .4f);
            m.On(1.43f, () => { m.Sound("spell/Freezing Trap/hit", 6); m.Sound("spell/Frost Nova/cast", 5); m.Slowly(.12f, .3f); m.Shake(.7f); var g = Node(m.Foe.At, m.Yaw); VfxBuild.Shell(g, Ice_, Vector3.Up * 1.25f, 1.95f, 0, 1.72f, 1.9f, ice: true); VfxBuild.Spikes(g, 1, Frozen, Ice_.Mid, 1.2f, Crown(9, 1.15f, 3.0f, .22f), 0, 1.72f, .008f, outward: true); VfxBuild.Spikes(g, 1, Frozen, Ice_.Mid, 1.1f, Crown(15, 2.2f, 1.9f, .5f), .04f, 1.72f, .008f, outward: true); Floor(g, 2, Ice_, 4, 0, 3, 1.6f); Floor(g, 0, Ice_, 5, 0, .6f, 1.6f); Dome(g, Ice_, 2.8f, 0, .5f, 1.3f, from: .1f); Star(g, Ice_, Vector3.Up * 1.2f, 6); Mist(g, new(.82f, .93f, 1, .5f), Vector3.Up * .3f, Vector3.Up, 80, 30, 5, 2.2f, 1.4f, ring: 1.4f); m.Foe.Freeze(true); m.Foe.Body.Tint(new(.55f, .8f, 1, .55f)); FxLights.Add(m.Foe.Chest, Ice_.Mid, 4, 10, .6f); });
            for (int i = 0; i < 3; i++) { int k = i; float t = 2.25f + .17f * k; m.On(t - .08f, () => m.Sound("shoot", 3)); Vector3 To() => m.Foe.Chest - m.Ahead * .9f + m.Right * (k - 1) * .5f + Vector3.Up * (.5f - .4f * k); Loose_(m, Gold, 1.7f, t - .08f, .08f, () => m.Off, To, () => { var n = Node(To(), m.Yaw); Star(n, Ice_, default, 3.4f); Shards(n, Ice_, default, Vector3.Back + Vector3.Up * .5f, 70, 18, 8, .26f, .7f, 12); Floor(Node(m.Foe.At, m.Yaw), 2, Ice_, 2.4f, 0, .8f, 1.3f); m.Sound("spell/Frostbolt/hit", 3); m.Shake(.25f); }, 0, 3.12f - t, .3f, 2); }
            m.While(2.7f, 3.04f, k => { if (m.Nth(2)) { Star(Node(m.Off), Gold, default, 1 + 2.6f * k); FxLights.Add(m.Off, Gold.Mid, 3.4f, 8, .1f); } }); m.On(3.03f, () => { m.Say("strong", 5); m.Sound("spell/Aimed Shot/cast", 6); m.Shake(.4f); }); Loose_(m, Dawn, 3.0f, 3.03f, .09f, () => m.Off, () => m.Foe.Chest, null, 0, 0, 1.2f, 2.8f); Ray(m, Gold, 3.04f, .3f, .5f, () => m.Off, () => m.Foe.Chest, 2);
            m.On(3.12f, () => { m.Sound("spell/Frost Nova/hit", 6); m.Sound("spell/Aimed Shot/hit", 6); m.Sound("spell/Thunder Clap/cast", 3); m.Slowly(.28f, .15f); m.Shake(1.1f); m.Foe.Freeze(false); m.Foe.Body.Tint(default); var a = m.Foe.Chest; var n = Node(a, m.Yaw); Star(n, Ice_, default, 9); Dome(n, Ice_, 3.8f, 0, .5f, 1.4f, from: .1f); Shards(n, Ice_, default, Vector3.Up, 150, 100, 15, .5f, 1.2f, 11); Shards(n, Ice_, default, Vector3.Forward, 60, 40, 20, .36f, 1, 9); Streaks(n, Gold, default, Vector3.Forward, 50, 50, 24, 1.1f, .5f, 4); Mist(n, new(.85f, .95f, 1, .5f), default, Vector3.Up, 120, 40, 9, 2.6f, 1.2f); var g = Node(m.Foe.At, m.Yaw); Floor(g, 0, Ice_, 8, 0, .7f, 1.8f); FxLights.Add(a, Ice_.Mid, 6, 14, .6f); Ripple(a, 6, .08f, .55f); m.Foe.Fling(m.D(new(0, 8, 9)), new(6, 0, 2)); });
        });
        // ── Three arrows, and at the end of each something that burns shorter.
        yield return new("Hunter", "Three fuses", 3.4f, "ReadyBow", "18849 0 9", $"""
            0.0 s  {Draw_}
            0.40 s {Draw_} L .04 .60 .46 R .12 .54 .30 H 0 -.12 0
            1.02 s {Drawn}
            1.10 o {Loosed}
            1.24 s {Drawn}
            1.30 o {Loosed}
            1.44 s {Drawn}
            1.50 o {Loosed}
            1.90 s {Draw_} L -.10 .60 .30 R .20 .60 .10 T 0 0 0 N 0 0 0
            2.30 s R .14 .94 .30 T 0 0 0 N 0 0 0
            2.45 i R .20 .80 .30
            3.3 s  {Draw_} L -.10 .60 .30 R .20 .60 .10 T 0 0 0 N 0 0 0
            """, """
            0.0 50 6 5.6 1.4 .6 46
            1.1 34 5 7.6 1.5 3.4 48
            1.8 22 5 9.4 1.6 6.0 50
            2.5 24 7 10.6 2.0 7.4 54
            3.4 30 10 10.0 1.6 7.4 50
            """, m =>
        {
            Walk(m); m.On(.35f, () => { m.Say("attack", -4); m.Sound("spell/Explosive Trap/pre", 2); }); m.While(.4f, 1.08f, k => { if (m.Nth(2)) { var n = Node(m.Hand); Fires(n, Flame_, default, .05f, 2, .5f, 1.6f, .35f); FxLights.Add(m.Hand, Flame_.Mid, 1.6f, 5, .1f); } });
            for (int i = 0; i < 3; i++) { int k = i; float t = 1.3f + .2f * k; Vector3 Stuck() => m.Foe.Chest + m.Right * (k - 1) * .28f + Vector3.Up * (.26f - .28f * k) - m.Ahead * .12f; m.On(t - .2f, () => { m.Sound("spell/Multi-Shot/cast", 4); m.Sound("shoot", 5); Star(Node(m.Off), Flame_, default, 2.6f); m.Shake(.18f); }); Loose_(m, Ember_, 1.7f, t - .2f, .2f, () => m.Off, Stuck, () => { m.Sound("spell/Aimed Shot/hit", 4); var n = Node(Stuck(), m.Yaw); Star(n, Ember_, default, 3.2f); Blood(Stuck(), -m.Ahead, 10); Streaks(n, Ember_, default, Vector3.Back, 60, 16, 10, .6f, .35f); m.Foe.Hit(); m.Shake(.28f); }, .5f, 2.45f - t, .4f, 2.2f); m.While(t, 2.42f, q => { if (!m.Nth(1)) return; var tail = Stuck() - m.Ahead * (1.35f - .9f * Ease((m.Clock - t) / (2.4f - t))); var n = Free(tail); if (m.Nth(2)) { Streaks(n, Flame_, default, Vector3.Up, 170, 3, 4, .3f, .3f, 5); Fires(n, Flame_, default, .03f, 1, .5f, 1.4f, .3f); } if (m.Nth(4)) FxLights.Add(tail, Flame_.Mid, 1.8f + 2 * q, 5, .12f); }); }
            m.While(1.8f, 2.4f, k => { if (m.Nth(4)) m.Sound("spell/Scorch/cast", -8 + 8 * k); }); m.On(2.34f, () => { m.Say("fire!", 3); Dome(Node(m.Foe.Chest), Flame_, 1.6f, 0, .14f, 1.3f, from: 1.6f); });
            m.On(2.45f, () => { m.Sound("spell/Pyroblast/hit", 7); m.Sound("spell/Fire Blast/hit", 6); m.Sound("spell/Thunder Clap/cast", 4); m.Slowly(.26f, .16f); var a = m.Foe.Chest; var n = Node(a, m.Yaw); for (int i = 0; i < 3; i++) { var off = new Vector3((i - 1) * 1.1f, .4f * (i % 2), 0); Star(n, Flame_, off, 7, .05f * i); Dome(n, i == 1 ? Dawn : Flame_, 2.9f, .05f * i, .45f, 1.4f, from: .1f); Fires(n, Flame_, off, .8f, 26, 2.2f, 8, .9f, .05f * i); } Crash(m, m.Foe.At, Flame_, 3.6f, new(.28f, .19f, .14f), 1.1f); Mist(n, new(.16f, .12f, .11f, .6f), Vector3.Up, Vector3.Up, 70, 26, 5, 3, 1.8f, .1f); m.Foe.Fling(m.D(new(0, 9, 7)), new(6, 0, 2)); });
        });
        // ── A snake as thick as a tree. It takes hold, presses, and lets fall.
        yield return new("Hunter", "The great snake", 4.2f, "ReadyBow", "18849 0 7.5", $"""
            0.0 s  {Draw_} L -.10 .60 .30 R .20 .60 .10 T 0 0 0 N 0 0 0
            0.45 s {Low_} R .20 .20 .36 L -.24 .30 .30
            1.10 s {Low_} R .14 .14 .40
            1.50 o {Rise_} R .24 1.06 .20
            2.10 s R .34 .90 .40 L -.20 .60 .20 B 0 0 0 N 0 0 0
            2.35 s R .30 .84 .30
            2.90 s {Rise_} R .20 1.14 .10
            3.28 i {Down_} R .14 .40 .50
            4.1 s  {Draw_} L -.10 .60 .30 R .20 .60 .10 T 0 0 0 N 0 0 0
            """, """
            0.0 50 7 5.8 1.3 .6 46
            1.2 44 5 7.8 1.4 3.4 50
            1.9 38 -3 10.2 2.8 6.0 58
            2.9 34 -4 10.8 3.2 6.4 58
            3.4 34 8 11.0 2.0 7.0 56
            4.2 36 11 10.0 1.6 6.8 50
            """, m =>
        {
            Walk(m); m.On(.3f, () => { m.Say("attack", -4); m.Sound("spell/Serpent Sting/cast", 3); }); m.On(.55f, () => { var g = Node(m.Hand); Star(g, Venom, default, 3); Lay(Flat(m, 0, 0, .9f), 5, Venom, 1.8f, 0, 1.2f, 1.3f); m.Shake(.2f); m.Sound("voice/14559/aggro", 3); }); for (int i = 0; i < 10; i++) { int k = i; m.On(.72f + .08f * k, () => { var at = m.P(.7f * MathF.Sin(k * .95f), 0, 1.2f + .62f * k); Heave(at, m.Yaw + k, .55f + .05f * k, 1.4f); Mist(Node(at), new(.44f, .36f, .22f, .5f), Vector3.Up * .2f, Vector3.Up, 60, 6, 3, 1.5f, .8f); m.Shake(.14f); if (k % 3 == 0) m.Sound("spell/Entangling Roots/cast", 0); }); }
            Vector3 root = default; m.On(1.5f, () => { root = Grounded(m.P(1.6f, 0, 9.4f)); m.Sound("voice/14559/attack", 6); m.Sound("spell/Earth Shock/hit", 4); Pit(root, m.Yaw, 1.2f, Venom, 2.55f); var g = Node(root, m.Yaw); Boulders(g, Stone_, 16, 1.7f, 3.4f, .34f, 0, 1.3f); Floor(g, 0, Venom, 4.4f, 0, .6f, 1.4f); m.Shake(.7f); });
            m.On(1.52f, () => { float born = 1.52f; Vector3 Coil(float s, float t) { var foe = m.Foe.At; float tall = m.Foe.Tall, tight = 1 - .16f * Ease((s - .7f) / .3f) * (.6f + .4f * MathF.Sin(s * 9)); var out_ = (root - foe) with { Y = 0 }; float a0 = MathF.Atan2(out_.X, out_.Z); if (t < .30f) { float k = t / .30f; var enter = foe + new Vector3(MathF.Sin(a0), 0, MathF.Cos(a0)) * .62f + Vector3.Up * tall * .10f; var up = root + Vector3.Up * (1.3f + foe.Y - root.Y); return root * (1 - k) * (1 - k) + up * 2 * k * (1 - k) + enter * k * k; } if (t < .80f) { float k = (t - .30f) / .5f, a = a0 + k * Mathf.Tau * 2.7f; return foe + new Vector3(MathF.Sin(a), 0, MathF.Cos(a)) * .60f * tight + Vector3.Up * tall * (.10f + .74f * k); } { float k = (t - .80f) / .2f, a = a0 + 2.7f * Mathf.Tau; var last = foe + new Vector3(MathF.Sin(a), 0, MathF.Cos(a)) * .60f * tight + Vector3.Up * tall * .84f; float bite = Math.Max(MathF.Exp(-MathF.Pow((born + s - 2.35f) * 9, 2)), MathF.Exp(-MathF.Pow((born + s - 2.7f) * 9, 2))); var head = foe + Vector3.Up * tall * (1.75f - .62f * bite) - m.Ahead * (1.35f - .95f * bite) + m.Right * MathF.Sin(s * 4) * .3f; var over = last + Vector3.Up * 1.1f + m.Ahead * .5f; return last * (1 - k) * (1 - k) + over * 2 * k * (1 - k) + head * k * k; } }
                Vector3 Rising(float s, float t) => root + Vector3.Up * (5.6f * t - .2f) + m.Right * MathF.Sin(t * 5 + s * 9) * .7f * t - m.Ahead * t * t * 1.9f; World.AddChild(new Limb(Venom, 2.42f, (s, t) => { float hold = Ease((s - .10f) / .28f), leave = Ease((s - 1.80f) / .3f); var p = Rising(s, t).Lerp(Coil(s, t), hold); return leave > 0 ? p.Lerp(Rising(s, t * (1 - .55f * leave)) + Vector3.Down * 2.5f * leave, leave) : p; }, (s, t) => (m.Foe.Chest - Coil(s, t)) + Vector3.Up * .001f, t => { float r = .34f * (t < .08f ? .7f + t * 4 : t < .84f ? 1 : t < .93f ? 1.28f : 1.0f - (t - .93f) * 9); return new(r * (t > .84f ? 1.25f : 1), r * (t > .84f ? .82f : 1)); }, 0, 1.4f, .24f, .3f, root.Y)); });
            m.On(1.62f, () => { m.Foe.Hit(); m.Foe.Led(.5f, k => m.P(0, 2.3f * Ease(k), 7.5f)); m.Foe.Pose("R .22 .72 .16 L -.22 .72 .16 B -14 0 0 N -24 0 0 r .06 .06 .04 l -.06 .02 .02 t 40 40 0", 1.6f); }); foreach (float t in new[] { 2.35f, 2.7f }) m.On(t, () => { m.Sound("voice/14559/attack", 6); m.Sound("spell/Rend/hit", 4); var a = m.Foe.At + Vector3.Up * m.Foe.Tall * .9f; var n = Node(a, m.Yaw); Jaws(n, Venom, Venom, default, 1.3f, 0, .3f); Star(n, Venom, default, 4); Blood(a, -m.Ahead, 16); Motes(n, Venom, .6f, 20, .9f, 1.4f, .13f, 0); FxLights.Add(a, Venom.Mid, 3.6f, 8, .35f); m.Shake(.45f); m.Foe.Hit(); }); m.On(2.95f, () => { m.Sound("spell/Kidney Shot/hit", 5); Dome(Node(m.Foe.Chest), Venom, 1.5f, 0, .3f, 1.4f, from: 1.5f); });
            m.On(3.02f, () => m.Foe.Led(.27f, k => m.P(0, 2.5f * (1 - k * k), 7.5f + .5f * k))); m.On(3.3f, () => { m.Say("strong", 5); m.Sound("spell/Thunder Clap/cast", 6); m.Sound("voice/14559/attack", 5); m.Slowly(.28f, .16f); Crash(m, m.P(0, 0, 8), Venom, 4.2f, new(.26f, .26f, .15f), 1.2f); Mist(Flat(m, 0, 0, 8), new(.26f, .44f, .08f, .5f), Vector3.Up * .3f, Vector3.Up, 80, 30, 7, 2.6f, 1.2f); Blood(m.P(0, .5f, 8), Vector3.Up, 26); m.Foe.Fall(); });
        });
        // ── Two steps that one feels before one sees him. Then he has somebody in his mouth.
        yield return new("Hunter", "The king of the crater", 5.0f, "ReadyBow", "18849 0 8", $"""
            0.0 s  {Draw_} L -.10 .60 .30 R .20 .60 .10 T 0 0 0 N 0 0 0
            0.55 s {Horn}
            1.25 s {Horn} B -20 0 0
            1.80 s {Low_} N -26 0 0 R .30 .40 .10 L -.30 .40 .10
            2.10 s {Low_} N -36 0 0
            2.8 s  {Call_} R .22 1.0 .44 N -20 0 0
            3.6 s  {Rise_} N -30 0 0
            3.95 i {Call_} R .20 .60 .56 B 20 0 0
            4.8 s  {Draw_} L -.10 .60 .30 R .20 .60 .10 T 0 0 0 N 0 0 0
            """, """
            0.0 40 6 6.0 1.4 .6 48
            1.3 34 -4 9.0 2.4 .4 56
            2.0 46 -8 13.0 4.2 2.4 64
            2.8 52 -4 14.4 4.4 5.2 62
            3.7 46 0 14.8 4.2 5.8 62
            4.1 40 9 14.0 2.6 7.0 58
            5.0 38 12 12.0 1.8 6.6 52
            """, m =>
        {
            Walk(m); m.On(.55f, () => { m.Say("charge", 3); m.Sound("spell/Bestial Wrath/cast", 4); }); foreach (var (t, f) in new[] { (.95f, -9f), (1.35f, -6.2f), (1.72f, -3.4f), (2.02f, -.4f) }) m.On(t, () => { m.Sound("voice/5305/step", 9); m.Sound("spell/Thunder Clap/cast", -4 + 3 * t); m.Shake(.35f + .3f * t); var g = Flat(m, 1.2f * MathF.Sign(MathF.Sin(t * 9)), 0, f); Dust(g.Position, 2.6f); Floor(g, 3, Amber, 1.8f, 0, 2, 1.3f); Boulders(g, Stone_, 7, 1.3f, 1.4f, .26f, 0, 1); });
            // Behind the hunter first, over the hunter's head then.
            float Z(float c) => c < 2.3f ? -11 + 14.2f * Ease((c - .9f) / 1.4f) : 3.2f + .5f * MathF.Sin((c - 2.3f) * 2) - 1.2f * Ease((c - 3.2f) / .35f) + 2.0f * In((c - 3.72f) / .2f); float Side(float c) => c is > 2.6f and < 3.5f ? -MathF.Sin((c - 2.6f) / .6f * Mathf.Tau * .75f) * 1.1f : 0; Beast(m, Amber, .9f, 4.75f, 5305, 6.2f, c => (Side(c) * .5f, -.8f * (1 - Out((c - .9f) / .4f)), Z(c), Side(c) * 14), [(.9f, ["Run", "Walk"], .95f), (2.18f, ["AttackUnarmed", "Attack1H", "Stand"], .8f)]);
            m.On(1.95f, () => m.Sound("voice/5305/aggro", 9)); Vector3 Mouth() => m.Foe.Chest; m.On(2.3f, () => { m.Sound("spell/Ferocious Bite/hit", 7); m.Sound("spell/Rend/hit", 6); m.Slowly(.2f, .2f); m.Shake(1); var n = Node(Mouth(), m.Yaw); Jaws(n, Amber, Gore, default, 2.7f, 0, .5f); Star(n, Gore, default, 7); Blood(Mouth(), Vector3.Up, 40); Ripple(Mouth(), 5, .08f, .5f); FxLights.Add(Mouth(), Gore.Mid, 5, 12, .5f); m.Foe.Hit(); m.Foe.Led(.34f, k => m.P(0, 3.0f * Ease(k), 8 - k)); m.Foe.Pose("R .56 .50 .20 L -.56 .54 .10 B -34 0 0 N -40 0 0 r .14 .14 .26 l -.12 .02 .30 t 50 50 0", 1.6f); }); foreach (float t in new[] { 2.9f, 3.2f }) m.On(t, () => { m.Sound("voice/5305/attack", 7); m.Sound("spell/Rend/hit", 5); Blood(Mouth(), t < 3 ? -m.Right : m.Right, 26); Star(Node(Mouth()), Gore, default, 4); m.Shake(.7f); m.Foe.Hit(); });
            m.On(3.55f, () => { m.Sound("voice/5305/attack", 9); m.Foe.Led(.4f, k => m.P(0, 3.8f * (1 - k * k), Mathf.Lerp(6.6f, 9.5f, k))); }); m.On(3.95f, () => { m.Say("strong", 5); m.Sound("spell/Thunder Clap/cast", 8); m.Slowly(.34f, .13f); Crash(m, m.P(0, 0, 9.5f), Amber, 5.6f, new(.34f, .25f, .16f), 1.6f); var g = Flat(m, 0, 0, 9.5f); Boulders(g, Stone_, 20, 3.6f, 4.4f, .5f, 0, 1.6f); Mist(g, new(.60f, .46f, .32f, .6f), Vector3.Up * .3f, Vector3.Up, 86, 50, 13, 3.4f, 1.5f, ring: 2); Blood(m.P(0, .8f, 9.5f), Vector3.Up, 44); m.Foe.Fall(); });
        });
        // ── The moon comes up behind him, and he takes it down for a bow.
        yield return new("Hunter", "The hunter's moon", 4.6f, "ReadyBow", "18849 0 10", $"""
            0.0 s  {Draw_} L -.10 .60 .30 R .20 .60 .10 T 0 0 0 N 0 0 0
            0.50 s {Low_} R .24 .60 .20 L -.24 .60 .20
            1.25 o {Sky_} L -.30 1.10 .10 R .30 1.10 .10
            1.60 s {Draw_} t 30 30 0 l -.10 .10 .16 r .12 0 -.14
            2.60 s {Drawn} t 30 30 0 l -.12 .12 .16 r .14 0 -.20
            2.76 s R .32 .88 -.32
            2.80 o {Loosed} t 30 30 0 l -.12 .12 .16 r .14 0 -.20
            3.30 i {Low_}
            4.3 s  {Draw_} L -.10 .60 .30 R .20 .60 .10 T 0 0 0 N 0 0 0
            """, """
            0.0 34 5 6.2 1.4 .4 48
            1.1 18 -12 9.6 3.6 .4 62
            2.2 40 -6 9.4 3.0 1.8 58
            2.8 34 3 12.0 2.8 5.4 60
            3.2 32 9 13.4 2.6 8.8 60
            4.6 34 12 12.0 1.7 8.6 52
            """, m =>
        {
            Walk(m); Night(m, .5f, 3.6f, 26, () => m.P(0, 1, 5), new(.02f, .03f, .09f)); m.On(.4f, () => { m.Say("attack", -5); m.Sound("spell/Starfire/pre", 4); m.Sound("spell/Moonfire/cast", 2); }); m.While(.5f, 3.6f, k => { if (m.Nth(5)) { float a = GD.Randf() * Mathf.Tau, r = 6 + GD.Randf() * 12; VfxBuild.Glow(Free(m.P(MathF.Sin(a) * r, 7 + GD.Randf() * 9, 6 + MathF.Cos(a) * r)), Moon, default, .3f + .4f * GD.Randf(), 0, 1.2f, 2.2f); } });
            Vector3 Up_() => m.P(0, 6.4f, -3.4f); Ball(m, Moon, .55f, 1.15f, 3.2f, s => Up_() + Vector3.Down * 6 * (1 - Out(s / .9f)), s => .3f + .7f * Ease(s / .8f), -1, false); m.On(1.2f, () => { m.Sound("spell/Holy Shock/cast", 3); var n = Free(Up_()); Star(n, Moon, default, 9); });
            // It folds into a crescent that he can hold.
            Vector3 Grip() => m.Off + m.Front * .15f; var frame = new Func<Basis>(() => { var f = m.Front; return new Basis(f, Vector3.Up, f.Cross(Vector3.Up)); }); Lead(m, 1.55f, 1.65f, () => { var paint = VfxBuild.SolidMaterial(0, Moon.Mid, Moon.Hot, 2.2f); var b = VfxBuild.Instance(sickle ??= Sickle(), paint, default, Vector3.One); b.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; return (b, null); }, s => { float k = Out(s / .4f), end = 1 - In((s - 1.35f) / .3f); var f = frame(); /* Its belly looks ahead, its horns up and down. */ var b = new Basis(f.X.Cross(Vector3.Up), f.X, Vector3.Up.Cross(f.X.Cross(Vector3.Up))); var q = new Basis(Vector3.Up, f.X, Vector3.Up.Cross(f.X)); return new Transform3D(q * Basis.FromScale(new Vector3(1, 1, 1.6f) * Math.Max(.04f, Mathf.Lerp(3.4f, 2.5f, k) * end)), (Up_() - m.Ahead * 0).Lerp(Grip(), k)); });
            Vector3 Tip(int q) => Grip() + Vector3.Up * 2.36f * q - m.Front * 1.72f; foreach (int q in new[] { -1, 1 }) { int z = q; Rope(m, Moon, 1.9f, 1.1f, .04f, (s, t) => { float c = 1.9f + s; var hold = c < 2.79f ? m.Hand : Tip(-1).Lerp(Tip(1), .5f) + m.Front * .4f * MathF.Exp(-(c - 2.79f) * 9) * MathF.Sin((c - 2.79f) * 80); return Tip(z).Lerp(hold, t); }, 8, 2.8f, false, false); } Lead(m, 1.95f, .84f, () => (Arrow_(Moon, 3.4f, 2.8f), null), s => { var way = (m.Off - m.Hand).Normalized(); return new Transform3D(Along(way) * Basis.FromScale(Vector3.One * Math.Max(.05f, Out(s / .3f))), m.Hand + way * 1.6f); });
            m.While(1.7f, 2.78f, k => { if (!m.Nth(2)) return; Star(Node(Grip()), Moon, default, 1.4f + 3 * k); FxLights.Add(Grip(), Moon.Mid, 2.6f + 2.4f * k, 8 + 5 * k, .1f); float a = GD.Randf() * Mathf.Tau; var way = new Vector3(MathF.Sin(a), GD.Randf() - .3f, MathF.Cos(a)) * 4; Streaks(Node(Grip() + way), Moon, default, -way, 8, 3, 12, .6f, .32f, 0); }); m.On(2.3f, () => { Lay(Flat(m, 0, 0, 10), 4, Moon, 4.8f, 0, .8f, 1.4f); m.Sound("spell/Arcane Explosion/cast", 0); });
            m.On(2.79f, () => { m.Say("strong", 6); m.Sound("spell/Aimed Shot/cast", 7); m.Sound("spell/Starfire/cast", 6); m.Shake(.7f); var n = Node(Grip(), m.Yaw); Star(n, Moon, default, 8); Dome(n, Moon, 3, 0, .4f, 1.4f, from: .1f); Ripple(Grip(), 5, .08f, .45f); }); Loose_(m, Moon, 4.6f, 2.79f, .16f, Grip, () => m.P(0, .5f, 10), null, 0, .35f, 1.7f, 3); Ray(m, Moon, 2.80f, .5f, .7f, Grip, () => m.P(0, .5f, 10), 2.2f);
            m.On(2.95f, () => { m.Sound("spell/Starfire/hit", 7); m.Sound("spell/Thunder Clap/cast", 7); m.Slowly(.34f, .13f); Crash(m, m.P(0, 0, 10), Moon, 5.4f, new(.26f, .28f, .38f), 1.6f); var g = Flat(m, 0, 0, 10); Post(g, Moon, 1.6f, 16, 0, .7f, 1.7f); Post(g, Violet, .8f, 18, 0, .55f, 2.2f); for (int i = 0; i < 8; i++) Edge(g, i % 2 == 0 ? Moon : Violet, new Basis(Vector3.Up, i * Mathf.Tau / 8) * new Vector3(0, 1.4f, -3), 3.2f, 0, .02f * i, .7f, 2, i % 2 == 1, 30, -i * 45); Shards(g, Moon, Vector3.Up, Vector3.Up, 90, 60, 14, .4f, 1.3f, 9); Motes(g, Moon, 4, 70, 2, 3, .22f, 5); FxLights.Add(m.P(0, 3.5f, 10), Moon.Mid, 4.2f, 17, .8f); m.Foe.Fling(m.D(new(0, 10, 8)), new(6, 0, 2)); });
        });
    }
}
