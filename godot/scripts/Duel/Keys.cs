using System.Text.Json;
using Godot;
namespace Legends;

/// <summary>Which key does what, for both players and for a controller. Can be changed in the options and is kept in `user://keys.json`.</summary>
public static class Keys
{
    /// <summary>What there is to press: the name in the file, and what it is called on the screen.</summary>
    public static readonly (string Id, string Name)[] Actions = [("up", "Walk up"), ("down", "Walk down"), ("left", "Walk left"), ("right", "Walk right"), ("L", "Light"), ("H", "Heavy"), ("guard", "Guard, hold"), ("J", "Jump"), ("D", "Dodge"), ("G", "Throw"), ("M", "Rush"), ("1", "Great move, one section"), ("2", "Great move, two"), ("3", "Great move, all three")];
    static readonly Dictionary<string, Key[]> one = new() { ["up"] = [Key.W], ["down"] = [Key.S], ["left"] = [Key.A], ["right"] = [Key.D], ["L"] = [Key.J], ["H"] = [Key.K, Key.Q, Key.E], ["guard"] = [Key.L], ["J"] = [Key.Space], ["D"] = [Key.Shift], ["G"] = [Key.U, Key.F], ["M"] = [Key.I, Key.R], ["1"] = [Key.Key1], ["2"] = [Key.Key2], ["3"] = [Key.Key3] };
    static readonly Dictionary<string, Key[]> two = new() { ["up"] = [Key.Up], ["down"] = [Key.Down], ["left"] = [Key.Left], ["right"] = [Key.Right], ["L"] = [Key.Kp4], ["H"] = [Key.Kp5], ["guard"] = [Key.Kp6, Key.KpAdd], ["J"] = [Key.Kp0, Key.KpEnter], ["D"] = [Key.Kp1], ["G"] = [Key.Kp2], ["M"] = [Key.Kp3], ["1"] = [Key.Kp7], ["2"] = [Key.Kp8], ["3"] = [Key.Kp9] };
    static readonly Dictionary<string, JoyButton> pad = new() { ["L"] = JoyButton.X, ["H"] = JoyButton.Y, ["J"] = JoyButton.A, ["D"] = JoyButton.B, ["G"] = JoyButton.LeftShoulder, ["M"] = JoyButton.RightShoulder };
    static Dictionary<string, Key[]>[] keys = [new(one), new(two)]; static Dictionary<string, JoyButton> buttons = new(pad); static readonly string file = ProjectSettings.GlobalizePath("user://keys.json");
    sealed record Kept(Dictionary<string, long[]> One, Dictionary<string, long[]> Two, Dictionary<string, int> Pad);
    static Keys()
    {
        if (Main.Trying || !File.Exists(file)) return; try
        {
            var k = JsonSerializer.Deserialize<Kept>(File.ReadAllText(file))!; foreach (var (from, to) in new[] { (k.One, keys[0]), (k.Two, keys[1]) }) foreach (var (id, l) in from) if (to.ContainsKey(id) && l.Length > 0) to[id] = [.. l.Select(x => (Key)x)]; foreach (var (id, b) in k.Pad) if (buttons.ContainsKey(id)) buttons[id] = (JoyButton)b;
        }
        catch (Exception e) { GD.PrintErr("keys.json: " + e.Message); }
    }
    static void Save() { if (Main.Trying) return; static Dictionary<string, long[]> L(Dictionary<string, Key[]> d) => d.ToDictionary(x => x.Key, x => x.Value.Select(k => (long)k).ToArray()); try { File.WriteAllText(file, JsonSerializer.Serialize(new Kept(L(keys[0]), L(keys[1]), buttons.ToDictionary(x => x.Key, x => (int)x.Value)))); } catch (IOException e) { GD.PrintErr("keys.json: " + e.Message); } }
    public static void Reset() { keys = [new(one), new(two)]; buttons = new(pad); Save(); }

    public static bool Down(int player, string id) => keys[player - 1][id].Any(k => Input.IsPhysicalKeyPressed(k)); /// <summary>What a key means for a player, or nothing. Walking and the guard are asked for all the time and not here.</summary>
    public static string? Means(int player, Key k) => keys[player - 1].FirstOrDefault(x => x.Key.Length == 1 && x.Value.Contains(k)).Key;
    public static string? Means(JoyButton b, bool great) { string? id = buttons.FirstOrDefault(x => x.Value == b).Key; return great ? id switch { "L" => "1", "H" => "2", "D" => "3", _ => id } : id; }
    /// <summary>Puts one key on an action. Whatever had it before for either player loses it, so that no key does two things.</summary>
    public static void Set(int player, string id, Key k) { foreach (var d in keys) foreach (string other in d.Keys.ToArray()) if (d[other].Contains(k)) d[other] = [.. d[other].Where(x => x != k)]; keys[player - 1][id] = [k]; Save(); }
    public static void Set(string id, JoyButton b) { if (!buttons.TryGetValue(id, out var was)) return; foreach (string other in buttons.Keys.ToArray()) if (buttons[other] == b) buttons[other] = was; buttons[id] = b; Save(); }
    static string Named(Key k) => k switch { Key.Shift => "Shift", Key.Space => "Space", Key.KpAdd => "Num +", Key.KpEnter => "Num Enter", Key.Up or Key.Down or Key.Left or Key.Right => k.ToString() + " arrow", >= Key.Kp0 and <= Key.Kp9 => "Num " + (k - Key.Kp0), >= Key.Key0 and <= Key.Key9 => ((int)(k - Key.Key0)).ToString(), _ => OS.GetKeycodeString(k) };
    public static string Name(int player, string id) => keys[player - 1][id] is { Length: > 0 } l ? string.Join(", ", l.Select(Named)) : "nothing"; public static string First(int player, string id) => keys[player - 1][id] is { Length: > 0 } l ? Named(l[0]) : "";
    static string Named(JoyButton b) => b switch { JoyButton.LeftShoulder => "LB", JoyButton.RightShoulder => "RB", JoyButton.LeftStick => "Left stick in", JoyButton.RightStick => "Right stick in", _ => b.ToString() };
    public static bool OnPad(string id) => buttons.ContainsKey(id); public static string Pad(string id) => id switch { "guard" => "LT", "1" => "RT and " + Pad("L"), "2" => "RT and " + Pad("H"), "3" => "RT and " + Pad("D"), _ => buttons.TryGetValue(id, out var b) ? Named(b) : "Left stick" };
}
