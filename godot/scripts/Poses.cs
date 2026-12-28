using Godot;
using Arpg.Client.World;
namespace Legends;

/// <summary>A sheet of movements for looking at: every clip at several moments, and the roll. `--poses=Warrior|Mage|17306 --clips=a,b,c`</summary>
public partial class Poses : Node3D
{
    public override async void _Ready()
    {
        await Cast.Prepare(); VanillaWorldMaterials.Initialize(); AddChild(new WorldEnvironment { Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new(.32f, .36f, .42f) } });
        string who = Main.Value("--poses") ?? "Warrior"; string[] clips = (Main.Value("--clips") ?? "roll,ShieldBlock,Parry1H,Parry2H,Attack1H,Attack1HPierce,Special1H,Attack2H,Special2H,ShieldBash,Kick,Jump").Split(','); const int n = 10; var rigs = new List<(Rig R, string Clip, int K)>();
        for (int row = 0; row < clips.Length; row++) for (int k = 0; k < n; k++) { var made = int.TryParse(who, out int d) ? Cast.Creature(d, [])! : Cast.Hero(Core.Calling.New(who, "x", Main.Value("--race"), Main.Value("--sex") ?? "Male")); var r = new Rig(made); AddChild(r); r.Position = new(k * 2.6f, -row * 3.1f, 0); r.Yaw = Mathf.Pi * .62f; rigs.Add((r, clips[row], k)); }
        if (rigs.Count > 0) GD.Print("clips: " + string.Join(" ", PackGltf.FindNodes<AnimationPlayer>(rigs[0].R.Model).SelectMany(p => p.GetAnimationList()).Distinct())); if (Main.Has("--bones")) { var b = rigs[0].R.Bones; for (int i = 0; i < b.GetBoneCount(); i++) GD.Print($"{i} {b.GetBoneName(i)} up {b.GetBoneParent(i)} at {b.GetBoneGlobalRest(i).Origin}"); }
        float w = n * 2.6f, h = clips.Length * 3.1f; AddChild(new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, Size = h + .6f, Position = new(w / 2 - 1.3f, -h / 2 + 2.6f, 30), Current = true, KeepAspect = Camera3D.KeepAspectEnum.Height }); GetWindow().Size = new((int)(w / h * 1500), 1500);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); foreach (var (r, clip, k) in rigs) Freeze(r, clip, (k + .5f) / n); for (int i = 0; i < 12; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(RenderingServer.Singleton, RenderingServerInstance.SignalName.FramePostDraw); using var pic = GetViewport().GetTexture().GetImage(); Directory.CreateDirectory(Main.Work + "shots"); pic.SavePng($"{Main.Work}shots/poses-{who}{Main.Value("--race")}{Main.Value("--sex")}.png"); GetTree().Quit();
    }
    static void Freeze(Rig r, string clip, float k) { if (clip == "roll") r.Pose(k); else if (clip == "smash") { var t = new Trail(r) { Both = !Main.Has("--one") }; r.AddChild(t); t.Fit(1); r.SmashAt(k); } else { var p = PackGltf.FindNodes<AnimationPlayer>(r.Model).First(p => p.HasAnimation("Stand")); if (!p.HasAnimation(clip)) return; r.SetProcess(false); r.Model.Rotation = new(0, r.Yaw - Mathf.Pi / 2, 0); p.Play(clip); p.SpeedScale = 0; p.Seek(k * p.GetAnimation(clip).Length, true); } }
}
