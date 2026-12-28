using Arpg.Client.Vfx;
using Arpg.Client.World;
using Godot;
using Legends.Core;
namespace Legends;

/// <summary>
/// A big moment as a move in a fight. The rules own the clock, the places and what it strikes; the moment only shows it. Its stage is bent towards the opponent, its clock runs as fast as the rules say, and it can be broken off at any time.
/// Everything it has made belongs to it, runs at its pace and goes with it when it is broken.
/// </summary>
public sealed partial class Moment
{
    public sealed class Tie(Moment m) : VfxNode.Source { public readonly Moment Of = m; }
    Match? ring; Fighter? by; Duel.Run? run; Tie? tie; bool loosed; float leaving; Life? who; sealed class Laid(VfxNode n, Vector3 stage, float then) { public readonly VfxNode Node = n; public readonly Vector3 Stage = stage; public readonly float Then = then; public float? Turned; } readonly List<Laid> early = []; readonly List<(float R, float F)> stood = [];
    /// <summary>Who does it.</summary>
    public Life Who { get => who ?? G.Life; set => who = value; } public Duel.Run? Run => run; public Fighter? By => by; public bool Loose => loosed; public bool Broken => tie?.Over == true;

    public void Begin(Match ring, Fighter me, Duel.Run run)
    {
        this.ring = ring; by = me; this.run = run; who = me.Life; tie = new Tie(this); Read(); Me = me.Rig; blade = me.Trail; glow = me.Sheath; At = ring.At(run.At, 0); Yaw = run.Yaw; G.World.AddChild(mover = new() { Position = At, PhysicsInterpolationMode = Node.PhysicsInterpolationModeEnum.Off });
        foreach (var one in foes.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)) { var w = one.Split(' '); var v = new Victim { Real = me.Foe }; v.Hold.PhysicsInterpolationMode = Node.PhysicsInterpolationModeEnum.Off; G.World.AddChild(v.Hold); stood.Add((Num(w[1]), Num(w[2]))); Foes.Add(v); }
        Follow(); var was = VfxNode.Making; VfxNode.Making = tie; try { script(this); } finally { VfxNode.Making = was; } does.Sort((a, b) => a.T.CompareTo(b.T));
    }
    /// <summary>Those it strikes stand where the opponent stands, or where the opponent stood when it could no longer be turned.</summary>
    void Follow()
    {
        var spot = ring!.At(run!.Spot, 0); var real = by!.Foe; if ((real.Rules.Pos - run.Spot).Length() < 1.6f) spot = real.GlobalPosition; for (int i = 0; i < Foes.Count; i++) { var v = Foes[i]; v.Hold.GlobalPosition = spot; v.Hold.Basis = Basis.Identity; if (run.Clock < run.What.Commit) v.Home = P(stood[i].R, 0, stood[i].F); }
    }
    /// <summary>What was laid on the ground before the move is settled goes along with the opponent until then.</summary>
    public void Keep(VfxNode n, Vector3 at)
    {
        if (run is not { } q || q.Clock >= q.What.Commit) return; var d = at - At; float f = d.Dot(Ahead), r = d.Dot(Right); if (Math.Abs(f) < 1.4f && Math.Abs(r) < 1.4f) return; if (!q.What.Fixed && f > 0) f = f <= q.What.Far * q.K ? f / q.K : q.What.Far + (f - q.What.Far * q.K) / .55f; early.Add(new(n, new(r / q.What.Narrow, d.Y, f), Yaw));
    }
    /// <summary>One picture. `clock` is where the rules are, `place` where the body stands. False when all of it is over.</summary>
    public bool Show(float dt, float clock, Vector3 place)
    {
        if (tie!.Over) return false; float went = Math.Max(0, clock - Clock); tie.Pace = dt > .0005f ? Math.Clamp(went / dt, .02f, 14) : tie.Pace; Clock = clock; At = ring!.At(run!.At, 0); Yaw = run.Yaw; before = beat; beat = (int)(Clock * 30); var was = VfxNode.Making; VfxNode.Making = tie;
        try
        {
            if (early.Count > 0) { bool settled = run.Clock >= run.What.Commit; foreach (var l in early) if (GodotObject.IsInstanceValid(l.Node) && !l.Node.IsQueuedForDeletion()) { l.Node.Position = P(l.Stage.X, l.Stage.Y, l.Stage.Z); float own = l.Turned ??= l.Node.Rotation.Y; if (own != 0) l.Node.Rotation = l.Node.Rotation with { Y = own + Mathf.AngleDifference(l.Then, Yaw) }; } if (settled) early.Clear(); }
            Follow(); if (!loosed && (run.Loose || run.Over)) Loosen(); while (next < does.Count && does[next].T <= Clock) does[next++].Do(); if (tie.Over) return false; Now = Pose(Clock);
            if (!loosed)
            {
                var turn = new Basis(Vector3.Up, -Mathf.DegToRad(Now.Spin.Y)) * new Basis(Right, -Mathf.DegToRad(Now.Spin.X)) * new Basis(Ahead, Mathf.DegToRad(Now.Spin.Z)); var hip = Vector3.Up * Me.Tall * .52f; var off = D(Extra) + hip - turn * hip; mover.Basis = turn; mover.Position = place + off; Me.Basis = turn; Me.Over = off; Me.Posed(Now, Math.Clamp(run.Spent / .10f + .1f, 0, 1));
            }
            else { mover.Position = place; mover.Basis = Basis.Identity; if (leaving > 0) { leaving -= dt; Me.Posed(Now, Math.Clamp(leaving / .16f, 0, 1)); } }
            foreach (var (from, to, what) in during) if (Clock >= from && Clock < to) what((Clock - from) / (to - from));
        }
        finally { VfxNode.Making = was; }
        return Clock < Long;
    }
    /// <summary>The body goes its own ways again, while the picture plays on.</summary>
    void Loosen() { if (loosed) return; by!.Bare(false); loosed = true; leaving = .16f; Me.Basis = Basis.Identity; Me.Over = Vector3.Zero; }
    /// <summary>Struck, or dodged out of it: nothing of it goes on.</summary>
    public void Break() { if (tie!.Over) return; tie.Over = true; if (!loosed) { Loosen(); leaving = 0; Me.Posed(Now, 0); } }
    public void Leave() { if (!loosed) { Loosen(); Me.Posed(Now, 0); } else if (leaving > 0) Me.Posed(Now, 0); Node3D[] rest = [mover, .. Foes.Select(f => f.Hold)]; void Go() { foreach (var n in rest) if (GodotObject.IsInstanceValid(n)) n.QueueFree(); } if (tie!.Over) Go(); else G.GetTree().CreateTimer(9, false).Timeout += Go; /* What still fades away asks where the hand was. */ }
}
