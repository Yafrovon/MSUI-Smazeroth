namespace Legends.Core;

public enum Doing { Free, Attack, Skill, Dodge, Block, Drink, Hurt, Dead }

/// <summary>
/// The rules of the hero without any picture. The game presses the buttons, asks every frame what is being done, and works out who stands in the way when `Struck` or `Cast` says that a blow lands.
/// </summary>
public sealed class Hero : Fighter
{
    public readonly Life Life; public string Class => Life.Class; public Calling Calling => Life.Calling; public Sheet Sheet { get; private set; } = null!; /// <summary>What lies at the ends of the strings, in the order of `Tricks`.</summary>
    public Skill[] Skills { get; private set; } = []; public readonly Style Style = new(); public Talents Talents { get; private set; } = null!;
    public float Hit => Sheet.Hit; public float Power, PowerMost = 100; public int Gold { get => Life.Gold; set => Life.Gold = value; } public float Dodges = Tune.Dodges; public int DodgesMost => Tune.Dodges + (int)Perk("dodges");
    public bool Shield { get; private set; } public bool Rage => Calling.Rage; public bool Caster => Calling.Caster; public Dictionary<string, Step> Strings { get; private set; } = Combos.Sword; public Base? Weapon => Life.Worn.GetValueOrDefault(Slot.Main)?.Base;
    public Doing Now { get; private set; } public float Clock { get; private set; } public Step? Step { get; private set; } public Skill? Using { get; private set; } public string Chain { get; private set; } = ""; public float Lead { get; private set; } public float Length { get; private set; } public float Calm { get; private set; } = 99;
    /// <summary>The body says every frame whether the hero is in the air. There the same buttons do other things.</summary>
    public bool Airborne;
    /// <summary>What a blow or skill does now that its moment has come. Called once each.</summary>
    public Action<Step>? Struck; public Action<Skill>? Cast; public Action<string>? Refused; public Action<string, float>? Drank; public Action? Broken;
    readonly Dictionary<string, float> wait = []; float chainLeft, blockedFor, lowPause, sip, dodged = 99, mend; bool landed; string? next; float nextLeft; bool wantBlock; readonly Random dice; string pouring = ""; int bottle; float paid;
    public Hero(Life life, int seed = 1) { Life = life; Name = life.Name; dice = new(seed); Fit(); Health = Most; Power = Rage ? 0 : PowerMost; }
    public float Perk(string key) => Talents.Get(key);

    // ───────────── what the hero is made of ─────────────
    /// <summary>Works everything out again: after a level, new gear, a talent or another skill at the end of a string.</summary>
    public void Fit()
    {
        Talents = Core.Talents.Of(Class, Life.Talents); float share = Sheet is null ? 1 : Share, had = PowerMost <= 0 ? 1 : Power / PowerMost; Sheet = Life.Sheet(Perk); Most = Sheet.Most; Health = Math.Max(Dead && share <= 0 ? 0 : 1, Most * share); PowerMost = Sheet.Pool; Power = Rage ? Math.Min(Power, PowerMost) : PowerMost * had;
        Shield = Life.Worn.TryGetValue(Slot.Off, out var off) && off.Base.Shield; Strings = Combos.For(Caster, Weapon); Skills = [.. Tricks.Select(Ending)];
    }

    // ───────────── skills at the end of strings ─────────────
    public Trick[] Tricks => Core.Tricks.Of(Class); /// <summary>How much health the enemy has left at whom the hero looks. The body says it.</summary>
    public float Prey = 1; /// <summary>A charge is still on its way. What is pressed meanwhile waits until it has arrived.</summary>
    public bool Rushing; /// <summary>How often a string ended in its skill, and how often only in a plain blow. For tests.</summary>
    public int Lit, Dim;
    public Trick? TrickOf(string path) => Tricks.FirstOrDefault(w => w.Path == path);
    /// <summary>What the player has chosen for a string. Without a shield it is the next one that needs none.</summary>
    public string Pick(Trick w) { string want = Life.Ends.TryGetValue(w.Path, out var mine) && w.Ends.Contains(mine) ? mine : w.Ends[0]; return Core.Skills.Find(Class, want)!.Shield && !Shield ? w.Ends.FirstOrDefault(e => !Core.Skills.Find(Class, e)!.Shield) ?? want : want; }
    Step Plain(Trick w) => Strings.GetValueOrDefault(w.Plain) ?? Strings["HH"];
    /// <summary>The chosen skill as it is at the end of this string: cheaper and sooner ready than by itself, because the string has earned it, and as heavy as the weapon that carries it.</summary>
    public Action<Skill, float>? Lacks; /// <summary>A string has ended without its skill: which one, and how long it still takes. Nought seconds means that it could not be paid for.</summary>
    public Skill Ending(Trick w) => Ending(w, Pick(w)); public Skill Ending(Trick w, string skill)
    {
        var s = Tuned(Core.Skills.Find(Class, skill)!); if (w.Own) return s; var p = Plain(w); bool slam = Caster ? w.Path is "MH" or "LLH" : s.Smash; float again = s.Cooldown * (w.Deep ? Tune.EndWait : 1); if (w.Deep && again < Tune.EndFree) again = 0; float plain = p.Power / Math.Max(1, s.Count);
        return s with { End = true, Cost = MathF.Round(s.Cost * (w.Deep ? Tune.EndCost : 1)), Cooldown = again, Power = s.Power <= 0 ? 0 : Math.Max(plain * (s.Single || s.Form is Form.Strike or Form.Bolt ? 1.15f : .6f), Math.Max(s.Power, s.Power * .5f + plain * .75f) * (Rage ? Tune.EndRage : Tune.EndMana)) * w.More, Radius = s.Form == Form.Sweep ? s.Radius : s.Radius * w.Wide, Lead = w.Lead > 0 ? w.Lead : slam ? s.Name == "Slam" ? .42f : .31f : (s.Lead + p.Lead) / 2, Rest = w.Rest > 0 ? w.Rest : slam ? .38f : (s.Rest + p.Rest) / 2, Raised = slam, Smash = s.Smash || slam, Clip = Caster || s.Form is Form.Sweep or Form.Around || s.Name == "Avenger's Shield" ? s.Clip : p.Clip, Count = s.Count + (s.Name is "Arcane Missiles" or "Mind Flay" ? (int)Perk("extra bolts") : 0) };
    }
    public bool Can(Skill s) => wait.GetValueOrDefault(s.Name) <= 0 && Power >= s.Cost && (!s.Shield || Shield) && (s.Below >= 1 || Prey <= s.Below);
    /// <summary>The same blow without the skill in it, in the same shape as far as a weapon can do it alone.</summary>
    Step Bare(Trick w, Skill s) { var p = Plain(w); return Caster ? p with { Bare = true, Name = w.Name, Raised = Ending(w, s.Name).Raised, Lead = w.Lead > 0 ? w.Lead : p.Lead, Rest = w.Rest > 0 ? w.Rest : p.Rest } : s.Form == Form.Around ? p with { Bare = true, Name = w.Name, Round = true, Arc = 360, Range = Math.Max(3.6f, s.Radius * .75f), Clip = s.Clip, Lift = 0 } : p with { Bare = true, Name = w.Name, Lift = s.Lift > 0 ? p.Lift : 0, Round = false, Arc = Math.Min(160, Math.Max(p.Arc, s.Radius)) }; }
    bool End(Trick w, string path)
    {
        var s = Ending(w); if (w.Path == "MH" && path.Count(c => c == 'L') is var n and > 0) s = s with { Power = s.Power * (1 + .15f * n), Radius = s.Form == Form.Sweep ? s.Radius : s.Radius * (1 + .05f * n) }; Chain = path; float q = Speed;
        if (!Can(s)) { Dim++; Lacks?.Invoke(s, wait.GetValueOrDefault(s.Name)); Step = Bare(w, s); Using = null; Start(Doing.Attack, Step.Lead / q, (Step.Lead + Step.Rest) / q); return true; }
        Lit++; Spend(s); if (s.Name == "Overpower" && JustDodged) q *= 1.4f; Start(Doing.Skill, s.Lead / q, (s.Lead + s.Rest) / q); return true;
    }
    void Spend(Skill s) { Power -= s.Cost; paid = s.Cost; wait[s.Name] = longest[s.Name] = s.Cooldown; Using = s; Step = null; }
    bool Linked => chainLeft > 0 || Now is Doing.Attack or Doing.Skill;
    /// <summary>The class's own move and its last resort. The string before them goes on after them.</summary>
    bool Own(string key) { var w = TrickOf(key)!; string was = Linked ? Chain : ""; if (!Use(Ending(w))) return false; Chain = key == "M" && !was.EndsWith('M') ? was + "M" : was; return true; }
    /// <summary>A skill as the talents have made it. The keys are the skill's name, a colon and what changes.</summary>
    public Skill Tuned(Skill s)
    {
        float P(string what) => Perk($"{s.Name}:{what}"); float school = Perk($"{s.School}:damage"); return s with { Cost = MathF.Round(s.Cost * Math.Max(.2f, 1 - P("cost") - Perk("all costs"))), Cooldown = Math.Max(s.Cooldown > 0 ? .3f : 0, s.Cooldown * (1 - P("cooldown"))), Power = s.Power * (1 + P("damage") + school), Burn = (s.Burn + P("burn")) * (1 + P("damage") + school), Radius = s.Radius * (1 + P("radius")), Range = s.Range * (1 + P("range")), Stun = s.Stun + P("stun"), Lift = s.Lift + P("lift"), Heals = s.Heals + P("heals"), Drain = s.Drain + P("drain"), Lasts = s.Lasts * (1 + P("lasts")), Count = s.Count + (int)P("count"), Amount = s.Amount * (1 + P("amount")), Pull = s.Pull + P("pull"), Gain = s.Gain + P("gain"), Slow = Math.Min(.9f, s.Slow + P("slow")), SlowTime = Math.Max(s.SlowTime, P("slow") > 0 ? 4 : 0), Echo = P("echo"), Below = s.Below >= 1 ? 1 : s.Below + P("below") };
    }
    public float Speed => Sheet.Speed * (1 + Sum("haste")); public float Longest(string skill) => longest.GetValueOrDefault(skill, 1); readonly Dictionary<string, float> longest = []; public float Waiting(string skill) => wait.GetValueOrDefault(skill); public void Ready(string skill) => wait.Remove(skill); public bool Safe => Now == Doing.Dodge && Clock < Tune.DodgeSafe + Perk("dodge safe") || Has("immune"); public bool Blocking => Now == Doing.Block; public bool Parrying => Blocking && blockedFor < Sheet.ParryWindow; public bool Busy => Now is not (Doing.Free or Doing.Block); public float Sip => Math.Max(0, sip); public bool JustDodged => dodged < 1.2f;
    public bool Finishes(Skill s, Fighter? on) => s.Below >= 1 || on is not null && on.Share <= s.Below;

    // ───────────── buttons ─────────────
    /// <summary>While it is set all keys go there: the hero sits on something that flies.</summary>
    public Action<string>? Aside;
    /// <summary>Whatever has begun is finished, and what is pressed meanwhile comes right after it. Only a dodge or a new block breaks it off. When nothing is going on, a press waits a moment. `L`, `H`, `D` for dodge, `F` and `G` for a potion of health or mana. `S` and `T` for light and heavy with the guard up, `M` for the own move, `U` for the last resort. `*` and a name casts a skill by itself, for tests.</summary>
    public void Press(string button) { if (Aside is { } other) { other(button); return; } if (wantBlock) button = button switch { "L" => "S", "H" => "T", _ => button }; next = button; nextLeft = Tune.Buffer; Try(); }
    public void Hold(bool block) { if (block && !wantBlock && Now is Doing.Attack or Doing.Skill or Doing.Drink && block && !wantBlock) 
        {
            // The guard belongs to some strings, so the string goes on behind it, together with what was already pressed.
            if (next is "L" or "H" && (Strings.ContainsKey(Chain + next) || TrickOf(Chain + next) is not null)) Chain += next; Break(); next = null; Free(); chainLeft = Tune.ChainWait;
        }
        wantBlock = block; if (!block && Now == Doing.Block) Free(); }
    /// <summary>Breaks off what is being done. Before its moment has come nothing has happened yet, so nothing is paid for it.</summary>
    void Break()
    {
        if (Now is not (Doing.Attack or Doing.Skill or Doing.Drink)) return; if (!landed) { if (Now == Doing.Skill) { Power = Math.Min(PowerMost, Power + paid); wait.Remove(Using!.Name); } else if (Now == Doing.Drink) { Life.Add(bottle); sip = 0; } } Broken?.Invoke();
    }
    void Try()
    {
        if (next is null || Dead) return; bool done = next switch { "D" => Dodge(), "F" => Drink("health"), "G" => Drink("mana"), "L" or "H" or "S" or "T" => Attack(next[0]), "M" or "U" => Own(next), _ => Use(Tuned(Core.Skills.Find(Class, next[1..])!)) }; if (done) next = null;
    }
    bool Open => !Rushing && (Now is Doing.Free or Doing.Block || Now is (Doing.Attack or Doing.Skill) && landed && Clock >= Length); bool Held => Has("stun");
    /// <summary>A dodge breaks off everything but being thrown about.</summary>
    bool Dodge()
    {
        if (Now is Doing.Dodge or Doing.Dead || Has("stun") || Has("root") || Now == Doing.Hurt && Clock < .12f) return false; if (Dodges < 1) { Refused?.Invoke("dodge"); next = null; return false; } Dodges -= 1; Break(); Chain = ""; Start(Doing.Dodge, 0, Tune.DodgeTime + Tune.DodgeRest); return true;
    }
    bool Drink(string kind)
    {
        if (!Open || Held) return false; if (sip > 0) { if (sip < Tune.Buffer) return false; Refused?.Invoke("sip"); next = null; return false; } int id = Life.Potion(kind); bool full = kind == "health" ? Health >= Most : Rage || Power >= PowerMost; if (id == 0 || full) { Refused?.Invoke(id == 0 ? "no " + kind : "full"); next = null; return false; }
        Life.Take(id); bottle = id; pouring = kind; sip = Tune.PotionTime + Tune.PotionWait; Start(Doing.Drink, Tune.PotionTime * .6f, Tune.PotionTime); return true;
    }
    bool Attack(char key)
    {
        if (!Open || Held) return false; string was = Linked ? Chain : "", air = Airborne ? "a" : ""; if (was.StartsWith('a') != Airborne) was = "";
        bool moved = was.EndsWith('M'); string full = was + key; was = was.Replace("M", ""); var w = moved && key == 'H' ? TrickOf("MH") : Airborne ? null : TrickOf(was + key) ?? (key is 'S' or 'T' ? TrickOf(key.ToString()) : null);
        // The guard never makes a button dead: what is not ready there is an ordinary blow.
        if (key is 'S' or 'T' && (w is null || !w.Deep && !Can(Ending(w)))) return Attack(key == 'S' ? 'L' : 'H'); if (w is { Own: true }) return Use(Ending(w)); if (w is not null) return End(w, w.Path == "MH" ? full : w.Deep ? was + key : "");
        string path = was == "" ? air + key : was + key; if (!Strings.ContainsKey(path)) path = air + key; if (!Strings.ContainsKey(path)) return false;
        // Haste shortens everything, but the moment before the blow never disappears.
        Chain = path; Step = Strings[path]; Using = null; float q = Speed; Start(Doing.Attack, Step.Lead / q, (Step.Lead + Step.Rest) / q); return true;
    }
    bool Use(Skill s)
    {
        bool out_ = s.Form == Form.Blink; if (!(Open || out_ && !Dead && Now != Doing.Dodge) || Held && !out_) return false; bool ends = s.Mark == "shadowform" && Has("shadowform"); float cost = ends ? 0 : s.Cost, left = wait.GetValueOrDefault(s.Name);
        string? no = left > 0 ? "cooldown" : Power < cost ? "power" : s.Shield && !Shield ? "shield" : null; if (no is not null) { if (no == "cooldown" && left < Tune.Buffer) return false; Refused?.Invoke(no); next = null; return false; }
        if (out_) Clear("stun"); if (Now is Doing.Attack or Doing.Skill && !landed) Break(); Spend(s with { Cost = cost }); Using = s; float q = Speed * (s.Name == "Overpower" && JustDodged ? 1.4f : 1); Start(Doing.Skill, s.Lead / q, (s.Lead + s.Rest) / q); return true;
    }
    void Start(Doing what, float lead, float length) { if (Now == Doing.Dodge) dodged = 0; Now = what; Clock = 0; Lead = lead; Length = length; landed = false; }
    void Free() { if (Now == Doing.Attack) chainLeft = Tune.ChainWait; if (Now == Doing.Skill) chainLeft = Tune.ChainWait + (Chain.EndsWith('M') ? .5f : 0); if (Now == Doing.Dodge) dodged = 0; Now = Doing.Free; Clock = 0; Step = null; Using = null; blockedFor = 0; }

    public override void Tick(float dt)
    {
        base.Tick(dt); if (Dead) { if (Now != Doing.Dead) { Start(Doing.Dead, 0, 99); Style.Clear(); } Clock += dt; return; }
        Clock += dt; Calm += dt; chainLeft -= dt; lowPause -= dt; sip -= dt; dodged += dt; Style.Tick(dt); foreach (var k in wait.Keys.ToArray()) if ((wait[k] -= dt) <= 0) wait.Remove(k); if (Now != Doing.Dodge) Dodges = Math.Min(DodgesMost, Dodges + dt / Sheet.DodgeRefill);
        if (Rage) { if (Calm > Tune.RageCalm) Power = Math.Max(0, Power - Tune.RageDecay * dt * 4); } else Power = Math.Min(PowerMost, Power + Sheet.Regen * (Calm > Tune.RageCalm ? 6 : 1) * dt); if (Calm > Tune.RageCalm + 2) Health = Math.Min(Most, Health + (Most * .012f + Sheet.Spi * .12f) * dt); if (Perk("regen") is var r and > 0) { mend += dt; if (mend > 1) { mend = 0; Heal(Most * r); } }
        if (!landed && Now is Doing.Attack or Doing.Skill or Doing.Drink && !landed && Clock >= Lead)
        {
            landed = true; if (Now == Doing.Attack) Struck?.Invoke(Step!); else if (Now == Doing.Skill) Land(Using!);
            else { var u = Goods.All[bottle].use![pouring]; float n = (u[0] + (u[1] - u[0]) * dice.NextSingle()) * (1 + Perk("potions")); if (pouring == "health") Health = Math.Min(Most, Health + n); else { n *= .22f; Power = Math.Min(PowerMost, Power + n); } if (Perk("potion shield") is var ps and > 0) Put("Potion shield", "shield", Most * ps, 6); Drank?.Invoke(pouring, n); }
        }
        if (Now == Doing.Block) { blockedFor += dt; if (!wantBlock || Has("stun")) Free(); }
        else if (Now != Doing.Free && Clock >= Length) { if (next is null || Now is Doing.Dodge or Doing.Hurt or Doing.Drink) Free(); }
        if (next is not null) { Try(); if (!Rushing && Now is Doing.Free or Doing.Block or Doing.Hurt) nextLeft -= dt; if (nextLeft <= 0) { next = null; if (Now is not Doing.Free && Clock >= Length && Now is not Doing.Block) Free(); } }
        if (Now == Doing.Free && wantBlock && !Has("stun")) { Start(Doing.Block, 0, 0); blockedFor = 0; }
        if (chainLeft <= 0 && Now is Doing.Free) Chain = "";
    }
    void Land(Skill s)
    {
        Power = Math.Min(PowerMost, Power + s.Gain); if (s.Heals > 0) Heal(Most * s.Heals);
        if (s.Mark is { } m && s.Form == Form.Self) { bool off = m == "shadowform" && Has(m); if (m is "command" or "light") { Clear("command"); Clear("light"); } Marks.RemoveAll(x => x.Name == s.Name); if (!off) Put(s.Name, m, m == "shield" ? Most * s.Amount + Sheet.Magic * .6f : m == "mend" ? Most * s.Amount : s.Amount, s.Lasts); }
        if (s is { End: true, Brings: { } seal } && Core.Skills.Find(Class, seal) is { } b) { b = Tuned(b); if (b.Mark is "command" or "light") { Clear("command"); Clear("light"); } Marks.RemoveAll(x => x.Name == b.Name); Put(b.Name, b.Mark!, b.Amount, b.Lasts); }
        Cast?.Invoke(s);
    }

    // ───────────── giving and taking ─────────────
    public void Heal(float n) { if (!Dead) Health = Math.Min(Most, Health + n * (1 + Perk("healing"))); }
    /// <summary>Damage by where it came from. For tests.</summary>
    public readonly Dictionary<string, float> Dealt = [];
    /// <summary>One blow of the hero. `power` counts in ordinary hits.</summary>
    public Blow Deal(float power, School school = School.Steel, Skill? s = null, bool behind = false, bool heavy = false, float push = 0, Step? step = null)
    {
        bool crit = Has("reckless") || dice.NextSingle() < Sheet.Crit + (s is not null ? Perk($"{s.Name}:crit") : 0); float d = Hit * power * Strength * (.92f + .16f * dice.NextSingle()) * (crit ? Sheet.CritPower : 1) * (behind ? Tune.Behind + Perk("behind") : 1) * (school == School.Shadow ? 1 + Sum("shadowform") : 1) * (1 + Sum("wrath")) * (1 + Style.Rank * Perk("style damage")) * (step is not null ? 1 + Perk(step.Heavy ? "heavy damage" : "light damage") + (step.Slam ? Perk("drop damage") : 0) : s?.End == true ? 1 + Perk("heavy damage") : 1);
        string by = s?.Name ?? step?.Name ?? "bolts"; Dealt[by] = Dealt.GetValueOrDefault(by) + d; return new(d, school, heavy || s?.Heavy == true, false, (s?.Stun ?? 0) + (s is { End: true, Stun: > 0 } ? Perk("combo stun") : 0) + (step is { Stun: > 0 } ? step.Stun + Perk("combo stun") : 0), Math.Max(push, s?.Push ?? 0), s?.Slow ?? 0, s?.SlowTime ?? 0, crit, s?.Quake == true, Math.Max(s?.Lift ?? 0, step is { Lift: > 0 } ? step.Lift + Perk("lift") : 0), Sheet.Stagger, s?.Fear == true);
    }
    /// <summary>What a blow brings besides its own damage: the second strike of a seal, windfury.</summary>
    public IEnumerable<(string Name, Blow Blow)> Extras(float power, bool melee)
    {
        if (!melee) yield break; if (Sum("command") is var c and > 0) yield return ("Seal of Command", Deal(power * c * (1 + Perk("Seal of Command:damage")), School.Holy)); if (Has("windfury") && dice.NextSingle() < Sum("windfury") + Perk("Windfury Weapon:chance")) for (int i = 0; i < 2; i++) yield return ("Windfury Weapon", Deal(power * .6f, School.Nature));
    }
    /// <summary>An ordinary blow or bolt has landed: rage for the warrior, mana for the others. Once per enemy. `near`: somebody who casts has struck from close by, which is worth more.</summary>
    public void Landed(float power, bool near = false) { Calm = 0; Power = Math.Min(PowerMost, Power + (Rage ? (7 + 4 * power) * (1 + Perk("rage gain")) : Sheet.ManaPerHit * (near ? Tune.NearMana : 1) * (Has("endure") ? 3 : 1) * (1 + Perk("mana gain"))) * Style.Gain); Heal(Sheet.LifePerHit + (Has("light") ? Most * Sum("light") : 0)); }
    /// <summary>The weapon is over the head and will come down. Nothing breaks that off, and it hurts less, because the hero stands still for it.</summary>
    public bool Lifted => Now == Doing.Skill && Using!.Raised || Now == Doing.Attack && Step!.Raised;
    /// <summary>Calm ends when something is done, also without hitting.</summary>
    public void Stir() => Calm = 0;
    /// <summary>What the damage that was really done gives back.</summary>
    public void Did(float damage, School school, Skill? s) { float share = (s?.Drain ?? 0) + Perk("drain") + (Class == "Priest" && school == School.Shadow ? .07f + Perk("shadow drain") : 0); if (share > 0) Heal(damage * share); }
    /// <summary>Somebody strikes the hero. `angle` is how far from straight ahead the blow comes, in degrees. `bolt`: it flew here.</summary>
    public Outcome Take(Blow b, float angle, bool bolt = false)
    {
        if (Dead) return Outcome.Dead; if (Safe) { if (Now == Doing.Dodge) { if (Perk("dodge power") is var g and > 0) Power = Math.Min(PowerMost, Power + g); Style.Good(38); } return Outcome.Dodged; } Calm = 0; bool front = Math.Abs(angle) <= Tune.BlockAngle; if (bolt && Has("mirror")) { Style.Good(45); return Outcome.Reflected; }
        float hurt = b.Damage * (1 - (b.School == School.Steel ? Sheet.Mitigation : Sheet.Mitigation * .5f)) * (Has("shadowform") ? .84f : 1) * (Has("reckless") ? 1.2f : 1) * (1 - Math.Min(.5f, Perk("less damage"))) * (1 - Sum("endure")) * (Lifted ? Tune.LiftedTakes : 1);
        if (Blocking && front && !b.Unblockable)
        {
            if (Parrying) { if (Rage) Power = Math.Min(PowerMost, Power + 20 + Perk("parry power")); else Power = Math.Min(PowerMost, Power + PowerMost * .08f + Perk("parry power")); Dodges = Math.Min(DodgesMost, Dodges + 1); if (Perk("parry heal") is var ph and > 0) Heal(Most * ph); Style.Good(70); return Outcome.Parried; }
            float share = Has("holy shield") ? 1 : Sheet.BlockShare * (b.Heavy && !Shield ? .5f : 1); Lose(hurt * (1 - share)); if (Rage) Power = Math.Min(PowerMost, Power + 6); if (b.Heavy && !Shield) { Start(Doing.Hurt, 0, .35f); } if (Dead) return Outcome.Dead; return Outcome.Blocked;
        }
        if (Sum("mana shield") is var ms and > 0) { float take = Math.Min(hurt * ms, Power * 6); Power -= take / 6; hurt -= take; }
        if (hurt >= Health && Perk("last chance") > 0 && !wait.ContainsKey("last chance")) { wait["last chance"] = 90; Health = 1 + Most * .3f; Put("Last chance", "immune", 1, 1.5f); return Outcome.Hit; }
        float lost = Lose(hurt); if (Rage) Power = Math.Min(PowerMost, Power + 8); Style.Hurt(b.Heavy); if (Dead) return Outcome.Dead; if (b.SlowTime > 0) Put("slowed", "slow", b.Slow, b.SlowTime);
        // Small blows never break off what the hero does; heavy ones and stuns do, but not twice in a row.
        if (lost > 0 && lowPause <= 0 && (b.Stun > 0 || b.Heavy) && !Lifted && !(Perk("steady") > 0 && (Now is Doing.Attack && Step!.Heavy || Now is Doing.Skill && Using!.End))) { lowPause = 1.6f + b.Stun; if (b.Stun > 0) Put("stunned", "stun", 1, b.Stun); Break(); Chain = ""; Start(Doing.Hurt, 0, Math.Max(.3f, b.Stun)); }
        return Outcome.Hit;
    }
    /// <summary>What dying costs. The money is gone; everything else stays.</summary>
    public int Toll() { int lost = Math.Min(Gold, Math.Max(Tune.LeastToll, (int)(Gold * Tune.DeathToll))); Gold -= lost; return lost; }
    public void Rise() { Marks.Clear(); Health = Most; Dodges = DodgesMost; Power = Rage ? 0 : PowerMost; wait.Clear(); sip = 0; Now = Doing.Free; Clock = 0; Chain = ""; next = null; Calm = 99; Style.Clear(); }
}
