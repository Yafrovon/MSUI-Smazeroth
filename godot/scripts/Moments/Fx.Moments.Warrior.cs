using Arpg.Client.Vfx;
using Godot;
namespace Legends;

public static partial class Fx
{
    static IEnumerable<Moment> Warriors()
    {
        yield return new("Warrior", "The great spear", 4.4f, "Ready1H", "18849 0 19,18849 .9 21.5,18849 -.9 23", """
            0.0 s  R .22 .55 .16 L -.22 .55 .14 r .13 0 -.10 l -.10 0 .10 H 0 -.03 0 W 0 .1 1
            0.35 s R .34 .74 .20 L -.10 .70 .26 T 0 20 0 B -4 16 0 N 0 -20 0 W -.15 .06 1 H .02 -.07 -.02
            0.95 o R .42 .84 -.06 L -.20 .80 .32 T 0 52 0 B -6 14 4 N 0 -52 0 W -.02 .10 1 E .4 -.6 -.5
            1.25 s R .30 .99 -.24 L -.18 .90 .34 T 0 62 0 B -8 6 8 N 0 -58 0 W -.02 .15 1 H 0 -.04 0 r .06 0 -.16 l -.04 0 .16 J 0 0 0
            1.50 l r .04 .10 .22 l -.02 0 -.10 J 0 0 1.0 H 0 -.02 0
            1.72 l r .05 0 .06 l -.02 .10 .10 J 0 0 2.1 H 0 -.05 0
            1.92 l r .04 .13 .24 l -.03 0 -.12 J 0 0 3.2 H 0 .01 0
            2.12 l r .06 0 -.02 l -.02 .16 .20 J 0 .1 4.4 H 0 -.02 0 R .30 1.0 -.32
            2.34 o r .10 0 -.30 l -.10 0 .32 J 0 0 5.2 H 0 -.13 -.04 T -10 48 0 B -22 14 10 N 6 -50 0 R .32 .98 -.36 L -.16 1.00 .34 W 0 .26 1 t 40 0 0
            2.52 i R .16 1.14 .18 L -.30 .66 .06 W 0 .16 1 T 4 6 -6 B 6 -8 -6 N 0 0 0 H 0 -.08 .08 E .3 .5 .5 r .08 .02 -.22
            2.72 o R -.12 .52 .40 L -.34 .52 -.26 W -.1 -.6 .8 T 26 -22 0 B 34 -20 0 N -26 10 0 H 0 -.10 .12 r .10 .26 -.34 J 0 0 5.6 t 0 0 0
            3.05 s R -.10 .50 .32 r .10 0 .34 l -.10 0 -.04 T 14 -10 0 B 22 -12 0 J 0 0 6.0 H 0 -.12 .10
            3.8 s  R .22 .52 .10 L -.24 .52 .08 T 0 0 0 B -4 0 0 N 0 0 0 H 0 0 0 r .12 0 .06 l -.12 0 -.04 W 0 .2 1
            """, """
            0.0 118 6 5.0 1.3 .4 44
            1.1 98 5 5.6 1.5 .6 46
            2.2 88 4 7.2 1.4 5.4 48
            2.55 70 5 7.6 1.4 7.2 50
            2.85 24 6 8.5 1.5 15 54
            3.3 34 9 9.5 1.6 19 50
            5.0 44 10 10.0 1.5 19 46
            """, m =>
        {
            m.Bare(); m.On(.2f, () => { m.Say("attack", -3); m.Sound("spell/Heroic Throw/cast", 0); }); Wield(m, Lance, Dawn, 4.4f, .38f, 2.53f, .46f, 1.8f, grow: .7f); m.While(.35f, 1.15f, k => { if (m.Nth(2)) { var n = Node(m.Hand + m.Way * (GD.Randf() - .5f) * 4 * k); Streaks(n, Dawn, default, -m.Way, 60, 3, 5, .4f, .3f, -2); Star(n, Gold, default, .9f); } }); m.On(1.05f, () => { var n = Node(m.Hand); Star(n, Dawn, default, 4); Ripple(m.Hand, 2, .05f, .4f); FxLights.Add(m.Hand, Dawn.Mid, 4, 9, .5f); m.Sound("spell/Fireball/cast", -2); });
            foreach (float t in new[] { 1.72f, 2.12f, 2.36f }) m.On(t, () => { Dust(m.Feet, 1.2f); m.Shake(.15f); m.Sound("step/human-male", 2); }); m.On(2.36f, () => m.Say("strong", 3)); m.While(1.3f, 2.5f, k => { if (m.Nth(2)) { var n = Node(m.Hand + m.Way * 2); Star(n, Dawn, default, 1.1f + k); FxLights.Add(m.Hand, Dawn.Mid, 2, 7, .1f); } });
            Hurl(m, Lance, Dawn, 4.4f, 2.53f, .36f, () => m.Hand + m.Way * 1.2f, () => m.P(0, 1.25f, 19.2f), .9f, 0, 1.4f, 2.2f, () => { m.Sound("spell/Thunder Clap/cast", 4); m.Slowly(.25f, .18f); Crash(m, m.P(0, 0, 19), Dawn, 3.4f, new(.34f, .24f, .18f), 1); var n = Node(m.P(0, 1.3f, 19)); Star(n, Dawn, default, 8); foreach (var (f, v) in m.Foes.Zip(new Vector3[] { new(0, 5, 11), new(4, 8, 7), new(-4, 9, 7) })) f.Fling(m.D(v), new(-6, 0, v.X * .6f)); });
            m.On(2.53f, () => { var n = Node(m.Hand, m.Yaw); Dome(n, Dawn, 2.2f, 0, .4f, 1.1f, from: .1f); Ripple(m.Hand, 3.5f, .07f, .45f); m.Shake(.45f); m.Sound("swing/2", 4); }); m.On(3.7f, () => m.Say("cheer", 0));
        });
        // ── A run, a somersault as high as a house, and the axe comes down with all of it.
        yield return new("Warrior", "Meteor leap", 4.1f, "Ready1H", "18849 0 10.5,18849 -2 11.6,18849 2 11.4", $"""
            0.0 s  {One}
            0.30 s H 0 -.10 .04 B 16 0 0 r .06 .06 .20 l -.06 0 -.14 R .30 .50 -.14 L -.26 .62 .22
            0.48 l r .06 0 .04 l -.06 .16 .18 J 0 0 1.0 L -.30 .50 -.14 R .26 .62 .22
            0.66 l r .06 .16 .18 l -.06 0 .04 J 0 0 2.1 R .30 .50 -.14 L -.26 .62 .22
            0.84 s H 0 -.28 0 r .12 0 .04 l -.12 0 .06 J 0 0 2.9 B 36 0 0 R .30 .40 -.24 L -.30 .40 -.24 N -14 0 0
            1.02 o H 0 .02 0 J 0 1.6 3.7 B -10 0 0 R .16 1.16 .06 L -.10 1.14 .10 t 50 50 0 r .06 -.02 -.10 l -.06 0 -.14 W 0 1 0
            1.60 o J 0 5.2 6.2 S 300 0 0 r .08 .30 .16 l -.08 .28 .14 B 34 0 0 R .06 .78 .34 L -.04 .74 .36 W .2 .8 .6 N 10 0 0
            1.92 s J 0 5.0 7.4 S 360 0 0 r .10 .10 -.16 l -.10 .16 -.10 B -30 0 0 R .05 1.16 -.12 G .16 W 0 .4 -.92 N -10 0 0
            2.16 i J 0 0 9.0 T 22 0 0 B 34 0 0 R .02 .36 .46 W 0 -.35 .94 H 0 -.30 .04 r .16 0 -.34 l -.14 0 .20 t 44 0 0 N -16 0 0
            3.0 s  B 30 0 0
            3.7 s  J 0 0 9 {One}
            """, """
            0.0 76 7 5.6 1.3 .6 46
            0.8 82 3 6.2 1.6 3.2 50
            1.25 78 -6 7.0 4.4 4.6 54
            1.6 74 -6 7.6 6.2 6.2 54
            2.0 66 -4 8.4 5.6 7.8 56
            2.22 58 8 9.0 2.0 9.8 56
            4.1 48 11 10.5 1.4 10.4 48
            """, m =>
        {
            m.Bare(); foreach (float t in new[] { .48f, .66f, .84f }) m.On(t, () => Dust(m.Feet, 1)); m.On(.86f, () => m.Say("attack", 2)); m.On(.94f, () => { var g = Flat(m, 0, 0, 3.2f); Dust(m.Feet, 2.8f); Floor(g, 0, Ember_, 2.8f, 0, .5f, 1.4f); Floor(g, 3, Ember_, 1.8f, 0, 2, 1.5f); Shards(g, Stone_, Vector3.Up * .2f, Vector3.Up, 60, 20, 8); m.Shake(.35f); m.Sound("swing/2", 4); }); Wield(m, Severance, Ember_, 2.9f, 1.0f, 3.2f, .28f, 1.7f, grow: .25f);
            m.While(1.05f, 2.16f, k => { if (m.Nth(2)) { var at = m.Hand + m.Way * 1.9f; var n = Free(at); Fires(n, Flame_, default, .2f, 3, .5f + .5f * k, .6f, .4f); FxLights.Add(at, Flame_.Mid, 2.6f, 9, .14f); } }); m.On(1.98f, () => { m.Say("strong", 5); m.Sound("spell/Pyroblast/cast", 2); });
            m.On(2.16f, () => { m.Sound("spell/Thunder Clap/cast", 5); m.Sound("spell/Mortal Strike/hit", 4); m.Slowly(.32f, .15f); Crash(m, m.P(0, 0, 10.6f), Ember_, 5, new(.34f, .24f, .18f), 1.25f); Fires(Flat(m, 0, 0, 10.6f), Flame_, Vector3.Up * .2f, 3, 46, 1.9f, 9, 1.0f); foreach (var (f, v) in m.Foes.Zip(new Vector3[] { new(.4f, 10, 9), new(-8, 7, 4), new(8, 8, 4) })) f.Fling(m.D(v), new(6, 1, -v.X * .7f)); });
        });
        // ── One sword goes up. A hundred come down.
        yield return new("Warrior", "Rain of blades", 4.7f, "Ready1H", "18849 0 9.5,18849 -3 10.4,18849 2.9 9.4,18849 .6 12.4", $"""
            0.0 s  {One}
            0.40 s H 0 -.18 0 B 22 0 0 R .22 .26 -.10 W .1 -.3 .9 L -.24 .62 .26 N 0 0 0
            0.62 i H 0 .02 0 B -20 0 0 R .12 1.19 .10 W 0 1 .1 t 36 36 0 N -34 0 0 T -6 0 0 L -.40 .60 -.12
            0.95 s R .16 1.16 .08 t 0 0 0 N -40 0 0
            1.45 s R .22 .86 .34 L -.34 .52 0 B 0 0 0 N -4 0 0 T 0 0 0
            1.75 s R .16 1.12 .22 B -10 0 0
            1.95 i R .16 .40 .44 B 28 0 0 H 0 -.14 .06 N -14 0 0 l -.12 0 .28
            3.55 s R .18 .42 .42 B 24 0 0
            4.4 s  {One}
            """, """
            0.0 36 6 5.2 1.4 .4 46
            0.7 30 -14 7.0 3.2 .4 58
            1.2 26 -12 9.0 3.6 1.6 60
            2.1 32 4 11.5 2.6 5.8 58
            3.4 38 9 12.0 1.8 7.4 54
            5.0 40 11 12.0 1.5 7.6 48
            """, m =>
        {
            m.On(.62f, () => { m.Bare(); m.Say("attack", 2); m.Sound("swing/2", 5); Star(Free(m.Hand), Dawn, default, 3); }); Hurl(m, Ashes, Dawn, 2.1f, .62f, .55f, () => m.Hand, () => m.P(0, 10.5f, 4), 0, 1.6f, .02f, 2, () => { var n = Free(m.P(0, 10.5f, 4)); Star(n, Dawn, default, 14); Dome(n, Dawn, 5, 0, .5f, 1.2f, from: .1f); m.Sound("spell/Pyroblast/hit", 0); m.Shake(.3f); }); m.On(1.2f, () => { var n = Flat(m, 0, 0, 9.8f); Floor(n, 1, Crimson, 5.4f, 0, 2.6f, 1.2f); m.Sound("spell/Battle Shout/cast", 2); for (int i = 0; i < 22; i++) { float a = GD.Randf() * Mathf.Tau, r = 4.8f * MathF.Sqrt(GD.Randf()); var at = new Vector3(MathF.Sin(a) * r, 9.4f + GD.Randf() * 1.6f, MathF.Cos(a) * r); if (Relic(Blades[i % Blades.Length], i % 3 == 0 ? Crimson : Dawn, 1.7f, out var paint, 1.6f) is not { } w) continue; float late = i * .025f; n.Add(w, late, .85f, null, (x, t) => { x.Node.Position = at + Vector3.Up * .1f * MathF.Sin(t * 20 + a); x.Node.Basis = new Basis(Vector3.Right, Mathf.Pi) * Basis.FromScale(Vector3.One * Out(t * 3)); paint.Set(.2f); }); } });
            m.On(1.9f, () => m.Say("strong", 4)); for (int i = 0; i < 30; i++) { int k = i; float when = 1.98f + .048f * i, a = k * 2.4f, r = 4.9f * MathF.Sqrt((k + .5f) / 30); var at = new Vector3(MathF.Sin(a) * r, 0, MathF.Cos(a) * r); m.On(when, () => { var g = Flat(m, 0, 0, 9.8f); Drop(g, Blades[k % Blades.Length], k % 3 == 0 ? Crimson : Dawn, at, 1.8f + .5f * GD.Randf(), 9.5f, 0, .15f, 3.6f - when, 12, k * 70, .18f, 1.7f, GD.Randf() * 16 - 8); if (k % 2 == 0) m.Sound(k % 4 == 0 ? "hit/2/plate" : "hit/1/plate", 1); m.Shake(.2f); if (k % 3 == 0) { Streaks(g, Dawn, at, Vector3.Up, 70, 8, 9); foreach (var f in m.Foes) f.Hit(); } }); }
            m.On(3.45f, () => { var g = Flat(m, 0, 0, 9.8f); Drop(g, Ashes, Dawn, default, 7.5f, 22, 0, .24f, 1.0f, 5, 20, .12f, 2.1f); m.Sound("spell/Execute/cast", 3); }); m.On(3.69f, () => { m.Sound("spell/Thunder Clap/cast", 5); m.Slowly(.26f, .17f); Crash(m, m.P(0, 0, 9.8f), Dawn, 4.6f, new(.34f, .24f, .18f), 1.15f); foreach (var (f, v) in m.Foes.Zip(new Vector3[] { new(0, 9, 7), new(-8, 7, 3), new(8, 7, 3), new(1, 10, 8) })) f.Fling(m.D(v), new(5, 1, -v.X * .7f)); });
        });
        // ── An axe three times as long as the one who swings it.
        yield return new("Warrior", "The giant's axe", 4.4f, "Ready1H", "18849 -3.2 3.4,18849 3.4 3.2,18849 0 4.8,18832 0 8 .8", $"""
            0.0 s  {One}
            0.45 s R .16 .52 .32 G .15 W -.1 .4 1 L -.02 .5 .3 H 0 -.10 0 B 10 0 0 N 0 0 0 l -.15 0 .12 r .15 0 -.10
            0.95 s R .32 .56 -.02 W .9 .04 -.35 T 0 30 0 B 6 40 -6 N 0 -56 0 H .03 -.16 -.03
            1.25 s R .34 .54 -.08 W .85 .02 -.5 T 0 36 0
            1.72 i S 0 -300 0 R .06 .56 .42 W .3 .02 1 T 0 0 -8 B 0 -10 0 N 0 0 0 H 0 -.14 -.06
            1.90 o S 0 -372 0 R -.24 .60 .30 W -.9 .06 .4 T 0 -20 0 B 0 -30 0
            2.35 s S 0 -360 0 R -.10 .92 .10 W -.4 .85 -.2 T 0 0 0 B -8 0 0 H 0 0 0
            2.75 s R .04 1.14 -.08 W 0 .72 -.7 B -26 0 0 T -8 0 0 N 6 0 0 t 24 24 0
            3.00 s B -30 0 0 W 0 .66 -.75
            3.18 i R .02 .42 .44 W 0 -.03 1 B 36 0 0 T 14 0 0 H 0 -.27 .06 N -20 0 0 t 0 0 0 l -.14 0 .28 r .14 0 -.24
            4.0 s  B 32 0 0
            4.7 s  {One} S 0 -360 0
            """, """
            0.0 60 8 7.0 1.5 .8 48
            1.0 66 14 9.6 1.5 1.4 54
            1.7 72 17 10.5 1.4 1.8 56
            2.7 88 -2 10.0 3.0 2.4 60
            3.2 92 8 11.0 2.0 4.6 56
            5.0 92 11 11.0 1.6 5.0 50
            """, m =>
        {
            m.Bare(); m.On(.3f, () => { m.Sound("spell/Bloodthirst/cast", 2); m.Say("attack", -2); }); Wield(m, Reaper, Crimson, 6.6f, .35f, 4.1f, .14f, 1.6f, grow: .5f); m.On(.85f, () => { m.Shake(.2f); m.Sound("swing/2", 0); }); m.On(1.4f, () => m.Say("strong", 2));
            m.On(1.42f, () => { var n = Node(m.Feet, m.Yaw); Cut(n, Crimson, 6.4f, 350, 4, 0, .5f, 1.7f, 1.0f, .5f, true); Cut(n, Ember_, 5.2f, 330, -3, .06f, .45f, 1.1f, 1.1f, .55f, true); m.Sound("swing/2", 6); m.Sound("spell/Whirlwind/cast", 4); Mist(n, new(.6f, .46f, .36f, .5f), Vector3.Up * .1f, Vector3.Right, 180, 36, 13, 2.2f, .9f, ring: 2); }); foreach (var (i, t, v) in new[] { (1, 1.50f, new Vector3(9, 6, 2)), (0, 1.66f, new Vector3(-9, 6, 3)), (2, 1.60f, new Vector3(2, 7, 9)) }) { int k = i; var w = v; Bang(m, t, Crimson, () => m.Foes[k].Chest, .8f, .4f); m.On(t, () => { m.Sound("spell/Mortal Strike/hit", 3); m.Foes[k].Fling(m.D(w), new(2, 8, -w.X * .8f)); }); }
            m.On(2.0f, () => m.Foes[3].Hit()); m.On(3.02f, () => { m.Say("strong", 5); m.Sound("swing/2", 6); var n = Node(m.Feet, m.Yaw); Cut(n, Crimson, 6.6f, 190, 90, .02f, .45f, 1.9f, 1.4f, .55f); }); m.On(3.18f, () => { m.Sound("spell/Thunder Clap/cast", 5); m.Sound("spell/Execute/cast", 4); m.Slowly(.32f, .15f); m.Foes[3].Fall(); m.Shake(1.2f); for (int i = 0; i < 6; i++) { int k = i; float z = 3 + 1.7f * k; var g = Flat(m, 0, 0, z); At(g, .035f * k, () => { Floor(g, 3, Crimson, 1.8f + .14f * k, 0, 2.2f, 2); Floor(g, 0, Crimson, 2.4f + .2f * k, 0, .5f, 1.4f); VfxBuild.Spikes(g, 0, new(.34f, .24f, .18f), Crimson.Mid, 1.1f, Crown(8, 1.1f + .1f * k, 1.4f + .25f * k, .8f), 0, 1.9f, .006f, outward: true); Shards(g, Crimson, Vector3.Up * .3f, Vector3.Up, 50, 16, 11); Fires(g, Ember_, Vector3.Up * .1f, .8f, 8, 1.2f, 7, .7f); }); } Ripple(m.P(0, 1, 6), 7, .09f, .6f); Light_(m.P(0, 1.5f, 6), Crimson, 7, 18, .7f); });
        });
        // ── The banner goes into the ground, and those who fell under it come once more.
        yield return new("Warrior", "The fallen charge", 4.4f, "Ready1H", "18849 -3.4 13,18849 -1.2 14.2,18849 1.1 13.2,18849 3.4 14.4,18832 0 17 1", $"""
            0.0 s  {One}
            0.45 s R .16 .74 .28 G .20 W 0 1 .05 L .0 .5 .26 B -4 0 0
            0.72 o R .14 1.14 .14 B -16 0 0 N -14 0 0 t 26 26 0 H 0 .02 0
            0.92 i R .14 .62 .32 H 0 -.18 .02 B 22 0 0 N 8 0 0 t 0 0 0 l -.13 0 .22 r .14 0 -.14 T 6 0 0
            1.55 s R .20 .72 .30 G 0 H 0 -.02 0 B -18 0 0 N -26 0 0 L -.34 .62 .02 T 0 0 0
            1.95 s L -.30 1.08 .06 B -14 0 0 N -10 0 0
            2.15 i L -.10 .82 .46 B 14 14 0 N -8 0 0 H 0 -.06 .06 l -.12 0 .28
            3.9 s  L -.12 .82 .45
            4.8 s  {One} R .20 .72 .30 W 0 1 .05
            """, """
            0.0 24 6 5.6 1.4 .6 46
            0.9 32 3 7.0 1.7 .8 50
            1.7 162 4 8.6 1.9 -1.0 54
            2.2 40 9 9.5 2.0 3.0 56
            3.2 32 11 11.0 1.8 10.0 56
            5.2 30 11 11.0 1.6 12.0 50
            """, m =>
        {
            m.Bare(); Wield(m, Lance, Crimson, 4.6f, .3f, .94f, .34f, 1.5f); Lead(m, .92f, 4.0f, () => Arms(Lance, Crimson, 4.6f, 1.4f), s => { float shiver = MathF.Exp(-s * 9) * MathF.Sin(s * 70) * .05f; return Put(m.P(-.0f, -.35f, .62f) + m.Right * .30f, (Vector3.Up + m.Right * shiver).Normalized()); }); Flag(m, .55f, 4.35f, () => m.Clock < .94f ? m.Hand + m.Way * 2.6f : m.P(.30f, 3.95f, .62f), Crimson);
            m.On(.92f, () => { m.Sound("spell/Thunder Clap/cast", 3); m.Shake(.7f); var g = Flat(m, .3f, 0, .6f); Floor(g, 0, Crimson, 5, 0, .7f, 1.6f); Floor(g, 3, Crimson, 2.4f, 0, 3.4f, 1.8f); Lay(g, 4, Crimson, 3.6f, .1f, 3.2f, 1.1f); Shards(g, Crimson, Vector3.Up * .2f, Vector3.Up, 70, 30, 9); Ripple(g.GlobalPosition + Vector3.Up, 6, .07f, .6f); }); m.On(1.5f, () => { m.Say("charge", 4); m.Sound("spell/Battle Shout/cast", 3); }); m.On(2.1f, () => m.Say("attack!", 4));
            int[] men = [16502, 16503, 16504, 16505, 18088]; for (int i = 0; i < 9; i++) { int k = i; float x = (k - 4) * 1.15f + (k == 4 ? .0f : 0), late = .10f * MathF.Abs(k - 4), back = -5.2f - .7f * MathF.Abs(k - 4); Phantom(m, k % 2 == 0 ? Crimson : Dawn, 1.15f + late * .5f, 3.1f - late, men[k % men.Length], ["Run"], k == 4 ? 2.9f : 2.35f, s => { float run = Math.Max(0, s - .95f + late * .5f); return (x + (Math.Abs(x) < .7f && run < .4f ? .9f : 0), -2.2f * (1 - Out(s / .5f)), back + 11.5f * run + (s < .95f ? 0 : 0), 0); }, 1.4f, speed: 1.5f, solid: .5f); m.On(1.15f + late * .5f, () => Mist(Flat(m, x, 0, back), new(.7f, .2f, .16f, .5f), Vector3.Up * .2f, Vector3.Up, 60, 8, 3, 1.4f, .9f)); } m.While(2.1f, 3.9f, k => { if (m.Nth(5)) { m.Shake(.2f); Dust(m.P(GD.Randf() * 8 - 4, 0, -4 + 20 * k), 1.6f); m.Sound("step/human-male", 0); } });
            for (int i = 0; i < 5; i++) { int k = i; float t = 3.02f + (m.Foes[k].Home - m.At).Dot(m.Ahead) * .087f - 1.13f + .05f * (k % 2) + .33f; Bang(m, t, k % 2 == 0 ? Crimson : Dawn, () => m.Foes[k].Chest, k == 4 ? 1.4f : .9f, .4f); m.On(t, () => { m.Sound("spell/Mortal Strike/hit", 3); m.Sound("hit/2/plate", 3); m.Foes[k].Fling(m.D(new((k - 1.5f) * 1.8f, 6 + k % 3, 9)), new(5, 2, 0)); if (k == 4) m.Slowly(.18f, .2f); }); }
        });
        // ── A discus out of iron. It visits everybody and comes home.
        yield return new("Warrior", "Discus", 4.4f, "Ready1H", "18849 -3.6 9,18849 .4 12.5,18849 3.8 8.6", $"""
            0.0 s  {One}
            0.40 s R .30 .52 .24 L -.16 .62 .34 H 0 -.12 0 r .15 0 -.06 l -.15 0 .06 T 0 0 0
            0.85 s R .40 .70 -.30 L -.10 .74 .38 T 0 46 0 B 12 46 0 N 0 -70 0 H .04 -.19 -.05
            1.05 s T 0 50 0 B 14 50 0
            1.60 i S 0 -312 0 R .42 .72 -.22 L -.36 .74 .14 B 8 34 0 T 0 26 0 N 0 -30 0 H 0 -.14 0 J 0 0 1.0 r .10 0 .10 l -.08 .10 -.16
            1.78 o S 0 -372 0 R .20 .92 .44 B 0 -20 0 T 0 -10 0 N 0 10 0 H 0 0 .02 J 0 0 1.4 r .10 0 .14 l -.10 .12 -.26 t 0 30 0
            2.15 s S 0 -360 0 R -.10 .80 .36 L -.30 .52 -.10 T 0 -10 0 l -.10 0 -.10 t 0 0 0
            2.70 s R .16 .92 .30 B -4 0 0 T 0 0 0 N -6 0 0 L -.24 .56 .10
            2.90 s R .18 .98 .34
            3.02 o R .22 .92 .10 B -16 14 0 H 0 -.10 -.08 T -6 10 0 J 0 0 .7 l -.12 0 .22
            3.9 s  {One} S 0 -360 0 J 0 0 .7
            """, """
            0.0 148 8 5.2 1.4 .6 46
            1.0 138 6 5.6 1.4 .8 48
            1.7 116 6 7.0 1.6 2.4 52
            2.0 40 9 11.0 1.8 6.0 58
            2.7 24 9 10.5 1.8 4.6 56
            3.2 30 6 6.6 1.6 1.6 48
            4.4 34 7 6.0 1.5 1.2 46
            """, m =>
        {
            m.Bare(); m.On(.3f, () => m.Sound("spell/Shield Slam/cast", 0)); m.On(1.1f, () => m.Say("attack", 0)); Basis Tip(float roll) => new Basis(Vector3.Up, m.Yaw) * new Basis(Vector3.Right, -Mathf.Pi / 2 + .25f) * new Basis(Vector3.Back, roll); Lead(m, .30f, 1.42f, () => Arms(Disk, Dawn, 1.35f, 1.7f, true), s => Put(m.Hand + m.Front * .1f, m.Turned * new Basis(Vector3.Up, 0) * new Basis(Vector3.Right, -Mathf.Pi / 2 + .5f), Out(s / .25f)), Dawn, .7f);
            foreach (float t in new[] { 1.3f, 1.5f, 1.62f }) m.On(t, () => { var n = Node(m.Feet, m.Yaw); Cut(n, Dawn, 1.9f, 350, 8, 0, .28f, 1.3f, 1.5f, .72f, true); m.Sound("swing/1", 3); }); m.On(1.72f, () => { m.Say("strong", 4); m.Sound("spell/Avenger's Shield/cast", 3); Star(Free(m.Hand), Dawn, default, 5); Ripple(m.Hand, 3, .06f, .35f); m.Shake(.35f); });
            Vector3[] stops = [default, m.Foes[0].Chest, m.Foes[1].Chest, m.Foes[2].Chest, default]; float[] legs = [.30f, .26f, .30f, .42f]; float sum = legs.Sum(); m.On(1.72f, () => { stops[0] = m.Hand; }); Vector3 Fly(float s) { int i = 0; while (i < 3 && s > legs[i]) { s -= legs[i]; i++; } var a = stops[i]; var b = i == 3 ? m.Hand : stops[i + 1]; float k = Math.Clamp(s / legs[i], 0, 1); var side = (b - a).Cross(Vector3.Up).Normalized(); return a.Lerp(b, k) + side * MathF.Sin(k * Mathf.Pi) * (i == 3 ? -1.2f : .7f); }
            Lead(m, 1.72f, sum + .02f, () => Arms(Disk, Dawn, 1.5f, 2, true), s => Put(Fly(s), Tip(s * 40)), Dawn, .8f); float when = 1.72f; for (int i = 0; i < 3; i++) { when += legs[i]; int k = i; Bang(m, when, Dawn, () => m.Foes[k].Chest, 1.0f, .5f); m.On(when, () => { m.Sound("spell/Avenger's Shield/hit", 4); m.Sound("parry/heavy", 3); m.Foes[k].Fling(m.D(new((k - 1) * 5, 7, 7)), new(4, 9, 0)); if (k == 1) m.Slowly(.12f, .25f); }); }
            m.On(1.72f + sum, () => { m.Sound("parry/metal", 4); Star(Free(m.Hand), Dawn, default, 3); Dust(m.Feet, 1.6f); }); Lead(m, 1.72f + sum, 1.0f, () => Arms(Disk, Dawn, 1.35f, 1.6f, true), s => Put(m.Hand + m.Front * .1f, m.Turned * new Basis(Vector3.Right, -Mathf.Pi / 2 * (1 - Out(s / .3f)))));
        });
        // ── One uppercut, three blows in the air, and down again.
        yield return new("Warrior", "Sky breaker", 3.7f, "ReadyUnarmed", "18849 0 2.1 1.12", """
            0.0 s  R .16 .72 .24 L -.12 .68 .30 r .13 0 -.12 l -.12 0 .10 H 0 -.05 0 B 6 0 0 N 0 0 0 E .6 -.8 0 F -.6 -.8 0 W .2 .8 .4
            0.36 s H .02 -.28 -.02 B 30 34 0 T 8 24 0 R .26 .20 -.06 L -.10 .66 .28 N -10 -44 0 r .15 0 -.14 l -.12 0 .16
            0.54 i H 0 .03 .04 B -20 -24 0 T -8 -20 0 R .04 1.18 .22 L -.26 .50 -.10 N -20 20 0 t 40 20 0 J 0 .5 .7
            0.70 o J 0 .9 .8 R -.02 1.20 .16
            0.95 o J 0 3.3 .9 B 6 0 0 T 0 0 0 R .26 .74 -.16 L -.10 .76 .30 r .08 .10 -.16 l -.07 .20 .06 N 0 0 0
            1.10 i R -.04 .78 .48 B 8 -30 0 L -.26 .62 -.08 J 0 3.6 1.0
            1.24 s R .24 .70 -.10 B 6 20 0
            1.36 i L .04 .78 .48 B 8 32 0 R .28 .62 -.10 J 0 3.9 1.1
            1.52 s S 0 -150 0 B 10 0 0 L -.28 .70 .10 R .28 .70 .10 r .08 .24 .10 J 0 4.1 1.1
            1.72 i S 0 -360 0 r .16 .62 .46 l -.06 .08 -.10 T -20 -10 0 B -10 0 0 J 0 4.3 1.1
            2.02 s J 0 4.9 1.3 r .10 .10 -.18 l -.10 .14 -.16 T 0 0 0 B -32 0 0 R .05 1.12 -.12 L -.05 1.12 -.12 N 10 0 0
            2.18 s B -36 0 0 J 0 5.0 1.4
            2.30 i R .05 .42 .42 L -.05 .42 .42 B 42 0 0 N -14 0 0 J 0 4.6 1.4
            2.62 i J 0 0 1.6 r .16 0 -.20 l -.14 0 .20 H 0 -.24 0 B 34 0 0
            3.3 s  H 0 -.04 0 B 0 0 0 N 0 0 0 R .20 .60 .20 L -.20 .60 .20 r .13 0 -.12 l -.12 0 .10
            """, """
            0.0 74 5 4.8 1.3 1.0 48
            0.5 78 1 5.0 1.6 1.2 52
            0.95 82 -4 5.6 4.2 1.4 56
            1.75 88 -3 5.4 5.6 1.6 56
            2.2 84 -4 6.4 5.6 1.7 58
            2.45 76 8 7.5 2.2 2.2 58
            4.0 60 9 7.0 1.4 2.4 48
            """, m =>
        {
            m.Bare(); var f = m.Foe; m.On(.2f, () => { m.Sound("spell/Bloodthirst/cast", 0); var n = Node(m.Hand); Star(n, Ember_, default, 1.6f); }); Vector3 Hang(float c) => m.P(0, Mathf.Lerp(0, 3.7f, Out((c - .54f) / .5f)) + .28f * Math.Max(0, c - 1.0f) + (c > 1.72f ? .7f * Out((c - 1.72f) / .4f) : 0), 2.1f + .3f * Out((c - .54f) / .5f) + (c > 1.72f ? .35f * Out((c - 1.72f) / .4f) : 0));
            m.On(.54f, () => { m.Say("strong", 3); m.Sound("spell/Uppercut/cast", 3); m.Sound("spell/Mortal Strike/hit", 4); m.Slowly(.12f, .2f); var g = Flat(m, 0, 0, 2); Face(g, Ember_, Vector3.Up * 1.5f, 2.6f, -90, 0, .45f, 1.7f); Star(g, Ember_, Vector3.Up * 1.4f, 6); Floor(g, 0, Ember_, 3.4f, 0, .5f, 1.5f); Floor(g, 3, Ember_, 2, 0, 2, 1.6f); Streaks(g, Ember_, Vector3.Up, Vector3.Up, 24, 40, 20, 1.1f, .5f); Boulders(g, Stone_, 10, 1.4f, 3.2f, .24f, 0, 1.3f); m.Shake(.7f); f.Hit(); f.Pose("H 0 0 0 B -34 0 0 N -20 0 0 R .34 .90 -.20 L -.34 .84 -.24 r .12 .10 .14 l -.12 .04 .20 t 40 40 0", 1.8f); f.Led(1.76f, t => Hang(.54f + t * 1.76f)); });
            foreach (var (t, p, roll) in new[] { (1.10f, Dawn, 10), (1.36f, Dawn, 170), (1.72f, Ember_, -60) }) { Bang(m, t, p, () => f.Chest, t > 1.7f ? 1.5f : .8f, t > 1.7f ? .6f : .35f); m.On(t, () => { m.Sound("crit/0/flesh", 5); m.Sound("spell/Pummel/hit", 3); m.Say("attack", -2); f.Body.Flash(1); f.Body.Shake(1); Face(Node(f.Chest, m.Yaw), p, default, 1.9f, roll, 0, .34f, 1.6f); if (t > 1.7f) m.Slowly(.14f, .2f); }); }
            m.On(2.30f, () => { m.Say("strong", 5); m.Sound("crit/2/flesh", 5); var n = Node(f.Chest, m.Yaw); Star(n, Ember_, default, 7); Dome(n, Ember_, 2.4f, 0, .35f, 1.3f, from: .1f); Ripple(f.Chest, 4, .08f, .4f); m.Shake(.7f); m.Slowly(.16f, .14f); var a = f.At; f.Free(); f.Pose("B 40 0 0 N 30 0 0 R .30 .98 -.10 L -.30 .98 -.10 r .12 .34 .30 l -.12 .36 .28 H 0 -.1 -.1", .5f); f.Led(.17f, t => a.Lerp(m.P(0, 0, 3.0f), t * t)); }); m.While(2.30f, 2.47f, k => { if (!m.Nth(1)) return; var n = Free(f.Chest); Fires(n, Flame_, default, .4f, 4, 1.4f, 1, .5f); }); m.On(2.475f, () => { m.Sound("spell/Thunder Clap/cast", 5); f.Free(); f.Fall(); Crash(m, m.P(0, 0, 3), Ember_, 3.6f, new(.34f, .24f, .18f), 1.2f); }); m.On(2.62f, () => { Dust(m.Feet, 2.4f); m.Shake(.3f); });
        });
        // ── The unstoppable force meets the immovable object, and somebody stands between them.
        yield return new("Warrior", "Force and object", 4.4f, "Ready1H", "18832 0 5.0 .72", $"""
            0.0 s  {One}
            0.40 s L -.30 .70 .18 R .26 .50 .10 B 10 -10 0 H 0 -.10 0
            0.70 o L -.18 1.06 .30 B -12 0 0 N -8 0 0 H 0 0 0
            0.90 i L -.12 .56 .46 B 18 0 0 H 0 -.12 .05 N -10 0 0
            1.40 s R .32 .86 -.24 G .20 W .4 .55 -.7 T 0 30 0 B -8 36 0 N 0 -56 0 H .03 -.14 -.05 l -.13 0 .16 r .14 0 -.16
            1.95 s R .34 .88 -.30 W .45 .45 -.8 T 0 40 0 B -10 42 0 H .04 -.18 -.08
            2.20 i R -.04 .72 .46 W -.1 .1 1 T 8 -24 0 B 18 -26 0 N -6 40 0 H 0 -.16 .12 l -.12 0 .36 r .14 0 -.28 J 0 0 1.5 t 30 0 0
            2.8 s  B 16 -24 0
            3.8 s  {One} J 0 0 1.5
            """, """
            0.0 64 6 6.6 1.6 1.6 48
            0.9 78 5 9.0 2.2 3.6 54
            1.7 90 3 9.5 2.2 3.4 56
            2.2 82 4 10.0 2.2 4.4 56
            4.4 70 9 10.5 1.8 5.2 50
            """, m =>
        {
            m.Bare(); m.On(.45f, () => m.Say("attack", 0)); Lead(m, .80f, 1.65f, () => Arms(Object, Blade, 5.6f, 1.5f, true), s => { float hit = s > 1.42f ? (s - 1.42f) : 0; return Put(m.P(0, -2.8f + 5.4f * Out(s / .28f), 7.4f + 2.2f * Out(hit / .3f)), new Basis(Vector3.Up, m.Yaw + Mathf.Pi) * new Basis(Vector3.Right, -.5f * Out(hit / .3f))); }); m.On(.90f, () => { var g = Flat(m, 0, 0, 7.4f); m.Sound("spell/Shield Slam/hit", 5); m.Shake(.7f); Floor(g, 0, Blade, 4.4f, 0, .6f, 1.5f); Floor(g, 3, Blade, 2.8f, 0, 2.6f, 1.6f); Boulders(g, Stone_, 12, 2.6f, 2.2f, .34f, 0, 1.2f); Mist(g, new(.6f, .5f, .44f, .5f), Vector3.Up * .2f, Vector3.Up, 80, 26, 7, 2.2f, 1.1f, ring: 2); m.Foe.Hit(); }); m.On(1.15f, () => m.Foe.Pose("B -8 -20 0 N 0 -60 0 R .32 .56 .20 L -.30 .60 .16", .9f));
            Wield(m, Force, Ember_, 4.6f, 1.15f, 3.3f, .16f, 1.8f, grow: .4f); m.On(1.2f, () => m.Sound("spell/Bloodthirst/cast", 3)); m.While(1.5f, 2.2f, k => { if (m.Nth(2)) { var a = m.Hand + m.Way * 3.4f; var n = Free(a); Star(n, Ember_, default, 1 + 2.4f * k); Fires(n, Flame_, default, .4f, 2, 1.3f, 1.4f, .5f); FxLights.Add(a, Ember_.Mid, 2 + 2 * k, 10, .12f); } }); m.On(2.02f, () => { m.Say("strong", 5); m.Sound("swing/2", 6); }); Stroke(m, Ember_, 2.10f, 4.8f, 190, 8, 1.6f, true);
            m.On(2.20f, () => { m.Sound("spell/Mortal Strike/hit", 5); m.Sound("spell/Thunder Clap/cast", 5); m.Sound("parry/heavy", 6); m.Slowly(.36f, .12f); var a = m.P(0, 1.9f, 6.2f); var n = Node(a, m.Yaw); Star(n, Ember_, default, 12); Star(n, Blade, default, 8, .05f); Dome(n, Ember_, 5, 0, .5f, 1.4f, from: .1f); for (int i = 0; i < 4; i++) Cut(n, i % 2 == 0 ? Ember_ : Blade, 3 + 1.5f * i, 358, 0, .05f * i, .5f, 1.6f, 0, .84f, false, 90); Streaks(n, Ember_, default, Vector3.Up, 180, 120, 30, 1.4f, .6f, 5); Ripple(a, 8, .13f, .6f); Crash(m, m.P(0, 0, 6.4f), Ember_, 4.4f, new(.34f, .28f, .26f), 1.4f); m.Foe.Hit(); m.Foe.Pose("B 30 0 0 N 20 0 0 H 0 0 -.1 R .30 .70 .40 L -.30 .70 .40 r .12 .04 .30 l -.12 .04 .34", .5f); var h = m.Foe.At; m.Foe.Led(.45f, t => h + m.Ahead * 1.0f * Out(t) + Vector3.Up * .3f * MathF.Sin(t * Mathf.Pi)); }); m.On(2.45f, () => { var n = Node(m.P(0, 2.4f, 9.2f), m.Yaw); Shards(n, Blade, default, Vector3.Up, 180, 70, 14, .55f, 1.2f, 12); Shards(n, Silver, default, Vector3.Up, 180, 40, 10, .35f, 1.2f, 12); m.Sound("spell/Shield Slam/hit", 4); }); m.On(2.72f, () => m.Foe.Fall());
        });
        // ── A blade as big as a door hangs in the sky on a chain. One pull.
        yield return new("Warrior", "Guillotine", 4.4f, "Ready1H", "18849 0 7.6,18849 -2 8.6,18849 2 8.4", $"""
            0.0 s  {One}
            0.45 s R .20 .50 .20 L -.20 .50 .20 H 0 -.12 0 B 18 0 0 N 0 0 0 W 0 .6 .8
            0.75 o R .16 1.18 .16 L .02 1.10 .20 B -14 0 0 N -30 0 0 H 0 .02 0 t 26 26 0
            1.40 s R .14 1.14 .20 L .02 1.02 .24 N -34 0 0 t 0 0 0
            1.70 s R .16 1.18 .18 L .04 1.08 .22 B -18 0 0 t 22 22 0 H 0 .02 .02
            1.92 i R .10 .34 .22 L .0 .26 .24 B 40 0 0 T 14 0 0 H 0 -.30 -.02 N -26 0 0 t 0 0 0 r .16 0 -.12 l -.15 0 .16
            2.8 s  B 34 0 0
            3.7 s  {One}
            """, """
            0.0 150 7 5.4 1.3 .6 46
            0.7 140 -10 7.0 2.4 .6 54
            1.4 32 -14 9.5 4.4 2.2 62
            1.9 36 -10 10.5 4.0 3.6 62
            2.2 44 7 11.0 2.2 5.4 56
            4.4 42 10 11.5 1.6 6.0 50
            """, m =>
        {
            m.Bare(); m.On(.7f, () => { m.Sound("spell/Heroic Strike/cast", 3); m.Say("attack", 0); var n = Node(m.P(0, 9.2f, 7.8f), m.Yaw); Star(n, Gore, default, 12); Mist(n, new(.16f, .05f, .07f, .9f), Vector3.Up * 1.4f, new Vector3(1, .03f, 0), 180, 36, 7, 3.4f, 1.9f, ring: 2.4f); for (int i = 0; i < 3; i++) Cut(n, Gore, 2.4f + i, 358, 0, .08f * i, 1.5f, 1.3f, 1.6f - .2f * i, .8f, i == 1); }); Vector3 Axe(float c) => m.P(0, 8.6f + .12f * MathF.Sin(c * 5) + 1.2f * Ease((c - 1.4f) / .3f), 7.8f); Lead(m, .75f, 1.2f, () => Arms(Reaper, Gore, 6.4f, 1.7f), s => { var at = Axe(s + .75f); return Put(at + Vector3.Up * 2.2f, new Basis(Vector3.Up, m.Yaw + Mathf.Pi / 2) * new Basis(Vector3.Back, Mathf.Pi), Out(s / .35f)); });
            m.On(.85f, () => { m.Sound("spell/Stormstrike/cast", 0); Chain(Free(m.At), Gore, () => m.Hand, () => Axe(m.Clock) + Vector3.Up * 2, 0, 1.1f, .14f, .4f, 1.6f, .3f); }); m.On(1.2f, () => { Floor(Flat(m, 0, 0, 7.8f), 1, Gore, 3.8f, 0, .9f, 1.2f); }); m.On(1.8f, () => { m.Say("strong", 5); m.Sound("swing/2", 6); }); m.On(1.90f, () => { var g = Flat(m, 0, 0, 7.8f); Drop(g, Reaper, Gore, default, 6.6f, 9, 0, .14f, 1.5f, 3, 90, .20f, 2.0f); Post(g, Gore, 1.6f, 12, 0, .5f, 1.4f); });
            m.On(2.04f, () => { m.Sound("spell/Execute/cast", 5); m.Sound("spell/Thunder Clap/cast", 4); m.Slowly(.32f, .15f); Crash(m, m.P(0, 0, 7.8f), Gore, 4.4f, new(.30f, .20f, .20f), 1.25f); Face(Flat(m, 0, 0, 7.8f), Gore, Vector3.Up * 2, 4, 90, 0, .5f, 1.9f); m.Foes[0].Fall(); m.Foes[1].Fling(m.D(new(-9, 6, 2)), new(2, 0, 7)); m.Foes[2].Fling(m.D(new(9, 6, 2)), new(2, 0, -7)); });
        });
        // ── A titan of light stands behind the hero and does what the hero does.
        yield return new("Warrior", "The titan", 5.0f, "ReadyUnarmed", "18849 0 8.4,18849 -2.6 9.4,18849 2.6 9.2,18832 0 12 .95", $"""
            0.0 s  {One}
            0.55 s R .20 .56 .30 L -.20 .56 .30 B 26 0 0 H 0 -.18 0 N 10 0 0 r .16 0 -.06 l -.16 0 .06 W 0 .5 .8
            0.95 o R .44 .74 -.04 L -.44 .74 -.04 B -24 0 0 N -26 0 0 H 0 0 0 E .4 -.9 0 F -.4 -.9 0
            1.75 s R .46 .78 -.02 L -.46 .78 -.02 B -26 0 0
            2.20 s R .06 1.16 -.06 L -.06 1.16 -.06 B -26 0 0 N 0 0 0 t 24 24 0 E .8 -.1 0 F -.8 -.1 0
            2.60 s B -32 0 0 R .06 1.14 -.14 L -.06 1.14 -.14
            2.80 i R .06 .24 .42 L -.06 .24 .42 B 50 0 0 T 18 0 0 H 0 -.28 .06 N -24 0 0 t 0 0 0 l -.15 0 .26 r .15 0 -.24
            3.7 s  B 46 0 0
            4.6 s  {One}
            """, """
            0.0 16 6 5.6 1.4 .4 46
            0.9 14 -10 8.0 3.2 .2 56
            1.7 160 -12 11.0 4.6 .4 60
            2.5 46 -6 13.5 4.6 3.0 60
            2.95 50 6 14.5 3.2 5.4 58
            5.0 44 9 15.0 2.6 6.0 54
            """, m =>
        {
            /* The hero strikes together with the titan, so the weapon stays in the hand. */ m.On(.5f, () => { m.Sound("spell/Recklessness/cast", 2); var g = Flat(m, 0, 0, 0); Floor(g, 3, Ember_, 3, 0, 3.6f, 1.7f); Lay(g, 4, Ember_, 4.4f, 0, 3.4f, 1.1f); Fires(g, Ember_, Vector3.Up * .1f, 1.8f, 30, 1.3f, 6, .9f); }); m.On(.92f, () => { m.Say("cheer", 5); m.Sound("spell/Battle Shout/cast", 4); m.Shake(.5f); Ripple(m.Body, 7, .08f, .8f); });
            Copy(m, Ember_, .70f, 3.7f, s => { float c = s + .7f, step = Ease((c - 2.5f) / .3f), up = Out(s / .7f); return Put(m.P(0, -7.0f * (1 - up), -2.4f + 3.6f * step), new Basis(Vector3.Up, m.Yaw), 3.7f); }, energy: 1.35f, solid: .5f); m.While(.8f, 1.4f, k => { m.Shake(.25f); if (m.Nth(3)) Fires(Flat(m, 0, 0, -2.2f), Flame_, Vector3.Up * .1f, 2.6f, 12, 2.0f, 9, .9f); }); m.On(1.0f, () => m.Sound("voice/18622/aggro", 4)); m.On(2.62f, () => { m.Say("strong", 5); m.Sound("swing/2", 6); });
            m.On(2.80f, () => { m.Sound("spell/War Stomp/cast", 5); m.Sound("spell/Thunder Clap/cast", 6); m.Slowly(.36f, .14f); Crash(m, m.P(0, 0, 8), Ember_, 6.4f, new(.34f, .24f, .18f), 1.5f); Crash(m, m.P(0, 0, 1.0f), Ember_, 1.8f, new(.34f, .24f, .18f), .5f); Fires(Flat(m, 0, 0, 8), Flame_, Vector3.Up * .2f, 4, 60, 2.2f, 11, 1.1f); foreach (var (f, v) in m.Foes.Zip(new Vector3[] { new(0, 11, 9), new(-9, 9, 5), new(9, 9, 5), new(1, 10, 10) })) f.Fling(m.D(v), new(6, 1, -v.X * .7f)); });
        });
    }
    static readonly string[] Blades = [Ashes, Claymore, Bone, "18348", "17075", "13505", "18822"];
    /// <summary>A cloth that waves from the top of its pole.</summary>
    static void Flag(Moment m, float when, float time, Func<Vector3> top, VfxPalette p) => m.On(when, () =>
    {
        var shader = new Shader { Code = "shader_type spatial; render_mode unshaded, cull_disabled, shadows_disabled; uniform vec3 mid; uniform vec3 hot; uniform float progress; void vertex() { float k = UV.x; VERTEX.z += sin(TIME * 7.0 - k * 6.5 + UV.y * 1.2) * .26 * k; VERTEX.y += sin(TIME * 5.0 - k * 5.0) * .10 * k - k * k * .18; } void fragment() { vec2 q = (UV - vec2(.46, .5)) * vec2(1.5, 1.0); float a = atan(q.y, q.x), r = length(q); float w = mod(a - 1.5708 + 6.28318, 1.25664) - .62832; float star = smoothstep(.012, .0, r * cos(abs(w) - .62832 + .95) - .132); float rim = smoothstep(.10, .04, min(min(UV.y, 1.0 - UV.y), 1.0 - UV.x)); float fold = .72 + .34 * sin(TIME * 7.0 - UV.x * 6.5 + UV.y * 1.2 + 1.2); float torn = step(UV.x + .16 * abs(fract(UV.y * 4.5) - .5), 1.0); if (torn < .5) discard; vec3 c = mix(mid * .46, vec3(1.0, .74, .30) * 1.1, max(star, rim)); ALBEDO = c * fold; float s = smoothstep(0.0, .08, progress) * (1.0 - smoothstep(.9, 1.0, progress)); if (fract(sin(dot(floor(UV * 60.0), vec2(12.9, 78.2))) * 43758.5) > s) discard; }" };
        var paint = new ShaderMaterial { Shader = shader }; paint.SetShaderParameter("mid", new Vector3(p.Mid.R, p.Mid.G, p.Mid.B)); paint.SetShaderParameter("hot", new Vector3(p.Hot.R, p.Hot.G, p.Hot.B)); var cloth = new MeshInstance3D { Mesh = new PlaneMesh { Size = new(2.3f, 1.45f), SubdivideWidth = 24, SubdivideDepth = 10, Orientation = PlaneMesh.OrientationEnum.Z }, MaterialOverride = paint, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = 2 }; var n = Free(m.At);
        n.Add(cloth, 0, time, paint, (x, t) => { paint.SetShaderParameter("progress", t); x.Node.GlobalTransform = new Transform3D(new Basis(Vector3.Up, m.Yaw + Mathf.Pi * .82f), Vector3.Zero); x.Node.GlobalPosition = top() + x.Node.GlobalBasis.X * 1.17f + Vector3.Down * .5f; });
    });
}
