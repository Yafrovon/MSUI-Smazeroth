using Arpg.Client.Vfx;
using Godot;
using Legends.Core;
namespace Legends;

/// <summary>What the bosses throw. The client's bolt stays in the middle; around it is what makes it a boss's: a burning core, two tails that wind around each other, and a blow where it ends.</summary>
public static partial class Fx
{
    static readonly VfxPalette Volt = new(new(.93f, .97f, 1), new(.34f, .58f, 1), new(.10f, .12f, .86f));
    static VfxPalette Theirs(School s, string look) => s switch { School.Fire => Flame_, School.Shadow => Wraith, School.Nature => Foul(look) ? Lime : look.Contains("Lightning") ? Volt : Leaf, School.Frost => Ice_, School.Holy => Light, School.Steel => Blade, _ => Pink };
    /// <summary>The body of a boss's bolt. It follows the bolt and goes out with it.</summary>
    public static VfxNode Comet(Node3D bolt, School school, string look, float size, bool many)
    {
        var p = Theirs(school, look); var n = Node(bolt.GlobalPosition); n.Persistent = true; n.Update = (x, _) => { if (!GodotObject.IsInstanceValid(bolt) || !bolt.IsInsideTree()) return; x.GlobalTransform = new Transform3D(bolt.GlobalBasis.Orthonormalized() * new Basis(Vector3.Right, x.Age * 17), bolt.GlobalPosition); };
        var core = new MeshInstance3D { Mesh = ball, MaterialOverride = VfxBuild.SolidMaterial(0, p.Mid, p.Hot, 3.2f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; n.Add(core, 0, 1, null, (x, _) => x.Node.Scale = new Vector3(1.9f, 1, 1) * size * (.20f + .03f * MathF.Sin(n.Age * 40))).Loop = true;
        VfxBuild.Ribbon(n, p, Vector3.Zero, size * .95f, .30f, 1.5f); if (!many) { VfxBuild.Ribbon(n, p, Vector3.Up * size * .42f, size * .30f, .40f, 2.2f); VfxBuild.Ribbon(n, p, Vector3.Down * size * .42f, size * .30f, .40f, 2.2f); }
        return n;
    }
    /// <summary>It has struck, somebody or the wall.</summary>
    public static void Burst_(Vector3 at, School school, string look, float size, bool many)
    {
        var p = Theirs(school, look); var n = Node(at); Star(n, p, default, 3.0f * size); Dome(n, p, 1.5f * size, 0, .36f, 1.1f, from: .1f); Streaks(n, p, default, Vector3.Up, 160, many ? 14 : 30, 13, .7f, .36f); if (many) return; float y = Game.It.Floor(at + Vector3.Up * .5f, 6) ?? at.Y - 1; var g = Node(at with { Y = y }); Floor(g, 0, p, 3.2f * size, 0, .5f, 1.3f); Floor(g, 3, p, 1.6f * size, .02f, 1.5f, 1.4f); Shards(n, p, default, Vector3.Up, 140, 12, 8, .2f, .6f); Ripple(at, 2.2f * size, .04f, .38f);
    }
    /// <summary>What stands around a boss as he lets go: an eye for a gaze, a whirl for a storm.</summary>
    public static void Loose(FoeBody by, Move m, string look, Vector3 hand)
    {
        var p = Theirs(m.School, look); var n = Node(by.GlobalPosition, by.Rules.Facing); Star(n, p, n.ToLocal(hand), m.Count > 4 ? 4.4f : 3); if (m.Count <= 4) return;
        if (m.Name == "Gaze") { Sign(n, 2, p, new(0, by.Tall + .9f, 0), 2.4f, 0, 1.3f, 1.25f); Floor(n, 0, p, 7, 0, .6f, 1.1f); }
        else { Lay(n, 5, p, 5, 0, 1.5f, 1.2f); Dome(n, p, 4, 0, .45f, 1.0f, squash: .7f, from: .1f); for (int i = 0; i < 3; i++) Cut(n, p, 2.2f + .7f * i, 350, i % 2 == 0 ? 8 : -8, .05f * i, .5f, 1.0f, .5f + .7f * i, .72f, i % 2 == 1); Streaks(n, p, Vector3.Up, Vector3.Up, 90, 40, 18, .9f); }
        FxLights.Add(hand, p.Mid, 4, 13, .5f); Ripple(by.Chest, 5, .06f, .5f);
    }
}
