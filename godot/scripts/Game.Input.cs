using Godot;
namespace Legends;

public partial class Game
{
    Vector2 mouse; bool pad; public bool Pad => pad || Main.Has("--pad"); static float Stick(JoyAxis a) { float v = Input.GetJoyAxis(0, a); return Math.Abs(v) < .16f ? 0 : (v - Math.Sign(v) * .16f) / .84f; } static bool Key(Key k) => Input.IsPhysicalKeyPressed(k); static bool Pressed(JoyButton b) => Input.IsJoyButtonPressed(0, b);
    /// <summary>Set by a test instead of a person.</summary>
    public Vector2? Driven; public bool DrivenBlock;
    /// <summary>Where the hero is pushed, seen from the camera. x is right, y is ahead.</summary>
    public Vector2 Push { get { if (Driven is { } d) return d; if (Paused) return default; var v = new Vector2(Stick(JoyAxis.LeftX), -Stick(JoyAxis.LeftY)); if (Key(Godot.Key.W) || Key(Godot.Key.Up)) v.Y += 1; if (Key(Godot.Key.S) || Key(Godot.Key.Down)) v.Y -= 1; if (Key(Godot.Key.D) || Key(Godot.Key.Right)) v.X += 1; if (Key(Godot.Key.A) || Key(Godot.Key.Left)) v.X -= 1; return v.LimitLength(); } }
    public bool Blocking => DrivenBlock || !Paused && (Input.IsMouseButtonPressed(MouseButton.Right) && Input.MouseMode == Input.MouseModeEnum.Captured || Input.GetJoyAxis(0, JoyAxis.TriggerLeft) > .4f);
    static void Capture(bool on) { if (!Main.Trying && !It.Backstage) Input.MouseMode = on ? Input.MouseModeEnum.Captured : Input.MouseModeEnum.Visible; }
    bool drank;
    public override void _Input(InputEvent e)
    {
        if (Handled(e)) return; if (!Ready || Menu.Open) return; if (e is InputEventMouseMotion m) { if (Input.MouseMode == Input.MouseModeEnum.Captured) mouse += m.Relative * MouseSpeed * (Flip ? new Vector2(1, -1) : Vector2.One); if (m.Relative.Length() > 2) pad = false; return; } var r = Me.Rules;
        if (e is InputEventJoypadMotion { Axis: JoyAxis.TriggerRight } t) { bool down = t.AxisValue > .5f; if (down && !drank) r.Press("F"); drank = down; pad = true; return; } if (e is InputEventJoypadMotion j) { if (Math.Abs(j.AxisValue) > .3f) pad = true; return; }
        if (e is InputEventJoypadButton { Pressed: true } b)
        {
            pad = true; if (b.ButtonIndex == JoyButton.Start) { Menu.Show(""); return; }
            switch (b.ButtonIndex) { case JoyButton.RightShoulder: r.Press("M"); break; case JoyButton.LeftShoulder: r.Press("U"); break; case JoyButton.X: r.Press("L"); break; case JoyButton.Y: r.Press("H"); break; case JoyButton.B: if (Aloft) Land_(); else Me.Dodge(); break; case JoyButton.A: if (Near is not null && Calm) Interact(); else Me.Jump(); break; case JoyButton.RightStick: Lock(); break; case JoyButton.LeftStick: Rest(); break; case JoyButton.DpadUp: r.Press("G"); break; case JoyButton.DpadDown: Me.Mount(!Me.Mounted); break; case JoyButton.DpadLeft: Me.Swap(); break; case JoyButton.DpadRight: Menu.Show("Map"); break; case JoyButton.Back: Menu.Show("Quests"); break; } return;
        }
        if (e is InputEventMouseButton { Pressed: true } c) { if (Input.MouseMode != Input.MouseModeEnum.Captured) { Capture(true); return; } switch (c.ButtonIndex) { case MouseButton.Left: r.Press("L"); break; case MouseButton.Xbutton1 or MouseButton.Xbutton2: r.Press("H"); break; case MouseButton.Middle: Lock(); break; case MouseButton.WheelUp: wish = Math.Max(5, wish - 1); break; case MouseButton.WheelDown: wish = Math.Min(18, wish + 1); break; } return; }
        if (e is not InputEventKey { Pressed: true, Echo: false } k) return; pad = false; int n = (int)k.PhysicalKeycode - (int)Godot.Key.Key1; if (n == 0 || k.PhysicalKeycode == Godot.Key.V) { r.Press("M"); return; } if (n == 1 || k.PhysicalKeycode == Godot.Key.T) { r.Press("U"); return; }
        switch (k.PhysicalKeycode)
        {
            case Godot.Key.Escape: Menu.Show(""); break; case Godot.Key.Q: r.Press("H"); break; case Godot.Key.E: if (Aloft) Land_(); else if (Near is not null) Interact(); else r.Press("H"); break; case Godot.Key.Shift: Me.Dodge(); break; case Godot.Key.Space: Me.Jump(); break; case Godot.Key.F: r.Press("F"); break; case Godot.Key.G: r.Press("G"); break; case Godot.Key.Tab: Lock(); break; case Godot.Key.R: Me.Swap(); break; case Godot.Key.X: Me.Mount(!Me.Mounted); break; case Godot.Key.B: Rest(); break;
            case Godot.Key.C: Menu.Show("Hero"); break; case Godot.Key.I: Menu.Show("Bags"); break; case Godot.Key.K: Menu.Show("Combos"); break; case Godot.Key.N: Menu.Show("Talents"); break; case Godot.Key.L: Menu.Show("Quests"); break; case Godot.Key.M: Menu.Show("Map"); break;
        }
    }
    /// <summary>The menu holds the world. Called by it when it opens and when it closes.</summary>
    public void Hold(bool on) { Paused = on; Capture(!on && Me is not null); }
    public override void _Notification(int what) { if (what == NotificationApplicationFocusOut && Match is not null && !Main.Trying) { if (!Menu.Open && Match.Hands.Any(h => h is not null)) Rest_(); return; } if (what == NotificationApplicationFocusOut && Ready && !leaving && !Menu.Open && !Main.Trying) Menu.Show(""); if (what == NotificationWMCloseRequest) Keep(); }
}
