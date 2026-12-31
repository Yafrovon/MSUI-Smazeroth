using System.Numerics;
namespace Legends.Duel;

public enum Phase { Intro, Fight, Fallen, Last, Over }
/// <summary>Everything the picture and the sound have to know.</summary>
public enum What { Begins, Lands, Slams, Jumps, Rolls, Hits, Blocks, Parries, Cracks, Dodges, Flies, Falls, Rises, Wall, Grabs, Seizes, Throws, Breaks, Great, Commits, Strokes, Broken, Tech, Shot, Clash, Drops, Drop, Spell, Slips, Round, Fight, Out, Time, Wins, Gone, /* the floor in a boss fight: a warning is laid, it strikes, it is over */ Lays, Burns, Cools, /* a boss: its next part begins */ Rages }
public readonly record struct Event(What What, Duelist Who, Attack? Blow, float Amount, Vector2 At, string Text, int Id, bool Heavy);
/// <summary>Something that flies.</summary>
public sealed class Shot { public int Id; public required Duelist By; public required Attack What; public Vector2 Pos, Way; public float Left, High = 1.25f, Fall; public bool Last; /// <summary>Which throw it belongs to: a whole volley of a boss strikes once in full, the rest of it only grazes.</summary>
    public int Volley; }
/// <summary>Something that comes down on a place.</summary>
public sealed class Drop { public required Duelist By; public required Attack What; public Vector2 At; public float Left; public int Id; }

/// <summary>
/// The fight itself: two fighters on the whole floor of an arena, without any picture. Everything is worked out sixty times a second. Whoever draws it listens to `Heard`; whoever tests it can play a thousand of them.
/// </summary>
public sealed partial class Bout
{
    public const float Step = 1 / 60f; public readonly Duelist A, B; public Phase Phase { get; private set; } = Phase.Intro; public float Clock { get; private set; } public float Left { get; private set; } = Feel.Round; /// <summary>How long a round is, and how many one has to win.</summary>
    /// <summary>For tests: the time is up now, and whoever has more health wins the round.</summary>
    public void Bell() { if (Phase == Phase.Fight) Left = 0; }
    public float Long = Feel.Round; public int Goal = Feel.Wins; public int Round { get; private set; } = 1; public Duelist? Winner { get; private set; } /// <summary>Everybody but one stands still while a super begins.</summary>
    public float Hush; public Duelist? Quiet; public readonly List<Shot> Shots = []; public readonly List<Drop> Drops = []; public readonly List<(Duelist By, Run Run)> Runs = []; public Action<Event>? Heard; int ids; public bool Endless; public float Total; public int Finale = 0; public readonly List<Duelist?> Rounds = [];
    /// <summary>How long the picture wants to show the end of a round. The rules wait for it.</summary>
    public float FallenTime = 2.6f, IntroTime = 1.7f;
    public readonly Stage Stage; public Bout(Duelist a, Duelist b, Stage? stage = null) { Stage = stage ?? Stage.Nagrand; A = a; B = b; a.Foe = b; b.Foe = a; a.Bout = b.Bout = this; Place(); }
    void Place() { A.Reset(new(0, -4.5f), 0); B.Reset(new(0, 4.5f), MathF.PI); Floors.Clear(); if (B.Boss is { } boss) Settle(boss); Shots.Clear(); Drops.Clear(); Runs.Clear(); Hush = 0; Left = Long; Clock = 0; Phase = Phase.Intro; }
    internal void Tell(What w, Duelist who, Attack? a = null, float amount = 0, string text = "", Vector2? at = null, int id = 0, bool heavy = false) => Heard?.Invoke(new(w, who, a, amount, at ?? who.Pos, text, id, heavy));

    // ───────────── what an attack meets ─────────────
    static float Off(Duelist a, Vector2 to) => MathF.Abs(MathF.IEEERemainder(MathF.Atan2(to.X, to.Y) - a.Yaw, MathF.Tau)) * 180 / MathF.PI;
    static Harm Of(Duelist by, Attack a) => new(a.Damage * by.Kit.Might, a.Stun, a.Push, a.Up, a.Away, a.Crush, a.Chip, a.High, a.Heavy, a.Spell, a.Hold, Shot: a.Way == Way.Shot, Low: a.Low);
    internal void Land(Duelist by, Attack a)
    {
        var v = by.Foe; var d = v.Pos - by.Pos; float far = d.Length() - v.Girth; if (a.End) Tell(What.Spell, by, a);
        switch (a.Way)
        {
            case Way.Floor: Lay(by, a, a.Ground ?? [], false); break;
            case Way.Leap: if (far < a.Reach && v.High < a.High) Meet(by, v, Of(by, a), a, d); if (a.Ground is { } after) Lay(by, a, after, false); break;
            case Way.Swing or Way.Rush: { bool near = far < (a.Way == Way.Rush ? 2.2f : a.Reach) && (far < .6f || Off(by, d) < a.Arc / 2 + 6) && MathF.Abs(v.High - by.High) < a.High; if (near) Meet(by, v, Of(by, a), a, d); break; }
            case Way.Round: if (far < a.Reach && MathF.Abs(v.High - by.High) < a.High) Meet(by, v, Of(by, a), a, d); break;
            case Way.Cone: if (Eyes(by, v) && far < a.Reach && Off(by, d) < a.Arc / 2 + 8 && v.High < a.High) Meet(by, v, Of(by, a), a, d); break;
            case Way.Shot: { bool up = by.High > .4f; var to = far > -.2f ? Vector2.Normalize(d) : by.Ahead; if (Off(by, d) > 60) to = by.Ahead; if (a.Count > 1) { float turn = (Shots.Count(s => s.By == by && s.What == a) - (a.Count - 1) / 2f) * .16f; to = new(to.X * MathF.Cos(turn) - to.Y * MathF.Sin(turn), to.X * MathF.Sin(turn) + to.Y * MathF.Cos(turn)); } var s_ = new Shot { Id = ++ids, By = by, What = a, Pos = by.Pos + to * (by.Girth + .3f), Way = to * a.Speed, Left = a.Reach, Volley = by.Tried, High = 1.25f + by.High, Fall = up ? MathF.Max(0, (by.High + .1f) / MathF.Max(.2f, d.Length() / a.Speed)) : 0 }; Shots.Add(s_); Tell(What.Shot, by, a, id: s_.Id); break; }
            case Way.Fall: { var at = v.Pos; if (d.Length() > a.Reach) at = by.Pos + Vector2.Normalize(d) * a.Reach; var x = new Drop { By = by, What = a, At = at, Left = a.Delay, Id = ++ids }; Drops.Add(x); Tell(What.Drops, by, a, at: at, id: x.Id); break; }
            case Way.Slip:
            {
                var was = by.Pos; var w = by.Wish; var way = w.LengthSquared() > .04f ? Vector2.Normalize(w) : Vector2.Normalize(a.Back ? -d : d); float go = a.Reach; if (Vector2.Dot(way, Vector2.Normalize(d)) > .75f && d.Length() < a.Reach + 2) { way = Vector2.Normalize(d); go = v.Boss is null ? d.Length() + 1.6f : MathF.Max(0, far - 1.1f); } by.Pos = Stage.Keep(by.Pos + way * go, .3f); var to = v.Pos - by.Pos; by.Yaw = MathF.Atan2(to.X, to.Y); by.Touched = true; Tell(What.Slips, by, a, at: was); break;
            }
        }
    }
    /// <summary>Whether it is dodged, blocked, turned back or strikes home, and what follows from it.</summary>
    internal bool Meet(Duelist by, Duelist v, in Harm h, Attack? a, Vector2 way)
    {
        if (Phase != Phase.Fight || v.Beaten) return false; way = way.LengthSquared() > .0001f ? Vector2.Normalize(way) : by.Ahead; if (v.Now == Act.Held && v.Run is null && !h.Super && by.Now != Act.Throwing) return false;
        if (v.Safe) { if (v.Now == Act.Dodge) { v.Dodged++; v.Meter = MathF.Min(Feel.Meter, v.Meter + 4); Tell(What.Dodges, v, a); } return false; }
        if (v.Boss is not null) return Batter(by, v, h, a, way);
        var from = h.Super ? by.Pos - v.Pos : -way; bool behind = MathF.Abs(MathF.IEEERemainder(MathF.Atan2(from.X, from.Y) - v.Yaw, MathF.Tau)) > 1.75f; if (v.Guarding && !behind && !h.Floor)
        {
            v.Warded++; if (v.GuardFor < Feel.Parry && !h.Super) { v.Meter = MathF.Min(Feel.Meter, v.Meter + 15); v.Free(0); if (!h.Shot && by.Boss is not null) Shaken(by, 28); else if (!h.Shot && by.Now == Act.Attack) by.Daze(.62f); v.Stop = .06f; by.Stop = .10f; by.Touched = false; Tell(What.Parries, v, a, at: v.Pos); return false; }
            by.Touched = true; float chip = h.Damage * h.Chip; v.Health = MathF.Max(MathF.Max(1, v.Spared), v.Health - chip * v.Takes); by.Meter = MathF.Min(Feel.Meter, by.Meter + h.Damage * Feel.Warded * .6f); v.Meter = MathF.Min(Feel.Meter, v.Meter + h.Damage * Feel.Warded); v.Guard -= h.Crush; v.Stop = by.Stop = h.Heavy ? .06f : .03f; if (h.Shot) by.Stop = 0; if (v.Guard <= 0) { v.Guard = 55; v.Daze(Feel.Dazed); v.Shove(way * 4, .2f); Tell(What.Cracks, v, a); } else { v.Ward(h, way); Tell(What.Blocks, v, a, chip, heavy: h.Heavy); } return true;
        }
        // Somebody in the middle of a great move shrugs off a blow or two, but feels it.
        if (v.Now == Act.Super && v.Run is { Armour: > 0, Loose: false } r && !h.Super) { r.Armour--; Hurt(by, v, h.Damage * .7f, h, a); by.Touched = true; v.Stop = 0; Tell(What.Hits, v, a, h.Damage * .7f, "armour", heavy: h.Heavy); return !v.Beaten || Fell(by, v, h, way); }
        if (v.Now == Act.Super) Break(v, true); bool first = v.Now is not (Act.Hurt or Act.Flying or Act.Held or Act.Dazed); int n = first ? 0 : v.Combo; float scale = MathF.Max(h.Super ? Feel.SuperLeast : Feel.Least, MathF.Pow(Feel.Scale, n)), dealt = h.Damage * scale / v.Kit.Tough; if (first) v.ComboDamage = 0; Hurt(by, v, dealt, h, a); by.Touched = true; by.Met++;
        float stop = h.Heavy ? .085f : .04f; if (h.Super) stop = .05f; v.Stop = stop; if (!h.Shot && !h.Super && !h.Floor) by.Stop = stop; if (h.Hold > 0 && !v.Beaten) { v.Combo = first ? 1 : v.Combo + 1; v.Take(h.Hold); } else v.Suffer(h, way); Tell(What.Hits, v, a, dealt, h.Spell ?? "", heavy: h.Heavy); if (v.Now == Act.Flying && h.Up > 0) Tell(What.Flies, v, a); if (v.Beaten) Beat(by, v); return true;
    }
    static bool Fell(Duelist by, Duelist v, in Harm h, Vector2 way) { v.Bout.Break(v, true); v.Suffer(h, way); v.Bout.Beat(by, v); return true; }
    void Hurt(Duelist by, Duelist v, float dealt, in Harm h, Attack? a) { v.Health = MathF.Max(v.Spared, v.Health - dealt * v.Takes); v.ComboDamage += dealt; by.Dealt += dealt; if (!h.Super) by.Meter = MathF.Min(Feel.Meter, by.Meter + dealt * Feel.Dealt); v.Meter = MathF.Min(Feel.Meter, v.Meter + dealt * Feel.Taken); string name = a?.Name ?? h.Spell ?? "throw"; var u = by.Used.GetValueOrDefault(name); by.Used[name] = (u.Tried, u.Met + 1, u.Damage + dealt); }
    void Beat(Duelist by, Duelist v) { Tell(What.Out, v); by.Won++; Rounds.Add(by); Phase = Phase.Fallen; Clock = 0; if (by.Won >= Goal) Winner = by; if (by.Boss is not null || v.Boss is not null) Floors.Clear(); }

    // ───────────── throws ─────────────
    internal void Seize(Duelist by) { var v = by.Foe; if (v.Boss is not null) return; if (Phase != Phase.Fight || by.Apart - Feel.Body > Feel.GrabReach || v.Air || v.Safe || v.Now is Act.Hurt or Act.Guarded or Act.Flying or Act.Held || Off(by, v.Pos - by.Pos) > 70) return; if (v.Now == Act.Super) { if (v.Run is { Armour: > 0 }) return; Break(v, true); } by.Begin(Act.Throwing, Feel.Throw); v.Take(Feel.Throw + .3f); v.Combo = 1; v.ComboDamage = 0; Tell(What.Seizes, by); }
    /// <summary>Lets go: in the direction that is pressed, so that one can throw somebody against the edge.</summary>
    internal void Hurl(Duelist by) { var v = by.Foe; if (v.Now != Act.Held) return; var way = by.Wish.LengthSquared() > .04f ? Vector2.Normalize(by.Wish) : by.Ahead; by.Yaw = MathF.Atan2(way.X, way.Y); v.High = MathF.Max(v.High, 1.2f); Tell(What.Throws, by); v.Combo = 0; Meet(by, v, new Harm(Feel.ThrowDamage, .5f, 0, 6.5f, 13, 0, 0, 99, true, null, Super: true), null, way); by.Meter = MathF.Min(Feel.Meter, by.Meter + Feel.ThrowDamage * Feel.Dealt); }

    // ───────────── the big moments ─────────────
    /// <summary>Broken off, by a blow or by a dodge: nothing of it happens any more.</summary>
    internal void Break(Duelist who, bool struck) { if (who.Run is not { } r) return; bool kept = struck && r.Loose; if (!kept) { r.Over = true; if (r.Holds) { r.Holds = false; if (who.Foe.Now == Act.Held) who.Foe.Take(0); } Tell(What.Broken, who, text: r.What.Name); } who.Run = null; if (who.Now == Act.Super) who.Free(0); who.High = MathF.Max(0, who.High); if (who.High > 0) who.Up = MathF.Min(who.Up, 0); }
    static Vector2 On((float T, float R, float F)[] run, Run r, float t) { var a = run[0]; foreach (var b in run) { if (t < b.T) { float k = (t - a.T) / MathF.Max(.001f, b.T - a.T); return r.P(a.R + (b.R - a.R) * k, a.F + (b.F - a.F) * k); } a = b; } return r.P(a.R, a.F); }
    void Great(Duelist by, Run r, float dt)
    {
        var s = r.What; var v = by.Foe; r.Spent += dt; if (by.Run == r && !r.Loose && by.Stop > 0) { by.Stop -= dt; return; } r.Clock += dt * r.Rate; bool mine = by.Run == r && !r.Loose;
        if (r.Clock < s.Commit || s.Again is { } g && r.Clock >= g.From && r.Clock < g.To)
        {
            // It still looks for the opponent. From the commit on it stays where it is, and then feet help.
            var d = v.Pos - r.At; float far = d.Length(); if (far > .3f) { float want = MathF.Atan2(d.X, d.Y), turn = MathF.IEEERemainder(want - r.Yaw, MathF.Tau); r.Yaw += Math.Clamp(turn, -dt * 7, dt * 7); } if (s.Close > 0 && far > s.Close && r.Clock < s.Commit) { r.At += d / MathF.Max(.01f, far) * MathF.Min(far - s.Close, 13 * dt); far = (v.Pos - r.At).Length(); } r.K = Math.Clamp(far / s.Far, .16f, 2.2f); r.Spot = v.Pos;
        }
        else { if (!r.Told) { r.Told = true; Tell(What.Commits, by, text: s.Name); } if (v.Now != Act.Dodge) { var d = v.Pos - r.Spot; float n = d.Length(), most = 6.5f * dt; r.Spot += n <= most ? d : d / n * most; } }
        if (mine) { by.Yaw = r.Yaw; var at = s.Gone(r.Clock); by.Pos = Stage.Go(by.Pos, r.P(at.X, at.Z)); by.High = at.Y; by.Up = 0; if (r.Clock >= s.Over) { r.Loose = true; by.Run = null; by.High = at.Y < .1f ? 0 : at.Y; if (by.Now == Act.Super) by.Free(0); } }
        if (r.Holds) { if (v.Now != Act.Held) r.Holds = false; else Lead(r, v); }
        for (int i = 0; i < s.Strokes.Length; i++)
        {
            var k = s.Strokes[i]; if (r.Done[i] || r.Clock < k.T) continue; if (k.Caught) { r.Done[i] = true; /* Nobody lifts a giant: what would hold somebody else only strikes it. */ if (v.Boss is not null) { if (r.Struck) Meet(by, v, new Harm(s.Damage * k.Power * by.Kit.Might, 0, 0, 0, 0, k.Crush, 0, 99, true, s.Name, Super: true), null, r.Ahead); } else if (r.Holds && v.Now == Act.Held) { bool lets = k.Up > 0 || k.Down; if (lets) { r.Holds = false; if (k.Down) v.High = 0; } Meet(by, v, new Harm(s.Damage * k.Power * by.Kit.Might, k.Stun, 0, lets ? MathF.Max(k.Up, 3) : 0, k.Away, 0, 0, 99, true, s.Name, lets ? 0 : MathF.Max(.05f, v.Length - v.Clock), k.Down, true), null, r.Ahead); if (!lets && v.Now == Act.Held) v.Stop = 0; if (k.Heals > 0) by.Health = MathF.Min(100, by.Health + k.Heals); Tell(What.Strokes, by, amount: k.Power, text: s.Name, at: v.Pos); } continue; }
            if (r.Clock > k.End + .02f && k.Till > 0) { r.Done[i] = true; continue; } if (k.Once && r.Struck) { r.Done[i] = true; continue; }
            var mid = k.Body ? by.Pos + (k.F == 0 ? default : r.Ahead * k.F) : k.Homing ? r.Spot : k.Run.Length > 0 ? On(k.Run, r, r.Clock) : r.P(k.R, k.F); var off = v.Pos - mid; bool inside; if (k.Row) inside = MathF.Abs(Vector2.Dot(off, r.Ahead)) < 1.2f && MathF.Abs(Vector2.Dot(off, r.Right)) < k.Wide + v.Girth; else if (k.To > 0) { float along = Vector2.Dot(v.Pos - r.At, r.Ahead); inside = along > r.Bend(k.F) - 1.2f && along < (k.To > 20 ? 99 : r.Bend(k.To) + 1) && MathF.Abs(Vector2.Dot(v.Pos - r.At, r.Right)) < k.Wide + v.Girth && Eyes(by, v); /* A pillar holds what flies along a line. */ } else inside = off.Length() < k.Wide + v.Girth;
            float base_ = k.Body ? by.High : 0; bool met = inside && v.High - base_ < k.High + (r.Hot ? .9f : 0); if (k.Till <= 0 || met) r.Done[i] = true; if (k.Till <= 0) Tell(What.Strokes, by, amount: k.Power, text: s.Name, at: mid); if (!met) continue; if (k.Homing && v.Now == Act.Dodge) { Meet(by, v, new Harm(0, 0, 0, 0, 0, 0, 0, 9, false, s.Name, Super: true), null, off); continue; }
            bool caught = k.Hold > 0; var way = k.Row || k.To > 0 || k.Away > 8 ? r.Ahead : off.Length() > .6f && !k.Body ? off : v.Pos - by.Pos; var was = v.Pos; float health = v.Health; if (Meet(by, v, new Harm(s.Damage * k.Power * by.Kit.Might, k.Stun, k.Push, k.Up, k.Away, k.Crush, .3f, 99, true, s.Name, k.Hold > 0 ? k.Hold / MathF.Max(.5f, s.After) + .25f : 0, k.Down, true), null, way)) { r.Struck = true; if (k.Till > 0) Tell(What.Strokes, by, amount: k.Power, text: s.Name, at: v.Pos); if (caught && v.Now == Act.Held) { r.Holds = true; r.HeldAt = r.Clock; r.Caught = new(was.X, v.High, was.Y); } if (k.Heals > 0) by.Health = MathF.Min(100, by.Health + k.Heals); }
        }
        if (r.Clock > MathF.Max(s.Over, s.Strokes.Max(x => x.End)) + .1f && r.Loose) r.Over = true;
    }
    /// <summary>Whoever is caught is led along a path.</summary>
    void Lead(Run r, Duelist v)
    {
        var k = r.What.Strokes.First(x => x.Hold > 0); if (k.Rides) { var at = On(k.Run, r, r.Clock) + r.Ahead * .5f; v.Pos = Stage.Go(v.Pos, at + r.Right * Vector2.Dot(new Vector2(r.Caught.X, r.Caught.Z) - at, r.Right)); v.High = 1.6f * MathF.Min(1, (r.Clock - r.HeldAt) * 3); return; } if (k.Path.Length == 0) return;
        (float T, Vector3 At) a = (r.HeldAt, r.Caught); foreach (var p in k.Path) { var q = r.P(p.R / MathF.Max(.05f, r.What.Narrow), p.F); var b = (p.T, new Vector3(q.X, p.U, q.Y)); if (r.Clock < p.T) { float x = (r.Clock - a.T) / MathF.Max(.001f, p.T - a.T); x = x * x * (3 - 2 * x); var at = Vector3.Lerp(a.At, b.Item2, Math.Clamp(x, 0, 1)); v.Pos = Stage.Go(v.Pos, new(at.X, at.Z)); v.High = at.Y; return; } a = b; } v.Pos = Stage.Go(v.Pos, new(a.At.X, a.At.Z)); v.High = a.At.Y;
    }

    // ───────────── one step of everything ─────────────
    public void Tick()
    {
        const float dt = Step; Clock += dt; Total += dt; if (Phase == Phase.Intro) { if (Clock - dt <= 0) Tell(What.Round, A, amount: Round); if (Clock >= IntroTime) { Phase = Phase.Fight; Clock = 0; Tell(What.Fight, A); } A.Tick(dt); B.Tick(dt); return; }
        if (Phase == Phase.Over) { A.Tick(dt); B.Tick(dt); return; }
        if (Hush > 0 && Quiet is { Run: { } q } who && Phase == Phase.Fight) { Hush -= dt; Great(who, q, dt); return; }
        A.Tick(dt); B.Tick(dt); foreach (var (by, run) in Runs.ToArray()) { if (!run.Over) Great(by, run, dt); if (run.Over) { Runs.RemoveAll(x => x.Run == run); Tell(What.Gone, by, text: run.What.Name); } } Fly(dt); Come(dt); Burn(dt); Apart(); Edge(A); Edge(B);
        if (Phase == Phase.Fight) { if (!Endless) Left -= dt; if (Left <= 0) { Left = 0; Tell(What.Time, A); var by = A.Health == B.Health ? A.Dealt >= B.Dealt ? A : B : A.Health > B.Health ? A : B; by.Won++; Rounds.Add(by); if (by.Won >= Goal) Winner = by; Phase = Phase.Fallen; Clock = 0; } }
        else if (Phase == Phase.Fallen)
        {
            var by = Rounds[^1]!; if (Clock > 1.1f && by.Now == Act.Free && !by.Air) { by.Wins(); Tell(What.Wins, by, text: Winner is null ? "round" : "all"); } if (Clock < FallenTime) return; if (Winner is not null) { Phase = Phase.Over; Clock = 0; return; } Round++; float a = A.Meter, b = B.Meter; Place(); A.Meter = a; B.Meter = b;
        }
    }
    int grazed = -1;
    void Fly(float dt)
    {
        foreach (var s in Shots.ToArray())
        {
            if (s.What.Homes > 0 && s.By.Foe is { } prey && prey.Now != Act.Dodge) { var to = prey.Pos - s.Pos; float turn = MathF.IEEERemainder(MathF.Atan2(to.X, to.Y) - MathF.Atan2(s.Way.X, s.Way.Y), MathF.Tau), most = s.What.Homes * MathF.PI / 180 * dt; if (MathF.Abs(turn) < 1.7f) { turn = Math.Clamp(turn, -most, most); float c = MathF.Cos(turn), n = MathF.Sin(turn); s.Way = new(s.Way.X * c + s.Way.Y * n, -s.Way.X * n + s.Way.Y * c); } } var was = s.Pos; s.Pos += s.Way * dt; s.High = MathF.Max(.9f, s.High - s.Fall * dt); s.Left -= s.Way.Length() * dt; var v = s.By.Foe; var ab = s.Pos - was; float t = Math.Clamp(Vector2.Dot(v.Pos - was, ab) / MathF.Max(.0001f, ab.LengthSquared()), 0, 1); bool met = Vector2.Distance(v.Pos, was + ab * t) < s.What.Wide + v.Girth && s.High > v.High - .4f && s.High < v.High + 2.3f;
            // Two of them that meet put each other out.
            if (Shots.FirstOrDefault(o => o.By != s.By && Vector2.Distance(o.Pos, s.Pos) < o.What.Wide + s.What.Wide + .3f) is { } other) { Tell(What.Clash, s.By, s.What, at: s.Pos, id: s.Id); Tell(What.Clash, other.By, other.What, at: other.Pos, id: other.Id); Shots.Remove(s); if (other.What.Damage <= s.What.Damage * 1.4f) Shots.Remove(other); continue; }
            if (met) { if (v.Now == Act.Dodge && v.Safe) { if (!s.Last) { s.Last = true; v.Dodged++; v.Meter = MathF.Min(Feel.Meter, v.Meter + 3); Tell(What.Dodges, v, s.What); } } else { var harm = Of(s.By, s.What); if (s.By.Boss is not null && s.What.Count > 1) { if (grazed == s.Volley) harm = harm with { Damage = harm.Damage * .2f, Stun = .12f, Up = 0, Away = 0, Crush = 2 }; grazed = s.Volley; } Meet(s.By, v, harm, s.What, s.Way); Tell(What.Clash, s.By, s.What, 1, at: s.Pos, id: s.Id); Shots.Remove(s); continue; } }
            if (s.Left <= 0 || Stage.Room(s.Pos, out _) < -.45f) { Tell(What.Clash, s.By, s.What, at: s.Pos, id: s.Id); Shots.Remove(s); }
        }
    }
    void Come(float dt) { foreach (var d in Drops.ToArray()) { d.Left -= dt; if (d.Left > 0) continue; Drops.Remove(d); var v = d.By.Foe; Tell(What.Drop, d.By, d.What, at: d.At, id: d.Id); var off = v.Pos - d.At; if (off.Length() < d.What.Wide + v.Girth && v.High < d.What.High) Meet(d.By, v, Of(d.By, d.What), d.What, off.Length() > .5f ? off : v.Pos - d.By.Pos); } }
    /// <summary>Two bodies do not stand in one place, but whoever jumps gets over.</summary>
    void Apart() { if (A.Now is Act.Held or Act.Down or Act.Out or Act.Dodge or Act.Super || B.Now is Act.Held or Act.Down or Act.Out or Act.Dodge or Act.Super || MathF.Abs(A.High - B.High) > 1.3f) return; var d = B.Pos - A.Pos; float far = d.Length(), want = A.Girth + B.Girth + .15f; if (far >= want) return; d = far < .01f ? A.Right : d / far; float push = want - far, mine = B.Boss is not null ? 1 : A.Boss is not null ? 0 : .5f; A.Pos -= d * push * mine; B.Pos += d * push * (1 - mine); }
    void Edge(Duelist d) { if (d.Boss is not null) { if (!d.Boss.Fixed) d.Pos = Stage.Keep(d.Pos, d.Girth * .6f); return; } if (Stage.Room(d.Pos, out var inward) >= 0) return; d.Pos = Stage.Keep(d.Pos); if (d.Bounce(inward)) { if (Phase == Phase.Fight) { d.Health = MathF.Max(1, d.Health - Feel.WallDamage); d.Combo++; d.ComboDamage += Feel.WallDamage; } Tell(What.Wall, d); } }
}
