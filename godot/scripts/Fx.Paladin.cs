using Arpg.Client.Vfx;
using Godot;
using Legends.Core;
namespace Legends;

/// <summary>What the Paladin's skills look like. Each has a thing of its own that one knows it by: the hammer from the sky, three swords, a cross, a church window, lances, a soul torn loose, a sun, shields, an angel, horses.</summary>
public static partial class Fx
{
    /// <summary>Does something in the middle of an effect.</summary>
    static void At(VfxNode n, float delay, Action what) => n.Add(new Node3D(), delay, .02f).OnStart = _ => what();
    static bool Paladin(Doer me, Skill s, Being? on, Vector3 there, VfxNode hit, Vector3 tip)
    {
        Vector3 up = Vector3.Up, ahead = Vector3.Forward; float R = s.Radius; VfxNode Under() => With(me, new Vector3(there.X, me.GlobalPosition.Y, there.Z)); VfxNode Before(float far) => With(me, me.GlobalPosition + me.Ahead * far); void Lamp(Vector3 at, VfxPalette p, float power, float reach, float time = .45f) => FxLights.Add(at, p.Mid, power, reach, time); float tall = on is not null && GodotObject.IsInstanceValid(on) ? on.Tall : 2; Vector3 Head() => on is not null && GodotObject.IsInstanceValid(on) ? on.Top : there + up;
        switch (s.Name)
        {
            // The hammer of the title. It falls out of the sky, stands in the broken ground, and small ones circle over whoever is dazed.
            case "Hammer of Justice":
            {
                var g = Under(); float f = s.Falls, big = 5.6f + tall * .4f; Floor(g, 1, Justice, 2.4f, 0, f + .5f, 1.2f); Drop(g, Maul, Justice, default, big, 13, 0, f, 1.35f, 10, GD.Randf() * 60 - 30, -.03f, 1.9f);
                Star(g, Justice, up * .7f, 5, f); Floor(g, 0, Justice, 6.4f, f, .7f, 1.5f); Floor(g, 3, Justice, 3.4f, f + .01f, 2.8f, 1.9f); Dome(g, Justice, 3.3f, f, .42f, 1.2f, squash: .75f, from: .1f); VfxBuild.Spikes(g, 0, new(.30f, .33f, .42f), Justice.Mid, 1.1f, Crown(11, 1.7f, 1.35f, .7f), f, 1.6f, .006f, outward: true); Shards(g, Silver, up * .3f, up, 70, 26, 11, .26f, .8f, 14, f); Streaks(g, Justice, up * .4f, up, 105, 60, 19, .9f, .42f, 9, f); Mist(g, new(.55f, .56f, .62f, .5f), up * .2f, up, 85, 26, 7, 1.7f, .9f, f, ring: 1.2f);
                At(g, f, () => { Ripple(g.GlobalPosition + up, 4.4f, .075f, .5f); Lamp(g.GlobalPosition + up * 1.6f, Justice, 5.5f, 13, .6f); G_.Shake(.75f); Sounds.Play("spell/Thunder Clap/cast", g.GlobalPosition, 4); });
                Circling(g, Maul, Justice, 3, .85f, .55f, .8f, f + .12f, Math.Max(1, s.Stun), Math.Max(1, s.Stun) * .75f, Head, true); break;
            }
            // Three swords, one after the other, crossed over whoever is judged.
            case "Judgement":
            {
                var g = Under(); Floor(g, 1, Rose, 2.5f, 0, 1.3f, 1.2f); for (int i = 0; i < 3; i++) { float late = i * .075f; int q = i == 0 ? -1 : i == 1 ? 1 : 0; var at = new Vector3(q * .95f, 0, q == 0 ? -.7f : .25f); Drop(g, Ashes, Rose, at, q == 0 ? 4.8f : 4.1f, 10, late, s.Falls, 1.2f, 4, 0, .12f, 1.5f, q * -24); Star(g, Rose, at + up * .4f, 3.6f, late + s.Falls); Streaks(g, Rose, at + up * .3f, up, 80, 20, 14, .7f, .4f, 9, late + s.Falls); Floor(g, 0, Rose, 2.1f + i * .9f, late + s.Falls, .5f, 1.1f); At(g, late + s.Falls, () => { Lamp(there, Rose, 2.6f, 8, .3f); G_.Shake(.22f); }); }
                Motes(g, Rose, 1.4f, 26, 1.4f, 3.2f, .14f, delay: s.Falls); Ripple(there, 2.6f, .05f, .45f); break;
            }
            // Down and across: the cross stays burning in the air for a moment.
            case "Crusader Strike": { var n = With(me); Cut(n, Light, 4.0f, 165, 86, 0, .36f, 1.3f, 1.25f, .34f); Cut(n, Light, 4.0f, 165, 0, .07f, .36f, 1.2f, 1.35f, .34f); Sign(hit, 0, Light, new(0, .15f, .35f), 2.35f, .03f, 1.0f, 1.0f, GD.Randf() * 16 - 8); Star(hit, Light, new(0, .55f, 0), 3.2f); Streaks(hit, Light, up * .5f, ahead + up * .4f, 75, 40, 16, .8f); Fires(hit, Gold, up * .2f, .3f, 8, .7f, 4, .5f, .05f, .5f); Lamp(there, Gold, 3, 7); Ripple(there, 2.4f, .05f, .4f); break; }
            // The window of a church lies on the ground, and its colours stand in the air above it.
            case "Consecration":
            {
                var g = Before(1); Star(g, Light, up * .4f, 4.4f); Lay(g, 0, Gold, R * 1.04f, 0, Math.Max(2, s.Lasts), 1.05f); VfxPalette[] glass = [new(new(.7f, .85f, 1), new(.12f, .32f, 1), new(.02f, .06f, .7f)), Crimson, Gold, new(new(.8f, 1, .85f), new(.08f, .82f, .36f), new(0, .35f, .14f))]; for (int i = 0; i < 16; i++) { float a = i * Mathf.Tau / 16; var post = Post(g, glass[i % 4], .30f, 3.6f + 1.2f * (i % 2), .12f + i * .018f, 1.9f, .85f); post.Node.Position += new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * R * .62f; }
                for (int i = 0; i < 4; i++) Motes(g, glass[i], R * .85f, 22, 2.6f, 2.8f, .16f, delay: .1f * i); Lamp(g.Position + up * 1.4f, Light, 3.4f, R * 2.4f, .9f); break;
            }
            // Lances break out of the ground, ring after ring.
            case "Holy Wrath":
            {
                var g = Before(1); Star(g, Silver, up * .5f, 6); Floor(g, 0, Silver, R * 1.35f, 0, .75f, 1.3f); Floor(g, 3, Justice, R * .9f, .02f, 2.2f, 1.2f); for (int row = 0; row < 3; row++) { int many = 5 + row * 4; float far = R * (.22f + .31f * row); for (int i = 0; i < many; i++) Rise(g, Lance, Silver, (i + .5f * (row % 2)) * Mathf.Tau / many + GD.Randf() * .15f, far, 3.2f + .4f * row + GD.Randf() * .6f, 10 + 9 * row, .03f + row * .075f + GD.Randf() * .02f, .8f); }
                Streaks(g, Silver, up * .4f, up, 80, 60, 22, 1.1f, .5f, 8); Shards(g, Silver, up * .3f, up, 80, 30, 10, .24f, .8f); Mist(g, new(.70f, .72f, .78f, .40f), up * .2f, up, 88, 26, 8, 1.8f, .8f, ring: R * .4f); Lamp(g.Position + up * 1.5f, Silver, 4.2f, R * 2.6f, .6f); break;
            }
            // What does not belong in there is pulled out by the light and burns above.
            case "Exorcism":
            {
                var g = Under(); Lay(g, 5, Wraith, 2.7f, 0, 1.4f, 1.1f); Star(hit, Wraith, default, 4); int look = on is not null && GodotObject.IsInstanceValid(on) ? on.Display : 16519; if (Ghost(g, look, Wraith, ["Death", "CombatWound", "Stand"], tall * 1.12f, .02f, 1.25f, (x, t) => { x.Position = up * (.3f + 5.2f * MathF.Pow(t, 1.4f)); x.Rotation = new(0, t * 5.5f, MathF.Sin(t * 9) * .18f); x.Scale = new(1 - .25f * t, 1 + .55f * t, 1 - .25f * t); }, 1.3f, speed: .5f, solid: .7f) is null) Dome(hit, Wraith, 1.6f, 0, .5f, 1.3f);
                Mist(g, new(.16f, .03f, .26f, .75f), up * .6f, up, 26, 30, 9, 1.4f, 1.1f); Post(g, Silver, .55f, 13, .10f, .8f, 1.3f); Post(g, Wraith, 1.2f, 8, 0, .6f, .8f); Star(g, Silver, up * 5, 6, .72f); Streaks(g, Silver, up * 5, up, 180, 50, 14, .8f, .5f, 4, .72f); Motes(g, Light, 1.4f, 30, 1.6f, 4.4f, .15f, delay: .2f); Lamp(there, Wraith, 3.6f, 9, .5f); At(g, .72f, () => Lamp(there + up * 3, Silver, 3.6f, 11, .4f)); Ripple(there, 2.9f, .06f, .45f); break;
            }
            // A small sun comes up in the middle of the enemy and goes off.
            case "Holy Shock":
            {
                var g = Under(); Sign(hit, 1, Dawn, default, 3.0f, 0, .72f, 1.05f); Star(hit, Dawn, default, 5); Dome(hit, Dawn, 1.3f, .02f, .42f, 1.0f, from: 1.9f); Floor(g, 3, Dawn, 2.6f, .05f, 2.2f, 1.7f); Star(hit, Dawn, default, 6.5f, .46f); Dome(hit, Dawn, 3.4f, .46f, .42f, 1.2f, from: .15f); Floor(g, 0, Dawn, 5.2f, .46f, .65f, 1.5f); Streaks(hit, Dawn, default, up, 150, 80, 22, 1.1f, .5f, 7, .46f); Fires(hit, Flame_, default, .5f, 18, 1.2f, 9, .6f, .46f, .7f); At(hit, .46f, () => { Ripple(there, 3.6f, .07f, .5f); Lamp(there, Dawn, 4.8f, 11, .5f); G_.Shake(.4f); }); Lamp(there, Dawn, 3, 8, .5f); break;
            }
            case "Avenger's Shield": { var n = With(me); Cut(n, Silver, 3.8f, 170, -6, 0, .36f, 1.1f, 1.2f, .5f); break; }
            // Feathers come down, and a halo stands over the head.
            case "Flash of Light": { var n = With(me); Sign(n, 3, Light, up * (me.Rig.Tall + .55f), .95f, 0, 1.5f, 1.1f); Post(n, Light, .75f, 8, 0, .8f, .8f); Feathers(n, Light, 1.5f, 30, 3.0f, 2.3f, .46f); Floor(n, 0, Light, 3, 0, .55f, .7f); Motes(n, Light, 1.1f, 36, 1.7f, 3, .14f); Lamp(me.Chest, Light, 2.8f, 8, .7f); break; }
            case "Holy Shield": { var n = With(me); Star(n, Silver, new(0, 1.2f, -.8f), 3.2f); Dome(n, Silver, 2.0f, 0, .5f, 1.0f, 1, from: .4f); Floor(n, 0, Silver, 3.6f, 0, .5f, .9f); Circling(n, Aegis, Silver, 4, 1.45f, 1.15f, 1.35f, 0, Math.Max(2, s.Lasts), Math.Max(2, s.Lasts) * .42f, null, true, true); Lamp(me.Chest, Silver, 2.6f, 7, .5f); break; }
            // An angel stands behind the hero and closes its wings around him.
            case "Divine Shield": { var n = With(me); Star(n, Light, up, 4.5f); Ghost(n, 5233, Light, ["Stand"], 4.8f, 0, 1.9f, (x, t) => { x.Position = new(0, .5f + .4f * MathF.Sin(t * 3), -1.3f + .5f * t); x.Scale = Vector3.One * Mathf.Lerp(.75f, 1.08f, 1 - MathF.Pow(1 - Math.Min(1, t * 3), 3)); }, 1.1f, solid: .22f); Dome(n, Silver, 2.4f, .05f, 1.3f, 1.4f, 1, from: 1.2f); Dome(n, Light, 5.5f, 0, .6f, .9f); Floor(n, 0, Light, 6.5f, 0, .8f, 1.2f); Floor(n, 1, Light, 3.2f, 0, 2.2f, 1.1f); Feathers(n, Silver, 2.4f, 36, 4.2f, 2.6f, .5f); Lamp(me.Chest, Light, 4, 11, 1); Ripple(me.Chest, 5, .06f, .6f); G_.Shake(.45f); break; }
            case "Avenging Wrath": { var n = With(me); Star(n, Light, up * 1.4f, 6); Post(n, Light, 1.0f, 13, 0, .9f, 1.3f); Post(n, Gold, 2.4f, 8, .05f, .7f, .7f); foreach (bool left in new[] { false, true }) for (int i = 0; i < 3; i++) Face(n, i == 1 ? Gold : Light, new(left ? -.7f : .7f, 1.9f, .3f), 2.7f - .5f * i, left ? 215 - 16 * i : -35 + 16 * i, .06f * i, 1.2f, 1.1f, !left, 120, .5f, 10); Sign(n, 3, Gold, up * (me.Rig.Tall + .7f), 1.2f, .05f, 2, 1.1f); Floor(n, 1, Light, 3.6f, 0, 2.4f, 1.4f); Floor(n, 0, Light, 7, 0, .8f, 1.4f); Feathers(n, Light, 2.6f, 44, 4.5f, 2.8f, .52f); Fires(n, Light, up * .2f, 1.8f, 22, 1.1f, 9, .85f, 0, .5f); Lamp(me.Chest, Light, 4.6f, 12, 1); Ripple(me.Chest, 5, .065f, .6f); G_.Shake(.5f); break; }
            default: return false;
        }
        return true;
    }
    static Game G_ => Game.It;
    /// <summary>A weapon shoots out of the ground, point up, stands and burns away. `angle`: in which direction from the middle, `lean`: how far it leans outward.</summary>
    static void Rise(VfxNode n, string item, VfxPalette p, float angle, float far, float tall, float lean, float delay, float stays)
    {
        if (Relic(item, p, tall, out var paint, 1.4f) is not { } w) return; var way = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle)); var b = new Basis(Vector3.Up.Cross(way).Normalized(), Mathf.DegToRad(lean)) * new Basis(Vector3.Up, angle); var at = way * far; float foot = Ends(item, tall).Foot; w.Basis = b;
        n.Add(w, delay, stays, null, (x, t) => { float s = t * stays, k = Math.Min(1, s / .10f), over = 1 + .16f * MathF.Exp(-Math.Max(0, s - .10f) * 16) * MathF.Cos(Math.Max(0, s - .10f) * 42); x.Node.Position = at + b.Y * (tall * (-1 + .84f * k * over) - foot); paint.Set(.12f + .88f * MathF.Pow(t, 2.2f)); }); Star(n, p, at + Vector3.Up * .2f, 1.5f, delay);
    }
    /// <summary>A weapon that flies: the picture of a missile, or a shield that goes from one to the next.</summary>
    public static Node3D? Thrown(string spell)
    {
        if (spell != "Hammer of Wrath" || Relic(Maul, Crimson, 2.1f, out var paint, 2.1f, true) is not { } w) return null; paint.Set(.35f); var spin = new Node3D(); spin.AddChild(w); spin.AddChild(new Watch { While = () => { spin.RotateObjectLocal(Vector3.Forward, (float)spin.GetProcessDeltaTime() * 26); return true; }, Over = () => { } }); return spin;
    }
    /// <summary>The shield on its way from hand to enemy to enemy and back. `at`: the places in order, `each`: seconds from one to the next.</summary>
    public static void Toss(Doer me, string? shield, Func<Vector3>[] at, float each)
    {
        var n = Node(me.Chest); var id = shield is not null && Read(shield) is not null ? shield : Aegis; if (Relic(id, Silver, 1.7f, out var paint, 1.9f, true) is not { } w) return; float all = each * (at.Length - 1); var t_ = Node(me.Chest); t_.Persistent = true; bool gone = false; t_.Update = (x, _) => { if (GodotObject.IsInstanceValid(w) && w.IsInsideTree()) x.GlobalPosition = w.GlobalPosition; if (x.Age > all && !gone) { gone = true; x.Release(.2f); } }; VfxBuild.Ribbon(t_, Silver, Vector3.Zero, .8f, .26f, 1.5f); VfxBuild.Ribbon(t_, Justice, Vector3.Zero, 1.5f, .18f, .7f); n.Add(w, 0, all, null, (x, t) => { float k = t * (at.Length - 1); int i = Math.Min(at.Length - 2, (int)k); var from = at[i](); var to = at[i + 1](); var p = from.Lerp(to, k - i) + Vector3.Up * MathF.Sin((k - i) * Mathf.Pi) * .35f; x.Node.GlobalPosition = p; x.Node.Basis = n.Basis.Inverse() * new Basis(Vector3.Up, t * all * 24) * new Basis(Vector3.Right, -1.25f); paint.Set(t > .94f ? .7f + (t - .94f) * 5 : .35f); });
    }
    /// <summary>A shield arrives.</summary>
    public static void Clang(Vector3 at, float yaw) { var n = Node(at, yaw); Star(n, Silver, default, 4.4f); Face(n, Silver, default, 2.2f, GD.Randf() * 360, 0, .42f, 1.2f, arc: 210); Dome(n, Silver, 1.8f, 0, .36f, 1.1f, from: .1f); Streaks(n, Silver, default, Vector3.Up, 140, 34, 16, .8f); FxLights.Add(at, Silver.Mid, 3, 7, .35f); Ripple(at, 2.2f, .05f, .38f); }
    /// <summary>Two horses of light gallop beside the hero and run on past the enemy.</summary>
    public static void Horses(Doer me, float time) { var n = With(me); foreach (int side in new[] { -1, 1 }) Ghost(n, 14583, Justice, ["Run"], 2.5f, side > 0 ? .03f : 0, time + .55f, (x, t) => { float late = Math.Max(0, t * (time + .55f) - time); x.Position = new(side * (1.35f + .3f * t), 0, .9f - 2.2f * t - late * 9); }, 1.2f, true, 1.9f); }
}
