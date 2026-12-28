using System.Globalization;
using Godot;
namespace Legends;

/// <summary>Entry point. Options after `--` on the command line pick tests; without any the game starts.</summary>
public partial class Main : Node
{
    /// <summary>Where everything from the client lies. A copy of the game made for long tests is told so from outside.</summary>
    public static readonly string Work = (System.Environment.GetEnvironmentVariable("LEGENDS_WORK") ?? ProjectSettings.GlobalizePath("res://../_work/")).Replace('\\', '/');
    public static readonly string[] Args = OS.GetCmdlineUserArgs();
    public static bool Has(string a) => Args.Contains(a);
    public static string? Value(string key) => Args.FirstOrDefault(a => a.StartsWith(key + "="))?[(key.Length + 1)..];
    /// <summary>A test is running: never take the mouse, never pause, never save settings.</summary>
    /// <summary>The time on the wall in microseconds. While a film is written, every picture is a sixtieth of a second, however long it takes to draw.</summary>
    public static ulong Now => Filmed ? Engine.GetProcessFrames() * 1000000UL / 60 : Time.GetTicksUsec(); public static readonly bool Filmed = OS.HasFeature("movie") || OS.GetCmdlineUserArgs().Contains("--stepped");
    public static readonly bool Trying = Value("--try") is not null;
    public static float Number(string key, float usual) => Value(key) is { } v ? float.Parse(v, CultureInfo.InvariantCulture) : usual;
    public override void _Ready()
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        if (Value("--poses") is not null) AddChild(new Poses()); else AddChild(new Game());
    }
}
/// <summary>The borrowed code asks whether this is a phone. Not yet.</summary>
public static class Phone { public const bool On = false; }
