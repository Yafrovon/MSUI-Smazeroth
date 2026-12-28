using Godot;
using Legends.Core;
namespace Legends;

/// <summary>
/// A bombing flight. The hero sits on a gryphon or wyvern that circles over a piece of land. Left and right leans it over, the attack key drops a bomb onto the ring that runs along the ground. It goes home when the work is done or when the hero has had enough.
/// </summary>
public partial class Game
{
    sealed class Flight { public required Errand What; public Vector3 Mid; public float Wide, Turn, Aside, High, Wait, Home = -1; public Rig? Wings; public MeshInstance3D? Ring; public Vector3? Aim; public required (string Realm, float X, float Y, float Z) Back; }
    Flight? flight; public bool Aloft => flight is not null; const float Soar = 21, Height = 30, Blast = 9;
    async void Sortie(Errand e)
    {
        if (!Ready || flight is not null) return; var (x, y, z) = Global(Me.GlobalPosition); await Fade(1, .3f); note.Text = "Hold on tight"; var f = new Flight { What = e, Wide = e.Wide, Back = ("hellfire", x, y, z) };
        try { await Enter("hellfire", e.X + e.Wide, e.Y, e.Z, 0); } catch (Exception x2) { GD.PrintErr(x2.ToString()); await Enter("hellfire", x, y, z, 0); note.Text = ""; await Fade(0, .3f); return; }
        f.Mid = Local(e.X, e.Y, e.Z); f.High = f.Mid.Y + Height; f.Turn = Mathf.Atan2(Me.GlobalPosition.Z - f.Mid.Z, Me.GlobalPosition.X - f.Mid.X); int look = Life.Race is "Orc" or "Troll" or "Tauren" or "Undead" or "Blood Elf" ? 18712 : 18736; if (Cast.Creature(look, []) is { } a) { f.Wings = new Rig(a); World.AddChild(f.Wings); f.Wings.Go(f.Wings.First(["Fly", "FlyRun", "Run", "Stand"])!); } World.AddChild(f.Ring = Round.Mark(1, new(Blast * 2, 7, Blast * 2), new(1, .72f, .25f, .8f))); f.Ring.Visible = false; flight = f; Me.Rules.Aside = Key_; Me.Carry(true); Glide(0); pitch = Mathf.DegToRad(34); turn = Me.Yaw + Mathf.Pi; wish = 15; Look(1, true); note.Text = ""; Hud.Place(e.Prompt.Contains("shelf") ? "The Abyssal Shelf" : "The gateways"); Tell(pad ? "X drops a bomb, B flies home" : "The left mouse button drops a bomb, E flies home", 5); await Fade(0, .4f);
    }
    void Key_(string key) { if (key is "L" or "H" or "0") Bomb(); }
    void Bomb()
    {
        if (flight is not { Wait: <= 0, Aim: { } at } f) return; f.Wait = .42f; var from = Me.GlobalPosition + Vector3.Down; float time = .75f; Sounds.Play("shoot", from, 0); World.AddChild(new Bolt(false, from, (at - from).Normalized(), from.DistanceTo(at) / time, 120, .001f, "Fireball", School.Fire, null, null));
        GetTree().CreateTimer(time, false).Timeout += () =>
        {
            if (flight != f) return; Fx.Blaze(at, Blast * .8f); Fx.Burst("Fireball", at + Vector3.Up, 3.4f); Fx.Area("Flamestrike", at, 2, false); Fx.Ring(at, Blast, new(1, .6f, .25f), .5f); Fx.Dust(at, 5); Shake(.45f); Sounds.Play("spell/Flamestrike/cast", at, 6); int hit = 0;
            foreach (var t in Foes.ToArray()) if (!t.Rules.Dead && t.Shown && t.GlobalPosition.DistanceTo(at) < Blast + t.Wide * .5f) { t.Brief = true; hit++; t.Struck(new Blow(t.Kind.rank > 0 && t.Rules.Level > 66 ? t.Rules.Most * .5f : 1e6f, School.Fire, Heavy: true, Push: 8), t.GlobalPosition - at, null, 0); }
            foreach (var m in marks) if (Log.Seeks("creature", m.Kind) && new Vector2(m.At.X - at.X, m.At.Z - at.Z).Length() < Blast + 6) { Log.Used("creature", m.Kind); hit++; Fx.Blaze(m.At, 12); for (int i = 0; i < 4; i++) Fx.Burst("Fireball", m.At + new Vector3(GD.Randf() - .5f, GD.Randf(), GD.Randf() - .5f) * 9, 4); Shake(.9f); }
            if (hit > 2) Tell($"{hit} at once", 1.2f);
        };
    }
    void Glide(float dt)
    {
        if (flight is not { } f) return; float lean = Driven?.X ?? Push.X; f.Aside = Mathf.Lerp(f.Aside, Math.Clamp(f.Aside + lean * 40, -f.Wide * .62f, f.Wide * .62f), 1 - MathF.Exp(-dt * 1.3f)); float r = f.Wide + f.Aside; f.Turn += dt * Soar / Math.Max(18, r); var out_ = new Vector3(Mathf.Cos(f.Turn), 0, Mathf.Sin(f.Turn)); var way = new Vector3(-out_.Z, 0, out_.X); var at = f.Mid + out_ * r; at.Y = f.High + MathF.Sin(Clock * .8f) * 1.2f; if (Floor(at + Vector3.Up * 6, 60) is { } under && under > at.Y - 13) { f.High += (under + 15 - at.Y) * Math.Min(1, dt * 3); } else f.High = Mathf.Lerp(f.High, f.Mid.Y + Height + (marks.Any(m => new Vector2(m.At.X - at.X, m.At.Z - at.Z).Length() < 55) ? 16 : 0), Math.Min(1, dt * .9f)); Me.Yaw = Mathf.Atan2(way.X, way.Z); Me.Float(at); if (f.Wings is { } w) { w.GlobalPosition = at; w.Yaw = Me.Yaw; Me.Rig.Over = w.Socket(0) is { } s && s.IsInsideTree() ? s.GlobalPosition - w.GlobalPosition : Vector3.Up * 1.2f; }
        turn += Mathf.AngleDifference(turn, Me.Yaw + Mathf.Pi) * Math.Min(1, dt * 1.6f); f.Wait -= dt; var ahead = at + way * Soar * .75f - out_ * Soar * .05f; f.Aim = Floor(ahead, 90) is { } y ? ahead with { Y = y } : null; f.Ring!.Visible = f.Aim is not null; if (f.Aim is { } aim) f.Ring.GlobalPosition = aim;
        if (f.Home < 0 && Log.All.TryGetValue(f.What.Quest, out var q) && (Log.Ready(q) || !Log.Has(q.Id))) { f.Home = 2.2f; Tell("Well done. Home!", 2.5f); } if (f.Home > 0) { f.Home -= dt; if (f.Home <= 0) Land_(); }
    }
    async void Land_()
    {
        if (flight is not { } f || !Ready) return; Ready = false; await Fade(1, .35f); f.Wings?.QueueFree(); f.Ring?.QueueFree(); flight = null; Me.Rules.Aside = null; Me.Carry(false); Me.Rig.Over = Vector3.Zero; pitch = Mathf.DegToRad(Down); wish = Back; await Enter(f.Back.Realm, f.Back.X, f.Back.Y, f.Back.Z, 0); Keep(); await Fade(0, .4f);
    }
}
