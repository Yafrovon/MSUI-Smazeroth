using System.Numerics;
namespace Legends.Duel;

/// <summary>What somebody is doing. Guarded: a blow has just met the guard. Flying: thrown into the air. Rising: gets up and cannot be struck. Dazed: the guard is broken. Held: in somebody's hands. Out: beaten.</summary>
public enum Act { Free, Attack, Guarded, Dodge, Hurt, Flying, Down, Rising, Dazed, Grab, Throwing, Held, Super, Out, Won }

/// <summary>Every number of the fighting that is a choice of ours. Yards and seconds; health is always a hundred.</summary>
public static class Feel
{
    public const float Run = 8.6f, Side = 7.6f, Back = 6.6f, Guarding = 3.4f, Turn = 18, Jump = 8.8f, Gravity = 22, Body = .5f;
    public const float DodgeTime = .44f, DodgeSafe = .30f, DodgeLength = 5.4f, DodgeRest = .05f, DodgeRefill = 1.6f; public const int Dodges = 2;
    public const float Buffer = .24f, Wait = .55f, Parry = .13f, GrabReach = 2.3f, GrabLead = .13f, GrabRest = .30f, GrabBreak = .17f, Throw = .62f, ThrowDamage = 11;
    public const float Lying = .42f, Rising = .36f, Dazed = 1.05f, Scale = .87f, Least = .30f, SuperLeast = .55f; public const float Meter = 300, Dealt = 1.8f, Taken = 1.27f, Warded = .54f;
    public const float Light = .7f, Heavy = .5f, Hush = .30f, WallDamage = 4, Round = 60; public const int Wins = 2;
}

/// <summary>What arrives at somebody, wherever it came from.</summary>
public readonly record struct Harm(float Damage, float Stun, float Push, float Up, float Away, float Crush, float Chip, float High, bool Heavy, string? Spell, float Hold = 0, bool Down = false, bool Super = false, bool Shot = false, bool Low = false, /* out of the ground: no guard helps */ bool Floor = false);

/// <summary>A super move on its way.</summary>
public sealed class Run(Super what, Vector2 at, float yaw)
{
    public readonly Super What = what; public Vector2 At = at, Spot; public float Yaw = yaw, K = 1, Clock, Turned; public bool Loose /* the body is free again */, Struck /* somebody was met */, Over; public readonly bool[] Done = new bool[what.Strokes.Length]; public bool Holds; public float HeldFor, HeldAt; public Vector3 Caught; public float Spent; public int Armour = what.Armour; public bool Told; /// <summary>It came out of a string that had met: the wind-up is over within the flash.</summary>
    public bool Hot; public float Rate => Hot && Clock < What.Commit ? What.Commit / Feel.Hush * 1.05f : What.Rate(Clock);
    public Vector2 Ahead => new(MathF.Sin(Yaw), MathF.Cos(Yaw)); public Vector2 Right => new(-MathF.Cos(Yaw), MathF.Sin(Yaw)); public float Bend(float f) => What.Fixed ? f : f <= 0 ? f : f <= What.Far ? f * K : What.Far * K + (f - What.Far) * .55f;
    /// <summary>A place on its stage in the world. What was meant for several enemies side by side moves together.</summary>
    public Vector2 P(float r, float f) => At + Right * r * What.Narrow + Ahead * Bend(f);
}

/// <summary>One of the two. Holds what it is doing; the `Bout` says what becomes of it.</summary>
public sealed partial class Duelist
{
    public readonly int Side; public readonly Kit Kit; public string Class => Kit.Class; public Super[] Supers; public Duelist Foe = null!; internal Bout Bout = null!;
    public Vector2 Pos, Going; public float High, Up, Yaw; public float Health = 100, Meter = 0, Guard = 100, Dodges = Feel.Dodges; public int Won;
    public Act Now { get; private set; } = Act.Free; public float Clock { get; private set; } public float Length { get; private set; } public Attack? Blow { get; private set; } public string Chain { get; private set; } = ""; public Run? Run; /// <summary>For how long this body stands still because a blade has met something.</summary>
    public float Stop;
    public Vector2 Wish; public bool WantGuard; string? next; float nextLeft, chainLeft, calm; bool landed; int struck; internal bool Touched; public float GuardFor { get; private set; } public int Combo; public float ComboDamage; public int Juggles; bool walled; Vector2 slide; float slideLeft; internal Vector2 dash; public float Idle; public bool Raised => Now == Act.Attack && Blow is { Raised: true };
    public Vector2 Ahead => new(MathF.Sin(Yaw), MathF.Cos(Yaw)); public Vector2 Right => new(-MathF.Cos(Yaw), MathF.Sin(Yaw)); public bool Air => High > .02f || Up > 0; public float Apart => Vector2.Distance(Pos, Foe.Pos); public bool Guarding => WantGuard && !Air && Now is Act.Free or Act.Guarded && WantGuard; public bool Beaten => Health <= 0;
    public bool Safe => Now == Act.Dodge && Clock < Feel.DodgeSafe || Now is Act.Down or Act.Rising or Act.Out or Act.Won || Now == Act.Super && Run is { } r && (r.Spent < .22f || r.Clock >= r.What.Safe[0] && r.Clock < r.What.Safe[1]); /// <summary>Free to begin something.</summary>
    public bool Open => Now == Act.Free || Now == Act.Attack && landed && Clock >= Blow!.Lead + (Touched ? .06f : Blow.Rest * .55f) + (Blow.Count - 1) * Blow.Gap;
    /// <summary>For the counts of a test: how many blows met, how many were tried.</summary>
    /// <summary>For a parade: how much of a blow counts, what health is left in any case, and whether great moves have to wait.</summary>
    public float Takes = 1, Spared; public bool Waits;
    public int Tried, Met, Warded, Dodged, Jumps; public float Dealt; public readonly Dictionary<string, (int Tried, int Met, float Damage)> Used = [];
    public Duelist(int side, Kit kit, Super[]? supers = null) { Side = side; Kit = kit; Supers = supers ?? Duel.Supers.Chosen(kit.Class); }
    internal void Reset(Vector2 at, float yaw) { Pos = at; Yaw = yaw; High = Up = 0; Part = 0; quiet = 0; Going = default; Health = 100; Guard = 100; Dodges = Feel.Dodges; Now = Act.Free; Clock = 0; Chain = ""; Run = null; Combo = 0; ComboDamage = 0; Juggles = 0; Stop = 0; next = null; slideLeft = 0; walled = false; Wish = default; WantGuard = false; Idle = 0; }

    // ───────────── buttons ─────────────
    /// <summary>`L` light, `H` heavy, `J` jump, `D` dodge, `G` throw, `M` the class's rush, `1` `2` `3` the supers. What is pressed too early waits a moment.</summary>
    public void Press(string key) { if (WantGuard && !Air) key = key switch { "L" => "S", "H" => "T", _ => key }; next = key; nextLeft = Feel.Buffer; Try(); }
    void Try()
    {
        if (next is not { } key || Bout.Phase != Phase.Fight || Stop > 0) return; bool done = key switch { "D" => Dodge(), "J" => Jump(), "G" => Grab(), "1" or "2" or "3" => Great(Supers[key[0] - '1']), _ => Strike(key[0]) }; if (done) next = null;
    }
    internal void Begin(Act what, float length) { Now = what; Clock = 0; Length = length; if (what != Act.Attack) Blow = null; landed = false; Touched = false; }
    bool Dodge()
    {
        // The way out of nearly everything, also out of a blow that has not landed yet: then it never does.
        if (Now == Act.Flying && hangs <= 0 && High < 1.1f && Up < 0 && Dodges >= 1 && !Beaten) { Dodges--; High = Up = 0; Juggles = 0; Combo = 0; ComboDamage = 0; Bout.Tell(What.Tech, this); Roll(); return true; }
        if (Air || Dodges < 1 || Now is Act.Dodge or Act.Hurt or Act.Flying or Act.Down or Act.Rising or Act.Dazed or Act.Held or Act.Throwing or Act.Out or Act.Won || Now == Act.Guarded && Clock < .1f) return false;
        if (Now == Act.Super && Run is { Loose: false } r) { if (r.Clock >= r.What.Commit) return false; Meter = MathF.Min(Feel.Meter, Meter + r.What.Cost * .65f); Bout.Break(this, false); } Dodges--; Roll(); return true;
    }
    void Roll() { Chain = ""; dash = Wish.LengthSquared() > .04f ? Vector2.Normalize(Wish) : -Ahead; Begin(Act.Dodge, Feel.DodgeTime + Feel.DodgeRest); Bout.Tell(What.Rolls, this); }
    bool Jump() { if (Air || !Open) return false; Now = Act.Free; Clock = 0; Blow = null; Up = Feel.Jump; High = .03f; Jumps++; Bout.Tell(What.Jumps, this); return true; }
    bool Grab() { if (Now == Act.Held && Clock < Feel.GrabBreak && Foe.Now == Act.Throwing) { Bout.Tell(What.Breaks, this); foreach (var d in new[] { this, Foe }) { d.Begin(Act.Hurt, .28f); d.Shove(-d.Ahead * 9, .22f); d.High = d.Up = 0; } return true; } if (!Open || Air) return false; Chain = ""; Begin(Act.Grab, Feel.GrabLead + Feel.GrabRest); Bout.Tell(What.Grabs, this); return true; }
    bool Strike(char key)
    {
        if (!Open || Now == Act.Guarded) return false; if (Air) { string was_ = chainLeft > 0 && Chain.StartsWith('a') || Now == Act.Attack && Chain.StartsWith('a') ? Chain : ""; string path_ = was_ == "" ? "a" + key : was_ + key; if (!Kit.Strings.ContainsKey(path_)) { if (key is not ('L' or 'H') || was_.EndsWith('H') || was_.Length > 3) return false; path_ = "a" + key; } Go(path_); return true; }
        string was = chainLeft > 0 || Now == Act.Attack ? Chain : ""; if (was.StartsWith('a')) was = ""; if (key == 'M') { Go("M", was.Contains('M') ? "M" : was + "M"); return true; } was = was.Replace("M", ""); /* Which way one leans when a string begins with the heavy button. */ if (key == 'H' && was == "" && Boss is null && Wish.LengthSquared() > .3f) { var to = Foe.Pos - Pos; float lean = to.LengthSquared() < .01f ? 0 : Vector2.Dot(Vector2.Normalize(Wish), Vector2.Normalize(to)); string way = lean > .75f ? "F" : lean < -.65f ? "B" : ""; if (way != "" && Kit.Strings.ContainsKey(way)) { Go(way, "H"); return true; } } string path = was + key; if (!Kit.Strings.ContainsKey(path) || key is 'S' or 'T') path = key.ToString(); if (!Kit.Strings.ContainsKey(path)) return false; Go(path); return true;
    }
    void Go(string path, string? chain = null)
    {
        Chain = chain ?? path; var a = Kit.Strings[path]; var d = Foe.Pos - Pos; float far = d.Length(); if (far > .05f && a.Way != Way.Slip) Yaw = MathF.Atan2(d.X, d.Y); Begin(Act.Attack, a.Long + (a.Count - 1) * a.Gap); Blow = a; struck = 0; Tried++; var u = Used.GetValueOrDefault(a.Name); Used[a.Name] = (u.Tried + 1, u.Met, u.Damage); Idle = 0;
        // A step towards the opponent, never through them.
        if (a.Lunge > 0 && !Air && far < a.Reach + Foe.Girth + 2.1f) { float step = Math.Clamp(far - Touch - .5f, 0, a.Lunge + 1.1f); if (step > .05f && (Wish.LengthSquared() < .04f || Vector2.Dot(Wish, d) > -.2f * far)) Shove(d / far * step / a.Lead, a.Lead); } Bout.Tell(What.Begins, this, a);
    }
    bool Great(Super s)
    {
        if (Waits || Meter < s.Cost || Air || !(Open || Now == Act.Attack && Touched) || Now == Act.Guarded) return false; Meter -= s.Cost; Chain = ""; var d = Foe.Pos - Pos; Yaw = MathF.Atan2(d.X, d.Y); bool hot = Foe.Now is Act.Hurt or Act.Flying or Act.Dazed || Foe.Boss is not null && Now == Act.Attack && Touched; Begin(Act.Super, 99); Run = new Run(s, Pos, Yaw) { Spot = Foe.Pos, Hot = hot }; float far_ = Apart; if (hot && Foe.Boss is null) Foe.Reel(s.Until(s.Arrives(s.Fixed ? far_ : MathF.Min(far_, s.Far))) - s.Until(s.Commit) + .12f); Bout.Runs.Add((this, Run)); Bout.Hush = Feel.Hush; Bout.Quiet = this; var u = Used.GetValueOrDefault(s.Name); Used[s.Name] = (u.Tried + 1, u.Met, u.Damage); Tried++; Idle = 0; Bout.Tell(What.Great, this, text: s.Name); return true;
    }
    public bool Can(int nr) => !Waits && Meter >= Supers[nr].Cost;
    internal void Shove(Vector2 v, float time) { slide = v; slideLeft = time; }

    // ───────────── being struck ─────────────
    internal void Suffer(in Harm h, Vector2 way)
    {
        var was = Now; if (Now is not (Act.Hurt or Act.Flying or Act.Held or Act.Dazed)) { Combo = 0; ComboDamage = 0; Juggles = 0; walled = false; } Combo++; next = null; Chain = ""; calm = 0; if (way.LengthSquared() > .001f) Yaw = MathF.Atan2(-way.X, -way.Y);
        // The first strikes of a great move hold whoever flies where the next one finds them.
        if (h.Super && h.Up == 0 && High > .05f && !Beaten) { Juggles++; Begin(Act.Flying, 9); hangs = h.Stun; floats = 0; Going = way * h.Push * .25f; slideLeft = 0; }
        else if (h.Up > 0 || High > .05f || Beaten) { Juggles++; float less = MathF.Pow(.84f, Math.Max(0, Juggles - 1)); Up = h.Up > 0 ? MathF.Max(h.Up * less, Beaten ? 6 : 2.4f) : h.Up < 0 ? h.Up : Beaten ? 6.5f : 5.2f * less; Going = way * (h.Away > 0 ? h.Away : h.Push * .35f + (Beaten ? 5 : 0)); High = MathF.Max(High, .05f); slideLeft = 0; floats = hangs = 0; Begin(Act.Flying, 9); }
        else { floats = 0; Begin(Act.Hurt, h.Stun); if (h.Push > 0) Shove(way * h.Push, .2f); }
    }
    internal void Ward(in Harm h, Vector2 way) { Begin(Act.Guarded, h.Heavy ? .30f : .20f); Shove(way * (h.Push * .6f + (h.Heavy ? 5 : 2)), .16f); calm = 0; }
    /// <summary>Whoever is in the middle of being struck stays there until the big one arrives: on the ground reeling, in the air almost hanging.</summary>
    internal void Reel(float time) { if (Now == Act.Flying) { hangs = time; Going *= .25f; High = MathF.Max(High, .3f); } else if (Length - Clock < time) Length = Clock + time; slideLeft = 0; }
    float floats, hangs;
    internal void Daze(float time) { Begin(Act.Dazed, time); Chain = ""; next = null; slideLeft = 0; }
    internal void Take(float time) { Begin(Act.Held, time); Going = default; slideLeft = 0; Up = 0; next = null; }

    // ───────────── one step ─────────────
    internal void Tick(float dt)
    {
        /* The next blow of a string may be asked for as early as one likes: it waits for the one before it. */ if (next is not null && !(Now == Act.Attack && next is "L" or "H")) { nextLeft -= dt; if (nextLeft <= 0) next = null; } if (Stop > 0) { Stop -= dt; return; } Clock += dt; chainLeft -= dt; calm += dt; if (Boss is not null) Mend(dt); if (Now != Act.Dodge) Dodges = MathF.Min(Feel.Dodges, Dodges + dt / Feel.DodgeRefill);
        if (Guarding) { GuardFor += dt; Guard = MathF.Max(1, Guard - dt * 7); } else { GuardFor = 0; if (calm > .7f && Boss is null) Guard = MathF.Min(100, Guard + dt * 26); } if (Now == Act.Free && Wish.LengthSquared() < .1f || Guarding) Idle += dt; else if (Now is not (Act.Down or Act.Held or Act.Hurt)) Idle = 0;
        var to = Foe.Pos - Pos; float far = to.Length(); var v = Vector2.Zero; if (next is not null) Try(); var wish = Wish.LengthSquared() > 1 ? Vector2.Normalize(Wish) : Wish;
        switch (Now)
        {
            case Act.Free: { if (Boss is null) Face(to, dt); else Swivel(to, dt); v = Guarding ? wish * Feel.Guarding : Walk(wish, to); if (Air) v = Going = Vector2.Lerp(Going, v, MathF.Min(1, dt * 5)); break; }
            case Act.Attack:
            {
                var a = Blow!; float pace = a.Walks ? 1 : a.Heavy ? Feel.Heavy : Feel.Light; if (Boss is not null && a.Way == Way.Rush && !landed) { v = Storm(a, far); break; } if (a.Way == Way.Rush && !landed) { bool there = far < Touch + .9f; if (there || Clock > a.Reach / a.Speed + a.Lead) { landed = true; Clock = MathF.Max(Clock, a.Lead); if (there) Bout.Land(this, a); Length = Clock + a.Rest; dash = default; } else { if (far > .1f) { dash = to / far * a.Speed; Yaw = MathF.Atan2(to.X, to.Y); } v = dash; } break; }
                if (!landed && Clock >= a.Lead) { landed = true; struck = 1; if (a.Slam && Air) { landed = false; Up = -30; } else Bout.Land(this, a); } else if (landed && a.Way != Way.Rush && struck < a.Count && Clock >= a.Lead + struck * a.Gap) { struck++; Bout.Land(this, a); }
                if (Now != Act.Attack) break; if (!a.Raised || Clock < a.Lead - .12f) v = Walk(wish, to) * pace; if (far < Touch + .7f && Vector2.Dot(v, to) > 0) v -= to / far * Vector2.Dot(v, to) / far; if (Air) { v = Going = Vector2.Lerp(Going, v, MathF.Min(1, dt * 4)); if (!a.Slam && !landed) Up = MathF.Max(Up, -1); }
                if (Clock >= Length && landed) Free(Feel.Wait); break;
            }
            case Act.Dodge: { float k = MathF.Min(1, Clock / Feel.DodgeTime); v = k >= 1 ? wish * 3 : dash * (Feel.DodgeLength / Feel.DodgeTime) * (1.45f - .9f * k); if (Clock >= Length) Free(0); break; }
            case Act.Guarded or Act.Hurt or Act.Dazed: if (Clock >= Length) { Free(0); Combo = 0; ComboDamage = 0; } break;
            case Act.Down: if (Clock >= Length) { if (Beaten) { Begin(Act.Out, 99); break; } Begin(Act.Rising, Feel.Rising); Bout.Tell(What.Rises, this); } break;
            case Act.Rising: Face(to, dt); if (Clock >= Length) { Free(0); Combo = 0; ComboDamage = 0; Juggles = 0; } break;
            case Act.Grab: if (!landed && Clock >= Feel.GrabLead) { landed = true; Bout.Seize(this); } if (Now == Act.Grab) { v = Clock < Feel.GrabLead && far > 1.2f ? to / far * 5 : default; if (Clock >= Length) Free(0); } break;
            case Act.Throwing: if (Clock >= Length) { Bout.Hurl(this); Free(0); } break;
            case Act.Held: if (Clock >= Length) { Going = default; Up = 0; Begin(High > .1f ? Act.Flying : Act.Hurt, High > .1f ? 9 : .2f); } break;
            case Act.Super: if (Run is null || Run.Loose) Free(0); break;
        }
        if (Now == Act.Flying) { v = Going; Going *= MathF.Exp(-dt * .5f); }
        if (slideLeft > 0) { float k = MathF.Min(dt, slideLeft) / dt; slideLeft -= dt; v = Now is Act.Hurt or Act.Guarded or Act.Dazed ? slide * k * (.35f + 3.2f * MathF.Max(0, slideLeft)) : Vector2.Dot(slide, v) > slide.LengthSquared() ? v : slide * k; } if (Boss is { Fixed: true }) Moving = default; else if (Now is not (Act.Held or Act.Super)) { Pos += v * dt; Moving = v; } else Moving = default;
        if (Boss is not null) { Soar(dt); return; }
        if (Now is not (Act.Held or Act.Super) && (Air || Now == Act.Flying))
        {
            floats -= dt; hangs -= dt; if (Now == Act.Flying && hangs > 0) { /* A great move that comes out of a string keeps whoever flies where its first strike finds them. */ Up += ((.6f - High) * 8 - Up) * MathF.Min(1, dt * 12); High = MathF.Max(.05f, High + Up * dt); return; }
            Up -= Feel.Gravity * (Now == Act.Flying ? floats > 0 ? .12f : 1 + .10f * Juggles : 1) * dt; High += Up * dt; if (High <= 0) { High = 0; float fell = Up; Up = 0; if (Now == Act.Flying) { Begin(Act.Down, Beaten ? .9f : Feel.Lying); Going = default; Bout.Tell(What.Falls, this, amount: -fell); } else { if (Now == Act.Attack && Blow is { Slam: true } a && !landed) { landed = true; Clock = a.Lead; Bout.Land(this, a); Bout.Tell(What.Slams, this, a); } else if (Now == Act.Attack && Chain.StartsWith('a')) Free(0); Bout.Tell(What.Lands, this); } }
        }
    }
    public Vector2 Moving { get; private set; }
    void Face(Vector2 to, float dt) { if (to.LengthSquared() < .01f) return; float want = MathF.Atan2(to.X, to.Y), d = MathF.IEEERemainder(want - Yaw, MathF.Tau); Yaw += d * (1 - MathF.Exp(-dt * Feel.Turn)); }
    /// <summary>Quick towards the opponent, a little less to the side, slowest away from them.</summary>
    Vector2 Walk(Vector2 wish, Vector2 to) { if (wish.LengthSquared() < .01f) return default; float c = to.LengthSquared() < .01f ? 0 : Vector2.Dot(Vector2.Normalize(wish), Vector2.Normalize(to)); return wish * (c > 0 ? Feel.Side + (Feel.Run - Feel.Side) * c : Feel.Side + (Feel.Back - Feel.Side) * -c) * Kit.Pace; }
    public void Free(float wait) { Now = Act.Free; Clock = 0; Blow = null; chainLeft = wait; if (wait <= 0) Chain = ""; }
    /// <summary>Thrown against the flames at the edge: back again, once in a row.</summary>
    internal bool Bounce(Vector2 inward) { if (Now != Act.Flying || walled || Vector2.Dot(Going, inward) > -5) return false; walled = true; Going = inward * 4.5f; Up = 7; return true; }
    internal void Wins() { Begin(Act.Won, 99); High = 0; }
}
