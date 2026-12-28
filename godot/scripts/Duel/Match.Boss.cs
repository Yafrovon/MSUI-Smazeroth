using Arpg.Client.Vfx;
using Godot;
using Legends.Core;
using Legends.Duel;
using Act = Legends.Duel.Act;
using N2 = System.Numerics.Vector2;
namespace Legends;

/// <summary>What a fight with a boss needs besides an ordinary one: who moves the boss, what the floor does, lava, and a camera that stands far enough back to read all of it.</summary>
public sealed partial class Match
{
    public readonly Boss? Boss; readonly Overlord? lord; readonly List<Scorch> scorches = []; /// <summary>How deep something stands that rises out of the lava.</summary>
    public float Deep => Mid.Y - 1.4f; float greeted = -1;
    /// <summary>For trying things out: a computer moves the hero.</summary>
    public void Lend(float skill) => brains[0] = new Brain(A.Rules, skill, 7);
    void Reign(float dt) { lord?.Tick(dt); if (lord?.Said is { } words) { lord.Said = null; Hud.Speaks(Boss!.Name, words); } }
    void Lays(Event e) { if (Bout.Floors.FirstOrDefault(f => f.Id == e.Id) is not { } b) return; var s = new Scorch(this, b); scorches.Add(s); G.World.AddChild(s); }
    void Burns(int id) => scorches.FirstOrDefault(s => s.Id == id)?.Break();
    void Smoulder(float dt, float k) { foreach (var s in scorches) if (IsInstanceValid(s)) { if (!s.Over && Bout.Floors.All(f => f.Id != s.Id)) s.Over = true; s.Step(dt, k); } scorches.RemoveAll(s => !IsInstanceValid(s) || s.IsQueuedForDeletion()); }
    void Douse() { foreach (var s in scorches) if (IsInstanceValid(s)) s.QueueFree(); scorches.Clear(); }

    // ───────────── light and lava ─────────────
    /// <summary>The light of each room: what fills the shadows, what comes from the side, the haze, where the haze begins and ends.</summary>
    static readonly Dictionary<string, (Vector3 Fill, Vector3 Sun, Vector3 Haze, float Near, float Far)> lights = new()
    {
        ["monastery"] = (new(.56f, .48f, .44f), new(.80f, .62f, .44f), new(.12f, .08f, .06f), 60, 260), ["stratholme"] = (new(.50f, .46f, .54f), new(.74f, .60f, .60f), new(.14f, .09f, .10f), 60, 260), ["spire"] = (new(.54f, .45f, .42f), new(.86f, .60f, .42f), new(.12f, .06f, .04f), 60, 280), ["moltencore"] = (new(.60f, .42f, .36f), new(1.0f, .52f, .26f), new(.34f, .09f, .03f), 50, 260),
    };
    static Shader? molten;
    /// <summary>The client's lava is not part of its buildings, so the pool is filled here. What lies below it, nobody walks on.</summary>
    void Fill()
    {
        if (Bill.Realm != "moltencore") return; var m = new ShaderMaterial { Shader = molten ??= GD.Load<Shader>("res://shaders/lava.gdshader") }; var n = new MeshInstance3D { Mesh = new PlaneMesh { Size = new(150, 150), SubdivideWidth = 150, SubdivideDepth = 150 }, MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; AddChild(n); n.GlobalPosition = Mid + Vector3.Up * .92f; for (int i = 0; i < 5; i++) { float a = i * Mathf.Tau / 5; AddChild(new OmniLight3D { Position = Mid + new Vector3(Mathf.Sin(a) * 9, 3, Mathf.Cos(a) * 9), LightColor = new(1, .42f, .12f), LightEnergy = 1.6f, OmniRange = 22 }); }
    }

    // ───────────── camera ─────────────
    float height = 26, away = 16;
    /// <summary>
    /// Something large is looked at from further away and from higher up, so that one sees the floor and what is written on it. With a boss that walks the camera stays at the side, as in every fight, only softer.
    /// With one that never moves it stands behind the hero and looks at the boss, and goes around with the hero.
    /// </summary>
    void Overlook(float dt, bool jump)
    {
        if (anew > 0) { anew--; jump = true; } Vector3 a = A.GlobalPosition, b = B.GlobalPosition; var boss = Boss!; N2 fa = Flat(a), fb = Flat(b); var d = (b - a) with { Y = 0 }; float far = Math.Max(.1f, d.Length()), low = Ground(fa); Vector3 see; float want, tiltTo, distTo, fovTo = 48; if (jump && float.IsNaN(side)) side = 0;
        if (boss.Fixed) { want = Mathf.Atan2(-d.X, -d.Z); float reach = far - A.Foe.Rules.Girth; tiltTo = 20; distTo = 18 + Math.Clamp(reach, 0, 14) * .30f; see = a.Lerp(b with { Y = low }, .34f) with { Y = low + 2.9f }; fovTo = 60; }
        else
        {
            var way = d / far; var back = new Vector3(-way.Z, 0, way.X); want = Mathf.Atan2(back.X, back.Z); if (Math.Abs(Mathf.AngleDifference(side, want)) > Mathf.Pi / 2) want += Mathf.Pi; float need = Math.Clamp((far + boss.Tall * 1.4f + 6) / 1.05f, 13.5f, 30); if (!jump) want = Best(want, Math.Max(far, need * 1.1f), fa, fb, dt); tiltTo = 23; distTo = need; see = (a * .55f + b * .45f) with { Y = low + 1.2f + boss.Tall * .22f };
        }
        float turn = Mathf.AngleDifference(side, want), most = boss.Fixed ? 2.6f : 1.5f; side = jump ? want : side + Math.Clamp(turn * (1 - MathF.Exp(-dt * (boss.Fixed ? 4.5f : 2.4f))), -dt * most, dt * most);
        var big = moments.Where(x => !x.M.Broken && x.M.Clock < x.M.Run!.What.Strokes.Max(s => s.End) + .5f).Select(x => x.M).FirstOrDefault(); great = Mathf.MoveToward(great, big is null ? 0 : 1, dt * (big is null ? 1.4f : 3)); if (big is not null && Vistas.TryGetValue(big.Run!.What.Key, out var wide_)) { distTo = Mathf.Lerp(distTo, Math.Max(distTo, wide_.Far + 3), great); see.Y = Mathf.Lerp(see.Y, Math.Max(see.Y, low + Math.Min(wide_.High, 4.4f)), great); }
        // It comes in: from low down and near, so that one sees how large it is. Then the camera goes back in one sweep.
        float show = Bout.Phase == Phase.Intro && Bout.IntroTime > 3 ? Math.Clamp(1 - (Bout.Clock - 2.1f) / .9f, 0, 1) : fallen == B || victor == A && Bout.Phase != Phase.Fight ? .55f : 0; show = show * show * (3 - 2 * show); if (show > 0) { float round = side; var front = Mathf.Atan2(Mathf.Sin(B.Yaw), Mathf.Cos(B.Yaw)); side = Mathf.LerpAngle(side, front + .38f, show * (jump ? 1 : .9f)); if (!jump && show < 1) { } see = see.Lerp(b + Vector3.Up * boss.Tall * .58f, show); distTo = Mathf.Lerp(distTo, boss.Fixed ? boss.Tall * 1.55f + 6 : boss.Tall * 1.7f + 2, show); tiltTo = Mathf.Lerp(tiltTo, boss.Fixed ? 6 : 3, show); if (greeted < 0) { greeted = Bout.Total; B.Growls("aggro", 3); B.Rig.Strike(["BattleRoar", "EmoteRoar", "Birth", "SpellCastOmni"], .7f, 1.7f); } var held = side; Aim_(see, held, distTo, tiltTo, fovTo, dt, jump || Bout.Clock < .05f, fa, fb); side = round; return; }
        Aim_(see, side, distTo, tiltTo, fovTo, dt, jump, fa, fb);
    }
    void Aim_(Vector3 see, float round, float distTo, float tiltTo, float fovTo, float dt, bool jump, N2 fa, N2 fb)
    {
        look = jump ? see : look.Lerp(see, 1 - MathF.Exp(-dt * 7)); away = jump ? distTo : Near(away, distTo, distTo > away ? 4.5f : 2.2f, dt); height = jump ? tiltTo : Near(height, tiltTo, 3.5f, dt); wide = jump ? fovTo : Near(wide, fovTo, 4, dt); float dip = Mathf.DegToRad(height); var way = new Vector3(Mathf.Sin(round) * Mathf.Cos(dip), Mathf.Sin(dip), Mathf.Cos(round) * Mathf.Cos(dip));
        // A wall behind it: rather a little higher and wider than so near that nothing can be read any more.
        float free = away; if (G.Ray(look, look + way * (away + .8f)) is { } wall) free = Math.Max(4, wall.At.DistanceTo(look) - .7f); if (free < away - .3f) { for (int i = 1; i <= 6; i++) { float up = Mathf.DegToRad(Math.Min(74, height + i * 8)); var other = new Vector3(Mathf.Sin(round) * Mathf.Cos(up), Mathf.Sin(up), Mathf.Cos(round) * Mathf.Cos(up)); float there = G.Ray(look, look + other * (away + .8f)) is { } w ? Math.Max(4, w.At.DistanceTo(look) - .7f) : away; if (there > free + 1) { free = there; way = other; if (free > away - .3f) break; } } }
        down = jump ? free : Near(down, free, free < down ? 12 : 3, dt); steer = jump || steer == default ? way : steer.Slerp(way, 1 - MathF.Exp(-dt * 9)).Normalized(); float fov = down < away - .2f ? Math.Min(80, Mathf.RadToDeg(2 * MathF.Atan(MathF.Tan(Mathf.DegToRad(wide / 2)) * away / down))) : wide;
        trauma = Math.Max(0, trauma - dt * 2.1f); float s = trauma * trauma, t = Main.Now / 1e6f; var rock = new Vector3(Mathf.Sin(t * 71), Mathf.Sin(t * 83 + 1), 0) * s * .42f; var eye = look + steer * Math.Min(away, down); if (G.Floor(eye + Vector3.Up * 3, 5) is { } y && eye.Y < y + .4f) eye.Y = y + .4f; G.Eye.Fov = fov; G.Eye.LookAtFromPosition(eye, look); G.Eye.Position += G.Eye.Basis * rock; RenderingServer.GlobalShaderParameterSet("wow_cut_camera", G.Eye.GlobalPosition); RenderingServer.GlobalShaderParameterSet("wow_cut_feet", new Vector4(look.X, look.Y - 1.2f, look.Z, -1));
    }
    Vector3 steer;
}
