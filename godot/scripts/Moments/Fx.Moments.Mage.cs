using Arpg.Client.Vfx;
using Godot;
namespace Legends;

public static partial class Fx
{
    static IEnumerable<Moment> Mages()
    {
        // ── The staff draws a circle into the sky, and something comes through it.
        yield return new("Mage", "The falling star", 4.9f, "ReadySpellOmni", "18849 0 10.5,18849 -2.2 11.6,18849 2.2 11.4,18849 .4 13", $"""
            0.0 s  {Mage_}
            0.38 s H .03 -.20 -.05 T 0 42 0 B 10 34 0 N 0 -60 0 R .30 .60 -.22 W .6 .1 -.8 G .20 r .17 0 -.26 l -.15 0 .26 t 34 0 0
            0.70 i S 0 -210 0 J 0 0 .6 H 0 -.14 0 T 0 -14 0 B 8 -24 0 N 0 26 0 R .04 .72 .46 W .2 .25 1 r .16 0 -.12 l -.16 0 .16
            0.98 l S 0 -360 0 J 0 0 1.1 H 0 -.20 0 T 0 0 0 B 16 0 0 N 0 0 0 R .20 .62 .34 W .4 .5 .7
            1.22 o J 0 1.15 1.3 H 0 0 0 B -20 0 0 N -26 0 0 R .10 1.16 .04 W .05 1 .05 G .22 t 50 50 0 r .10 .08 -.20 l -.07 .30 .10
            1.50 s J 0 1.25 1.4 B -24 0 0
            1.78 i J 0 0 1.5 H 0 -.31 .02 B 34 0 0 N -8 0 0 R .22 .56 .30 W .03 1 .02 G .12 r .13 0 -.36 l -.12 0 .22 t 50 0 0
            2.12 s H 0 -.20 .0 B -20 0 0 N -32 0 0 T -4 0 0 G 0 L -.24 1.18 .06 F -.6 .2 -.4
            2.40 s B -26 0 0 L -.22 1.20 -.02
            2.70 i H 0 -.33 .04 T 8 0 0 B 46 -14 0 N -18 0 0 L -.20 .06 .34
            2.95 o J 0 0 .9 B 8 0 0 N -8 0 0 H 0 -.24 -.04 L -.34 .62 .30
            3.5 s  B 14 0 0 L -.34 .50 .18
            4.4 s  {Mage_}
            """, """
            0.0 32 6 5.6 1.4 .4 46
            0.7 28 4 6.4 1.6 .8 50
            1.3 24 -8 7.6 2.6 1.6 58
            1.8 30 -2 8.0 2.4 2.4 58
            2.3 32 -8 11.0 3.8 4.6 62
            2.75 34 6 12.5 2.6 6.6 58
            4.9 32 11 12.5 1.8 7.2 52
            """, m =>
        {
            m.Blade(.42f, 1.75f, Flame_.Mid); m.On(1.78f, () => { Dust(m.Feet, 1.8f); m.Shake(.4f); m.Sound("spell/War Stomp/cast", -2); Floor(Node(m.Feet, m.Yaw), 0, Flame_, 2.6f, 0, .5f, 1.2f); }); m.On(.55f, () => m.Sound("swing/2", 4)); m.While(.45f, 1.75f, k => { if (!m.Nth(2)) return; var n = Free(m.Hand + m.Way * 1.1f); Star(n, Flame_, default, 1.3f); Fires(n, Flame_, default, .1f, 2, .6f, .5f, .5f); }); m.On(.5f, () => { m.Sound("spell/Flamestrike/cast", 3); m.Say("attack", -4); }); m.On(1.0f, () => { var n = Node(m.P(0, 10.5f, 8), m.Yaw); for (int i = 0; i < 4; i++) Cut(n, i % 2 == 0 ? Flame_ : Pink, 1.8f + 1.0f * i, 358, 0, .09f * i, 1.9f - .1f * i, 1.7f, -.2f * i, .82f, i % 2 == 0); Mist(n, new(.26f, .10f, .08f, .9f), Vector3.Up * .8f, new Vector3(1, .03f, 0), 180, 40, 10, 4, 2, ring: 3.2f); VfxBuild.Glow(n, Flame_, default, 3.4f, .1f, 1.7f, .8f); m.Sound("spell/Pyroblast/pre", 3); });
            Vector3 Fall(float s) => m.P(-7, 21, 1).Lerp(m.P(0, .6f, 11), In(s / .62f) * .5f + s / .62f * .5f); Lead(m, 2.12f, .62f, () => Rock(Flame_, 2.1f, 1.8f), s => Put(Fall(s), new Basis(new Vector3(.4f, .3f, .8f).Normalized(), s * 9)), Flame_, 3.4f); m.While(2.12f, 2.74f, k => { if (!m.Nth(1)) return; var at = Fall(k * .62f); var n = Free(at); Fires(n, Flame_, default, 1.6f, 9, 3.0f, 2, .6f); Mist(n, new(.16f, .12f, .11f, .7f), default, Vector3.Up, 180, 3, 1, 2.6f, .9f); FxLights.Add(at, Flame_.Mid, 5, 24, .12f); m.Shake(.12f + .3f * k); }); m.On(1.7f, () => Floor(Flat(m, 0, 0, 11), 1, Flame_, 4.8f, 0, 1.1f, 1.3f)); m.On(2.15f, () => { m.Say("strong", 4); m.Sound("spell/Pyroblast/fly", 6); });
            m.On(2.74f, () => { m.Sound("spell/Pyroblast/hit", 6); m.Sound("spell/Thunder Clap/cast", 6); m.Slowly(.36f, .14f); Crash(m, m.P(0, 0, 11), Flame_, 6, new(.30f, .20f, .15f), 1.5f); var g = Flat(m, 0, 0, 11); Fires(g, Flame_, Vector3.Up * .3f, 4.4f, 80, 2.6f, 12, 1.3f); Dome(g, Flame_, 7, 0, .6f, 1.4f, from: .1f); Post(g, Flame_, 2.4f, 13, 0, .6f, 1.2f); Scatter(m, m.P(0, 0, 11), 8, 10); });
        });
        // ── A bow as high as the hero, all of ice. One arrow, and everything in its way stands still.
        yield return new("Mage", "The ice bow", 4.8f, "ReadySpellDirected", "18849 0 8,18849 .3 11,18849 -.3 14,18849 .1 17", $"""
            0.0 s  {Mage_}
            0.18 s H 0 -.24 0 B 26 0 0 N -10 0 0 R .32 .40 -.16 L -.32 .40 -.16
            0.36 o J 0 .85 -.9 H 0 .02 0 T 0 36 0 B -10 8 0 N 0 -36 0 R .42 .86 .10 L -.24 .94 .34 r .14 .26 .02 l -.10 .30 .22 t 40 40 0
            0.56 i J 0 0 -1.7 H 0 -.24 0 T 0 46 0 B 10 14 0 N 0 -56 0 r .16 0 -.36 l -.13 0 .34 t 40 0 0 L -.10 .66 .46 R -.02 .62 .42
            0.84 s J 0 0 -1.9 L -.12 .84 .46 R -.04 .82 .40 B 0 16 0 H 0 -.18 0
            1.55 s R .16 .85 -.12 T 0 58 0 B -10 24 0 N 0 -76 0 H 0 -.27 -.05 r .15 0 -.42 l -.13 0 .36 E .7 .3 -.6
            2.05 s R .18 .87 -.17 B -16 26 0 H 0 -.28 -.08
            2.12 q R .44 1.00 -.34 B -22 38 0 L -.16 .86 .46 J 0 0 -2.2
            2.45 s R .46 .92 -.30 B -14 34 0
            3.0 s  R .38 .74 -.22 B -6 24 0 H 0 -.20 0
            3.35 s J 0 0 -1.8 H 0 -.02 0 t 0 0 0 r .12 0 -.10 l -.11 0 .14 T 0 20 0 B 0 0 0 N 0 -20 0 L -.18 .76 .40 R .22 .60 .10
            3.55 o L -.20 .74 .30 N 0 0 0 T 0 0 0
            4.4 s  R .22 .56 .14 L -.22 .56 .14
            """, """
            0.0 -34 6 5.6 1.4 .4 46
            0.5 -54 3 6.0 1.4 -.6 48
            1.2 -64 3 5.2 1.4 -1.0 46
            2.05 -72 2 5.2 1.35 -.8 46
            2.3 -44 8 10.5 1.8 7.6 58
            3.4 -40 9 12.0 1.8 10.0 54
            4.8 -36 10 12.5 1.7 10.4 50
            """, m =>
        {
            m.Bare(); m.On(.56f, () => { Dust(m.Feet, 1.8f); Floor(Node(m.Feet, m.Yaw), 2, Ice_, 1.9f, 0, 2.2f, 1.1f); m.Sound("step/human-male", 2); m.Shake(.25f); }); float Grow() => Out((m.Clock - .5f) / .5f); Vector3 Bow(float k) { float x = k * 2 - 1, pull = .16f * Ease((m.Clock - .8f) / .75f) * (m.Clock < 2.08f ? 1 : 0); return m.Off + (Vector3.Up * x * (1.35f - pull) + m.Ahead * (.34f * (1 - x * x) - (.42f + pull * 1.6f) * x * x * x * x)) * Grow(); } Vector3 Nock() => m.Clock < 2.08f ? m.Hand : m.Off - m.Ahead * (.10f - .16f * MathF.Exp(-(m.Clock - 2.08f) * 9) * MathF.Sin((m.Clock - 2.08f) * 70));
            foreach (var (thick, e) in new[] { (.10f, 1.7f), (.045f, 3f) }) Rope(m, Ice_, .5f, 2.4f, thick, (s, k) => Bow(k), 30, e, thin: false); Rope(m, Blade, .7f, 2.2f, .022f, (s, k) => k < .5f ? Bow(0).Lerp(Nock(), k * 2) : Nock().Lerp(Bow(1), k * 2 - 1), 24, 2.6f, thin: false); m.On(.5f, () => { m.Sound("spell/Frost Nova/cast", 1); m.Sound("spell/Ice Barrier/cast", 2); }); m.While(.5f, 2.05f, k => { if (!m.Nth(3)) return; var n = Free(Bow(GD.Randf())); Motes(n, Ice_, .1f, 2, .8f, -.6f, .2f, 5, 0, 0); FxLights.Add(m.Off, Ice_.Mid, 1.5f + 2 * k, 7, .12f); });
            Wield(m, Lance, Ice_, 2.5f, .95f, 2.08f, 0, 1.8f, () => (m.Hand, (m.Off + m.Ahead * .1f - m.Hand).Normalized()), .5f); m.On(1.0f, () => m.Sound("spell/Frostbolt/pre", 1)); m.On(2.08f, () => { m.Say("strong", 0); m.Sound("spell/Aimed Shot/cast", 5); m.Sound("spell/Frostbolt/cast", 4); Ripple(m.Off, 3.5f, .08f, .4f); m.Shake(.5f); var n = Node(m.Off, m.Yaw); Star(n, Ice_, default, 6); Cut(n, Ice_, 2.2f, 358, 0, 0, .35f, 1.6f, 0, .8f, false, 90); }); Hurl(m, Lance, Ice_, 3.4f, 2.08f, .34f, () => m.Off, () => m.P(0, 1.4f, 24), 0, 0, .05f, 2.4f); Ray(m, Ice_, 2.10f, .5f, .7f, () => m.P(0, 1.5f, 1.5f), () => m.P(0, 1.4f, 24), 1.6f);
            for (int i = 0; i < 4; i++) { int k = i; float t = 2.16f + .045f * k; m.On(t, () => { var f = m.Foes[k]; f.Hit(); f.Body.Tint(new(.45f, .75f, 1)); var g = Node(f.At, m.Yaw); VfxBuild.Spikes(g, 1, Frozen, Ice_.Mid, 1.2f, Crown(9, .95f, 2.3f, .35f), 0, 1.6f, .01f, outward: true); Floor(g, 2, Ice_, 2.4f, 0, 2.4f, 1.5f); Star(g, Ice_, Vector3.Up * 1.3f, 5); Shards(g, Ice_, Vector3.Up * 1.3f, Vector3.Forward + Vector3.Up * .4f, 40, 16, 14); m.Sound("spell/Frost Nova/hit", 2); }); m.On(t + .2f, () => m.Foes[k].Freeze(true)); } for (int i = 0; i < 9; i++) { int k = i; m.On(2.12f + .025f * i, () => { var g = Flat(m, 0, 0, 3.5f + 1.7f * k); VfxBuild.Spikes(g, 1, Frozen, Ice_.Mid, 1.1f, [(new(.7f, 0, 0), .8f + .5f * GD.Randf(), .2f, .5f), (new(-.7f, 0, .5f), .8f + .5f * GD.Randf(), .2f, .5f)], 0, 1.6f, .01f, outward: true); }); }
            m.On(3.52f, () => { m.Sound("spell/Ice Barrier/hit", 4); m.Sound("spell/Shield Slam/hit", 2); m.Shake(.7f); m.Slowly(.14f, .25f); foreach (var f in m.Foes) { f.Freeze(false); f.Body.Tint(default); var g = Node(f.Chest, m.Yaw); Shards(g, Ice_, default, Vector3.Up, 180, 34, 11, .42f, 1.0f, 12); Shards(g, Blade, default, Vector3.Up, 180, 18, 7, .26f, 1.0f, 12); Dome(g, Ice_, 1.7f, 0, .35f, 1.2f, from: .2f); f.Fall(); } });
        });
        // ── Everything stops. The hero does not.
        yield return new("Mage", "The clock stands still", 5.8f, "ReadySpellOmni", "18849 -2.8 6.4,18849 0 7.8,18849 2.8 6.6", $"""
            0.0 s  {Mage_}
            0.38 s J 0 .30 .1 G .22 R .12 1.12 .04 W .03 1 -.15 B -18 0 0 N -12 0 0 H 0 .02 0 t 44 44 0 r .10 .06 -.14 l -.08 .14 -.04
            0.62 s J 0 .70 .25 B -26 0 0 r .10 .16 -.26 l -.08 .28 .02
            0.93 i J 0 0 .5 G .14 R .12 .50 .36 W .02 1 .05 B 38 0 0 N -14 0 0 H 0 -.31 .02 r .13 0 -.36 l -.12 0 .22 t 50 0 0
            1.45 s B 30 0 0 N -28 0 0
            1.78 s B 24 0 0
            1.80 l J 0 0 .5
            1.82 l J 2.1 0 4.7 S 0 34 0 G 0 H .03 -.24 -.04 T 0 36 0 B 6 30 0 N 0 -60 0 R .30 .60 -.30 W .5 .4 -.8 L -.30 .70 .16 r .16 0 -.34 l -.14 0 .26 t 34 0 0
            2.05 i J 1.9 0 5.5 H 0 -.24 .12 T 0 -26 0 B 16 -28 0 N 0 40 0 L .02 .78 .54 l -.13 0 .46 r .15 0 -.40
            2.33 l B 14 -26 0
            2.35 l J 1.0 0 6.0 S 0 -60 0 H 0 -.12 0 T 0 0 0 B 4 0 0 N 0 0 0 R .44 .76 .14 W 1 .1 .1 L -.44 .78 .06 r .14 0 -.10 l -.14 0 .12 t 0 0 0
            2.60 i J .8 0 6.5 S 0 -410 0 H 0 -.20 .10 B 14 0 0 R .06 .76 .50 W -.05 .1 1 L -.34 .62 -.16 l -.13 0 .38 r .14 0 -.32
            2.88 l B 12 0 0
            2.90 l J -1.9 1.3 4.4 S 0 -398 0 H 0 0 0 G .20 R .14 1.14 -.12 W .1 .7 -.7 B -26 0 0 N 8 0 0 r .11 .24 -.28 l -.09 .34 -.06 t 50 50 0
            3.15 i J -1.9 0 5.2 H 0 -.29 .06 G .16 R .06 .56 .48 W 0 .05 1 B 40 0 0 N -20 0 0 l -.13 0 .38 r .14 0 -.36 t 40 0 0
            3.44 l B 36 0 0
            3.46 l J 0 0 .2 S 0 -540 0 G 0 R .32 .62 .10 W .1 1 .03 L -.24 .56 .12 H 0 -.02 0 B 0 0 0 N 0 0 0 r .12 0 -.04 l -.11 0 .08 t 0 0 0
            3.90 s H .05 -.04 0 T 0 0 7 B -4 0 -7 N 4 -18 0 L -.28 1.12 .08 l -.16 0 .12
            4.10 s L -.27 1.14 .06
            4.18 i L -.34 1.04 .12
            4.50 o H .04 -.08 .03 B 10 0 -4 N 10 -10 0
            5.2 s  L -.24 .58 .14 H .04 -.04 0 B 0 0 -4 N 0 0 0
            """, """
            0.0 26 8 6.2 1.4 1.0 48
            0.8 22 6 6.8 1.7 1.2 52
            1.2 20 14 10.0 1.6 3.2 54
            1.75 26 10 9.4 1.5 4.0 52
            2.7 40 9 7.6 1.5 5.2 52
            3.4 40 9 8.4 1.5 4.6 52
            3.75 16 3 4.8 1.5 -.2 50
            4.2 14 4 5.2 1.6 .0 52
            4.7 14 8 8.4 1.9 1.6 56
            6.2 16 9 9.0 1.7 2.4 52
            """, m =>
        {
            m.Blade(2.34f, 2.62f, Pink.Mid); m.Blade(2.95f, 3.2f, Pink.Mid); foreach (float t in new[] { 2.0f, 2.5f, 3.08f }) m.On(t, () => m.Sound("swing/1", 3)); float hand = 0, rate = 0; m.While(.9f, 6.0f, k => { float dt = (float)Game.It.GetProcessDeltaTime(); rate = m.Clock < 1.45f ? Mathf.Lerp(9, 0, Ease((m.Clock - .95f) / .5f)) : m.Clock < 4.18f ? 0 : 14; hand += rate * dt; }); foreach (var (item, tall, slow) in new[] { (Ashes, 5.2f, 1f), (Ashes, 3.3f, 1 / 7f) }) Lead(m, .95f, 4.2f, () => Arms(item, tall > 4 ? Pink : Violet, tall, 1.7f), s => { float a = hand * slow + (tall > 4 ? .4f : 2.1f); return Put(m.P(0, .16f, 6), m.D(new(MathF.Sin(a), 0, MathF.Cos(a)))); });
            m.On(.95f, () => { m.Sound("spell/Arcane Explosion/cast", 4); var g = Flat(m, 0, 0, 6); Floor(g, 1, Pink, 7.6f, 0, 8, 1.3f); Floor(g, 0, Violet, 9, 0, .8f, 1.3f); Dome(g, Violet, 9, 0, .9f, 1.0f, from: .1f); Ripple(m.P(0, 1, 6), 10, .08f, .9f); for (int i = 0; i < 12; i++) { float a = i * Mathf.Tau / 12; VfxBuild.Glow(g, Pink, new(MathF.Sin(a) * 6.3f, .25f, MathF.Cos(a) * 6.3f), i % 3 == 0 ? .8f : .45f, .05f * i, 4.0f, 1.2f); } }); m.On(1.42f, () => { m.Sound("spell/Blink/cast", 2); m.Sound("ui/click", 6); foreach (var f in m.Foes) { f.Freeze(true); f.Body.Tint(new(.62f, .52f, .8f)); } Ripple(m.P(0, 1, 6), 8, .05f, .5f); });
            (float T, int F)[] taps = [(2.05f, 2), (2.60f, 1), (3.15f, 0)]; foreach (float t in new[] { 1.81f, 2.36f, 2.91f, 3.46f }) { m.On(t - .02f, () => { var n = Node(m.Body, m.Yaw); Star(n, Pink, default, 4); Streaks(n, Pink, default, Vector3.Up, 180, 24, 8, .6f, .3f, 0); m.Sound("spell/Blink/cast", 4); }); m.On(t + .03f, () => { var n = Node(m.Body, m.Yaw); Star(n, Violet, default, 5); Dome(n, Pink, 1.5f, 0, .3f, 1.2f, from: .2f); }); }
            foreach (var (t, f) in taps) { int k = f; Bang(m, t, Pink, () => m.Foes[k].Chest, .5f, .1f); m.On(t, () => m.Sound("spell/Arcane Missiles/cast", 1)); Ball(m, Pink, t, 4.35f + .1f * (3.15f - t) - t, .34f, s => m.Foes[k].Chest + Vector3.Up * .1f * MathF.Sin(s * 5), s => 1 + .12f * MathF.Sin(s * 14), trail: false); } m.On(4.18f, () => { m.Sound("ui/click", 8); m.Sound("spell/Counterspell/cast", 3); Star(Free(m.Off), Light, default, 2.6f); foreach (var f in m.Foes) { f.Freeze(false); f.Body.Tint(default); } });
            foreach (var (t, f) in taps) { int k = f; float when = 4.35f + .1f * (3.15f - t); m.On(when, () => { var a = m.Foes[k].At; var g = Node(a, m.Yaw); m.Sound("spell/Arcane Explosion/hit", 5); m.Sound("spell/Pyroblast/hit", 1); Dome(g, Pink, 3.4f, 0, .55f, 1.6f, from: .1f); Star(g, Pink, Vector3.Up * 1.2f, 9); Floor(g, 0, Pink, 5, 0, .7f, 1.7f); Floor(g, 3, Violet, 2.6f, 0, 2, 1.7f); Streaks(g, Pink, Vector3.Up, Vector3.Up, 110, 60, 22, 1.2f, .5f); VfxBuild.Shockwave(g, Violet, 5, 0, .5f, 1.6f, .16f, .3f); Light_(a + Vector3.Up, Pink, 6, 14, .6f); m.Shake(.7f); m.Foes[k].Fling((a - m.P(0, 0, 9)).Normalized() * 5 + Vector3.Up * 9, new(-4, 2, k * 3 - 3)); if (k == 0) m.Slowly(.22f, .2f); }); }
        });
        // ── The planets circle round the hero and fall into one another.
        yield return new("Mage", "The orrery", 5.6f, "ReadySpellOmni", "18849 -2.6 9,18849 0 10.4,18849 2.6 9.2,18849 -1.2 12,18849 1.6 12.2", $"""
            0.0 s  {Mage_}
            0.45 s H 0 -.24 0 B 30 0 0 N 10 0 0 R -.04 .62 .32 L .08 .58 .34 W -.6 .8 .2 r .16 0 -.06 l -.16 0 .10
            0.80 o J 0 .45 0 H 0 .01 0 B -20 0 0 N -14 0 0 R .50 .94 0 L -.50 .94 0 W .6 .8 0 t 44 44 0 r .14 .06 -.06 l -.13 .10 .06
            1.02 i J 0 0 0 H 0 -.14 0 t 0 0 0 r .22 0 0 l -.22 0 0 B 6 0 0 N 0 0 0
            1.40 s H .14 -.26 0 r .38 0 .04 l -.32 0 -.02 T 0 16 8 B 0 14 12 N 0 20 0 R .54 .48 .16 W .95 .15 .2 L -.38 1.12 .04
            1.86 s H -.14 -.26 0 r .32 0 -.02 l -.38 0 .04 T 0 -16 -8 B 0 -14 -12 N 0 -20 0 R .38 1.12 .04 W .5 .9 0 L -.54 .48 .16
            2.40 s S 0 360 0 H 0 -.04 0 r .12 0 -.04 l -.12 0 .04 T 0 0 0 B -8 0 0 N -20 0 0 R .46 .94 .06 L -.46 .94 .06 W .4 1 0 t 24 24 0
            2.62 s H 0 -.18 0 B 12 0 0 R .34 .60 .10 L -.34 .60 .10 t 0 0 0
            2.92 o J 0 .85 0 H 0 0 0 R .12 1.12 .06 L -.12 1.12 .06 W .1 1 .1 B -18 0 0 N -28 0 0 r .10 .12 -.14 l -.08 .24 -.02 t 50 50 0
            3.10 s J 0 1.0 0 B -36 0 0 T -10 0 0 R .14 1.06 -.20 L -.14 1.06 -.20 W .1 .8 -.6 r .11 .28 -.30 l -.09 .34 -.24
            3.33 i J 0 0 .6 T 8 0 0 B 42 0 0 N -26 0 0 R .12 .52 .50 L -.12 .52 .50 W .1 .2 1 H 0 -.28 .08 l -.13 0 .38 r .14 0 -.34 t 40 0 0
            4.20 s B 24 0 0 H 0 -.18 .04 R .44 .84 .30 L -.44 .84 .30 W .4 .9 .2
            4.58 i R .06 .74 .38 L -.06 .74 .38 B 26 0 0 N -8 0 0 H 0 -.24 .06
            4.76 o R .48 .78 .02 L -.48 .78 .02 B -10 0 0 H 0 -.14 0 J 0 0 .2
            5.5 s  {Mage_}
            """, """
            0.0 34 6 5.6 1.4 .4 46
            0.9 26 6 6.6 1.6 .2 52
            2.3 -12 4 6.8 1.7 .2 54
            2.95 8 -4 7.8 2.4 .8 56
            3.6 34 7 12.0 2.0 6.0 56
            4.4 34 8 13.0 2.0 6.8 56
            5.6 30 11 13.0 1.8 6.6 52
            """, m =>
        {
            VfxPalette[] tones = [Flame_, Ice_, Pink, Leaf, Light, Violet, Water_]; Vector3 Core(float c) => c < 3.3f ? m.On_(0, Mathf.Lerp(2.9f, 2.7f, Ease((c - 2.9f) / .3f)), .3f) : m.P(0, 2.6f, .6f).Lerp(m.P(0, 1.7f, 10.2f), Out((c - 3.3f) / .6f)); for (int i = 0; i < 7; i++) { int k = i; float r = 1.3f + .30f * k, size = .19f + .06f * ((k * 3) % 4); Ball(m, tones[k], .75f + .06f * k, 2.95f - .75f - .06f * k, size, s => { float c = m.Clock, a = k * 1.9f + (3.4f - .32f * k) * (c - .75f), inn = Ease((c - 2.4f - .02f * k) / .5f), reach = r * (1 - inn) * Out(s / .4f); return m.On_(0, 1.35f, 0).Lerp(Core(c), inn) + m.D(new(MathF.Sin(a) * reach, MathF.Sin(a + k) * .38f * reach, MathF.Cos(a) * reach)); }); }
            m.On(3.33f, () => { Dust(m.Feet, 1.8f); m.Sound("swing/2", 5); }); m.On(.75f, () => { m.Sound("spell/Arcane Explosion/cast", 2); var n = Node(m.P(0, 1.35f, 0), m.Yaw); for (int i = 0; i < 4; i++) Cut(n, i % 2 == 0 ? Pink : Violet, 1.6f + .6f * i, 358, 14 * i - 20, .1f * i, 2.0f, .7f, 0, .96f, i % 2 == 1); Floor(Flat(m, 0, 0, 0), 1, Pink, 3, 0, 2.6f, 1); }); m.On(1.6f, () => m.Sound("spell/Arcane Missiles/pre", 2)); m.On(2.92f, () => { m.Sound("spell/Shadow Bolt/pre", 4); var n = Free(Core(2.92f)); Star(n, Violet, default, 8); Ripple(Core(2.92f), 5, .10f, .6f); m.Shake(.4f); });
            Ball(m, Violet, 2.92f, 1.72f, .85f, s => Core(s + 2.92f), s => s < .4f ? .4f + .3f * s : Mathf.Lerp(.55f, 1.35f, Ease((s - .4f) / .8f)) * (s > 1.5f ? Math.Max(.02f, 1 - (s - 1.5f) / .2f) : 1), dark: true); m.While(2.95f, 4.6f, k => { if (!m.Nth(3)) return; var at = Core(m.Clock); var n = Node(at, m.Yaw); float r = 1.3f + 1.6f * k; Cut(n, Violet, r * 1.5f, 300, 20, 0, .30f, 1.5f, 0, .55f, false, 14); Cut(n, Pink, r, 280, 200, .02f, .26f, 1.5f, 0, .6f, true, 14); FxLights.Add(at, Violet.Mid, 3.5f, 12, .15f); if (k > .5f) m.Shake(.25f); }); m.On(3.3f, () => { m.Say("strong", 2); m.Sound("spell/Shadow Bolt/cast", 4); });
            for (int i = 0; i < 5; i++) { int k = i; m.On(3.72f + .04f * i, () => { var f = m.Foes[k]; var a = f.At; f.Pose("H 0 0 0 B -20 20 0 R .40 .90 .10 L -.40 .84 -.10 r .16 .20 .10 l -.12 .06 -.14 t 40 40 0", 1.0f); f.Led(.86f - .04f * k, t => { var c = Core(m.Clock) + Vector3.Down * 1.0f; var d = a - c; float turn = 5 * t * t, near = 1 - Ease(t); return c + new Basis(Vector3.Up, turn) * (d with { Y = 0 }) * near + Vector3.Up * Mathf.Lerp(d.Y, 0, Ease(t)); }); }); } Hurried(m, 3.75f, 4.6f, () => Core(m.Clock), Violet);
            m.On(4.60f, () => { var at = m.P(0, 1.7f, 10.2f); m.Sound("spell/Arcane Explosion/hit", 6); m.Sound("spell/Thunder Clap/cast", 5); m.Slowly(.34f, .13f); var n = Node(at, m.Yaw); foreach (var (p, r, d) in new[] { (Pink, 6f, 0f), (Violet, 8f, .06f), (Ice_, 4.5f, .03f) }) Dome(n, p, r, d, .6f, 1.4f, from: .05f); Star(n, Pink, default, 16); for (int i = 0; i < 4; i++) Cut(n, tones[i], 4 + 1.6f * i, 358, 0, .05f * i, .6f, 1.5f, 0, .86f, false, 14); foreach (var p in tones) Streaks(n, p, default, Vector3.Up, 180, 20, 26, 1.3f, .6f, 3); Crash(m, m.P(0, 0, 10.2f), Violet, 5, new(.30f, .24f, .36f), 1.4f); Scatter(m, at, 10, 9); });
        });
        // ── Seven yards of fire on a handle.
        yield return new("Mage", "The whip of fire", 4.8f, "Ready1H", "18849 -2.2 5.4,18849 2.2 5.6,18849 0 7", $"""
            0.0 s  {Mage_} W .2 .5 .8
            0.48 s H .04 -.25 -.06 r .20 0 -.32 l -.14 0 .16 t 34 0 0 T 0 44 0 B 4 36 0 N 0 -66 0 R .34 .78 -.34 W .3 .4 -.9 L -.20 .72 .36
            0.85 i J -.5 0 1.0 H 0 -.25 .10 l -.16 0 .46 r .16 0 -.38 T 0 -24 0 B 14 -28 0 N 0 36 0 R -.10 .72 .48 W -.6 .1 .8 L -.42 .60 -.14
            1.05 o R -.46 .70 .08 W -1 0 -.1 B 10 -46 0
            1.35 s J -.3 0 1.1 H -.04 -.10 0 T 0 -50 0 B -4 -34 0 N 0 64 0 R -.36 .96 -.20 W -.7 .5 -.6 L -.20 .50 -.24 l -.13 0 .10 r .14 0 -.12 t 0 0 0
            1.68 i J .6 0 1.6 H 0 -.25 .08 r .20 0 .44 l -.16 0 -.36 t 0 34 0 T 0 22 0 B 12 26 0 N 0 -30 0 R .14 .74 .50 W .6 .1 .8
            1.88 o R .52 .72 .06 W 1 0 -.1 B 6 44 0
            2.10 s H 0 -.10 0 r .13 0 .06 l -.13 0 -.04 t 0 0 0 T 0 0 0 B -6 0 0 N 0 0 0 R .36 1.02 .04 W .6 .9 0 L -.40 .80 0
            2.48 l S 0 -200 0 R .32 1.08 .04 W .8 .6 0 H 0 0 0 t 24 24 0
            2.84 l S 0 -360 0 R .20 1.12 -.04 W .3 .9 -.5 H 0 -.20 0 B 14 0 0 t 0 0 0 L -.34 .50 -.10
            3.04 o J .4 1.3 1.7 H 0 0 0 B -32 0 0 T -8 0 0 R .16 1.14 -.20 W .1 .5 -.9 L -.30 1.06 .10 r .11 .22 -.30 l -.09 .34 -.10 t 50 50 0
            3.25 i J .4 0 2.2 T 10 0 0 B 48 0 0 N -24 0 0 H 0 -.31 .04 R .08 .34 .52 W 0 -.1 1 L -.38 .50 -.22 r .13 0 -.38 l -.12 0 .28 t 50 0 0
            4.0 s  B 40 0 0
            4.7 s  {Mage_} W .2 .5 .8
            """, """
            0.0 40 8 6.0 1.4 1.0 48
            0.9 46 11 7.8 1.4 2.0 52
            1.9 34 11 8.0 1.5 2.2 52
            2.8 42 2 8.2 2.0 2.2 56
            3.3 54 8 9.4 1.7 3.6 54
            4.8 50 10 9.8 1.6 4.0 50
            """, m =>
        {
            m.Bare(); m.On(3.25f, () => { Dust(m.Feet, 1.8f); m.Shake(.4f); }); var past = new List<(float T, Vector3 At, Vector3 Way)>(); m.While(.3f, 4.4f, k => { past.Add((m.Clock, m.Hand, m.Way)); if (past.Count > 90) past.RemoveAt(0); }); (Vector3 At, Vector3 Way) Then(float t) { for (int i = past.Count - 1; i > 0; i--) if (past[i - 1].T <= t) { float q = Math.Clamp((t - past[i - 1].T) / Math.Max(.0001f, past[i].T - past[i - 1].T), 0, 1); return (past[i - 1].At.Lerp(past[i].At, q), past[i - 1].Way.Lerp(past[i].Way, q).Normalized()); } return past.Count > 0 ? (past[0].At, past[0].Way) : (m.Hand, m.Way); }
            Vector3 Lash(float s, float k) { float far = 7.2f * Out(s / .4f) * Math.Clamp((3.55f - s) / .3f, .05f, 1); var (at, way) = Then(m.Clock - k * .20f); var p = m.Hand.Lerp(at, k) + way * far * k + Vector3.Up * .16f * MathF.Sin(k * 9 - s * 16) * k + Vector3.Down * .5f * k * k; if (p.Y < m.At.Y + .12f) p.Y = m.At.Y + .12f; return p; } Rope(m, Flame_, .42f, 3.6f, .20f, Lash, 40, 1.7f); Rope(m, Light, .42f, 3.6f, .07f, Lash, 40, 3); m.While(.45f, 3.6f, k => { if (!m.Nth(2)) return; for (int i = 0; i < 3; i++) { var a = Lash(m.Clock - .42f, .25f + .75f * GD.Randf()); Fires(Free(a), Flame_, default, .12f, 2, .75f, .8f, .45f); } FxLights.Add(Lash(m.Clock - .42f, .7f), Flame_.Mid, 2.6f, 8, .12f); }); m.On(.42f, () => m.Sound("spell/Scorch/cast", 3));
            foreach (var (t, f, w) in new[] { (.90f, 0, new Vector3(-6, 6, 3)), (1.70f, 1, new Vector3(6, 6, 3)) }) { int k = f; var v = w; m.On(t - .1f, () => { m.Sound("swing/2", 5); m.Say("attack", 0); }); Bang(m, t, Flame_, () => m.Foes[k].Chest, 1.3f, .45f); m.On(t, () => { m.Sound("spell/Fire Blast/hit", 5); m.Foes[k].Fling(m.D(v), new(2, 7, -v.X * .7f)); Floor(Node(m.Foes[k].At), 3, Flame_, 1.8f, 0, 2, 1.6f); }); } m.On(2.3f, () => m.Sound("swing/1", 4)); m.On(2.65f, () => m.Sound("swing/1", 5)); m.On(3.1f, () => { m.Say("strong", 4); m.Sound("swing/2", 6); });
            m.On(3.30f, () => { m.Sound("spell/Flamestrike/cast", 5); m.Sound("spell/Pyroblast/hit", 4); m.Slowly(.28f, .16f); m.Foes[2].Fling(m.D(new(0, 11, 7)), new(6, 0, 1)); m.Shake(1); for (int i = 0; i < 7; i++) { int k = i; m.On(m.Clock, () => { }); var g = Flat(m, 0, 0, 1.6f + 1.0f * k); Floor(g, 3, Flame_, 1.3f, 0, 2.2f, 2); Fires(g, Flame_, Vector3.Up * .1f, .6f, 9, 1.4f, 7 + k, .9f); Streaks(g, Flame_, Vector3.Up * .2f, Vector3.Up, 40, 8, 14); } var e = Flat(m, 0, 0, 7); Dome(e, Flame_, 3, 0, .5f, 1.4f, from: .1f); Floor(e, 0, Flame_, 4.4f, 0, .6f, 1.6f); Ripple(m.P(0, 1, 6), 5, .09f, .5f); Light_(m.P(0, 1.5f, 6), Flame_, 6, 15, .7f); });
        });
        // ── The hero breathes in, and a dragon breathes out.
        yield return new("Mage", "The dragon behind me", 4.8f, "ReadySpellOmni", "18849 0 9,18849 -2.2 10.4,18849 2.2 10.2,18849 -.8 12.4,18849 1.2 13", $"""
            0.0 s  {Mage_}
            0.34 s J 0 .25 0 R .32 .92 0 W .3 1 0 L -.28 1.16 0 B -18 0 0 N -20 0 0 H 0 .02 0 t 40 40 0 r .11 .04 -.12 l -.09 .12 -.02
            0.58 i J 0 0 .1 H 0 -.33 .04 B 52 0 0 N -12 0 0 L -.10 .03 .40 R .36 .44 .04 W .2 1 -.1 r .13 0 -.38 l -.12 0 .18 t 50 0 0
            1.0 s  B 44 0 0 N -36 0 0
            1.45 s H 0 -.02 -.04 B -28 0 0 T -6 0 0 N -20 0 0 R .54 .92 -.14 L -.54 .92 -.14 W .9 .5 -.2 r .16 0 -.10 l -.16 0 .12 t 0 0 0
            1.88 s H 0 -.16 -.14 B -36 0 0 R .50 .98 -.26 L -.50 .98 -.26 l -.13 .16 .24
            2.05 i J 0 0 .9 H 0 -.27 .14 T 8 0 0 B 26 0 0 N -26 0 0 R .12 .66 .48 L -.10 .80 .50 W 0 .12 1 l -.14 0 .48 r .16 0 -.44 t 36 0 0
            2.40 l J 0 0 .6 B 22 14 0
            2.80 l J 0 0 .3 B 26 -16 0
            3.15 l J 0 0 .1 B 22 10 0
            3.45 l J 0 0 -.1 B 24 0 0
            3.75 s H 0 -.12 0 T 0 0 0 B 38 0 0 N 12 0 0 R .28 .58 .20 W .1 1 .1 L -.14 .34 .16 l -.12 0 .16 r .13 0 -.12 t 0 0 0
            4.6 s  {Mage_} J 0 0 -.1
            """, """
            0.0 30 6 5.6 1.4 .6 48
            0.6 26 0 6.6 1.6 .4 52
            1.0 26 -10 9.0 3.0 .4 58
            1.8 40 -8 10.0 3.2 1.0 60
            2.3 56 2 12.0 2.8 3.8 60
            3.4 50 6 13.4 2.5 6.0 58
            5.2 40 10 13.4 2.0 7.0 52
            """, m =>
        {
            m.On(.6f, () => { m.Sound("spell/Dragon's Breath/pre", 3); m.Sound("spell/Flame Breath/pre", 2); var g = Flat(m, 0, 0, -1.6f); Floor(g, 3, Flame_, 4, 0, 4, 1.8f); Fires(g, Flame_, Vector3.Up * .2f, 3, 50, 2.4f, 11, 1.2f); Ripple(m.P(0, 2, -1.6f), 6, .08f, .7f); m.Shake(.4f); }); Phantom(m, Flame_, .65f, 3.7f, 18812, ["Fly", "Hover", "Stand", "ReadyUnarmed"], 3.5f, s => { float up = Out(s / .8f), c = s + .65f, back = .9f * Ease((c - .9f) / .8f) * (c < 2.0f ? 1 : Math.Max(0, 1 - (c - 2.0f) / .15f)); return (0, -4 * (1 - up) + 1.3f + .2f * MathF.Sin(s * 3), -3.4f - back + (c > 2.05f ? .9f : 0), 0); }, 1.5f, speed: 1.1f, solid: .5f); m.On(1.0f, () => m.Sound("voice/18812/aggro", 4)); m.While(.9f, 1.95f, k => { if (!m.Nth(2)) return; var n = Free(m.On_(0, 1.5f, .7f)); for (int i = 0; i < 2; i++) { var a = m.P(GD.Randf() * 8 - 4, GD.Randf() * 3, 3 + GD.Randf() * 5); var q = Node(a); Streaks(q, Flame_, default, q.ToLocal(n.GlobalPosition).Normalized(), 4, 3, 16, .9f, .4f, 0); } FxLights.Add(n.GlobalPosition, Flame_.Mid, 1 + 3 * k, 8, .12f); });
            m.On(2.02f, () => { m.Say("strong", 5); m.Sound("spell/Flame Breath/cast", 6); m.Sound("spell/Dragon's Breath/cast", 5); m.Shake(.8f); }); m.While(2.05f, 3.45f, k => { m.Shake(.32f); if (!m.Nth(1)) return; foreach (var (at, wide, many, speed) in new[] { (m.P(0, 3.3f, .4f), 15f, 9, 25f), (m.Hand.Lerp(m.Off, .5f) + m.Ahead * .3f, 9f, 4, 19f) }) { var n = Node(at, m.Yaw); var way = (n.ToLocal(m.P(0, .8f, 11.5f))).Normalized(); Puffs(n, Flame_, default, new Arpg.Client.Vfx.Burst { Amount = many, Lifetime = .62f, Direction = way, Spread = wide, VelocityMin = speed * .7f, VelocityMax = speed, Damping = speed * .35f, Size = 1.0f, SizeEnd = 3.4f, Shape = Arpg.Client.Vfx.Burst.Fire, Soot = .2f, Energy = .8f }); if (m.Nth(2)) Streaks(n, Light, default, way, wide, 4, speed * 1.5f, 1.3f, .45f, 0); } FxLights.Add(m.P(0, 2, 4 + 8 * GD.Randf()), Flame_.Mid, 5, 18, .14f); if (m.Nth(8)) Floor(Flat(m, GD.Randf() * 4 - 2, 0, 7 + GD.Randf() * 7), 3, Flame_, 2.6f, 0, 2.2f, 1.7f); });
            for (int i = 0; i < 5; i++) { int k = i; float t = 2.36f + .06f * i; m.On(t, () => { var f = m.Foes[k]; var a = f.At; f.Hit(); f.Pose("B 24 0 0 N 20 0 0 R .16 .86 .30 L -.16 .86 .30 H 0 -.10 -.05 l -.12 0 .22 r .13 0 -.2", .8f); f.Led(.8f, q => a + m.Ahead * 2.2f * q); }); m.On(3.1f + .07f * i, () => { Bang(m, m.Clock, Flame_, () => m.Foes[k].Chest, 1, .2f); m.Foes[k].Fling(m.D(new((k - 2) * 1.6f, 7, 10)), new(-6, 1, k - 2)); m.Sound("spell/Fire Blast/hit", 3); }); }
        });
        // ── One claps, five stand there. They cast like one.
        yield return new("Mage", "Five of me", 5.0f, "ReadySpellOmni", "18832 0 10.5 .8,18849 -2.4 9.6,18849 2.4 9.6", $"""
            0.0 s  {Mage_}
            0.40 s H 0 -.24 0 B 28 0 0 N 14 0 0 R -.04 .64 .32 L .08 .62 .34 W -.6 .8 .1 r .16 0 -.06 l -.16 0 .08
            0.62 o J 0 .35 0 H 0 .01 0 B -18 0 0 N -12 0 0 R .50 .92 .02 L -.50 .92 .02 W .7 .7 0 t 44 44 0 r .13 .05 -.05 l -.12 .08 .05
            0.78 i J 0 0 0 H 0 -.14 0 B 6 0 0 r .22 0 0 l -.22 0 0 t 0 0 0
            1.00 s H .13 -.25 0 r .38 0 .02 l -.30 0 0 T 0 0 8 B 0 12 12 N 0 14 0 R .50 .66 .20 W 1 0 .1 L -.42 1.02 .06
            1.30 s H -.13 -.25 0 r .30 0 0 l -.38 0 .02 T 0 0 -8 B 0 -12 -12 N 0 -14 0 R .32 1.08 .10 W -.2 1 .1 L -.50 .56 .16
            1.62 s S 0 360 0 H 0 -.04 0 r .12 0 -.10 l -.11 0 .12 T 0 0 0 B -6 0 0 N -10 0 0 R .14 1.10 .10 W .05 1 0 G .18
            2.05 s H 0 -.02 -.10 T -4 48 0 B -16 32 0 N 0 -70 0 l -.04 .38 .22 t 0 20 0 R .22 1.12 -.18 W .3 .7 -.7
            2.18 s B -22 36 0 H 0 -.02 -.12
            2.34 i J 0 0 .5 H 0 -.28 .14 T 8 -24 0 B 38 -22 0 N -16 30 0 l -.13 0 .48 r .16 0 -.42 t 40 0 0 R .04 .52 .52 W -.1 -.2 1 G .16
            2.60 o R -.16 .40 .46 W -.5 -.4 .8 B 44 -32 0
            3.10 s B 36 -24 0
            3.55 s G 0 J 0 0 .4 H 0 -.02 0 T 0 0 0 B -6 0 0 N -4 0 0 r .14 0 -.10 l -.14 0 .12 t 0 0 0 R .40 .66 .10 W .1 1 .05 L -.32 .52 -.08
            4.5 s  {Mage_}
            """, """
            0.0 160 6 5.6 1.4 .4 46
            0.9 170 5 7.6 1.6 .2 54
            1.7 186 -4 6.8 2.3 .3 66
            2.3 24 8 11.5 2.0 3.0 56
            3.0 20 9 12.5 2.0 6.0 56
            5.0 24 11 12.5 1.7 6.6 50
            """, m =>
        {
            (float X, float Z, VfxPalette P)[] five = [(-1.7f, .3f, Ice_), (1.7f, .3f, Flame_), (-3.3f, .9f, Violet), (3.3f, .9f, Leaf)]; m.On(.60f, () => { m.Sound("spell/Blink/cast", 4); m.Sound("spell/Arcane Explosion/cast", 2); var n = Node(m.Hand.Lerp(m.Off, .5f), m.Yaw); Star(n, Pink, default, 6); Ripple(m.Body, 5, .09f, .5f); Floor(Flat(m, 0, 0, 0), 0, Pink, 5, 0, .6f, 1.3f); }); foreach (var (x, z, p) in five) { float q = x, w = z; Copy(m, p, .66f, 3.2f, s => Put(m.P(q * Out(s / .4f) + m.Now.Go.X, m.Now.Go.Y, w * Out(s / .4f) + m.Now.Go.Z), new Basis(Vector3.Up, m.Yaw + q * .05f - Mathf.DegToRad(m.Now.Spin.Y))), energy: 1.3f, solid: .5f); m.On(1.05f, () => { var n = Node(m.P(q, 1.1f, w)); Star(n, p, default, 3); Dust(m.P(q, 0, w), 1.2f); }); }
            foreach (var (x, z, p) in new[] { (0f, 0f, Pink) }.Concat(five)) { float q = x, w = z; Ball(m, p, 1.45f, 1.30f, .46f, s => { float c = s + 1.45f, y = m.Now.R.Y * m.Me.Tall + .55f; var over = m.P(q, y, w + (m.Now.R.Z) * m.Me.Tall); return c < 2.33f ? over : m.P(q, 2.0f, w + .9f).Lerp(m.P(0, 1.6f, 10.2f), Ease((c - 2.33f) / .42f)) + m.D(new(q * .55f, 1.2f, 0)) * MathF.Sin(Math.Clamp((c - 2.33f) / .42f, 0, 1) * Mathf.Pi); }, s => .15f + .85f * Ease(s / .7f)); } m.On(1.5f, () => m.Sound("spell/Pyroblast/pre", 3)); m.Blade(2.2f, 2.65f, Pink.Mid); m.On(2.22f, () => m.Sound("swing/2", 5)); m.On(2.30f, () => { m.Say("strong", 4); m.Say("attack", 0); m.Sound("spell/Frostbolt/cast", 3); m.Sound("spell/Pyroblast/cast", 3); m.Shake(.3f); });
            m.On(2.75f, () => { m.Sound("spell/Pyroblast/hit", 5); m.Sound("spell/Arcane Explosion/hit", 5); m.Sound("spell/Frost Nova/hit", 3); m.Slowly(.30f, .15f); var g = Flat(m, 0, 0, 10.2f); float d = 0; foreach (var p in new[] { Pink, Ice_, Flame_, Violet, Leaf }) { Dome(g, p, 3 + 9 * d, d, .55f, 1.4f, from: .1f); Streaks(g, p, Vector3.Up, Vector3.Up, 130, 34, 24, 1.3f, .6f, 5, d); Floor(g, 0, p, 4 + 12 * d, d, .7f, 1.4f); Cut(g, p, 3 + 10 * d, 358, 0, d, .5f, 1.6f, 1.6f, .85f, false, 90); d += .05f; } Star(g, Light, Vector3.Up * 1.6f, 13); Crash(m, m.P(0, 0, 10.2f), Pink, 4.4f, new(.34f, .28f, .38f), 1.3f); Scatter(m, m.P(0, 0, 9), 8, 9); });
        });
        // ── The hero sits down in the air, and a hundred needles of light look where the hero looks.
        yield return new("Mage", "A hundred needles", 5.6f, "ReadySpellOmni", "18849 -3 9,18849 -1 10.6,18849 1.2 9.4,18849 3 11", $"""
            0.0 s  {Mage_}
            0.40 s H 0 -.28 0 B 32 0 0 R .38 .40 -.16 L -.38 .40 -.16 W .6 .3 -.7 r .15 0 -.10 l -.15 0 .10
            0.90 o J 0 1.45 0 S 0 360 0 H 0 0 0 B -16 0 0 N -12 0 0 R .50 .94 0 L -.50 .94 0 W .8 .6 0 r .10 .08 -.16 l -.07 .28 .08 t 50 50 0
            1.40 s J 0 1.6 0 r .16 .34 .10 l -.16 .34 .12 R .24 .60 .22 L -.24 .60 .22 W 1 .05 0 H 0 -.02 0 B 6 0 0 N 16 0 0 t 10 10 0
            2.10 s J 0 1.7 0 N 6 0 0
            2.40 s T 0 44 0 B -6 36 0 N 0 -66 0 R .36 .90 -.28 W .6 .5 -.7 L -.30 .82 .30 r .13 .06 -.34 l -.08 .40 .20 t 50 20 0
            2.60 i T 0 -28 0 B 14 -36 0 N 0 46 0 R -.12 .74 .48 W -.7 .1 .8 L -.42 .66 -.12 r .13 .24 -.38 l -.10 .08 .18
            2.76 o R -.46 .76 .06 W -1 .1 -.2
            2.98 s T 0 -46 0 B -4 -32 0 N 0 62 0 R -.34 .94 -.18 W -.7 .6 -.5 l -.11 .10 -.30 r .10 .38 .20 t 20 50 0
            3.18 i T 0 28 0 B 12 36 0 N 0 -44 0 R .20 .74 .50 W .7 .1 .7 l -.11 .24 -.36 r .11 .08 .18
            3.34 o R .52 .74 .08 W 1 .1 -.2
            3.58 s T 0 0 0 B -36 0 0 N -10 0 0 R .12 1.14 -.18 L -.12 1.12 -.18 W .1 .6 -.8 r .11 .26 -.34 l -.09 .32 -.28 t 50 50 0
            3.80 i J 0 1.4 .3 B 46 0 0 N -28 0 0 R .10 .50 .50 L -.12 .50 .48 W 0 -.1 1 r .12 .16 -.34 l -.10 .24 .12
            4.05 s B 40 0 0
            4.40 i J 0 0 .5 H 0 -.31 0 B 40 0 0 N -14 0 0 r .13 0 -.36 l -.12 0 .20 t 50 0 0 R .24 .50 .28 W 0 1 .05 L -.32 .08 .22
            4.80 s B 36 0 0
            5.5 s  {Mage_}
            """, """
            0.0 34 5 5.6 1.5 .4 46
            0.9 60 0 6.4 2.2 .2 52
            1.5 150 0 6.4 2.7 .2 52
            2.1 140 0 7.0 2.8 .4 54
            2.6 44 5 9.0 2.5 3.0 56
            4.0 34 8 10.6 2.1 4.6 56
            5.6 30 9 10.0 1.7 3.8 50
            """, m =>
        {
            Stroke(m, Pink, 2.50f, 2.6f, 210, 8, back: true); Stroke(m, Violet, 3.08f, 2.6f, 210, -8); Stroke(m, Pink, 3.70f, 2.8f, 190, 90); foreach (float a in new[] { 2.5f, 3.08f, 3.70f }) m.On(a, () => m.Sound("swing/2", 4)); m.On(4.4f, () => { Dust(m.Feet, 1.8f); m.Shake(.3f); m.Sound("step/human-male", 3); }); m.On(.5f, () => { m.Sound("spell/Arcane Missiles/pre", 3); var g = Flat(m, 0, 0, 0); Floor(g, 1, Violet, 2.6f, 0, 4.4f, 1.1f); Mist(g, new(.5f, .3f, .7f, .4f), Vector3.Up * .2f, Vector3.Right, 180, 20, 5, 1.6f, .9f, ring: .6f); }); m.While(.6f, 4.6f, k => { if (m.Nth(6)) Motes(Node(m.Feet + Vector3.Down * .2f), Pink, .7f, 5, 1.1f, -1.4f, .12f, 4, 0, 0); m.Extra = Vector3.Up * .06f * MathF.Sin(m.Clock * 3); }); const int many = 36; for (int i = 0; i < many; i++) { int k = i; int ring = k < 12 ? 0 : 1; float a = (k - (ring == 0 ? 0 : 12)) * Mathf.Tau / (ring == 0 ? 12 : 24) + ring * .13f, r = ring == 0 ? 1.35f : 2.05f, born = 1.25f + .022f * k, goes = 2.45f + .040f * k; Vector3 Rest_(float c) => m.On_(MathF.Sin(a + (c - 1.2f) * .5f) * r, 1.15f + MathF.Cos(a + (c - 1.2f) * .5f) * r, -.55f); Vector3 Mark() => m.Foes[k % 4].Chest + m.D(new(GD.Randf() * .5f - .25f, GD.Randf() * .8f - .4f, 0)); Vector3 mark = default; Vector3 Aim() => mark == default ? mark = Mark() : mark; m.On(goes, () => mark = Mark());
                Lead(m, born, goes - born + .02f, () => Arms("22802", k % 3 == 0 ? Violet : Pink, 1.3f, 2.2f), s => { var at = Rest_(s + born); return new Transform3D(Along((m.P(0, 1.2f, 10) - at).Normalized()) * Basis.FromScale(Vector3.One * Out(s / .15f)), at); }); Hurl(m, "22802", k % 3 == 0 ? Violet : Pink, 1.3f, goes, .20f, () => Rest_(goes), () => Aim(), .1f, 0, .03f, 2.2f, () => { var n = Free(Aim()); Star(n, Pink, default, 1.9f); Streaks(n, Pink, default, Vector3.Up, 180, 6, 9, .5f, .25f, 2); FxLights.Add(Aim(), Pink.Mid, 1.8f, 5, .15f); m.Sound("spell/Arcane Missiles/hit", 0); m.Foes[k % 4].Body.Flash(.5f); if (k % 4 == 0) { m.Foes[k % 4].Hit(); m.Shake(.14f); } }); if (k % 5 == 0) m.On(goes, () => m.Sound("spell/Arcane Missiles/cast", 2)); }
            m.On(2.4f, () => m.Say("attack", 2)); m.On(4.16f, () => { m.Sound("spell/Arcane Explosion/hit", 5); m.Slowly(.18f, .22f); m.Shake(.7f); foreach (var f in m.Foes) { var g = Node(f.At, m.Yaw); Dome(g, Pink, 2, 0, .45f, 1.4f, from: .1f); Star(g, Pink, Vector3.Up * 1.2f, 6); Floor(g, 0, Pink, 2.8f, 0, .5f, 1.4f); Floor(g, 3, Violet, 1.6f, 0, 1.4f, 1.5f); } Scatter(m, m.P(0, 0, 6), 7, 7); });
        });
        // ── A mountain grows. Then a hand closes.
        yield return new("Mage", "The glacier", 5.4f, "ReadySpellOmni", "18849 -1.4 8.6,18849 1.4 8.8,18849 0 10.6", $"""
            0.0 s  {Mage_}
            0.36 s J 0 .45 0 G .20 R .12 1.14 .04 W .02 1 -.1 B -20 0 0 N -8 0 0 H 0 .02 0 t 50 50 0 r .11 .10 -.18 l -.09 .22 .02
            0.58 i J 0 0 .1 H 0 -.31 .02 B 40 0 0 N -12 0 0 R .12 .50 .38 W 0 1 .03 G .14 r .13 0 -.36 l -.12 0 .22 t 50 0 0
            0.80 s B 44 0 0
            1.10 s J 0 0 1.0 H 0 -.28 .12 T 10 0 0 B 30 0 0 G 0 R .26 .34 .46 W .1 -.2 1 L -.22 .30 .48 l -.14 0 .46 r .16 0 -.42 t 40 0 0
            1.38 s B 38 0 0 R .22 .22 .42 L -.22 .20 .42
            1.70 i J 0 .75 1.2 H 0 0 0 T -4 0 0 B -28 0 0 N -26 0 0 R .30 1.16 .04 W .2 1 -.1 L -.30 1.18 .04 t 50 50 0 r .10 .06 -.26 l -.08 .30 .06
            2.02 i J 0 0 1.2 H 0 -.16 0 t 0 0 0 r .18 0 -.10 l -.18 0 .12 B -12 0 0
            2.45 s H 0 -.08 0 B -22 0 0 N -22 0 0
            2.95 s H .04 -.12 -.06 T 0 50 0 B 0 42 0 N 0 -78 0 G .18 R .28 .88 -.28 W .4 .7 -.6 l -.05 .32 .24 r .13 0 -.10 t 0 10 0
            3.14 s B -6 48 0 H .05 -.13 -.08
            3.32 i J 0 0 1.8 H 0 -.24 .10 T 4 -30 0 B 12 -38 0 N -4 54 0 R -.06 .72 .48 W -.5 0 .9 l -.14 0 .46 r .16 0 -.40 t 40 0 0
            3.52 o R -.40 .82 .10 W -.9 .4 -.4 B 4 -54 0 G .14
            4.2 s  R -.36 .78 .08 B 4 -46 0
            5.1 s  {Mage_}
            """, """
            0.0 34 7 5.6 1.3 .6 46
            0.6 36 4 6.2 1.4 .8 50
            1.3 36 0 8.4 1.9 2.6 54
            1.75 32 -5 11.6 3.0 4.6 58
            2.5 28 -4 12.6 3.4 5.0 58
            3.1 34 3 8.6 1.9 3.0 54
            3.6 30 5 12.6 2.8 5.6 56
            5.4 28 9 12.6 2.0 6.0 50
            """, m =>
        {
            Stroke(m, Ice_, 3.22f, 3.2f, 230, -6, back: true); m.On(3.2f, () => m.Sound("swing/2", 6)); m.On(.58f, () => { m.Shake(.4f); m.Sound("spell/War Stomp/cast", -2); }); m.On(.6f, () => { m.Sound("spell/Frost Nova/cast", 3); Floor(Flat(m, 0, 0, .6f), 2, Ice_, 2.4f, 0, 3.4f, 1.4f); }); m.On(1.0f, () => { m.Sound("spell/Cone of Cold/cast", 3); Floor(Flat(m, 0, 0, 9.4f), 2, Ice_, 6.2f, 0, 5, 1.5f); Floor(Flat(m, 0, 0, 9.4f), 1, Ice_, 5, 0, 1.6f, 1.1f); m.Shake(.3f); }); for (int i = 0; i < 7; i++) { int k = i; m.On(.95f + .06f * i, () => VfxBuild.Spikes(Flat(m, 0, 0, 1.6f + .95f * k), 1, Frozen, Ice_.Mid, 1, [(new(.4f, 0, 0), .5f + .1f * k, .16f, .4f), (new(-.35f, 0, .3f), .5f + .1f * k, .16f, .4f)], 0, 2.4f, .01f, outward: true)); }
            m.On(1.30f, () => { m.Say("attack", 1); m.Sound("spell/Ice Barrier/cast", 4); var g = Flat(m, 0, 0, 9.4f); VfxBuild.Spikes(g, 1, Frozen, Ice_.Mid, 1.0f, Crown(16, 3.6f, 1.9f, .55f), 0, 2.05f, .012f, outward: true); VfxBuild.Spikes(g, 1, Frozen, Ice_.Mid, 1.0f, Crown(11, 2.3f, 3.4f, .30f), .12f, 1.93f, .014f, outward: true); Mist(g, new(.7f, .86f, 1, .5f), Vector3.Up * .2f, Vector3.Up, 86, 40, 9, 2.6f, 1.5f, ring: 2.4f); m.Shake(.6f); }); m.On(1.70f, () => { m.Sound("spell/Frost Nova/hit", 5); var g = Flat(m, 0, 0, 9.4f); VfxBuild.Spikes(g, 1, Frozen, Ice_.Mid, 1.1f, [(new(0, 0, .02f), 7.6f, 1.55f, 0), (new(1.2f, 0, .5f), 5.6f, 1.1f, .10f), (new(-1.2f, 0, .3f), 5.9f, 1.1f, .10f), (new(.2f, 0, -1.1f), 4.6f, 1.0f, .12f), (new(-.4f, 0, 1.3f), 5.1f, 1.0f, .12f)], 0, 1.63f, .03f, outward: true); m.Shake(.9f); Ripple(m.P(0, 2, 9), 7, .06f, .7f); Light_(m.P(0, 3, 8), Ice_, 4, 18, 1); });
            for (int i = 0; i < 3; i++) { int k = i; m.On(1.34f, () => { var f = m.Foes[k]; f.Hit(); var a = f.At; var to = m.P((k - 1) * -1.2f, 2.6f + .9f * (k % 2), 8.0f + .2f * k); f.Body.Tint(new(.45f, .75f, 1)); f.Pose("B -18 0 0 N -24 0 0 R .36 .96 .10 L -.34 .70 -.12 r .14 .12 .16 l -.12 .02 -.10 t 40 40 0", 2.4f); f.Led(.9f, t => a.Lerp(to, Out(t))); }); m.On(2.2f, () => m.Foes[k].Freeze(true)); m.On(2.26f, () => m.Foes[k].Led(1.2f, t => m.P((k - 1) * -1.2f, 2.6f + .9f * (k % 2), 8.0f + .2f * k))); } m.On(2.6f, () => m.Sound("spell/Icy Veins/cast", 2));
            m.On(3.32f, () => { m.Say("strong", 3); m.Sound("ui/click", 4); Star(Free(m.Hand), Ice_, default, 3); }); m.On(3.38f, () => { m.Sound("spell/Shield Slam/hit", 5); m.Sound("spell/Frost Nova/hit", 6); m.Sound("spell/Thunder Clap/cast", 4); m.Slowly(.30f, .15f); var g = Flat(m, 0, 0, 9.4f); foreach (float y in new[] { 1f, 2.6f, 4.4f, 6f }) { Shards(g, Ice_, Vector3.Up * y, Vector3.Up * .3f, 180, 50, 13, .75f - .06f * y, 1.3f, 12); Shards(g, Blade, Vector3.Up * y, Vector3.Up * .3f, 180, 26, 9, .4f, 1.3f, 12); } Dome(g, Ice_, 7, 0, .6f, 1.2f, 2, from: .2f); Mist(g, new(.76f, .9f, 1, .6f), Vector3.Up * 2, Vector3.Up, 180, 50, 11, 3, 1.5f, ring: 1); Floor(g, 0, Ice_, 8, 0, .8f, 1.5f); Star(g, Blade, Vector3.Up * 3, 14); Ripple(m.P(0, 2.5f, 9), 9, .10f, .6f); m.Shake(1.2f); foreach (var f in m.Foes) { f.Freeze(false); f.Body.Tint(default); } Scatter(m, m.P(0, 0, 9.4f), 6, 6); });
        });
        // ── The hero turns round, walks away and snaps two fingers.
        yield return new("Mage", "The snap", 5.4f, "ReadySpellOmni", "18849 -2.4 6.6,18849 0 7.6,18849 2.4 6.8,18832 0 11 .8", $"""
            0.0 s  {Mage_}
            0.30 s H .02 -.07 0 T 0 24 0 B 0 26 0 N 0 40 0 R .32 .60 .24 W .3 .3 1 L -.26 .50 .02 r .12 0 -.04 l -.11 0 .08
            0.62 s S 0 150 0 H .02 -.04 0 T 0 16 0 B 0 18 0 N 0 24 0 R .27 .45 .02 W .10 -.22 1 L -.26 .46 .02
            0.86 s S 0 180 0 H 0 -.02 0 T 0 0 0 B 0 0 0 N 0 0 0 r .08 0 .01 l -.08 .05 -.06
            1.02 l J 0 0 -0.42 H 0.015 -.045 0 r .08 0 0.21 l -.08 .035 -0.2 t 0 38 0 T 0 -9 2 B 1 13 -3 N 0 -4 0 L -.25 .47 0.17 R .25 .45 -0.1
            1.20 l J 0 0 -0.84 H 0.030 -.012 0 r .07 0 .01 l -.08 .13 -.04 t 0 24 0 T 0 0 3 B 0 0 -3 N 0 0 0 L -.26 .46 .02 R .26 .45 .02
            1.38 l J 0 0 -1.26 H -0.015 -.045 0 l -.08 0 0.21 r .08 .035 -0.2 t 38 0 0 T 0 9 -2 B 1 -13 3 N 0 4 0 L -.25 .47 -0.13 R .25 .45 0.14
            1.56 l J 0 0 -1.68 H -0.030 -.012 0 l -.07 0 .01 r .08 .13 -.04 t 24 0 0 T 0 0 -3 B 0 0 3 N 0 0 0 L -.26 .46 .02 R .26 .45 .02
            1.74 l J 0 0 -2.10 H 0.015 -.045 0 r .08 0 0.21 l -.08 .035 -0.2 t 0 38 0 T 0 -9 2 B 1 13 -3 N 0 -4 0 L -.25 .47 0.17 R .25 .45 -0.1
            1.92 l J 0 0 -2.52 H 0.030 -.012 0 r .07 0 .01 l -.08 .13 -.04 t 0 24 0 T 0 0 3 B 0 0 -3 N 0 0 0 L -.26 .46 .02 R .26 .45 .02
            2.10 l J 0 0 -2.94 H -0.015 -.045 0 l -.08 0 0.21 r .08 .035 -0.2 t 38 0 0 T 0 9 -2 B 1 -13 3 N 0 4 0 L -.25 .47 -0.13 R .25 .45 0.14
            2.28 l J 0 0 -3.36 H -0.030 -.012 0 l -.07 0 .01 r .08 .13 -.04 t 24 0 0 T 0 0 -3 B 0 0 3 N 0 0 0 L -.26 .46 .02 R .26 .45 .02
            2.44 s J 0 0 -3.54 H .055 -.03 0 r .10 0 -.03 l -.17 0 .12 t 0 0 0 T 0 -6 8 B -3 0 -9 N 6 -62 0 R .30 .46 -.02 L -.33 .80 .22 F -.7 -.7 -.1
            2.60 s N 8 -66 0 L -.34 .86 .20
            2.70 i L -.36 .79 .24 N 6 -60 0
            2.92 s L -.35 .74 .22 B 9 0 -6 N 10 -20 0 H .05 -.06 .02
            3.20 s L -.27 .50 .08 B 4 0 -3 N 0 0 0 H .02 -.03 0
            3.40 l J 0 0 -3.96 H 0.015 -.045 0 r .08 0 0.21 l -.08 .035 -0.2 t 0 38 0 T 0 -9 2 B 1 13 -3 N 0 -4 0 L -.25 .47 0.17 R .25 .45 -0.1
            3.59 l J 0 0 -4.38 H 0.030 -.012 0 r .07 0 .01 l -.08 .13 -.04 t 0 24 0 T 0 0 3 B 0 0 -3 N 0 0 0 L -.26 .46 .02 R .26 .45 .02
            3.78 l J 0 0 -4.80 H -0.015 -.045 0 l -.08 0 0.21 r .08 .035 -0.2 t 38 0 0 T 0 9 -2 B 1 -13 3 N 0 4 0 L -.25 .47 -0.13 R .25 .45 0.14
            3.97 l J 0 0 -5.22 H -0.030 -.012 0 l -.07 0 .01 r .08 .13 -.04 t 24 0 0 T 0 0 -3 B 0 0 3 N 0 0 0 L -.26 .46 .02 R .26 .45 .02
            4.16 l J 0 0 -5.64 H 0.015 -.045 0 r .08 0 0.21 l -.08 .035 -0.2 t 0 38 0 T 0 -9 2 B 1 13 -3 N 0 -4 0 L -.25 .47 0.17 R .25 .45 -0.1
            4.35 l J 0 0 -6.06 H 0.030 -.012 0 r .07 0 .01 l -.08 .13 -.04 t 0 24 0 T 0 0 3 B 0 0 -3 N 0 0 0 L -.26 .46 .02 R .26 .45 .02
            4.54 l J 0 0 -6.48 H -0.015 -.045 0 l -.08 0 0.21 r .08 .035 -0.2 t 38 0 0 T 0 9 -2 B 1 -13 3 N 0 4 0 L -.25 .47 -0.13 R .25 .45 0.14
            4.73 l J 0 0 -6.90 H -0.030 -.012 0 l -.07 0 .01 r .08 .13 -.04 t 24 0 0 T 0 0 -3 B 0 0 3 N 0 0 0 L -.26 .46 .02 R .26 .45 .02
            4.92 l J 0 0 -7.32 H 0.015 -.045 0 r .08 0 0.21 l -.08 .035 -0.2 t 0 38 0 T 0 -9 2 B 1 13 -3 N 0 -4 0 L -.25 .47 0.17 R .25 .45 -0.1
            5.11 l J 0 0 -7.74 H 0.030 -.012 0 r .07 0 .01 l -.08 .13 -.04 t 0 24 0 T 0 0 3 B 0 0 -3 N 0 0 0 L -.26 .46 .02 R .26 .45 .02
            """, """
            0.0 22 6 5.6 1.4 1.0 48
            0.9 18 5 6.0 1.4 -.6 48
            2.2 10 1 4.6 1.45 -3.26 46
            2.5 14 0 3.1 1.5 -3.46 44
            2.74 14 0 3.1 1.5 -3.46 44
            3.05 9 0 5.0 1.9 -3.26 56
            5.4 5 1 6.0 1.8 -7.14 56
            """, m =>
        {
            foreach (float t in new[] { 1.02f, 1.38f, 1.74f, 2.10f, 3.40f, 3.78f, 4.16f, 4.54f, 4.92f }) m.On(t, () => m.Sound("step/human-male", 0)); m.On(1.2f, () => { foreach (var f in m.Foes) f.Body.Go(f.Body.First(["Run", "Walk"])!, 1); foreach (var f in m.Foes) { var a = f.At; f.Led(1.55f, t => a - m.Ahead * 3.2f * t); } }); m.On(1.6f, () => { foreach (var f in m.Foes) { var g = Node(f.At, m.Yaw); Floor(g, 1, Flame_, 1.6f, 0, 1.3f, 1.2f); g.Update = (x, _) => { if (!f.Lies && !f.Flying) x.GlobalPosition = f.At; }; } m.Sound("spell/Flamestrike/pre", 2); });
            m.On(2.70f, () => { m.Sound("ui/click", 9); m.Sound("spell/Fire Blast/cast", 2); var n = Free(m.Off); Star(n, Light, default, 2.2f); Streaks(n, Flame_, default, Vector3.Up, 180, 14, 5, .4f, .3f, 3); FxLights.Add(m.Off, Flame_.Mid, 3, 5, .25f); }); (float T, int F)[] go = [(2.86f, 3), (2.98f, 0), (3.08f, 2), (3.2f, 1)]; foreach (var (t, f) in go) { int k = f; m.On(t, () => { var a = m.Foes[k].At; var g = Node(a, m.Yaw); m.Sound("spell/Pyroblast/hit", 6); m.Sound("spell/Thunder Clap/cast", 3); Fires(g, Flame_, Vector3.Up * .3f, 1.8f, 50, 2.6f, 13, 1.4f); Fires(g, Flame_, Vector3.Up * 1.4f, 1.0f, 30, 3.2f, 7, 1.1f, .05f); Dome(g, Flame_, 4.4f, 0, .5f, 1.4f, from: .1f); Star(g, Light, Vector3.Up * 1.4f, 11); Floor(g, 0, Flame_, 5.4f, 0, .7f, 1.7f); Floor(g, 3, Flame_, 3, 0, 2.4f, 2); Mist(g, new(.13f, .10f, .09f, .8f), Vector3.Up * 2, Vector3.Up, 50, 22, 7, 3.4f, 1.9f, .15f); Boulders(g, Flame_, 9, 2, 4, .32f, 0, 1.3f, 1.2f); Streaks(g, Light, Vector3.Up, Vector3.Up, 90, 40, 24, 1.3f, .6f); Ripple(a + Vector3.Up * 1.4f, 6, .09f, .6f); Light_(a + Vector3.Up * 2, Flame_, 7, 22, .9f); m.Shake(.8f); var d = m.P((k - 1) * 3, 0, 9) - a; m.Foes[k].Fling(d.Normalized() * 6 + Vector3.Up * 11, new(5, 2, k - 1)); if (k == 1) m.Slowly(.4f, .22f); }); }
            m.While(2.86f, 4.4f, k => { FxLights.Add(m.P(0, 2.2f, 2.5f), Flame_.Mid, 5 * (1 - k), 16, .12f); });
        });
    }
    static readonly Color Frozen_ = new(.62f, .82f, 1);
    /// <summary>Dust and light are drawn towards a place.</summary>
    static void Hurried(Moment m, float from, float to, Func<Vector3> centre, VfxPalette p) => m.While(from, to, k => { if (!m.Nth(2)) return; var c = centre(); for (int i = 0; i < 2; i++) { float a = GD.Randf() * Mathf.Tau, r = 3 + GD.Randf() * 3; var at = c + new Vector3(MathF.Sin(a) * r, GD.Randf() * 3 - 1.6f, MathF.Cos(a) * r); var n = Node(at); Streaks(n, p, default, n.ToLocal(c).Normalized(), 5, 4, 15, 1.1f, .38f, 0); } });
}
