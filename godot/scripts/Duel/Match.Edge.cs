using Arpg.Client.Vfx;
using Godot;
using Legends.Duel;
using Act = Legends.Duel.Act;
using N2 = System.Numerics.Vector2;
namespace Legends;

/// <summary>The edge of a room where no stone is: the floor goes on there, but the fight does not.</summary>
public sealed partial class Match
{
    readonly List<ShaderMaterial> mists = []; float touched;
    /// <summary>Looks along the outline for places where one could walk on, and puts a wall of mist there.</summary>
    void Mist()
    {
        if (Bill.Realm == "nagrand") return; var line = Bout.Stage.Outline; var sky = Realm.All[Bill.Realm].Sky; float most = Math.Max(sky.R, Math.Max(sky.G, sky.B)); var tint = new Vector3(sky.R, sky.G, sky.B) / Math.Max(.01f, most); tint = tint.Lerp(Vector3.One, .18f); var run = new List<Vector3>(); float around = 0; var tool = new SurfaceTool(); tool.Begin(Mesh.PrimitiveType.Triangles); bool any = false;
        void Close()
        {
            const float high = 3.4f; for (int i = 1; i < run.Count; i++)
            {
                Vector3 a = run[i - 1], b = run[i]; float w = a.DistanceTo(b); var n = (b - a).Cross(Vector3.Up).Normalized(); foreach (var (p, u, v) in new[] { (a, around, 0f), (b, around + w, 0f), (b, around + w, 1f), (a, around, 0f), (b, around + w, 1f), (a, around, 1f) }) { tool.SetNormal(n); tool.SetUV(new(u, v)); tool.AddVertex(p + Vector3.Up * v * high); } around += w; any = true;
            }
            run.Clear();
        }
        for (int i = 0; i < line.Length; i++)
        {
            N2 a = line[i], b = line[(i + 1) % line.Length], d = b - a; float far = d.Length(); if (far < .01f) continue; d /= far; var outward = new N2(d.Y, -d.X); if (Bout.Stage.Room((a + b) / 2 + outward * .2f, out _) > 0) outward = -outward; int parts = Math.Max(1, (int)(far / 1.5f));
            for (int k = 0; k < parts; k++)
            {
                N2 p = a + d * far * k / parts, q = a + d * far * (k + 1) / parts; if (Open((p + q) / 2, outward)) { if (run.Count == 0) run.Add(Foot(p, outward)); run.Add(Foot(q, outward)); } else Close();
            }
        }
        Close(); if (!any) return; var mesh = tool.Commit(); for (int i = 0; i < 3; i++) { var m = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/mist.gdshader") }; m.SetShaderParameter("tint", tint * (.55f - i * .1f)); m.SetShaderParameter("layer", (float)i); mists.Add(m); /* Three of them, one behind the other, so that it has a depth when one walks along it. */ AddChild(new MeshInstance3D { Mesh = mesh, MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Scale = Vector3.One * (1 + i * .012f), Position = Mid + Vector3.Up * i * .05f }); }
    }
    Vector3 Foot(N2 p, N2 outward) { var q = p + outward * .5f; return new(q.X, Ground(p) - Mid.Y, q.Y); }
    bool Open(N2 p, N2 outward)
    {
        float y = Ground(p); Vector3 at = new(Mid.X + p.X, y, Mid.Z + p.Y), way = new(outward.X, 0, outward.Y); foreach (float up in new[] { .6f, 1.4f }) if (G.Ray(at + Vector3.Up * up, at + Vector3.Up * up + way * 2.4f) is not null) return false; return G.Floor(at + way * 2 + Vector3.Up * 1.6f, 3.4f) is not null;
    }
    MeshInstance3D? halo; float shone;
    /// <summary>Beside something five times as large one loses oneself out of sight. A ring of light stays under the hero's feet, the clearer the further away the camera is.</summary>
    void Halo(float dt)
    {
        if (Boss is null) return; if (halo is null) { halo = Round.Mark(6, new(2.3f, 1.6f, 2.3f), new(1, .92f, .66f, .95f)); AddChild(halo); } float far = G.Eye.GlobalPosition.DistanceTo(A.GlobalPosition); halo.GlobalPosition = new(A.GlobalPosition.X, Ground(Flat(A.GlobalPosition)), A.GlobalPosition.Z); halo.Visible = A.Rules.Now is not (Act.Down or Act.Out) && Bout.Phase != Phase.Intro; Round.Set(halo, "power", Math.Clamp((far - 12) / 12, 0, 1) * .85f);
        shone -= dt; if (shone <= 0 && halo.Visible && far > 15) { shone = .1f; FxLights.Add(A.GlobalPosition + Vector3.Up * 2.6f, new(1, .93f, .80f), 1.0f, 5, .22f); }
    }
    void Haze(float dt) { Halo(dt); touched = Math.Max(0, touched - dt * 1.6f); foreach (var m in mists) { m.SetShaderParameter("hero", A.GlobalPosition); m.SetShaderParameter("other", B.GlobalPosition); m.SetShaderParameter("struck", touched); } }
}
