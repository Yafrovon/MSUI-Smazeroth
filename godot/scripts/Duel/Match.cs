using Arpg.Client.Vfx;
using Arpg.Client.World;
using Godot;
using Legends.Core;
using Legends.Duel;
using Act = Legends.Duel.Act;
using N2 = System.Numerics.Vector2;
namespace Legends;

/// <summary>What somebody looks like: whose people, which face, and which tier of armour. -1 is what one begins with.</summary>
public sealed record Guise(string Race, string Sex = "Male", int[]? Face = null, int Tier = -1, /* how much of that tier has been won already */ int Pieces = 8);
/// <summary>Who fights whom, where, and who moves them.</summary>
public sealed record Bill(string A, string B, string Realm = "nagrand", int PlayerA = 1, int PlayerB = 0, float Skill = 1, int[]? GreatA = null, int[]? GreatB = null, /* a boss instead of the second fighter */ string? Boss = null, Guise? LookA = null, Guise? LookB = null, /* how long a round is, and how many to win */ float Long = 60, int Goal = 2, /* what armour adds in the campaign */ float Force = 1, float Takes = 1)
{
    /// <summary>The middle of the ring, in yards from where the arena begins.</summary>
    public static readonly Dictionary<string, Vector2> Middles = new() { ["nagrand"] = new(1, -2) }; public Boss? Lord => Boss is null ? null : Bosses.Of(Boss);
    static Super[] Greats(string cls, int[]? nr) => nr is { Length: 3 } ? [.. nr.Select(n => Supers.Of(cls, n))] : Supers.Chosen(cls); public Super[] SupersA => Greats(A, GreatA); public Super[] SupersB => Greats(B, GreatB);
}

/// <summary>A fight that one sees: the rules go on in steps of a sixtieth of a second, and this draws the two, their great moves, everything that flies, the ring and the camera.</summary>
public sealed partial class Match : Node3D
{
    static Game G => Game.It; public readonly Bill Bill; public readonly Bout Bout; public readonly Fighter A, B; public Vector3 Mid; public readonly Rig Straw; public readonly MatchHud Hud; readonly Brain?[] brains; public readonly Hands?[] Hands; readonly List<(Moment M, float Was)> moments = []; readonly List<Dart> darts = []; float acc; public bool Paused; public int Greats; public readonly List<string> Log = [];
    public Vector3 At(N2 p, float high) => new(Mid.X + p.X, Ground(p) + high, Mid.Z + p.Y);
    /// <summary>The arena's own gates, shut. They stand where the server puts them, as x, y, height and turn.</summary>
    static readonly Dictionary<string, (int Look, float X, float Y, float Z, float Turn)[]> gates = new() { ["nagrand"] = [(7031, 4023.71f, 2981.78f, 10.70f, -2.64879f), (7031, 4090.06f, 2858.44f, 10.24f, .492804f), (7032, 4081.18f, 2874.97f, 12.39f, .492804f), (7032, 4031.85f, 2966.83f, 12.65f, -2.64879f)] };
    void Shut() { foreach (var g in gates.GetValueOrDefault(Bill.Realm, [])) if (Cast.Thing(g.Look) is { } n) { AddChild(n); n.Position = G.Local(g.X, g.Y, g.Z); n.Rotation = new(0, g.Turn + Mathf.Pi / 2, 0); } }
    // The floor of an arena is nowhere quite level. It is measured once a yard before the fight, and everybody stands on what lies between.
    const int Wide = 74; readonly float[,] floor = new float[Wide * 2 + 1, Wide * 2 + 1];
    void Measure()
    {
        var here = Realm.All[Bill.Realm]; var known = new bool[Wide * 2 + 1, Wide * 2 + 1]; for (int x = -Wide; x <= Wide; x++) for (int z = -Wide; z <= Wide; z++) { floor[x + Wide, z + Wide] = Mid.Y; if (Bout.Stage.Room(new(x, z), out _) < -2.5f || G.Floor(new(Mid.X + x, Mid.Y + here.Rise, Mid.Z + z), here.Rise + here.Drop) is not { } y || y - Mid.Y < (Bill.Realm == "nagrand" ? -3.2f : -here.Drop) || y - Mid.Y > (Bill.Realm == "nagrand" ? 1.4f : here.Rise - .1f)) continue; floor[x + Wide, z + Wide] = y; known[x + Wide, z + Wide] = true; }
        // Under a pillar and behind a wall the floor goes on as it was beside it.
        for (int round = 0; round < 4; round++) { var next = (bool[,])known.Clone(); for (int x = 1; x < Wide * 2; x++) for (int z = 1; z < Wide * 2; z++) { if (known[x, z]) continue; float sum = 0; int many = 0; for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) if (known[x + i, z + j]) { sum += floor[x + i, z + j]; many++; } if (many == 0) continue; floor[x, z] = sum / many; next[x, z] = true; } known = next; }
    }
    public float Ground(N2 p) { float x = Math.Clamp(p.X + Wide, 0, Wide * 2 - .001f), z = Math.Clamp(p.Y + Wide, 0, Wide * 2 - .001f); int i = (int)x, j = (int)z; float u = x - i, v = z - j; return (floor[i, j] * (1 - u) + floor[i + 1, j] * u) * (1 - v) + (floor[i, j + 1] * (1 - u) + floor[i + 1, j + 1] * u) * v; } N2 Flat(Vector3 v) => new(v.X - Mid.X, v.Z - Mid.Z); Fighter F(Duelist d) => d == A.Rules ? A : B;
    public Match(Bill bill, Vector3 mid, int seed)
    {
        Bill = bill; Mid = mid; PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; Boss = bill.Lord; var a = new Duelist(0, Kit.Of(bill.A), bill.SupersA); var b = Boss is { } lord_ ? new Duelist(1, lord_, bill.Skill < .8f ? .72f : bill.Skill > 1.3f ? 1.3f : 1, bill.Skill < .8f ? .85f : bill.Skill > 1.3f ? 1.12f : 1) : new Duelist(1, Kit.Of(bill.B), bill.SupersB); Bout = new Bout(a, b, Duel.Stage.Of(bill.Realm)) { Heard = Hear, FallenTime = Boss is null ? 3.4f : 4.4f, IntroTime = 3.4f, Long = bill.Long, Goal = Boss is null ? bill.Goal : 1, Endless = Boss is not null || bill.Long <= 0 }; a.Force = bill.Force; a.Takes = bill.Takes; Life One(string cls, bool second) => Wearing.Of(cls, Menu.Seen(bill, !second), (second ? bill.LookB : bill.LookA)?.Pieces);
        A = new Fighter(this, a, One(bill.A, false)); B = Boss is { } big ? new Fighter(this, b, big) : new Fighter(this, b, One(bill.B, true)); A.Foe = B; B.Foe = A; Straw = new Rig(Cast.Creature(18849, []) ?? Cast.Hero(A.Life)) { Visible = false }; brains = [bill.PlayerA > 0 ? null : new Brain(a, bill.Skill, seed), bill.PlayerB > 0 || Boss is not null ? null : new Brain(b, bill.Skill, seed + 1)]; if (Boss is not null) lord = new Overlord(b, bill.Skill, seed + 1); Hands = [bill.PlayerA > 0 ? new Hands(this, a, 1, bill.PlayerB > 0) : null, bill.PlayerB > 0 && Boss is null ? new Hands(this, b, 2, bill.PlayerA > 0) : null]; Hud = new MatchHud(this); if (Main.Has("--parade")) Parade = new Parade(Bout, seed); Measure();
    }
    /// <summary>For films: both show all ten of their great moves.</summary>
    public readonly Parade? Parade;
    public override void _Ready() { Shut(); Fill(); Mist(); AddChild(A); AddChild(B); AddChild(Straw); Straw.Position = Vector3.Down * 60; A.Fresh(); B.Fresh(); A.Show(.016f, 1, false); B.Show(.016f, 1, false); Camera(.016f, true); Daylight(1); }

    // ───────────── time ─────────────
    float slow, slowTo = 1;
    /// <summary>For so many real seconds everything runs slower.</summary>
    public void Slow(float seconds, float to) { if (Game.Slowly || to < .1f) if (seconds > slow || to < slowTo) { slow = Math.Max(slow, seconds); slowTo = to; } }
    public float Pace(float real) { if (Paused) return 0; if (slow <= 0) return 1; slow -= real; if (slow <= 0) { slowTo = 1; return 1; } return slow < .12f ? Mathf.Lerp(1, slowTo, slow / .12f) : slowTo; }

    // ───────────── a picture ─────────────
    public void Step(float dt, float real)
    {
        if (!Paused)
        {
            if (gong >= 0 && (gong -= dt) < 0) Sounds.Play("match/gong", null, -2);
            acc += Math.Min(dt, .1f); while (acc >= Bout.Step || /* A new round is told in the same picture in which the two are put back, or that one would be empty. */ Bout.Phase == Phase.Intro && Bout.Clock == 0 && Bout.Round > 1) { acc -= Bout.Step; A.Keep(); B.Keep(); for (int i = 0; i < moments.Count; i++) moments[i] = (moments[i].M, moments[i].M.Run!.Clock); if (!Main.Has("--still")) foreach (int i in new[] { 0, 1 }) { brains[i]?.Tick(Bout.Step); Hands[i]?.Tick(); } if (!Main.Has("--still")) Reign(Bout.Step); Parade?.Tick(); Bout.Tick(); }
            float k = Math.Max(0, acc / Bout.Step); bool hush = Bout.Hush > 0 && Bout.Phase == Phase.Fight; A.Show(dt, k, hush && Bout.Quiet != A.Rules); B.Show(dt, k, hush && Bout.Quiet != B.Rules);
            foreach (var x in moments.ToArray()) { var (m, was) = x; var r = m.Run!; float clock = r.Over || !Bout.Runs.Any(q => q.Run == r) ? m.Clock + dt * r.What.After : Math.Max(m.Clock, Mathf.Lerp(was, r.Clock, k)); if (m.Show(dt, clock, m.By!.GlobalPosition)) continue; m.Leave(); if (m.By.Moment == m) m.By.Moment = null; moments.Remove(x); } foreach (var d in darts) d.Put(k); Haze(dt); Smoulder(dt, k);
            dim = Mathf.MoveToward(dim, hush ? .30f : moments.Any(x => !x.M.Loose && !x.M.Broken) ? .72f : 1, real * (hush ? 9 : 2.4f)); Daylight(dim);
        }
        Camera(real, false); Hud.Tick(dt, real); /* Behind the title the two stand to the right of the words. */ G.Eye.HOffset = G.Showing ? -G.Eye.GlobalPosition.DistanceTo((A.Chest + B.Chest) / 2) * .34f : 0;
    }
    float dim = 1, dimmed = -1;
    /// <summary>Late light over the arena, so that spells can be seen. It goes down for a moment when somebody begins a great move.</summary>
    void Daylight(float k)
    {
        if (Math.Abs(k - dimmed) < .004f) return; dimmed = k; void Set(string n, Vector3 v) => RenderingServer.GlobalShaderParameterSet(n, v * k); if (Bill.Realm != "nagrand" && Light(Bill.Realm) is var l) { Set("wow_ambient", l.Fill); Set("wow_diffuse", l.Sun); Set("wow_fog", l.Haze); RenderingServer.GlobalShaderParameterSet("wow_fog_start", l.Near); RenderingServer.GlobalShaderParameterSet("wow_fog_end", l.Far); RenderingServer.GlobalShaderParameterSet("wow_room_soft", 1f); } else { Set("wow_ambient", new(.43f, .39f, .47f)); Set("wow_diffuse", new(1.02f, .74f, .50f)); Set("wow_fog", new(.42f, .30f, .27f)); } RenderingServer.GlobalShaderParameterSet("wow_sun", new Vector3(-.62f, .42f, .66f).Normalized()); G.Heaven.EnergyMultiplier = .25f + .75f * k;
    }

    // ───────────── what the rules tell ─────────────
    void Hear(Event e)
    {
        var f = F(e.Who); if (Main.Trying && e.What is What.Great or What.Out or What.Wins or What.Round or What.Broken or What.Cracks or What.Seizes or What.Wall) Log.Add($"{Bout.Total:0.0} {f.Class} {e.What} {e.Text}");
        switch (e.What)
        {
            case What.Lays: Lays(e); break; case What.Burns: Burns(e.Id); break; case What.Rages: B.Rages((int)e.Amount); Utter("rage" + (int)e.Amount, Boss!.Cries.ElementAtOrDefault((int)e.Amount - 1), true); Hud.Said(e.Amount > 1 ? "Final stage" : "Stage two", .1f, 1.2f); Crowd(-6); break;
            case What.Begins: f.Begins(e.Blow!); break; case What.Spell: f.Goes(e.Blow!); break; case What.Slams: f.Slams(e.Blow!); break; case What.Jumps: f.Jumps(); break; case What.Lands: f.Lands(); break; case What.Rolls: f.Rolls(); break;
            case What.Hits: { bool great = e.Blow is null && e.Text != ""; f.Struck(e.Blow, e.Amount, e.Text, e.Heavy, great); Shake(great ? .35f : e.Heavy ? .26f : .11f); Hud.Hit(f, e.Text == "armour"); if (great && e.Amount > 14 || f.Rules.Combo is 12 or 20) Crowd(-6); if (great && e.Amount > 7) Slow(e.Amount > 20 ? .75f : .45f, e.Amount > 20 ? .16f : .24f); else if (e.Blow is { End: true, Damage: > 9 } && GD.Randf() < .5f) Slow(.30f, .30f); break; }
            case What.Blocks: f.Wards(e.Blow, e.Heavy); Shake(e.Heavy ? .2f : .08f); break; case What.Parries: f.Turns(); Hud.Word(f, "Parry"); Slow(.20f, .08f); Shake(.25f); break; case What.Cracks: if (f.Boss is not null) { Hud.Said("Broken", 0, .9f); f.Growls("wound", 4); Fx.Ring(f.GlobalPosition, f.Tall * 1.6f, new(1, .85f, .4f), .5f); } else Hud.Word(f, "Guard broken"); Fx.Ring(f.Chest, 2.4f, new(1, .85f, .4f), .4f); Fx.Sparks(f.Chest, 40); Sounds.Play("parry/heavy", f.GlobalPosition, 5); Slow(.30f, .15f); Shake(.4f); break;
            case What.Dodges: if (e.Blow is null or { End: true }) Hud.Word(f, "Dodged"); break; case What.Falls: f.Falls(e.Amount); break; case What.Wall: { touched = 1; Bout.Stage.Room(f.Rules.Pos, out var free); Fx.Dashed(f.GlobalPosition, new(free.X, 0, free.Y)); Sounds.Play("spell/Thunder Clap/cast", f.GlobalPosition, -1); Sounds.Play("crit/0/flesh", f.GlobalPosition, 2); Shake(.45f); Slow(.24f, .3f); break; }
            case What.Grabs: f.Grabs(); break; case What.Seizes: f.Seizes(); break; case What.Throws: f.Throws(); break; case What.Breaks: Hud.Word(f, "Escaped"); Sounds.Play("parry/heavy", f.GlobalPosition); break; case What.Tech: Hud.Word(f, "Recovered"); break;
            case What.Great: Begin(f, e.Who.Run!); break; case What.Broken: foreach (var (m, _) in moments) if (m.By == f && !m.Loose) { m.Break(); Fx.Fizzle(f.Chest, Tone(f)); } break;
            case What.Shot: if (Bout.Shots.FirstOrDefault(s => s.Id == e.Id) is { } shot) { var d = new Dart(this, f, shot); darts.Add(d); G.World.AddChild(d); if (e.Blow!.End) Sounds.Play($"spell/{e.Blow.Spell}/cast", f.GlobalPosition); else Sounds.Play("spell/Arcane Explosion/cast", f.GlobalPosition, -13); } break;
            case What.Clash: if (darts.FirstOrDefault(d => d.Id == e.Id) is { } hit) { darts.Remove(hit); hit.End(e.Amount > 0); } break;
            case What.Drops: f.Calls(e.Blow!, At(e.At, 0)); break; case What.Drop: Shake(.24f); break; case What.Slips: f.Slips(e.Blow!, At(e.At, 0)); break;
            case What.Round when Boss is not null: Clear(); A.Fresh(); B.Fresh(); greet = 2; gong = 2.1f; anew = 3; Camera(.016f, true); break;
            case What.Round: Clear(); A.Fresh(); B.Fresh(); Bout.IntroTime = Bout.Round == 1 && Bill.Realm != "" ? 3.4f : 1.5f; Hud.Said($"Round {Bout.Round}", Bout.Round == 1 ? 2.1f : .25f, 1.1f); gong = Bout.Round == 1 ? 2.1f : .25f; if (Bout.Round == 1) { greet = 0; } anew = 3; Camera(.016f, true); break;
            case What.Fight: Hud.Said("Fight!", 0, .8f); Sounds.Play("match/fight", null, -4); Crowd(-9); break;
            case What.Out when f.Boss is not null: Hud.Said("Slain", .3f, 2.6f); Slow(1.6f, .16f); Shake(.9f); fallen = f; Utter("death", null, true); f.Growls("death", 5); Sounds.Play("spell/Execute/cast", f.GlobalPosition, 3); Crowd(0); break; case What.Out: if (Boss is not null && !Utter("slay", null, true)) B.Growls("slay", 4); Hud.Said(e.Who.Foe.Health >= 100 ? "Perfect" : "K.O.", .12f, 1.8f); Slow(1.25f, .18f); Shake(.5f); fallen = f; Sounds.Play("spell/Execute/cast", f.GlobalPosition, 3); Crowd(-2); break; case What.Time: Hud.Said("Time", 0, 1.6f); Sounds.Play("match/gong", null, -4); break; case What.Wins: if (f.Boss is null) f.Cheers(); if (Boss is null) Hud.Said($"{f.Class} wins", .1f, 2.2f); else if (f.Boss is not null) Hud.Said("Defeated", .1f, 2.4f); victor = f; if (e.Text == "all") { Sounds.Play("match/victory", null, -5); Crowd(0); } break;
        }
    }
    /// <summary>The people on the stands, never twice in a short time.</summary>
    void Crowd(float louder) { if (G.Showing || Bout.Total - cheered < 2.5f && louder < 0) return; cheered = Bout.Total; Sounds.Play("match/crowd", null, louder - 3); }
    float gong = -1, cheered = -9; int greet; Fighter? fallen, victor; static Color Tone(Fighter f) => f.Class switch { "Paladin" => new(1, .80f, .36f), "Shaman" => new(.36f, .66f, 1), "Mage" => new(1, .42f, .88f), "Priest" => new(.86f, .72f, 1), "Rogue" => new(.68f, .34f, 1), "Hunter" => new(.80f, .95f, .30f), "Warlock" => new(.42f, 1, .20f), "Druid" => new(1, .60f, .16f), _ => new(1, .36f, .16f) };
    void Begin(Fighter f, Duel.Run run)
    {
        Greats++; var s = run.What; var m = Fx.Moment(f.Class, s.Nr); f.Moment = m; Fx.Kindle(f, Tone(f), s.Level); Sounds.Play("glint", f.GlobalPosition, 2); Hud.Great(f, s); m.Begin(this, f, run); moments.Add((m, run.Clock));
    }
    /// <summary>Everything that is under way is taken away: a new round.</summary>
    void Clear() { foreach (var (m, _) in moments) { m.Break(); m.Leave(); if (m.By!.Moment == m) m.By.Moment = null; } moments.Clear(); foreach (var d in darts) d.End(false); darts.Clear(); Douse(); fallen = victor = null; }
    public void Finish() { Clear(); G.Eye.HOffset = 0; RenderingServer.GlobalShaderParameterSet("wow_room_soft", 0f); Engine.TimeScale = 1; Hud.QueueFree(); QueueFree(); }

    // ───────────── camera ─────────────
    float trauma, side = float.NaN, dist = 9, tilt = 8, wide = 46, great, lean, down; Vector3 look, seenAt; Fighter? close; float[] view = [90, 8, 9, 1.4f, 0, 46];
    public void Shake(float a) => trauma = Math.Min(1, trauma + a * Game.Shaking); /// <summary>Where a player's keys point to: right and into the picture.</summary>
    public N2 Wish(Vector2 push) { if (float.IsNaN(side)) return default; var back = new Vector3(Mathf.Sin(side), 0, Mathf.Cos(side)); var right = new Vector3(back.Z, 0, -back.X); var v = right * push.X - back * push.Y; return new(v.X, v.Z); }
    static float Near(float from, float to, float rate, float dt) => Mathf.Lerp(from, to, 1 - MathF.Exp(-dt * rate));
    /// <summary>For the tests: which great moves are on, and where.</summary>
    public string Doing => string.Join(", ", moments.Select(x => $"{x.M.Run!.What.Name} at {x.M.Clock:0.00}")) is { Length: > 0 } s ? s : $"{A.Rules.Blow?.Name} / {B.Rules.Blow?.Name}";
    /// <summary>For the tests: what the camera is doing.</summary>
    public string Eyeing => $"wants {dist:0.0}, stands {down:0.0}, close {lean:0.00}, turned {Mathf.RadToDeg(side):0}, swung {Mathf.RadToDeg(swung):0}, sweep {sweep}";
    // ───────────── between walls and pillars ─────────────
    /// <summary>How far away the camera can stand on one side, with nothing between it and either of the two.</summary>
    float Clear(float angle, float want, N2 a, N2 b, float beside = 1.5f)
    {
        if (Boss is not null)
        {
            // From high up one sees over a wall, but a roof can be in the way where the floor is free. So here it looks for itself: at both, to the left and right of them, and at the floor in front.
            var m = (a + b) / 2; var to = new N2(MathF.Sin(angle), MathF.Cos(angle)); float low = Ground(m), dip = Mathf.DegToRad(23); Vector3 At(N2 p, float up) => new(Mid.X + p.X, low + up, Mid.Z + p.Y); var eye = At(m + to * want * MathF.Cos(dip), want * MathF.Sin(dip) + 1.6f); float part = 1; var beside_ = new N2(to.Y, -to.X) * 5;
            foreach (var (p, up) in new[] { (a, 1.4f), (b, Boss.Tall * .4f), (m + beside_, 1.2f), (m - beside_, 1.2f), (m + to * Math.Min(7, want * .35f), .8f) }) { if (Bout.Stage.Room(p, out _) < .4f && p != a && p != b) continue; var from = At(p, up); if (G.Ray(from, eye) is { } hit) part = Math.Min(part, hit.At.DistanceTo(from) / Math.Max(.1f, eye.DistanceTo(from))); } return Math.Max(3, want * part);
        }
        var mid = (a + b) / 2; var way = new N2(MathF.Sin(angle), MathF.Cos(angle)); var stage = Bout.Stage; for (float d = want; d > 3; d -= want > 12 ? .8f : .4f) { var c = mid + way * d; if (stage.Room(c, out _) > .7f && stage.Sees(a, c, beside) && stage.Sees(b, c, beside)) return d; } return 3;
    }
    /// <summary>How far back the camera stands in an ordinary exchange: both with floor around them, and never so near that it has to go in and out with every step.</summary>
    static float Room(float far) => Math.Clamp((far + 5.0f) / 1.42f, 8.2f, 34);
    /// <summary>
    /// Great moves that are larger than a fight's picture. For them the camera goes back in one sweep, straight out of the close look, until all of it can be seen: how far away, and how high above the floor it looks. The others stay near.
    /// </summary>
    static readonly Dictionary<string, (float Far, float High)> Vistas = new()
    {
        ["Paladin 1"] = (18, 4.4f), ["Paladin 2"] = (15, 2.2f), ["Paladin 3"] = (18, 4.2f), ["Paladin 4"] = (17, 2.6f), ["Paladin 7"] = (16, 3.4f), ["Paladin 9"] = (16.5f, 3.4f),
        ["Warrior 3"] = (17, 3.6f), ["Warrior 4"] = (17, 3.0f), ["Warrior 9"] = (18, 4.2f), ["Warrior 10"] = (20, 5.0f),
        ["Mage 1"] = (19, 4.6f), ["Mage 3"] = (17, 2.6f), ["Mage 4"] = (16, 3.0f), ["Mage 6"] = (19, 3.8f), ["Mage 9"] = (16.5f, 3.2f), ["Mage 10"] = (17, 3.0f),
        ["Shaman 1"] = (16, 3.4f), ["Shaman 2"] = (17, 3.2f), ["Shaman 3"] = (16, 3.2f), ["Shaman 5"] = (19, 3.0f), ["Shaman 6"] = (17.5f, 3.2f), ["Shaman 8"] = (17, 4.0f), ["Shaman 9"] = (20, 5.2f),
        ["Rogue 4"] = (15, 2.6f), ["Rogue 6"] = (15, 3.4f), ["Rogue 10"] = (15, 2.4f),
        ["Hunter 2"] = (20, 3.0f), ["Hunter 3"] = (17, 4.4f), ["Hunter 4"] = (16, 2.9f), ["Hunter 5"] = (18, 3.6f), ["Hunter 8"] = (16, 3.0f), ["Hunter 9"] = (22, 4.4f), ["Hunter 10"] = (18, 4.0f),
        ["Warlock 1"] = (19, 4.4f), ["Warlock 3"] = (19, 4.6f), ["Warlock 5"] = (18, 3.4f), ["Warlock 6"] = (17, 3.2f), ["Warlock 7"] = (21, 2.6f), ["Warlock 8"] = (18.5f, 3.8f), ["Warlock 10"] = (16, 2.8f),
        ["Druid 1"] = (18, 4.4f), ["Druid 2"] = (15, 2.6f), ["Druid 4"] = (21, 5.4f), ["Druid 5"] = (17, 2.8f), ["Druid 6"] = (20, 5.2f), ["Druid 7"] = (16, 2.4f), ["Druid 8"] = (17, 3.2f), ["Druid 9"] = (20, 4.4f), ["Druid 10"] = (24, 6.2f),
        ["Priest 2"] = (18, 4.2f), ["Priest 5"] = (13, 3.4f), ["Priest 6"] = (17, 2.8f), ["Priest 8"] = (19, 4.4f), ["Priest 9"] = (19, 4.6f), ["Priest 10"] = (17, 4.0f),
    };
    float chosen = float.NaN, think; bool shut;
    /// <summary>
    /// Straight from the side is best. Where a wall or a pillar is in the way, the camera looks for the nearest place around the two from which both can be seen, and stays with it until another one is clearly better.
    /// </summary>
    float Best(float want, float far, N2 a, N2 b, float dt)
    {
        /* For a wide view the side is chosen that has room for all of it, and pillars well away from it, since the two go on moving. */ bool far_ = sweep && great > .05f; think -= dt; float need = far_ ? Math.Max(Room(far), view[2]) : Room(far), beside = far_ ? 3.2f : 1.5f; float Cost(float angle)
        {
            float off = Mathf.AngleDifference(want, angle), slant = Math.Abs(MathF.Cos(off)), d = need * (.6f + .4f * slant), free = Clear(angle, d, a, b, beside); float c = (d - free) * .75f + (1 - slant) * 3.2f + Math.Abs(Mathf.AngleDifference(side, angle)) * .55f; if (free < 3.5f) c += 12; if (Math.Abs(off) > Mathf.Pi / 2) c += 3; return c;
        }
        float straight = Cost(want); shut = Clear(side, Room(far) * .8f, a, b) < Math.Min(5.5f, Room(far) * .5f); if (straight < .8f) { chosen = float.NaN; return want; } if (think > 0 && !float.IsNaN(chosen)) return want + chosen; think = .12f;
        float held = float.IsNaN(chosen) ? straight : Cost(want + chosen) - .5f, best = held; float to = float.IsNaN(chosen) ? 0 : chosen; for (int i = -17; i <= 18; i++) { float o = i * Mathf.Pi / 18, c = Cost(want + o); if (c < best) { best = c; to = o; } } chosen = to; return want + to;
    }
    float swung, opened, let, lift; bool sweep;
    /// <summary>Close to a wall there is no room to step back. Then the camera turns and opens just as far as it takes to have both in the picture.</summary>
    void Hold(Vector3 eye, ref Vector3 see, ref float fov, Vector3 a, Vector3 b, float dt)
    {
        var ahead = (see - eye) with { Y = 0 }; var size = GetViewport().GetVisibleRect().Size; float wide_ = size.X / Math.Max(1, size.Y), half = MathF.Atan(MathF.Tan(Mathf.DegToRad(fov / 2)) * wide_), lo = 9, hi = -9;
        foreach (var p in new[] { a, b }) { var d = (p - eye) with { Y = 0 }; float off = Math.Clamp(ahead.SignedAngleTo(d, Vector3.Up), -1.4f, 1.4f), body = MathF.Atan(1.0f / Math.Max(1.2f, d.Length())); lo = Math.Min(lo, off - body); hi = Math.Max(hi, off + body); }
        float turn = 0, more = 0; if (hi - lo > half * 2) { turn = (lo + hi) / 2; more = Math.Min(86, Mathf.RadToDeg(2 * MathF.Atan(MathF.Tan(Math.Min(1.25f, (hi - lo) / 2)) / wide_))) - fov; } else if (hi > half) turn = hi - half; else if (lo < -half) turn = lo + half;
        /* A close look has its own place; nothing of this may be left over when it ends. */ if (lean > .3f) { swung = opened = turn = more = 0; } swung = Near(swung, turn, 12, dt); opened = Near(opened, Math.Max(0, more), 12, dt); float w = 1 - lean; see = eye + (see - eye).Rotated(Vector3.Up, swung * w); fov = Math.Min(88, fov + opened * w);
    }
    (float K, float Add) angle = (1, 0);
    /// <summary>For a close look the camera takes the first place from which the other one is not in the way.</summary>
    (float, float) Free_(Fighter on, float aside, float near)
    {
        var foe = on == A ? B : A; if (foe.Rules.Now is Act.Out or Act.Down) return (1, 0); /* Who lies there is in nobody's way. */ var at = Flat(on.GlobalPosition); var other = Flat(foe.GlobalPosition); foreach (var (k, add) in new[] { (1f, 0f), (.5f, 0f), (0f, 0f), (0f, .5f), (0f, -.5f), (0f, 1f), (0f, -1f) }) { float a = side + Mathf.AngleDifference(side, on.Yaw) * aside * k + add; var way = new N2(MathF.Sin(a), MathF.Cos(a)); var d = other - at; float along = N2.Dot(d, way); if (along < .6f || (d - way * along).Length() > .4f + Math.Max(0, near - along) * .65f) return (k, add); }
        return (0, 0);
    }
    int anew; void Camera(float dt, bool jump)
    {
        if (Boss is not null) { Overlook(dt, jump); return; }
        /* A round begins with the first fighter on the left, under their own bar. The bodies stand there one picture later. */ if (anew > 0) { anew--; jump = true; }
        // From the side, so that both can be seen, as far away as they need. It turns with them and never cuts.
        Vector3 a = A.GlobalPosition, b = B.GlobalPosition; var d = (b - a) with { Y = 0 }; float far = d.Length(), low = (Ground(Flat(a)) + Ground(Flat(b))) / 2, top = Math.Max(a.Y, b.Y) - low - .3f; foreach (var (m, _) in moments) if (!m.Broken && m.Run is { } r && r.What.Goes.Length > 0) { /* Whoever leaps is awaited where the leap goes. */ float soon = (r.Hot ? Math.Max(m.Clock, r.What.Commit) : m.Clock) + .42f; top = Math.Max(top, r.What.Gone(soon).Y); } if (far > .05f) { var way = d / far; var back = new Vector3(-way.Z, 0, way.X); float want = Mathf.Atan2(back.X, back.Z); if (float.IsNaN(side) || jump) side = want; if (Math.Abs(Mathf.AngleDifference(side, want)) > Mathf.Pi / 2) want += Mathf.Pi; if (!jump) want = Best(want, far, Flat(a), Flat(b), dt); float turn = Mathf.AngleDifference(side, want), step = turn * (1 - MathF.Exp(-dt * (sweep && lean > .4f ? /* Nobody sees it turn while it is close to the hero. */ 11 : 3.4f * Math.Clamp(far / 3, .15f, 1)))), most = sweep && lean > .4f ? 7 : shut ? 4.2f : 2.2f; side += Math.Clamp(step, -dt * most, dt * most); }
        float need = Math.Max(Room(far), top > 1 ? (top + 5.0f) / .70f : 0); var mid = (a + b) / 2; mid.Y = low + 1.18f + need * .025f + Math.Clamp(top, 0, 8) * .5f; float tiltTo = 8.5f, wideTo = 46;
        // A great move says itself how much of it one has to see.
        var big = moments.Where(x => !x.M.Broken && x.M.Clock < x.M.Run!.What.Strokes.Max(s => s.End) + .5f).OrderByDescending(x => x.M.Run!.What.Level).Select(x => x.M).FirstOrDefault(); great = Mathf.MoveToward(great, big is null ? 0 : 1, dt * (big is null ? 1.6f : 4)); if (big is not null) { view = big.Seen; if (Vistas.TryGetValue(big.Run!.What.Key, out var wide_)) { view = [view[0], Math.Clamp(view[1], -5, 8), Math.Max(view[2], wide_.Far + Math.Max(0, far - 7) * .5f), wide_.High, 0, 46]; sweep = true; } else sweep = false; } if (great > 0) { float g = great * great * (3 - 2 * great) * (sweep ? 1 : .85f); need = Mathf.Lerp(need, Math.Max(need, view[2] * 1.04f), g); mid.Y = Mathf.Lerp(mid.Y, Math.Max(mid.Y, low + Math.Min(view[3], need * .30f)), g); tiltTo = Mathf.Lerp(tiltTo, Math.Clamp(view[1], -9, 13), g); wideTo = Mathf.Lerp(46, Math.Clamp(view.Length > 5 ? view[5] : 46, 44, 60), g); }
        if (jump) { look = mid; dist = need; tilt = tiltTo; wide = wideTo; lean = 0; } look = look.Lerp(mid, 1 - MathF.Exp(-dt * 9)); dist = Near(dist, need, need > dist ? top > 2.5f || need > dist * 1.35f ? 13 : 7 : 2.6f, dt); tilt = Near(tilt, tiltTo, 5, dt); wide = Near(wide, wideTo, 5, dt); var see = look; float round = side, dip = tilt, off = dist, fov = wide;
        // Close to whoever begins a great move, whoever has fallen, whoever has won, and to both as they come in.
        Fighter? on = null; let += dt; float nearTo = 3.9f, aside = .62f, quick = 11, high = 1.32f, lower = 3; if (Bout.Phase == Phase.Intro && Bout.Round == 1 && Bout.Clock < 2.15f && Bout.IntroTime > 3) { on = Bout.Clock < 1.05f ? A : B; nearTo = 3.4f; aside = .78f; quick = 60; if (greet == 0) { greet = 1; A.Greets(true); } else if (greet == 1 && on == B) { greet = 2; B.Greets(false); } } else if (Bout.Hush > 0 && Bout.Quiet is { } q && Bout.Phase == Phase.Fight) on = F(q); else if (victor is { } v) { on = v; nearTo = 4.4f; quick = 3; aside = .9f; } else if (fallen is { } o && Bout.Phase == Phase.Fallen && Bout.Clock < 1.0f) { on = o; nearTo = 6.2f; quick = 5; aside = .1f; high = 1; lower = 6; }
        if (on is not null) { let = 0; if (close != on && lean < .05f) seenAt = on.GlobalPosition; if (close != on || lean < .05f) angle = Free_(on, aside, nearTo); if (victor is null && fallen is null && Bout.Phase == Phase.Fight && A.Rules.Apart < 3.6f) nearTo += .9f; close = on; seenAt = seenAt.Lerp(on.GlobalPosition, 1 - MathF.Exp(-dt * 14)); if (quick > 50) { lean = 1; seenAt = on.GlobalPosition; } } lean = on is null ? Bout.Phase == Phase.Intro ? 0 : Near(lean, 0, moments.Count == 0 ? 5.5f : sweep ? /* The long way back begins softly. */ Mathf.Lerp(2, 9, Math.Min(1, let / .3f)) : 11, dt) : Near(lean, 1, quick, dt); if (lean < .003f) lean = 0;
        if (lean > 0 && close is { } c) { float l = lean; var front = c.Yaw; float to = side + Mathf.AngleDifference(side, front) * aside * angle.K + angle.Add; see = see.Lerp(seenAt + Vector3.Up * high, l); round = side + Mathf.AngleDifference(side, to) * l; off = Mathf.Lerp(off, nearTo, l); dip = Mathf.Lerp(dip, lower, l); fov = Mathf.Lerp(fov, 40, l); }
        var way_ = new Vector3(Mathf.Sin(round) * Mathf.Cos(Mathf.DegToRad(dip)), Mathf.Sin(Mathf.DegToRad(dip)), Mathf.Cos(round) * Mathf.Cos(Mathf.DegToRad(dip))); float free = Math.Min(off, Mathf.Lerp(Clear(side, off, Flat(a), Flat(b)), off, lean)); if (G.Ray(see, see + way_ * (free + .6f)) is { } wall) free = Math.Max(2.4f, wall.At.DistanceTo(see) - .5f); down = jump || free < down ? jump ? free : Math.Max(Near(down, free, sweep && great > .2f ? 7 : 20, dt), down - dt * 48) : Near(down, free, 3, dt); if (down > off) down = off; if (down < off - .1f) fov = Math.Min(78, Mathf.RadToDeg(2 * MathF.Atan(MathF.Tan(Mathf.DegToRad(fov / 2)) * off / down)));
        trauma = Math.Max(0, trauma - dt * 2.1f); float s_ = trauma * trauma, t = Main.Now / 1e6f; var rock = new Vector3(Mathf.Sin(t * 71), Mathf.Sin(t * 83 + 1), 0) * s_ * .30f; var eye = see + way_ * Math.Min(off, down); /* Over whatever lies at the foot of the walls it rises softly. */ float over = G.Floor(eye + Vector3.Up * 4, 9) is { } y ? Math.Max(0, y + .30f - eye.Y) : 0; lift = jump ? over : Near(lift, over, over > lift ? 9 : 3, dt); eye.Y += lift; Hold(eye, ref see, ref fov, a, b, jump ? 99 : dt); G.Eye.Fov = fov; G.Eye.LookAtFromPosition(eye, see); G.Eye.Position += G.Eye.Basis * rock; RenderingServer.GlobalShaderParameterSet("wow_cut_camera", G.Eye.GlobalPosition); RenderingServer.GlobalShaderParameterSet("wow_cut_feet", new Vector4(look.X, look.Y - 1.2f, look.Z, -1));
    }
}
