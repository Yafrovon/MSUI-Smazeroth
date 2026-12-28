using System.Text.Json;
using Godot;
namespace Legends;

/// <summary>The real spell effects of the 2.4.3 client, as tools/effects.py wrote them down. Times are milliseconds, lengths yards; x is ahead, y up.</summary>
public static class Wow
{
    /// <summary>One value that moves over time. With `Round` it goes round and round on a clock of its own.</summary>
    public sealed class Track
    {
        readonly float[] at, values; readonly int size; readonly bool step; readonly float round;
        public Track(JsonElement e) { at = Floats(e.GetProperty("t")); values = Floats(e.GetProperty("v")); size = values.Length/at.Length; step = e.TryGetProperty("step", out _); round = e.TryGetProperty("round", out var r) ? r.GetSingle() : -1; }
        (int A, int B, float K) Find(double own, double world)
        {
            if (at.Length == 1) return (0, 0, 0); float t = round >= 0 ? round > 0 ? (float)(world%round) : 0 : (float)own; int i = Array.BinarySearch(at, t); if (i >= 0) return (i, i, 0); i = ~i; if (i == 0) return (0, 0, 0); if (i >= at.Length) return (at.Length-1, at.Length-1, 0); return (i-1, step ? i-1 : i, step ? 0 : (t-at[i-1])/Math.Max(.001f, at[i]-at[i-1]));
        }
        public float One(double own, double world) { var (a, b, k) = Find(own, world); return Mathf.Lerp(values[a*size], values[b*size], k); }
        public Vector3 Three(double own, double world) { var (a, b, k) = Find(own, world); Vector3 V(int i) => new(values[i*size], values[i*size+1], values[i*size+2]); return V(a).Lerp(V(b), k); }
        public Quaternion Turn(double own, double world) { var (a, b, k) = Find(own, world); Quaternion Q(int i) { var q = new Quaternion(values[i*size], values[i*size+1], values[i*size+2], values[i*size+3]); return q.LengthSquared() < .0001f ? Quaternion.Identity : q.Normalized(); } return a == b ? Q(a) : Q(a).Slerp(Q(b), k); }
        public float Most => values.Max(); public bool Still => at.Length == 1;
    }
    public sealed record Bone(int Up, Vector3 At, int Face, Track? Move, Track? Turn, Track? Size);
    public sealed record Skin(int Blend, int Flags, string Tex, int Wrap, float[] P, float[] Uv, int[]? B, float[]? W, int[] I, int Bone, Track? Rgb, Track? Alpha, Track? Weight, Track? Slide, Track? Spin, Track? Stretch);
    public sealed record Emitter(int Flags, Vector3 At, int Bone, string Tex, int Blend, int Kind, int Ends, int Rows, int Cols, float Mid, Color[] Tone, float[] Size, int[] Cells, float Tail, float[] Twinkle, float Drag, float Spin, string Shape, Dictionary<string, Track> Moves)
    {
        public float Of(string key, double own, double world, float usual = 0) => Moves.TryGetValue(key, out var t) ? t.One(own, world) : usual; public float Most(string key) => Moves.TryGetValue(key, out var t) ? t.Most : 0;
    }
    public sealed record Trail(int Bone, Vector3 At, string Tex, int Blend, float Rate, float Life, float Gravity, int Rows, int Cols, Track? Rgb, Track? Alpha, Track? Above, Track? Below, Track? Cell, Track? On);
    public sealed record Shape(string Name, float Long, Bone[] Bones, Skin[] Skins, Emitter[] Emitters, Trail[] Trails)
    {
        /// <summary>What it goes on with after its opening, until it is told to end, and how it ends. Flight is how it moves as a missile.</summary>
        public Shape? Hold => Get(Name+"#158"); public Shape? Decay => Get(Name+"#159"); public Shape? Flight => Get(Name+"#144");
    }
    /// <summary>Where a part of a spell belongs, for example `left` for the left hand, and which effect it is.</summary>
    public sealed record Part(string Place, string Effect);
    public sealed record Spell(Part[] Pre, Part[] Cast, Part[] Hit, Part[] State, Part[] Channel, Part[] Area, string Missile);

    static float[] Floats(JsonElement e) { var r = new float[e.GetArrayLength()]; int i = 0; foreach (var x in e.EnumerateArray()) r[i++] = x.GetSingle(); return r; }
    static int[] Ints(JsonElement e) { var r = new int[e.GetArrayLength()]; int i = 0; foreach (var x in e.EnumerateArray()) r[i++] = x.GetInt32(); return r; }
    static JsonElement root; static readonly Dictionary<string, Shape?> shapes = []; static readonly Dictionary<string, Spell> spells = []; static string[][] grow = []; /// <summary>Effects that together have every kind of surface.</summary>
    public static string[] Warm { get; private set; } = []; static Task? reading;
    public static Task Prepare() => reading ??= Task.Run(() =>
    {
        string file = Main.Work+"game/effects.json"; if (!File.Exists(file)) return; root = JsonDocument.Parse(File.ReadAllBytes(file)).RootElement; grow = [.. root.GetProperty("grow").EnumerateArray().Select(g => g.EnumerateArray().Select(x => x.GetString()!).ToArray())];
        Warm = [.. root.GetProperty("warm").EnumerateArray().Select(x => x.GetString()!)]; foreach (var s in root.GetProperty("spells").EnumerateObject()) { Part[] Of(string k) => s.Value.TryGetProperty(k, out var v) ? [.. v.EnumerateArray().Select(p => new Part(p[0].GetString()!, p[1].GetString()!))] : []; spells[s.Name] = new(Of("pre"), Of("cast"), Of("hit"), Of("state"), Of("channel"), Of("area"), s.Value.TryGetProperty("missile", out var m) ? m.GetString()! : ""); }
    });
    public static Spell? Look(string spell) { Prepare().GetAwaiter().GetResult(); return spells.GetValueOrDefault(spell); }
    /// <summary>The sibling of an effect that fits a strength from 0 to 1. Never a weaker one than the spell has.</summary>
    public static string Stronger(string effect, float power) { var line = grow.FirstOrDefault(g => g.Contains(effect)); if (line is null) return effect; int own = Array.IndexOf(line, effect); return line[Math.Clamp(own+(int)Math.Round((line.Length-1-own)*power), own, line.Length-1)]; }
    public static Shape? Get(string name) { Prepare().GetAwaiter().GetResult(); lock (shapes) return Read(name); }
    /// <summary>Reads effects and their pictures ahead of time, in the background. Otherwise the first use of each one stalls the game.</summary>
    public static Task Ready(IEnumerable<string> names)
    {
        var all = names.Distinct().ToArray(); return Task.Run(() =>
        {
            foreach (string n in all) foreach (string kind in new[] { "", "#144", "#158", "#159" }) if (Get(n+kind) is { } s) foreach (string t in s.Skins.Select(x => x.Tex).Concat(s.Emitters.Select(x => x.Tex)).Concat(s.Trails.Select(x => x.Tex)).Concat(s.Emitters.Where(x => x.Shape.Length > 0).SelectMany(x => Get(x.Shape)?.Skins ?? []).Select(x => x.Tex)).Distinct()) if (!drafts.ContainsKey(t) && !known.ContainsKey(t)) drafts[t] = Load(t);
        });
    }
    /// <summary>Everything a spell can show at a strength from 0 to 1.</summary>
    public static IEnumerable<string> Parts(string spell, float power) { if (Look(spell) is not { } w) yield break; foreach (var p in w.Pre.Concat(w.Cast).Concat(w.Hit).Concat(w.State).Concat(w.Channel).Concat(w.Area)) yield return Stronger(p.Effect, power); if (w.Missile.Length > 0) yield return Stronger(w.Missile, power); }
    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Image> drafts = []; static readonly System.Collections.Concurrent.ConcurrentDictionary<string, bool> known = [];
    static Image Load(string key) { string file = $"{Main.Work}game/effects/{key}.png"; var i = key.Length > 0 && File.Exists(file) ? Image.LoadFromFile(file) : null; if (i is null) { i = Image.CreateEmpty(4, 4, false, Image.Format.Rgba8); i.Fill(Colors.White); } i.GenerateMipmaps(); return i; }
    static Shape? Read(string name)
    {
        if (shapes.TryGetValue(name, out var known)) return known; if (root.ValueKind != JsonValueKind.Object || !root.GetProperty("models").TryGetProperty(name, out var e)) return shapes[name] = null;
        static Track? T(JsonElement x, string k) => x.TryGetProperty(k, out var v) ? new(v) : null; static Vector3 V(JsonElement x) { var f = Floats(x); return new(f[0], f[1], f[2]); } static int N(JsonElement x, string k, int usual = 0) => x.TryGetProperty(k, out var v) ? v.GetInt32() : usual; static float F(JsonElement x, string k) => x.TryGetProperty(k, out var v) ? v.GetSingle() : 0; static float[] Fs(JsonElement x, string k) => x.TryGetProperty(k, out var v) ? Floats(v) : []; static string S(JsonElement x, string k) => x.TryGetProperty(k, out var v) ? v.GetString()! : "";
        string[] moves = ["speed", "vary", "vertical", "horizontal", "gravity", "life", "rate", "length", "width", "source", "on"];
        return shapes[name] = new(name, F(e, "long"), [.. e.GetProperty("bones").EnumerateArray().Select(b => new Bone(N(b, "up"), V(b.GetProperty("at")), N(b, "face"), T(b, "t"), T(b, "r"), T(b, "s")))],
            [.. e.GetProperty("meshes").EnumerateArray().Select(m => new Skin(N(m, "blend"), N(m, "flags"), S(m, "tex"), N(m, "wrap", 3), Fs(m, "p"), Fs(m, "uv"), m.TryGetProperty("b", out var b) ? Ints(b) : null, m.TryGetProperty("w", out var w) ? [.. Floats(w).Select(x => x/255)] : null, m.TryGetProperty("i", out var i) ? Ints(i) : [], N(m, "bone", -1), T(m, "rgb"), T(m, "alpha"), T(m, "weight"), T(m, "ut"), T(m, "ur"), T(m, "us")))],
            [.. e.GetProperty("emitters").EnumerateArray().Select(p => new Emitter(N(p, "flags"), V(p.GetProperty("at")), N(p, "bone"), S(p, "tex"), N(p, "blend"), N(p, "kind"), N(p, "ends"), N(p, "rows", 1), N(p, "cols", 1), F(p, "mid"), [.. p.GetProperty("rgba").EnumerateArray().Select(c => { var f = Floats(c); return new Color(f[0], f[1], f[2], f[3]); })], Fs(p, "size"), Ints(p.GetProperty("cells")), F(p, "tail"), Fs(p, "twinkle"), F(p, "drag"), F(p, "spin"), S(p, "shape"), moves.Where(k => p.TryGetProperty(k, out _)).ToDictionary(k => k, k => new Track(p.GetProperty(k)))))],
            [.. e.GetProperty("trails").EnumerateArray().Select(t => new Trail(N(t, "bone"), V(t.GetProperty("at")), S(t, "tex"), N(t, "blend"), F(t, "rate"), F(t, "life"), F(t, "gravity"), N(t, "rows", 1), N(t, "cols", 1), T(t, "rgb"), T(t, "alpha"), T(t, "above"), T(t, "below"), T(t, "cell"), T(t, "on")))]);
    }
    static readonly Dictionary<string, Texture2D> pictures = [];
    public static Texture2D Picture(string key)
    {
        if (pictures.TryGetValue(key, out var t)) return t; known[key] = true; if (!drafts.TryRemove(key, out var i)) i = Load(key); t = pictures[key] = ImageTexture.CreateFromImage(i); i.Dispose(); return t;
    }
    static readonly Dictionary<Skin, ArrayMesh> meshes = [];
    public static ArrayMesh Mesh(Skin s)
    {
        if (meshes.TryGetValue(s, out var m)) return m; int n = s.P.Length/3; var a = new Godot.Collections.Array(); a.Resize((int)Godot.Mesh.ArrayType.Max); a[(int)Godot.Mesh.ArrayType.Vertex] = Enumerable.Range(0, n).Select(i => new Vector3(s.P[i*3], s.P[i*3+1], s.P[i*3+2])).ToArray(); a[(int)Godot.Mesh.ArrayType.TexUV] = Enumerable.Range(0, n).Select(i => new Vector2(s.Uv[i*2], s.Uv[i*2+1])).ToArray(); if (s.B is not null) { a[(int)Godot.Mesh.ArrayType.Bones] = s.B; a[(int)Godot.Mesh.ArrayType.Weights] = s.W!; } a[(int)Godot.Mesh.ArrayType.Index] = s.I;
        m = new(); m.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, a); return meshes[s] = m;
    }
    static readonly Dictionary<(string, int, bool, bool), Shader> shaders = [];
    /// <summary>A material that mixes the way the client does: 0 solid, 1 with holes, 2 see-through, 3 and 4 added light, 5 and 6 darkening.</summary>
    public static ShaderMaterial Paint(int blend, string tex, bool particle, bool oneSide = false, int wrap = 0)
    {
        var kind = (particle ? "p" : "m", blend, oneSide, wrap == 0); if (!shaders.TryGetValue(kind, out var s))
        {
            bool soft = Arpg.Client.Vfx.VfxQuality.LinearColors; string code = GD.Load<Shader>("res://shaders/wow_effect.gdshader").Code.Replace("render_mode blend_mix", $"render_mode {(blend is 3 or 4 ? "blend_add" : blend is 5 or 6 ? "blend_mul" : "blend_mix")}{(oneSide ? ", cull_back" : ", cull_disabled")}{(blend < 2 ? ", depth_draw_opaque" : ", depth_draw_never")}").Replace("repeat_enable", wrap == 0 ? "repeat_disable" : "repeat_enable").Replace("#define BLEND 4", $"#define BLEND {blend}").Replace("#define PARTICLE 0", $"#define PARTICLE {(particle ? 1 : 0)}").Replace("#define SOFT 0", $"#define SOFT {(soft && blend is >= 2 and <= 4 ? 1 : 0)}"); shaders[kind] = s = new Shader { Code = code };
        }
        var m = new ShaderMaterial { Shader = s }; m.SetShaderParameter("picture", Picture(tex)); return m;
    }
}

/// <summary>
/// Plays one effect of the client: moves its bones, meshes and textures, and runs its emitters and trails by the client's own rules.
/// It ends by itself after its opening or after `Most` milliseconds, or with `hold` once it is told to. Strength is ours: more particles, more light, larger.
/// </summary>
public partial class WowFx : Node3D
{
    readonly Wow.Shape first; Wow.Shape now; readonly bool hold; bool ending; double own, world; public Vector3 Dye = -Vector3.One; public float More = 1, Energy = 1, Pace = 1, Most = float.MaxValue; /// <summary>What it stays with, for example a hand.</summary>
    public Func<Transform3D>? Follow; readonly Transform3D[] bones; readonly Rid skeleton; readonly (MeshInstance3D Node, ShaderMaterial Paint)[] skins; readonly Jet[] jets; readonly Tail[] tails; Transform3D before; bool started; static int alive; public static int Alive => alive; public static int Drawn { get; private set; } static ulong frame;
    public WowFx(Wow.Shape shape, bool hold = false)
    {
        first = now = shape; this.hold = hold; bones = new Transform3D[Math.Max(1, shape.Bones.Length)]; Array.Fill(bones, Transform3D.Identity); if (shape.Skins.Any(s => s.B is not null)) { skeleton = RenderingServer.SkeletonCreate(); RenderingServer.SkeletonAllocateData(skeleton, bones.Length); }
        skins = [.. shape.Skins.Select(s => { var paint = Wow.Paint(s.Blend, s.Tex, false, (s.Flags & 4) == 0 && s.Blend < 2, s.Wrap); paint.RenderPriority = 2; paint.SetShaderParameter("wrap", new Vector2(s.Wrap & 1, s.Wrap >> 1)); var n = new MeshInstance3D { Mesh = Wow.Mesh(s), MaterialOverride = paint, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new(-Vector3.One*20, Vector3.One*40) }; AddChild(n); return (n, paint); })]; jets = [.. shape.Emitters.Select((e, i) => new Jet(this, i))]; tails = [.. shape.Trails.Select((t, i) => new Tail(this, i))];
    }
    public override void _Ready() { alive++; for (int i = 0; i < skins.Length; i++) if (first.Skins[i].B is not null) RenderingServer.InstanceAttachSkeleton(skins[i].Node.GetInstance(), skeleton); }
    public override void _ExitTree() { alive--; if (skeleton.IsValid) RenderingServer.FreeRid(skeleton); }
    /// <summary>Nothing new comes; what is there plays out.</summary>
    public void End() { if (ending) return; ending = true; if (now.Decay is null && first.Decay is { } d) { now = d; own = 0; } }
    /// <summary>Whether it still makes anything new.</summary>
    bool Alight => !ending ? (hold || own < now.Long) && world < Most : now.Name.EndsWith("#159") && own < now.Long; float fade = 1;
    public override void _Process(double delta)
    {
        if (Engine.GetProcessFrames() != frame) { frame = Engine.GetProcessFrames(); Drawn = 0; } float dt = Math.Min(.1f, (float)delta*Pace); if (Follow is not null) { var to = Follow(); GlobalTransform = new(to.Basis.Orthonormalized().Scaled(Vector3.One*Scale.X), to.Origin); } if (!started) { before = GlobalTransform; started = true; }
        // Short steps, so that a burst of a few hundredths of a second is as large at 30 frames a second as at 144.
        int steps = Math.Max(1, (int)MathF.Ceiling(dt/.0085f)); for (int i = 1; i <= steps; i++) { own += dt/steps*1000; world += dt/steps*1000; if (hold && !ending && own >= now.Long) { if (now == first && first.Hold is { } h) now = h; own = now.Long > 0 ? own%now.Long : 0; } if (i == steps) Pose(); if (jets.Length > 0 && Alight) { var here = before.InterpolateWith(GlobalTransform, i/(float)steps); foreach (var j in jets) j.Make(dt/steps, here); } }
        before = GlobalTransform; if (!Alight) fade = Math.Max(0, fade-dt*(ending ? 5 : 3.2f)); bool busy = false; var eye = GetViewport().GetCamera3D(); if (eye is null) return; Paint(); foreach (var j in jets) busy |= j.Draw(dt, eye); foreach (var t in tails) busy |= t.Draw(dt); if (!Alight && fade <= 0 && !busy) QueueFree();
    }
    void Pose()
    {
        var eye = GetViewport().GetCamera3D(); Basis face = Basis.Identity; if (eye is not null) { var b = eye.GlobalBasis.Orthonormalized(); face = GlobalBasis.Orthonormalized().Inverse()*new Basis(b.Z, b.Y, -b.X); }
        for (int i = 0; i < first.Bones.Length; i++)
        {
            var b = now.Bones[i]; var up = b.Up >= 0 && b.Up < i ? bones[b.Up] : Transform3D.Identity; var turn = b.Turn is { } t ? new Basis(t.Turn(own, world)) : Basis.Identity; var size = b.Size?.Three(own, world) ?? Vector3.One; var at = b.At+(b.Move?.Three(own, world) ?? Vector3.Zero);
            var m = up*new Transform3D(turn*Basis.FromScale(size), at); if (b.Face == 1) m.Basis = face*turn*Basis.FromScale(up.Basis.Scale*size); else if (b.Face == 2) { var y = m.Basis.Y.Normalized(); var x = (face.X-y*face.X.Dot(y)).Normalized(); m.Basis = new Basis(x, y, x.Cross(y))*Basis.FromScale(m.Basis.Scale); }
            bones[i] = m*new Transform3D(Basis.Identity, -b.At); if (skeleton.IsValid) RenderingServer.SkeletonBoneSetTransform(skeleton, i, bones[i]);
        }
    }
    void Paint()
    {
        for (int i = 0; i < skins.Length; i++)
        {
            var s = now.Skins[i]; var (node, paint) = skins[i]; float a = (s.Alpha?.One(own, world) ?? 1)*(s.Weight?.One(own, world) ?? 1)*fade; node.Visible = a > .003f; if (!node.Visible) continue; var c = s.Rgb?.Three(own, world) ?? Vector3.One; paint.SetShaderParameter("tone", new Vector4(c.X, c.Y, c.Z, a)); paint.SetShaderParameter("energy", s.Blend < 2 ? 1 : Energy); paint.SetShaderParameter("dye", Dye); if (s.Bone >= 0 && s.Bone < bones.Length) node.Transform = bones[s.Bone];
            var slide = s.Slide?.Three(own, world) ?? Vector3.Zero; var stretch = s.Stretch?.Three(own, world) ?? Vector3.One; paint.SetShaderParameter("slide", new Vector4(slide.X, slide.Y, stretch.X, stretch.Y)); if (s.Spin is { } r) { var q = r.Turn(own, world); paint.SetShaderParameter("spin", 2*MathF.Atan2(q.Z, q.W)); }
        }
    }
    static readonly QuadMesh card = new() { Size = Vector2.One*2 };

    /// <summary>One emitter. Particles stay behind in the world, or with the flag 16 move along with it.</summary>
    sealed class Jet
    {
        struct Bit { public Vector3 At, Way; public float Age, Life, Luck; }
        readonly WowFx fx; readonly int nr; readonly List<Bit> bits = []; readonly MultiMesh many; readonly ShaderMaterial paint; readonly int most; readonly float[] buffer; float due; readonly bool stays, flat, pinned; readonly Wow.Skin[]? body; Wow.Emitter E => fx.now.Emitters[nr];
        public Jet(WowFx fx, int nr)
        {
            this.fx = fx; this.nr = nr; var e = fx.first.Emitters[nr]; stays = (e.Flags & 0x10) != 0; flat = (e.Flags & 0x1000) != 0; pinned = (e.Flags & 0x400) != 0; body = e.Shape.Length > 0 ? Wow.Get(e.Shape)?.Skins : null; if (body is { Length: 0 }) body = null;
            float rate = new[] { fx.first, fx.first.Hold, fx.first.Decay }.Max(s => s?.Emitters[nr].Most("rate") ?? 0), life = Math.Max(.05f, e.Most("life")); most = Math.Clamp((int)(rate*life*3.2f)+12, 8, Arpg.Client.Vfx.VfxQuality.High ? 900 : 260); int each = e.Ends == 2 ? 2 : 1; paint = body is null ? Wow.Paint(e.Blend, e.Tex, true) : Wow.Paint(body[0].Blend, body[0].Tex, true); paint.RenderPriority = 3; paint.SetShaderParameter("grid", new Vector2(e.Cols, e.Rows));
            many = new() { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = body is null ? card : Wow.Mesh(body[0]), InstanceCount = most*each, VisibleInstanceCount = 0 }; buffer = new float[most*each*20]; fx.AddChild(new MultiMeshInstance3D { Multimesh = many, MaterialOverride = paint, TopLevel = true, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new(-Vector3.One*4000, Vector3.One*8000) });
        }
        Transform3D Root(Transform3D here, Wow.Emitter e) => here*(e.Bone < fx.bones.Length ? fx.bones[e.Bone] : Transform3D.Identity)*new Transform3D(Basis.Identity, e.At);
        static float Any() => GD.Randf()*2-1;
        public void Make(float dt, Transform3D here)
        {
            var e = E; double t = fx.own, w = fx.world; if (e.Of("on", t, w, 1) < .5f) return; due += e.Of("rate", t, w)*fx.More*dt; if (due < 1) return; var root = Root(here, e); float speed = e.Of("speed", t, w), vary = e.Of("vary", t, w), polar = e.Of("vertical", t, w), around = e.Of("horizontal", t, w), length = e.Of("length", t, w), width = e.Of("width", t, w), source = e.Of("source", t, w), life = Math.Max(.03f, e.Of("life", t, w));
            for (; due >= 1; due--)
            {
                if (bits.Count >= most) continue; Vector3 at, way; float p = polar*Any(), q = around*Any(); // the client's axes: z is up, y to the left
                if (e.Kind == 2) { float r = length+(width-length)*GD.Randf(); var d = new Vector3(Mathf.Cos(p)*Mathf.Cos(q), Mathf.Cos(p)*Mathf.Sin(q), Mathf.Sin(p)); at = d*r; way = source > .001f ? (at-new Vector3(0, 0, source)).Normalized() : (e.Flags & 0x100) != 0 ? new(0, 0, 1) : d; }
                else { at = new(length*.5f*Any(), width*.5f*Any(), 0); way = source > .001f ? (at-new Vector3(0, 0, source)).Normalized() : new(Mathf.Cos(q)*Mathf.Sin(p), Mathf.Sin(q)*Mathf.Sin(p), Mathf.Cos(p)); }
                way *= speed*(1+vary*Any()); at = new(at.X, at.Z, -at.Y); way = new(way.X, way.Z, -way.Y); if (!stays) { at = root*at; way = root.Basis*way; } bits.Add(new() { At = at, Way = way, Life = life, Luck = GD.Randf() });
            }
        }
        public bool Draw(float dt, Camera3D eye)
        {
            var e = E; var here = Root(fx.GlobalTransform, e); float big = here.Basis.Scale.X, fall = e.Of("gravity", fx.own, fx.world)*(stays ? 1 : big); var side = eye.GlobalBasis.X.Normalized(); var up = eye.GlobalBasis.Y.Normalized(); var back = eye.GlobalBasis.Z.Normalized(); int n = 0;
            for (int i = bits.Count-1; i >= 0; i--) { var b = bits[i]; b.Age += dt; if (b.Age >= b.Life) { bits[i] = bits[^1]; bits.RemoveAt(bits.Count-1); continue; } b.Way.Y -= fall*dt; if (e.Drag != 0) b.Way *= MathF.Exp(-e.Drag*dt); b.At += b.Way*dt; bits[i] = b; }
            if (e.Blend == 2 && bits.Count > 1) { var from = eye.GlobalPosition; bits.Sort((a, b) => (stays ? here*b.At : b.At).DistanceSquaredTo(from).CompareTo((stays ? here*a.At : a.At).DistanceSquaredTo(from))); }
            foreach (var b in bits)
            {
                float k = b.Age/b.Life, mid = Math.Clamp(e.Mid, .001f, .999f); bool early = k < mid; float s = early ? k/mid : (k-mid)/(1-mid); int g = early ? 0 : 1; var c = e.Tone[g].Lerp(e.Tone[g+1], s); float size = Mathf.Lerp(e.Size[g], e.Size[g+1], s)*big;
                if (e.Twinkle is [var quick, var share, var least, var peak] && (share < 1 || least != peak)) { float r = Hash(b.Luck*977+(int)(b.Age*quick)); if (share < r) continue; size *= Mathf.Lerp(least, peak, r); }
                int o = early ? 0 : 3, a = e.Cells[o], z = e.Cells[o+1], times = Math.Max(1, e.Cells[o+2]); float cell = z > a ? a+(int)(s*times%1*(z-a+1)) : a; var at = stays ? here*b.At : b.At; var way = stays ? here.Basis*b.Way : b.Way;
                if (body is not null) { var q = new Basis(Vector3.Up, b.Luck*Mathf.Tau+e.Spin*b.Age); Put(n++, new(q.Scaled(Vector3.One*size), at), c, cell); continue; }
                if (e.Ends != 1) { float q = e.Spin*b.Age+((e.Flags & 0x200) != 0 ? b.Luck*Mathf.Tau : 0); var (sin, cos) = MathF.SinCos(q); var x = flat ? here.Basis.X.Normalized() : side; var y = flat ? -here.Basis.Z.Normalized() : up; Put(n++, new(new Basis((x*cos+y*sin)*size, (y*cos-x*sin)*size, back), at), c, cell); }
                if (e.Ends > 0)
                {
                    var line = way*(pinned ? Math.Min(b.Age, e.Tail) : e.Tail); var seen = line-back*line.Dot(back); float len = seen.Length(); if (len < size*.05f) { if (e.Ends == 1) Put(n++, new(new Basis(side*size, up*size, back), at), c, cell); continue; } // the picture starts at the head
                    Put(n++, new(new Basis(line*-.5f, back.Cross(seen/len)*size, back), at-line*.5f), c, e.Ends == 2 ? cell : Math.Max(cell, e.Cells[early ? 6 : 8]));
                }
            }
            many.VisibleInstanceCount = n; Drawn += n; if (n > 0) { RenderingServer.MultimeshSetBuffer(many.GetRid(), buffer); paint.SetShaderParameter("energy", fx.Energy); paint.SetShaderParameter("dye", fx.Dye); } return bits.Count > 0;
        }
        static float Hash(float x) { x = MathF.Sin(x*12.9898f)*43758.547f; return x-MathF.Floor(x); }
        void Put(int n, Transform3D t, Color c, float cell)
        {
            if ((n+1)*20 > buffer.Length) return; int o = n*20; var b = t.Basis; (buffer[o], buffer[o+1], buffer[o+2], buffer[o+3]) = (b.X.X, b.Y.X, b.Z.X, t.Origin.X); (buffer[o+4], buffer[o+5], buffer[o+6], buffer[o+7]) = (b.X.Y, b.Y.Y, b.Z.Y, t.Origin.Y); (buffer[o+8], buffer[o+9], buffer[o+10], buffer[o+11]) = (b.X.Z, b.Y.Z, b.Z.Z, t.Origin.Z); (buffer[o+12], buffer[o+13], buffer[o+14], buffer[o+15]) = (c.R, c.G, c.B, c.A); buffer[o+16] = cell;
        }
    }

    /// <summary>A band that a bone draws behind it.</summary>
    sealed class Tail
    {
        readonly WowFx fx; readonly int nr; readonly List<(Vector3 At, Vector3 Up, float Above, float Below, Color Tone, float Age)> past = []; readonly ImmediateMesh mesh = new(); readonly ShaderMaterial paint; float idle; Wow.Trail T => fx.now.Trails[nr];
        public Tail(WowFx fx, int nr) { this.fx = fx; this.nr = nr; var t = fx.first.Trails[nr]; paint = Wow.Paint(t.Blend, t.Tex, false); paint.RenderPriority = 1; paint.SetShaderParameter("tone", Vector4.One); fx.AddChild(new MeshInstance3D { Mesh = mesh, MaterialOverride = paint, TopLevel = true, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new(-Vector3.One*4000, Vector3.One*8000) }); }
        public bool Draw(float dt)
        {
            var t = T; double o = fx.own, w = fx.world; float life = Math.Max(.05f, t.Life); for (int i = past.Count-1; i >= 0; i--) { var p = past[i]; p.Age += dt; p.At.Y -= t.Gravity*p.Age*dt; if (p.Age > life) past.RemoveAt(i); else past[i] = p; }
            if (fx.Alight && (t.On?.One(o, w) ?? 1) > .5f)
            {
                var m = fx.GlobalTransform*(t.Bone < fx.bones.Length ? fx.bones[t.Bone] : Transform3D.Identity); var at = m*t.At; var c = t.Rgb?.Three(o, w) ?? Vector3.One; float s = m.Basis.Scale.Y; idle += dt; var next = (at, m.Basis.Y.Normalized(), (t.Above?.One(o, w) ?? .1f)*s, (t.Below?.One(o, w) ?? .1f)*s, new Color(c.X, c.Y, c.Z, t.Alpha?.One(o, w) ?? 1), 0f); if (past.Count > 1 && idle < .012f) past[^1] = next; else { past.Add(next); idle = 0; }
            }
            mesh.ClearSurfaces(); if (past.Count < 2) return past.Count > 0; paint.SetShaderParameter("energy", fx.Energy); paint.SetShaderParameter("dye", fx.Dye); int cell = (int)(t.Cell?.One(o, w) ?? 0); float cw = 1f/t.Cols, ch = 1f/t.Rows, u0 = cell%t.Cols*cw, v0 = cell/t.Cols%t.Rows*ch; mesh.SurfaceBegin(Mesh.PrimitiveType.TriangleStrip);
            foreach (var p in past) { float k = p.Age/life; var c = p.Tone with { A = p.Tone.A*Math.Min(1, (1-k)*4) }; mesh.SurfaceSetColor(c); mesh.SurfaceSetUV(new(u0+k*cw, v0)); mesh.SurfaceAddVertex(p.At+p.Up*p.Above); mesh.SurfaceSetColor(c); mesh.SurfaceSetUV(new(u0+k*cw, v0+ch)); mesh.SurfaceAddVertex(p.At-p.Up*p.Below); } mesh.SurfaceEnd(); return true;
        }
    }
}
