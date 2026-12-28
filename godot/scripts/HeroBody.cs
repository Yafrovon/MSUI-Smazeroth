using Arpg.Client.Vfx;
using Godot;
using Legends.Core;
namespace Legends;

/// <summary>The hero in the world: walks, jumps, rolls, holds up the shield, and works out whom a blow hits.</summary>
public partial class HeroBody : Doer
{
    public readonly Hero Rules; public override string Class => Rules.Class; static Game G => Game.It; readonly string voice; readonly Trail trail; readonly Sheath sheath; string[] worn; float up, air, stepped, shieldAngle; bool wasGround = true; Vector3 dash, moving; float dashLeft, dashHit; FoeBody? dashTo; Skill? dashing; bool jumped; Doing shown;
    public Vector3 Moving => moving; public override Vector3 Chest => GlobalPosition + Vector3.Up * 1.15f; public Vector3 Eyes => GlobalPosition + Vector3.Up * 1.75f; int Sort => Rules.Weapon switch { { sub: 10 } => 10, { TwoHanded: true } => 8, _ => 7 };
    public HeroBody(Life life, Vector3 at, float yaw)
    {
        CollisionLayer = 0; CollisionMask = Game.Solid; FloorMaxAngle = Mathf.DegToRad(52); FloorSnapLength = .5f; AddChild(new CollisionShape3D { Shape = new CapsuleShape3D { Radius = .42f, Height = 1.8f }, Position = new(0, .95f, 0) }); Position = at; Yaw = yaw; voice = $"{life.Race}-{life.Sex}".ToLowerInvariant().Replace(' ', '-');
        Rules = new Hero(life, (int)GD.Randi()); worn = Cast.Worn(life); Rig = new Rig(Cast.Hero(life, worn)) { Yaw = yaw }; AddChild(Rig); Rig.AddChild(Round.Shadow(1.5f)); AddChild(trail = new Trail(Rig)); trail.Both = Holds; trail.Fit(1); AddChild(sheath = new Sheath(Rig)); Callable.From(sheath.Fit).CallDeferred(); Learn();
        Rules.Broken = () => { dashLeft = 0; dashing = null; drop = null; trail.Off(); sheath.Off(); foreach (var g in glow) if (IsInstanceValid(g)) g.End(); glow = []; Rig.Stop(); };
        Rules.Struck = Struck; Rules.Cast = s => Cast_(s); Rules.Refused = w => { G.Hud.Refuse(w); if (w != "full") Sounds.Play("ui/no", null, -10); }; Rules.Lacks = (s, w) => G.Hud.Lacks(s, w); Rules.Drank = (what, n) => { Fx.On(Rig, what == "health" ? "Heal" : "Mana Shield", Rig, 1); Sounds.Play("spell/Heal/hit", GlobalPosition, -4); G.Hud.Number(Chest + Vector3.Up * .8f, $"+{n:0}", what == "health" ? new(.4f, 1, .45f) : new(.45f, .7f, 1), 22); FxLights.Add(Chest, what == "health" ? new(.5f, 1, .5f) : new(.4f, .6f, 1), 1.6f, 5, .6f, this); };
        Rules.Style.Rose = n => { G.Hud.Ranked(n); if (n >= 3) Sounds.Play("glint", GlobalPosition, -8 + n); };
    }
    void Learn() { if (Main.Trying) Rig.Watch(); Rig.Learn(Skills.Of(Rules.Class).Concat(Rules.Skills).Select(s => s.Clip).Concat(Rules.Strings.Values.Select(s => s.Clip)).Concat(new string[][] { ["ShieldBlock"], ["Parry1H"], ["Parry2H"], ["Parry2HL"], ["CombatCritical"], ["CombatWound"], ["EmoteEat"], ["SpellCastOmni"] })); }
    /// <summary>Puts on what the hero wears now. Called after every change in the bags.</summary>
    public void Dress() { Rules.Fit(); var now = Cast.Worn(Rules.Life); if (now.SequenceEqual(worn)) return; worn = now; Rig.Dress(Cast.Hero(Rules.Life, worn)); trail.Both = Holds; trail.Fit(1); sheath.Fit(); Learn(); shown = Doing.Free; }
    /// <summary>Changes to the other kind of weapon in the bags: from one hand and shield to two hands and back.</summary>
    public void Swap()
    {
        if (Rules.Busy || Rules.Weapon is not { } now) return; var l = Rules.Life; var other = l.Gear.Where(g => g.Base.Weapon && l.Calling.Wears(g.Base) && g.Base.need <= l.Level && g.Base.TwoHanded != now.TwoHanded && Slots.Of(g.Base.slot) == Slot.Main).MaxBy(g => g.Score(l.Calling)); if (other is null) { G.Tell("No other weapon in your bags", 1.4f); return; } l.Wear(other); if (!other.Base.TwoHanded && l.Gear.Where(g => Slots.Of(g.Base.slot) == Slot.Off && l.Calling.Wears(g.Base) && g.Base.need <= l.Level).MaxBy(g => g.Score(l.Calling)) is { } off) l.Wear(off); Dress(); Sounds.Play("swing/1", GlobalPosition, -4); G.Tell(other.Name, 1.4f);
    }
    public void Put(Vector3 p) { Position = p; Velocity = Vector3.Zero; ResetPhysicsInterpolation(); up = 0; }
    public void Rise() { Rules.Rise(); dashing = null; dashLeft = 0; Rig.Stop(); shown = Doing.Free; }
    public void Near(float reach) { hidden -= (float)GetProcessDeltaTime(); Rig.Visible = reach > 1.25f && hidden <= 0; } float hidden; /// <summary>For so many seconds something else stands in the hero's place.</summary>
    public override void Hide_(float time) => hidden = time;
    public Vector3 Wish() { var p = G.Push; return new Vector3(p.X, 0, -p.Y).Rotated(Vector3.Up, G.Turned); }
    public void Jump() { if (Rules.Now is Doing.Free or Doing.Block || Rules.Now is Doing.Attack or Doing.Skill && Rules.Clock >= Rules.Lead) if (IsOnFloor() && !Rules.Has("stun") && !Rules.Has("root")) jumped = true; }
    /// <summary>Whether the weapon is lit at the moment.</summary>
    public bool Shines => sheath.Lit; public void Rehearse() => sheath.Light(Colors.White, .4f);
    public void Dodge() { Rules.Press("D"); }

    /// <summary>Carried through the air by something else; walks no more by itself.</summary>
    bool carried; public void Carry(bool on) { if (Mounted) Mount(false); carried = on; Velocity = moving = Vector3.Zero; Rig.Stop(); Rig.Go(on && Rig.Has("Mount") ? "Mount" : "Stand"); } public void Float(Vector3 at) { GlobalPosition = at; ResetPhysicsInterpolation(); }
    public override void _PhysicsProcess(double delta)
    {
        float dt = (float)delta; if (!G.Ready || G.Paused) return; Breathe(dt); if (carried) { Rules.Tick(dt); Rig.Yaw = Yaw; return; } Rules.Rushing = dashing is not null && dashLeft > 0; if ((look -= dt) <= 0) { look = .1f; Rules.Prey = AimOn(Rules.Caster ? 34 : 6)?.Rules.Share ?? 1; } Rules.Hold(G.Blocking); Rules.Tick(dt); if (Rules.Now != shown || Rules.Clock < dt * 1.5f && Rules.Now is Doing.Attack or Doing.Skill or Doing.Dodge) Began(); shown = Rules.Now; if (!fallen && Raised && Rules.Clock > Rules.Lead - .13f) Fall(); if (Rig.Smashing && !Raised) Rig.Unsmash(); var wish = Wish(); bool ground = IsOnFloor(); if (dashLeft <= 0 || Rules.Now is Doing.Hurt or Doing.Dodge or Doing.Dead) dashing = null; float pace = Tune.Run * Math.Max(.0f, Rules.Pace) * (1 + Rules.Sum("haste") * .8f) * (Mounted ? 1.95f : 1); Rules.Airborne = !ground && air > .07f && !Mounted; Vector3 v; if (Mounted && (Rules.Now is not Doing.Free || Rules.Calm < .5f)) Mount(false);
        switch (Rules.Now)
        {
            case Doing.Dodge: { float k = Math.Min(1, Rules.Clock / Tune.DodgeTime); v = dash * (Tune.DodgeLength / Tune.DodgeTime) * (1.45f - .9f * k); break; }
            // A step toward somebody never takes the keys away: whichever is faster counts.
            case Doing.Attack or Doing.Skill when dashLeft > 0: v = dashing is null && wish.LengthSquared() > .04f && dash.Length() < pace * Going ? Beside(wish * pace * Going) : dash; break;
            // A charge goes on until it arrives, longer than the skill itself lasts.
            case Doing.Free or Doing.Block when dashLeft > 0 && dashing is not null: v = dash; break;
            // Under a raised weapon one still walks; on the knee nobody does.
            case Doing.Attack or Doing.Skill when Raised: v = Rules.Clock > Rules.Lead - .14f ? Vector3.Zero : Beside(wish * pace * .62f); break;
            case Doing.Attack or Doing.Skill: v = Beside(wish * pace * Going); break;
            case Doing.Block: v = wish * Tune.BlockWalk; break; case Doing.Drink: v = wish * pace * Tune.PotionPace; break; case Doing.Hurt or Doing.Dead: v = Vector3.Zero; break; default: v = wish * pace; break;
        }
        Shoved(dt); if (dashLeft > 0) Dash(dt); if (dashing is null && Rules.Now is Doing.Free or Doing.Drink && dashing is null) { if (wish.LengthSquared() > .02f) Yaw = Mathf.LerpAngle(Yaw, Mathf.Atan2(wish.X, wish.Z), 1 - MathF.Exp(-dt * Tune.Turn)); }
        else if (Rules.Now == Doing.Block) { if (G.Locked is { } l) Turn(l.GlobalPosition - GlobalPosition, dt, 14); else if (wish.LengthSquared() > .02f) Turn(wish, dt, 7); else if (G.Aim(Ahead, 9, 120) is { } f) Turn(f.GlobalPosition - GlobalPosition, dt, 9); }
        if (jumped && ground) { up = Tune.Jump; Sounds.Play("jump/" + voice, GlobalPosition, -6); if (Rules.Now == Doing.Free) Rig.Go("JumpStart", 1.4f); } jumped = false; up = ground && up <= 0 ? -1.5f : up - Tune.Gravity * dt * (up < 0 ? 1.25f : 1); if (drop is not null) up = ground ? up : -30; else if (!ground && Rules.Now == Doing.Attack && Rules.Clock < Rules.Length) up = Math.Max(up, Rules.Clock < .12f ? 1.2f : -.8f); moving = v; v.Y = up; Velocity = v; var before = GlobalPosition; bool stood = ground; MoveAndSlide(); if (stood && up <= 0 && moving.LengthSquared() > .3f) Climb(before, moving * dt); if (IsOnCeiling() && up > 0) up = 0; ground = IsOnFloor(); air = ground ? 0 : air + dt; if (ground && !wasGround && up < -7) { Sounds.Play("land/" + voice, GlobalPosition, -8); G.Shake(.08f); } wasGround = ground; if (ground && drop is { } d) { drop = null; Land(d); } if (GlobalPosition.Y < G.Deep) G.Fell();
        G.Ring?.Keep(this); if (before.Y - GlobalPosition.Y > 30) Put(before + Vector3.Up * 3); Legs(moving, ground); if (Rules.Now == Doing.Dead && Rules.Clock < dt * 1.5f) { Rig.Stop(); Rig.Go("Death", 1.1f); mouth?.Stop(); Sounds.Play($"voice/{voice}/death", GlobalPosition); G.Fallen(); }
    }
    bool Bolts => Rules.Now is Doing.Attack && Rules.Step!.Bolts > 0 || Rules.Now == Doing.Skill && Rules.Using!.Form is Form.Bolt or Form.Strike or Form.Self or Form.Chain or Form.Totem;
    /// <summary>A spin takes the legs along; every other blow leaves them to the keys.</summary>
    bool Spinning => Rules.Now == Doing.Attack && Rules.Step!.Round && !Rules.Step.Slam && Rules.Step.Clip[0] == "Whirlwind" || Rules.Now == Doing.Skill && Rules.Using!.Name == "Whirlwind";
    float Going => Rules.Now == Doing.Skill ? !Rules.Caster ? Spinning ? 1 : Tune.SkillPace : Tune.CastPace : Rules.Step is { Bolts: > 0 } ? Tune.CastPace : Rules.Step is { Heavy: true } ? Tune.HeavyPace : Tune.LightPace;
    /// <summary>Not through the one who is being struck: right before him only the way past him or back is left.</summary>
    Vector3 Beside(Vector3 v) { if (Rules.Now == Doing.Attack && Rules.Step!.Bolts > 0 || target is not { } t || !IsInstanceValid(t) || t.Rules.Dead) return v; var d = (t.GlobalPosition - GlobalPosition) with { Y = 0 }; float far = d.Length() - t.Wide * .5f; d = d.Normalized(); float into = v.Dot(d); return into <= 0 || far > 1.3f ? v : v - d * into * Math.Clamp((1.3f - far) / .5f, 0, 1); }
    void Turn(Vector3 d, float dt, float fast) => Yaw = Mathf.LerpAngle(Yaw, Mathf.Atan2(d.X, d.Z), 1 - MathF.Exp(-dt * fast));
    /// <summary>Steps and kerbs up to 85 centimetres are no wall. From pocket.</summary>
    void Climb(Vector3 before, Vector3 wanted)
    {
        var went = (GlobalPosition - before) with { Y = 0 }; var way = wanted.Normalized(); if (went.Dot(way) > wanted.Length() * .6f) return;
        foreach (float high in new[] { .45f, .85f }) foreach (float far in new[] { .2f, .4f }) { var at = GlobalTransform; if (TestMove(at, Vector3.Up * high)) return; at.Origin += Vector3.Up * high; if (TestMove(at, way * far)) break; at.Origin += way * far; using var down = new KinematicCollision3D(); if (!TestMove(at, Vector3.Down * (high + .1f), down) || down.GetNormal().AngleTo(Vector3.Up) > FloorMaxAngle) continue; at.Origin += down.GetTravel(); if (at.Origin.Y > before.Y + .03f) { GlobalTransform = at; return; } }
    }
    void Legs(Vector3 v, bool ground)
    {
        if (steed is not null) { Ride(v, ground); return; } var wish = Wish(); Rig.Yaw = Yaw; float fast = v.Length(); if (Rules.Now is Doing.Attack or Doing.Skill && !Spinning && (fast > 1 && dashLeft <= 0 || !ground)) Rig.Loosen(); bool back = Rig.Walk(fast > .4f && Rules.Now is not (Doing.Hurt or Doing.Dead or Doing.Dodge) && !Spinning && (dashLeft <= 0 || dashing is null && wish.LengthSquared() > .04f) ? Mathf.Atan2(v.X, v.Z) : null); if (Rules.Now is Doing.Dead) return; if (Rules.Has("stun")) { Rig.Go("Stun"); return; }
        if (Rules.Now == Doing.Block) Rig.Hold(Rules.Shield ? ["ShieldBlock", "Parry1H"] : Rules.Caster ? ["Parry2HL", "Parry2H", "Parry1H"] : Rules.Weapon?.TwoHanded == true ? ["Parry2H", "Parry1H"] : ["Parry1H", "Parry2H"], Rules.Shield ? .40f : .38f, false); else Rig.Let();
        if (!ground && air > .12f && Rules.Now != Doing.Dodge) { Rig.Go(up > 0 ? "Jump" : "Fall"); return; } bool fight = Rules.Calm < 7 || G.Locked is not null; string ready = Rules.Weapon is not { } w ? "ReadyUnarmed" : Rules.Caster && w.TwoHanded ? "Ready2HL" : w.TwoHanded ? "Ready2H" : "Ready1H";
        if (fast < .4f) { Rig.Go(fight ? ready : "Stand"); return; } if (Rules.Now == Doing.Block) { Rig.Go(back ? "Walkbackwards" : "Walk", fast / 2.6f); return; } if (back) Rig.Go("Walkbackwards", Math.Clamp(fast / 4.2f, .6f, 1.9f)); else Rig.Go("Run", Math.Clamp(fast / 7.2f, .5f, 1.5f)); stepped += fast * (float)GetPhysicsProcessDeltaTime(); if (stepped > 2.5f) { stepped = 0; Sounds.Play("step/" + voice, GlobalPosition, -9); }
    }

    bool Holds => Rules.Weapon?.TwoHanded == true;
    /// <summary>The weapon is over the head and is about to come down.</summary>
    void Fall() { fallen = true; trail.Swing(0, .24f, true, Rules.Using is { } u ? Shine(u) : null); Sounds.Play("swing/2", GlobalPosition); if (grand) G.Grand(GlobalPosition + Ahead * 1.5f, .72f); } bool fallen = true, grand;
    bool Raised => Rules.Now == Doing.Skill && Rules.Using!.Raised || Rules.Now == Doing.Attack && Rules.Step!.Raised;
    // ───────────── beginning something ─────────────
    void Began()
    {
        var wish = Wish(); var way = wish.LengthSquared() > .05f ? wish.Normalized() : Ahead; fallen = true; grand = false; Rig.Unsmash();
        switch (Rules.Now)
        {
            case Doing.Attack: { var s = Rules.Step!; var on = G.Aim(way, s.Bolts > 0 ? 34 : s.Range + 2.2f, s.Bolts > 0 ? 50 : 95) ?? (s.Bolts > 0 ? Seen(34) : null); if (on is not null) way = on.GlobalPosition - GlobalPosition; else if (s.Bolts > 0 && wish.LengthSquared() < .05f) way = -G.Eye.GlobalBasis.Z; Yaw = Mathf.Atan2(way.X, way.Z); Rig.Yaw = Yaw; target = s.Bolts > 0 ? null : on; float lead = Rules.Lead; bool big = Melee && !s.Bare && (s.Slam || s.Heavy && Rules.Chain.Count(c => c is 'L' or 'H') >= 3); if (big) sheath.Light(Own, s.Slam ? .8f : Rules.Length + .1f); if (s.Raised) { fallen = false; Rig.Smash(lead, Rules.Length); } else Rig.Strike(s.Clip, lead, Rules.Length, Spinning || moving.Length() < 1); if (s.Raised) { } else if (s.Slam) { drop = null; trail.Swing(.02f, .5f, true, big ? Own : null); } else if (s.Bolts == 0) { float far = on is null ? 99 : (on.GlobalPosition - GlobalPosition).Length() - on.Wide * .5f - 1.3f; bool there = wish.LengthSquared() < .05f || on is null || wish.Normalized().Dot((on.GlobalPosition - GlobalPosition).Normalized()) > .3f; float step = !there || Rules.Airborne && on is null ? 0 : Math.Clamp(Math.Min(s.Lunge + (on is null ? 0 : 1.2f), far), 0, Math.Max(3, s.Lunge + 1)); if (step > .05f) { dashLeft = Math.Max(.08f, lead); dash = way.Normalized() with { Y = 0 } * (step / dashLeft); dashing = null; dashTo = null; } trail.Swing(lead * .55f, lead + .10f, s.Heavy, big ? Own : null); Sounds.Play(Rules.Weapon?.TwoHanded == true ? "swing/2" : s.Heavy ? "swing/1" : "swing/0", GlobalPosition, -3, delay: lead * .4f); } if (peace > 12 && Open()) { } else Grunt(s.Slam ? 2 : s.Heavy ? 1 : 0); break; }
            case Doing.Skill: { var s = Rules.Using!; Shout(s); var on = s.Form is Form.Self or Form.Blink or Form.Around or Form.Near or Form.Totem ? null : G.Aim(way, s.Form switch { Form.Sweep => s.Range + 3, _ => s.Range + 1 }, 70) ?? (s.Range > 12 && s.Form is not (Form.Self or Form.Blink or Form.Around or Form.Near or Form.Totem) ? Seen(s.Range + 1) : null); if (on is not null) way = on.GlobalPosition - GlobalPosition; else if (s.Range > 15 && wish.LengthSquared() < .05f && s.Form != Form.Blink) way = -G.Eye.GlobalBasis.Z; Yaw = Mathf.Atan2(way.X, way.Z); Rig.Yaw = Yaw; grand = s.End && G.Rolls(); if (s.Raised) { fallen = false; Rig.Smash(Rules.Lead, Rules.Length); } else Rig.Strike(s.Clip, Rules.Lead, Rules.Length, Spinning || moving.Length() < 1, finish: true); var shine = Shine(s); if (s.End && s.Name != "Pummel") sheath.Light(shine, Rules.Length + .12f, s.Raised ? Rules.Lead * .92f : 0, s.Shield, Melee || s.Raised ? 1 : .6f); if (s.Raised) { Fx.Gather(() => IsInstanceValid(this) && IsInsideTree() ? trail.Tip : GlobalPosition, shine, Rules.Lead); Sounds.Play($"spell/{s.Name}/pre", GlobalPosition, -2); } if (s.School == School.Steel || s.Form == Form.Sweep || Rules.Rage) { if (!s.Raised) trail.Swing(s.Lead * .5f, s.Lead + .14f, true, s.End ? shine : null); Sounds.Play("swing/2", GlobalPosition, -3); } else if (!s.Raised) { glow = Fx.Hands(Rig, s.Name, s.Lead + (s.End ? .1f : .25f)); if (s.End) foreach (var g in glow) g.Energy = .75f; } if (s.Form == Form.Sweep && on is not null && (wish.LengthSquared() < .05f || wish.Normalized().Dot((on.GlobalPosition - GlobalPosition).Normalized()) > .3f)) { float far = (on.GlobalPosition - GlobalPosition).Length() - on.Wide * .5f - 1.4f; if (far > .1f) { dashLeft = Math.Max(.09f, Rules.Lead); dash = (way with { Y = 0 }).Normalized() * (Math.Min(far, 4) / dashLeft); dashTo = null; dashing = null; } } target = on; break; }
            case Doing.Dodge: dash = way with { Y = 0 }; dashLeft = 0; dashing = null; Yaw = Mathf.Atan2(way.X, way.Z); Rig.Yaw = Yaw; Rig.Roll(Tune.DodgeTime); Sounds.Play("roll", GlobalPosition, -5); Sounds.Play("jump/" + voice, GlobalPosition, -12); Fx.Dust(GlobalPosition, .8f); break;
            case Doing.Block: Sounds.Play("shieldup", GlobalPosition, -14); break; case Doing.Drink: Rig.Strike(["EmoteEat", "UseStandingStart", "SpellCastOmni", "ReadySpellOmni"], Tune.PotionTime * .6f, Tune.PotionTime, false); break;
            case Doing.Hurt: dashLeft = 0; Rig.Strike(["CombatCritical", "CombatWound"], .06f, Math.Max(.32f, Rules.Length), true); break;
        }
    }
    float look; FoeBody? target; WowFx[] glow = []; public string State => $"{Rules.Now}{(dashing is { } c ? $", charge flag \"{c.Name}\" with {dashLeft:F2} s left" : "")}{(G.Locked is null ? "" : ", locked on")}, legs {Rig.Doing}";
    float speedy;
    void Dash(float dt)
    {
        dashLeft -= dt; if (dashing is not { } s) return; if ((speedy -= dt) <= 0) { speedy = .045f; Fx.Rushing(this); } if (dashTo is { } on && IsInstanceValid(on)) { var d = on.GlobalPosition - GlobalPosition; float far = d.Length() - on.Wide * .5f; dash = (d with { Y = 0 }).Normalized() * 34; Yaw = Mathf.Atan2(d.X, d.Z); if (far < 1.7f) { dashLeft = 0; dashing = null; Give(on, s.Power, s.School, s); Rules.Style.Hit(s.Name, s.Power); G.Shake(.35f); Rig.Catch(.05f); Fx.Rammed(this, on.Chest); foreach (var f in G.Foes) if (f != on && !f.Rules.Dead && f.GlobalPosition.DistanceTo(GlobalPosition) < s.Radius + 1) Give(f, s.Power * .6f, s.School, push: 2); } } if (dashLeft <= 0) dashing = null;
    }

    // ───────────── being struck ─────────────
    /// <summary>An enemy's blow arrives from `from`. Whether it does anything is the rules' business; this shows it.</summary>
    public Outcome Hurt(Blow b, Vector3 from, FoeBody? by, bool bolt = false)
    {
        var d = (from - GlobalPosition) with { Y = 0 }; float angle = Mathf.RadToDeg(Mathf.AngleDifference(Yaw, Mathf.Atan2(d.X, d.Z))); float before = Rules.Health; if (G.Peace) return Outcome.Missed; var o = Rules.Take(b, angle, bolt); if (Mounted) Mount(false); float lost = before - Rules.Health; var away = d.LengthSquared() > .001f ? -d.Normalized() : -Ahead;
        switch (o)
        {
            case Outcome.Dodged: G.Hud.Number(Chest + Vector3.Up * .8f, "Dodge", new(.75f, .9f, 1), 18); if (Rules.Clock < .2f) G.Freeze(.10f, .35f); break;
            case Outcome.Parried: G.Hud.Number(Chest + Vector3.Up * .8f, "Parry!", new(1, .92f, .5f), 30); G.Freeze(.16f, .05f); G.Shake(.3f); Sounds.Play("parry/metal", GlobalPosition, 3); Fx.Sparks(Rig.Shield + Ahead * .3f, 26); FxLights.Add(Chest + Ahead, new(1, .9f, .6f), 3, 7, .3f); Rig.Flash(.2f); by?.Parried(); Rules.Style.Hit("Parry", 1); if (Rules.Perk("parry burst") is var pb and > 0) { Fx.Sweep(this, 5, 200, Fx.Steel, .3f); foreach (var f in Within(5, 220).ToArray()) Give(f, pb, Rules.Class == "Paladin" ? School.Holy : School.Steel, push: 2); } break;
            case Outcome.Reflected: G.Hud.Number(Chest + Vector3.Up * .8f, "Reflected", new(.8f, .7f, 1), 22); Sounds.Play("parry/metal", GlobalPosition); break;
            case Outcome.Blocked: G.Shake(b.Heavy ? .35f : .16f); Sounds.Play(Rules.Shield ? "hit/7/shield" : "parry/heavy", GlobalPosition, 1); Fx.Sparks(Rig.Shield + Ahead * .25f, 12); Rig.Shake(1); if (Rules.Has("holy shield") && by is not null) Give(by, .8f, School.Holy, melee: false); if (b.Heavy) Push(away * (1.5f + b.Push * .5f), "blocked"); G.Hud.Number(Chest + Vector3.Up * .8f, $"{lost:0}", new(.8f, .8f, .85f), 18); break;
            case Outcome.Hit or Outcome.Dead: G.Hud.Number(Chest + Vector3.Up * .8f, $"{lost:0}", new(1, .35f, .28f), b.Heavy ? 28 : 22); G.Hud.Hurt(lost / Rules.Most); Rig.Flash(.28f); if (b.Heavy) G.Freeze(.05f); G.Shake(b.Heavy ? .5f : .2f); if (!Speak(b.Heavy ? "wound" : "hurt", -1, true, b.Heavy ? 0 : .7f)) { } Sounds.Play(b.School == School.Steel ? Rules.Calling.Armor >= 3 ? "hit/1/plate" : "hit/7/flesh" : $"spell/{(b.School == School.Fire ? "Scorch" : "Shadow Bolt")}/hit", GlobalPosition, -2); Taken += lost; if (Rules.Sum("thorns") is var th and > 0 && by is not null) { Give(by, th, School.Nature, melee: false); Fx.Hit(by.Rig!, "Lightning Shield", 1); } From[Blame] = From.GetValueOrDefault(Blame) + lost; var hit_ = Hits.GetValueOrDefault(Blame); Hits[Blame] = (hit_.Times + 1, Math.Max(hit_.Worst, lost)); Late.Add($"{Blame} {lost:0}"); if (Late.Count > 40) Late.RemoveAt(0); if (b.Heavy && b.Push > 0) Push(away * b.Push * 1.5f, "hit"); break;
        }
        return o;
    }
    /// <summary>What has moved the hero without a key. For tests.</summary>
    public readonly Dictionary<string, (int N, float Yards)> Pushes = [];
    /// <summary>Whom the player looks at. Somebody who throws from afar may run one way and strike another.</summary>
    FoeBody? Seen(float range) => G.Aim(-G.Eye.GlobalBasis.Z with { Y = 0 }, range, 80);
    /// <summary>A boss draws the hero near. It is the only pull there is, and it comes with a warning.</summary>
    public void Drawn(Vector3 to, float stop) { if (Rules.Dead || Rules.Now == Doing.Dodge) return; var d = (to - GlobalPosition) with { Y = 0 }; float n = d.Length() - stop; if (n > 0) Push(d.Normalized() * n, "drawn"); }
    public void Throw(Vector3 v) => Push(v, "hit");
    void Push(Vector3 v, string why) { shove = v; shoveLeft = .22f; var (n, y) = Pushes.GetValueOrDefault(why); Pushes[why] = (n + 1, y + v.Length()); } Vector3 shove; float shoveLeft; public float Dealt, Taken; public string Blame = ""; /// <summary>The last blows that hurt, for the tests.</summary>
    public readonly List<string> Late = []; public readonly Dictionary<string, float> From = []; /// <summary>How often each blow hurt, and how much the worst one took. For the tests.</summary>
    public readonly Dictionary<string, (int Times, float Worst)> Hits = [];
    void Shoved(float dt) { if (shoveLeft <= 0) return; dt = Math.Min(dt, shoveLeft); shoveLeft -= dt; MoveAndCollide(shove * dt / .22f); }
}
