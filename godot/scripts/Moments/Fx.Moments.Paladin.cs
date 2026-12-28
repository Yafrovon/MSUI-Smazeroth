using Arpg.Client.Vfx;
using Godot;
namespace Legends;

public static partial class Fx
{
    static IEnumerable<Moment> Paladins()
    {
        yield return new("Paladin", "Heaven opens", 4.4f, "Ready2H", "18849 0 5.2,18849 -2.3 6.4,18849 2.2 6.6", """
            0.0 s  R .14 .56 .20 G .22 W .15 .75 .55 r .13 0 -.10 l -.10 0 .10 H 0 -.03 0 E .6 -.5 -.1 F -.6 -.5 -.1
            0.42 s R .20 .34 .06 G .22 W .55 -.45 .35 H .02 -.16 -.03 T 12 14 0 B 16 14 6 N -4 -10 0
            0.95 o R .10 1.19 .03 G 0 L -.36 .62 -.10 W .02 1 -.04 H 0 .02 .01 T -4 0 0 B -16 0 0 N -34 0 0 r .13 0 -.08 l -.12 0 .08 t 22 22 0 E .5 -.2 -.5 F -.5 -.3 -.6
            1.5 s  L -.42 .74 -.12 J 0 .55 0 t 38 48 0 B -20 0 0 r .10 -.02 -.10 l -.09 .03 -.02
            2.3 s  L -.44 .80 -.10 J 0 .80 0 B -22 0 0
            2.6 s  R .06 1.15 -.10 G .20 W 0 .72 -.70 B -30 0 0 J 0 .95 0 N -12 0 0 E .7 .1 .2 F -.7 .1 .2
            2.80 i R .03 .42 .44 G .20 W 0 -.30 .95 J 0 0 .9 H 0 -.30 .02 T 20 0 0 B 34 0 0 N -12 0 0 t 0 0 0 r .16 0 -.34 l -.13 0 .20 E .6 -.3 -.2 F -.6 -.3 -.2
            3.6 s  B 30 0 0 H 0 -.29 .02
            4.3 s  R .16 .58 .16 G .22 W .1 .85 .45 H 0 -.03 0 T 0 0 0 B 0 0 0 N 0 0 0 r .13 0 -.08 l -.10 0 .12 J 0 0 .9
            """, """
            0.0 28 6 6.2 1.3 1.0 44
            0.8 46 -2 5.6 1.9 .6 46
            1.3 40 -14 9.0 4.4 .6 62
            2.35 58 -14 9.5 4.4 1.2 62
            2.85 62 9 12.0 2.2 3.0 52
            3.8 40 13 12.5 1.7 3.6 46
            5.2 34 12 12.0 1.6 3.4 46
            """, m =>
        {
            m.On(.1f, () => m.Say("attack", -4)); m.On(.85f, () => { m.Sound("spell/Blessing of Might/cast", 2); m.Say("charge", 3); var n = Node(m.P(0, 0, 0), m.Yaw); Floor(n, 1, Light, 2.6f, 0, 2.2f, 1.1f); Floor(n, 0, Light, 3.4f, 0, .6f, 1); Motes(n, Light, 1.6f, 60, 2, 4.4f, .14f); });
            m.On(1.0f, () => { var n = Node(m.P(0, 0, 0), m.Yaw); Heaven(n, Gold, 8.6f, 3.4f, 1.9f); m.Sound("spell/Holy Light/cast", 4); }); m.On(1.25f, () => { var n = Node(m.P(0, 0, 0), m.Yaw); Post(n, Light, .55f, 12, 0, 1.45f, 1.7f); Post(n, Gold, 1.5f, 12, .05f, 1.4f, .6f); Feathers(n, Light, 2.2f, 26, 6, 2.6f, .45f); m.Shake(.35f); });
            m.While(1.2f, 2.75f, k => { if (m.Nth(3)) { var tip = m.Hand + m.Way * 1.5f; var n = Node(tip); Star(n, Light, default, 1.2f + 2.2f * k); Streaks(n, Gold, default, Vector3.Up, 180, 4, 7, .5f, .3f, -4); FxLights.Add(tip, Light.Mid, 2 + 2.5f * k, 10, .12f); } });
            m.On(2.25f, () => { var g = Node(m.P(0, 0, 6), m.Yaw); Floor(g, 1, Justice, 4.4f, 0, 1.2f, 1.4f); foreach (var f in m.Foes) f.Body.Strike(["CombatWound"], .3f, 1.2f); }); m.On(2.62f, () => m.Say("strong", 3));
            m.On(2.50f, () => { var g = Node(m.P(0, 0, 6), m.Yaw); Drop(g, Maul, Justice, default, 9.5f, 20, 0, .32f, 1.9f, 9, 8, -.03f, 2.0f); }); m.On(2.80f, () => { m.Sound("spell/Thunder Clap/cast", 5); m.Slowly(.32f, .16f); Crash(m, m.P(0, 0, 6), Justice, 4.6f, new(.30f, .33f, .42f), 1.15f); var h = Node(m.P(0, 0, 2.3f), m.Yaw); Floor(h, 0, Light, 3.4f, 0, .6f, 1.2f); Floor(h, 3, Light, 2.2f, 0, 2.6f, 1.5f); });
            m.On(2.86f, () => { m.Foes[0].Fall(); m.Foes[1].Fling(m.D(new(-5, 8, 3)), new(3, 2, -5)); m.Foes[2].Fling(m.D(new(5.5f, 9, 3)), new(4, -2, 5)); });
        });
        // ── The hammer throw of the old games: three turns, then it flies.
        yield return new("Paladin", "Hammer throw", 3.7f, "Ready2H", "18849 0 14.5,18849 -1.7 16,18849 1.8 15.8,18849 .3 17.6", $"""
            0.0 s  {Two}
            0.35 s R .06 .60 .36 L -.06 .60 .36 G 0 W .2 0 1 S 0 60 0 H 0 -.10 -.05 T -6 0 0 B 12 24 0 E .5 -.6 0 F -.5 -.6 0
            1.80 i S 0 -1075 0 R .04 .70 .40 L -.04 .70 .40 H 0 -.13 -.10 T -16 0 0 B -4 0 0 N 0 0 0 J 0 0 1.6 r .15 0 -.02 l -.15 0 .06
            2.00 o S 0 -1100 0 R .20 1.14 .20 L -.18 1.16 .18 B -26 0 0 T -8 0 0 N -14 0 0 t 34 34 0 H 0 .02 0 W 0 1 .4
            2.55 s S 0 -1080 0 B -10 0 0 t 0 0 0 H 0 -.04 0 J 0 0 1.7 R .26 .90 .24 L -.30 .84 .20
            3.4 s  {Two} S 0 -1080 0
            """, """
            0.0 34 9 6.6 1.3 .6 46
            1.2 62 14 8.6 1.4 1.0 50
            1.85 74 10 9.5 1.6 3.0 52
            2.3 26 9 12.0 2.2 7.5 56
            2.9 22 12 13.0 1.8 9.0 54
            4.4 24 11 12.0 1.7 9.5 50
            """, m =>
        {
            m.Bare(); Vector3 Head() => m.Hand + (m.Front + Vector3.Up * .12f).Normalized() * 2.9f; Lead(m, .30f, 1.52f, () => Arms(Maul, Justice, 3.2f, 2, true), s => Put(Head(), m.Front), Justice, 1.0f); m.On(.3f, () => { m.Say("attack", -2); var n = Free(m.At); Chain(n, Light, () => m.Hand, () => Head() - m.Front * 1.1f, 0, 1.52f, .12f, .05f, 1.6f, .06f); });
            foreach (var (t, r) in new[] { (.95f, 3.2f), (1.3f, 3.6f), (1.52f, 4.0f), (1.70f, 4.3f) }) m.On(t, () => { var n = Node(m.Feet, m.Yaw); Cut(n, Justice, r, 350, 6, 0, .34f, 1.4f, 1.3f, .74f, true); m.Sound("swing/2", 2); Mist(n, new(.56f, .48f, .44f, .4f), Vector3.Up * .1f, Vector3.Right, 180, 12, r * 2, 1.6f, .7f, ring: r * .5f); m.Shake(.16f); });
            m.On(1.80f, () => { m.Say("strong", 4); Star(Free(m.Hand), Justice, default, 5); Ripple(m.Body, 3.5f, .07f, .4f); }); Hurl(m, Maul, Justice, 3.2f, 1.82f, .62f, () => m.Hand + m.Ahead * 1.5f, () => m.P(0, .9f, 15), 2.6f, 2.2f, .9f, 2.1f, () => { m.Sound("spell/Hammer of Justice/hit", 4); m.Sound("spell/Thunder Clap/cast", 4); m.Slowly(.28f, .16f); Crash(m, m.P(0, 0, 15), Justice, 4, new(.30f, .33f, .42f), 1.1f); foreach (var (f, v) in m.Foes.Zip(new Vector3[] { new(.5f, 9, 9), new(-7, 7, 4), new(7, 8, 4), new(1, 11, 6) })) f.Fling(m.D(v), new(5, 1, -v.X * .7f)); });
        });
        // ── A prayer, and three angels answer it.
        yield return new("Paladin", "The angels answer", 5.0f, "Ready2H", "18849 0 7.5,18849 -2.6 8.4,18849 2.6 8.4", $"""
            0.0 s  {Two}
            0.55 s H 0 -.27 -.03 r .10 0 -.32 l -.11 0 .17 t 48 0 0 B 16 0 0 N 30 0 0 R .02 .50 .27 L -.03 .56 .26 G 0 W 0 -1 .04 E .7 -.2 0 F -.7 -.2 0
            1.9 s  N 36 0 0 B 19 0 0
            2.25 s N -26 0 0 B -4 0 0
            3.35 s H 0 -.02 0 r .13 0 -.10 l -.10 0 .12 t 0 0 0 R .16 .60 .20 L -.12 .62 .20 W 0 -.9 .3 N 0 0 0
            3.75 o R .12 1.17 .05 W 0 1 .1 L -.42 .80 -.02 B -12 0 0 N -16 0 0
            4.7 s  {Two}
            """, """
            0.0 150 8 5.0 1.2 .4 44
            1.2 128 3 4.8 1.2 .5 44
            1.9 40 -8 8.6 3.0 1.6 56
            3.2 32 2 11.0 3.0 3.6 58
            5.6 38 6 10.5 2.1 3.2 50
            """, m =>
        {
            m.On(.55f, () => { var n = Flat(m, 0, 0, 0); Floor(n, 1, Light, 2.2f, 0, 2.8f, 1); Motes(n, Light, 1.8f, 60, 2.6f, 2.6f, .12f); m.Sound("spell/Blessing of Might/cast", 0); }); m.On(.75f, () => { var n = Flat(m, 0, 0, 0); Post(n, Light, .9f, 13, 0, 2.3f, .8f); m.Sound("spell/Holy Light/pre", 2); });
            m.On(1.7f, () => { Heaven(Flat(m, 0, 0, 4.5f), Gold, 9.5f, 3.6f, 2.6f); m.Sound("spell/Holy Light/cast", 3); }); (float X, float When, VfxPalette P)[] three = [(-2.6f, 2.35f, Silver), (2.6f, 2.7f, Silver), (0, 3.25f, Light)];
            foreach (var (x, when, p) in three) { bool last = x == 0; float z = last ? 7.5f : 8.4f, begin = when - 1.0f; Phantom(m, p, begin, 1.75f, 5233, ["Fly", "Stand"], last ? 4.6f : 3.4f, s => { float wait = Ease(s / .55f), dive = In((s - .55f) / .45f), gone = Out((s - 1.0f) / .75f); return (Mathf.Lerp(x * 1.5f, x, dive), 9 - 4.2f * wait - 4.6f * dive + 9 * gone, Mathf.Lerp(3.2f, z, dive) + 4 * gone, 0); }, 1.7f, speed: 1.5f, solid: .5f); int k = last ? 0 : x < 0 ? 1 : 2; m.On(when, () => { var g = Flat(m, x, 0, z); Cut(g, p, last ? 4 : 3, 200, last ? 90 : x < 0 ? 40 : -40, 0, .5f, 1.9f, 1.5f, .4f); Star(g, p, Vector3.Up * 1.2f, 5); Feathers(g, p, 1.6f, 16, 2.6f); Floor(g, 0, p, last ? 5 : 3, 0, .6f, 1.4f); Lay(g, 1, p, last ? 3.4f : 2.2f, 0, 1.8f, 1.1f); m.Sound("spell/Holy Shock/hit", 3); Light_(m.P(x, 1.4f, z), p, 5, 10, .5f); m.Shake(last ? .9f : .4f); m.Foes[k].Fling(m.D(new(x * 1.6f, last ? 10 : 7, 5)), new(4, 0, -x)); if (last) { m.Slowly(.26f, .18f); Post(g, Light, 1.6f, 12, 0, .9f, 1.4f); Dome(g, Light, 4, 0, .55f, 1.2f, from: .1f); } }); }
            m.On(3.75f, () => { m.Say("cheer", 2); Star(Free(m.Hand + m.Way * 1.4f), Light, default, 3.4f); });
        });
        // ── A shield as high as a house. The hero strikes it and it answers with light.
        yield return new("Paladin", "The gate", 4.2f, "Ready2H", "18849 0 9,18849 -1.3 11,18849 1.2 11.5,18849 0 13.5", $"""
            0.0 s  {Two}
            0.40 s L -.14 1.10 .16 G 0 R .26 .60 -.10 W .3 .3 -.9 B -14 -10 0 N -10 0 0 H 0 0 0 F -.8 0 .1
            0.68 i L -.10 .40 .44 H 0 -.25 .06 T 14 0 0 B 26 14 0 N -14 0 0 r .14 0 -.30 l -.13 0 .22 t 34 0 0
            1.25 s B 18 10 0
            1.65 s L -.24 .74 .30 R .38 .80 -.28 W .4 .5 -.7 T 0 34 0 B -6 34 0 N 0 -48 0 H .02 -.12 -.04 t 0 0 0
            1.88 i R -.02 .74 .46 W -.15 .15 1 T 6 -22 0 B 14 -24 0 N 0 26 0 H 0 -.13 .10 l -.12 0 .34
            3.3 s  R -.02 .72 .44 B 12 -22 0
            4.0 s  {Two}
            """, """
            0.0 40 8 5.6 1.3 .6 46
            0.7 62 5 6.6 1.6 1.0 48
            1.3 56 2 9.5 2.6 1.8 54
            2.0 74 5 14.0 2.4 6.5 56
            3.2 66 7 15.0 2.3 7.0 54
            4.8 50 9 12.0 1.9 5.0 50
            """, m =>
        {
            Lead(m, .12f, .58f, () => Arms(Aegis, Gold, 1.3f, 1.8f, true), s => Put(m.Off + m.Ahead * .12f, new Basis(Vector3.Up, m.Yaw), Out(s / .25f))); m.On(.12f, () => { m.Say("attack"); m.Sound("spell/Holy Shield/cast", 1); });
            m.On(.68f, () => { m.Sound("spell/Shield Slam/hit", 4); m.Sound("spell/Consecration/cast", 1); m.Shake(.7f); var g = Flat(m, 0, 0, .9f); Floor(g, 0, Gold, 3.6f, 0, .6f, 1.6f); Shards(g, Gold, Vector3.Up * .2f, Vector3.Up, 70, 30, 9); Streaks(g, Light, Vector3.Up * .2f, Vector3.Up, 80, 30, 16); });
            Lead(m, .80f, 2.7f, () => Arms(Aegis, Light, 5.4f, 1.5f, true), s => { float hit = s > 1.08f ? MathF.Exp(-(s - 1.08f) * 7) * MathF.Sin((s - 1.08f) * 48) * .10f : 0; return Put(m.P(0, -2.6f + 5.4f * Out(s / .5f), 2.5f), new Basis(Vector3.Up, m.Yaw) * new Basis(Vector3.Right, hit)); }); m.On(.8f, () => { var g = Flat(m, 0, 0, 2.5f); Lay(g, 0, Light, 4.4f, 0, 2.8f, 1.2f); Mist(g, new(.6f, .5f, .44f, .5f), Vector3.Up * .2f, Vector3.Up, 80, 30, 7, 2, 1.2f, ring: 2); Boulders(g, Gold, 9, 2.6f, 1.6f, .3f, 0, 1); m.Sound("spell/Divine Shield/cast", 3); m.Shake(.4f); }); m.Blade(1.7f, 1.95f, Light.Mid); m.Glow(1.3f, .8f, Light.Mid, .4f);
            m.On(1.88f, () => { m.Say("strong", 3); m.Sound("spell/Hammer of Wrath/hit", 4); m.Sound("spell/Holy Wrath/cast", 4); m.Slowly(.14f, .2f); var a = m.P(0, 1.5f, 2.3f); Star(Free(a), Light, default, 7); Ripple(a, 5, .08f, .5f); m.Shake(1); }); Ray(m, Light, 1.92f, 1.35f, 4.4f, () => m.P(0, 2.5f, 2.7f), () => m.P(0, 1.9f, 27), 1.5f); Ray(m, Gold, 1.96f, 1.25f, 2.2f, () => m.P(0, 2.5f, 2.7f), () => m.P(0, 1.9f, 27), 1.6f);
            m.While(1.95f, 3.2f, k => { m.Shake(.34f); if (!m.Nth(3)) return; var n = Flat(m, 0, 2.4f, 3 + 14 * GD.Randf()); Streaks(n, Light, default, Vector3.Forward, 14, 5, 34, 1.4f, .4f, 0); FxLights.Add(m.P(0, 2, 4 + 10 * k), Light.Mid, 4, 14, .15f); }); m.On(1.95f, () => { for (int i = 0; i < 5; i++) { var g = Flat(m, 0, 0, 4.5f + 3.2f * i); Floor(g, 3, Light, 2.4f, i * .04f, 2.4f, 1.6f); } });
            for (int i = 0; i < 4; i++) { int k = i; m.On(2.02f + .05f * i, () => { var f = m.Foes[k]; f.Hit(); var a = f.At; f.Led(.9f, t => a + m.Ahead * 5 * t * t); }); m.On(2.9f + .06f * i, () => m.Foes[k].Fling(m.D(new(k * 1.2f - 1.8f, 7, 11)), new(-7, 0, 1))); }
        });
        // ── On a horse of light with a lance of the sun.
        yield return new("Paladin", "The joust", 4.1f, "Ready2H", "18849 0 11,18849 .4 14,18849 -.4 17", $"""
            0.0 s  {Two}
            0.45 s H 0 -.20 0 B 24 0 0 R .20 .40 .20 L -.20 .40 .20 G 0 W 0 .8 .6
            0.80 o J 0 1.2 .4 H 0 0 0 B 0 0 0 r .22 .16 .06 l -.22 .16 .06 R .30 1.05 .05 L -.16 .62 .30 W 0 1 .2 t 0 0 0
            1.10 s J 0 .42 .8 R .26 .60 .06 L -.10 .60 .34 W .02 .06 1 T 8 0 0 B 10 8 0 N -12 0 0 E .7 .1 -.6
            1.45 s J 0 .42 1.2 B 16 10 0
            2.95 i J 0 .42 21 T 12 0 0 B 20 10 0
            3.35 o J 0 .9 25 R .26 1.0 .1 W 0 1 .3 B -10 0 0 T 0 0 0
            3.7 s  J 0 0 26.5 H 0 -.20 0 B 20 0 0 r .16 0 -.22 l -.14 0 .22
            4.3 s  J 0 0 27 {Two}
            """, """
            0.0 60 8 6.0 1.4 .6 46
            1.1 78 5 6.4 1.6 1.4 48
            1.9 70 5 8.0 1.6 5.0 52
            2.6 58 6 9.5 1.6 14.0 56
            3.0 40 7 9.0 1.6 21.5 56
            3.4 24 6 8.0 1.7 25.0 52
            4.4 150 6 6.0 1.3 26.6 48
            """, m =>
        {
            m.Bare(); Phantom(m, Light, .55f, 2.85f, 14583, ["Run"], 2.55f, s => (0, -2.2f * (1 - Out(s / .3f)), m.Now.Go.Z + .1f, 0), 1.6f, true, 1.7f, solid: .62f); m.On(.5f, () => { var g = Flat(m, 0, 0, .8f); Floor(g, 1, Light, 2.8f, 0, 1.1f, 1.2f); Motes(g, Light, 1.6f, 40, 1.4f, 4); Post(g, Light, 1.2f, 6, 0, .6f, 1); m.Sound("spell/Blessing of Might/cast", 3); }); Wield(m, Lance, Dawn, 4.8f, .85f, 3.3f, .30f, 1.9f); m.On(1.45f, () => { m.Say("charge", 4); m.Sound("spell/Charge/cast", 2); });
            m.While(1.45f, 3.0f, k => { m.Extra = Vector3.Up * .09f * MathF.Abs(MathF.Sin(m.Clock * 13)); if (m.Nth(3)) { Dust(m.Feet + Vector3.Down * .4f, 1.1f); var n = Node(m.Feet + Vector3.Up * 1.2f, m.Yaw); Streaks(n, Light, new(0, 0, 1), Vector3.Back, 26, 5, 6 + 16 * k, .9f, .4f, 0); FxLights.Add(m.Body, Light.Mid, 2.4f, 9, .14f); } if (k > .35f && m.Nth(4)) { var c = Node(m.Hand + m.Way * 2.6f, m.Yaw); Cut(c, Dawn, 1.5f + 1.2f * k, 300, 90, 0, .16f, 1, 0, .5f); } });
            float[] whens = [2.44f, 2.62f, 2.77f]; for (int i = 0; i < 3; i++) { int k = i; Bang(m, whens[i], Dawn, () => m.Foes[k].Chest, 1.1f, .6f); m.On(whens[i], () => { m.Sound("spell/Mortal Strike/hit", 4); m.Foes[k].Fling(m.D(new((k % 2 * 2 - 1) * 6, 8 + k, 13)), new(6, 3, 0)); if (k == 2) m.Slowly(.16f, .2f); }); }
            m.On(3.36f, () => { var n = Node(m.Feet, m.Yaw); Feathers(n, Light, 1.4f, 22, 2); Star(n, Light, Vector3.Up, 6); Dome(n, Light, 2.6f, 0, .4f, 1, from: .2f); m.Sound("spell/Holy Nova/cast", 1); }); m.On(3.7f, () => { Dust(m.Feet, 2); m.Shake(.3f); });
        });
        // ── A great shield hangs in the air like a gong. Three strokes.
        yield return new("Paladin", "The gong", 4.4f, "Ready2H", "18849 0 6.4,18849 -2.6 7.6,18849 2.4 8", $"""
            0.0 s  {Two}
            0.85 s R .34 .82 -.26 G .18 W .55 .5 -.7 T 0 38 0 B -4 34 0 N 0 -50 0 H .03 -.08 -.04
            1.10 i R -.16 .72 .40 W -.85 .15 .5 T 4 -26 0 B 10 -34 0 N 0 20 0 H -.03 -.12 .05
            1.55 s R -.36 .84 -.02 W -.8 .5 -.4 T 0 -46 0 B -4 -34 0 N 0 60 0
            1.95 s
            2.15 i R .10 .74 .44 W .1 .15 1 T 4 16 0 B 10 20 0 N 0 -20 0
            2.75 s R .12 1.14 -.06 W .1 .6 -.8 T -6 0 0 B -22 0 0 N -8 0 0 H 0 .02 -.02 t 20 20 0
            3.10 s B -26 0 0
            3.30 i R .02 .56 .48 W 0 .05 1 T 12 0 0 B 26 0 0 H 0 -.22 .08 t 0 0 0 l -.12 0 .28
            4.3 s  {Two}
            """, """
            0.0 -30 8 7.0 1.6 .8 48
            1.0 -46 5 7.6 1.8 1.4 50
            2.1 -40 6 9.5 1.9 2.6 52
            3.2 -34 7 11.0 2.0 3.4 54
            5.2 -26 11 12.0 1.8 3.8 50
            """, m =>
        {
            Vector3 Gong() => m.P(-.1f, 1.95f, 2.0f); float[] beats = [1.10f, 2.15f, 3.30f]; Lead(m, .25f, 3.75f, () => Arms(Disk, Gold, 3.0f, 1.6f, true), s => { float swing = 0; foreach (float b in beats) { float since = s + .25f - b; if (since > 0) swing = MathF.Exp(-since * 2.4f) * MathF.Sin(since * 11) * .42f; } var hang = Gong() + Vector3.Up * 1.7f; var b_ = new Basis(m.Right, -swing); return Put(hang + b_ * Vector3.Down * 1.7f, b_ * new Basis(Vector3.Up, m.Yaw), Out(s / .4f)); }); m.On(.25f, () => { Star(Free(Gong()), Gold, default, 6); m.Sound("spell/Holy Shield/cast", 2); });
            for (int i = 0; i < 3; i++) { int k = i; float t = beats[i]; m.Blade(t - .2f, t + .05f, Light.Mid); m.On(t, () => { float r = 6 + 3 * k; var a = Gong(); var n = Flat(m, 0, 0, 2); var v = Node(a, m.Yaw); Star(v, Light, default, 5 + k * 2); for (int q = 0; q < 3 + k; q++) { Cut(v, q % 2 == 0 ? Gold : Light, 2.4f + 1.5f * q + k, 358, 0, .07f * q, .5f, 1.3f - .15f * q, 0, .88f, false, 90); Floor(n, 0, q % 2 == 0 ? Gold : Light, r * (.5f + .22f * q), .06f * q, .7f, 1.3f); } Ripple(a, r, .10f, .7f); Light_(a, Light, 5 + k, 16, .5f); m.Sound("parry/heavy", 6); m.Sound("spell/Holy Nova/cast", 1 + k); m.Shake(.35f + .3f * k); if (k < 2) foreach (var f in m.Foes) { f.Hit(); f.Pose("R .12 .93 .06 L -.12 .93 .06 E .9 .2 0 F -.9 .2 0 B 34 0 0 N 24 0 0 H 0 -.14 0", 1.15f); var from = f.At; f.Led(.35f, q => from + m.Ahead * .7f * Out(q)); } else { m.Slowly(.24f, .18f); m.Say("strong", 3); Dome(n, Light, 8, 0, .7f, 1, from: .1f); foreach (var (f, w) in m.Foes.Zip(new Vector3[] { new(0, 8, 13), new(-6, 7, 11), new(6, 8, 10) })) f.Fling(m.D(w), new(-7, 0, w.X * .4f)); } }); }
        });
        // ── Wings of twelve swords.
        yield return new("Paladin", "Wings of swords", 4.7f, "Ready2H", "18849 0 8.5,18849 -2 9.4,18849 2.1 9.2,18849 .2 10.8", $"""
            0.0 s  {Two}
            0.55 s H 0 -.24 0 B 34 0 0 N 4 0 0 R .16 .40 .26 L -.20 .40 .20 G 0 W .1 .3 .95 r .15 0 -.16 l -.13 0 .14
            1.00 s B 38 0 0
            1.25 o H 0 .02 0 B -20 0 0 N -14 0 0 R .40 .86 -.10 L -.40 .86 -.10 W .5 .8 -.1 t 30 30 0
            1.45 s H 0 -.18 0 B 20 0 0 R .30 .50 -.10 L -.30 .50 -.10 t 0 0 0
            1.95 o J 0 4.0 1.6 H 0 0 0 B -16 0 0 N 8 0 0 R .40 .90 -.08 L -.40 .90 -.08 r .08 .04 -.10 l -.07 .16 .06 t 50 30 0
            2.75 s J 0 4.4 2.0 R .10 1.16 -.02 L -.04 1.18 -.02 G .2 W 0 .6 -.8 B -22 0 0 N 20 0 0
            3.08 i J 0 0 7.0 T 18 0 0 B 30 0 0 N -14 0 0 R .02 .44 .46 W 0 -.25 .97 H 0 -.28 .04 r .15 0 -.32 l -.13 0 .20 t 40 0 0
            4.0 s  B 26 0 0
            4.8 s  {Two} J 0 0 7
            """, """
            0.0 24 8 5.4 1.3 .4 46
            0.9 16 3 5.2 1.5 .4 48
            1.4 14 -2 7.2 2.0 .4 52
            2.0 24 -9 9.5 4.2 1.4 56
            2.75 34 -6 10.0 4.0 2.6 58
            3.15 42 10 13.0 2.0 7.0 54
            5.4 36 12 12.5 1.6 7.4 48
            """, m =>
        {
            for (int side = -1; side <= 1; side += 2) for (int i = 0; i < 6; i++) { int q = side, k = i; float tall = 2.9f - .22f * k; Lead(m, .95f + .05f * k, 2.12f - .05f * k, () => Arms(Ashes, k % 2 == 0 ? Light : Silver, tall, 1.6f), s => { float c = m.Clock, open = Out((c - 1.05f - .04f * k) / .35f), flap = c > 1.45f && c < 2.9f ? .32f * MathF.Sin((c - 1.45f) * 9) : 0, dive = Ease((c - 2.72f) / .2f), a = Mathf.DegToRad(Mathf.Lerp(8 + 3 * k, 34 + 21 * k, open) + Mathf.RadToDeg(flap)); a = Mathf.Lerp(a, 2.5f + .06f * k, dive); var way = m.D(new Vector3(q * MathF.Sin(a), MathF.Cos(a), -.35f)).Normalized(); return Put(m.On_(q * .16f, m.Me.Tall * .78f, -.26f) + way * .35f, way); }); }
            m.On(.95f, () => { m.Sound("spell/Avenging Wrath/cast", 4); m.Say("attack"); }); m.On(1.25f, () => { var n = Node(m.Body, m.Yaw); Star(n, Light, default, 7); Feathers(n, Light, 1.6f, 30, .6f); Ripple(m.Body, 4, .07f, .5f); Floor(Flat(m, 0, 0, 0), 0, Light, 4, 0, .6f, 1.4f); m.Shake(.4f); FxLights.Add(m.Body, Light.Mid, 5, 13, .6f); }); m.On(1.6f, () => { Dust(m.Feet, 2.6f); var g = Flat(m, 0, 0, .3f); Floor(g, 0, Light, 3.4f, 0, .5f, 1.4f); Mist(g, new(.6f, .5f, .44f, .5f), Vector3.Up * .1f, Vector3.Right, 180, 26, 9, 2, .8f, ring: .8f); m.Sound("swing/2", 4); });
            m.While(1.6f, 3.0f, k => { if (m.Nth(3)) { Motes(Node(m.Feet), Light, .8f, 4, 1, -1.5f, .12f); FxLights.Add(m.Body, Light.Mid, 3, 11, .15f); } }); m.Glow(2.2f, 1.2f, Light.Mid, .5f); m.Blade(2.78f, 3.12f, Light.Mid); m.On(2.78f, () => m.Say("strong", 4)); m.On(2.5f, () => Floor(Flat(m, 0, 0, 8.8f), 1, Light, 4.6f, 0, 1.0f, 1.2f));
            m.On(3.08f, () => { m.Sound("spell/Holy Wrath/cast", 4); m.Sound("spell/Thunder Clap/cast", 4); m.Slowly(.3f, .16f); Crash(m, m.P(0, 0, 8.6f), Light, 4.6f, new(.42f, .34f, .26f), 1.15f); Lay(Flat(m, 0, 0, 8.6f), 1, Light, 4.4f, .1f, 1.6f, 1.1f); foreach (var (f, v) in m.Foes.Zip(new Vector3[] { new(0, 9, 8), new(-7, 7, 4), new(7, 8, 4), new(1, 11, 7) })) f.Fling(m.D(v), new(5, 1, -v.X * .7f)); });
            for (int i = 0; i < 12; i++) { float a = i * Mathf.Tau / 12; var at = new Vector3(MathF.Sin(a) * 3.7f, 0, MathF.Cos(a) * 3.7f); float when = 3.02f + .035f * i; int k = i; m.On(when, () => { Drop(Flat(m, 0, 0, 8.6f), Ashes, k % 2 == 0 ? Light : Silver, at, 2.6f, 9, 0, .16f, 1.5f, 7, Mathf.RadToDeg(a) + 180, .16f, 1.7f); if (k % 3 == 0) m.Sound("hit/2/plate", 0); }); }
        });
        // ── Chains from both hands. Whoever hangs on them comes along.
        yield return new("Paladin", "Chains of the just", 3.9f, "Ready2H", "18849 0 8.5,18849 -3.4 7.6,18849 3.4 7.8,18849 1.7 9.8", $"""
            0.0 s  {Two}
            0.50 s R .34 .74 -.30 L -.34 .74 -.30 G 0 W .3 .3 -.9 B -16 0 0 N 8 0 0 H 0 -.08 -.06 T -4 0 0
            0.72 i R .20 .82 .42 L -.20 .82 .42 W .1 .2 1 B 22 0 0 N -14 0 0 H 0 -.10 .08 l -.12 0 .30 r .13 0 -.22
            1.15 s R .16 .66 .34 L -.16 .66 .34 B -4 0 0 T -14 0 0 H 0 -.17 -.12 N 10 0 0
            1.70 s R .15 .66 .36 L -.15 .66 .36 H .02 -.19 -.14
            1.98 i R .36 .46 -.30 L -.36 .46 -.30 B -14 0 0 T -20 0 0 H 0 -.22 -.16 N 16 0 0
            2.35 s R .36 .30 -.18 G .16 W .3 -.6 -.7 T 6 40 0 B 14 30 0 N -4 -50 0 H .02 -.24 0 E .6 -.3 -.5
            2.62 i R -.04 1.10 .26 W -.1 .8 .5 T -4 -24 0 B -14 -26 0 N -10 26 0 H 0 .03 .05 t 34 10 0 J 0 .3 .5
            2.85 o R -.20 1.14 -.02 W -.3 .7 -.7 J 0 0 .6
            3.8 s  {Two} J 0 0 .6
            """, """
            0.0 150 8 6.0 1.4 1.0 46
            0.7 132 5 7.5 1.5 2.6 50
            1.7 118 6 8.6 1.5 3.0 50
            2.1 96 6 8.0 1.5 2.0 48
            2.65 84 0 8.5 2.4 2.0 54
            4.6 70 8 9.5 1.8 2.4 48
            """, m =>
        {
            m.Bare(); m.On(2.0f, () => { m.Bare(false); m.Sound("spell/Holy Shock/cast", 0); }); m.On(.72f, () => { m.Say("strong", 1); m.Sound("spell/Stormstrike/cast", 1); m.Sound("swing/1", 4); for (int i = 0; i < 4; i++) { var f = m.Foes[i]; bool right = i is 2 or 3; Chain(Free(m.At), i % 2 == 0 ? Justice : Light, () => right ? m.Hand : m.Off, () => f.Chest, .02f * i, 1.36f, .15f, .35f, 1.7f, .16f); } });
            for (int i = 0; i < 4; i++) { int k = i; Bang(m, .94f + .03f * i, Justice, () => m.Foes[k].Chest, .9f, .25f); m.On(.95f + .03f * i, () => { m.Sound("hit/1/plate", 2); m.Foes[k].Hit(); m.Foes[k].Pose("B -16 0 0 T -14 0 0 H 0 -.14 -.10 R .30 .60 .20 L -.30 .60 .20 N 12 0 0 r .14 0 .26 l -.14 0 .20", 1.1f); var a = m.Foes[k].At; m.Foes[k].Led(.95f, t => a - (a - m.At).Normalized() * .8f * t + m.Right * .05f * MathF.Sin(t * 60)); }); }
            m.On(1.86f, () => { m.Say("attack", 3); m.Sound("swing/2", 5); m.Shake(.3f); (float X, float Z)[] to = [(0, 2.1f), (-.95f, 2.3f), (1.0f, 2.3f), (.4f, 2.9f)]; for (int i = 0; i < 4; i++) { var f = m.Foes[i]; var a = f.At; var b = m.P(to[i].X, 0, to[i].Z); f.Free(); f.Led(.34f, t => a.Lerp(b, In(t) * .5f + t * .5f) + Vector3.Up * 1.1f * MathF.Sin(t * Mathf.Pi)); } }); m.On(2.2f, () => { Dust(m.P(0, 0, 2.3f), 2.4f); foreach (var f in m.Foes) f.Hit(); });
            m.Glow(2.1f, .9f, Light.Mid, .3f); m.Blade(2.40f, 2.8f, Light.Mid); m.On(2.56f, () => { m.Say("strong", 4); m.Sound("spell/Crusader Strike/cast", 4); m.Sound("spell/Holy Wrath/cast", 2); m.Slowly(.24f, .17f); var g = Flat(m, 0, 0, 2.2f); Face(g, Light, Vector3.Up * 1.6f, 3.4f, -90, 0, .5f, 1.9f); Post(g, Light, 1.7f, 13, 0, .9f, 1.5f); Star(g, Light, Vector3.Up * 1.4f, 8); Floor(g, 0, Light, 5, 0, .6f, 1.5f); Floor(g, 3, Light, 3, 0, 2.2f, 1.6f); Streaks(g, Gold, Vector3.Up, Vector3.Up, 26, 60, 26, 1.3f, .6f); Ripple(g.GlobalPosition + Vector3.Up * 1.4f, 5, .09f, .5f); m.Shake(1); Light_(m.P(0, 2, 2), Light, 6, 14, .6f); foreach (var (f, v) in m.Foes.Zip(new Vector3[] { new(.3f, 17, 3), new(-2.6f, 15, 2), new(2.6f, 14, 2.4f), new(1, 16, 4) })) f.Fling(m.D(v), new(-5, 1, v.X)); });
        });
        // ── The hero lifts the sun out of the ground and presses it on somebody's head.
        yield return new("Paladin", "Sunrise", 4.5f, "Ready2H", "18849 0 9,18849 -2.2 10,18849 2.1 10.2,18849 .2 11.8", $"""
            0.0 s  {Two}
            0.50 s H 0 -.27 -.02 T 14 0 0 B 34 0 0 N -8 0 0 R .22 .16 .20 L -.22 .16 .20 G 0 W .3 0 1 r .16 0 -.04 l -.16 0 .04 E .8 0 -.4 F -.8 0 -.4
            0.85 s R .20 .18 .22 L -.20 .18 .22 H 0 -.29 -.02
            2.05 s R .24 1.12 .06 L -.24 1.12 .06 H 0 .01 0 T -4 0 0 B -14 0 0 N -30 0 0 t 24 24 0
            2.55 s R .24 1.10 -.10 L -.24 1.10 -.10 B -30 0 0 T -8 0 0 H 0 -.05 .03 N 0 0 0 t 0 0 0
            2.80 i R .16 .58 .46 L -.16 .58 .46 B 34 0 0 T 14 0 0 H 0 -.17 .08 N -22 0 0 l -.12 0 .30 r .13 0 -.22 t 30 0 0
            3.7 s  R .18 .56 .42 L -.18 .56 .42
            4.6 s  {Two}
            """, """
            0.0 150 8 5.2 1.3 .4 44
            0.8 140 -2 5.6 1.4 .2 48
            2.1 26 -12 9.5 3.6 .8 58
            2.6 34 -6 10.5 3.2 2.0 58
            3.1 44 9 13.0 2.2 5.4 54
            5.4 38 13 13.5 1.7 5.8 48
            """, m =>
        {
            m.Bare(); Vector3 Sun(float c) => c < 2.55f ? m.P(0, Mathf.Lerp(-1.2f, 4.9f, Ease((c - .8f) / 1.35f)), Mathf.Lerp(.7f, -.1f, Ease((c - .8f) / 1.35f))) + Vector3.Down * .35f * Ease((c - 2.1f) / .4f) : m.P(0, 4.55f, -.4f).Lerp(m.P(0, 1.0f, 9.8f), In((c - 2.68f) / .5f)) + Vector3.Up * 1.2f * MathF.Sin(Math.Clamp((c - 2.68f) / .5f, 0, 1) * Mathf.Pi);
            Ball(m, Flame_, .8f, 2.38f, 1.75f, s => Sun(s + .8f), s => .25f + .75f * Ease(s / 1.3f) + .03f * MathF.Sin(s * 30), 1); m.On(.55f, () => { m.Say("attack", -2); m.Sound("spell/Holy Fire/pre", 3); var g = Flat(m, 0, 0, .7f); Floor(g, 3, Flame_, 2.6f, 0, 2.4f, 2); Boulders(g, Flame_, 10, 1.9f, 2.4f, .26f, .1f, 1.5f, 1.3f); Shards(g, Flame_, Vector3.Up * .2f, Vector3.Up, 60, 26, 9, .24f, 1, 8, .2f); m.Shake(.3f); });
            m.While(.85f, 3.15f, k => { m.Shake(.16f); if (!m.Nth(3)) return; var at = Sun(m.Clock); var n = Free(at); Fires(n, Flame_, default, 1.2f, 5, 1.2f, 2.4f, .5f); if (k < .7f) Streaks(n, Light, default, Vector3.Up, 180, 6, 11, 1, .5f, 0); }); m.On(1.4f, () => m.Sound("spell/Holy Light/cast", 3)); m.On(2.62f, () => { m.Say("strong", 5); m.Sound("spell/Pyroblast/cast", 4); });
            m.On(3.17f, () => { m.Sound("spell/Pyroblast/hit", 5); m.Sound("spell/Thunder Clap/cast", 3); m.Slowly(.32f, .15f); Crash(m, m.P(0, 0, 9.8f), Flame_, 5.2f, new(.36f, .24f, .16f), 1.2f); var g = Flat(m, 0, 0, 9.8f); Fires(g, Flame_, Vector3.Up * .2f, 3.6f, 60, 2.2f, 9, 1.2f); Dome(g, Light, 5.6f, 0, .7f, 1.3f, from: .3f); Lay(g, 1, Light, 5, 0, 2.2f, 1.1f); Post(g, Light, 2.2f, 14, 0, .8f, 1.2f); foreach (var (f, v) in m.Foes.Zip(new Vector3[] { new(0, 9, 9), new(-8, 8, 4), new(8, 9, 4), new(1, 12, 8) })) f.Fling(m.D(v), new(5, 1, -v.X * .7f)); });
        });
        // ── A crown of swords that follows the hero's hands like an orchestra.
        yield return new("Paladin", "The conductor", 5.0f, "Ready2H", "18849 -2.4 8,18849 2.4 8,18849 0 9.6", $"""
            0.0 s  {Two}
            0.50 s R .10 .62 .34 L -.10 .62 .34 G 0 W 0 .8 .6 B 6 0 0 N 10 0 0
            1.00 o R .34 1.06 .10 L -.34 1.06 .10 B -10 0 0 N -16 0 0 H 0 0 0 t 16 16 0
            1.50 s R .30 1.00 .02 L -.26 .72 .26 t 0 0 0 T 0 14 0 N -4 -10 0
            1.66 i R .20 .62 .44 T 0 -16 0 B 12 -10 0 N 0 14 0 H 0 -.05 .03
            2.00 s L -.36 1.04 -.02 R .24 .68 .30 T 0 -12 0 B 0 -8 0
            2.16 i L -.20 .60 .44 T 0 16 0 B 12 12 0 N 0 -14 0
            2.50 s R .40 .98 -.10 L -.30 .64 .24 T 0 26 0 B 0 14 0
            2.66 i R -.06 .70 .46 T 0 -20 0 B 10 -18 0 N 0 20 0
            3.30 s R .30 1.14 .04 L -.30 1.14 .04 T 0 0 0 B -20 0 0 N -22 0 0 H 0 .02 0 t 26 26 0
            3.62 s B -22 0 0
            3.80 i R .30 .52 .36 L -.30 .52 .36 B 26 0 0 N -8 0 0 H 0 -.18 .06 t 0 0 0 l -.12 0 .24
            4.8 s  {Two}
            """, """
            0.0 140 6 5.4 1.5 .4 46
            1.0 150 -3 6.6 2.0 .3 52
            1.6 36 4 8.6 2.1 2.0 54
            3.2 26 0 10.0 2.7 2.8 56
            3.8 34 9 12.0 2.1 4.6 54
            5.6 40 12 12.5 1.7 4.6 48
            """, m =>
        {
            m.Bare(); const int many = 14; (int I, float When, int On)[] goes = [(0, 1.66f, 1), (1, 1.70f, 1), (7, 2.16f, 0), (8, 2.20f, 0), (3, 2.66f, 2), (4, 2.70f, 2)]; Transform3D Where(int i, float c) { float a = i * Mathf.Tau / many + c * 1.5f, up = Ease((c - 3.3f) / .3f); var at = m.On_(0, 3.0f + .9f * up, 0) + new Vector3(MathF.Sin(a), .06f * MathF.Sin(c * 5 + i), MathF.Cos(a)) * (1.75f + 1.6f * up); var way = (Vector3.Down + new Vector3(MathF.Sin(a), 0, MathF.Cos(a)) * (.25f + .5f * up)).Normalized(); return Put(at - way * .9f, way); }
            m.On(.55f, () => { m.Sound("spell/Blessing of Might/cast", 2); Star(Node(m.Body, m.Yaw), Silver, new(0, .2f, -.6f), 2.4f); }); m.On(1.0f, () => { m.Sound("spell/Avenging Wrath/cast", 2); var n = Node(m.P(0, 3, 0), m.Yaw); Cut(n, Silver, 2.4f, 358, 0, 0, .7f, 1.3f, 0, .78f); Motes(Flat(m, 0, 0, 0), Silver, 1.6f, 40, 2, 3); });
            for (int i = 0; i < many; i++) { int k = i; var g = goes.FirstOrDefault(x => x.I == k && x.When > 0); float until = g.When > 0 ? g.When : 3.80f; Lead(m, .75f + .035f * k, until - .75f - .035f * k + .02f, () => Arms(Ashes, k % 2 == 0 ? Silver : Justice, 1.9f, 1.8f), s => Where(k, s + .75f + .035f * k)); var from = until; int on = g.When > 0 ? g.On : -1; float a = k * Mathf.Tau / many; Vector3 To() => on >= 0 ? m.Foes[on].Chest : m.P(MathF.Sin(a) * 2.6f, .1f, 8.6f + MathF.Cos(a) * 2.2f); Hurl(m, Ashes, k % 2 == 0 ? Silver : Justice, 1.9f, from, on >= 0 ? .16f : .22f, () => Where(k, from).Origin, To, 0, 0, on >= 0 ? .5f : 1.3f, 2, () => { if (on >= 0) { m.Foes[on].Hit(); m.Sound("spell/Mortal Strike/hit", 1); var b = Free(m.Foes[on].Chest); Star(b, Silver, default, 3.4f); Streaks(b, Justice, default, Vector3.Up, 90, 16, 13); m.Shake(.3f); } else if (k % 3 == 0) m.Sound("hit/2/plate", 1); }); }
            foreach (float t in new[] { 1.66f, 2.16f, 2.66f }) m.On(t, () => { m.Sound("swing/1", 4); m.Say("attack", -4); }); m.On(3.3f, () => m.Sound("spell/Holy Wrath/pre", 3)); m.On(3.78f, () => m.Say("strong", 4)); m.On(4.0f, () => { m.Sound("spell/Holy Wrath/cast", 4); m.Slowly(.26f, .17f); Crash(m, m.P(0, 0, 8.6f), Silver, 4.2f, new(.36f, .37f, .42f), 1.05f); Floor(Flat(m, 0, 0, 8.6f), 1, Justice, 4.6f, 0, 1.6f, 1.2f); m.Foes[0].Fling(m.D(new(-7, 8, 4)), new(3, 0, 5)); m.Foes[1].Fling(m.D(new(7, 8, 4)), new(3, 0, -5)); m.Foes[2].Fling(m.D(new(0, 10, 8)), new(6, 0, 0)); });
        });
    }
}
