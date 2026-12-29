using Arpg.Client.Vfx;
using Godot;
namespace Legends;

/// <summary>What the dark side of the Priest is made of: limbs with a body of their own, the holes they come out of, and two great hands.</summary>
public static partial class Fx
{
    /// <summary>
    /// A limb that has thickness, a belly and a back, and takes the light of the scene. `at` gives its line for the seconds since it came, from its root at 0 to its tip at 1; `belly` the side it holds with.
    /// It grows along its own line and goes back along it, so that nothing of it ever just appears.
    /// </summary>
    public sealed partial class Limb(VfxPalette p, float time, Func<float, float, Vector3> at, Func<float, float, Vector3> belly, Func<float, Vector2> size, int kind = 0, float energy = 1, float grows = .24f, float goes = .34f, float ground = -999) : MeshInstance3D
    {
        const int N = 13; static Shader? shader; static ArrayMesh? tube; readonly VfxNode.Source? from = VfxNode.Making; float age, ends = time; bool cut; ShaderMaterial m = null!; readonly Vector3[] line = new Vector3[N], under = new Vector3[N]; readonly Vector2[] wide = new Vector2[N]; /// <summary>How far it has dissolved.</summary>
        public Func<float, float>? Gone; public bool Nail; /// <summary>From here on, between 0 and 1, it comes apart into shadow.</summary>
        public float Fray = 9;
        static ArrayMesh Tube()
        {
            const int around = 14, rings = 60; var v = new List<Vector3>(); var uv = new List<Vector2>(); var ties = new List<int>(); for (int i = 0; i <= rings; i++) for (int k = 0; k <= around; k++) { float a = k * Mathf.Tau / around, t = i / (float)rings; v.Add(new(MathF.Cos(a), t, MathF.Sin(a))); uv.Add(new(k <= around / 2 ? k * 2f / around : k * 2f / around - 2, t)); }
            for (int i = 0; i < rings; i++) for (int k = 0; k < around; k++) { int a = i * (around + 1) + k, b = a + around + 1; ties.AddRange([a, a + 1, b, b, a + 1, b + 1]); }
            var all = new Godot.Collections.Array(); all.Resize((int)Mesh.ArrayType.Max); all[(int)Mesh.ArrayType.Vertex] = v.ToArray(); all[(int)Mesh.ArrayType.TexUV] = uv.ToArray(); all[(int)Mesh.ArrayType.Index] = ties.ToArray(); var mesh = new ArrayMesh(); mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, all); return mesh;
        }
        public override void _Ready()
        {
            static Vector3 V(Color c) => new(c.R, c.G, c.B); m = new() { Shader = shader ??= GD.Load<Shader>("res://shaders/dark_limb.gdshader") }; m.SetShaderParameter("hot", V(p.Hot)); m.SetShaderParameter("mid", V(p.Mid)); m.SetShaderParameter("cool", V(p.Cool)); m.SetShaderParameter("energy", energy); m.SetShaderParameter("kind", kind); if (Hided(p) is { } hide) m.SetShaderParameter("hide", V(hide)); m.SetShaderParameter("nail", Nail ? 1f : 0f); m.SetShaderParameter("ground", ground); m.SetShaderParameter("fray", Fray);
            Mesh = tube ??= Tube(); MaterialOverride = m; CastShadow = ShadowCastingSetting.Off; PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; CustomAabb = new(-Vector3.One * 900, Vector3.One * 1800); GlobalTransform = Transform3D.Identity; Draw();
        }
        public override void _Process(double delta)
        {
            // When the move is broken off, it lets go at once and slips away.
            if (!cut && from?.Over == true) { cut = true; if (Gone is { } was) { float at_ = age, had = was(age); Gone = a => Math.Max(had, (a - at_) / .4f); ends = Math.Min(ends, age + .42f); } else ends = Math.Min(ends, age + goes); } age += (float)delta * (cut ? 1 : from?.Pace ?? 1); if (age >= ends) { QueueFree(); return; } Draw();
        }
        void Draw()
        {
            float whole = Out(age / Math.Max(.001f, grows)) * Ease((ends - age) / Math.Max(.001f, goes)); whole = Math.Max(whole, .02f); float far = 0; for (int i = 0; i < N; i++) { float t = i / (N - 1f); line[i] = at(age, t * whole); under[i] = belly(age, t * whole); wide[i] = size(t) * Math.Min(1, .25f + whole); if (i > 0) far += line[i].DistanceTo(line[i - 1]); }
            m.SetShaderParameter("pts", line); m.SetShaderParameter("belly", under); m.SetShaderParameter("size", wide); m.SetShaderParameter("age", age); m.SetShaderParameter("long_", Math.Max(.05f, far)); if (Gone is not null) m.SetShaderParameter("gone", Math.Clamp(Gone(age), 0, 1.01f));
        }
    }
    /// <summary>Roots have bark and snakes have scales. What is made of shadow has neither.</summary>
    static Color? Hided(VfxPalette p) => p == Bark ? new(.25f, .165f, .085f) : p == Venom ? new(.13f, .24f, .05f) : p == Leaf ? new(.09f, .22f, .08f) : p == Fel ? new(.10f, .16f, .05f) : null;
    /// <summary>The same place on the floor, which is nowhere quite level.</summary>
    static Vector3 Grounded(Vector3 at) => Game.It.Floor(at + Vector3.Up * 1.4f, 2.8f) is { } y ? at with { Y = y } : at;
    static Vector2 Tapered(float t, float thick) { float r = thick * (.04f + .96f * MathF.Pow(1 - t, .72f)) * (1 + .45f * MathF.Pow(Math.Max(0, 1 - t * 5), 2)); return new(r, r); }
    /// <summary>A tentacle: from `root` along whatever line it is told.</summary>
    static Limb Tentacle(VfxPalette p, float time, float thick, Func<float, float, Vector3> at, Func<float, float, Vector3> belly, float ground, float energy = 1, float grows = .24f, float goes = .34f) { var l = new Limb(p, time, at, belly, t => Tapered(t, thick), 0, energy, grows, goes, ground); World.AddChild(l); return l; }
    /// <summary>A tentacle that breaks out of the ground, sways and curls. `lean` is where to and how far, `tall` how high.</summary>
    static Limb Lash(VfxPalette p, Vector3 root, Vector3 lean, float tall, float thick, float time, float phase, float energy = 1, float curl = 1, float grows = .2f)
    {
        root = Grounded(root); var way = (lean with { Y = 0 }).LengthSquared() > .0001f ? (lean with { Y = 0 }).Normalized() : Vector3.Forward; var side = way.Cross(Vector3.Up);
        Vector3 At(float s, float t) { float hook = MathF.Max(0, t - .55f) / .45f, turn = hook * hook * (2.6f + .7f * MathF.Sin(s * 5 + phase)) * curl, sway = MathF.Sin(s * 6.5f + phase - t * 3.4f) * .22f * t * tall * .5f; return root + Vector3.Up * (tall * (1 - MathF.Pow(1 - t, 1.5f)) - .12f - hook * MathF.Sin(Math.Min(turn, Mathf.Pi) * .5f) * tall * .20f) + lean * MathF.Pow(t, 1.5f) + way * (MathF.Sin(turn) * .34f * tall * hook * .6f) + side * sway; }
        return Tentacle(p, time, thick, At, (s, t) => way + Vector3.Down * .4f, root.Y, energy, grows);
    }
    /// <summary>A tentacle that shoots up beside somebody and winds itself around them, from one height of the body to another. It closes `shuts` seconds after it came and goes wherever they go.</summary>
    static Limb Snare(VfxPalette p, Vector3 root, Func<Vector3> feet, float low, float high, float turns, float body, float thick, float time, float shuts, float phase, float energy = 1, float grows = .22f, float goes = .3f)
    {
        root = Grounded(root);         Vector3 Out_() { var d = (root - feet()) with { Y = 0 }; return d.LengthSquared() < .01f ? Vector3.Forward : d.Normalized(); } var way = Out_(); float a = MathF.Atan2(way.X, way.Z);
        Vector3 At(float s, float t)
        {
            var c = feet(); float hold = Ease((s - shuts + .10f) / .22f), sway = MathF.Sin(s * 11 + phase - t * 4) * .30f * t; var free = root + Vector3.Up * ((high + 1.1f) * t - .15f) + way * (MathF.Sin(t * 2.6f) * .55f + t * t * .35f) + way.Cross(Vector3.Up) * sway; if (hold <= 0) return free;
            const float bend = .36f; float grip = (body + thick * .55f) * (1 + .07f * MathF.Sin(s * 9 + phase)), wide = grip; Vector3 Round(float u) { float w = a + u * turns * Mathf.Tau, r = wide + MathF.Pow(Math.Max(0, u - .84f) / .16f, 2) * .34f; float slant = MathF.Sin(w + phase * 1.7f) * .17f; /* No two of them lie the same way. */ return c + new Vector3(MathF.Sin(w) * r, Math.Max(.05f, Mathf.Lerp(low, high, u) + slant), MathF.Cos(w) * r); }
            Vector3 coil; if (t < bend) { float k = t / bend; var to = Round(0); var over = root + Vector3.Up * (low + .75f) + way * .25f; coil = (root + Vector3.Down * .15f) * (1 - k) * (1 - k) + over * 2 * k * (1 - k) + to * k * k; } else coil = Round((t - bend) / (1 - bend)); return free.Lerp(coil, hold);
        }
        /* It stays thick to the end, so that every winding can be seen. */ var l = new Limb(p, time, At, (s, t) => { var at = At(s, t); return (feet() with { Y = at.Y }) - at + Vector3.Up * .001f; }, t => { float r = thick * (.10f + .90f * MathF.Pow(1 - t, .42f)) * (1 + .35f * MathF.Pow(Math.Max(0, 1 - t * 5), 2)); return new(r, r); }, 0, energy, grows, goes, root.Y); World.AddChild(l); return l;
    }
    /// <summary>Slabs that something pushes up from below.</summary>
    static void Heave(Vector3 at, float yaw, float size, float time) { var n = Node(Grounded(at), yaw); float off = GD.Randf() * 6; VfxBuild.Spikes(n, 0, new(.42f, .31f, .23f), Wraith.Mid, .45f, Enumerable.Range(0, 5).Select(i => (new Vector3(MathF.Sin(i * 1.257f + off), 0, MathF.Cos(i * 1.257f + off)) * size * .55f, size * (.55f + GD.Randf() * .35f), size * .30f, .7f)), 0, time, .004f, outward: true); Mist(n, new(.34f, .26f, .20f, .4f), Vector3.Up * .1f, Vector3.Up, 50, 5, 1.6f, size * 1.3f, .7f); }
    /// <summary>The ground breaks open: a hole with depth, and slabs that stand up around it.</summary>
    static void Pit(Vector3 at, float yaw, float r, VfxPalette p, float time, float depth = 2.6f)
    {
        static Vector3 V(Color c) => new(c.R, c.G, c.B); at = Grounded(at); var n = Node(at, yaw); var lie = Slope(at, r, out _); var m = new ShaderMaterial { Shader = pit ??= GD.Load<Shader>("res://shaders/dark_pit.gdshader"), RenderPriority = -1 }; m.SetShaderParameter("hot", V(p.Hot)); m.SetShaderParameter("mid", V(p.Mid)); m.SetShaderParameter("radius", r); m.SetShaderParameter("depth", depth); m.SetShaderParameter("up_", lie.Y);
        n.Add(new MeshInstance3D { Mesh = new PlaneMesh { Size = Vector2.One * r * 2.9f }, MaterialOverride = m, Position = Vector3.Up * .02f, Basis = n.Basis.Orthonormalized().Inverse() * lie, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }, 0, time, null, (_, t) => { float s = t * time; m.SetShaderParameter("age", s); m.SetShaderParameter("open_", Math.Max(.01f, Out(s / .22f) * Ease((time - s) / .4f))); });
        int many = (int)(6 + r * 5); VfxBuild.Spikes(n, 0, new(.40f, .30f, .23f), p.Mid, .5f, Enumerable.Range(0, many).Select(i => { float a = i * Mathf.Tau / many + GD.Randf() * .3f; return (new Vector3(MathF.Sin(a), 0, MathF.Cos(a)) * r * (.98f + GD.Randf() * .16f), .30f + GD.Randf() * .34f * Math.Min(1.4f, r), .16f + GD.Randf() * .12f, .75f); }), 0, time, .004f, outward: true);
        Mist(n, new(.10f, .03f, .16f, .55f), Vector3.Up * .1f, Vector3.Up, 40, 14, 2.6f, 1.3f * Math.Min(1.5f, r), 1.1f, ring: r * .8f);
    }
    static Shader? pit;
    /// <summary>Shows one of each for a moment before the fight, so that the first real one does not make the picture wait.</summary>
    internal static void Darken(Vector3 at) { Pit(at, 0, 1, Wraith, .3f); String(Violet, .3f, .02f, (_, t) => at + Vector3.Up * t); Snare(Shade, at + Vector3.Right, () => at, .2f, 1, 1.2f, .3f, .1f, .3f, 0, 0); Heave(at + Vector3.Left, 0, .5f, .3f); var c = new Claw(Shade, .3f, 1, 1) { Gone = .4f }; c.Grip = new(Basis.Identity, at + Vector3.Up * 2); }

    // ───────────── the hands ─────────────
    /// <summary>One great hand of shadow. `Grip` says where its wrist is (X towards the thumb, Y the back of the hand, Z where the fingers point), `Curl` how far each finger is shut, the thumb last.</summary>
    public sealed class Claw
    {
        public Transform3D Grip = Transform3D.Identity; public readonly float[] Curl = new float[5]; public float Gone = 1, Size = 1; public int Side = 1; readonly List<Limb> parts = [];
        static readonly float[] Row = [.33f, .12f, -.10f, -.31f], Long = [.86f, 1.0f, .93f, .72f];
        /// <summary>A place on a finger, 0 at its root and 1 at its tip, in the world.</summary>
        public Vector3 On(int f, float t)
        {
            float c = Curl[f]; Vector3 root, way, side; float len; if (f < 4) { root = new(Row[f] * Side, .02f, .86f); way = new Vector3(Row[f] * Side * .42f * (1 - c), 0, 1).Normalized(); len = Long[f]; side = Vector3.Down; } else { root = new(.36f * Side, -.04f, .20f); way = new Vector3(.86f * Side * (1 - c * .55f), -.18f, .62f).Normalized(); len = .78f; side = new Vector3(-.45f * Side, -.9f, .1f).Normalized(); }
            var at = root; float a = f < 4 ? -.10f : .05f, had = 0; float[] part = [.42f, .32f, .26f]; for (int j = 0; j < 3; j++) { a += c * (j == 0 ? 1.15f : 1.35f) + (j == 0 ? 0 : .16f); float go = Math.Clamp(t - had, 0, part[j]); at += (way * MathF.Cos(a) + side * MathF.Sin(a)) * go * len; had += part[j]; if (t <= had) break; }
            return Grip * (at * Size);
        }
        public Vector3 Tip(int f) => On(f, .97f); static Vector3 Elbow(float t) => new(0, .02f + .45f * t * t, -.05f - 2.6f * t); /// <summary>Where the arm comes out of the shadow.</summary>
        public Vector3 Root => Grip * (Elbow(.80f) * Size);
        public Claw(VfxPalette p, float time, int side, float size)
        {
            Side = side; Size = size; void Part(Func<float, float, Vector3> at, Func<float, float, Vector3> under, Func<float, Vector2> wide, bool nail = false, float fray = 9) { var l = new Limb(p, time, at, under, wide, 1, 1, .001f, .001f) { Gone = _ => Gone, Nail = nail, Fray = fray }; parts.Add(l); World.AddChild(l); } Vector3 Below(float s, float t) => -Grip.Basis.Y;
            Part((_, t) => Grip * (new Vector3(0, .02f - .06f * t * t, -.12f + 1.08f * t) * Size), Below, t => new Vector2(Mathf.Lerp(.25f, .44f, Ease(t / .45f)) * (t > .9f ? 1 - (t - .9f) * 3 : 1), Mathf.Lerp(.19f, .135f, t)) * size);
            /* An arm that nobody has: it comes out of the shadow. */ Part((_, t) => Grip * (Elbow(t) * Size), Below, t => new Vector2(Mathf.Lerp(.23f, .46f, t), Mathf.Lerp(.19f, .38f, t)) * size * (1 - .35f * MathF.Pow(t, 4)), false, .22f);
            for (int i = 0; i < 5; i++) { int f = i; Part((_, t) => On(f, t), Below, t => Vector2.One * size * (f == 4 ? .125f : .108f) * (1 - .30f * t + .16f * MathF.Exp(-MathF.Pow((t - .42f) * 13, 2)) + .12f * MathF.Exp(-MathF.Pow((t - .74f) * 14, 2))) * (t > .80f ? MathF.Pow(Math.Max(.02f, (1 - t) / .20f), .75f) : 1), true); }
        }
    }
    /// <summary>A string of light between two places, taut or cut.</summary>
    static Limb String(VfxPalette p, float time, float thick, Func<float, float, Vector3> at, float energy = 1.6f, float grows = .2f, float goes = .2f) { var l = new Limb(p, time, at, (_, _) => Vector3.Forward, _ => new(thick, thick), 2, energy, grows, goes); World.AddChild(l); return l; }
}
