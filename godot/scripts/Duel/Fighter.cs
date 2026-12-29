using Arpg.Client.Vfx;
using Godot;
using Legends.Core;
using Legends.Duel;
using Act = Legends.Duel.Act;
using Attack = Legends.Duel.Attack;
using Way = Legends.Duel.Way;
using N2 = System.Numerics.Vector2;
namespace Legends;

/// <summary>One of the two in the ring, as one sees and hears them. What they do and where they are is up to the rules; this body only shows it, smoothly between two steps of the rules.</summary>
public sealed partial class Fighter : Doer
{
    static Game G => Game.It; readonly Match ring; public readonly Duelist Rules; public readonly Life Life; public readonly Trail Trail; public readonly Sheath Sheath; public Fighter Foe = null!; readonly string voice; N2 wasAt; float wasHigh, wasYaw, rollYaw; Act shown; WowFx[] glow = [];
    public override string Class => Rules.Class; public override Vector3 Chest => GlobalPosition + Vector3.Up * Mathf.Lerp(1.15f, .40f, lay); public Rig Straw => ring.Straw; public bool Caster => Rules.Kit.Caster;
    /// <summary>In the middle of being struck or held, so that a great move may do with the body what it likes.</summary>
    public bool Caught => Rules.Now is Act.Held or Act.Hurt or Act.Flying or Act.Dazed; public bool Stiff;
    public Fighter(Match ring, Duelist rules, Life life)
    {
        this.ring = ring; Rules = rules; Life = life; CollisionLayer = CollisionMask = 0; PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off; voice = $"{life.Race}-{life.Sex}".ToLowerInvariant().Replace(' ', '-'); Rig = new Rig(Cast.Hero(life)); AddChild(Rig); Tall = Rig.Tall; Rig.AddChild(shadow = Round.Shadow(1.5f)); AddChild(Trail = new Trail(Rig)); Trail.Both = Holds; Trail.Fit(1); AddChild(Sheath = new Sheath(Rig)); Callable.From(Sheath.Fit).CallDeferred();
        Rig.Learn(rules.Kit.Strings.Values.Select(a => a.Clip).Concat(new string[][] { ["ShieldBlock"], ["Parry1H"], ["Parry2H"], ["Parry2HL"], ["CombatCritical"], ["CombatWound"], ["SpellCastOmni"], ["KneelStart"] })); shown = rules.Now; Keep(); Yaw = rules.Yaw;
    }
    readonly MeshInstance3D shadow; bool Holds => Life.Worn.TryGetValue(Slot.Main, out var w) && w.Base.TwoHanded; bool Armoured => Life.Calling.Armor >= 3; int Sort => Life.Worn.TryGetValue(Slot.Main, out var w) ? w.Base.sub == 10 ? 10 : w.Base.TwoHanded ? 8 : 7 : 7;
    /// <summary>Remembers where the rules had it, before they go on by a step.</summary>
    public void Keep() { wasAt = Rules.Pos; wasHigh = Rules.High; wasYaw = Rules.Yaw; }
    float hidden; public override void Hide_(float time) => hidden = time; public void Bare(bool on) { foreach (int k in new[] { 1, 0, 2 }) if (Rig.Socket(k) is { } s) s.Visible = !on; }
    public Moment? Moment;

    // ───────────── one picture ─────────────
    float lay, whirl, whirling, weight; Stance now = Stance.Rest; (Stance S, float Left)? posed; Vector3 slip, last; float stepped, puffed;
    static readonly Stance Limp = Stance.Rest.With("R .27 .66 .40 L -.27 .62 .42 E .8 -.2 -.3 F -.8 -.2 -.3 B -16 0 0 N -22 0 0 r .11 .14 .30 l -.12 .04 .36 t 30 30 0"), Flat = Stance.Rest.With("R .44 .74 -.02 L -.40 .62 .02 E .5 .2 -.6 F -.5 .2 -.6 B 4 0 0 N 0 18 0 r .15 0 -.01 l -.13 .05 .05 t 40 30 0"), Crouch = Stance.Rest.With("H 0 -.26 .02 B 30 0 0 R .26 .22 .26 L -.24 .20 .28 r .16 0 -.18 l -.14 0 .20 N -14 0 0 t 30 0 0"), Hang = Stance.Rest.With("R .22 .40 -.06 L -.24 .42 -.04 B -14 0 0 N -20 8 0 r .08 -.03 -.12 l -.09 .02 -.03 t 40 40 0");
    static readonly (float T, Stance S)[] throwing = [(0, Stance.Rest.With("R .20 .66 .42 L -.20 .66 .42 r .13 0 -.14 l -.12 0 .14 H 0 -.05 .03")), (.32f, Stance.Rest.With("R .22 1.12 .06 L -.22 1.12 .06 r .15 0 -.10 l -.15 0 .12 H 0 -.10 0 E .7 .2 -.2 F -.7 .2 -.2")), (.66f, Stance.Rest.With("R .20 1.08 -.16 L -.20 1.08 -.16 B -20 0 0 r .15 0 -.16 l -.15 0 .14 H 0 -.12 -.05 N 8 0 0")), (1, Stance.Rest.With("R .16 .66 .52 L -.16 .66 .52 B 32 0 0 r .15 0 -.24 l -.14 0 .28 H 0 -.13 .08 N -14 0 0 t 34 0 0"))];
    /// <summary>What a great move does with whoever it holds.</summary>
    public void Posing(Stance s, float time) { if (Caught) posed = (s, time); }
    bool Lifted => Rules.Now == Act.Held && Foe.Rules.Now == Act.Throwing;
    public void Show(float dt, float k, bool hushed)
    {
        if (Boss is not null) { Loom(dt, k, hushed); return; }
        var r = Rules; if ((r.Pos - wasAt).Length() > 2.5f) { wasAt = r.Pos; wasHigh = r.High; wasYaw = r.Yaw; } var at = N2.Lerp(wasAt, r.Pos, k); float high = Mathf.Lerp(wasHigh, r.High, k); var p = ring.At(at, 0); if (G.Floor(p + Vector3.Up * 2.4f, 5) is { } y) p.Y = y; float ground = p.Y; p.Y += high; if (r.Now != shown) Change(r.Now);
        bool driven = Moment is { Loose: false, Broken: false } && r.Now == Act.Super, rolling = r.Now == Act.Dodge && r.Clock < Feel.DodgeTime, lifted = Lifted; float want = rolling ? rollYaw : Mathf.LerpAngle(wasYaw, r.Yaw, k); Yaw = driven ? want : Mathf.LerpAngle(Yaw, want, 1 - MathF.Exp(-dt * (rolling ? 60 : 32)));
        // Over somebody's head and through the air.
        float aside = 0; if (lifted) { float t = Math.Clamp(Foe.Rules.Clock / Feel.Throw, 0, 1), up = t / .32f; up = Math.Clamp(up, 0, 1); up = up * up * (3 - 2 * up); float back = Math.Clamp((t - .34f) / .32f, 0, 1) - 2.4f * Math.Clamp((t - .72f) / .28f, 0, 1); p = p.Lerp(Foe.GlobalPosition + Vector3.Up * (Foe.Tall * 1.10f) - Foe.Ahead * back * .55f, up); aside = up * Mathf.Pi / 2; lay = up; whirl = 0; slip = p; last = ring.At(at, high); }
        else if (slip != Vector3.Zero) { var off = (slip - last) * MathF.Exp(-dt * 12); if (off.Length() < .03f) slip = Vector3.Zero; else { slip = last + off; p += off; } }
        GlobalPosition = p; Rig.Yaw = Yaw; hidden -= dt; Rig.Visible = hidden <= 0; if (!Caught) { if (Stiff) { Stiff = false; Rig.Tint(default); } posed = null; } Rig.Stiff = Stiff || hushed;
        if (!driven) { Lie(dt, aside); Posture(dt, high); } else { lay = whirl = weight = 0; } if (!hushed) { Legs(dt, high, driven); Rushes(dt); } if (r.Now == Act.Attack && raised && r.Blow is { } a && r.Clock > a.Lead - .13f) { raised = false; Trail.Swing(0, .24f, true, tone); Sounds.Play("swing/2", GlobalPosition); } breath -= dt; busy -= dt; shadow.Position = new(0, ground - GlobalPosition.Y - Rig.Over.Y, 0);
    }
    void Lie(float dt, float aside)
    {
        var a = Rules.Now; if (!Lifted) { float to = a is Act.Down or Act.Out ? 1 : a == Act.Flying ? Rules.High > .5f || Rules.Up > 6 ? 1 : .8f : a == Act.Rising ? 1 - Math.Clamp(Rules.Clock / Feel.Rising * 1.7f, 0, 1) : 0; lay = Mathf.MoveToward(lay, to, dt * (a == Act.Flying ? 4.5f : a is Act.Down or Act.Out ? 9 : a == Act.Rising ? 99 : 8)); }
        if (a == Act.Flying) whirl += whirling * dt; else if (whirl != 0) { whirl = Mathf.LerpAngle(whirl % Mathf.Tau, 0, 1 - MathF.Exp(-dt * 26)); if (Math.Abs(whirl) < .02f) whirl = 0; }
        if (lay <= .001f && whirl == 0 && aside == 0) { if (Rig.Over != Vector3.Zero || Rig.Basis != Basis.Identity) { Rig.Basis = Basis.Identity; Rig.Over = Vector3.Zero; } return; }
        var right = new Vector3(-Mathf.Cos(Yaw), 0, Mathf.Sin(Yaw)); var turn = new Basis(Vector3.Up, aside) * new Basis(right, lay * 1.52f + whirl); float hip = Rig.Tall * .52f; Rig.Basis = turn; Rig.Over = Vector3.Up * hip - turn * (Vector3.Up * hip) - Vector3.Up * (hip - .20f) * (Lifted ? .5f : lay);
    }
    void Posture(float dt, float high)
    {
        var a = Rules.Now; Stance? to = null; float fast = 10; if (posed is { } q) { to = q.S; posed = q.Left - dt > 0 ? (q.S, q.Left - dt) : null; } else if (Lifted) to = Hang; else switch (a) { case Act.Flying: to = Limp; break; case Act.Down or Act.Out: to = Flat; fast = 14; break; case Act.Rising: to = Rules.Clock < Feel.Rising * .55f ? Crouch : null; fast = 16; break; case Act.Held: if (high > .3f) to = Hang; break; case Act.Throwing: { float t = Math.Clamp(Rules.Clock / Feel.Throw, 0, 1); for (int i = 1; i < throwing.Length; i++) if (t <= throwing[i].T) { float k = (t - throwing[i - 1].T) / (throwing[i].T - throwing[i - 1].T); if (i == 3) k *= k; to = Stance.Between(throwing[i - 1].S, throwing[i].S, k); break; } fast = 30; break; } }
        float was = weight; weight = Mathf.MoveToward(weight, to is null ? 0 : 1, dt * fast); if (to is { } s) now = was <= 0 ? s : Stance.Between(now, s, 1 - MathF.Exp(-dt * (a == Act.Throwing ? 60 : 16))); if (weight > 0 || was > 0) Rig.Posed(now, weight);
    }
    static readonly string[] cheers = ["EmoteCheer", "BattleRoar", "EmoteRoar", "EmoteShout"];
    void Legs(float dt, float high, bool driven)
    {
        var r = Rules; var v = new Vector3(r.Moving.X, 0, r.Moving.Y); float fast = v.Length(); bool rush = r.Now == Act.Attack && r.Blow!.Way == Way.Rush; if (r.Now == Act.Attack && !rush && !spinning && (fast > 1.2f || r.Air)) Rig.Loosen(); bool back = Rig.Walk(fast > .5f && r.Now is Act.Free or Act.Attack && fast > .5f && !spinning ? Mathf.Atan2(v.X, v.Z) : null); if (driven) { Rig.Go("Stand"); return; }
        if (r.Guarding) Rig.Hold(r.Kit.Shield ? ["ShieldBlock", "Parry1H"] : Caster ? ["Parry2HL", "Parry2H", "Parry1H"] : Holds ? ["Parry2H", "Parry1H"] : ["Parry1H", "Parry2H"], r.Kit.Shield ? .40f : .38f); else Rig.Let();
        switch (r.Now) { case Act.Dazed: Rig.Go("Stun"); return; case Act.Won: Rig.Go(Rig.First(cheers) ?? "Stand"); return; case Act.Held or Act.Flying or Act.Down or Act.Out or Act.Throwing or Act.Rising: Rig.Go("Stand"); return; }
        if (high > .15f && r.Now != Act.Dodge) { Rig.Go(r.Up > 0 ? "Jump" : "Fall"); return; } if (fast < .5f) { Rig.Go(r.Kit.Bow ? "ReadyBow" : Caster && Holds ? "Ready2HL" : Holds ? "Ready2H" : "Ready1H"); return; } if (r.Guarding) { Rig.Go(back ? "Walkbackwards" : "Walk", fast / 2.6f); return; }
        if (back) Rig.Go("Walkbackwards", Math.Clamp(fast / 4.2f, .6f, 1.9f)); else Rig.Go("Run", Math.Clamp(fast / 7.2f, .5f, 1.7f)); stepped += fast * dt; if (stepped > 2.5f && high < .1f) { stepped = 0; Sounds.Play("step/" + voice, GlobalPosition, -9); }
    }
    void Rushes(float dt) { if (Rules.Now != Act.Attack || Rules.Blow is not { Way: Way.Rush } || Rules.Moving.Length() < 12) return; puffed -= dt; if (puffed > 0) return; puffed = .045f; Fx.Rushing(this); }

    // ───────────── changes ─────────────
    bool raised, spinning; Color? tone; int seen;
    void Change(Act to)
    {
        var from = shown; shown = to; if (from == Act.Attack && to != Act.Attack) { bool cut = to is not Act.Free; raised = spinning = false; Rig.Unsmash(); if (cut) { Trail.Off(); Sheath.Off(); foreach (var g in glow) if (IsInstanceValid(g)) g.End(); glow = []; Rig.Stop(); } }
        if (from == Act.Held) { Stiff = false; Rig.Tint(default); posed = null; }
        switch (to) { case Act.Flying or Act.Down or Act.Dazed or Act.Held or Act.Out or Act.Throwing or Act.Super: Rig.Stop(); if (to == Act.Dazed) Sounds.Play("parry/heavy", GlobalPosition, 2); break; case Act.Free: if (from is Act.Dazed or Act.Rising) Rig.Stop(); break; }
    }
    /// <summary>A new round: back on the feet at once.</summary>
    public void Fresh() { fell = false; swirl = 0; Keep(); GlobalPosition = ring.At(Rules.Pos, Rules.High); shown = Rules.Now; lay = whirl = weight = 0; posed = null; slip = Vector3.Zero; Stiff = false; Rig.Tint(default); Rig.Stop(); Rig.Posed(Stance.Rest, 0); Rig.Basis = Basis.Identity; Rig.Over = Vector3.Zero; Yaw = Rules.Yaw; Bare(false); Trail.Off(); Sheath.Off(); hidden = 0; Rig.Unsmash(); }

    // ───────────── attacks ─────────────
    Color Own => Class switch { "Paladin" => Fx.Colour(School.Holy), "Shaman" => new(.30f, .62f, 1), "Mage" => new(.95f, .45f, .95f), "Priest" => new(1, .92f, .66f), "Rogue" => new(.72f, .52f, 1), "Hunter" => new(.78f, .95f, .36f), "Warlock" => new(.50f, 1, .26f), "Druid" => new(1, .66f, .24f), _ => new(.62f, .80f, 1) };
    /// <summary>The spell of an attack, as large as it is at the end of a string, and with the reach that it has here.</summary>
    Skill Spell(Attack a) { var s = Skills.Find(Class, a.Spell!) ?? new Skill(a.Spell!, Form.Bolt, School.Steel, 0, 0, 1, 26, 0, a.Lead, a.Rest, a.Clip, ""); return s with { End = true, Raised = a.Raised, Radius = a.Way == Way.Round ? a.Reach : a.Way == Way.Cone ? a.Arc : s.Radius, Range = a.Way == Way.Cone ? a.Reach : s.Range }; }
    public void Begins(Attack a)
    {
        if (Boss is not null) { Winds(a); return; }
        Yaw = Rules.Yaw; Rig.Yaw = Yaw; Rig.Unsmash(); raised = false; seen = 0; shown = Act.Attack; bool still = Rules.Moving.Length() < 1.2f && !Rules.Air; float all = a.Long + (a.Count - 1) * (a.Way == Way.Shot ? 0 : a.Gap); spinning = a.Way == Way.Round && !a.Slam && a.Clip[0] == "Whirlwind"; var s = a.End ? Spell(a) : null; tone = s is null ? null : HeroBody.Shine(s); bool steel = s is null ? a.Way != Way.Shot : s.School == School.Steel || a.Way == Way.Swing;
        switch (a.Way)
        {
            case Way.Rush: { Rig.Strike(a.Clip, .4f, .7f); float time = Math.Clamp(((Foe.Rules.Pos - Rules.Pos).Length() - 1.5f) / a.Speed, .12f, .6f) + a.Lead; Fx.Dust(GlobalPosition, 1.4f); if (a.Spell == "Pursuit of Justice") Fx.Horses(this, time); if (a.Spell == "Ghost Wolf") Fx.Wolf(this, time); if (a.Spell == "Feral Charge") Fx.Beastly(this, time); if (a.Spell == "Summon Felsteed") Fx.Steed(this, time); Sounds.Play($"spell/{a.Spell}/cast", GlobalPosition, -1); if (GD.Randf() < .5f) Speak("charge", 0, true, 14); else Grunt(1); return; }
            case Way.Slip: Rig.Strike(a.Clip, a.Lead, all); return;
        }
        if (a.Raised) { raised = true; Rig.Smash(a.Lead, all); Fx.Gather(() => IsInstanceValid(this) && IsInsideTree() ? Trail.Tip : GlobalPosition, tone ?? Own, a.Lead); Sounds.Play($"spell/{a.Spell}/pre", GlobalPosition, -2); } else Rig.Strike(a.Clip, a.Lead, all, spinning || still, finish: a.End);
        if (s is not null) Sheath.Light(tone!.Value, all + .12f, a.Raised ? a.Lead * .92f : 0, s.Shield && Rules.Kit.Shield, Caster && !a.Raised ? .6f : 1);
        if (a.Slam) Trail.Swing(.02f, .5f, true, Own); else if (!a.Raised && steel) { Trail.Swing(a.Lead * .55f, a.Lead + .10f + (a.Count - 1) * a.Gap, a.Heavy, tone); Sounds.Play(a.Heavy || Holds ? "swing/2" : "swing/0", GlobalPosition, -3, delay: a.Lead * .4f); } if (s is not null && !steel && !a.Raised) { glow = Fx.Hands(Rig, s.Name, a.Lead + .1f); foreach (var g in glow) g.Energy = .75f; } Grunt(a.End || a.Slam ? a.Raised || a.Damage > 9 ? 2 : 1 : a.Heavy ? 1 : 0);
    }
    /// <summary>The spell of an attack goes off.</summary>
    public void Goes(Attack a)
    {
        if (Boss is not null) { Falls_(a); return; }
        var s = Spell(a); if (a.Way != Way.Rush && seen++ > 0 && a.Way is Way.Shot or Way.Fall) return; float far = Rules.Apart - Foe.Rules.Girth; bool near = far < a.Reach + .8f && Math.Abs(Foe.Rules.High - Rules.High) < 2.5f; Fx.Juice = 1; if (a.Way != Way.Slip && s.Name != "Shadow Word: Pain") Fx.Spell(Rig, s.Name, GlobalPosition, Yaw); Fx.Juice = 0; Sounds.Play($"spell/{s.Name}/cast", GlobalPosition, seen > 1 ? -5 : 0);
        switch (a.Way)
        {
            case Way.Rush: Fx.Rammed(this, near ? Foe.Chest : Chest + Ahead); Rig.Catch(.05f); ring.Shake(.32f); break;
            case Way.Swing or Way.Round or Way.Cone:
                if (s.Smash && s.School != School.Frost) { bool round = a.Way == Way.Round; float reach = a.Reach; Fx.Smash(GlobalPosition + Ahead * (a.Raised ? 1.2f : round ? .4f : .9f), reach, tone ?? Own, Yaw, round ? 360 : a.Arc); Sounds.Play("spell/Thunder Clap/cast", GlobalPosition, s.Name == "Thunder Clap" ? 0 : -4); }
                Fx.Show(this, s, near ? Foe : null, Trail.Tip); ring.Shake(a.Raised ? .42f : .28f); if (seen > 1) Trail.Swing(0, .08f, true, tone); break;
        }
    }
    /// <summary>Something comes down on a place: the picture begins as soon as it is called.</summary>
    public void Calls(Attack a, Vector3 at) { var m = new Marked { Where = () => at }; G.World.AddChild(m); m.GlobalPosition = at; Fx.Show(this, Spell(a), m, Rig.Hand); G.GetTree().CreateTimer(3, false).Timeout += () => { if (IsInstanceValid(m)) m.QueueFree(); }; }
    public void Slips(Attack a, Vector3 was) { var s = Spell(a); Keep(); var c = Fx.Colour(s.School); Fx.Ring(was, 1.6f, c, .25f); GlobalPosition = ring.At(Rules.Pos, Rules.High); Yaw = Rules.Yaw; Fx.Spell(Rig, s.Name, GlobalPosition, Yaw); Fx.Show(this, s, null, Chest); FxLights.Add(Chest, c, 2, 6, .35f); }
    /// <summary>Out of a jump onto the ground.</summary>
    public void Slams(Attack a) { Fx.Smash(ring.At(Rules.Pos, 0), a.Reach, Own); Sounds.Play("spell/Thunder Clap/cast", GlobalPosition, -3); ring.Shake(.4f); }
    public void Rolls() { rollYaw = Rules.Moving.LengthSquared() > 1 ? Mathf.Atan2(Rules.Moving.X, Rules.Moving.Y) : Rules.Yaw; if (Rules.Wish.LengthSquared() > .04f) rollYaw = Mathf.Atan2(Rules.Wish.X, Rules.Wish.Y); else rollYaw = Rules.Yaw + Mathf.Pi; Yaw = rollYaw; Rig.Yaw = Yaw; Rig.Roll(Feel.DodgeTime); Sounds.Play("roll", GlobalPosition, -5); Sounds.Play("jump/" + voice, GlobalPosition, -13); Fx.Dust(GlobalPosition, .8f); }
    public void Jumps() { Sounds.Play("jump/" + voice, GlobalPosition, -6); Rig.Go("JumpStart", 1.4f); } public void Lands() { Sounds.Play("land/" + voice, GlobalPosition, -8); Fx.Dust(GlobalPosition, .5f); }
    public void Grabs() { Rig.Strike(Rules.Kit.Grab, Feel.GrabLead, Feel.GrabLead + Feel.GrabRest, true); Sounds.Play("swing/0", GlobalPosition, -6); Grunt(0); }
    public void Seizes() { Grunt(1); Sounds.Play("hit/7/flesh", GlobalPosition, -2); } public void Throws() { Grunt(2); Sounds.Play("swing/2", GlobalPosition, 2); }

    // ───────────── being struck ─────────────
    public void Struck(Attack? a, float amount, string spell, bool heavy, bool great)
    {
        if (Boss is not null) { Bleeds(a, amount, spell, heavy, great); if (Rules.Beaten) Growls("death", 5); return; }
        var way = -Ahead; Rig.Flash(heavy ? .38f : .24f); Rig.Shake(heavy ? 1.2f : .7f); Rig.Catch(heavy ? .085f : .04f); if (Rules.Now == Act.Hurt) { Rig.Stop(); Rig.Strike(heavy ? ["CombatCritical", "CombatWound"] : ["CombatWound", "CombatCritical"], .04f, Math.Clamp(Rules.Length, .25f, 1.1f)); }
        else if (Rules.Now == Act.Flying) { bool far = Rules.Up > 8.5f || Rules.Going.Length() > 10; if (far && whirl == 0) whirling = Mathf.Tau / Math.Max(.5f, Rules.Up / Feel.Gravity * 2 + .1f); else if (!far) whirling = 0; }
        if (great) { Sounds.Play(heavy ? "crit/8/chain" : "hit/8/chain", GlobalPosition, 0); Fx.Blood(Chest, way, heavy ? 16 : 6); }
        else if (a is { End: true }) { Fx.Hit(Rig, spell, heavy ? 1.2f : 1); bool steel = (Foe.Boss is not null ? a.School : Skills.Find(Foe.Class, spell)?.School) is null or School.Steel; Sounds.Play($"spell/{spell}/hit", GlobalPosition, 0); if (steel || a.Way == Way.Swing) { Sounds.Play($"crit/{Foe.Sort}/{(Armoured ? "chain" : "flesh")}", GlobalPosition, 0); Fx.Blood(Chest, way, 14); } }
        else if (a is { Way: Way.Shot }) { Sounds.Play("spell/Arcane Explosion/hit", GlobalPosition, -7); }
        else { Fx.Hit(Rig, "Heroic Strike", heavy ? 1.1f : .8f); Sounds.Play($"{(heavy ? "crit" : "hit")}/{Foe.Sort}/{(Armoured ? "chain" : "flesh")}", GlobalPosition, heavy ? 2 : -1); Fx.Blood(Chest, way, heavy ? 16 : 8); }
        if (Rules.Beaten) { Mouth("death", 2); return; } if (!Speak(heavy ? "wound" : "hurt", -1, true, heavy ? .5f : .9f)) { }
    }
    public void Wards(Attack? a, bool heavy) { Sounds.Play(Rules.Kit.Shield ? "hit/7/shield" : "parry/heavy", GlobalPosition, heavy ? 2 : 0); Fx.Sparks(Rig.Shield + Ahead * .25f, heavy ? 18 : 10); Rig.Shake(1); FxLights.Add(Chest + Ahead * .6f, new(1, .85f, .55f), 1.6f, 4, .2f); }
    public void Turns() { Sounds.Play("parry/metal", GlobalPosition, 4); Fx.Sparks(Rig.Shield + Ahead * .3f, 34); FxLights.Add(Chest + Ahead, new(1, .9f, .6f), 3.4f, 8, .35f); Rig.Flash(.3f); Fx.Ring(Chest + Ahead * .5f, 1.4f, new(1, .92f, .6f), .22f); }
    public void Falls(float hard) { Fx.Dust(GlobalPosition, Math.Clamp(hard * .16f, .8f, 2.2f)); Sounds.Play("land/" + voice, GlobalPosition, -3); if (hard > 9) ring.Shake(.22f); whirling = 0; }
    public void Cheers() { Speak("cheer", 3, true); }

    // ───────────── the voice ─────────────
    AudioStreamPlayer? mouth; float busy, breath; bool words; readonly Dictionary<string, float> said = [];
    bool Speak(string what, float louder, bool word, float gap = 0, float pitch = 1) { if (Game.Voices <= .01f || G.Showing || G.Backstage || busy > 0 && (words || !word) || Rules.Beaten || said.TryGetValue(what, out float t) && G.Clock - t < gap) return false; if (!Mouth(what, louder, pitch, word)) return false; said[what] = G.Clock; return true; }
    bool Mouth(string what, float louder, float pitch = 1, bool word = true) { if (Sounds.Get($"voice/{voice}/{what}") is not { } s) return false; if (mouth is null) AddChild(mouth = new()); mouth.Stop(); mouth.Stream = s.Sound; mouth.VolumeDb = s.Loud + louder + Mathf.LinearToDb(Math.Max(.01f, Game.Voices)); mouth.PitchScale = pitch * (.97f + GD.Randf() * .06f); mouth.Play(); busy = Math.Min(3, (float)s.Sound.GetLength()) * (word ? 1 : .8f); words = word; return true; }
    public void Greets(bool first) { if (!Speak(first ? "attack!" : "incoming", 2, true)) Speak("charge", 2, true); }
    /// <summary>Effort: with some light blows, with most heavy ones, and with everything there is.</summary>
    void Grunt(int strong) { if (strong == 0 && (breath > 0 || GD.Randf() > .4f) || strong == 1 && breath > 0 || breath > 1.2f) return; bool loud = strong == 2 && Sounds.Has($"voice/{voice}/strong"); if (Speak(loud ? "strong" : "attack", strong switch { 0 => -5, 1 => -1, _ => 2.5f }, false, pitch: strong switch { 0 => 1.03f, 1 => 1, _ => loud ? 1 : .94f })) breath = strong == 0 ? 2.2f : 1.7f; }
}
