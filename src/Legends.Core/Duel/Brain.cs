using System.Numerics;
using Legends.Core;
namespace Legends.Duel;

/// <summary>
/// The computer as an opponent. It has the same buttons as a player and sees everything a little late: `Skill` 0 is easy, 1 ordinary, 2 hard. It never stands still for long, and it does not know what is pressed, only what can be seen.
/// </summary>
public sealed class Brain(Duelist me, float skill, int seed)
{
    readonly Random dice = new(seed); Duelist foe => me.Foe; float side = 1, sideLeft, wait, think, seenAt; Act seen; Attack? seenBlow; Run? seenRun; bool judged; string plan = ""; float planLeft, guard, press; float urge; int met; readonly HashSet<int> shots = []; float reach; Vector2 run; float runLeft; /* Which great move it saves for, and how often it had used one when it last thought about that. */ int aim = 0, spent = -1;
    float Late => .34f - .10f * skill; float Wit => .30f + .28f * skill; bool Chance(float p) => dice.NextSingle() < p; float Between(float a, float b) => a + (b - a) * dice.NextSingle();
    /// <summary>What this class wants between itself and the other one.</summary>
    float Liked => me.Kit.Caster ? 7.5f : 2.6f;
    public void Tick(float dt)
    {
        var b = me.Bout; if (b.Phase != Phase.Fight) { me.Wish = default; me.WantGuard = false; return; } var to = foe.Pos - me.Pos; float far = MathF.Max(.01f, to.Length()); var way = to / far; /* From somebody large one stands as far as the body is wide. */ far = MathF.Max(.01f, far - (foe.Girth - Feel.Body)); var across = new Vector2(-way.Y, way.X) * side; sideLeft -= dt; wait -= dt; think -= dt; planLeft -= dt; guard -= dt; press -= dt; runLeft -= dt; urge += dt * (.35f + .25f * skill);
        if (sideLeft <= 0) { sideLeft = Between(.5f, 1.7f); if (Chance(.55f)) side = -side; if (b.Stage.Room(me.Pos, out var off) < 4) side = Vector2.Dot(across, off) < 0 ? -side : side; } if (foe.Now != seen || foe.Blow != seenBlow || foe.Run != seenRun) { seen = foe.Now; seenBlow = foe.Blow; seenRun = foe.Run; seenAt = b.Total; judged = false; } float since = b.Total - seenAt;

        // ───────────── out of somebody's hands ─────────────
        if (me.Now == Act.Held && foe.Now == Act.Throwing && me.Clock > .08f && !judged) { judged = true; if (Chance(Wit * .55f)) me.Press("G"); } if (me.Now == Act.Flying && me.High < 1 && me.Up < 0 && !judged) { judged = true; if (Chance(Wit * .7f)) { me.Wish = -way; me.Press("D"); } }

        // ───────────── what comes at me ─────────────
        me.WantGuard = guard > 0; float danger = Threat(out bool low, out bool wide); if (danger < 90 && !judged && me.Now != Act.Super && since > Late * Between(.7f, 1.2f))
        {
            judged = true; if (Chance(Wit + .16f)) { float how = dice.NextSingle(); if (low && how < .45f) { plan = "J"; planLeft = MathF.Max(0, danger - .30f); } else if (how < (me.Guard < 40 ? .85f : .42f) && me.Dodges >= 1) { plan = "D"; planLeft = MathF.Max(0, danger - .16f); run = Chance(.7f) ? across : me.Kit.Caster ? -way : way; } else if (me.Guard > 25) { guard = MathF.Max(.18f, danger + (foe.Now == Act.Super ? .55f : .20f)); } else if (wide) { run = across; runLeft = .5f; } }
        }
        if (plan is "D" or "J" && planLeft <= 0) { if (plan == "D") me.Wish = run; me.WantGuard = false; me.Press(plan); plan = ""; return; }
        foreach (var s in b.Shots) if (s.By == foe && !shots.Contains(s.Id)) { float time = (Vector2.Distance(s.Pos, me.Pos) - 1) / s.Way.Length(); if (time > .34f || Vector2.Dot(s.Way, me.Pos - s.Pos) < 0) continue; shots.Add(s.Id); if (!Chance(Wit + .2f)) continue; if (Chance(.35f) && me.Dodges >= 1.4f) { plan = "D"; planLeft = MathF.Max(0, time - .12f); run = Chance(.6f) ? across : way; } else if (Chance(.4f)) { plan = "J"; planLeft = MathF.Max(0, time - .22f); } else guard = time + .15f; }
        if (b.Drops.FirstOrDefault(d => d.By == foe && Vector2.Distance(d.At, me.Pos) < d.What.Wide + .4f && !shots.Contains(-d.Id)) is { } drop) { shots.Add(-drop.Id); if (Chance(Wit)) { if (me.Dodges >= 1 && Chance(.6f)) { me.Wish = across; me.Press("D"); return; } guard = drop.Left + .12f; } }
        if (shots.Count > 200) shots.Clear();

        if (b.Floors.Count > 0 && Flee(b, dt)) return;

        // ───────────── a string that has begun goes on ─────────────
        if (me.Now == Act.Attack && plan.Length > 0 && plan is not ("D" or "J")) { if (me.Touched || me.Blow!.Way is Way.Shot or Way.Fall or Way.Rush || Chance(.5f * dt * 60 * .04f)) { if (press <= 0 && me.Clock > me.Blow!.Lead * .6f) { string k = plan[..1]; plan = plan[1..]; press = .09f; if (k is "S" or "T") { me.WantGuard = true; me.Press(k == "S" ? "L" : "H"); me.WantGuard = false; } else me.Press(k); } } }
        // A blow that has met something may lead into a big one.
        if (me.Now == Act.Attack && me.Touched && foe.Now is Act.Hurt or Act.Flying && me.Now == Act.Attack && me.Touched && met != me.Met) { met = me.Met; if (Best(far, true) is { } great && Chance(.22f + .16f * skill)) { plan = ""; me.Press(great); return; } }

        // ───────────── moving ─────────────
        float gap = far - (Liked + reach); Vector2 wish = way * Math.Clamp(gap * .8f, -1, 1) + across * (MathF.Abs(gap) < 2 ? .95f : .45f); if (foe.Now is Act.Down or Act.Rising) wish = across * .8f + way * Math.Clamp((far - 3.2f) * .5f, -1, 1); float room = b.Stage.Room(me.Pos, out var free); if (room < 3.5f) wish += free * (3.5f - room) * .8f; bool sees = foe.Boss is { Fixed: true } || b.Stage.Sees(me.Pos, foe.Pos, .3f); if (!sees) wish = Around(b.Stage, way); if (runLeft > 0) wish = run; if (guard > 0) wish *= .5f; me.Wish = wish.LengthSquared() > 1 ? Vector2.Normalize(wish) : wish;
        if (guard > 0 || think > 0 || me.Now != Act.Free || wait > 0 || !sees && far > 3) return; think = Between(.05f, .13f); if (me.Air) { if (far < 3.4f && Chance(.5f)) { plan = Chance(.5f) ? "L" : ""; me.Press(Chance(.55f) ? "H" : "L"); } return; }

        // ───────────── attacking ─────────────
        if (foe.Now is Act.Down or Act.Rising or Act.Out) { if (Chance(.05f)) reach = Between(-.4f, 1.2f); return; } bool open = foe.Now is Act.Dazed || foe.Now == Act.Attack && foe.Blow is { } fb && foe.Clock > fb.Lead + .05f || foe.Now == Act.Super && foe.Run is { } fr && fr.Clock > fr.What.Strokes[^1].T; if (open) urge += .8f;
        if (foe.Now == Act.Flying && foe.High > .3f && far < 4.2f) { Do(me.Kit.Caster ? Chance(.4f) ? "LLL" : Chance(.5f) ? "LLH" : "LLLL" : Chance(.4f) ? "LLLH" : Chance(.5f) ? "LLLL" : "LLL"); return; }
        if (me.Meter >= 100 && (open || far > 5.5f || foe.Idle > .7f) && Best(far, open) is { } big && Chance((open ? .30f : .010f) + (me.Meter > 280 ? .02f : 0) + (foe.Idle > .7f ? .05f : 0))) { me.Press(big); wait = .1f; return; } if (urge < .28f && !Chance(.05f)) return;
        if (far < 2.5f && (foe.Guarding && foe.GuardFor > .2f || Chance(.10f)) && Chance(.45f)) { me.Press("G"); urge = -.1f; return; }
        if (far < 4.0f) { string[] near = me.Kit.Caster ? ["LH", "LLH", "S", "HH", "LLL", "LLLH", "H", "LHH", "LLHH", "HL"] : ["LLL", "LH", "LLH", "LLLH", "HH", "LLL", "LHH", "S", "LLLH", "LLLL", "LLHH", "HL", "HHH"]; Do(near[dice.Next(near.Length)]); urge = Between(-.45f, .1f) + .1f * skill; return; }
        if (me.Kit.Caster) { if (far > 4) { string[] afar = ["LLL", "LLL", "LLLH", "T", "L", "LL", "LHH", "LLLL", "M"]; Do(afar[dice.Next(afar.Length)]); urge = Between(-.5f, .05f) + .1f * skill; } }
        else if (far < 17) { float p = dice.NextSingle(); if (p < .26f) Do(Chance(.6f) ? "MLLL" : "MLH"); else if (p < .42f) Do("T"); else if (p < .5f && me.Class is "Shaman" or "Paladin" or "Druid" && far < 9) Do("H" + (Chance(.5f) ? "H" : "")); else if (p < .58f) { me.Wish = way; me.Press("J"); plan = ""; } else reach = Between(-.6f, .4f); urge = Between(-.3f, .15f); }
    }
    float fled; Vector2 flight;
    /// <summary>Out of the dangerous places on the floor, to the nearest one that stays free. Over a wave it jumps, and when there is no time left it rolls.</summary>
    bool Flee(Bout b, float dt)
    {
        fled -= dt; /* How early it leaves depends on how far the way out can be. */ static float Ahead_(Blaze f) => f.Patch.Figure switch { Figure.Haven => 2.3f, Figure.Tiles => 1.3f, _ => f.Patch.Gap > 0 ? 1.5f : f.Patch.Follows ? 1.6f : .85f };
        /* A low wave is nothing to run from: whoever runs along with it stays in it longest. One jumps, towards it. */ static bool Low(Blaze f) => f.Patch.Figure == Figure.Wave && !f.Patch.High;
        if (b.Floors.FirstOrDefault(f => f.By == foe && Low(f) && !f.Passed && f.Bad(me.Pos, .22f)) is { } wave)
        {
            me.WantGuard = false; me.Wish = Vector2.Normalize(wave.At - me.Pos) * .5f; if (me.Now is Act.Attack or Act.Super) { if (me.Dodges >= 1 && wave.Bad(me.Pos, .1f)) me.Press("D"); } else if (!me.Air) me.Press("J"); return true;
        }
        bool Bad(Vector2 p, float soon) => b.Floors.Any(f => f.By == foe && !Low(f) && f.Clock > Late * .8f && f.Bad(p, soon));
        if (b.Floors.FirstOrDefault(f => f.By == foe && f.Patch.Follows && f.Clock > Late && Vector2.Distance(f.At, me.Pos) < f.Patch.Reach + 2.4f) is { } near) { var away = Vector2.Normalize(me.Pos - near.At); if (b.Stage.Room(me.Pos + away * 2, out var inward) < .5f) away = Vector2.Normalize(new Vector2(-away.Y, away.X) * side + inward * .4f); me.WantGuard = false; me.Wish = away; if (me.Dodges >= 1 && near.Bad(me.Pos, .1f)) me.Press("D"); return true; }
        if (!b.Floors.Any(f => f.By == foe && !Low(f) && f.Clock > Late * .8f && f.Bad(me.Pos, Ahead_(f)))) { if (fled > 0) { me.Wish = flight; return true; } return false; }
        if (fled <= 0) { float best = 1e9f; for (int i = 0; i < 24; i++) foreach (float d in new[] { 1.8f, 3.6f, 5.4f, 7.5f, 10 }) { float a = i * MathF.PI / 12; var w = new Vector2(MathF.Sin(a), MathF.Cos(a)); var p = me.Pos + w * d; if (b.Stage.Room(p, out _) < .3f || Vector2.Distance(p, foe.Pos) < foe.Girth + .8f || Bad(p, d / 8 + .7f)) continue; float c = d + (Vector2.Distance(p, foe.Pos) - foe.Girth) * .12f; if (c < best) { best = c; flight = w; } } if (best > 1e8f) flight = Vector2.Normalize(me.Pos - foe.Pos); fled = .14f; }
        me.WantGuard = false; me.Wish = flight; if (me.Dodges >= 1 && Bad(me.Pos, .16f)) me.Press("D"); return true;
    }
    /// <summary>The way around whatever stands between the two, on the shorter side.</summary>
    Vector2 Around(Stage stage, Vector2 way)
    {
        foreach (var (at, r) in stage.Pillars) { var o = me.Pos - at; float along = -Vector2.Dot(o, way); if (along < 0 || along > me.Apart || (o + way * along).Length() > r + .4f) continue; float d = MathF.Max(.1f, o.Length()); var out_ = o / d; var past = new Vector2(-out_.Y, out_.X); var f = foe.Pos - at; if (Vector2.Dot(past, f) < 0) past = -past; return Vector2.Normalize(past + out_ * Math.Clamp((r + 1.6f - d) * .5f, -.6f, .6f)); }
        return me.Pos.LengthSquared() < 1 ? way : Vector2.Normalize(way * .4f - Vector2.Normalize(me.Pos));
    }
    void Do(string keys) { plan = keys[1..]; press = .05f; if (keys[0] is 'S' or 'T') { me.WantGuard = true; me.Press(keys[0] == 'S' ? "L" : "H"); me.WantGuard = false; } else me.Press(keys[..1]); }
    /// <summary>The largest big move that is paid for and makes sense from here.</summary>
    string? Best(float far, bool sure)
    {
        if (spent != me.Tried) { spent = me.Tried; float p = dice.NextSingle(); aim = p < .20f ? 0 : p < .62f ? 1 : 2; } bool now = me.Health < 14 || foe.Health < 8 || me.Meter > 292;
        for (int i = 2; i >= 0; i--) { var s = me.Supers[i]; if (i < aim && !now && foe.Health > s.Damage * .5f) continue; if (me.Can(i) && far >= s.Least && far <= s.Most && (sure || i < 2 || foe.Health < 55 || Chance(.35f))) return (i + 1).ToString(); } return null;
    }
    /// <summary>Seconds until something arrives where I stand; 99 for nothing.</summary>
    float Threat(out bool low, out bool wide)
    {
        low = wide = false; float far = me.Apart; if (foe.Now == Act.Attack && foe.Blow is { } a && foe.Clock < a.Lead && a.Way is not (Way.Shot or Way.Slip or Way.Fall)) { low = a.High < 1.5f; if (far - .5f < a.Reach + 1.4f) return a.Lead - foe.Clock; if (a.Way == Way.Rush) return MathF.Max(.05f, (far - 1.8f) / a.Speed); }
        if (foe.Now == Act.Attack && foe.Blow is { Way: Way.Rush } r) return MathF.Max(.02f, (far - 1.8f) / r.Speed);
        foreach (var (by, run) in me.Bout.Runs) { if (by != foe || run.Over) continue; foreach (var k in run.What.Strokes) if (!k.Caught && k.End > run.Clock) { float t = run.Hot && run.Clock < run.What.Commit ? run.What.Until(k.T) - run.What.Until(run.What.Commit) : run.What.Until(k.T) - run.What.Until(run.Clock); if (k.T < run.Clock) t = .1f; if (t > .7f) return 99; low = k.High < 1.5f; wide = k.Wide < 3; return t; } } return 99;
    }
}
