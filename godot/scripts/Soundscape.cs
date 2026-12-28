using System.Text.Json;
using Godot;
namespace Legends;

/// <summary>
/// The world as one hears it: the client's own music for every area, the wind that belongs to it, and what fires, banners, crystals, machines and creatures sound like where they stand.
/// tools/alive.py reads it all from the client's tables.
/// </summary>
public sealed partial class Soundscape : Node
{
    sealed record Sound(string name, string[] files, float volume, float near, float far, bool loop); sealed record Area(int wind, int music, int moment, int every); sealed record Voice(int[]? idle, int hum, int hello, int bye);
    sealed record All(Dictionary<int, Sound> sounds, Dictionary<string, Area> areas, Dictionary<string, float[][]> spots, Dictionary<string, Voice> who);
    static All? all; static Task? reading; static Game G => Game.It; readonly Dictionary<string, AudioStream?> loops = [];
    /// <summary>How loud the music and the sounds of the world are, by the menu.</summary>
    public static float Music = .5f, World = .6f;
    public static Task Prepare() => reading ??= Task.Run(() => { string f = Main.Work + "sounds/alive.json"; if (File.Exists(f)) all = JsonSerializer.Deserialize<All>(File.ReadAllText(f)); });
    public static void Level() { void Set(string bus, float v) { int i = AudioServer.GetBusIndex(bus); if (i < 0) { AudioServer.AddBus(); i = AudioServer.BusCount - 1; AudioServer.SetBusName(i, bus); } AudioServer.SetBusVolumeDb(i, v <= .01f ? -80 : Mathf.LinearToDb(v)); } Set("Music", Music); Set("World", World);
        // Many blows, a voice and the music at once are louder than a loudspeaker can be. This holds them just below, so that nothing crackles.
        if (AudioServer.GetBusEffectCount(0) == 0) AudioServer.AddBusEffect(0, new AudioEffectHardLimiter { CeilingDb = -1, PreGainDb = -2.5f, Release = .12f }); }
    public override void _Ready() { ProcessMode = ProcessModeEnum.Always; Level(); foreach (var p in new[] { tune, moment }) { p.Bus = "Music"; AddChild(p); } foreach (var p in winds) { p.Bus = "World"; AddChild(p); } }

    // ───────────── music ─────────────
    readonly AudioStreamPlayer tune = new(), moment = new(); readonly AudioStreamPlayer[] winds = [new(), new()]; int playing, wind, side; float quiet = 1.5f, tuneLoud, momentLoud, windLoud, share; string lastTrack = "", here = ""; bool fetching; readonly Dictionary<int, double> told = []; double clock;
    /// <summary>What is heard at the moment, for the checks.</summary>
    public string Now => $"{(tune.Playing && !tune.StreamPaused ? Name_(playing) + " " + lastTrack : "-")}, {(moment.Playing ? "moment" : "-")}, {(winds.Any(w => w.Playing) ? Name_(wind) : "-")}, {voices.Count(v => v.Id != 0)} sounds around"; static string Name_(int id) => all?.sounds.TryGetValue(id, out var s) == true ? s.name : "?";
    static Area? Look(string key) => all is { } a && a.areas.TryGetValue(key, out var x) ? x : null;
    /// <summary>Music is big and only read when it is needed, away from the picture.</summary>
    async void Fetch(AudioStreamPlayer on, int id, Action<float> began)
    {
        if (all is null || !all.sounds.TryGetValue(id, out var s) || s.files.Length == 0) return; var from = s.files.Length > 1 ? s.files.Where(f => f != lastTrack).ToArray() : s.files; string file = from[GD.Randi() % from.Length], path = Main.Work + "sounds/" + file; if (!File.Exists(path)) return;
        fetching = true; try { var bytes = await Task.Run(() => File.ReadAllBytes(path)); if (!IsInstanceValid(this)) return; if (on == tune) lastTrack = file; on.Stream = file.EndsWith(".mp3") ? new AudioStreamMP3 { Data = bytes } : AudioStreamWav.LoadFromBuffer(bytes); on.VolumeDb = -60; on.Play(); on.StreamPaused = false; began(Math.Clamp(s.volume, .05f, 1)); } finally { fetching = false; }
    }
    AudioStream? Loop(string file)
    {
        if (loops.TryGetValue(file, out var s)) return s; string p = Main.Work + "sounds/" + file; if (!File.Exists(p)) return loops[file] = null; if (p.EndsWith(".mp3")) { var m = AudioStreamMP3.LoadFromFile(p); m.Loop = true; return loops[file] = m; }
        var w = AudioStreamWav.LoadFromFile(p); if (w is null) return loops[file] = null; w.LoopBegin = 0; w.LoopEnd = (int)(w.GetLength() * w.MixRate); w.LoopMode = AudioStreamWav.LoopModeEnum.Forward; return loops[file] = w;
    }
    static float Db(float v) => v <= .001f ? -80 : Mathf.LinearToDb(v);
    /// <summary>By the clock on the wall: the game's own time stands still in menus and at the title.</summary>
    public override void _Process(double delta)
    {
        if (all is null || Main.Has("--silent")) return; ulong now = Main.Now; float dt = Math.Min(.1f, (now - seen) / 1e6f); seen = now; clock += dt; if (Main.Has("--hear") && (int)(clock / 3) != (int)((clock - dt) / 3)) GD.Print($"[hear] {Now}"); bool title = G.Menu.Titled && (G.Match is null || G.Showing), outside = !title && G.Realm is { Dungeon: false }; string key = title ? "title" : outside ? G.Area.ToString() : G.Realm?.Name ?? ""; if (!title && G.Me is null) return;
        var a = Look(key); var zone = outside ? Look("3483") : null; int music = a?.music is > 0 and var m ? m : zone?.music ?? 0, blow = a?.wind is > 0 and var w ? w : zone?.wind ?? 0;
        // A place with a piece of its own plays it when somebody comes there, but not again too soon. The music waits for it.
        if (key != here) { here = key; if (a is { moment: > 0 } && !moment.Playing && !fetching && (!told.TryGetValue(a.moment, out double t) || clock - t > a.every * 60)) { told[a.moment] = clock; Fetch(moment, a.moment, v => momentLoud = v); } }
        bool first = moment.Playing; if (first) moment.VolumeDb = Db(momentLoud * Math.Min(1, moment.GetPlaybackPosition() / .6f + .05f));
        // One tune fades before the next begins, and between two of them only the wind is heard for a while.
        bool leaves = playing != music || first; share = Mathf.MoveToward(share, leaves ? 0 : 1, dt / (leaves ? 2.2f : 1.4f)); if (tune.Playing) { tune.VolumeDb = Db(tuneLoud * share); tune.StreamPaused = first && share <= .01f; if (playing != music && share <= .01f) { tune.Stop(); quiet = .6f; } }
        if (!tune.Playing && !first && !fetching) { if (playing != 0 && playing == music && quiet <= 0) quiet = title || G.Match is not null ? 1.5f : 12 + GD.Randf() * 20; playing = 0; quiet -= dt; if (quiet <= 0 && music != 0) { playing = music; share = 0; Fetch(tune, music, v => tuneLoud = v); } }
        if (blow != wind) { wind = blow; side = 1 - side; var on = winds[side]; if (blow != 0 && all.sounds[blow] is { files.Length: > 0 } s && Loop(s.files[0]) is { } air) { windLoud = s.volume; on.Stream = air; on.VolumeDb = -60; on.Play(); } else on.Stop(); }
        for (int i = 0; i < 2; i++) if (winds[i].Playing) { float v = Mathf.MoveToward(blew[i], i == side ? 1 : 0, dt / 2.5f); blew[i] = v; winds[i].VolumeDb = Db(v * windLoud); if (v <= 0) winds[i].Stop(); }
        if (title || !G.Ready || G.Match is not null) { foreach (var v in voices) v.Free_(); return; } wait -= dt; if (wait <= 0) { wait = .25f; Gather(); } foreach (var v in voices) v.Tick(dt); Idle(dt);
    }
    ulong seen; readonly float[] blew = new float[2]; float wait, stir = 4;

    // ───────────── what stands around ─────────────
    /// <summary>One thing that hums, crackles or flaps. It fades in when the hero comes near and out when they leave.</summary>
    sealed class Humming(AudioStreamPlayer3D p) { public int Id; public Vector3 At; public Node3D? On; public bool Wanted; float loud, share; public void Begin(int id, Sound s, AudioStream sound, Vector3 at, Node3D? on) { Id = id; At = at; On = on; loud = Math.Clamp(s.volume, .05f, 1); share = 0; p.Stream = sound; p.UnitSize = Math.Clamp(s.near + 5, 8, 60); p.MaxDistance = Reach(s) + 18; p.VolumeDb = -60; p.GlobalPosition = at; p.Play(GD.Randf() * (float)sound.GetLength() * .9f); } public void Free_() { Id = 0; On = null; p.Stop(); } public void Tick(float dt) { if (Id == 0) return; if (On is not null) { if (GodotObject.IsInstanceValid(On) && On.IsInsideTree()) At = On.GlobalPosition; else { On = null; Wanted = false; } } p.GlobalPosition = At; share = Mathf.MoveToward(share, Wanted ? 1 : 0, dt / .7f); p.VolumeDb = Db(loud * share); if (!Wanted && share <= 0) Free_(); } }
    static float Reach(Sound s) => Math.Clamp(s.far, 14, 90); const int Most = 14, Alike = 3; readonly List<Humming> voices = []; (int Id, float X, float Y, float Z)[] around = []; Vector2 looked = new(1e9f, 0); string land = "";
    void Gather()
    {
        while (voices.Count < Most) { var p = new AudioStreamPlayer3D { Bus = "World", MaxDb = 0, AttenuationFilterCutoffHz = 20500, PanningStrength = .8f, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off }; G.World.AddChild(p); voices.Add(new(p)); }
        var me = G.Me!.GlobalPosition; var (gx, gy, _) = G.Global(me); if (land != G.Realm.Name || looked.DistanceTo(new(gx, gy)) > 25) { if (land != G.Realm.Name) foreach (var v in voices) v.Free_(); land = G.Realm.Name; looked = new(gx, gy); around = !all!.spots.TryGetValue(land, out var list) ? [] : [.. list.Where(s => Math.Abs(s[1] - gx) < 130 && Math.Abs(s[2] - gy) < 130 && all.sounds.ContainsKey((int)s[0])).Select(s => ((int)s[0], s[1], s[2], s[3]))]; }
        var near = new List<(int Id, Vector3 At, Node3D? On, float Far)>(); foreach (var (id, x, y, z) in around) { var at = G.Local(x, y, z); float far = at.DistanceTo(me) / Reach(all!.sounds[id]); if (far < 1) near.Add((id, at, null, far)); }
        foreach (var f in G.Foes) if (!f.Rules.Dead && f.Shown && all!.who.TryGetValue(f.Display.ToString(), out var v) && v.hum != 0) { float far = f.GlobalPosition.DistanceTo(me) / Reach(all.sounds[v.hum]); if (far < 1) near.Add((v.hum, f.GlobalPosition, f, far)); }
        near.Sort((a, b) => a.Far.CompareTo(b.Far)); foreach (var v in voices) v.Wanted = false; var many = new Dictionary<int, int>(); int taken = 0;
        foreach (var n in near) { if (taken >= Most) break; int had = many.GetValueOrDefault(n.Id); if (had >= Alike) continue; many[n.Id] = had + 1; taken++; if (voices.FirstOrDefault(v => v.Id == n.Id && (n.On is not null ? v.On == n.On : v.On is null && v.At.DistanceSquaredTo(n.At) < .3f)) is { } old) { old.Wanted = true; continue; } if (voices.FirstOrDefault(v => v.Id == 0) is not { } free || all!.sounds[n.Id] is not { files.Length: > 0 } s || Loop(s.files[GD.Randi() % s.files.Length]) is not { } sound) continue; free.Begin(n.Id, s, sound, n.At, n.On); free.Wanted = true; }
    }

    // ───────────── those who live here ─────────────
    /// <summary>Now and then an animal near by lets itself be heard.</summary>
    void Idle(float dt) { stir -= dt; if (stir > 0) return; stir = 3 + GD.Randf() * 6; var me = G.Me!.GlobalPosition; var who = G.Foes.Where(f => !f.Rules.Dead && !f.Rules.Awake && f.Shown && f.GlobalPosition.DistanceTo(me) < 40 && all!.who.TryGetValue(f.Display.ToString(), out var v) && v.idle is { Length: > 0 }).ToArray(); if (who.Length == 0) return; var one = who[GD.Randi() % who.Length]; var calls = all!.who[one.Display.ToString()].idle!; Once(calls[GD.Randi() % calls.Length], one.GlobalPosition + Vector3.Up); }
    AudioStreamPlayer3D? mouth;
    void Once(int id, Vector3 at, float louder = 0) { if (all is null || !all.sounds.TryGetValue(id, out var s) || s.files.Length == 0 || Sounds.Load(s.files[GD.Randi() % s.files.Length]) is not { } sound) return; if (mouth is null) G.World.AddChild(mouth = new() { UnitSize = 14, MaxDistance = 70, AttenuationFilterCutoffHz = 20500, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off }); mouth.Stream = sound; mouth.VolumeDb = Db(Math.Clamp(s.volume, .05f, 1)) + louder; mouth.GlobalPosition = at; mouth.Play(); }
    /// <summary>A villager says hello or goodbye in their own voice. False when they have none.</summary>
    public bool Says(int display, bool hello, Vector3 at) { if (all is null || !all.who.TryGetValue(display.ToString(), out var v) || (hello ? v.hello : v.bye) <= 0) return false; Once(hello ? v.hello : v.bye, at + Vector3.Up * 1.7f, 4); return true; }
}
