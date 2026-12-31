using Arpg.Client.Vfx;
using Arpg.Client.World;
using Godot;
using Legends.Core;
namespace Legends;

/// <summary>The game: one place, one hero and whoever lives there. This file starts everything and runs the frame; the others hold the parts.</summary>
public partial class Game : Node
{
    public static Game It = null!; public WorldStreamer Land = null!; SubViewportContainer frame = null!; SubViewport view = null!; public Node3D World = null!; public Camera3D Eye = null!; ShaderMaterial few = null!; public Godot.Environment Air = null!; public Hud Hud = null!; public HeroBody Me = null!; public readonly List<FoeBody> Foes = []; public Place Place = null!; ColorRect curtain = null!; Label note = null!; /* what one sees while a place is being loaded */ TextureRect scene = null!;
    public new bool Ready { get; private set; } public bool Paused; public static bool Rough; /// <summary>Whether a line on the screen says what the next press would do.</summary>
    public static bool Guide = true; public float Clock; public Menu Menu = null!; CanvasLayer layer = null!; Vector2 anchor; static readonly string settings = ProjectSettings.GlobalizePath("user://settings.txt");
    public Vector3 Local(float x, float y, float z) => new(Land.MapCorner - y - anchor.X, z, Land.MapCorner - x - anchor.Y);
    public Vector3 Pack(Vector3 p) => new(p.X + anchor.X, p.Y, p.Z + anchor.Y);

    /// <summary>The light of a place: a low red sun behind smoke outside, fire and shadow within.</summary>
    void Daylight(Realm r)
    {
        void Set(string k, Variant v) => RenderingServer.GlobalShaderParameterSet(k, v); bool under = r.Name == "bloodfurnace"; Set("wow_ambient", under ? new Vector3(.40f, .36f, .36f) : new Vector3(.60f, .47f, .46f)); Set("wow_diffuse", under ? new Vector3(.62f, .46f, .36f) : new Vector3(.98f, .68f, .46f)); Set("wow_sun", new Vector3(-.52f, .66f, .54f).Normalized()); Set("wow_fog", under ? new Vector3(.09f, .06f, .05f) : new Vector3(.40f, .20f, .15f)); Set("wow_cut_bypass", true); Set("wow_dungeon_light", under ? 1f : 0f); Set("wow_fog_start", under ? 40f : 110f); Set("wow_fog_end", under ? 200f : r.View - 20);
        sky.SkyHorizonColor = sky.GroundHorizonColor = r.Sky; sky.SkyTopColor = under ? new(.03f, .02f, .02f) : new(.10f, .05f, .09f);
    }
    readonly ProceduralSkyMaterial sky = new() { SkyTopColor = new(.10f, .05f, .09f), GroundBottomColor = new(.10f, .05f, .05f), SkyCurve = .22f, SunAngleMax = 0 };
    public override void _ExitTree() { Fx.ReleaseRelics(); Cast.Release(); }
    public override async void _Ready()
    {
        It = this; ProcessPriority = -10; Load(); GetWindow().Title = "MSUI: Smazeroth"; if (Main.Has("--ps1")) Rough = true; if (Main.Has("--guide")) Guide = true; VanillaWorldMaterials.Initialize(); RegionScene.TerrainShaderPath = "res://shaders/alpha_terrain_splat.gdshader";
        frame = new() { Stretch = true, TextureFilter = CanvasItem.TextureFilterEnum.Nearest, MouseFilter = Control.MouseFilterEnum.Ignore }; frame.SetAnchorsPreset(Control.LayoutPreset.FullRect); AddChild(frame); view = new() { OwnWorld3D = true, AudioListenerEnable3D = true, Msaa3D = Viewport.Msaa.Msaa4X, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.On }; frame.AddChild(view); view.AddChild(World = new Node3D()); few = new() { Shader = GD.Load<Shader>("res://shaders/ps1.gdshader") };
        layer = new CanvasLayer(); AddChild(layer); Hud = new Hud { MouseFilter = Control.MouseFilterEnum.Ignore }; Hud.SetAnchorsPreset(Control.LayoutPreset.FullRect); layer.AddChild(Hud); layer.AddChild(Menu = new Menu()); curtain = new() { Color = Colors.Black, MouseFilter = Control.MouseFilterEnum.Ignore }; curtain.SetAnchorsPreset(Control.LayoutPreset.FullRect); layer.AddChild(curtain); note = new() { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Text = "Smazeroth" }; note.SetAnchorsPreset(Control.LayoutPreset.FullRect); note.AddThemeFontOverride("font", Hud.Letters); note.AddThemeFontSizeOverride("font_size", 34); scene = new() { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered, MouseFilter = Control.MouseFilterEnum.Ignore, Modulate = new(.62f, .60f, .60f), TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps }; scene.SetAnchorsPreset(Control.LayoutPreset.FullRect); curtain.AddChild(scene); note.AddThemeConstantOverride("outline_size", 12); note.AddThemeColorOverride("font_outline_color", new(.05f, .02f, .01f)); curtain.AddChild(note);
        World.AddChild(new WorldEnvironment { Environment = Air = new() { BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = sky }, AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = Colors.White, AmbientLightEnergy = 1 } }); VfxEnvironment.Apply(Air); World.AddChild(Eye = new Camera3D { Near = .15f, Far = 480, Fov = Wide, Current = true, PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off });
        try
        {
            await Task.WhenAll(Cast.Prepare(), Wow.Prepare(), Sounds.Prepare(), Soundscape.Prepare()); AddChild(Heard = new()); Fit(); GetWindow().SizeChanged += Fit; if (Main.Trying) { string cls = Main.Value("--hero") ?? "Warrior"; var life = Main.Has("--saved") ? Saves.Open(SaveFolder, 1) ?? Calling.New(cls, "Hero") : Calling.New(cls, "Hero", Main.Value("--race"), Main.Value("--sex") ?? "Male"); if (Main.Value("--try") is "duel" or "greats" or "fightmenu" or "campaign" or "bosses" or "menupad") { Try(Main.Value("--try")!); return; } if (Main.Value("--level") is { } lv) life.Level = int.Parse(lv); await Begin(life, 1, Main.Value("--realm"), Main.Value("--at")); if (Main.Value("--try") is { } script) Try(script); } else { note.Text = ""; Menu.Front(); await Fade(0, .5f); }
        }
        catch (Exception ex) { note.Text = "The game could not be loaded.\n" + ex.Message; GD.PrintErr(ex.ToString()); if (Main.Trying) GetTree().Quit(1); }
    }
    /// <summary>A hero steps into the world: a new one at the portal, an old one where it was left.</summary>
    public async Task Begin(Life life, int slot, string? realm = null, string? where = null)
    {
        Ready = false; Slot = slot; await Fade(1, .2f); note.Text = Realm.All.TryGetValue(realm ?? life.Map, out var known) ? known.Title : "Hellfire Peninsula"; await Frame(); await Frame(); var r = known ?? Realm.All["hellfire"]; float[] at = where is { } w ? [.. w.Split(',').Select(float.Parse)] : realm is null && life.At is { Length: 4 } old ? old : [.. r.Start, r.Turn + Mathf.Pi];
        if (Me is not null) { Place?.Clear(this); Me.QueueFree(); } Me = new HeroBody(life, Vector3.Zero, at.Length > 3 ? at[3] : 0); World.AddChild(Me); Learn(life); Study(); Realm = Realm.All.Values.First(x => x != r); Place = null!; await Enter(r.Name, at[0], at[1], at[2], at.Length > 3 ? at[3] : r.Turn + Mathf.Pi); await Rehearse(); FindMarks(); Capture(true); note.Text = ""; Hud.Fresh(); _ = Lift(.8f);
    }
    async Task Arrive(Vector3 here) { double waited = 0; ulong began = Time.GetTicksMsec(); while (!Land.IsReady(here) || !Land.SpawnReady) { Land.UpdateAround(here); await Frame(); waited = (Time.GetTicksMsec() - began) / 1000.0; if (waited > 120) throw new TimeoutException($"The ground never arrived. Loaded {Land.LoadedCount}, waiting for {Land.PendingCount}, ground {Land.IsReady(here)}, buildings {Land.SpawnReady}. {Land.FailureAt(here)}"); } await Physics(); await Physics(); // The ground nearest to where the hero should stand. A height from a list can be a little off, or a lot.
        float? ground = Floor(here + Vector3.Up * 2, 12) ?? Floor(here + Vector3.Up * 14, 40) ?? Floor(here + Vector3.Up * 400, 900); if (ground is { } y) Me.Put(new(here.X, y + .05f, here.Z)); Land.PrioritizeSpawn = false; GD.Print($"[world] ready after {waited:F1} s"); }
    public async Task Frame() => await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); public async Task Physics() => await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
    public async Task Sleep(double s) { double end = Clock + s; while (Clock < end) await Frame(); }
    async Task Lift(float t) { await Fade(0, t); } public async Task Fade(float to, float t) { /* Backstage the curtain must not fall, but it may always rise: the title asks for that while its fight is still being loaded. */ if (Backstage && to > 0) return; var tw = CreateTween().SetIgnoreTimeScale(); tw.TweenProperty(curtain, "modulate:a", to, t); await ToSignal(tw, Tween.SignalName.Finished); }

    // ───────────── looks ─────────────
    /// <summary>Two looks: sharp, or like a PlayStation game with 270 lines and few colours. The writing over the picture stays sharp in both.</summary>
    void Fit() { frame.StretchShrink = Rough ? Math.Max(1, Mathf.RoundToInt(GetWindow().Size.Y / 270f)) : 1; frame.Material = Rough ? few : null; view.Msaa3D = Rough || Smooth == 0 ? Viewport.Msaa.Disabled : Smooth == 2 ? Viewport.Msaa.Msaa2X : Viewport.Msaa.Msaa4X; view.Scaling3DScale = Rough ? 1 : Sharpness; if (!Main.Trying) DisplayServer.WindowSetVsyncMode(Steady ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled); }
    /// <summary>How many points are drawn for each one on the screen, how many looks each edge gets, and whether the picture waits for the screen.</summary>
    public static float Sharpness = 1; public static int Smooth = 4; public static bool Steady = true; public void Refit() => Fit();
    public float Shrink => frame.StretchShrink;
    void Load() { if (!File.Exists(settings) || Main.Trying) return; foreach (var l in File.ReadAllLines(settings)) { var p = l.Split('='); if (p[0] == "ps1") Rough = true; else if (p.Length == 2 && float.TryParse(p[1], out float v)) switch (p[0]) { case "strings": Guide = v > 0; break; case "slowly": Slowly = v > 0; break; case "voices": Voices = v; break; case "music": Soundscape.Music = v; break; case "world": Soundscape.World = v; break; case "sound": Volume(v); break; case "mouse": MouseSpeed = v; break; case "shake": Shaking = v; break; case "full": Full(v > 0); break; case "flip": Flip = v > 0; break; case "sharp": Sharpness = Math.Clamp(v, .5f, 2); break; case "smooth": Smooth = (int)v; break; case "steady": Steady = v > 0; break; } } }
    public Soundscape Heard = null!; public float Loud { get; private set; } = 1; public static float MouseSpeed = 1, Shaking = 1; public static bool Flip; public void Volume(float v) { Loud = v; AudioServer.SetBusVolumeDb(0, v <= .01f ? -80 : Mathf.LinearToDb(v)); } public bool IsFull => GetWindow().Mode is Window.ModeEnum.Fullscreen or Window.ModeEnum.ExclusiveFullscreen; public void Full(bool on) => GetWindow().Mode = on ? Window.ModeEnum.Fullscreen : Window.ModeEnum.Maximized;
    public void Save() { if (!Main.Trying) File.WriteAllLines(settings, new[] { Rough ? "ps1" : "", $"sound={Loud:0.##}", $"mouse={MouseSpeed:0.##}", $"shake={Shaking:0.##}", $"full={(IsFull ? 1 : 0)}", $"flip={(Flip ? 1 : 0)}", $"strings={(Guide ? 1 : 0)}", $"slowly={(Slowly ? 1 : 0)}", $"voices={Voices:0.##}", $"music={Soundscape.Music:0.##}", $"world={Soundscape.World:0.##}", $"sharp={Sharpness:0.##}", $"smooth={Smooth}", $"steady={(Steady ? 1 : 0)}" }.Where(l => l != "")); }
    public void SwitchLook() { Rough = !Rough; Fit(); Save(); Tell(Rough ? "PS1 look" : "Sharp look"); }
    public void Tell(string t, float time = 2.2f) => Hud.Tell(t, time);
    readonly HashSet<string> rehearsed = [];
    /// <summary>Everything that a string can end in is drawn once behind the curtain. Otherwise the first big blow would stall the game while its surfaces are made ready.</summary>
    async Task Rehearse()
    {
        if (!rehearsed.Add(Me.Rules.Class)) return; await Wow.Ready(Me.Rules.Skills.SelectMany(s => Wow.Parts(s.Name, .8f))); var at = Me.GlobalPosition + Me.Ahead * 3; Me.Rehearse(); Fx.Smash(at, 4, Colors.White); Fx.Gather(() => at, Colors.White, .3f); Fx.Rammed(Me, at); foreach (var s in Me.Rules.Skills.DistinctBy(s => s.Name)) { Fx.Spell(Me.Rig, s.Name, at, 0); Fx.Burst(s.Name, at + Vector3.Up, 1); Fx.Show(Me, s, null, at); Fx.Arrive(s.Name, at + Vector3.Up, 2); await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); }
        for (int i = 0; i < 24; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); foreach (var n in World.GetChildren()) if (n is Scar or Clod or Mote or WowFx or Arpg.Client.Vfx.VfxNode) n.QueueFree();
    }
    void Study() => _ = Wow.Ready(Skills.Of(Me.Rules.Class).SelectMany(s => Wow.Parts(s.Name, .8f)).Concat(Wow.Warm).Concat(new[] { "Arcane Missiles", "Shadow Bolt", "Scorch", "Rain of Fire", "Fear", "Heal", "Heroic Strike", "Mortal Wound", "Surge", "Retaliation", "Enrage", "Battle Shout", "Cleave" }.SelectMany(n => Wow.Parts(n, .8f))));

    // ───────────── the frame ─────────────
    /// <summary>For test runs: the world runs this many times as fast.</summary>
    public static float Fast = 1; float slow, slowTo = 1; ulong before;
    /// <summary>Time stands almost still for a moment, so that a blow has weight.</summary>
    public void Freeze(float seconds, float to = .06f) { if (seconds > slow) { slow = seconds; slowTo = to; } }
    /// <summary>Slow motion for a finishing blow, now and then, so that one gets to see it. Never twice in a short time.</summary>
    public static bool Slowly = true; /// <summary>How loud the hero speaks.</summary>
    public static float Voices = 1; const float Chance = .16f, Rare = 5; double grandNext; float grandLeft, grandLong; public Vector3 GrandAt; /// <summary>How much of it is on at the moment, from 0 to 1. The camera leans in by it.</summary>
    public float Grandly { get; private set; } readonly Random fate = new(); public int Grands { get; private set; }
    public bool Rolls() => Slowly && Real > grandNext && fate.NextSingle() < (Main.Has("--grand") ? 1 : Chance);
    public void Grand(Vector3 at, float seconds, bool sure = false) { if (!Slowly || Fast > 1 || grandLeft > 0 || Real < grandNext && !(sure && Real > grandNext - Rare + 2)) return; grandLeft = grandLong = seconds; GrandAt = at; grandNext = Real + Rare + seconds; Grands++; Sounds.Play("glint", at, -4); }
    public override void _Process(double delta)
    {
        ulong now = Main.Now; float real = Math.Min(.1f, (now - before) / 1e6f); before = now; if (Match is not null && Ready) { Fighting((float)delta, real); return; } if (slow > 0) { slow -= real; Engine.TimeScale = slow > 0 ? slowTo * Fast : Fast; } else if (grandLeft > 0 && !Paused) { grandLeft -= real; float left = Math.Max(0, grandLeft); Engine.TimeScale = Fast * (left > .22f ? .17f : Mathf.Lerp(1, .17f, left / .22f)); } else Engine.TimeScale = Paused ? 0 : Fast; Grandly = Mathf.MoveToward(Grandly, grandLeft > .18f ? 1 : 0, real * (grandLeft > .18f ? 9 : 3.2f)); AudioServer.PlaybackSpeedScale = 1 - .38f * Grandly; Clock += (float)delta; RenderingServer.GlobalShaderParameterSet("wow_stream_time", (Main.Now / 1000) / 1000f); FxLights.Update((float)delta); VanillaWorldMaterials.CollectRetired(48, 192); if (!Ready) return;
        Land.UpdateAround(Me.GlobalPosition); Look(real); Place.Wake(this); if (!Paused) Live((float)delta);
    }
    public override void _PhysicsProcess(double delta) { if (!Ready || Paused || Match is not null) return; Crowd((float)delta); }

    /// <summary>Gives turns to swing. Whoever is nearest goes first; the others circle.</summary>
    void Crowd(float dt)
    {
        var near = Foes.Where(f => f.Rules.Awake).OrderBy(f => f.GlobalPosition.DistanceSquaredTo(Me.GlobalPosition)).ToArray(); int turns = Tune.Swinging; foreach (var f in near.Where(f => f.Rules.Swinger && f.Rules.Mood is Mood.Telling or Mood.Resting)) turns--; foreach (var f in near) { bool busy = f.Rules.Mood is Mood.Telling or Mood.Resting; if (!busy) { f.Rules.Swinger = f.Rules.Breed.Boss || turns > 0; if (f.Rules.Swinger && !f.Rules.Breed.Boss && f.Rules.Breed.Keep == 0) turns--; } }
        for (int i = 0; i < near.Length; i++) for (int k = i + 1; k < near.Length; k++) { var d = near[k].GlobalPosition - near[i].GlobalPosition; d.Y = 0; float want = (near[i].Wide + near[k].Wide) * .5f + .35f, far = d.Length(); if (far > want || far < .001f) continue; var push = d / far * (want - far) * 3.5f; near[k].Shove(push); near[i].Shove(-push); }
    }

    // ───────────── ground and sight ─────────────
    public const uint Solid = RegionScene.TerrainLayer | RegionScene.WorldLayer;
    public (Vector3 At, Vector3 Normal)? Ray(Vector3 a, Vector3 b) { using var q = PhysicsRayQueryParameters3D.Create(a, b, Solid); using var hit = World.GetWorld3D().DirectSpaceState.IntersectRay(q); return hit.Count == 0 ? null : ((Vector3)hit["position"], (Vector3)hit["normal"]); }
    public float? Floor(Vector3 from, float down = 8) => Ray(from, from + Vector3.Down * down)?.At.Y; public bool Sees(Vector3 a, Vector3 b) => Ray(a, b) is null;

    /// <summary>The way around whatever stands between: straight on if that is free, otherwise the nearest free side, and then that side for a while.</summary>
    public static Vector3 Around(CharacterBody3D body, Vector3 want, ref float side, ref float left, float dt)
    {
        float fast = want.Length(); if (fast < .3f) return want; left -= dt; var way = want / fast; var at = body.GlobalTransform; at.Origin += Vector3.Up * .5f; bool Free(float a) => !body.TestMove(at, way.Rotated(Vector3.Up, a) * 1.6f); if (left <= 0 && Free(0)) return want; float first = left > 0 && side != 0 ? side : GD.Randf() < .5f ? 1 : -1; foreach (float s in new[] { first, -first }) foreach (float a in new[] { .6f, 1.1f, 1.6f, 2.1f }) if (Free(a * s)) { side = s; if (left <= 0) left = .7f; return want.Rotated(Vector3.Up, a * s); } return want;
    }
}
