using Godot;
using Legends.Duel;
namespace Legends;

/// <summary>What a player presses. The first has the left half of the keyboard, the mouse and the first controller; the second the arrows, the number pad and a controller. Alone one has everything.</summary>
public sealed class Hands(Match ring, Duelist me, int player, bool two)
{
    static bool On(Key k) => Input.IsPhysicalKeyPressed(k); static readonly JoyButton[] buttons = [JoyButton.X, JoyButton.Y, JoyButton.A, JoyButton.B, JoyButton.RightShoulder, JoyButton.LeftShoulder, JoyButton.DpadLeft, JoyButton.DpadUp, JoyButton.DpadRight, JoyButton.DpadDown];
    /// <summary>Which controller is whose: with one controller and two players the second one gets it, because the first has the keyboard.</summary>
    int? Pad { get { var all = Input.GetConnectedJoypads(); if (!two) return all.Count > 0 ? all[0] : null; return player == 1 ? all.Count > 1 ? all[0] : null : all.Count > 1 ? all[1] : all.Count > 0 ? all[0] : null; } }
    public static bool Padded; public string Key(int great) => Padded && Pad is not null ? new[] { "RT+X", "RT+Y", "RT+B" }[great] : player == 2 && two ? new[] { "Num 7", "Num 8", "Num 9" }[great] : $"{great + 1}";
    /// <summary>For tests that press keys themselves.</summary>
    public Vector2? Driven;
    public void Tick()
    {
        var v = Vector2.Zero; bool guard = false; if (Driven is { } d) v = d; else
        {
            if (player == 1) { if (On(Godot.Key.W)) v.Y += 1; if (On(Godot.Key.S)) v.Y -= 1; if (On(Godot.Key.D)) v.X += 1; if (On(Godot.Key.A)) v.X -= 1; guard |= On(Godot.Key.L) || Input.IsMouseButtonPressed(MouseButton.Right); }
            if (player == 2 || !two) { if (On(Godot.Key.Up)) v.Y += 1; if (On(Godot.Key.Down)) v.Y -= 1; if (On(Godot.Key.Right)) v.X += 1; if (On(Godot.Key.Left)) v.X -= 1; } if (player == 2) guard |= On(Godot.Key.KpAdd) || On(Godot.Key.Kp6);
            if (Pad is { } p) { var s = new Vector2(Input.GetJoyAxis(p, JoyAxis.LeftX), -Input.GetJoyAxis(p, JoyAxis.LeftY)); if (s.Length() > .22f) v += s; guard |= Input.GetJoyAxis(p, JoyAxis.TriggerLeft) > .4f; }
        }
        me.Wish = ring.Wish(v.LimitLength()); me.WantGuard = guard;
    }
    public void Hear(InputEvent e)
    {
        string? key = null; switch (e)
        {
            case InputEventKey { Pressed: true, Echo: false } k: { Padded = false; key = player == 1 ? k.PhysicalKeycode switch { Godot.Key.J => "L", Godot.Key.K or Godot.Key.Q or Godot.Key.E => "H", Godot.Key.Space => "J", Godot.Key.Shift => "D", Godot.Key.U or Godot.Key.F => "G", Godot.Key.I or Godot.Key.R => "M", Godot.Key.Key1 => "1", Godot.Key.Key2 => "2", Godot.Key.Key3 => "3", _ => null } : k.PhysicalKeycode switch { Godot.Key.Kp4 => "L", Godot.Key.Kp5 => "H", Godot.Key.KpEnter or Godot.Key.Kp0 => "J", Godot.Key.Kp1 => "D", Godot.Key.Kp2 => "G", Godot.Key.Kp3 => "M", Godot.Key.Kp7 => "1", Godot.Key.Kp8 => "2", Godot.Key.Kp9 => "3", _ => null }; break; }
            case InputEventMouseButton { Pressed: true } m when player == 1: key = m.ButtonIndex switch { MouseButton.Left => "L", MouseButton.Middle => "G", MouseButton.Xbutton1 or MouseButton.Xbutton2 => "H", _ => null }; break;
            case InputEventJoypadButton { Pressed: true } b when b.Device == Pad: { Padded = true; bool great = Input.GetJoyAxis(b.Device, JoyAxis.TriggerRight) > .4f; key = b.ButtonIndex switch { JoyButton.X => great ? "1" : "L", JoyButton.Y => great ? "2" : "H", JoyButton.B => great ? "3" : "D", JoyButton.A => "J", JoyButton.RightShoulder => "M", JoyButton.LeftShoulder => "G", JoyButton.DpadLeft => "1", JoyButton.DpadUp => "2", JoyButton.DpadRight => "3", _ => null }; break; }
        }
        if (key is not null) me.Press(key);
    }
}
