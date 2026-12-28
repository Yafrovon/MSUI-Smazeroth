using Arpg.Client.Vfx;
using Godot;
using Legends.Core;
namespace Legends;

/// <summary>The ring in which one is locked up with a dungeon boss. It rises as the boss wakes. One can step in but not out, and the boss cannot leave it either. It goes down when the last one it was drawn for is dead, or the hero.</summary>
public partial class Arena : Node3D
{
    static Game G => Game.It; static Shader? code; readonly List<FoeBody> bosses = []; public readonly float Radius; readonly VfxPalette tone; readonly ShaderMaterial paint; readonly Strike line; float risen, age, flare, sore, puff, outside; bool down; const float High = 5.2f;
    /// <summary>Whether the hero has come in. Until then nothing they do reaches the boss.</summary>
    public bool In { get; private set; } public bool Up => !down;
    /// <summary>The colour of the flames is never that of the floor the boss uses.</summary>
    static VfxPalette Tone(int kind) => kind switch { 17308 or 17536 or 17537 => Strike.Of(School.Nature, "Acid").Item2, 17381 or 17377 => Strike.Of(School.Shadow, "").Item2, _ => Strike.Of(School.Fire, "").Item2 };
    Arena(FoeBody by, Vector3 at, float radius) { bosses.Add(by); Radius = radius; Position = at; tone = Tone(by.Rules.Kind); PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; paint = new() { Shader = code ??= GD.Load<Shader>("res://shaders/arena.gdshader") }; paint.SetShaderParameter("hot", new Vector3(tone.Hot.R, tone.Hot.G, tone.Hot.B)); paint.SetShaderParameter("mid", new Vector3(tone.Mid.R, tone.Mid.G, tone.Mid.B)); paint.SetShaderParameter("cool", new Vector3(tone.Cool.R, tone.Cool.G, tone.Cool.B)); paint.SetShaderParameter("high", High); line = new(new Patch(Figure.Ring, radius + .55f) { Inner = radius - .25f }, by.Rules.Kind is 17308 or 17536 or 17537 ? School.Nature : by.Rules.Kind is 17381 or 17377 ? School.Shadow : School.Fire, "Acid", 7); }
    /// <summary>A boss wakes: he gets a ring, or joins the one that stands.</summary>
    public static void Raise(FoeBody by, Vector3 home) { if (by.Rules.Breed is not { Boss: true, Small: false, Arena: > 0 } b || !G.Realm.Dungeon) return; if (G.Ring is { down: false } old && IsInstanceValid(old)) { if (!old.bosses.Contains(by)) old.bosses.Add(by); return; } if (G.Floor(home + Vector3.Up * 2, 8) is { } y) home.Y = y; G.World.AddChild(G.Ring = new Arena(by, home, b.Arena)); }
    public bool Holds(FoeBody f) => !down && bosses.Contains(f); float Far(Vector3 p) => new Vector2(p.X - Position.X, p.Z - Position.Z).Length();
    /// <summary>Whether a place lies inside, `margin` yards from the flames. Without a ring every place does.</summary>
    public static bool Fits(Vector3 p, float margin = 1.2f) => G.Ring is not { down: false } a || !a.In || a.Far(p) < a.Radius - margin;
    /// <summary>A wall of flame around a place.</summary>
    public static ArrayMesh Wall(Vector3 at, float radius, float high)
    {
        const int n = 144; var points = new Vector3[n * 2 + 2]; var ways = new Vector2[n * 2 + 2]; var ties = new int[n * 6]; float last = 0; for (int i = 0; i <= n; i++) { float a = i * Mathf.Tau / n; var w = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * radius; if (G.Floor(at + w + Vector3.Up * 2.6f, 6) is { } y) last = Mathf.Lerp(last, y - at.Y, i == 0 ? 1 : .7f); points[i * 2] = w + Vector3.Up * (last - .1f); points[i * 2 + 1] = w + Vector3.Up * (last + high); float along = MathF.Abs(a - Mathf.Pi) * radius; ways[i * 2] = new(along, 0); ways[i * 2 + 1] = new(along, 1); if (i < n) { int k = i * 6, v = i * 2; ties[k] = v; ties[k + 1] = v + 1; ties[k + 2] = v + 2; ties[k + 3] = v + 2; ties[k + 4] = v + 1; ties[k + 5] = v + 3; } }
        var all = new Godot.Collections.Array(); all.Resize((int)Mesh.ArrayType.Max); all[(int)Mesh.ArrayType.Vertex] = points; all[(int)Mesh.ArrayType.TexUV] = ways; all[(int)Mesh.ArrayType.Index] = ties; var mesh = new ArrayMesh(); mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, all); return mesh;
    }
    public override void _Ready()
    {
        // The wall follows the ground, on stairs and slopes too.
        var mesh = Wall(Position, Radius, High); AddChild(new MeshInstance3D { Mesh = mesh, MaterialOverride = paint, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }); AddChild(line.Mark);
        Sounds.Play("spell/Flamestrike/cast", Position, 4); Sounds.Play("spell/Thunder Clap/cast", Position, -2); G.Shake(.5f); In = Far(G.Me.GlobalPosition) < Radius - .4f; if (!In) G.Tell("Step into the ring", 2.5f);
    }
    public void Drop() { if (down) return; down = true; Sounds.Play("spell/Frost Nova/cast", Position, -4); }
    public override void _Process(double delta)
    {
        float dt = (float)delta; age += dt; var me = G.Me; bosses.RemoveAll(b => !IsInstanceValid(b)); if (!down && (me.Rules.Dead || bosses.All(b => b.Rules.Dead || b.Gone || !b.Rules.Awake))) Drop(); risen = Mathf.MoveToward(risen, down ? 0 : 1, dt / (down ? 1.1f : .8f)); if (down && risen <= 0) { if (G.Ring == this) G.Ring = null; QueueFree(); return; }
        flare = Math.Max(0, flare - dt * 2.5f); sore -= dt; paint.SetShaderParameter("hero", me.GlobalPosition); paint.SetShaderParameter("risen", risen); paint.SetShaderParameter("flare", flare); paint.SetShaderParameter("age", age); line.Set(1, risen * .85f, 0, age, 0); if (down) return;
        if (!In) { In = Far(me.GlobalPosition) < Radius - 1; outside += dt; if (outside > 14) foreach (var b in bosses.ToArray()) b.Rules.Leave(); }
        // Sparks and light only where the hero is close enough to see them.
        float near = Radius - Far(me.GlobalPosition); puff -= dt; if (puff <= 0 && near < 9) { puff = .09f; float a = Mathf.Atan2(me.GlobalPosition.X - Position.X, me.GlobalPosition.Z - Position.Z) + (GD.Randf() - .5f) * 10 / Radius; var at = Position + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * Radius; at.Y = me.GlobalPosition.Y; Fx.Spout(at, line.Matter == 2 ? 2 : line.Matter, tone, .8f); FxLights.Add(at + Vector3.Up * 1.4f, tone.Mid, 1.3f, 8, .3f); }
    }
    /// <summary>Holds the hero back at the flames. They burn whoever leans on them.</summary>
    public void Keep(HeroBody me) { if (down || !In || Out(me.GlobalPosition, .55f) is not { } p) return; me.GlobalPosition = p; flare = 1; if (sore > 0) return; sore = .55f; me.Blame = "the ring"; me.Hurt(new Blow(me.Rules.Most * .07f, line.Matter == 1 ? School.Shadow : line.Matter == 2 ? School.Nature : School.Fire), p + (p - Position with { Y = p.Y }).Normalized(), null); var side = (p - Position with { Y = p.Y }).Normalized(); for (int i = 0; i < 5; i++) Fx.Spout(p + side * .5f + side.Rotated(Vector3.Up, Mathf.Pi / 2) * (i - 2) * .5f, line.Matter, tone, 1.2f); }
    /// <summary>Holds a boss back as well. True when it ran against the flames.</summary>
    public bool Keep(FoeBody f) { if (down || !bosses.Contains(f) || Out(f.GlobalPosition, f.Wide * .5f + .4f) is not { } p) return false; f.GlobalPosition = p; return true; }
    Vector3? Out(Vector3 p, float margin) { var d = new Vector2(p.X - Position.X, p.Z - Position.Z); float r = d.Length(), most = Radius - margin; if (r <= most) return null; d *= most / r; return new(Position.X + d.X, p.Y, Position.Z + d.Y); }
}
