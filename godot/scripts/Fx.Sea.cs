using Arpg.Client.Vfx;
using Godot;
namespace Legends;

/// <summary>What the Shaman calls out of the ground when he calls the sea.</summary>
public static partial class Fx
{
    static Shader? sea, flood; static ArrayMesh? sheet;
    static ArrayMesh Sheet()
    {
        const int across = 110, along = 84; var v = new Vector3[(across + 1) * (along + 1)]; var uv = new Vector2[v.Length]; var ties = new int[across * along * 6]; for (int j = 0, i = 0; j <= along; j++) for (int k = 0; k <= across; k++, i++) { uv[i] = new(k / (float)across, j / (float)along); v[i] = new(uv[i].X, uv[i].Y, 0); }
        for (int j = 0, i = 0; j < along; j++) for (int k = 0; k < across; k++) { int a = j * (across + 1) + k, b = a + across + 1; ties[i++] = a; ties[i++] = a + 1; ties[i++] = b; ties[i++] = b; ties[i++] = a + 1; ties[i++] = b + 1; }
        var all = new Godot.Collections.Array(); all.Resize((int)Mesh.ArrayType.Max); all[(int)Mesh.ArrayType.Vertex] = v; all[(int)Mesh.ArrayType.TexUV] = uv; all[(int)Mesh.ArrayType.Index] = ties; var mesh = new ArrayMesh(); mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, all); return mesh;
    }
    /// <summary>What a wave is at one moment: how far it has risen, how far its lip has come over, how far it has fallen down, how much of it has gone.</summary>
    record struct Swell(float Rise, float Curl, float Crash, float Gone);
    /// <summary>A breaking wave as wide and as high as one wants. It runs along +Z; its crest stands over its own place.</summary>
    static (Node3D Body, Action<float, Swell> Set) Breaker(float wide, float high, VfxPalette p)
    {
        var hold = new Node3D(); var paints = new ShaderMaterial[2]; for (int i = 0; i < 2; i++)
        {
            var m = paints[i] = new() { Shader = sea ??= GD.Load<Shader>("res://shaders/sea_wave.gdshader"), RenderPriority = i }; m.SetShaderParameter("kind", i); m.SetShaderParameter("wide", wide); m.SetShaderParameter("high", high); m.SetShaderParameter("glow", new Vector3(p.Mid.R, p.Mid.G, p.Mid.B));
            hold.AddChild(new MeshInstance3D { Mesh = sheet ??= Sheet(), MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, CustomAabb = new(new(-wide, -2, -high * 4), new(wide * 2, high * 2 + 2, high * 8)) });
        }
        return (hold, (age, s) => { foreach (var m in paints) { m.SetShaderParameter("age", age); m.SetShaderParameter("rise", s.Rise); m.SetShaderParameter("curl", s.Curl); m.SetShaderParameter("crash", s.Crash); m.SetShaderParameter("gone", s.Gone); } });
    }
    /// <summary>Water over the floor from `from` to `to` yards ahead of a place, as both change with the time.</summary>
    static void Flood(Vector3 at, float yaw, float wide, float time, Func<float, (float From, float To, float Rush, float Gone)> where)
    {
        var m = new ShaderMaterial { Shader = flood ??= GD.Load<Shader>("res://shaders/sea_flood.gdshader"), RenderPriority = -1 }; m.SetShaderParameter("wide", wide); var n = Free(at); n.Rotation = new(0, yaw, 0);
        n.Add(new MeshInstance3D { Mesh = new BoxMesh { Size = new(wide + 5, 2.4f, 40) }, Position = Vector3.Back * 8, MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = 8 }, 0, time, null, (_, t) => { float s = t * time; var (from, to, rush, gone) = where(s); m.SetShaderParameter("age", s); m.SetShaderParameter("back", from); m.SetShaderParameter("front", to); m.SetShaderParameter("rush", rush); m.SetShaderParameter("gone", gone); });
    }
}
