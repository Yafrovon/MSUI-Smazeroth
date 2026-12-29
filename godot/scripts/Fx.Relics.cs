using Arpg.Client.Vfx;
using Godot;
using Legends.Core;
using Puff = Arpg.Client.Vfx.Burst;
namespace Legends;

/// <summary>
/// The things a spell brings with it, so that one knows it by its shape and not only by its colour: weapons and shields of the game made of light, ghosts of its creatures, signs in the air and pictures on the ground.
/// </summary>
public static partial class Fx
{
    static readonly VfxPalette Justice = new(new(.92f, .97f, 1), new(.30f, .62f, 1), new(.04f, .16f, .85f)), Silver = new(new(1, 1, 1), new(.70f, .80f, .96f), new(.20f, .30f, .62f)), Rose = new(new(1, .78f, .72f), new(1, .15f, .27f), new(.58f, .01f, .14f)), Dawn = new(new(1, .92f, .66f), new(1, .44f, .10f), new(.80f, .06f, .10f)), Crimson = new(new(1, .84f, .60f), new(1, .15f, .10f), new(.55f, .0f, .06f)), Wraith = new(new(.93f, .80f, 1), new(.56f, .16f, .96f), new(.14f, .01f, .40f)), Water_ = new(new(.86f, 1, .98f), new(.12f, .74f, .86f), new(.01f, .20f, .46f)), Stone_ = new(new(1, .86f, .60f), new(.86f, .52f, .20f), new(.30f, .15f, .05f)), Storm = new(new(.95f, .97f, 1), new(.42f, .52f, 1), new(.12f, .08f, .80f)), Petal = new(new(1, .91f, .80f), new(1, .52f, .42f), new(.84f, .18f, .36f));

    // ───────────── signs ─────────────
    static Shader? emblem, sign; static readonly QuadMesh board = new() { Size = new(2, 2) };
    /// <summary>A sign in the air. 0: burning cross, 1: small sun, 2: eye, 3: halo, 4: claw marks, 5: snow crystal.</summary>
    static VfxNode.Part Sign(VfxNode n, int kind, VfxPalette p, Vector3 at, float size, float delay, float time, float energy = 1.1f, float roll = 0, Action<VfxNode.Part, float>? move = null) { var m = Paint(emblem ??= GD.Load<Shader>("res://shaders/emblem.gdshader"), p, energy); m.SetShaderParameter("kind", kind); m.SetShaderParameter("roll", Mathf.DegToRad(roll)); m.RenderPriority = 2; return n.Add(new MeshInstance3D { Mesh = board, MaterialOverride = m, Position = at, Scale = Vector3.One * size, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = size }, delay, time, m, move); }
    /// <summary>A picture on the ground. 0: cathedral window, 1: flower, 2: water, 3: tendrils, 4: painted circle, 5: whirl.</summary>
    static void Lay(VfxNode n, int kind, VfxPalette p, float r, float delay, float time, float energy = 1, float ahead = 0) { var m = Paint(sign ??= GD.Load<Shader>("res://shaders/ground_sign.gdshader"), p, energy); m.RenderPriority = -2; m.SetShaderParameter("kind", kind); var size = new Vector3(r * 2, 2.2f + r * .14f, r * 2); m.SetShaderParameter("size", size / 2); float began = -1; var slope = n.IsInsideTree() ? n.Basis.Orthonormalized().Inverse() * Slope(n.ToGlobal(Vector3.Forward * ahead), r, out float lift) : Basis.Identity; n.Add(new MeshInstance3D { Mesh = cube, MaterialOverride = m, Position = new(0, 0, -ahead), Basis = slope * n.Basis.Orthonormalized() * Basis.FromScale(size), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }, delay, time, m, (x, t) => { if (began < 0) began = n.Age; m.SetShaderParameter("age", n.Age - began); }); }

    /// <summary>The colour a spell gives to the weapon that carries it. None: that of its school.</summary>
    public static Color? Own(string spell) => spell switch { "Hammer of Justice" => Justice.Mid, "Judgement" => Rose.Mid, "Exorcism" => Wraith.Mid, "Holy Shock" => Dawn.Mid, "Hammer of Wrath" => Crimson.Mid, "Holy Wrath" or "Avenger's Shield" => Silver.Mid, "Crusader Strike" => new(1, .72f, .24f), "Stormstrike" or "Lightning Bolt" or "Chain Lightning" => Storm.Mid, "Earth Shock" => Stone_.Mid, "Healing Wave" => Water_.Mid, "Earthbind Totem" => Leaf.Mid, "Smite" => new(1, .84f, .74f), "Holy Nova" => Petal.Mid, "Holy Fire" => Dawn.Mid, "Vampiric Touch" => Gore.Mid, "Renew" => Leaf.Mid, _ => looks.TryGetValue(spell, out var l) ? l.A.Mid : null };

    /// <summary>How the client's effect of a spell is dyed and how strong it stays.</summary>
    static (Color, float)? Dyed(string spell) => spell switch { "Hammer of Justice" => (Justice.Mid, .55f), "Judgement" => (Rose.Mid, .5f), "Exorcism" => (Wraith.Mid, .35f), "Holy Shock" => (Dawn.Mid, .45f), "Hammer of Wrath" => (Crimson.Mid, .45f), "Holy Wrath" => (Silver.Mid, .30f), "Avenger's Shield" => (Justice.Mid, .40f), "Crusader Strike" => (Gold.Mid, .55f), "Consecration" => (Gold.Mid, .18f), "Holy Shield" => (Justice.Mid, .35f), "Divine Shield" => (Light.Mid, .55f), "Avenging Wrath" => (Light.Mid, .8f), "Flash of Light" => (Light.Mid, .55f), "Pursuit of Justice" => (Justice.Mid, .5f),
        "Stormstrike" or "Lightning Bolt" or "Chain Lightning" or "Lightning Shield" => (Storm.Mid, .6f), "Earth Shock" => (Leaf.Mid, .4f), "Healing Wave" => (Water_.Mid, .5f), "Heroism" => (Ember_.Mid, .5f), "Shamanistic Rage" => (Storm.Mid, .4f), "Ghost Wolf" => (Spirit.Mid, .5f),
        "Smite" => (Petal.Mid, .45f), "Mind Blast" or "Mind Flay" or "Shadow Word: Pain" or "Shadow Word: Death" or "Psychic Scream" or "Fade" or "Shadowform" => (Wraith.Mid, .5f), "Vampiric Touch" => (Gore.Mid, .5f), "Holy Nova" => (Petal.Mid, .16f), "Holy Fire" => (Dawn.Mid, .45f), "Power Word: Shield" => (Light.Mid, .4f), "Renew" => (Leaf.Mid, .5f), "Fire Nova Totem" => (Flame_.Mid, .5f), "Flame Shock" => (Flame_.Mid, .6f), "Frost Shock" => (Ice_.Mid, .6f), "Power Infusion" => (Pink.Mid, .4f), _ => null };

    // ───────────── relics ─────────────
    /// <summary>The light a model is made of: one paint for each of its textures. `Set`: how far its time has run, it burns away at the end.</summary>
    sealed class Glowing(VfxPalette p, float energy, float body, float solid)
    {
        static Shader? code; readonly Dictionary<ulong, ShaderMaterial> all = []; readonly float seed = GD.Randf() * 10; readonly float power = energy * Soft(p);
        ShaderMaterial For(Material? was)
        {
            var from = was as ShaderMaterial; var skin = from?.GetShaderParameter("albedo_texture").As<Texture2D>(); bool card = from is not null && from.Shader.Code.Contains("blend_add"); ulong key = (skin?.GetInstanceId() ?? 0) * 2 + (card ? 1ul : 0); if (all.TryGetValue(key, out var m)) return m;
            m = new() { Shader = code ??= GD.Load<Shader>("res://shaders/relic.gdshader") }; if (skin is not null) m.SetShaderParameter("skin", skin); m.SetShaderParameter("glows", card); var b = p.Mid.Lerp(p.Hot, body).Lerp(p.Cool, .18f); var e = p.Mid.Lerp(p.Hot, .06f); m.SetShaderParameter("body", new Vector3(b.R, b.G, b.B)); m.SetShaderParameter("edge", new Vector3(e.R, e.G, e.B)); m.SetShaderParameter("energy", power); m.SetShaderParameter("solid", solid); m.SetShaderParameter("flesh", solid >= .9f ? .92f : solid >= .85f ? .30f : 0); m.SetShaderParameter("seed", seed); return all[key] = m;
        }
        public void Wear(Node n) { foreach (var m in Parts(n)) { if (m.Mesh is null) continue; if (m.MaterialOverride is { } o) m.MaterialOverride = For(o); else for (int i = 0; i < m.Mesh.GetSurfaceCount(); i++) m.SetSurfaceOverrideMaterial(i, For(m.GetActiveMaterial(i))); m.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; m.ExtraCullMargin = 6; } }
        public void Set(float t) { foreach (var m in all.Values) m.SetShaderParameter("progress", t); }
    }
    sealed record Shape(Node3D Model, Basis Turn, Vector3 Grip, float Long, float Wide); static readonly Dictionary<string, Shape?> shapes = [];
    public static void ReleaseRelics()
    {
        foreach (var shape in shapes.Values) shape?.Model.Free();
        shapes.Clear();
    }
    /// <summary>Reads a weapon once: which way it is long, where its hand is and which side it shows.</summary>
    static Shape? Read(string item)
    {
        if (shapes.TryGetValue(item, out var s)) return s; if (Cast.Held("item-" + item) is not { } n) return shapes[item] = null; Aabb? all = null; void Walk(Node3D x, Transform3D to) { if (x is MeshInstance3D { Mesh: not null } m) { var b = to * m.GetAabb(); all = all is { } a ? a.Merge(b) : b; } foreach (var c in x.GetChildren()) if (c is Node3D d) Walk(d, to * d.Transform); }
        Walk(n, n.Transform); if (all is not { } box) { n.Free(); return shapes[item] = null; } int[] by = [.. new[] { 0, 1, 2 }.OrderByDescending(i => box.Size[i])]; Vector3 Axis(int i, bool sided) { var v = Vector3.Zero; v[i] = sided && box.GetCenter()[i] < 0 ? -1 : 1; return v; } bool flat = box.Size[by[1]] > box.Size[by[0]] * .62f; var y = Axis(by[0], true); var z = Axis(by[2], flat); var x_ = y.Cross(z); return shapes[item] = new(n, new Basis(x_, y, z).Inverse(), box.GetCenter(), box.Size[by[0]], box.Size[by[1]]);
    }
    /// <summary>A weapon of the game as a body of light. It stands with its head up on +Y, its hand at the origin for a weapon, its middle there for a shield, whose face looks along +Z.</summary>
    static Node3D? Relic(string item, VfxPalette p, float tall, out Glowing paint, float energy = 1.5f, bool middle = false, float body = .16f)
    {
        paint = new Glowing(p, energy, body, .55f); if (Read(item) is not { } s) return null; var n = (Node3D)s.Model.Duplicate(); paint.Wear(n);
        float k = tall / s.Long; var hold = new Node3D(); var turn = s.Turn.Scaled(Vector3.One * k); n.Transform = new Transform3D(turn, middle ? -(turn * s.Grip) : Vector3.Zero) * n.Transform; hold.AddChild(n); return hold;
    }
    /// <summary>How far a weapon of this length reaches above the hand and below it.</summary>
    static (float Top, float Foot) Ends(string item, float tall) { if (Read(item) is not { } s) return (tall, 0); float k = tall / s.Long, mid = (s.Turn * s.Grip).Y * k; return (mid + tall / 2, mid - tall / 2); }
    static IEnumerable<MeshInstance3D> Parts(Node n) { if (n is MeshInstance3D m) yield return m; foreach (var c in n.GetChildren()) foreach (var x in Parts(c)) yield return x; }
    /// <summary>A weapon falls out of the sky, point or head first, sticks in the ground for a while and goes out. `fall`: how long it takes, `lean` in degrees away from upright.</summary>
    static void Drop(VfxNode n, string item, VfxPalette p, Vector3 at, float tall, float from, float delay, float fall, float stays, float lean = 8, float turn = 0, float deep = .12f, float energy = 1.7f, float side = 0)
    {
        if (Relic(item, p, tall, out var paint, energy) is not { } w) return; float all = fall + stays, top = Ends(item, tall).Top; var basis = new Basis(Vector3.Up, Mathf.DegToRad(turn)) * new Basis(Vector3.Back, Mathf.DegToRad(side)) * new Basis(Vector3.Right, Mathf.Pi + Mathf.DegToRad(lean)); var back = basis * Vector3.Down; w.Basis = basis; w.Position = at + Vector3.Up * from;
        n.Add(w, delay, all, null, (x, t) => { float now = t * all, k = Math.Min(1, now / fall), since = Math.Max(0, now - fall); x.Node.Position = at + back * (top - tall * deep + from * (1 - k * k)); float shiver = MathF.Exp(-since * 13) * MathF.Sin(since * 75) * (since > 0 ? .055f : 0); x.Node.Basis = new Basis(Vector3.Forward, shiver) * basis; paint.Set(since <= 0 ? .1f + .1f * k : Mathf.Lerp(.2f, 1, MathF.Pow(since / stays, 1.7f))); });
        // The streak it draws through the air.
        var tail = Post(n, p, tall * .16f, from + tall, delay, fall + .16f, 1.4f); tail.Node.Position += at; VfxBuild.Glow(n, p, at + Vector3.Up * tall * .5f, tall * .55f, delay + fall * .5f, .30f, .8f);
    }

    // ───────────── ghosts ─────────────
    /// <summary>A creature of the game as a ghost of light. Faces the way the effect looks.</summary>
    static Rig? Ghost(VfxNode n, int display, VfxPalette p, string[] clips, float tall, float delay, float time, Action<Node3D, float>? move = null, float energy = 1.1f, bool mount = false, float speed = 1, bool strike = false, float solid = .42f)
    {
        if ((mount ? Cast.Mount(display) : Cast.Creature(display, [])) is not { } a) return null; var paint = new Glowing(p, energy, .15f, solid); var r = new Rig(a) { Yaw = Mathf.Pi }; var hold = new Node3D(); hold.AddChild(r); paint.Wear(r);
        n.Add(hold, delay, time, null, (x, t) => { paint.Set(solid >= .85f ? Whole(t * time, time) : t); move?.Invoke(x.Node, t); }); r.Scale = Vector3.One * tall / Math.Max(.5f, r.Tall); if (strike) { r.Go("Stand"); r.Strike(clips, time * .35f, time * .9f); } else if (r.First(clips) is { } c) r.Go(c, speed); return r;
    }
    /// <summary>A beast of flesh is there at once and stays whole until its very last moment.</summary>
    static float Whole(float s, float all) => s < .10f ? .07f * s / .10f : all - s < .26f ? .70f + .30f * (1 - Math.Max(0, all - s) / .26f) : .3f;
    static void Feathers(VfxNode n, VfxPalette p, float r, int count, float high, float life = 2.2f, float size = .42f, float delay = 0, float fall = 1.1f) => Puffs(n, p, Vector3.Up * high, new Puff { Amount = count, Lifetime = life, Explosiveness = .75f, Ring = true, EmitRadius = r, RingInner = r * .1f, BoxHeight = high * .6f, Direction = Vector3.Up, Spread = 80, VelocityMin = .4f, VelocityMax = 2.4f, Gravity = fall, Damping = 1.6f, Turbulence = 1.2f, Size = size, SizeEnd = size * .7f, Shape = 7, Energy = 1.25f, Hot = .6f }, delay);
    /// <summary>A chain from one place to another. It shoots out link by link, holds, and is drawn in again.</summary>
    static void Chain(VfxNode n, VfxPalette p, Func<Vector3> a, Func<Vector3> b, float delay, float time, float thick = .17f, float sag = .5f, float energy = 1.5f, float outward = .22f)
    {
        var paint = VfxBuild.SpiritMaterial(p.Cool.Lerp(p.Mid, .5f), p.Mid.Lerp(p.Hot, .3f), energy); const int most = 46; var mesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = VfxBuild.Link, InstanceCount = most, VisibleInstanceCount = 0 }; var body = new MultiMeshInstance3D { Multimesh = mesh, MaterialOverride = paint, TopLevel = true, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new(-Vector3.One * 500, Vector3.One * 1000), PhysicsInterpolationMode = Godot.Node.PhysicsInterpolationModeEnum.Off };
        n.Add(body, delay, time, null, (x, t) => { var from = a(); var to = b(); float far = from.DistanceTo(to), step = thick * 1.45f; int all = Math.Min(most, (int)(far / step) + 1); step = far / Math.Max(1, all); float shot = Math.Min(1, t / outward); int shown = Math.Max(1, (int)(all * shot)); mesh.VisibleInstanceCount = shown; body.GlobalTransform = Transform3D.Identity; float wild = (1 - t) * .22f; Vector3 At(float k) => from.Lerp(to, k) + Vector3.Down * MathF.Sin(k * Mathf.Pi) * sag * (1 - t) + new Vector3(MathF.Sin(k * 17 + t * 40), MathF.Cos(k * 13 + t * 34), MathF.Sin(k * 11 + t * 46)) * wild * MathF.Sin(k * Mathf.Pi); for (int i = 0; i < shown; i++) { float k = (i + .5f) / all; var at = At(k); var way = (At(Math.Min(1, k + .02f)) - At(Math.Max(0, k - .02f))).Normalized(); if (way.LengthSquared() < .5f) way = Vector3.Forward; var side = Math.Abs(way.Y) > .95f ? Vector3.Right : way.Cross(Vector3.Up).Normalized(); if (i % 2 == 1) side = side.Rotated(way, Mathf.Pi / 2); var nrm = way.Cross(side); mesh.SetInstanceTransform(i, new Transform3D(new Basis(way * thick * 1.05f, side * thick * .8f, nrm * thick * .62f), at)); } paint.SetShaderParameter("progress", t < .75f ? .4f : .4f + (t - .75f) * 2.4f); });
    }
    /// <summary>Small weapons that circle over somebody's head for as long as they are dazed.</summary>
    static void Circling(VfxNode n, string item, VfxPalette p, int many, float r, float high, float tall, float delay, float time, float turns, Func<Vector3>? on = null, bool upright = false, bool shield = false)
    {
        for (int i = 0; i < many; i++) { if (Relic(item, p, tall, out var paint, 1.5f, shield) is not { } w) return; float a = i * Mathf.Tau / many; n.Add(w, delay, time, null, (x, t) => { float k = a + t * Mathf.Tau * turns, far = r * Math.Min(1, t * 9); var c = on is null ? Vector3.Zero : n.ToLocal(on()); x.Node.Position = c + new Vector3(MathF.Sin(k) * far, high + .07f * MathF.Sin(k * 3 + a), MathF.Cos(k) * far); x.Node.Basis = new Basis(Vector3.Up, k) * (upright || shield ? Basis.Identity : new Basis(Vector3.Forward, t * 26 + a)); paint.Set(Math.Clamp(Math.Min(t * 6, .5f) + Math.Max(0, t - .86f) * 3.5f, .02f, 1)); }); }
    }
    /// <summary>Has everything ready that a class brings, so that nothing is read from the disk in the middle of a fight.</summary>
    public static void Prepare(string cls) { foreach (int d in cls switch { "Paladin" => new[] { 5233 }, "Shaman" => [9562, 21026], "Priest" => [5233, 16880], "Hunter" => [9492, 20007], "Warlock" => [2346], "Druid" => [2281, 892], _ => [] }) Cast.Soon(d); foreach (var item in cls switch { "Paladin" => new[] { Maul, Ashes, Lance, Aegis }, "Shaman" => [Maul2], "Priest" => [Scythe, Lance], _ => [] }) Read(item); }
    const string Maul = "18867", Maul2 = "17193", Ashes = "19364", Lance = "18869", Aegis = "18825", Scythe = "21401";
    /// <summary>For looking at the pieces one by one: `--try=relics`.</summary>
    public static string Show_(string what, Vector3 at, float yaw)
    {
        var n = Node(at, yaw); var w = what.Split(':'); switch (w[0])
        {
            case "item": { if (Relic(w[1], Justice, 3, out var m) is not { } r) return what + " none"; n.Add(r, 0, 9, null, (_, _) => m.Set(.4f)); break; }
            case "ghost": { var r = Ghost(n, int.Parse(w[1]), Justice, ["Fly", "Run", "Stand"], 2.4f, 0, 9, mount: w.Length > 2); if (r is not null) GD.Print($"[relics] {w[1]} moves: {string.Join(" ", new[] { "Fly", "FlyDown", "Run", "Howl", "EmoteRoar", "BattleRoar", "Attack1H", "AttackUnarmed", "SpellCastOmni", "Death", "Stand", "EmoteBeg", "ReadySpellOmni" }.Where(r.Has))}"); if (r is null) return what + " none"; break; }
            case "sign": Sign(n, int.Parse(w[1]), int.Parse(w[1]) switch { 1 => Dawn, 2 => Wraith, 5 => Ice_, 4 => Gore, _ => Light }, Vector3.Up * 1.8f, 1.7f, 0, 3); break;
            case "lay": Lay(n, int.Parse(w[1]), int.Parse(w[1]) switch { 1 => Petal, 2 => Water_, 3 => Wraith, 4 => Stone_, 5 => Wraith, _ => Gold }, 2.6f, 0, 4); break;
        }
        return what;
    }
}
