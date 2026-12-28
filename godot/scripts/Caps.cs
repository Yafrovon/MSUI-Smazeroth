using Godot;
namespace Legends;

/// <summary>
/// A string of buttons as they look in the hand: a mouse with its left side lit, a key, or the faces of a controller. L light, H heavy, S and T the same with the guard held, M the own move, U the last resort, `-` a wait, `a` in the air.
/// </summary>
public partial class Caps : Control
{
    readonly string path; readonly float high; public Caps(string path, float high = 30) { this.path = path; this.high = high; MouseFilter = MouseFilterEnum.Ignore; CustomMinimumSize = new(Put(null, default, high, path, 1), high); }
    public override void _Draw() => Put(this, Vector2.Zero, high, path, 1);
    /// <summary>A controller from Sony has shapes on its buttons, all others have letters.</summary>
    public static bool Sony => Main.Has("--sony") || Input.GetConnectedJoypads().Count > 0 && Input.GetJoyName(0) is var n && (n.Contains("PS4") || n.Contains("PS5") || n.Contains("PlayStation") || n.Contains("DualS") || n.Contains("Sony")); static bool Pad => Game.It.Pad;
    /// <summary>Puts the names of the buttons into a text, for whichever controller is connected.</summary>
    public static string Words(string t) { bool s = Sony; foreach (var (k, x, p) in new[] { ("{X}", "X", "Square"), ("{Y}", "Y", "Triangle"), ("{A}", "A", "Cross"), ("{B}", "B", "Circle"), ("{LT}", "LT", "L2"), ("{RT}", "RT", "R2"), ("{LB}", "LB", "L1"), ("{RB}", "RB", "R1") }) t = t.Replace(k, s ? p : x); return t; }
    /// <summary>Draws the string and says how wide it is. Without anything to draw on it only measures.</summary>
    public static float Put(CanvasItem? on, Vector2 at, float h, string path, float alpha)
    {
        float x = at.X, y = at.Y; var font = Hud.Letters; int size = Math.Max(8, (int)(h * .52f)); Color ink = new(1, .95f, .86f, alpha), line = new(.72f, .60f, .42f, alpha), dark = new(.12f, .10f, .10f, .95f * alpha), light = new(1, .80f, .34f, alpha);
        float Wide(string t) => font.GetStringSize(t, HorizontalAlignment.Left, -1, size).X; void Say(string t, Color c, float dx = 0) { on?.DrawString(font, new(x + dx, y + h * .5f + size * .36f), t, HorizontalAlignment.Left, -1, size, c); }
        void Key(string t) { float w = Math.Max(h, Wide(t) + h * .5f); var r = new Rect2(x, y + h * .06f, w, h * .88f); if (on is not null) { on.DrawRect(r, line); on.DrawRect(r.Grow(-Math.Max(1, h * .06f)), dark); } Say(t, ink, (w - Wide(t)) / 2); x += w; }
        void Mouse(bool left) { float w = h * .66f; if (on is not null) { var r = new Rect2(x, y + h * .04f, w, h * .92f); on.DrawRect(r, line); on.DrawRect(r.Grow(-Math.Max(1, h * .06f)), dark); float q = Math.Max(1, h * .07f); on.DrawRect(new(left ? x + q : x + w / 2 + q * .3f, r.Position.Y + q, w / 2 - q * 1.3f, h * .38f), light); on.DrawRect(new(x + w / 2 - q * .3f, r.Position.Y, q * .6f, h * .46f), line); on.DrawRect(new(x, r.Position.Y + h * .43f, w, q * .6f), line); } x += w; }
        void Face(bool light_) { float r = h * .47f; var c = new Vector2(x + r, y + h / 2); if (on is not null) { bool s = Sony; var tone = s ? light_ ? new Color(.95f, .55f, .75f, alpha) : new Color(.45f, .85f, .70f, alpha) : light_ ? new Color(.35f, .60f, 1, alpha) : new Color(1, .80f, .25f, alpha); on.DrawCircle(c, r, dark); on.DrawArc(c, r - 1, 0, Mathf.Tau, 28, tone, Math.Max(1.5f, h * .06f), true); if (!s) { string t = light_ ? "X" : "Y"; on.DrawString(font, new(c.X - Wide(t) / 2, c.Y + size * .36f), t, HorizontalAlignment.Left, -1, size, tone); } else { float q = r * .46f, w = Math.Max(1.5f, h * .07f); if (light_) on.DrawRect(new(c.X - q, c.Y - q, q * 2, q * 2), tone, false, w); else on.DrawPolyline([new(c.X, c.Y - q * 1.15f), new(c.X + q * 1.1f, c.Y + q * .8f), new(c.X - q * 1.1f, c.Y + q * .8f), new(c.X, c.Y - q * 1.15f)], tone, w, true); } } x += r * 2; }
        bool first = true; foreach (char k in path)
        {
            if (!first) x += h * .20f; first = false; switch (k)
            {
                case 'L': if (Pad) Face(true); else Mouse(true); break; case 'H': if (Pad) Face(false); else Key("Q"); break;
                case 'S' or 'T': { if (Pad) Key(Sony ? "L2" : "LT"); else Mouse(false); x += h * .10f; Say("+", line); x += Wide("+") + h * .10f; if (k == 'S') { if (Pad) Face(true); else Mouse(true); } else if (Pad) Face(false); else Key("Q"); break; }
                case 'M': Key(Pad ? Sony ? "R1" : "RB" : "1"); break; case 'U': Key(Pad ? Sony ? "L1" : "LB" : "2"); break; case '-': Say("wait", line); x += Wide("wait"); break; case 'a': Say("jump", line); x += Wide("jump"); break;
            }
        }
        return x - at.X;
    }
}
