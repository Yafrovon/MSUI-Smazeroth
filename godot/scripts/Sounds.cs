using System.Text.Json;
using Godot;
namespace Legends;

/// <summary>The client's own sounds, by what they are for. A sound that is missing is simply not heard.</summary>
public static class Sounds
{
    sealed record Entry(string[] files, float volume); static Dictionary<string, Entry> all = []; static readonly Dictionary<string, AudioStream?> loaded = []; static readonly Dictionary<string, ulong> last = []; static readonly List<AudioStreamPlayer3D> free = []; static Task? reading; static ulong spoken;
    /// <summary>Names of ours for sounds that the client keeps under another one.</summary>
    static readonly Dictionary<string, string> other = new() { ["spell/Heroic Throw/cast"] = "spell/Throw Rock/cast", ["voice/9562/strong"] = "voice/9562/attack", ["roll"] = "land/human-male", ["glint"] = "spell/Overpower/cast", ["shoot"] = "spell/Aimed Shot/fly", ["shieldup"] = "parry/heavy", ["jump/blood-elf-female"] = "voice/blood-elf-female/attack", ["land/blood-elf-female"] = "land/human-male", ["voice/blood-elf-female/strong"] = "voice/blood-elf-female/attack", ["spell/Execute/hit"] = "spell/Mortal Strike/hit", ["spell/Charge/hit"] = "spell/Shield Slam/hit", ["spell/Last Stand/cast"] = "spell/Battle Shout/cast", ["spell/Fire Blast/cast"] = "spell/Scorch/hit", ["spell/Fireball/cast"] = "spell/Fireball/fly", ["spell/Arcane Missiles/hit"] = "spell/Arcane Explosion/hit", ["spell/Flamestrike/hit"] = "spell/Fireball/hit", ["spell/Frost Nova/hit"] = "spell/Frostbolt/hit" };
    public static Task Prepare() => reading ??= Task.Run(() => { string f = Main.Work + "sounds/sounds.json"; if (File.Exists(f)) all = JsonSerializer.Deserialize<Dictionary<string, Entry>>(File.ReadAllText(f))!; /* The voices of the bosses lie in a folder of their own. */ string g = Main.Work + "sounds/bosses/sounds.json"; if (File.Exists(g)) foreach (var (k, e) in JsonSerializer.Deserialize<Dictionary<string, Entry>>(File.ReadAllText(g))!) all.TryAdd(k, e with { files = [.. e.files.Select(x => "bosses/" + x)] }); /* So do those of the four later classes and of what they call. */ string h = Main.Work + "sounds/classes/sounds.json"; if (File.Exists(h)) foreach (var (k, e) in JsonSerializer.Deserialize<Dictionary<string, Entry>>(File.ReadAllText(h))!) all.TryAdd(k, e with { files = [.. e.files.Select(x => "classes/" + x)] }); });
    internal static AudioStream? Load(string file) { if (loaded.TryGetValue(file, out var s)) return s; string p = Main.Work + "sounds/" + file; if (!File.Exists(p)) p = Main.Work + file; return loaded[file] = !File.Exists(p) ? null : p.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase) ? AudioStreamMP3.LoadFromFile(p) : AudioStreamWav.LoadFromFile(p); }
    public static int Played { get; private set; } public static readonly HashSet<string> Missing = [];
    /// <summary>One of the sounds of a name, and how loud the client plays it.</summary>
    public static (AudioStream Sound, float Loud)? Get(string key) { if (!all.TryGetValue(key, out var e) && !(other.TryGetValue(key, out var k) && all.TryGetValue(k, out e)) || Load(e!.files[GD.Randi() % e.files.Length]) is not { } s) { Missing.Add(key); return null; } Played++; return (s, Mathf.LinearToDb(Math.Clamp(e.volume, .05f, 1))); }
    /// <summary>Behind the curtain sounds are only read, not heard.</summary>
    public static bool Quiet;
    public static bool Has(string key) => all.ContainsKey(key);
    /// <summary>`talk`: seconds in which nobody else may call out, so that five guards do not shout at once.</summary>
    public static void Play(string key, Vector3? at, float louder = 0, float delay = 0, float talk = 0)
    {
        /* The fight behind the title is only heard from afar. */ if (Game.It.Showing && !key.StartsWith("ui/")) { if (at is null) return; louder -= 15; }
        // The client has only a hum for Arcane Missiles, meant for standing still. Its Arcane Bolt sounds like one missile.
        if (key.StartsWith("spell/Arcane Missiles/") && !all.ContainsKey(key)) key = key.Replace("Missiles", "Bolt");
        if (!all.ContainsKey(key) && key.StartsWith("jump/")) key = $"voice/{key[5..]}/attack"; if (!all.ContainsKey(key) && key.StartsWith("land/")) key = "land/human-male"; if (key.StartsWith("spell/") && !all.ContainsKey(key) && !other.ContainsKey(key)) { int cut = key.LastIndexOf('/'); string own = key[..cut]; if (!key.EndsWith("/cast") || own == "spell/Shield Slam") return; key = new[] { "/state", "/fly", "/hit", "/pre" }.Select(x => own + x).FirstOrDefault(all.ContainsKey) ?? key; } if (!all.TryGetValue(key, out var e) && !(other.TryGetValue(key, out var k) && all.TryGetValue(k, out e))) { Missing.Add(key); return; } ulong now = (Main.Now / 1000); if (last.TryGetValue(key, out ulong t) && now - t < 45) return; if (talk > 0) { if (now < spoken) return; spoken = now + (ulong)(talk * 1000); } last[key] = now; if (delay > .02f) { Game.It.GetTree().CreateTimer(delay, false).Timeout += () => Play(key, at, louder); return; }
        if (Quiet) { foreach (var f in e!.files) Load(f); return; } if (Load(e!.files[GD.Randi() % e.files.Length]) is not { } sound) { Missing.Add(key); return; } free.RemoveAll(p => !GodotObject.IsInstanceValid(p)); var player = free.FirstOrDefault(p => !p.Playing); if (player is null) { if (free.Count >= 40) return; player = new() { UnitSize = 14, MaxDistance = 90, AttenuationFilterCutoffHz = 20500, PanningStrength = .7f, PhysicsInterpolationMode = Node.PhysicsInterpolationModeEnum.Off }; Game.It.World.AddChild(player); free.Add(player); }
        player.Stream = sound; player.VolumeDb = Mathf.LinearToDb(Math.Clamp(e.volume, .05f, 1)) + louder; player.PitchScale = .96f + GD.Randf() * .08f; player.GlobalPosition = at ?? Game.It.Me?.GlobalPosition ?? Game.It.Eye.GlobalPosition; player.Play(); Played++;
    }
}
