using Arpg.Client.Vfx;
using Godot;
using Legends.Core;
namespace Legends;

public partial class HeroBody
{
    Step? drop; bool Melee => !Rules.Caster;
    IEnumerable<FoeBody> Within(float range, float arc, float high = 3.2f)
    {
        var ahead = Ahead; foreach (var f in G.Foes.ToArray()) { if (f.Rules.Dead || !f.Shown) continue; var d = f.GlobalPosition - GlobalPosition; if (Math.Abs(d.Y) > high + f.Tall * .3f + (Rules.Airborne ? 1.5f : 0)) continue; d.Y = 0; float far = d.Length() - f.Wide * .5f; if (far > range) continue; if (arc < 360 && far > .7f && Mathf.RadToDeg(d.AngleTo(ahead)) > arc / 2 + 8) continue; if (G.Sees(Eyes, f.Eyes)) yield return f; }
    }
    bool Behind(FoeBody f) => Mathf.Cos(Yaw - f.Rules.Facing) > .5f && f.Rules.Awake;
    /// <summary>Everything a blow does to one enemy, with whatever stats, seals and talents add to it. `pays`: brings rage or mana.</summary>
    void Give(FoeBody f, float power, School school, Skill? s = null, Step? step = null, bool melee = true, bool pays = false, float push = 0, bool small = false)
    {
        if (f.Rules.Dead || !f.Shown) return; float k = 1; bool held = f.Rules.Has("slow") || f.Rules.Has("root") || f.Rules.Mood == Mood.Stunned && !f.Rules.Breed.Boss, heavy = step?.Heavy == true || s?.Heavy == true; if (Rules.JustDodged) k += Rules.Perk("after dodge"); if (f.Rules.Air > 0 || Rules.Airborne && step is not null) k += Rules.Perk("air damage"); if (step is { Bolts: > 0 }) k += Rules.Perk("bolt damage"); if (held) k += Rules.Perk("versus frozen") * (heavy ? 1 : .5f); if (s is { Hunts: > 0 } && f.Kind.type is 3 or 6) k *= s.Hunts;
        bool near = Rules.Caster && (step is { Bolts: 0 } || s is { End: true, Form: Form.Around or Form.Cone }); if (pays || near) Rules.Landed(power, near); else if (!small) Rules.Stir(); var b = Rules.Deal(power * k, school, s, melee && Behind(f), heavy, Math.Max(push, step?.Push ?? 0), step); Fx.Juice = s is { End: true, Count: 1 } ? 1 : 0; float did = Strike(f, b, s?.Name, small); Fx.Juice = 0; Rules.Did(did, school, s); if (s is not null) f.Last = s.Name; if (f.Rules.Has("touched")) Rules.Power = Math.Min(Rules.PowerMost, Rules.Power + 5);
        if (s is { Burn: > 0, Lasts: > 0 } && s.Form is Form.Bolt or Form.Strike or Form.Sweep) f.Rules.Put(s.Name, "burn", Rules.Hit * s.Burn, s.Lasts); if (s?.Mark == "touched") f.Rules.Put("touched", "touched", 1, s.Lasts); if (melee && Melee && !small && (step is not null || s?.Form == Form.Sweep)) foreach (var (name, extra) in Rules.Extras(power, true).ToArray()) Rules.Did(Strike(f, extra, name, true), extra.School, null);
    }
    float Strike(FoeBody f, Blow b, string? skill, bool small = false)
    {
        if (f.Rules.Dead) return 0; bool guard = f.Rules.Guarding > 0 && Mathf.Cos(Yaw - f.Rules.Facing) < -.35f && b.School == School.Steel; if (guard) { f.Riposte(); return 0; } float was = f.Rules.Health; f.Struck(b, (f.GlobalPosition - GlobalPosition) with { Y = 0 }, skill, Sort, small); float did = was - f.Rules.Health; Dealt += did; return did;
    }
    FoeBody? AimOn(float range) { var w = Wish(); return G.Aim(w.LengthSquared() > .05f ? w : Ahead, range, 60); }
    Vector3 AimWay(Vector3 from, float range) => AimOn(range) is { } f ? (f.Chest - from).Normalized() : (Ahead + Vector3.Up * .03f).Normalized();
    void Later(float time, Action what) => G.GetTree().CreateTimer(time, false).Timeout += () => { if (IsInstanceValid(this) && IsInsideTree() && !Rules.Dead) what(); };
    /// <summary>The colour and kind of an ordinary bolt, by class.</summary>
    (string Look, School School) Bolt_ => Rules.Pick(Rules.TrickOf("LLL")!) switch { "Fireball" => ("Firebolt", School.Fire), "Frostbolt" => ("Frostbolt", School.Frost), "Smite" => ("Smite", School.Holy), "Mind Flay" => ("Mind Flay", School.Shadow), _ => ("Arcane Missiles", School.Arcane) };
    /// <summary>The colour of the class on a weapon that ends a string by itself.</summary>
    Color Own => Rules.Class switch { "Paladin" => Fx.Colour(School.Holy), "Shaman" => new(.30f, .62f, 1), _ => new(.62f, .80f, 1) };
    /// <summary>The colour in which the weapon lights up for a skill.</summary>
    internal static Color Shine(Skill s) => Fx.Own(s.Name) is { } own_ ? own_ : s.School != School.Steel ? s.Name == "Thunder Clap" ? new(.30f, .62f, 1) : s is { End: true, School: School.Arcane } ? new(1, .34f, .90f) : Fx.Colour(s.School) : s.Name switch { "Heroic Strike" or "Shield Slam" or "Overpower" => new(1, .72f, .24f), "Cleave" or "Slam" => new(1, .42f, .14f), "Mortal Strike" => new(1, .26f, .11f), "Bloodthirst" or "Execute" => new(1, .10f, .16f), _ => new(.45f, .80f, 1) };

    // ───────────── strings ─────────────
    void Struck(Step s)
    {
        if (s.Slam && !IsOnFloor()) { drop = s; return; } if (s.Slam) { Land(s); return; }
        if (s.Bolts > 0)
        {
            var from = Rig.Hand; int n = s.Bolts + (s.Bolts > 1 ? (int)Rules.Perk("extra bolts") : 0); var (look, school) = Bolt_; bool told = false; for (int i = 0; i < n; i++) { float turn = Mathf.DegToRad((i - (n - 1) / 2f) * s.Spread); var way = AimWay(from, 34).Rotated(Vector3.Up, turn); G.World.AddChild(new Bolt(true, from, way, 32, 34, .35f, look, school, n > 1 && Math.Abs(turn) > .2f ? null : AimOn(34), f => { Give(f, s.Power, school, null, s, false, true); if (!told) { told = true; Rules.Style.Hit(s.Name, s.Power, 1, Rules.Airborne || f.Rules.Air > 0); } })); }
            Sounds.Play($"spell/{look}/cast", from, -11); FxLights.Add(from, Fx.Colour(school), 1.3f, 5, .18f); return;
        }
        var hit = Within(s.Range, s.Round ? 360 : s.Arc).ToArray(); if (s.Round) Fx.Sweep(this, s.Range, 360, Melee ? Fx.Steel : VfxPalette.For("Arcane"), .32f); if (!Melee && s.Heavy) { Fx.Ring(GlobalPosition, s.Range, Fx.Colour(Bolt_.School), .3f); Sounds.Play("spell/Arcane Explosion/cast", GlobalPosition, -5); } if (s.Pull > 0) foreach (var f in hit) f.Draw(GlobalPosition, s.Pull);
        foreach (var f in hit) Give(f, s.Power, School.Steel, null, s, true, true); for (int i = 1; i < s.Hits; i++) Later(i * .075f, () => { foreach (var f in Within(s.Range + .6f, s.Round ? 360 : s.Arc + 20).ToArray()) Give(f, s.Power, School.Steel, null, s, true, true); trail.Swing(0, .06f, false); Sounds.Play("swing/0", GlobalPosition, -8); });
        if (hit.Length > 0) { Rules.Style.Hit(s.Name, s.Power * s.Hits, hit.Length, Rules.Airborne || hit.Any(f => f.Rules.Air > 0)); Rig.Catch(s.Heavy ? .06f : .03f); G.Shake(s.Heavy ? .26f : .12f); if (s.Lift > 0) G.Freeze(.05f, .3f); if (Rules.Airborne) up = Math.Max(up, 2.6f); }
        // The closing blow of a long string can send a wave along the ground.
        if (s.Heavy) Wave();
    }
    void Wave()
    {
        if (Rules.Chain.Count(c => c is 'L' or 'H') >= 3 && Rules.Perk("wave") is var w and > 0) { var school = Rules.Class switch { "Paladin" => School.Holy, "Shaman" => School.Nature, _ => School.Steel }; var from = GlobalPosition; var way = Ahead; for (int i = 1; i < 5; i++) { int n = i; Later(i * .06f, () => { var at = from + way * n * 2.6f; if (G.Floor(at + Vector3.Up * 2, 6) is { } y) at.Y = y; Fx.Ring(at, 1.7f, Fx.Colour(school), .22f); Fx.Dust(at, .8f); foreach (var f in G.Foes.ToArray()) if (!f.Rules.Dead && f.Flat(at) < 1.9f + f.Wide * .4f) Give(f, w, school, melee: false, push: 1); }); } }
    }
    /// <summary>The drop from a jump arrives on the ground.</summary>
    void Land(Step s) { var hit = Within(s.Range, 360, 4).ToArray(); Fx.Smash(GlobalPosition, s.Range, Melee ? Own : Fx.Colour(Bolt_.School)); foreach (var f in hit) Give(f, s.Power, School.Steel, null, s, true, true); Sounds.Play("spell/Thunder Clap/cast", GlobalPosition, -3); G.Shake(.45f); if (hit.Length > 0) { Rules.Style.Hit(s.Name, s.Power, hit.Length, true); Rig.Catch(.07f); } }

    // ───────────── skills ─────────────
    void Cast_(Skill s, bool again = false)
    {
        var from = s.Raised ? trail.Tip : Rig.Hand; var shine = Shine(s); Fx.Juice = s.End && !again ? 1 : 0; Fx.Spell(Rig, s.Name, GlobalPosition, Yaw); Fx.Juice = 0; Sounds.Play($"spell/{s.Name}/cast", GlobalPosition, again ? -5 : 0); Rules.Stir(); int count = 0; if (s.Pull > 0) foreach (var f in Within(s.Radius + 4, 360).ToArray()) f.Draw(GlobalPosition, s.Pull);
        bool own = !again; if (s.End && !again) Boom(s, shine); if (own && (s.Form is not (Form.Bolt or Form.Ground or Form.Dash or Form.Blink) || s.Name == "Mind Flay")) Fx.Show(this, s, target, Melee ? trail.Tip : trail.Tip); int stood = G.Foes.Count(f => f.Rules.Awake && !f.Rules.Dead);
        switch (s.Form)
        {
            case Form.Sweep:
            {
                var hit = Within(s.Range + .5f, s.Radius + 20).ToArray(); if (target is { } t && IsInstanceValid(t) && !t.Rules.Dead && t.GlobalPosition.DistanceTo(GlobalPosition) < s.Range + t.Wide && !hit.Contains(t)) hit = [t]; if (s.Single || s.Name == "Stormstrike") hit = [.. hit.OrderBy(f => f == target ? 0 : f.GlobalPosition.DistanceTo(GlobalPosition)).Take(1)];
                foreach (var f in hit) { float power = Rules.Finishes(s, f.Rules) ? s.Power : 1.2f; Give(f, power, s.School, s); for (int i = 1; i < s.Count; i++) Later(i * .1f, () => Give(f, power, s.School, s)); if (s.Name == "Execute" && f.Rules.Dead) { G.Freeze(.16f, .1f); Rules.Power = Math.Min(Rules.PowerMost, Rules.Power + 15); } if (Rules.Perk(s.Name + ":chain") is var ch and > 0) Leap(f, 3, 9, x => Give(x, ch, School.Nature, melee: false), School.Nature, false); }
                count = hit.Length; if (count > 0) { Rig.Catch(.06f); G.Shake(.42f); } break;
            }
            case Form.Around: { if (own) { } else if (s.School == School.Steel) Fx.Sweep(this, s.Radius, 360, s.End ? Fx.Pal(shine) : Fx.Steel, .4f); else Fx.Ring(GlobalPosition, s.Radius, Fx.Colour(s.School), .42f); var hit = Within(s.Radius, 360).ToArray(); count = hit.Length; foreach (var f in hit) Give(f, s.Power, s.School, s, push: Rules.Perk(s.Name + ":push")); if (s.Name.EndsWith("Totem") && !again) G.World.AddChild(new TotemBody(this, s, GlobalPosition + Ahead * 1.2f)); G.Shake(.35f); if (hit.Length > 0 && Melee) Rig.Catch(.04f); break; }
            case Form.Cone: { if (!own) Fx.Cone(this, s.Range, s.Radius, s.School); foreach (var f in Within(s.Range, s.Radius).ToArray()) { Give(f, s.Power, s.School, s); count++; } G.Shake(.2f); break; }
            case Form.Strike:
            {
                if (target is not { } t || !IsInstanceValid(t) || t.Rules.Dead) { if (!again) { Rules.Ready(s.Name); Rules.Power = Math.Min(Rules.PowerMost, Rules.Power + s.Cost); if (!s.End) G.Hud.Refuse("target"); else if (Melee) Fx.Sweep(this, 3.6f, 120, Fx.Pal(shine), .28f); } break; } bool ends = Rules.Finishes(s, t.Rules); float power = ends ? s.Power : 1.3f; if (s.Falls > 0) { t.Rules.Stun(s.Falls + .08f); bool last = grand; Later(s.Falls, () => { if (!IsInstanceValid(t) || t.Rules.Dead) return; Give(t, power, s.School, s, melee: false); G.Shake(.3f); Rig.Catch(.04f); if (s.End && !again && (last || t.Rules.Dead)) { int left_ = G.Foes.Count(f => f.Rules.Awake && !f.Rules.Dead); G.Grand(t.Chest, left_ == 0 ? .85f : .6f, left_ == 0); } }); if (!again) { Rules.Style.Hit(s.Name, s.Power, 1); if (s.End && s.Heavy) Later(s.Falls, Wave); } break; } Give(t, power, s.School, s, melee: false); count = 1; if (s.Name == "Shadow Word: Death" && !t.Rules.Dead) { Rules.Health = Math.Max(1, Rules.Health - Rules.Most * .08f); G.Hud.Hurt(.08f); } G.Shake(.25f); break;
            }
            case Form.Chain: { if (target is { } t && IsInstanceValid(t) && !t.Rules.Dead) { count = 1; if (s.Name == "Avenger's Shield") { Tossed(t, s, from); break; } Leap(t, s.Count, s.Radius, f => Give(f, s.Power, s.School, s, melee: false), s.School, true, from); G.Shake(.2f); } break; }
            case Form.Bolt:
            {
                var on = target is { } t && IsInstanceValid(t) && !t.Rules.Dead ? t : AimOn(s.Range); bool told = false; for (int i = 0; i < s.Count; i++) { int n = i; void Go() { var hand = Rig.Hand; bool flay = s.Name is "Mind Flay" or "Arcane Missiles"; float turn = flay ? 0 : Mathf.DegToRad((n - (s.Count - 1) / 2f) * 10); var live = on is not null && IsInstanceValid(on) && !on.Rules.Dead ? on : null; var way = (live is null ? (Ahead + Vector3.Up * .03f).Normalized() : (live.Chest - hand).Normalized()).Rotated(Vector3.Up, turn); G.World.AddChild(new Bolt(true, hand, way, s.Speed, s.Range, s.Radius > 0 ? .55f : .4f, s.Name, s.School, turn == 0 ? live : null, f => { Give(f, Rules.Finishes(s, f.Rules) ? s.Power : 1.3f, s.School, s, melee: false); if (!told) { told = true; Rules.Style.Hit(s.Name, s.Power); } G.Shake(.2f); if (s.End && (grand && n == 0 || f.Rules.Dead && !G.Foes.Any(x => x.Rules.Awake && !x.Rules.Dead))) { G.Grand(f.Chest, f.Rules.Dead ? .85f : .6f, f.Rules.Dead); grand = false; } }) { Burst = s.Radius, Last = s.End && (s.Count == 1 || n == s.Count - 1), Size = s.End && s.Count == 1 ? 1.22f : 1, Splash = f => Give(f, s.Power * .5f, s.School, melee: false) }); } if (i > 0 && s.Name is ("Mind Flay" or "Arcane Missiles")) Later(i * .11f, Go); else Go(); } break;
            }
            case Form.Ground: { var at = target is { } t && IsInstanceValid(t) ? t.GlobalPosition : GlobalPosition + Ahead * 11; if (G.Floor(at + Vector3.Up * 3, 12) is { } y) at.Y = y; Burning(at, s, .16f, false); break; }
            case Form.Near: { Burning(GlobalPosition, s, s.Raised ? .01f : .10f, Rules.Perk(s.Name + ":follow") > 0); if (s.Name.EndsWith("Totem")) G.World.AddChild(new TotemBody(this, s, GlobalPosition + Ahead * 1.2f)); break; }
            case Form.Totem: { for (int i = 0; i < s.Count; i++) G.World.AddChild(new TotemBody(this, s, GlobalPosition + Ahead.Rotated(Vector3.Up, s.Count == 1 ? 0 : (i - .5f) * 1.6f) * 1.6f)); break; }
            case Form.Dash: { if (target is { } t && IsInstanceValid(t)) { dashTo = t; dashing = s; dashLeft = .75f; dash = (t.GlobalPosition - GlobalPosition).Normalized() * 34; } else { dashing = null; dashTo = null; dash = Ahead * 30; dashLeft = .28f; } Rig.Strike(["ShieldBash", "Attack1H"], .4f, .7f); Fx.Dust(GlobalPosition, 1.4f); float long_ = target is { } h_ && IsInstanceValid(h_) ? Math.Clamp(h_.GlobalPosition.DistanceTo(GlobalPosition) / 34, .15f, .7f) : .28f; if (s.Name == "Pursuit of Justice") Fx.Horses(this, long_); if (s.Name == "Ghost Wolf") Fx.Wolf(this, long_); break; }
            case Form.Blink: { var w = Wish(); var way = w.LengthSquared() > .05f ? w.Normalized() : s.Name == "Fade" ? -Ahead : Ahead; var was = GlobalPosition; float go = s.Range; if (Rules.Chain.Length > 1 && G.Aim(way, s.Range + 9, 80) is { } to) { var d = (to.GlobalPosition - was) with { Y = 0 }; way = d.Normalized(); go = Math.Clamp(d.Length() - to.Wide * .5f - 1.5f, 0, s.Range); } Velocity = Vector3.Zero; for (float left = go; left > 0; left -= .8f) { var at = GlobalTransform; at.Origin += Vector3.Up * .5f; if (TestMove(at, way * .8f)) break; at.Origin += way * .8f; if (G.Floor(at.Origin + Vector3.Up * .3f, 5) is not { } y || y - GlobalPosition.Y > 1.4f) break; GlobalPosition = new(at.Origin.X, y + .04f, at.Origin.Z); } ResetPhysicsInterpolation(); if (s.Name != "Fade" || w.LengthSquared() > .05f) Yaw = Mathf.Atan2(way.X, way.Z); Fx.Ring(was, 1.6f, Fx.Colour(s.School), .25f); Fx.Spell(Rig, s.Name, GlobalPosition, Yaw); if (own) Fx.Show(this, s, null, Chest); FxLights.Add(Chest, Fx.Colour(s.School), 2, 6, .35f); if (Rules.Perk(s.Name + ":burst") is var bb and > 0) Later(.02f, () => { Fx.Ring(was, 6, Fx.Colour(s.School), .4f); foreach (var f in G.Foes.ToArray()) if (!f.Rules.Dead && f.GlobalPosition.DistanceTo(was) < 6) Give(f, bb, s.School, melee: false, push: 2); }); break; }
            case Form.Self:
            {
                if (!own) Fx.Ring(GlobalPosition, 3.4f, Fx.Colour(s.School), .45f); if (s.Mark is "shield" or "thorns" or "holy shield" or "immune" or "mirror" or "mana shield" or "shadowform" or "wrath" or "endure" or "haste" or "mend") Fx.Stay(this, Rig, s.Name, () => Rules.Marks.Any(m => m.Name == s.Name)); if (s.Heals > 0) G.Hud.Number(Chest + Vector3.Up * .8f, $"+{Rules.Most * s.Heals * (1 + Rules.Perk("healing")):0}", new(.4f, 1, .45f), 24); G.Shake(.12f);
                if (Rules.Perk(s.Name + ":burst") is var b and > 0) { Fx.Ring(GlobalPosition, 6.5f, Fx.Colour(s.School), .4f); foreach (var f in Within(6.5f, 360).ToArray()) { Give(f, b, s.School, melee: false, push: 3); count++; } } break;
            }
        }
        if (s.End && !again && s.Form is not (Form.Bolt or Form.Ground or Form.Self)) { int left = G.Foes.Count(f => f.Rules.Awake && !f.Rules.Dead); if (count > 0 && (grand && !s.Raised || stood > 0 && left == 0)) G.Grand(target is { } g && IsInstanceValid(g) ? g.Chest : GlobalPosition + Ahead * 1.5f, left == 0 ? .85f : .6f, left == 0); }
        if (count > 0 && !again) Rules.Style.Hit(s.Name, s.Power, count); if (s.End && !again && s.Heavy) Wave(); if (s.Echo > 0 && !again) Later(.42f, () => Cast_(s with { Power = s.Power * s.Echo, Echo = 0, Heals = 0, Pull = 0, Lasts = s.Form == Form.Bolt ? 0 : s.Lasts, Slow = s.Slow, Quake = s.Quake, Stun = s.Stun * .5f }, true));
    }
    /// <summary>What a skill has on top of its own effect when it ends a string. The client's effect stays; this lies over it.</summary>
    void Boom(Skill s, Color c)
    {
        if (s.Smash) { bool round = s.Form is Form.Around or Form.Near; float r = round ? s.Radius : s.Range; if (s.School != School.Frost) Fx.Smash(s.Raised ? GlobalPosition + Ahead * 1.2f : GlobalPosition + Ahead * (round ? .4f : .9f), r, c, Yaw, round ? 360 : s.Radius); Sounds.Play("spell/Thunder Clap/cast", GlobalPosition, s.Name == "Thunder Clap" ? 0 : -4); G.Shake(.5f); Rig.Catch(.07f); return; }
        if (s.Lift > 0) G.Freeze(.05f, .3f);
    }
    /// <summary>Ground that burns or freezes for a while. With the right talent it goes where the hero goes.</summary>
    void Burning(Vector3 at, Skill s, float delay, bool follow)
    {
        Zone zone = null!; bool first = true; zone = new Zone(at, s.Radius, delay, s.Lasts, s.School, true, s.Name) { Lands = () => { int n = 0; foreach (var f in G.Foes.ToArray()) if (!f.Rules.Dead && f.Flat(zone.GlobalPosition) < s.Radius) { Give(f, s.Power, s.School, s, melee: false); n++; } if (n > 0 && first) Rules.Style.Hit(s.Name, s.Power + 1, n); first = false; G.Shake(.3f); }, Burns = () => { foreach (var f in G.Foes.ToArray()) if (!f.Rules.Dead && f.Flat(zone.GlobalPosition) < s.Radius) { Give(f, s.Burn * .55f, s.School, melee: false, small: true); if (s.Slow > 0) f.Rules.Put("slowed", "slow", s.Slow, s.SlowTime); } } }; if (follow) zone.Follow = this; G.World.AddChild(zone);
    }
    /// <summary>The shield flies from one to the next and comes back.</summary>
    void Tossed(FoeBody first, Skill s, Vector3 from)
    {
        var on = new List<FoeBody> { first }; while (on.Count < s.Count && G.Foes.Where(f => !on.Contains(f) && !f.Rules.Dead && f.Shown && f.GlobalPosition.DistanceTo(on[^1].GlobalPosition) < s.Radius).MinBy(f => f.GlobalPosition.DistanceSquaredTo(on[^1].GlobalPosition)) is { } next) on.Add(next); const float each = .17f;
        Func<Vector3> Where(FoeBody f) { var last = f.Chest; return () => IsInstanceValid(f) && f.IsInsideTree() ? last = f.Chest : last; } Fx.Toss(this, Rules.Life.Worn.TryGetValue(Slot.Off, out var held) ? held.Id.ToString() : null, [() => from, .. on.Select(Where), () => Chest], each); for (int i = 0; i < on.Count; i++) { var f = on[i]; Later(each * (i + 1), () => { if (!IsInstanceValid(f) || f.Rules.Dead) return; Give(f, s.Power, s.School, s, melee: false); Fx.Clang(f.Chest, Yaw); Sounds.Play("parry/metal", f.GlobalPosition, 2); G.Shake(.28f); Rig.Catch(.03f); }); }
    }
    /// <summary>Jumps from one enemy to the next nearest that has not been struck yet.</summary>
    void Leap(FoeBody first, int count, float reach, Action<FoeBody> does, School school, bool hitFirst, Vector3? from = null)
    {
        var done = new HashSet<FoeBody>(); var now = first; var at = from ?? first.Chest; if (!hitFirst) done.Add(first); for (int i = 0; i < count; i++) { if (i > 0 || !hitFirst) { var last = now; now = G.Foes.Where(f => !done.Contains(f) && !f.Rules.Dead && f.Shown && f.Rules.Awake | i > 0 && f.GlobalPosition.DistanceTo(last.GlobalPosition) < reach).OrderBy(f => f.GlobalPosition.DistanceSquaredTo(last.GlobalPosition)).FirstOrDefault(); if (now is null) break; } done.Add(now); var a = at; var to = now; at = now.Chest; Later(i * .07f + .01f, () => { if (!IsInstanceValid(to)) return; if (school == School.Nature) Fx.Jump(a, to.Chest); else Fx.Arc(a, to.Chest, Fx.Colour(school), .22f); does(to); }); }
    }
    /// <summary>Somebody has died. What the talents make of it.</summary>
    public void Slain(FoeBody f)
    {
        if (!G.Foes.Any(o => o != f && o.Rules.Awake && !o.Rules.Dead)) Won(f.Rules.Breed.Boss);
        if (Rules.Perk("kill speed") is var q and > 0) Rules.Put("kill speed", "haste", q, 5); foreach (var s in Rules.Skills) if (Rules.Perk(s.Name + ":reset") > 0 && (s.Name == f.Last || s.Form == Form.Dash)) Rules.Ready(s.Name);
        if (Rules.Perk("spread") > 0) foreach (var m in f.Burnt) foreach (var o in G.Foes.Where(o => o != f && !o.Rules.Dead && o.GlobalPosition.DistanceTo(f.GlobalPosition) < 8).Take(3)) o.Rules.Put(m.Name, "burn", m.Amount, 6); if (Rules.Perk("burst") is var b and > 0) { var at = f.GlobalPosition; float n = f.Rules.Most * b; Later(.08f, () => { Fx.Blaze(at, 5); Fx.Ring(at, 5, Fx.Colour(School.Fire), .35f); foreach (var o in G.Foes.ToArray()) if (o != f && !o.Rules.Dead && o.GlobalPosition.DistanceTo(at) < 5.5f) o.Struck(new Blow(n, School.Fire, Heavy: true, Push: 2), o.GlobalPosition - at, null, 0); }); }
    }

    // ───────────── riding ─────────────
    Rig? steed; public bool Mounted => steed is not null; float saddle = 1.2f;
    /// <summary>A horse for some, a wolf for others. It leaves at the first blow.</summary>
    public void Mount(bool on)
    {
        if (on == Mounted) return; if (!on) { steed!.QueueFree(); steed = null; Rig.Over = Vector3.Zero; Rig.Stop(); Rig.Go("Stand"); Fx.Dust(GlobalPosition, 1); return; } if (Rules.Now != Doing.Free || Rules.Calm < 3 || !IsOnFloor() || G.Realm.Dungeon || G.Foes.Any(f => f.Rules.Awake && !f.Rules.Dead)) { G.Tell(G.Realm.Dungeon ? "Not in here" : "Not now", 1.2f); return; }
        int look = Rules.Life.Race switch { "Orc" => 14573, "Troll" => 14339, "Tauren" => 14578, "Undead" => 10670, "Blood Elf" => 18696, "Dwarf" => 14347, "Gnome" => 14374, "Night Elf" => 14331, "Draenei" => 17063, _ => 14583 }; if (Cast.Mount(look) is not { } a) { G.Tell("No mount", 1.2f); return; } steed = new Rig(a) { Yaw = Yaw }; AddChild(steed); steed.Go("Stand"); saddle = steed.Socket(0) is { } seat ? seat.Position.Y : steed.Tall * .55f; Rig.Strike(["Mount"], 0, 1); Rig.Stop(); Fx.Dust(GlobalPosition, 1.4f); Sounds.Play("roll", GlobalPosition, -5);
    }
    void Ride(Vector3 v, bool ground)
    {
        var s = steed!; float fast = v.Length(); s.Yaw = Rig.Yaw = Yaw; s.Go(!ground && air > .15f && s.Has("Jump") ? "Jump" : fast > .4f ? "Run" : "Stand", fast > .4f ? Math.Clamp(fast / 11, .6f, 1.6f) : 1); Rig.Go(Rig.Has("Mount") ? "Mount" : "Stand"); Rig.Over = s.Socket(0) is { } seat && seat.IsInsideTree() ? seat.GlobalPosition - s.GlobalPosition : Vector3.Up * saddle; stepped += fast * (float)GetPhysicsProcessDeltaTime(); if (stepped > 3.4f) { stepped = 0; Sounds.Play("step/human-male", GlobalPosition, -6); }
    }
}

/// <summary>A totem of the shaman: stands, shoots or only marks the middle of what it does.</summary>
public partial class TotemBody : Node3D
{
    readonly HeroBody me; readonly Skill s; float left, next = .3f; static Game G => Game.It; public TotemBody(HeroBody me, Skill s, Vector3 at) { this.me = me; this.s = s; left = s.Lasts; Position = at; }
    public override void _Ready() { if (G.Floor(GlobalPosition + Vector3.Up * 2, 6) is { } y) GlobalPosition = GlobalPosition with { Y = y }; if (Cast.Mount(s.School == School.Fire ? 4589 : 4588) is { } a) { var r = new Rig(a); AddChild(r); r.Go("Stand"); } Fx.Dust(GlobalPosition, .8f); }
    public override void _PhysicsProcess(double delta)
    {
        if (G.Paused) return; float dt = (float)delta; left -= dt; if (left <= 0 || !IsInstanceValid(me)) { QueueFree(); return; } if (s.Form != Form.Totem) return; next -= dt; if (next > 0) return; next = .85f / me.Rules.Speed; var from = GlobalPosition + Vector3.Up * 1.5f; if (G.Foes.Where(f => !f.Rules.Dead && f.Shown && f.Rules.Awake && f.GlobalPosition.DistanceTo(GlobalPosition) < s.Range && G.Sees(from, f.Eyes)).MinBy(f => f.GlobalPosition.DistanceSquaredTo(GlobalPosition)) is not { } on) return;
        G.World.AddChild(new Bolt(true, from, (on.Chest - from).Normalized(), 24, s.Range + 4, .4f, "Firebolt", School.Fire, on, f => me.Shot(f, s))); Sounds.Play("spell/Firebolt/cast", from, -10);
    }
}
public partial class HeroBody { public void Shot(FoeBody f, Skill s) => Give(f, s.Power, s.School, melee: false, small: true); }
