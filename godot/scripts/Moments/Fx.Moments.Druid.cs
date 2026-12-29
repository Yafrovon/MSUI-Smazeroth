using Arpg.Client.Vfx;
using Godot;
namespace Legends;

public static partial class Fx
{
    /// <summary>He becomes a beast: it goes wherever he goes and does one thing after another.</summary>
    static void Become(Moment m, VfxPalette p, int display, float tall, float from, float to, float turn, params (float At, string[] Clips, float Speed)[] acts)
    {
        m.Hide(from, to); Beast(m, p, from, to, display, tall, _ => { var at = m.Feet - m.At; return (at.Dot(m.Right), at.Y, at.Dot(m.Ahead), turn); }, acts);
        foreach (float t in new[] { from, to }) m.On(t, () => { var g = Node(m.Feet, m.Yaw); Mist(g, new(.10f, .16f, .07f, .6f), Vector3.Up * 1.0f, Vector3.Up, 170, 24, 5, 2.0f, .7f); Motes(g, Leaf, 1.4f, 34, 1.5f, 2.6f, .26f, 7); Star(g, p, Vector3.Up * 1.1f, 5); Floor(g, 0, p, 3, 0, .5f, 1.4f); });
    }
    /// <summary>A root as thick as an arm or a trunk, with leaves where it is thin.</summary>
    static void Root_(float time, float thick, Func<float, float, Vector3> at, float ground, float grows = .24f, float goes = .3f, float energy = .9f) => World.AddChild(new Limb(Bark, time, at, (_, _) => Vector3.Down, t => { float r = thick * (1 - .82f * MathF.Pow(t, 1.3f)) * (1 + .12f * MathF.Sin(t * 31)); return new(r, r); }, 0, energy, grows, goes, ground));
    static void Leaves(Vector3 at, float r, int many, float life = 1.6f, float up = 2.4f) { var n = Free(at); Motes(n, Leaf, r, many, life, up, .28f, 7); Motes(n, Bark, r, many / 2, life, up * .7f, .22f, 7); }

    static IEnumerable<Moment> Druids()
    {
        // ── Five that find their way, and one that does not need to.
        yield return new("Druid", "Falling stars", 4.7f, "ReadySpellOmni", "18849 0 9", $"""
            0.0 s  {Mage_}
            0.55 s {Both_}
            1.30 s {Raise_}
            2.90 s {Raise_} B -20 0 0 R .36 1.12 .06
            3.20 s {Raise_} B -24 0 0 R .16 1.18 .06 L -.18 1.18 .06
            3.48 i {Slam_}
            4.5 s  {Mage_}
            """, """
            0.0 44 6 6.0 1.4 .6 46
            1.3 34 -9 9.4 3.4 2.6 60
            2.1 30 2 13.0 4.2 7.0 60
            3.1 26 -4 14.2 5.0 7.6 62
            3.7 30 8 13.4 2.4 8.4 58
            4.7 34 12 12.0 1.7 8.2 50
            """, m =>
        {
            Walk(m); Night(m, .6f, 3.7f, 28, () => m.P(0, 1, 7), new(.015f, .02f, .08f)); m.On(.4f, () => { m.Say("attack", -4); m.Sound("spell/Starfire/pre", 4); }); m.On(1.25f, () => { m.Sound("spell/Starfire/cast", 5); m.Sound("spell/Hurricane/pre", 2); Lay(Flat(m, 0, 0, 0), 4, Moon, 2.4f, 0, 2.4f, 1.2f); }); m.While(.7f, 3.6f, k => { if (m.Nth(2)) VfxBuild.Glow(Free(m.P(GD.Randf() * 26 - 13, 7 + GD.Randf() * 9, GD.Randf() * 24 - 4)), m.Nth(4) ? Violet : Moon, default, .25f + .4f * GD.Randf(), 0, 1.3f, 2.2f); if (m.Nth(7)) { Star(Node(m.Hand), Moon, default, 1.6f); FxLights.Add(m.Hand, Moon.Mid, 2.2f, 6, .25f); } });
            for (int i = 0; i < 5; i++) { int k = i; float lands = 1.8f + .27f * k; var from = new Vector3(MathF.Sin(k * 2.3f) * 5, 12 + k % 2 * 2, -4 - 2 * MathF.Cos(k * 1.7f)); Vector3 At(float s) { float q = Math.Clamp(s / .5f, 0, 1); q = q * (.45f + .55f * q); return m.P(from.X, from.Y, 9 + from.Z).Lerp(m.Foe.Chest, q) + m.Right * MathF.Sin(q * Mathf.Pi) * (k % 2 == 0 ? 2.2f : -2.2f); } Lead(m, lands - .5f, .5f, () => Star_(k % 2 == 0 ? Moon : Violet, .62f), s => new Transform3D(new Basis(new Vector3(.3f, .8f, .4f).Normalized(), s * 13), At(s)), k % 2 == 0 ? Moon : Violet, .9f); m.While(lands - .5f, lands, q => { var n = Free(At(m.Clock - lands + .5f)); Motes(n, Moon, .3f, 2, .9f, .6f, .16f, 5); FxLights.Add(n.Position, Moon.Mid, 3, 8, .1f); }); m.On(lands, () => { m.Sound("spell/Starfire/hit", 4); var n = Node(m.Foe.Chest, m.Yaw); var p = k % 2 == 0 ? Moon : Violet; Star(n, p, default, 5.5f); Dome(n, p, 2.1f, 0, .38f, 1.4f, from: .1f); Shards(n, p, default, Vector3.Up, 160, 20, 10, .3f, .8f, 9); Floor(Node(m.Foe.At, m.Yaw), 0, p, 3.4f, 0, .45f, 1.5f); FxLights.Add(m.Foe.Chest, p.Mid, 4, 10, .35f); m.Shake(.35f); m.Foe.Hit(); }); }
            m.On(2.75f, () => { m.Sound("spell/Starfire/fly", 7); Lay(Flat(m, 0, 0, 9), 4, Moon, 4.6f, 0, .8f, 1.4f); }); Vector3 Down(float s) { float q = s / .75f; return m.P(-5 * (1 - q), 1 + 19 * (1 - q * (.5f + .5f * q)), 9 - 4 * (1 - q)); } Lead(m, 2.75f, .75f, () => Star_(Moon, 2.5f), s => new Transform3D(new Basis(new Vector3(.3f, .8f, .4f).Normalized(), s * 7), Down(s)), Moon, 3.0f); m.While(2.75f, 3.5f, k => { var n = Free(Down(m.Clock - 2.75f)); Star(n, Moon, default, 6); Motes(n, Violet, 1, 4, 1.4f, .8f, .24f, 5); FxLights.Add(n.Position, Moon.Mid, 6, 18, .1f); });
            m.On(3.5f, () => { m.Say("strong", 5); m.Sound("spell/Starfire/hit", 9); m.Sound("spell/Thunder Clap/cast", 7); m.Slowly(.34f, .13f); Crash(m, m.P(0, 0, 9), Moon, 5.2f, new(.25f, .27f, .38f), 1.6f); var g = Flat(m, 0, 0, 9); Post(g, Moon, 1.4f, 15, 0, .6f, 1.6f); Shards(g, Moon, Vector3.Up, Vector3.Up, 90, 70, 15, .5f, 1.3f, 9); for (int i = 0; i < 6; i++) Edge(g, i % 2 == 0 ? Moon : Violet, new Basis(Vector3.Up, i * Mathf.Tau / 6) * new Vector3(0, 1.5f, -2.6f), 3.4f, 0, .015f * i, .7f, 2, i % 2 == 1, 40, -i * 60); Motes(g, Moon, 3.6f, 70, 2, 3, .24f, 5); FxLights.Add(m.P(0, 3, 9), Moon.Mid, 4.5f, 18, .8f); m.Foe.Fling(m.D(new(0, 10, 7)), new(6, 0, 2)); });
        });
        // ── He goes down on his hands, and they are paws.
        yield return new("Druid", "The bear", 3.7f, "ReadySpellOmni", "18849 0 4.5", $"""
            0.0 s  {Mage_}
            0.45 s {Slam_} H 0 -.28 0
            0.62 i {Slam_} B 50 0 0
            3.05 s {Slam_} H 0 -.24 0
            3.5 s  {Mage_}
            """, """
            0.0 48 7 5.8 1.4 .6 46
            0.7 52 3 7.6 1.5 1.8 52
            1.6 48 3 8.4 1.8 3.6 54
            2.2 42 -4 9.4 2.8 3.8 58
            2.6 40 7 10.4 1.8 4.4 56
            3.7 40 11 9.4 1.5 4.6 50
            """, m =>
        {
            Walk(m); m.On(.35f, () => m.Say("attack", 0)); m.On(.58f, () => { m.Sound("voice/2281/aggro", 8); m.Sound("spell/Maul/cast", 4); m.Shake(.4f); }); Become(m, Amber, 2281, 3.3f, .58f, 3.0f, 0, (.58f, ["Run", "Walk"], 2.0f), (.92f, ["AttackUnarmed", "Attack1H"], 1.7f), (1.38f, ["Attack1H", "AttackUnarmed"], 1.6f), (1.88f, ["AttackUnarmed", "JumpStart", "Attack1H"], .85f), (2.62f, ["Stand"], 1));
            foreach (var (t, roll, back) in new[] { (1.1f, 32f, false), (1.6f, -36f, true) }) m.On(t, () => { m.Sound("voice/2281/attack", 6); m.Sound("spell/Maul/hit", 6); m.Sound("spell/Swipe/hit", 4); m.Slowly(.1f, .35f); var a = m.Foe.Chest; var n = Node(a, m.Yaw); Paw(n, Amber, Gore, default, 2.8f, roll, 0, back, .55f); Star(n, Amber, default, 5.5f); Dome(n, Amber, 2.1f, 0, .4f, 1.3f, from: .1f); Blood(a, m.Right * (back ? 1 : -1), 22); var g = Node(m.Foe.At, m.Yaw); Floor(g, 0, Amber, 4, 0, .5f, 1.5f); FxLights.Add(a, Amber.Mid, 4.4f, 10, .4f); Ripple(a, 3.6f, .06f, .4f); m.Shake(.6f); m.Foe.Hit(); });
            m.On(2.0f, () => { m.Sound("voice/2281/strong", 9); var n = Node(m.Body + Vector3.Up * 1.3f, m.Yaw); for (int i = 0; i < 3; i++) Dome(n, Amber, 1.7f + i, .09f * i, .5f, .9f, from: .1f); }); m.On(2.45f, () => { m.Say("strong", 3); m.Sound("spell/Thunder Clap/cast", 7); m.Sound("spell/Maul/hit", 7); m.Slowly(.3f, .15f); Crash(m, m.P(0, 0, 4.8f), Amber, 4.4f, new(.34f, .25f, .16f), 1.4f); var n = Node(m.Foe.Chest, m.Yaw); foreach (int q in new[] { -1, 1 }) Paw(n, Amber, Gore, new(q * .8f, .3f, 0), 3.2f, 82 * q, 0, q < 0, .7f); Leaves(m.P(0, 1, 4.8f), 2, 40); Blood(m.Foe.Chest, m.Ahead, 34); m.Foe.Fling(m.D(new(0, 10, 8)), new(6, 0, 2)); });
        });
        // ── The grass moves. Then somebody lies on their back.
        yield return new("Druid", "The panther", 3.5f, "ReadySpellOmni", "18849 0 9", $"""
            0.0 s  {Mage_}
            0.40 s {Slam_} R .30 .50 .30 L -.30 .50 .30
            0.60 s {Slam_} H 0 -.30 0 B 46 0 0
            2.80 s {Low_}
            3.4 s  {Mage_}
            """, """
            0.0 60 6 6.0 1.2 .8 46
            0.8 72 4 7.4 1.1 2.4 48
            1.3 66 3 9.0 1.4 7.0 52
            1.8 50 7 7.6 1.1 8.4 48
            2.4 56 4 9.4 1.6 9.8 54
            3.5 48 10 9.6 1.4 10.4 50
            """, m =>
        {
            Walk(m); m.On(.3f, () => m.Say("attack", -6)); m.On(.5f, () => { m.Sound("voice/892/attack", 1); m.Sound("spell/Vanish/cast", 1); }); m.While(.5f, 1.0f, k => { if (m.Nth(2)) { var g = Node(m.Feet); Motes(g, Leaf, 1.4f, 4, 1.1f, 1.4f, .24f, 7); Lay(g, 1, Leaf, 1.4f, 0, .5f, .7f); } }); Become(m, Violet, 892, 1.75f, .5f, 2.72f, 0, (.5f, ["StealthWalk", "Walk", "Stand"], .8f), (.93f, ["Jump", "Run"], 1.4f), (1.34f, ["AttackUnarmed", "Attack1H"], 2.2f), (1.62f, ["Attack1H", "AttackUnarmed"], 2.2f), (1.92f, ["AttackUnarmed"], 1.6f), (2.24f, ["Jump", "Run"], 1.5f), (2.5f, ["Stand"], 1));
            m.On(.95f, () => { m.Sound("spell/Pounce/cast", 6); m.Say("strong", -2); Dust(m.Feet, 1.8f); Lay(Node(m.Feet, m.Yaw), 1, Leaf, 2.4f, 0, .6f, 1); }); m.While(.95f, 1.32f, k => { var n = Node(m.Body, m.Yaw); Streaks(n, Violet, default, Vector3.Back, 14, 3, 7, 1, .3f, 0); if (m.Nth(2)) Mist(n, new(.12f, .07f, .20f, .5f), default, Vector3.Back, 40, 3, 2, 1.2f, .5f); });
            m.On(1.32f, () => { m.Sound("spell/Pounce/hit", 6); m.Sound("spell/Ferocious Bite/hit", 3); m.Slowly(.14f, .25f); m.Shake(.7f); var a = m.Foe.Chest; var n = Node(a, m.Yaw); Paw(n, Violet, Gore, default, 2.6f, 70, 0, false, .5f); Star(n, Violet, default, 6); Dome(n, Violet, 2.2f, 0, .4f, 1.3f, from: .1f); var g = Node(m.Foe.At, m.Yaw); Floor(g, 0, Violet, 4, 0, .5f, 1.5f); Floor(g, 3, Violet, 2.2f, 0, 2, 1.2f); Dust(m.Foe.At, 2); Blood(a, m.Ahead, 20); m.Foe.Pose("H 0 -.38 0 B -70 0 0 N -10 0 0 R .40 .40 .10 L -.40 .40 .10 r .16 .06 .30 l -.16 .02 .26 t 0 0 0", 1.0f); m.Foe.Hit(); });
            float[] rakes = [1.55f, 1.72f, 1.89f]; for (int i = 0; i < 3; i++) { int k = i; m.On(rakes[k], () => { m.Sound("spell/Rake/hit", 5); m.Sound("spell/Shred/hit", 3); var a = m.Foe.At + Vector3.Up * .7f; var n = Node(a, m.Yaw); Paw(n, k % 2 == 0 ? Violet : Gore, Gore, default, 2.2f, k * 62 - 50, 0, k % 2 == 1, .45f); Star(n, Gore, default, 4); Blood(a, Vector3.Up, 18); m.Shake(.4f); m.Foe.Hit(); m.Foe.Body.Shake(1); }); }
            m.On(2.2f, () => m.Sound("voice/892/attack", 6)); m.On(2.35f, () => { m.Say("strong", 4); m.Sound("spell/Ferocious Bite/hit", 7); m.Sound("spell/Mangle/hit", 6); m.Slowly(.28f, .15f); m.Shake(1); var a = m.Foe.Chest; var n = Node(a, m.Yaw); foreach (int q in new[] { -1, 1 }) Paw(n, q > 0 ? Violet : Gore, Gore, default, 3.6f, 44 * q, 0, q < 0, .7f); Jaws(n, Violet, Gore, default, 1.9f, 0, .5f); Star(n, Gore, default, 8); Dome(n, Violet, 3.2f, 0, .45f, 1.4f, from: .1f); Streaks(n, Violet, default, Vector3.Forward, 60, 60, 22, 1.1f, .5f, 4); var g = Node(m.Foe.At, m.Yaw); Floor(g, 0, Violet, 6, 0, .6f, 1.7f); Leaves(a, 1.6f, 40); Blood(a, m.Ahead, 44); FxLights.Add(a, Violet.Mid, 5.5f, 13, .5f); Ripple(a, 5, .08f, .5f); m.Foe.Free(); m.Foe.Fling(m.D(new(0, 10, 9)), new(6, 0, 3)); });
        });
        // ── A tree that takes a thousand years, in one second.
        yield return new("Druid", "The world tree", 5.0f, "ReadySpellOmni", "18849 0 8", $"""
            0.0 s  {Mage_}
            0.55 s {Slam_}
            1.30 s {Slam_} R .10 .24 .40 L -.12 .24 .40 H 0 -.28 .04
            1.90 o {Raise_}
            2.90 s {Raise_} R .44 1.06 .10 L -.44 1.06 .10
            3.55 s {Raise_} B -22 0 0
            3.90 i {Slam_}
            4.8 s  {Mage_}
            """, """
            0.0 40 6 6.0 1.2 .6 46
            1.2 34 6 9.0 1.3 3.6 52
            2.0 30 -4 14.0 4.0 6.0 62
            2.8 26 -5 16.0 6.0 6.8 64
            3.6 28 -2 15.4 5.4 6.8 62
            4.0 30 8 14.4 2.6 7.0 58
            5.0 34 12 12.6 1.8 6.8 52
            """, m =>
        {
            Walk(m); Vector3 Foot() => m.P(0, 0, 8.9f); m.On(.4f, () => { m.Say("attack", -4); m.Sound("spell/Entangling Roots/pre", 4); }); m.On(.55f, () => { Lay(Flat(m, 0, 0, 0), 1, Leaf, 2.2f, 0, 1.6f, 1.1f); m.Shake(.2f); }); for (int i = 0; i < 12; i++) { int k = i; m.On(.7f + .07f * k, () => { var at = m.P(.5f * MathF.Sin(k * 1.4f), 0, .8f + .62f * k); Heave(at, m.Yaw + k, .5f + .04f * k, 1.7f); Lay(Node(at, m.Yaw), 1, Leaf, 1.1f, 0, 1.2f, .8f); if (k % 3 == 0) m.Sound("spell/Entangling Roots/cast", 0); m.Shake(.12f); }); }
            m.On(1.86f, () => { m.Say("strong", 2); m.Sound("spell/Tranquility/cast", 6); m.Sound("spell/Earth Shock/hit", 7); m.Shake(1.1f); var foot = Grounded(Foot()); var g = Node(foot, m.Yaw); Boulders(g, Stone_, 26, 2.6f, 5, .5f, 0, 1.6f); Floor(g, 0, Leaf, 7, 0, .8f, 1.7f); Floor(g, 3, Leaf, 4.4f, 0, 3, 1.5f); Star(g, Leaf, Vector3.Up, 8); Lay(g, 1, Leaf, 5, 0, 2.4f, 1); Dust(foot, 4);
                float Sink(float s) => Ease((s - 2.1f) / .5f) * 9;
                // Trunk, roots, boughs. All of it grows from below to above.
                World.AddChild(new Limb(Bark, 2.75f, (s, t) => foot + m.Right * MathF.Sin(t * 4 + 1) * .30f + Vector3.Up * (7.4f * t * Math.Min(1, .15f + s * 2.4f) - .4f - Sink(s)), (_, _) => m.Ahead, t => { float r = 1.05f * (1 - .5f * t) * (1 + .8f * MathF.Exp(-t * 14)); return new(r, r); }, 0, .7f, .30f, .4f, foot.Y - 20)); for (int i = 0; i < 9; i++) { float a = i * Mathf.Tau / 9 + .3f; var way = new Vector3(MathF.Sin(a), 0, MathF.Cos(a)); int k = i; Root_(2.7f, .34f, (s, t) => { var p = foot + way * (.5f + 3.6f * t) + new Vector3(way.Z, 0, -way.X) * MathF.Sin(t * 6 + k) * .4f; return p with { Y = Grounded(p).Y + .9f * MathF.Pow(1 - t, 3) + .10f - .3f * t - Sink(s) * .4f }; }, foot.Y - 20, .4f, .4f, .7f); }
                for (int i = 0; i < 11; i++) { float a = i * 2.4f, high = 3.6f + .36f * i, far = 3.4f - .10f * i; var way = new Vector3(MathF.Sin(a), 0, MathF.Cos(a)); int k = i; m.On(2.0f + .05f * k, () => Root_(2.6f - .05f * k, .32f, (s, t) => foot + Vector3.Up * (high * Math.Min(1, .5f + s * 2) + 1.9f * MathF.Pow(t, .8f) - Sink(s + .14f + .05f * k)) + way * far * t + m.Right * MathF.Sin(t * 5 + k) * .3f, foot.Y - 20, .35f, .35f, .7f)); }
                // The crown: thousands of leaves would be a cloud, so it is a cloud of large ones.
                for (int i = 0; i < 34; i++) { float a = i * 2.4f, y = GD.Randf(), r = 3.5f * MathF.Sqrt(GD.Randf()); var at = new Vector3(MathF.Sin(a) * r, 6.2f + 2.6f * y - .10f * r * r, MathF.Cos(a) * r); float size = 1.0f + .8f * GD.Randf(), late = .35f + .4f * GD.Randf(); var c = new Color(.12f, .30f, .07f).Lerp(new(.34f, .52f, .10f), GD.Randf()); var ball_ = VfxBuild.Instance(VfxBuild.Boulder, VfxBuild.SolidMaterial(0, c, Leaf.Mid, .10f), at, Vector3.One * .01f); ball_.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; ball_.Rotation = new(GD.Randf() * 6, GD.Randf() * 6, 0); g.Add(ball_, late, 2.75f - late, null, (x, q) => { float s = late + q * (2.75f - late); x.Node.Scale = Vector3.One * size * Math.Max(.01f, Out((s - late) / .3f) * (1 - Ease((s - 2.2f) / .4f))); x.Node.Position = at + Vector3.Up * (.10f * MathF.Sin(s * 3 + a) - Sink(s)); }); } });
            m.While(2.3f, 4.3f, k => { if (m.Nth(2)) Motes(Free(Foot() + Vector3.Up * 7.4f), Leaf, 3.4f, 4, 2.4f, -.8f, .3f, 7); if (m.Nth(6)) FxLights.Add(Foot() + Vector3.Up * 5 - m.Ahead * 2, Leaf.Mid, 3, 12, .25f); }); m.On(1.9f, () => { m.Foe.Hit(); m.Foe.Led(.7f, k => m.P(0, 5.4f * Out(k), 8)); m.Foe.Pose("R .56 .96 .04 L -.56 .96 .04 B -12 0 0 N -20 0 0 r .16 .06 -.06 l -.16 .02 .10 t 40 40 0", 1.95f); }); m.On(2.55f, () => { for (int i = 0; i < 4; i++) { int k = i; Root_(1.1f, .12f, (s, t) => { float a = t * Mathf.Tau * 1.3f + k; return m.Foe.Chest + new Vector3(MathF.Sin(a) * .42f, (k - 1.5f) * .24f + .12f * t, MathF.Cos(a) * .42f); }, -999, .2f, .15f); } });
            m.On(3.0f, () => { m.Sound("spell/Entangling Roots/state", 5); m.Sound("spell/Kidney Shot/hit", 4); Bangs(m.Foe.Chest, Leaf, 1.8f); Leaves(m.Foe.Chest, 1.4f, 30); m.Shake(.4f); m.Foe.Hit(); }); m.On(3.6f, () => { m.Say("strong", 4); m.Foe.Led(.32f, k => m.P(0, 5.7f * (1 - k * k), 8)); }); m.On(3.93f, () => { m.Sound("spell/Thunder Clap/cast", 8); m.Sound("spell/Earth Shock/hit", 6); m.Slowly(.32f, .14f); Crash(m, m.P(0, 0, 8), Leaf, 5, new(.32f, .27f, .17f), 1.5f); Leaves(m.P(0, 1.4f, 8), 4, 90, 2.4f, 3.4f); m.Foe.Fall(); });
        });
        // ── White, and larger than any that was ever hunted.
        yield return new("Druid", "The white stag", 4.0f, "ReadySpellOmni", "18849 0 9", $"""
            0.0 s  {Mage_}
            0.55 s {Horn}
            1.35 s {Horn} B -20 0 0
            1.62 i {Beckon} R .30 .86 .40
            2.1 s  {Beckon} R .24 .96 .44 T 0 14 0
            3.8 s  {Mage_}
            """, """
            0.0 34 7 6.2 1.4 .6 48
            1.0 26 7 8.6 1.8 -1 52
            1.8 34 6 11.0 2.0 1.0 56
            2.4 40 7 12.4 2.0 6.4 58
            3.0 36 8 13.0 2.0 9.6 58
            4.0 34 11 12.0 1.6 8.6 52
            """, m =>
        {
            Walk(m); m.On(.5f, () => { m.Say("attack", -3); m.Sound("spell/Barkskin/cast", 4); m.Sound("spell/Tranquility/pre", 2); }); m.On(1.0f, () => { var g = Flat(m, 0, 0, -3.4f); Lay(g, 1, Moon, 3, 0, 1.6f, 1.2f); Lay(g, 4, Moon, 2.6f, 0, 1.4f, 1); Post(g, Moon, 1.2f, 9, 0, 1, 1.2f); m.Sound("voice/1917/aggro", 7); }); Phantom(m, Moon, 1.1f, .92f, 1917, ["Stand", "Walk"], 3.9f, s => (0, 0, -3.4f, 0), 1.6f, speed: 1.2f, solid: .86f);
            float Z(float c) => Mathf.Lerp(-3.4f, 17, Math.Clamp((c - 1.98f) / 1.12f, 0, 1)); Phantom(m, Moon, 1.98f, 1.35f, 1917, ["Run", "Walk"], 3.9f, s => (0, .22f * MathF.Abs(MathF.Sin(s * 11)), Z(1.98f + s) + Math.Max(0, s - 1.12f) * 18, 0), 1.7f, speed: 1.7f, solid: .86f); m.On(1.95f, () => { m.Say("strong", 4); m.Sound("spell/Charge/cast", 6); m.Sound("spell/Feral Charge/cast", 5); m.Shake(.4f); }); m.While(1.98f, 3.1f, k => { float z = Z(m.Clock); var g = Flat(m, 0, 0, z - .6f); if (m.Nth(1)) { Mist(g, new(.62f, .66f, .74f, .45f), Vector3.Up * .3f, Vector3.Back + Vector3.Up * .6f, 50, 4, 4, 2, .9f); Streaks(g, Moon, Vector3.Up * 2 + Vector3.Right * (GD.Randf() * 3 - 1.5f), Vector3.Back, 8, 3, 8, 1.4f, .35f, 0); } if (m.Nth(3)) { Lay(g, 1, Leaf, 1.7f, 0, 1.5f, 1); Motes(g, Moon, 1.2f, 8, 1.6f, 2, .2f, 5); m.Shake(.22f); m.Sound("voice/1917/step", 5); } FxLights.Add(g.Position + Vector3.Up * 2, Moon.Mid, 4, 11, .12f); });
            float hits = 1.98f + 1.12f * (9 - 1.6f + 3.4f) / 20.4f; m.On(hits, () => { m.Sound("spell/Charge/hit", 7); m.Sound("spell/Starfire/hit", 6); m.Sound("voice/1917/attack", 6); m.Slowly(.28f, .15f); m.Shake(1.2f); var a = m.Foe.Chest; var n = Node(a, m.Yaw); foreach (int q in new[] { -1, 1 }) for (int i = 0; i < 3; i++) Edge(n, i % 2 == 0 ? Moon : Leaf, new(q * (.4f + .4f * i), .3f * i, 0), 2.6f, q * (60 + 12 * i), .02f * i, .6f, 2, q < 0); Star(n, Moon, default, 9); Dome(n, Moon, 3.6f, 0, .5f, 1.4f, from: .1f); Streaks(n, Moon, default, Vector3.Forward, 60, 80, 26, 1.2f, .5f, 4); var g = Node(m.Foe.At, m.Yaw); Floor(g, 0, Moon, 7, 0, .7f, 1.7f); Floor(g, 3, Moon, 3.6f, 0, 2.6f, 1.5f); Boulders(g, Stone_, 12, 2, 3.4f, .32f, 0, 1.3f); Leaves(a, 2, 50); Blood(a, m.Ahead, 24); FxLights.Add(a, Moon.Mid, 4.2f, 14, .6f); Ripple(a, 6, .09f, .55f); m.Foe.Fling(m.D(new(1, 11, 12)), new(7, 1, 3)); });
        });
        // ── All of it.
        yield return new("Druid", "The moon falls", 4.6f, "ReadySpellOmni", "18849 0 9.5", $"""
            0.0 s  {Mage_}
            0.55 s {Both_}
            1.10 s {Raise_} R .34 1.12 -.04 L -.34 1.12 -.04
            1.90 s {Raise_} B -26 0 0 R .20 1.16 -.10 L -.22 1.16 -.10 H 0 -.06 -.04
            2.35 s {Raise_} B -20 0 0 R .16 1.16 .10 L -.18 1.16 .10 H 0 -.08 0
            2.96 i {Slam_} H 0 -.28 .10
            4.4 s  {Mage_}
            """, """
            0.0 36 5 6.0 1.4 .4 46
            1.0 26 -12 9.4 4.2 3.0 62
            1.9 22 -12 13.0 6.4 6.4 66
            2.8 24 -2 16.0 5.0 7.4 64
            3.2 28 8 16.0 2.8 8.6 62
            4.6 32 14 14.0 1.8 8.4 54
            """, m =>
        {
            Walk(m); Night(m, .5f, 2.9f, 32, () => m.P(0, 1, 7), new(.01f, .015f, .06f)); m.On(.4f, () => { m.Say("attack", -4); m.Sound("spell/Moonfire/cast", 4); m.Sound("spell/Starfire/pre", 5); }); const float fall = 1.32f; Vector3 Moon_(float c) { float k = Math.Clamp((c - (3.0f - fall)) / fall, 0, 1); k = k * k * (.35f + .65f * k); return m.P(0, Mathf.Lerp(15.5f, 1.4f, k), Mathf.Lerp(13.5f, 9.5f, k)); } float Size(float c) => 3.7f * Out((c - .8f) / .9f);
            // A moon with seas and craters, not a ball of light.
            m.On(.8f, () => { var paint = new ShaderMaterial { Shader = new Shader { Code = "shader_type spatial; render_mode unshaded, shadows_disabled; uniform float heat = 0.0; varying vec3 o; float h(vec3 p) { p = fract(p * .3183 + .1); p *= 17.0; return fract(p.x * p.y * p.z * (p.x + p.y + p.z)); } float n(vec3 x) { vec3 i = floor(x), f = fract(x); f = f * f * (3.0 - 2.0 * f); return mix(mix(mix(h(i), h(i + vec3(1,0,0)), f.x), mix(h(i + vec3(0,1,0)), h(i + vec3(1,1,0)), f.x), f.y), mix(mix(h(i + vec3(0,0,1)), h(i + vec3(1,0,1)), f.x), mix(h(i + vec3(0,1,1)), h(i + vec3(1,1,1)), f.x), f.y), f.z); } float crater(vec3 p, float s) { vec3 q = p * s, c = floor(q), f = fract(q) - .5; float r = length(f - (vec3(h(c), h(c + 7.0), h(c + 13.0)) - .5) * .4) / (.18 + .22 * h(c + 3.0)); return smoothstep(1.0, .75, r) * -.35 + smoothstep(.22, .0, abs(r - 1.0)) * .30; } void vertex() { o = VERTEX * 2.0; } void fragment() { vec3 p = normalize(o); float sea = smoothstep(.42, .62, n(p * 2.2 + 3.0) * .7 + n(p * 5.0) * .3), v = .80 - .34 * sea + crater(p, 2.6) + crater(p + 4.0, 5.0) * .7 + (n(p * 19.0) - .5) * .16; float f = clamp(dot(NORMAL, VIEW), 0.0, 1.0); vec3 c = mix(vec3(.30, .40, .72), vec3(.95, .97, 1.0), clamp(v, 0.0, 1.0)) * (.45 + .62 * f); c += vec3(.45, .62, 1.0) * pow(1.0 - f, 2.6) * .9; float crack = pow(clamp(1.0 - abs(n(p * 5.0 + 9.0) - .5) * 14.0, 0.0, 1.0), 2.0); c = mix(c, vec3(.75, .86, 1.0) * 1.8, crack * heat) + vec3(.30, .45, .95) * heat * .35 * max(0.0, -normalize((vec4(p, 0.0)).xyz).y + .3); ALBEDO = c; }" } }; var b = new MeshInstance3D { Mesh = ball, MaterialOverride = paint, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; var n = Free(m.At); n.Add(b, 0, 2.24f, null, (x, t) => { float c = .8f + t * 2.24f; x.Node.GlobalPosition = Moon_(c); x.Node.Scale = Vector3.One * Math.Max(.02f, Size(c)); x.Node.Rotation = new(c * .3f, c * .45f, 0); paint.SetShaderParameter("heat", Ease((c - 2.1f) / .7f)); }); });
            m.On(1.65f, () => { m.Say("strong", 3); m.Sound("spell/Starfire/fly", 6); m.Sound("spell/Earth Shock/hit", 4); Lay(Flat(m, 0, 0, 9.5f), 4, Moon, 5.4f, 0, 1.3f, 1.4f); Floor(Flat(m, 0, 0, 9.5f), 1, Moon, 5.8f, 0, 1.3f, 1.1f); }); m.While(1.7f, 3.0f, k => { var at = Moon_(m.Clock); if (m.Nth(1)) { var n = Free(at + Vector3.Up * 2 + new Vector3(GD.Randf() - .5f, 0, GD.Randf() - .5f) * 6); Streaks(n, Moon, default, Vector3.Up, 12, 4, 16, 1.6f, .4f, 0); Fires(Free(at - Vector3.Up * 2.8f + new Vector3(GD.Randf() - .5f, 0, GD.Randf() - .5f) * 4), Moon, default, 1, 4, 2.4f, 7, .5f); } if (m.Nth(4)) { m.Shake(.12f + .55f * k); FxLights.Add(at - Vector3.Up * 3, Moon.Mid, 4 + 4 * k, 20, .2f); Boulders(Flat(m, 0, 0, 9.5f), Stone_, 3, 4, 1.2f + 1.6f * k, .24f, 0, 1); } if (m.Nth(9)) m.Sound("spell/Thunder Clap/cast", -8 + 8 * k); });
            m.On(3.0f, () => { m.Say("strong", 6); m.Sound("spell/Thunder Clap/cast", 10); m.Sound("spell/Starfire/hit", 9); m.Sound("spell/Pyroblast/hit", 7); m.Slowly(.45f, .10f); Crash(m, m.P(0, 0, 9.5f), Moon, 7, new(.32f, .35f, .46f), 2.2f); var g = Flat(m, 0, 0, 9.5f); Star(g, Moon, Vector3.Up * 1.5f, 18); for (int i = 0; i < 3; i++) Dome(g, Moon, 5 + 2.4f * i, .06f * i, .6f, 1.4f, squash: .7f, from: .1f); Post(g, Moon, 2.6f, 18, 0, .8f, 1.6f); Mist(g, new(.70f, .76f, .90f, .5f), Vector3.Up * .5f, Vector3.Right, 180, 60, 18, 4.4f, 1.8f, ring: 3); Shards(g, Moon, Vector3.Up, Vector3.Up, 90, 90, 18, .6f, 1.4f, 9); for (int i = 0; i < 22; i++) { float a = i * 2.4f, size = .5f + 1.1f * GD.Randf(); var way = new Vector3(MathF.Sin(a), .55f + .9f * GD.Randf(), MathF.Cos(a)) * (6 + 5 * GD.Randf()); var r = VfxBuild.Instance(VfxBuild.Boulder, VfxBuild.SolidMaterial(0, new(.55f, .60f, .72f), Moon.Mid, .5f), default, Vector3.One * size); r.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; g.Add(r, 0, 1.7f, null, (x, t) => { float s = t * 1.7f; var at = Vector3.Up * 1.4f + way * s + Vector3.Down * 11 * s * s; x.Node.Position = at with { Y = Math.Max(at.Y, size * .2f) }; x.Node.Rotation = new(s * 5 + a, s * 3, 0); x.Node.Scale = Vector3.One * size * Math.Min(1, (1 - t) * 4); }); } FxLights.Add(m.P(0, 5, 9.5f), Moon.Mid, 4.5f, 26, 1.1f); Ripple(m.P(0, 1.5f, 9.5f), 12, .14f, .8f); m.Foe.Fling(m.D(new(0, 9, 8)), new(6, 1, 2)); });
        });
        // ── A thorn hedge that runs.
        yield return new("Druid", "Brambles", 3.2f, "ReadySpellOmni", "18849 0 6.6", $"""
            0.0 s  {Mage_}
            0.45 s {Gather_}
            0.86 i {Slam_}
            1.30 s {Slam_} H 0 -.20 .04 B 30 0 0
            1.75 o {Raise_}
            2.35 s {Raise_} B -20 0 0
            2.63 i {Slam_}
            3.0 s  {Mage_}
            """, """
            0.0 48 7 5.8 1.4 .6 46
            0.9 40 6 7.6 1.4 2.8 50
            1.6 34 2 9.6 2.0 4.8 54
            2.4 32 0 10.2 2.6 5.4 56
            2.8 34 9 10.4 1.7 5.8 54
            3.2 34 11 9.6 1.5 5.8 50
            """, m =>
        {
            Walk(m); m.On(.35f, () => { m.Say("attack", -3); m.Sound("spell/Entangling Roots/pre", 4); }); m.On(.86f, () => { m.Sound("spell/Entangling Roots/cast", 6); m.Sound("spell/Earth Shock/cast", 3); m.Shake(.35f); Floor(Flat(m, 0, 0, .8f), 0, Leaf, 3, 0, .5f, 1.5f); }); for (int i = 0; i < 22; i++) { int k = i; float z = 1.2f + .47f * k, t = .9f + .022f * k; m.On(t, () => { float side = k % 2 == 0 ? 1 : -1; var at = Grounded(m.P(side * .35f, 0, z)); var way = m.Ahead; float tall = 1.1f + .5f * GD.Randf(); Root_(1.0f, .17f, (s, q) => at + Vector3.Up * (tall * MathF.Sin(q * Mathf.Pi * .82f) - .1f) + way * 1.5f * q - m.Right * side * .9f * MathF.Sin(q * 3), at.Y, .12f, .25f, 1); var g = Node(at, m.Yaw); VfxBuild.Spikes(g, 0, new(.24f, .19f, .09f), Leaf.Mid, .9f, Crown(5, .34f, .8f, .8f), 0, 1, .004f, outward: true); if (k % 3 == 0) { Lay(g, 1, Leaf, 1.3f, 0, 1, .8f); Mist(g, new(.38f, .30f, .20f, .4f), Vector3.Up * .1f, Vector3.Up, 60, 5, 3, 1.3f, .7f); m.Shake(.14f); m.Sound("spell/Entangling Roots/cast", -4); } }); }
            m.On(1.2f, () => { m.Sound("spell/Rend/hit", 4); Star(Node(m.Foe.Chest), Leaf, default, 5); Blood(m.Foe.Chest, Vector3.Up, 10); m.Shake(.4f); m.Foe.Hit(); m.Foe.Led(.5f, k => m.P(0, 1.9f * Ease(k), 6.6f)); m.Foe.Pose("R .52 .86 .02 L -.52 .86 .02 B -12 0 0 N -26 0 0 r .14 .06 .04 l -.14 .02 .10 t 40 40 0", 1.35f); var foot = Grounded(m.P(0, 0, 6.6f)); Heave(foot, m.Yaw, 1.1f, 1.8f); Lay(Node(foot, m.Yaw), 1, Leaf, 2.8f, 0, 1.6f, 1.1f); for (int i = 0; i < 6; i++) { float a = i * Mathf.Tau / 6; int k = i; Root_(1.45f, .24f, (s, t) => { float turn = a + t * 3.6f + s * .5f, r = 1.35f * (1 - t) + .36f; float high = (m.Foe.Chest.Y - foot.Y + .3f) * MathF.Pow(t, .8f); return foot + new Vector3(MathF.Sin(turn) * r, high - .1f, MathF.Cos(turn) * r); }, foot.Y, .28f, .16f, 1.1f); } });
            m.While(1.5f, 2.4f, k => { if (m.Nth(5)) { m.Sound("spell/Entangling Roots/state", 0); Leaves(m.Foe.Chest, .8f, 6); Blood(m.Foe.Chest, Vector3.Down, 3); } }); m.On(2.4f, () => { m.Say("strong", 4); m.Foe.Led(.22f, k => m.P(0, 2.3f * (1 - k * k), 6.6f)); }); m.On(2.63f, () => { m.Sound("spell/Thunder Clap/cast", 7); m.Sound("spell/Earth Shock/hit", 6); m.Slowly(.28f, .15f); Crash(m, m.P(0, 0, 6.6f), Leaf, 4.2f, new(.32f, .26f, .16f), 1.2f); var g = Flat(m, 0, 0, 6.6f); VfxBuild.Spikes(g, 0, new(.24f, .19f, .09f), Leaf.Mid, 1.1f, Crown(14, 2.2f, 2.0f, .6f), 0, 1.5f, .006f, outward: true); Leaves(m.P(0, .8f, 6.6f), 2.6f, 60, 2, 3); Blood(m.P(0, .5f, 6.6f), Vector3.Up, 20); m.Foe.Fall(); });
        });
        // ── He is feathered now, and holds the day in one hand and the night in the other.
        yield return new("Druid", "Sun and moon", 3.8f, "ReadySpellOmni", "18849 0 8", $"""
            0.0 s  {Mage_}
            0.50 s {Both_}
            3.40 s {Both_}
            3.7 s  {Mage_}
            """, """
            0.0 40 6 6.0 1.6 .4 46
            1.0 34 3 7.8 2.0 1.2 52
            1.8 30 5 10.4 2.2 5.4 56
            2.6 28 3 11.0 2.6 5.6 58
            3.1 30 7 12.0 2.2 7.0 58
            3.8 34 10 10.6 1.7 7.0 52
            """, m =>
        {
            Walk(m); m.On(.3f, () => { m.Say("attack", -2); m.Sound("voice/15374/aggro", 7); }); Become(m, Moon, 15374, 3.0f, .48f, 3.45f, 0, (.48f, ["ReadySpellOmni", "SpellPrecast", "Stand"], 1), (1.25f, ["SpellCastDirected", "SpellCast", "AttackUnarmed"], 1.2f), (1.85f, ["SpellCastOmni", "SpellCast", "AttackUnarmed"], 1.2f), (2.4f, ["SpellCastOmni", "SpellPrecast", "Stand"], .8f));
            Vector3 Up_(int q, float c) { float a = c * 2.6f + (q > 0 ? 0 : Mathf.Pi); return m.Feet + Vector3.Up * (3.1f + .3f * MathF.Sin(c * 3 + q)) + (m.Right * MathF.Cos(a) + m.Front * MathF.Sin(a) * .7f) * 1.75f; } Vector3 Fly(int q, float c) { float go = q > 0 ? 1.33f : 1.83f, k = Math.Clamp((c - go) / .42f, 0, 1); var from = Up_(q, Math.Min(c, go)); return from.Lerp(m.Foe.Chest, k * (.5f + .5f * k)) + m.Right * MathF.Sin(k * Mathf.Pi) * 1.6f * q; }
            foreach (int q in new[] { 1, -1 }) { int z = q; var p = q > 0 ? Dawn : Moon; float lands = q > 0 ? 1.75f : 2.25f; Ball(m, p, .75f, lands - .75f, .62f, s => Fly(z, .75f + s), s => Out(s / .4f), z > 0 ? 1 : -1); m.While(.8f, lands, k => { if (m.Nth(2)) { var at = Fly(z, m.Clock); Motes(Free(at), p, .5f, 2, 1, .4f, .14f, 0); FxLights.Add(at, p.Mid, 2.6f, 8, .12f); } }); m.On(lands - .42f, () => { m.Sound(z > 0 ? "spell/Wrath/cast" : "spell/Starfire/cast", 5); m.Shake(.2f); }); m.On(lands, () => { m.Sound(z > 0 ? "spell/Wrath/hit" : "spell/Moonfire/hit", 7); var a = m.Foe.Chest; var n = Node(a, m.Yaw); Star(n, p, default, 7); Dome(n, p, 2.7f, 0, .42f, 1.4f, from: .1f); Streaks(n, p, default, Vector3.Up, 170, 40, 15, .9f, .45f, 5); if (z > 0) Fires(n, Dawn, default, .8f, 22, 1.6f, 6, .7f); else Shards(n, Moon, default, Vector3.Up, 160, 28, 11, .34f, .9f, 9); var g = Node(m.Foe.At, m.Yaw); Floor(g, 0, p, 4.6f, 0, .5f, 1.6f); FxLights.Add(a, p.Mid, 5, 12, .45f); Ripple(a, 3.6f, .06f, .42f); m.Shake(.55f); m.Foe.Hit(); }); }
            // Both at once: they circle each other above, melt together, and that falls.
            Vector3 High(float c) => m.Feet + Vector3.Up * (4.2f + .5f * Ease((c - 2.35f) / .3f)) + m.Front * .4f; Vector3 Pair(int q, float c) { float a = c * 15, r = 1.5f * (1 - Ease((c - 2.35f) / .4f)); return High(c) + (m.Right * MathF.Cos(a) + Vector3.Up * MathF.Sin(a)) * r * q; } foreach (int q in new[] { 1, -1 }) { int z = q; Ball(m, q > 0 ? Dawn : Moon, 2.32f, .46f, .8f, s => Pair(z, 2.32f + s), s => Out(s / .15f)); } Vector3 last(float c) => High(2.74f).Lerp(m.Foe.Chest, In((c - 2.74f) / .26f)); foreach (var (p, size) in new[] { (Dawn, 1.25f), (Moon, 1.5f) }) Ball(m, p, 2.72f, .28f, size, s => last(2.72f + s), null, p == Dawn ? 1 : -1); m.On(2.72f, () => { m.Say("strong", 5); m.Sound("voice/15374/attack", 7); Star(Free(High(2.7f)), Light, default, 11); m.Shake(.5f); Ripple(High(2.7f), 5, .08f, .4f); });
            m.On(3.0f, () => { m.Sound("spell/Starfire/hit", 8); m.Sound("spell/Wrath/hit", 8); m.Sound("spell/Thunder Clap/cast", 6); m.Slowly(.32f, .14f); Crash(m, m.Foe.At, Moon, 4.6f, new(.27f, .26f, .32f), 1.4f); var a = m.Foe.Chest; var n = Node(a, m.Yaw); Star(n, Light, default, 11); for (int i = 0; i < 8; i++) Edge(n, i % 2 == 0 ? Dawn : Moon, default, 3.8f, i * 45, .012f * i, .7f, 2.1f, i % 2 == 1); Dome(n, Dawn, 3.0f, 0, .45f, 1.4f, from: .1f); Dome(n, Moon, 4.6f, .05f, .55f, 1.4f, from: .1f); Fires(n, Dawn, default, 1.2f, 40, 2, 8, .9f); Shards(n, Moon, default, Vector3.Up, 170, 60, 15, .4f, 1.1f, 9); FxLights.Add(a, Light.Mid, 4.5f, 15, .7f); Ripple(a, 7, .10f, .6f); Feathers(Node(m.Foe.At), Moon, 3, 26, 3); m.Foe.Fling(m.D(new(0, 10, 8)), new(6, 0, 2)); });
        });
        // ── An ancient walks slowly. It does not have to walk far.
        yield return new("Druid", "The ancient", 4.1f, "ReadySpellOmni", "18849 0 6", $"""
            0.0 s  {Mage_}
            0.55 s {Both_}
            1.10 s {Raise_}
            1.62 i {Slam_} R .30 .50 .40 L -.30 .50 .40
            2.10 s {Beckon} R .30 1.10 -.10 T 0 34 0
            2.60 s {Beckon} R .30 1.14 -.16 T 0 40 0
            2.84 i {Fling_} R -.04 .56 .60 L -.30 .56 .06 T 0 -28 0
            3.9 s  {Mage_}
            """, """
            0.0 40 6 6.0 1.4 .4 46
            0.9 34 -6 10.0 3.4 .6 60
            1.7 32 2 14.0 3.4 2.6 62
            2.5 34 -2 15.0 4.4 3.8 62
            3.0 34 6 14.6 3.0 5.0 60
            4.1 36 12 12.6 1.8 5.4 52
            """, m =>
        {
            Walk(m); m.On(.35f, () => { m.Say("attack", -2); m.Sound("spell/Barkskin/cast", 5); }); m.On(.55f, () => { var g = Flat(m, 0, 0, -2.6f); Lay(g, 1, Leaf, 3.4f, 0, 1.6f, 1.2f); Boulders(g, Stone_, 18, 2.2f, 3, .4f, 0, 1.3f); Floor(g, 3, Leaf, 3.4f, 0, 2.4f, 1.4f); m.Shake(.6f); m.Sound("spell/Earth Shock/hit", 5); }); m.On(.75f, () => m.Sound("voice/860/aggro", 9)); m.On(.6f, () => { for (int i = 0; i < 6; i++) { float a = i * Mathf.Tau / 6; var foot = Flat(m, MathF.Sin(a) * 2, 0, -2.6f + MathF.Cos(a) * 2).Position; int k = i; Root_(1.2f, .26f, (s, t) => foot + Vector3.Up * 2.6f * MathF.Sin(t * 2.6f) + (m.Right * MathF.Sin(a + 2.4f) + m.Ahead * MathF.Cos(a + 2.4f)) * 1.6f * t, foot.Y, .25f, .3f); } });
            float Go(float c) => -2.7f + .8f * Ease((c - 1.25f) / .35f) + 1.0f * Ease((c - 2.1f) / .5f); float From(float c) => -7.5f * (1 - Out((c - .6f) / .5f)) + .5f * MathF.Sin(Math.Clamp((c - 1.25f) / .38f, 0, 1) * Mathf.Pi) - 7.5f * Ease((c - 3.5f) / .4f); Beast(m, Leaf, .6f, 3.95f, 860, 7.4f, c => (1.6f, From(c), Go(c), -8), [(.6f, ["Stand"], 1), (1.26f, ["Walk", "Run"], 1.4f), (1.78f, ["Stand"], 1), (2.35f, ["AttackUnarmed", "Attack1H"], .82f)]); m.While(.9f, 3.6f, k => { if (m.Nth(4)) Motes(Free(m.P(1.6f, 6.4f, -2.4f)), Leaf, 2, 3, 2.2f, -.7f, .3f, 7); });
            m.On(1.64f, () => { m.Say("strong", 2); m.Sound("spell/War Stomp/cast", 9); m.Sound("spell/Thunder Clap/cast", 7); m.Sound("voice/860/step", 8); m.Slowly(.2f, .2f); m.Shake(1.4f); var g = Flat(m, 0, 0, 0); Floor(g, 0, Leaf, 6.6f, 0, .7f, 1.8f); Floor(g, 0, Amber, 5, .06f, .7f, 1.4f); Floor(g, 3, Leaf, 5.6f, 0, 2.8f, 1.7f); VfxBuild.Spikes(g, 0, new(.34f, .28f, .18f), Leaf.Mid, .7f, Crown(20, 5, 1.0f, .8f), .10f, 1.4f, .003f, outward: true); VfxBuild.Spikes(g, 0, new(.34f, .28f, .18f), Leaf.Mid, .7f, Crown(13, 2.8f, .8f, .8f), .04f, 1.4f, .003f, outward: true); Boulders(g, Stone_, 24, 4.6f, 3, .42f, 0, 1.4f); Mist(g, new(.52f, .44f, .30f, .5f), Vector3.Up * .2f, Vector3.Right, 180, 40, 11, 2.8f, 1.2f, ring: 2); Ripple(m.At + Vector3.Up, 7, .08f, .6f); m.Foe.Hit(); });
            m.On(2.4f, () => m.Sound("voice/860/strong", 9)); m.On(2.85f, () => { m.Sound("voice/860/attack", 8); m.Sound("spell/Thunder Clap/cast", 8); m.Sound("spell/Maul/hit", 8); m.Slowly(.32f, .14f); Crash(m, m.P(0, 0, 6), Leaf, 5, new(.34f, .28f, .18f), 1.6f); var n = Node(m.Foe.Chest, m.Yaw); Star(n, Leaf, default, 9); Streaks(n, Leaf, default, Vector3.Forward, 60, 80, 26, 1.2f, .5f, 4); Leaves(m.Foe.Chest, 3, 70, 2.2f, 3.4f); Boulders(Flat(m, 0, 0, 6), Bark, 16, 2, 4, .36f, 0, 1.4f); Blood(m.Foe.Chest, m.Ahead, 24); m.Foe.Fling(m.D(new(0, 11, 12)), new(7, 0, 2)); });
        });
        // ── She has slept for a very long time, and is not quite awake even now.
        yield return new("Druid", "The green dragon", 4.7f, "ReadySpellOmni", "18849 0 10", $"""
            0.0 s  {Mage_}
            0.55 s {Horn}
            1.30 s {Raise_}
            1.95 s {Raise_} B -20 0 0
            2.32 i {Beckon} R .10 .82 .56
            3.35 s {Beckon} R .12 .80 .54
            3.58 i {Slam_}
            4.5 s  {Mage_}
            """, """
            0.0 36 6 6.0 1.4 .4 46
            1.2 28 -10 11.0 4.4 1.0 62
            2.1 28 0 15.0 4.6 3.6 64
            3.0 26 3 16.4 3.8 6.6 62
            3.7 28 7 16.0 3.0 7.6 60
            4.7 32 13 13.6 1.8 8.0 52
            """, m =>
        {
            Walk(m); m.On(.4f, () => { m.Say("attack", -4); m.Sound("spell/Tranquility/pre", 5); }); m.While(.6f, 3.7f, k => { if (m.Nth(2)) { Motes(Flat(m, GD.Randf() * 14 - 7, 0, GD.Randf() * 14 - 3), Leaf, 1.4f, 3, 2.2f, 1.6f, .18f, 0); } if (m.Nth(9)) Mist(Flat(m, GD.Randf() * 10 - 5, 0, GD.Randf() * 10 - 4), new(.18f, .40f, .20f, .28f), Vector3.Up * .4f, Vector3.Right, 180, 4, 1.4f, 4, 2); }); m.On(.9f, () => { var g = Flat(m, 0, 0, -3.4f); Lay(g, 4, Leaf, 4.6f, 0, 1.6f, 1.3f); Lay(g, 1, Leaf, 5.4f, 0, 2.2f, 1); Post(g, Leaf, 2.4f, 14, 0, .8f, 1.3f); m.Sound("voice/15364/aggro", 10); m.Shake(.5f); });
            float High(float c) => -.6f + 12 * (1 - Out((c - 1.0f) / .75f)) + .35f * MathF.Sin(c * 4) + 13 * Ease((c - 3.75f) / .6f); Beast(m, Leaf, 1.0f, 4.35f, 15364, 3.4f, c => (0, High(c), -4.2f - 5 * (1 - Out((c - 1.0f) / .75f)) + 7 * Ease((c - 3.75f) / .6f), 0), [(1.0f, ["Fly", "FlyStand", "Stand"], 1.1f), (2.2f, ["FlyAttack", "FlyStand", "Fly", "Stand"], 1.0f)]); foreach (float t in new[] { 1.5f, 2.1f, 2.7f, 3.3f, 3.9f }) m.On(t, () => { m.Sound("voice/15364/wing", 7); Mist(Flat(m, 0, 0, -1), new(.4f, .44f, .3f, .4f), Vector3.Up * .2f, Vector3.Right, 180, 18, 10, 2.4f, .9f, ring: 2); m.Shake(.2f); });
            Vector3 Mouth() => m.P(0, High(m.Clock) + 6.1f, 2.4f); m.On(2.25f, () => { m.Say("strong", 1); m.Sound("spell/Flame Breath/cast", 8); m.Sound("spell/Dragon's Breath/cast", 5); }); m.While(2.28f, 3.4f, k => { var from = Mouth(); var to = m.P(MathF.Sin(m.Clock * 5) * 1.0f, .4f, 10); var way = to - from; for (int i = 0; i < 3; i++) { float q = GD.Randf(); var at = from.Lerp(to, q); Fires(Free(at), i == 0 ? Venom : Leaf, default, .2f + 1.0f * q, 5, 1.0f + 2.6f * q, 2 + 3 * q, .45f); } Streaks(Free(from), Leaf, default, way.Normalized(), 9, 5, 30, 1.3f, .4f, 0); if (m.Nth(2)) { Mist(Free(to), new(.24f, .46f, .16f, .5f), default, Vector3.Up, 90, 6, 5, 3.4f, 1.1f); FxLights.Add(from.Lerp(to, .7f), Leaf.Mid, 5, 14, .14f); } if (m.Nth(5)) { m.Shake(.35f); Floor(Free(to), 3, Leaf, 3, 0, 1.6f, 1.3f); } }); foreach (float t in new[] { 2.4f, 2.62f, 2.84f, 3.06f, 3.28f }) m.On(t, () => { m.Sound("spell/Wrath/hit", 2); Star(Node(m.Foe.Chest), Leaf, default, 4); m.Foe.Hit(); });
            m.On(3.4f, () => { m.Sound("voice/15364/attack", 9); m.Sound("spell/Wrath/fly", 6); }); Ball(m, Leaf, 3.38f, .22f, 1.5f, s => m.P(0, High(3.38f) + 6.1f, 2.4f).Lerp(m.P(0, .8f, 10), In(s / .22f)), null); m.On(3.6f, () => { m.Say("strong", 5); m.Sound("spell/Wrath/hit", 9); m.Sound("spell/Thunder Clap/cast", 8); m.Slowly(.34f, .13f); Crash(m, m.P(0, 0, 10), Leaf, 5.4f, new(.27f, .29f, .18f), 1.7f); var g = Flat(m, 0, 0, 10); Fires(g, Leaf, Vector3.Up * .3f, 2.8f, 60, 2.6f, 12, 1.1f); Post(g, Leaf, 1.4f, 14, 0, .6f, 1.5f); Lay(g, 1, Leaf, 6, 0, 2, 1.2f); Shards(g, Venom, Vector3.Up, Vector3.Up, 90, 50, 14, .4f, 1.2f, 9); Leaves(m.P(0, 1.5f, 10), 4, 70, 2.4f, 3.4f); FxLights.Add(m.P(0, 2, 10), Leaf.Mid, 8, 19, .8f); m.Foe.Fling(m.D(new(0, 10, 8)), new(6, 0, 2)); });
        });
    }
    /// <summary>A star: a core with rays of crystal to all sides.</summary>
    static (Node3D, Action<float>?)? Star_(VfxPalette p, float size)
    {
        var h = new Node3D(); var core = VfxBuild.SolidMaterial(0, p.Mid.Lerp(p.Hot, .5f), p.Hot, 2.6f); var ray = VfxBuild.SolidMaterial(0, p.Mid, p.Hot, 1.9f); void P(Mesh q, Material mt, Basis b, Vector3 at) { var x = VfxBuild.Instance(q, mt, at, Vector3.One); x.Basis = b; x.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; h.AddChild(x); }
        P(VfxBuild.Ball, core, Basis.FromScale(Vector3.One * size * .46f), default); for (int i = 0; i < 14; i++) { float y = 1 - 2 * (i + .5f) / 14, a = i * 2.39996f, r = MathF.Sqrt(1 - y * y); var way = new Vector3(MathF.Sin(a) * r, y, MathF.Cos(a) * r); float tall = size * (i % 3 == 0 ? 1.15f : .72f); P(VfxBuild.Cone, ray, Along(way) * Basis.FromScale(new(size * .22f, tall, size * .22f)), way * (size * .34f + tall * .42f)); } return (h, null);
    }
}
