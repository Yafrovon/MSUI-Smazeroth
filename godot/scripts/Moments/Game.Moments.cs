using Godot;
namespace Legends;

/// <summary>A stage for the big moments. They are only shown here; nothing in the game knows them.</summary>
public sealed partial class Game
{
    public bool Staged;
    async Task TryMoments()
    {
        string only = Main.Value("--n") ?? ""; var all = Fx.Moments().Where(m => m.Class == Life.Class).Select((m, i) => (m, Nr: i + 1)).Where(x => only == "" || only.Split(',').Contains(x.Nr.ToString())).ToArray(); int first = (int)Main.Number("--first", 0); await Sleep(1); var spot = Main.Value("--stage") is { } where ? where.Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray() : null; var mid = spot is { } p ? new Vector3(p[0], p[1], p[2]) : Place.Spots.First(s => s.Kind == 17308).At; await Go(mid, 3); await Sleep(1); foreach (var s in Place.Spots) s.Back = 1e9; foreach (var f in Foes.ToArray()) { f.Gone = true; f.Undress(); } GD.Print($"[moment] stage at {mid}, hero at {Me.GlobalPosition}"); await Sleep(2.5); Me.Visible = false; Me.Rig.Visible = false; Staged = true; Hud.Visible = false; var layer_ = new CanvasLayer { Layer = 20 }; AddChild(layer_); var words = new Label { Position = new(46, 0) }; words.AddThemeFontSizeOverride("font_size", 34); words.AddThemeColorOverride("font_outline_color", Colors.Black); words.AddThemeConstantOverride("outline_size", 9); layer_.AddChild(words); float yaw = Mathf.DegToRad(Main.Number("--yaw", 0)); await Frame();
        foreach (var (m, nr) in all)
        {
            words.Text = $"{first + nr}   {m.Name}"; words.Position = new(46, GetViewport().GetVisibleRect().Size.Y - 78); m.Begin(Ground(mid), yaw); GD.Print($"[moment] {first + nr} {m.Name} from {Engine.GetProcessFrames()}"); while (m.Tick(Math.Min(.05f, (float)GetProcessDeltaTime()))) { Engine.TimeScale = m.Slow; Me.Rig.Visible = false; await Frame(); } Engine.TimeScale = 1; GD.Print($"[moment] {first + nr} to {Engine.GetProcessFrames()}"); m.End(); await Sleep(.15);
        }
        Staged = false;
    }
}
