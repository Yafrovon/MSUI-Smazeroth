using Godot;
using Legends.Duel;
namespace Legends;

/// <summary>What a player presses. The first has the left half of the keyboard, the mouse and the first controller; the second the arrows, the number pad and a controller. Alone one has everything.</summary>
public sealed class Hands(Match ring, Duelist me, int player, bool two)
{
    /// <summary>Which controller is whose: with one controller and two players the second one gets it, because the first has the keyboard.</summary>
    int? Pad { get { var all = Input.GetConnectedJoypads(); if (!two) return all.Count > 0 ? all[0] : null; return player == 1 ? all.Count > 1 ? all[0] : null : all.Count > 1 ? all[1] : all.Count > 0 ? all[0] : null; } }
    public static bool Padded; public string Key(int great) => Padded && Pad is not null ? Keys.Pad($"{great + 1}").Replace(" and ", "+") : Keys.First(player, $"{great + 1}");
    /// <summary>For tests that press keys themselves.</summary>
    public Vector2? Driven;
    public void Tick()
    {
        var v = Vector2.Zero; bool guard = false; if (Driven is { } d) v = d; else
        {
            foreach (int p_ in two ? new[] { player } : [1, 2]) { if (Keys.Down(p_, "up")) v.Y += 1; if (Keys.Down(p_, "down")) v.Y -= 1; if (Keys.Down(p_, "right")) v.X += 1; if (Keys.Down(p_, "left")) v.X -= 1; } guard |= Keys.Down(player, "guard") || player == 1 && Input.IsMouseButtonPressed(MouseButton.Right);
            if (Pad is { } p) { var s = new Vector2(Input.GetJoyAxis(p, JoyAxis.LeftX), -Input.GetJoyAxis(p, JoyAxis.LeftY)); if (s.Length() > .22f) v += s; guard |= Input.GetJoyAxis(p, JoyAxis.TriggerLeft) > .4f; }
        }
        me.Wish = ring.Wish(v.LimitLength()); me.WantGuard = guard;
    }
    public void Hear(InputEvent e)
    {
        string? key = null; switch (e)
        {
            case InputEventKey { Pressed: true, Echo: false } k: { Padded = false; key = Keys.Means(player, k.PhysicalKeycode); break; }
            case InputEventMouseButton { Pressed: true } m when player == 1: key = m.ButtonIndex switch { MouseButton.Left => "L", MouseButton.Middle => "G", MouseButton.Xbutton1 or MouseButton.Xbutton2 => "H", _ => null }; break;
            case InputEventJoypadButton { Pressed: true } b when b.Device == Pad: { Padded = true; bool great = Input.GetJoyAxis(b.Device, JoyAxis.TriggerRight) > .4f; key = Keys.Means(b.ButtonIndex, great) ?? b.ButtonIndex switch { JoyButton.DpadLeft => "1", JoyButton.DpadUp => "2", JoyButton.DpadRight => "3", _ => null }; break; }
        }
        if (key is not null) me.Press(key);
    }
}
