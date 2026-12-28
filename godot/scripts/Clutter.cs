using Arpg.Client.World;
using Godot;
namespace Legends;

/// <summary>
/// Tents, banners and beams that one can walk through have no collision, so a ray never sees them. But they hide the hero. This knows where they hang, so that the camera can look for a clear angle. Nothing is made invisible for it.
/// </summary>
public sealed class Clutter
{
    readonly List<(MeshInstance3D Node, Vector3 Mid, float Wide)> all = []; readonly List<(MeshInstance3D Node, Transform3D Back, Aabb Box)> near = []; readonly Dictionary<Mesh, TriangleMesh?> shapes = []; Vector3 last = Vector3.One * 1e6f; int made;
    public void Add(RegionScene scene) { foreach (var m in PackGltf.FindNodes<MeshInstance3D>(scene)) { if (m.Mesh is null || !m.IsInsideTree()) continue; var b = m.GlobalTransform * m.GetAabb(); float wide = b.GetLongestAxisSize(); if (wide is > 2.5f and < 30) all.Add((m, b.GetCenter(), wide)); } last = Vector3.One * 1e6f; }
    public void Clear() { all.Clear(); near.Clear(); shapes.Clear(); last = Vector3.One * 1e6f; }
    public void Around(Vector3 p) { made = 0; if (p.DistanceTo(last) < 4) return; last = p; near.Clear(); all.RemoveAll(x => !GodotObject.IsInstanceValid(x.Node)); foreach (var (n, mid, wide) in all) if (mid.DistanceTo(p) < 20 + wide) near.Add((n, n.GlobalTransform.AffineInverse(), n.GetAabb())); }
    public bool Hides(Vector3 a, Vector3 b) { foreach (var (n, back, box) in near) { Vector3 p = back * a, q = back * b; if (!box.HasPoint(p) && !box.IntersectsSegment(p, q)) continue; if (Shape(n.Mesh) is { } s && s.IntersectSegment(p, q).Count > 0) return true; } return false; }
    /// <summary>At most two new shapes in one go, so that the first look at a camp costs no frame.</summary>
    TriangleMesh? Shape(Mesh m) { if (shapes.TryGetValue(m, out var s)) return s; if (made >= 2) return null; made++; return shapes[m] = m.GenerateTriangleMesh(); }
}
