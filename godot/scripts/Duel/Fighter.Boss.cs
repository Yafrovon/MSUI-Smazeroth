using Arpg.Client.Vfx;
using Arpg.Client.World;
using Godot;
using Legends.Core;
using Legends.Duel;
using Act = Legends.Duel.Act;
using Attack = Legends.Duel.Attack;
using Way = Legends.Duel.Way;
using N2 = System.Numerics.Vector2;
namespace Legends;

/// <summary>A boss as one sees and hears it: one of the client's creatures, as large as its fight wants it. It has no strings, no rolls and no throws, only what its rules say and the weight with which it does it.</summary>
public sealed partial class Fighter
{
    public readonly Boss? Boss; float swirl, stamped, hurt, loft, gust; bool fell, away; string Voice_ => $"voice/{Boss!.Look}";
    public Fighter(Match ring, Duelist rules, Boss boss)
    {
        this.ring = ring; Rules = rules; Boss = boss; Life = Calling.New("Warrior", boss.Name); CollisionLayer = CollisionMask = 0; PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; voice = boss.Look.ToString(); Rig = Large(boss); AddChild(Rig); Tall = Rig.Tall; Wide = rules.Girth * 2; Rig.AddChild(shadow = Round.Shadow(boss.Fixed ? .1f : rules.Girth * 2.6f)); AddChild(Trail = new Trail(Rig)); Trail.Fit(1); AddChild(Sheath = new Sheath(Rig)); Callable.From(Sheath.Fit).CallDeferred(); shown = rules.Now; Keep(); Yaw = rules.Yaw;
        if (boss.Under > 0 && Cast.Creature(boss.Under, []) is { } low) { low.Root.Scale *= rules.Girth * 2.5f / Cast.Broad(low); AddChild(low.Root); low.Activate(); low.Play("Stand"); }
    }
    /// <summary>The same body once more, for what is torn out of somebody.</summary>
    public CharacterInstance? Twin() { if (Boss is not { } b) return Cast.Hero(Life); if (Cast.Lord(b) is not { } a) return null; a.Root.Scale *= b.Tall * b.Grown / Cast.Height(a); return a; }
    /// <summary>The client's body for a boss, brought to the height it has here.</summary>
    public static Rig Large(Boss boss)
    {
        var a = Cast.Lord(boss) ?? throw new InvalidDataException($"There is no body for {boss.Name}. Run python tools/campaign.py."); float top = Cast.Height(a); a.Root.Scale *= boss.Tall * boss.Grown / top; var rig = new Rig(a); rig.Stand(boss.Tall); return rig;
    }
    /// <summary>How it stands follows from what it holds: a large weapon, one or two small ones, or none.</summary>
    string Rests => Rig.First(Boss!.Held is not { Length: > 0 } h ? ["ReadyUnarmed", "Stand"] : h.Length > 1 || !Goods.All.TryGetValue(h[0], out var w) || w.slot != 17 ? ["Ready1H", "ReadyUnarmed", "Stand"] : ["Ready2H", "Ready2HL", "Ready1H", "Stand"]) ?? "Stand"; bool Rushing_ => Rules.Now == Act.Attack && Rules.Blow is { Way: Way.Rush } a && Rules.Clock > a.Lead;
    void Loom(float dt, float k, bool hushed)
    {
        var r = Rules; var at = N2.Lerp(wasAt, r.Pos, k); var p = ring.At(at, 0); if (!Boss!.Fixed && G.Floor(p + Vector3.Up * 2.4f, 5) is { } y) p.Y = y; if (Boss.Fixed) p.Y = ring.Deep; loft = Mathf.Lerp(loft, r.High, 1 - MathF.Exp(-dt * 26)); if (r.High < .01f && loft < .06f) loft = 0; p.Y += loft; if (r.Now != shown) Shifts(r.Now); Yaw = Mathf.LerpAngle(Yaw, Mathf.LerpAngle(wasYaw, r.Yaw, k), 1 - MathF.Exp(-dt * 14)); GlobalPosition = p; hurt = Math.Max(0, hurt - dt); hidden -= dt; Goes(r, p); Rig.Visible = !away; Rig.Stiff = hushed; if (r is { Now: Act.Attack, Blow.Aloft: > 0 } && r.Clock > .25f || loft > 2.5f && r.Blow is not { Way: Way.Leap }) { /* It beats its wings, and one feels it below. */ Rig.Yaw = Yaw; Rig.Go(Rig.First(["Fly", "Hover", "FlyIdle", "SwimIdle"]) ?? Rests); gust -= dt; if (gust < 0) { gust = .62f; Sounds.Play("swing/2", GlobalPosition, 4); Fx.Dust(ring.At(at, 0), 1.8f); } return; }
        bool spins = r.Now == Act.Attack && r.Blow is { Way: Way.Round, Walks: true } w && r.Clock > w.Lead && r.Clock < w.Lead + w.Count * w.Gap; swirl = spins ? swirl + dt * 17 : Mathf.LerpAngle(swirl % Mathf.Tau, 0, 1 - MathF.Exp(-dt * 9)); Rig.Yaw = Yaw + swirl; if (spins && !raised) { raised = true; Rig.Hold(Rig.Has("Whirlwind") ? ["Whirlwind"] : ["Attack2H", "Attack1H"], .45f, true); } if (spins && (breath -= dt) < 0) { breath = .24f; Trail.Swing(0, .3f, true, new(1, .45f, .2f)); Sounds.Play("swing/2", GlobalPosition, 1); Fx.Dust(GlobalPosition, 1.4f); }
        // It can be seen when it stands open: it sways and glows.
        Rig.Tint(r.Now == Act.Dazed ? new Color(.42f, .32f, .05f, .30f + .10f * MathF.Sin(ring.Bout.Total * 9)) : r.Part == 2 ? new(.30f, .05f, .02f, .16f) : default);
        if (r.Now is Act.Down or Act.Out) { if (!fell) { fell = true; Rig.Stop(); Rig.Go("Death"); } return; } if (r.Now == Act.Dazed) { if (!Rig.Acting) Rig.Go(Rig.Has("Stun") ? "Stun" : "CombatWound", .7f); return; }
        if (Rushing_) { Rig.Go(Rig.Has("Run") ? "Run" : "Walk", 1.6f); puffed -= dt; if (puffed <= 0) { puffed = .07f; Fx.Dust(GlobalPosition, 2.2f); } stamped -= dt; if (stamped < 0) { stamped = .22f; ring.Shake(.16f); Sounds.Play("spell/Thunder Clap/cast", GlobalPosition, -14); } return; }
        if (r.Now == Act.Won) { if (!Rig.Acting) Rig.Go(Rig.First(cheers) ?? Rests); return; } var v = new Vector3(r.Moving.X, 0, r.Moving.Y); float fast = v.Length(); if (fast < .4f || spins) { Rig.Go(Rests); return; }
        // The bigger, the longer the step: legs move slower, and each one can be felt.
        float stride = Math.Max(1, Tall / 2); bool back = v.Dot(Ahead) < -.3f * fast; if (back && Rig.Has("Walkbackwards")) Rig.Go("Walkbackwards", fast / (2.6f * stride)); else if (fast > 2.2f * stride && Rig.Has("Run")) Rig.Go("Run", Math.Clamp(fast / (4.6f * stride), .5f, 1.5f)); else Rig.Go(Rig.Has("Walk") ? "Walk" : "Run", Math.Clamp(fast / (2.2f * stride), .5f, 1.8f)); stepped += fast * dt; if (stepped > 1.5f * stride) { stepped = 0; Sounds.Play(Sounds.Has(Voice_ + "/step") ? Voice_ + "/step" : "spell/Thunder Clap/cast", GlobalPosition, Sounds.Has(Voice_ + "/step") ? 0 : -19); ring.Shake(.045f * stride); Fx.Dust(GlobalPosition, .5f * stride); }
    }
    /// <summary>Gone in one place and there in another: smoke and light where it was, and again where it comes out.</summary>
    void Goes(Duelist r, Vector3 p)
    {
        bool now = r is { Now: Act.Attack, Blow: { Way: Way.Leap, Blinks: true } a } && r.Clock > .22f && r.Clock < a.Lead - .13f; if (now == away) return; away = now; var c = Fx.Tone(r.Blow?.School ?? School.Steel, r.Blow?.Name); var mid = p + Vector3.Up * Tall * .45f;
        Fx.Dust(p, Tall * .6f); Fx.Ring(p, Tall * .9f, c, .5f); Fx.Ripple(mid, Tall * 1.1f, .07f, .5f); FxLights.Add(mid, c, 3.2f, Tall * 3, .5f); Fx.Arrive(r.Blow?.School switch { School.Arcane => "Arcane Explosion", School.Fire => "Fire Blast", School.Shadow => "Shadow Nova", _ => "Dust Cloud" }, mid, Tall * .55f); Sounds.Play(now ? "spell/Vanish/cast" : "spell/Shadow Nova/cast", p, 2);
    }
    void Shifts(Act to) { var from = shown; shown = to; if (from == Act.Attack) { raised = false; if (to != Act.Free) { Rig.Stop(); Trail.Off(); } else Rig.Let(); } if (to is Act.Dazed) Rig.Stop(); }
    /// <summary>It winds up. The body holds the blow for as long as the floor warns, and lets go when it strikes.</summary>
    void Winds(Attack a)
    {
        shown = Act.Attack; raised = false; float strikes = a.Way == Way.Floor && a.Ground is { Length: > 0 } g ? a.Lead + g.Min(p => p.After + p.Warn) : a.Lead, all = Math.Max(a.Long + (a.Count - 1) * a.Gap, strikes + .35f); tone = Fx.Tone(a.School, a.Name);
        if (a.Way == Way.Rush) { Rig.Strike(["BattleRoar", "EmoteRoar", "Attack2H", "AttackUnarmed"], a.Lead * .7f, a.Lead + .02f, true); Sounds.Play("glint", GlobalPosition, 2); } else if (a.Aloft > 0) { Rig.Stop(); Fx.Dust(GlobalPosition, 3); Sounds.Play("spell/Thunder Clap/cast", GlobalPosition, -2); } else if (a.Walks) Rig.Strike(["Attack2H", "Attack1H", "AttackUnarmed"], a.Lead, a.Lead + .05f, true, tell: true); else Rig.Strike(a.Clip, strikes, all, true, tell: strikes > .5f);
        if (a.School != School.Steel || a.Damage > 13) Fx.Gather(() => IsInstanceValid(this) && IsInsideTree() ? Rig.Hand : GlobalPosition, tone.Value, Math.Min(1.2f, strikes)); if (a.Way is Way.Swing or Way.Round or Way.Cone) { Trail.Swing(a.Lead * .7f, a.Lead + .12f, a.Heavy, tone); Sounds.Play("swing/2", GlobalPosition, 1, delay: a.Lead * .75f); }
        if (GD.Randf() < (a.Damage > 13 ? .7f : .3f)) Growls(a.Damage > 13 ? "strong" : "attack", a.Damage > 13 ? 3 : 0);
    }
    /// <summary>The blow comes down.</summary>
    void Falls_(Attack a)
    {
        if (a.Way == Way.Shot) { Sounds.Play($"spell/{a.Spell}/cast", GlobalPosition, 0); return; } if (a.Way == Way.Floor) return; if (a.Way == Way.Leap) { var there = tone ?? new(1, .6f, .3f); ring.Shake(.8f); Fx.Smash(GlobalPosition, a.Reach, there, Yaw); Fx.Dust(GlobalPosition, a.Reach * .5f); Fx.Ripple(GlobalPosition + Vector3.Up, a.Reach * 1.4f, .06f, .45f); Sounds.Play("spell/Thunder Clap/cast", GlobalPosition, 3); return; } var c = tone ?? new(1, .6f, .3f); ring.Shake(a.Damage > 13 ? .5f : .26f); if (a.Damage > 13 || a.Low) { Fx.Smash(GlobalPosition + Ahead * (a.Way == Way.Round ? 0 : Rules.Girth + 1), Math.Max(2.4f, a.Reach * .7f), c, Yaw, a.Way == Way.Round ? 360 : a.Arc); Sounds.Play("spell/Thunder Clap/cast", GlobalPosition, -1); }
    }
    void Bleeds(Attack? a, float amount, string spell, bool heavy, bool great)
    {
        Rig.Flash(heavy ? .30f : .18f); Rig.Shake(heavy ? .5f : .25f); var way = (Foe.GlobalPosition - GlobalPosition) with { Y = 0 }; way = way.LengthSquared() > .01f ? way.Normalized() : Ahead; var at = GlobalPosition + way * Rules.Girth * .85f + Vector3.Up * Math.Min(Tall * .4f, Foe.Chest.Y - GlobalPosition.Y + .2f);
        Fx.Blood(at, way, great ? 16 : heavy ? 12 : 6); if (a is { End: true }) Sounds.Play($"spell/{spell}/hit", at, 0); Sounds.Play($"{(heavy || great ? "crit" : "hit")}/{Foe.Sort}/{(Tall > 5 ? "plate" : "chain")}", at, heavy ? 1 : -2); FxLights.Add(at, new(1, .75f, .45f), heavy ? 1.8f : 1, 5, .15f); if (hurt <= 0 && GD.Randf() < (heavy ? .35f : .12f)) { hurt = 1.4f; Growls(heavy ? "wound" : "hurt", 0); if (Rules.Now == Act.Free) Rig.Strike(["CombatWound", "StandWound"], .06f, .4f, false); }
    }
    /// <summary>The next part of its fight: it roars, and the room shakes.</summary>
    public void Rages(int part)
    {
        Rig.Stop(); Rig.Strike(["BattleRoar", "EmoteRoar", "SpellCastOmni", "AttackUnarmed"], .55f, 1.45f); Growls("strong", 7); Sounds.Play("spell/Thunder Clap/cast", GlobalPosition, 2); ring.Shake(.9f); ring.Slow(.7f, .3f); Fx.Ring(GlobalPosition, Tall * 2, new(1, .4f, .15f), .6f); Fx.Ripple(Chest, Tall * 1.6f, .08f, .8f); Fx.Dust(GlobalPosition, Tall * .8f); FxLights.Add(GlobalPosition + Vector3.Up * Tall * .6f, new(1, .45f, .2f), 6, Tall * 3, .9f);
    }
    /// <summary>One of the client's own lines for this boss, if it has any: `aggro`, `strong`, `slay`, `death` and what else was taken along.</summary>
    /// <summary>One of its lines from the client.</summary>
    public bool Tells(string what) { string key = $"line/{Boss!.Look}/{what}"; if (!Sounds.Has(key)) return false; Sounds.Play(key, GlobalPosition + Vector3.Up * 2, 9, talk: 4); return true; }
    public bool Growls(string what, float louder = 0) { string key = $"{Voice_}/{what}"; if (!Sounds.Has(key)) return false; Sounds.Play(key, GlobalPosition + Vector3.Up * 2, louder + 4, talk: what is "attack" or "hurt" or "wound" ? 0 : 2.5f); return true; }
}

/// <summary>A piece of dangerous floor in a fight. The rules know where and when; this draws it, and what stands on it while it burns.</summary>
public sealed partial class Scorch : Node3D
{
    readonly Blaze blaze; readonly Match ring; readonly Strike skin; readonly Patch p; static Game G => Game.It; float gone, puff, clock; bool broke; public int Id => blaze.Id; public bool Over;
    public Scorch(Match ring, Blaze b)
    {
        this.ring = ring; blaze = b; p = b.Patch; PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; skin = new(p, b.What.School, b.What.Name, 7, ring.Bill.Realm is "kargath" or "kiljaeden" ? new(.74f, .84f, 1) : null); Position = ring.At(b.At, 0); if (b.By.Boss is { Fixed: true } && !p.OnHero) Position = Position with { Y = ring.Mid.Y + 2 };
        var turn = new Basis(Vector3.Up, b.Yaw); skin.Mark.Transform = new Transform3D(turn * Basis.FromScale(skin.Mark.Scale), Vector3.Zero); AddChild(skin.Mark); if (b.Harmless) return; var stand = new Node3D { Basis = turn }; AddChild(stand); skin.Walls(stand);
    }
    Vector3 There(N2 q) { float c = Mathf.Cos(blaze.Yaw), s = Mathf.Sin(blaze.Yaw); return ring.At(blaze.At + new N2(q.X * c + q.Y * s, -q.X * s + q.Y * c), 0); }
    public void Step(float dt, float k)
    {
        clock = blaze.Clock + k * Bout.Step; float t = clock - p.Warn; if (p.Follows) { var at = ring.B.GlobalPosition; GlobalPosition = GlobalPosition with { X = at.X, Z = at.Z }; } if (Over || t > p.Life) gone += dt / (blaze.Harmless ? .14f : .45f); if (gone >= 1) { QueueFree(); return; }
        float live = t < 0 ? 0 : blaze.Harmless ? 0 : Math.Min(1, t / .08f + .25f) * (1 - gone); skin.Set(blaze.Harmless ? Math.Clamp(clock / p.Warn, 0, 1) * (1 - gone) : Math.Clamp(clock / p.Warn, 0, 1), live, blaze.Harmless ? 0 : Math.Clamp(1 - t / .35f, 0, 1), clock, t); if (blaze.Harmless || t < 0) return; bool runs = p.Figure == Figure.Wave;
        puff -= dt; for (int i = 0; puff <= 0 && i < 40; i++) { float a = GD.Randf() * Mathf.Tau, r = runs ? p.Front(t) : MathF.Sqrt(GD.Randf()) * p.Reach; var q = p.Off + new N2(MathF.Sin(a), MathF.Cos(a)) * r; if (!p.Covers(q, t) || !Open(q)) continue; Fx.Spout(There(q), skin.Matter, skin.Tone); puff += runs ? .02f : Math.Clamp(5f / (p.Reach * p.Reach), .012f, .12f); }
        if (Engine.GetProcessFrames() % 12 == 0) FxLights.Add(ring.A.GlobalPosition.Lerp(GlobalPosition, .35f) + Vector3.Up * 1.4f, skin.Tone.Mid, 1.0f, 10, .3f);
    }
    bool Open(N2 q) { float c = Mathf.Cos(blaze.Yaw), s = Mathf.Sin(blaze.Yaw); return ring.Bout.Stage.Room(blaze.At + new N2(q.X * c + q.Y * s, -q.X * s + q.Y * c), out _) > -.5f; }
    /// <summary>The moment in which it breaks out.</summary>
    public void Break()
    {
        if (broke || blaze.Harmless) return; broke = true; if (blaze.What.Rises > 0 && p.Figure == Figure.Disc && Open(p.Off)) ring.AddChild(new Riser(blaze.What.Rises, blaze.What.RisesTall, There(p.Off), Math.Max(1.1f, p.Lasts))); bool runs = p.Figure == Figure.Wave; ring.Shake(runs ? .30f : .45f); FxLights.Add(ring.At(blaze.At, 2), skin.Tone.Mid, 2.6f, Math.Min(26, p.Reach * 1.4f), .5f); string call = skin.Matter switch { 0 => "spell/Flamestrike/cast", 1 => "spell/Shadow Nova/cast", 2 => "spell/Acid Spit/cast", 3 => "spell/Thunder Clap/cast", 4 => "spell/Lightning Bolt/cast", _ => "spell/Frost Nova/cast" }; Sounds.Play(call, ring.At(blaze.At, 1), 2); if (runs) { Fx.Ripple(ring.At(blaze.At, 1), 6, .05f, .5f); return; }
        for (int i = 0, n = 0; i < 200 && n < 26; i++) { float a = GD.Randf() * Mathf.Tau, r = MathF.Sqrt(GD.Randf()) * p.Reach; var q = p.Off + new N2(MathF.Sin(a), MathF.Cos(a)) * r; if (!p.Covers(q) || !Open(q)) continue; n++; Fx.Spout(There(q), skin.Matter, skin.Tone, 1.7f); }
    }
}

/// <summary>A creature that breaks out of the ground where it has just struck, stands there for a while and goes down again.</summary>
public sealed partial class Riser : Node3D
{
    readonly CharacterInstance? body; readonly float tall, stays; readonly Vector3 at; float age; bool struck;
    public Riser(int who, float tall, Vector3 at, float stays)
    {
        this.tall = tall; this.at = at; this.stays = stays; PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; body = Cast.Creature(who, []); if (body is null) return; body.Root.Scale *= tall / Cast.Height(body); AddChild(body.Root); body.Activate(); body.Play(body.Has("Birth") ? "Birth" : "Stand", 1.4f); Rotation = new(0, GD.Randf() * Mathf.Tau, 0); Position = at + Vector3.Down * tall;
    }
    public override void _Process(double delta)
    {
        age += (float)delta; if (body is null || age > stays + .5f) { QueueFree(); return; } float up = Math.Clamp(age / .16f, 0, 1), down = Math.Clamp((age - stays) / .45f, 0, 1); Position = at + Vector3.Down * tall * ((1 - up) * (1 - up) + down * down);
        if (!struck && age > .3f) { struck = true; foreach (string clip in new[] { "Attack1H", "AttackUnarmed", "Special1H", "Stand" }) if (body.Play(clip, 1.2f)) break; }
    }
}
