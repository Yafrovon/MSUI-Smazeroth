using Arpg.Client.Vfx;
using Arpg.Client.World;
using Godot;
namespace Legends;

/// <summary>Somebody whom a moment is meant for. They stand there, are struck, fly and fall.</summary>
public sealed class Victim
{
    /// <summary>In a fight every one of them is the one opponent. The rules move and strike that one; the script only says how they look.</summary>
    public Fighter? Real; Rig own = null!; public Rig Body { get => Real is { } r ? r.Caught ? r.Rig : r.Straw : own; set => own = value; } public Node3D Hold = new(); public Vector3 Home; Vector3 way, spin, turned; float floor; public bool Flying, Lies; public float Tall => Real?.Tall ?? Body.Tall; Func<float, Vector3>? led; float ledFor, ledAt; Vector3 seen; /* What still fades away may ask when the place itself is gone. */ public Vector3 At => GodotObject.IsInstanceValid(Hold) && Hold.IsInsideTree() ? seen = Hold.GlobalPosition : seen; public Vector3 Chest => At + Hold.Basis * (Vector3.Up * Tall * .55f); Stance? held; float heldTo, heldNow;
    /// <summary>Tells what a script does to whom. For the dry run that finds out when and where a moment strikes.</summary>
    public static Action<Victim, string, Vector3>? Heard;
    public void Hit(string clip = "CombatWound") { if (Real is not null) return; Heard?.Invoke(this, "hit", default); if (!Lies) { Body.Strike([clip, "CombatWound"], .05f, .55f); Body.Flash(.7f); Body.Shake(.5f); } }
    /// <summary>Through the air: a direction in yards a second, turning on the way.</summary>
    public void Fling(Vector3 v, Vector3 turn = default) { if (Real is not null) return; Heard?.Invoke(this, "fling", v); way = v; spin = turn; Flying = true; led = null; Free(); Body.Flash(.8f); if (!Lies) { Body.Stop(); Body.Go(Body.Has("Knockdown") ? "Knockdown" : "CombatWound", 1); } }
    public void Fall() { if (Real is not null) return; Heard?.Invoke(this, "fall", default); if (Lies) return; Lies = true; Body.Stop(); Body.Strike(["Death"], .1f, 60, true); Body.Go("Death"); }
    /// <summary>Moved by something else: `path` gives the place for a time between 0 and 1.</summary>
    public void Led(float time, Func<float, Vector3> path) { if (Real is not null) return; Heard?.Invoke(this, $"led {time:0.00} to", path(1)); led = path; ledFor = time; ledAt = 0; Flying = false; }
    public void Pose(string line, float time) { if (Real is { } r) { r.Posing(Stance.Rest.With(line), time); return; } Heard?.Invoke(this, $"pose {time:0.00}", default); held = Stance.Rest.With(line); heldTo = time; heldNow = 0; } public void Free() { if (Real is not null) return; held = null; Body.Posed(Stance.Rest, 0); } public void Freeze(bool on) { if (Real is { } r) { r.Stiff = on && r.Caught; return; } Body.ProcessMode = on ? Node.ProcessModeEnum.Disabled : Node.ProcessModeEnum.Inherit; } public void Gone() { if (Real is null) Body.Fade(); }
    public void Tick(float dt)
    {
        if (Real is not null) return; if (held is { } h) { heldNow += dt; Body.Posed(h, Math.Clamp(heldNow / .18f, 0, 1) * Math.Clamp((heldTo - heldNow) / .2f, 0, 1)); if (heldNow > heldTo) Free(); } if (led is { } l) { ledAt += dt; Hold.GlobalPosition = l(Math.Min(1, ledAt / ledFor)); if (ledAt >= ledFor) { led = null; if (Hold.GlobalPosition.Y > Home.Y + .3f) Flying = true; } return; }
        if (!Flying) return; way.Y -= 24 * dt; Hold.GlobalPosition += way * dt; turned += spin * dt; Hold.Basis = Basis.FromEuler(turned); if (Hold.GlobalPosition.Y <= Home.Y && way.Y < 0) { Hold.GlobalPosition = Hold.GlobalPosition with { Y = Home.Y }; Flying = false; Hold.Basis = Basis.Identity; Fx.Dust(Hold.GlobalPosition, 2.2f); Lies = false; Fall(); }
    }
}

/// <summary>One big moment: postures in time, a camera of its own, those it strikes, and what is seen and heard with it.</summary>
public sealed partial class Moment(string cls, string name, float time, string clip, string foes, string poses, string camera, Action<Moment> script)
{
    public readonly string Class = cls, Name = name; public readonly float Long = time; readonly List<(float T, char E, Stance S)> keys = []; readonly List<(float T, float[] V)> cams = []; readonly List<(float T, Action Do)> does = []; int next; readonly List<(float From, float To, Action<float> Do)> during = [];
    public Rig Me = null!; Node3D mover = null!; public Vector3 At; public float Yaw, Clock; public readonly List<Victim> Foes = []; public Stance Now; float shake; public float Slow = 1; float slowLeft; public CharacterInstance[] Bodies = [];
    static Game G => Game.It; public Vector3 Ahead => new(Mathf.Sin(Yaw), 0, Mathf.Cos(Yaw)); public Vector3 Right => new(-Mathf.Cos(Yaw), 0, Mathf.Sin(Yaw));
    /// <summary>A place on the stage in yards: right, up and ahead of where the hero began.</summary>
    public Vector3 P(float r, float u, float f) => run is { } q ? ring!.At(q.P(r, f), u) : At + Right * r + Vector3.Up * u + Ahead * f; public Vector3 D(Vector3 v) => Right * v.X + Vector3.Up * v.Y + Ahead * v.Z;
    /// <summary>How many yards ahead there is room before a wall or a pillar.</summary>
    public float Clear(float most) => ring is { } g && run is { } q ? most * g.Bout.Stage.Reach(q.At, q.P(0, most), .3f) : most;
    public Vector3 Hand => Me.Hand; public Vector3 Off => (Me.Socket(21) ?? Me.Socket(2)) is { } n && n.IsInsideTree() ? n.GlobalPosition : Hand; public Vector3 Way => (mover.Basis * D(Now.Along)).Normalized(); public Vector3 Body => mover.GlobalPosition + Vector3.Up * Me.Tall * .55f; public Vector3 Feet => mover.GlobalPosition; /// <summary>A place on the hero's own body, wherever it has turned: right, up and ahead in yards.</summary>
    public Vector3 On_(float r, float u, float f) => mover.GlobalTransform * D(new(r, u, f)); public Vector3 Front => (mover.Basis * Ahead).Normalized(); public Vector3 Extra; public Basis Turned => mover.Basis * new Basis(Vector3.Up, Yaw); Trail blade = null!; Sheath glow = null!;
    /// <summary>The light behind the hero's own weapon, and the light around it.</summary>
    public void Blade(float from, float to, Color? c = null) => On(from, () => blade.Swing(0, to - from, true, c)); public void Glow(float when, float time, Color c, float build = 0) => On(when, () => glow.Light(c, time, build));
    public Victim Foe => Foes[0]; public void On(float t, Action what) => does.Add((t, what)); /// <summary>Every frame from one time to another, with how far it has come.</summary>
    public void While(float from, float to, Action<float> what) => during.Add((from, to, what)); /// <summary>True on every `n`th beat of thirty a second, so that a film with twice as many pictures does not have twice as many sparks.</summary>
    public bool Nth(int n) => beat != before && beat % n == 0; int beat, before; public void Shake(float a) { if (ring is { } g) g.Shake(a * .75f); else shake = Math.Max(shake, a); } /// <summary>In a fight only a blow that lands slows the time, and that is for the fight to say.</summary>
    public void Slowly(float time, float pace = .22f) { if (ring is not null) return; slowLeft = time; Slow = pace; }
    public void Say(string what, float louder = 0) { string who = $"voice/{Who.Race}-{Who.Sex}/".ToLowerInvariant().Replace(' ', '-'); /* Not every people has a great shout. */ Sounds.Play(Sounds.Has(who + what) ? who + what : who + "attack", Body, louder); } public void Sound(string key, float louder = 0) => Sounds.Play(key, Body, louder);
    /// <summary>Both hands are needed for something else: weapons and shield go onto the back, and with `false` into the hands again.</summary>
    public void Bare(bool on = true) { if (by is { } b) { if (!loosed) b.Bare(on); } else Me.Stow(on); }
    /// <summary>For a while somebody else stands where the hero stood. In a fight they are back at once when it is broken off.</summary>
    public void Hide(float from, float to) { While(from, to, _ => { if (by is { } b) { if (!loosed) b.Hide_(.09f); } else Me.Visible = false; }); On(to, () => { if (by is null) Me.Visible = true; }); }
    static float Num(string s) => float.Parse(s, System.Globalization.CultureInfo.InvariantCulture);
    void Read()
    {
        var s = Stance.Rest; foreach (var line in poses.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)) { var w = line.Split(' ', 3, StringSplitOptions.RemoveEmptyEntries); s = s.With(w.Length > 2 ? w[2] : ""); keys.Add((Num(w[0]), w[1][0], s)); } foreach (var line in camera.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)) { var v = line.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Num).ToArray(); cams.Add((v[0], v[1..])); }
    }
    public void Begin(Vector3 at, float yaw)
    {
        At = at; Yaw = yaw; Read();
        G.World.AddChild(mover = new() { Position = at, PhysicsInterpolationMode = Node.PhysicsInterpolationModeEnum.Off }); mover.AddChild(Me = new Rig(Cast.Hero(Who)) { Yaw = yaw }); Me.AddChild(Round.Shadow(1.5f)); mover.AddChild(blade = new Trail(Me)); blade.Fit(1); mover.AddChild(glow = new Sheath(Me)); Callable.From(glow.Fit).CallDeferred(); Me.Go(Me.First([clip, "Stand"])!);
        foreach (var one in foes.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)) { var w = one.Split(' '); if (Cast.Creature(int.Parse(w[0]), []) is not { } body) { GD.Print($"[moment] {Name}: no body {w[0]}"); continue; } var p = P(Num(w[1]), 0, Num(w[2])); if (G.Floor(p + Vector3.Up * 2, 6) is { } y) p.Y = y; var v = new Victim { Body = new Rig(body), Home = p }; v.Hold.Position = p; v.Hold.PhysicsInterpolationMode = Node.PhysicsInterpolationModeEnum.Off; G.World.AddChild(v.Hold); v.Hold.AddChild(v.Body); var d = at - p; v.Body.Yaw = Mathf.Atan2(d.X, d.Z); v.Body.AddChild(Round.Shadow(1.6f)); if (w.Length > 3) v.Body.Scale = Vector3.One * Num(w[3]); v.Body.Go(v.Body.First(["Ready2H", "Ready1H", "ReadyUnarmed", "Stand"])!); Foes.Add(v); }
        script(this); does.Sort((a, b) => a.T.CompareTo(b.T)); Look(0);
    }
    static float Eased(char e, float k) => e switch { 'i' => k * k * k, 'o' => 1 - MathF.Pow(1 - k, 3), 'l' => k, 'q' => 1 - MathF.Pow(1 - k, 6), 'b' => 1 + 2.4f * MathF.Pow(k - 1, 3) + 1.4f * (k - 1) * (k - 1), _ => k * k * (3 - 2 * k) };
    Stance Pose(float t) { if (t <= keys[0].T) return keys[0].S; for (int i = 1; i < keys.Count; i++) if (t < keys[i].T) return Stance.Between(keys[i - 1].S, keys[i].S, Eased(keys[i].E, (t - keys[i - 1].T) / Math.Max(.001f, keys[i].T - keys[i - 1].T))); return keys[^1].S; }
    /// <summary>One step. False when it is over.</summary>
    public bool Tick(float dt)
    {
        if (slowLeft > 0) { slowLeft -= dt; if (slowLeft <= 0) Slow = 1; } Clock += dt; before = beat; beat = (int)(Clock * 30); while (next < does.Count && does[next].T <= Clock) does[next++].Do(); Now = Pose(Clock); Me.Posed(Now, Math.Min(Math.Clamp(Clock / .12f + .15f, 0, 1), 1)); foreach (var (from, to, what) in during) if (Clock >= from && Clock < to) what((Clock - from) / (to - from));
        var turn = new Basis(Vector3.Up, -Mathf.DegToRad(Now.Spin.Y)) * new Basis(Right, -Mathf.DegToRad(Now.Spin.X)) * new Basis(Ahead, Mathf.DegToRad(Now.Spin.Z)); var hip = Vector3.Up * Me.Tall * .52f; mover.Basis = turn; mover.Position = At + D(Now.Go + Extra) + hip - turn * hip; foreach (var f in Foes) f.Tick(dt); Look(dt); return Clock < Long;
    }
    /// <summary>What its own camera wants at this moment.</summary>
    public float[] Seen { get { if (Clock <= cams[0].T) return cams[0].V; for (int i = 1; i < cams.Count; i++) if (Clock < cams[i].T) { float k = Eased('s', (Clock - cams[i - 1].T) / Math.Max(.001f, cams[i].T - cams[i - 1].T)); var a = cams[i - 1].V; var b = cams[i].V; return [.. a.Zip(b, (x, y) => Mathf.Lerp(x, y, k))]; } return cams[^1].V; } }
    /// <summary>The camera, for each time: round the hero (0 is behind, 90 to their right, 180 before them), down, how far, how high it looks, how far ahead, how wide.</summary>
    void Look(float dt)
    {
        var v = Seen;
        shake = Math.Max(0, shake - dt * 1.9f); float round = Mathf.DegToRad(v[0]), down = Mathf.DegToRad(v[1]); var back = (-Ahead * Mathf.Cos(round) + Right * Mathf.Sin(round)) * Mathf.Cos(down) + Vector3.Up * Mathf.Sin(down); var see = At + Vector3.Up * v[3] + Ahead * v[4]; float t = Clock * 9; var off = new Vector3(Mathf.Sin(t * 7.1f), Mathf.Sin(t * 8.3f + 1), Mathf.Sin(t * 6.4f + 2)) * shake * shake * .35f; var eye = see + back * v[2]; if (G.Floor(eye + Vector3.Up * 4, 12) is { } y && eye.Y < y + .35f) eye.Y = y + .35f; if (Main.Has("--near")) { float to = Mathf.DegToRad(38); see = mover.Position + Vector3.Up * 1.15f; eye = see + (-Ahead * Mathf.Cos(to) + Right * Mathf.Sin(to)) * 5.2f + Vector3.Up * .5f; off = default; v = [0, 0, 0, 0, 0, 40]; } G.Eye.Fov = v.Length > 5 ? v[5] : 46; G.Eye.LookAtFromPosition(eye + off, see + off * .5f);
    }
    public void End() { foreach (var n in G.World.GetChildren()) if (n is VfxNode or Fx.Cord) n.QueueFree(); FxLights.Clear(); mover.QueueFree(); foreach (var f in Foes) f.Hold.QueueFree(); }
}
