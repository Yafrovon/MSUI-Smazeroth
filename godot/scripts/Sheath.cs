using Arpg.Client.World;
using Godot;
namespace Legends;

/// <summary>
/// The light that wraps the weapon in the hand while a string ends, and the pictures of the blade that it leaves behind. Only then: ordinary blows stay bare, so that one sees when it counts.
/// Three shells over the weapon's own mesh and sixteen fading ones along its way, as the Spell Workshop of MSUIClient draws them.
/// </summary>
public partial class Sheath(Rig rig) : Node3D
{
    const int Ghosts = 16; const float Wake = .2f; static Shader? code; sealed record Piece(int Socket, MeshInstance3D Of, MeshInstance3D[] Shells, MeshInstance3D[] Ghosts, List<(float Time, Transform3D At)> Way, Vector3 Tip); readonly List<Piece> pieces = []; float clock, age, lasts, gather, force = 1; Color tone; bool lit, shieldOnly; public bool Lit => lit; public int Pieces => pieces.Count;
    public override void _Ready() { ProcessPriority = 60; PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; }
    /// <summary>Takes the measure of what is in the hands. Called after every change of weapon.</summary>
    public void Fit()
    {
        foreach (var p in pieces) { foreach (var g in p.Ghosts.Concat(p.Shells)) if (IsInstanceValid(g)) g.QueueFree(); } pieces.Clear(); lit = false;
        foreach (int id in new[] { 1, 2, 0 }) if (rig.Socket(id) is { } hand) foreach (var m in PackGltf.FindNodes<MeshInstance3D>(hand).Where(m => m.Mesh is not null && m.Mesh.GetSurfaceCount() > 0 && m.Skin is null).ToArray())
        {
            var rel = Transform3D.Identity; for (Node n = m; n != hand && n is Node3D d; n = n.GetParent()) rel = d.Transform * rel; var grip = rel.AffineInverse() * Vector3.Zero; var box = m.Mesh.GetAabb(); float size = hand.IsInsideTree() ? m.GlobalBasis.Scale.X : 1, reach = Enumerable.Range(0, 8).Max(i => (box.GetEndpoint(i) - grip).Length()) * size * .94f; var tip = Enumerable.Range(0, 8).Select(box.GetEndpoint).MaxBy(e => (e - grip).Length()); if (reach < .15f) continue;
            var paint = new ShaderMaterial { Shader = code ??= GD.Load<Shader>("res://shaders/sheath.gdshader"), RenderPriority = 3 }; paint.SetShaderParameter("grip", grip); paint.SetShaderParameter("reach", reach); if (m.GetActiveMaterial(0) is ShaderMaterial own && own.GetShaderParameter("albedo_texture").AsGodotObject() is Texture2D t) { paint.SetShaderParameter("picture", t); paint.SetShaderParameter("cutoff", own.GetShaderParameter("cutoff").VariantType == Variant.Type.Float ? own.GetShaderParameter("cutoff").AsSingle() : 0); }
            MeshInstance3D One(bool free) => new() { Mesh = m.Mesh, MaterialOverride = paint, Visible = false, TopLevel = free, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; var shells = Enumerable.Range(0, 3).Select(_ => One(false)).ToArray(); var ghosts = id == 0 ? [] : Enumerable.Range(0, Ghosts).Select(_ => One(true)).ToArray(); foreach (var s in shells) m.AddChild(s); foreach (var g in ghosts) AddChild(g); pieces.Add(new(id, m, shells, ghosts, [], tip));
        }
    }
    /// <summary>`build`: for that long the light only creeps up the weapon, then all of it burns.</summary>
    public void Light(Color c, float time, float build = 0, bool shield = false, float strong = 1) { tone = c; force = strong; lasts = time; age = 0; gather = build; shieldOnly = shield; lit = true; foreach (var p in pieces) p.Way.Clear(); }
    public void Off() { if (lit && age < lasts - .12f) age = lasts - .12f; }
    public override void _Process(double delta)
    {
        float dt = (float)delta; clock += dt; if (!lit) return; age += dt; if (age >= lasts) { lit = false; foreach (var p in pieces) foreach (var n in p.Shells.Concat(p.Ghosts)) if (IsInstanceValid(n)) n.Visible = false; return; }
        float pulse = .91f + .09f * Mathf.Sin(clock * 30), rise = Math.Min(1, age / .05f), fall = Math.Clamp((lasts - age) / Math.Min(.24f, lasts * .5f), 0, 1), power = rise * fall * force; float crest = gather > 0 && age < gather ? Mathf.Lerp(.05f, 1.05f, age / gather) : 2; if (gather > 0) power *= age < gather ? .38f + .42f * age / gather : 1;
        foreach (var p in pieces)
        {
            if (!IsInstanceValid(p.Of) || !p.Of.IsInsideTree()) continue; bool on = shieldOnly == (p.Socket == 0); for (int i = 0; i < 3; i++) { var s = p.Shells[i]; s.Visible = on; if (!on) continue; s.SetInstanceShaderParameter("shell", tone with { A = power * pulse * (i == 0 ? .54f : i == 1 ? .29f : .13f) }); s.SetInstanceShaderParameter("wide", (.018f + .026f * i) * pulse * (gather > 0 ? 1.15f : 1)); s.SetInstanceShaderParameter("crest", crest); }
            p.Way.Add((clock, p.Of.GlobalTransform)); p.Way.RemoveAll(w => clock - w.Time > Wake + .05f); var before = p.Of.GlobalTransform * p.Tip;
            for (int g = 0; g < p.Ghosts.Length; g++)
            {
                // Between two pictures the place is worked out, so that few pictures a second still leave a smooth fan.
                var n = p.Ghosts[g]; float at = clock - Wake * (g + 1) / Ghosts; int k = p.Way.FindLastIndex(w => w.Time <= at); if (!on || k < 0 || p.Way.Count < 2) { n.Visible = false; continue; } var a = p.Way[k]; var b = p.Way[Math.Min(k + 1, p.Way.Count - 1)]; n.GlobalTransform = b.Time > a.Time ? a.At.InterpolateWith(b.At, (at - a.Time) / (b.Time - a.Time)) : a.At; n.Visible = true; float fade = 1 - (g + 1f) / (Ghosts + 1); /* A weapon that stands still would lay all of them on one place. */ var end = n.GlobalTransform * p.Tip; fade *= Mathf.Sqrt(Math.Clamp(end.DistanceTo(before) / .09f, 0, 1)); before = end; n.SetInstanceShaderParameter("shell", tone with { A = power * .42f * fade * fade }); n.SetInstanceShaderParameter("wide", .012f + .03f * fade); n.SetInstanceShaderParameter("crest", crest);
            }
        }
    }
}
