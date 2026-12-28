namespace Legends.Core;

/// <summary>One place on a board. `Gives` says what it changes, `Needs` what has to be laid into it besides points.</summary>
public sealed record Talent(string Id, string Name, int Path, int Column, int Row, int Points, (string Key, float Value)[] Gives, string Text, (string What, int Count)[] Needs) { public bool Big => Points > 1; }
/// <summary>
/// The talent boards. Every class has three paths; a path is a line that splits and meets again. A node opens when one of the nodes before it is taken, costs points and swallows things: cloth, motes, old gear. So nothing that drops is ever useless.
/// Names and effects are this game's own.
/// </summary>
public sealed class Talents
{
    readonly Dictionary<string, float> sum = []; Talents() { } public float Get(string key) => sum.GetValueOrDefault(key);
    public static Talents Of(string hero, IReadOnlyDictionary<string, int> taken) { var t = new Talents(); foreach (var n in Board(hero)) if (taken.ContainsKey(n.Id)) foreach (var (k, v) in n.Gives) t.sum[k] = t.sum.GetValueOrDefault(k) + v; return t; }
    public static readonly int[] Cloth = [21877, 14047], Motes = [22572, 22573, 22574, 22575, 22576, 22577, 22578]; static readonly Dictionary<string, Talent[]> boards = []; static readonly (int C, int R, int P)[] place = [(0, 1, 1), (1, 0, 1), (1, 2, 1), (2, 1, 1), (3, 0, 1), (3, 2, 1), (4, 1, 2), (5, 0, 2), (5, 2, 2)];
    static readonly (string, int)[][] price = [[], [("cloth", 3)], [("cloth", 5), ("mote", 1)], [("green", 2)], [("mote", 3), ("green", 2)], [("mote", 4), ("blue", 1)]];
    public static string[] Paths(string hero) => paths[hero]; public static Talent[] Board(string hero) { lock (boards) return boards.TryGetValue(hero, out var b) ? b : boards[hero] = Build(hero); }
    static Talent[] Build(string hero)
    {
        var all = new List<Talent>(); int path = -1, i = 0; foreach (var raw in text[hero].Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)) { if (raw.StartsWith('#')) { path++; i = 0; continue; } var p = raw.Split('|'); var (c, r, cost) = place[i]; var gives = p[1].Split(';').Select(g => { int at = g.LastIndexOf('='); return (g[..at].Trim(), float.Parse(g[(at + 1)..], System.Globalization.CultureInfo.InvariantCulture)); }).ToArray(); all.Add(new($"{hero[..2]}{path}{i}", p[0].Trim(), path, c, r, cost, gives, p[2].Trim(), price[c])); i++; } return [.. all];
    }
    public static bool Reachable(Talent n, string hero, IReadOnlyDictionary<string, int> taken) => n.Column == 0 || Board(hero).Any(o => o.Path == n.Path && o.Column == n.Column - 1 && taken.ContainsKey(o.Id));
    /// <summary>How many of a thing the hero could lay in. Of gear only what is not worn, and not what is better than what is worn.</summary>
    public static int Have(Life l, string what) => what switch { "cloth" => Cloth.Sum(l.Things.GetValueOrDefault), "mote" => Motes.Sum(l.Things.GetValueOrDefault), "green" => l.Gear.Count(g => Old(l, g, 2)), "blue" => l.Gear.Count(g => Old(l, g, 3)), _ => 0 };
    static bool Old(Life l, Item g, int q) => g.Base.Gear && (q == 2 ? g.Base.quality == 2 : g.Base.quality >= 3) && l.Better(g) <= 0;
    public static string? Take(Life l, Talent n)
    {
        if (l.Talents.ContainsKey(n.Id)) return "You already have this."; if (!Reachable(n, l.Class, l.Talents)) return "Take one of the places before it first."; if (l.Points < n.Points) return n.Points == 1 ? "You have no point left." : $"Needs {n.Points} points."; foreach (var (w, c) in n.Needs) if (Have(l, w) < c) return $"Needs {c} {Word(w, c)}.";
        foreach (var (w, c) in n.Needs) { int left = c; if (w is "green" or "blue") foreach (var g in l.Gear.Where(g => Old(l, g, w == "green" ? 2 : 3)).OrderBy(g => g.Price).Take(c).ToArray()) l.Gear.Remove(g); else foreach (int id in w == "cloth" ? Cloth.Reverse() : Motes) { int t = Math.Min(left, l.Things.GetValueOrDefault(id)); if (t > 0) { l.Take(id, t); left -= t; } } }
        l.Points -= n.Points; l.Talents[n.Id] = 1; return null;
    }
    public static string Word(string w, int n) => w switch { "cloth" => "cloth", "mote" => n == 1 ? "mote" : "motes", "green" => n == 1 ? "old green piece" : "old green pieces", _ => n == 1 ? "old blue piece" : "old blue pieces" };
    /// <summary>Gives all points back for gold. What was laid in is gone.</summary>
    public static int Price(Life l) => l.Talents.Count * 1500; public static string? Forget(Life l) { int c = Price(l); if (l.Talents.Count == 0) return "There is nothing to forget."; if (l.Gold < c) return "You cannot afford that."; l.Gold -= c; l.Points += Board(l.Class).Where(n => l.Talents.ContainsKey(n.Id)).Sum(n => n.Points); l.Talents.Clear(); return null; }

    static readonly Dictionary<string, string[]> paths = new() { ["Warrior"] = ["Blade", "Blood", "Wall"], ["Paladin"] = ["Hammer", "Dawn", "Oath"], ["Mage"] = ["Ember", "Rime", "Weave"], ["Shaman"] = ["Storm", "Stone and flame", "Tide"], ["Priest"] = ["Dusk", "Lantern", "Quiet mind"] };
    static readonly Dictionary<string, string> text = new()
    {
        ["Warrior"] = """
            # Blade
            Heavier hand | heavy damage=.10;Heroic Strike:damage=.10 | Everything heavy hits a tenth harder, Heroic Strike a fifth.
            Skyward | lift=.25;air damage=.15 | Enemies thrown up hang longer, and blows in the air hit harder.
            Second wind-up | Mortal Strike:cost=.3;Slam:stun=.5 | Mortal Strike costs less rage. Slam stuns longer.
            Shockwave | wave=.6 | The closing blow of every string sends a wave along the ground.
            Falling anvil | drop damage=.6;combo stun=.4 | The drop from a jump hits far harder, and stuns from strings last longer.
            Headsman | Execute:below=.10;Execute:reset=1 | Execute works below 35 percent. A kill with it makes it ready at once.
            Cleaving wind | Whirlwind:pull=4;Whirlwind:radius=.25;Cleave:damage=.25 | Whirlwind reaches further and draws enemies in. Cleave hits a quarter harder.
            Echoing steel | Mortal Strike:echo=.5 | Mortal Strike falls a second time, half as hard.
            Skybreaker | Overpower:radius=.4;Overpower:echo=.4;air damage=.25 | Overpower throws up everybody before you and strikes once more in the air.
            # Blood
            Quick wrists | speed=.05 | Everything you do is 5 percent faster.
            Red harvest | life per hit=1 | Every blow gives twice as much life back.
            Boiling | rage gain=.2 | A fifth more rage.
            Reaper's stride | Charge:reset=1 | A kill makes Charge ready at once.
            Deep drink | Bloodthirst:drain=.25;Bloodthirst:damage=.2 | Bloodthirst hits harder and heals far more.
            Frenzy | kill speed=.12 | Every kill makes you 12 percent faster for 5 seconds.
            Unbroken string | steady=1;light damage=.12 | Nothing breaks off your heavy attacks. Light ones hit harder.
            Berserk | Recklessness:lasts=.6;Recklessness:cooldown=.4 | Recklessness lasts longer and comes back sooner.
            Blood tide | drain=.03;crit=.05 | A little of all damage comes back as life. More critical blows.
            # Wall
            Broad shield | block=.06;armor=.08 | Your block lets less through, and armour counts for more.
            Mirror edge | parry window=.05;parry power=10 | Parrying is easier and gives more rage.
            Deep breath | stamina=.08 | A twelfth more stamina.
            Undertow | Thunder Clap:pull=5;Thunder Clap:radius=.2 | Thunder Clap reaches further and draws everybody to you.
            Answer | parry burst=1.2 | A parry strikes everybody before you.
            Aftershock | Thunder Clap:echo=.6;Thunder Clap:cost=.2 | The ground shakes a second time. Costs less.
            Bulwark | less damage=.08;health=.06 | You take less and stand longer.
            Wrecking ball | Shield Slam:lift=1;Shield Slam:damage=.4 | Shield Slam throws the enemy into the air.
            Last man | last chance=1;Last Stand:cooldown=.4 | Once in a while a deadly blow leaves you standing.
            """,
        ["Paladin"] = """
            # Hammer
            Weight of faith | heavy damage=.10 | Heavy attacks hit a tenth harder.
            Bright edge | Crusader Strike:damage=.25 | Crusader Strike hits a quarter harder.
            Rising sun | lift=.25;air damage=.15 | Enemies thrown up hang longer and take more.
            Shining path | wave=.6 | The closing blow of every string sends light along the ground.
            Twin seal | Seal of Command:damage=.5 | The second strike of your seal is half as strong again.
            Zeal | speed=.06;Crusader Strike:cost=.3 | Everything is faster, and Crusader Strike costs less.
            Verdict | Judgement:lift=1;Judgement:damage=.3;Holy Shock:damage=.2 | Judgement throws the enemy into the air. Holy Shock hits harder.
            Falling star | drop damage=.7;Hammer of Wrath:below=.10 | The drop from a jump hits far harder. Hammer of Wrath works earlier.
            Reckoning | Crusader Strike:echo=.5;crit=.05 | Crusader Strike falls twice.
            # Dawn
            Warm light | healing=.10 | All healing is a tenth stronger.
            Open hand | Flash of Light:cost=.25 | Flash of Light costs a quarter less.
            Steady flame | life per hit=.8 | Every blow gives more life back.
            Hallowed ground | Consecration:radius=.25;Consecration:damage=.25 | Consecration is wider and burns hotter.
            Morning | Seal of Light:amount=.5;mana gain=.2 | Seal of Light heals more. More mana with every blow.
            Bane of shadow | Exorcism:damage=.3;Exorcism:cooldown=.3 | Exorcism hits harder and comes sooner.
            Sunburst | Flash of Light:burst=1.4 | Flash of Light also burns everybody around you.
            Walking light | Consecration:follow=1;Consecration:lasts=.4 | Consecration goes where you go.
            Second dawn | last chance=1;health=.05 | Once in a while a deadly blow leaves you standing.
            # Oath
            Sworn shield | block=.06;armor=.08 | Your block lets less through, and armour counts for more.
            Patience | parry window=.05;parry power=15 | Parrying is easier and gives more mana.
            Stone heart | stamina=.08 | A twelfth more stamina.
            Riposte of light | parry burst=1.2 | A parry strikes everybody before you.
            Far throw | Avenger's Shield:count=2;Avenger's Shield:cooldown=.2 | Your shield jumps to two more.
            Long arm | Hammer of Justice:cooldown=.35;Hammer of Justice:stun=.8 | Hammer of Justice stuns longer and more often.
            Aegis | less damage=.08;Holy Shield:lasts=.5 | You take less. Holy Shield lasts longer.
            Thrown sun | Avenger's Shield:lift=.9;Avenger's Shield:damage=.3 | Whoever the shield hits flies.
            Vow | Divine Shield:cooldown=.4;parry heal=.04 | Divine Shield comes sooner, and every parry heals.
            """,
        ["Mage"] = """
            # Ember
            Tinder | Fire:damage=.08;Combustion:cooldown=.3 | Fire hits a twelfth harder. Combustion comes sooner.
            Hot hands | Fireball:cost=.2 | Fireball costs a fifth less.
            Slow burn | Fireball:burn=.14;Pyroblast:burn=.15 | What you set on fire burns hotter.
            Wildfire | spread=1 | When something burning dies, the fire jumps to its neighbours.
            Twin flame | Fireball:echo=.5 | A second, smaller ball follows every Fireball.
            Cinder step | Fire Blast:cooldown=.35;Fire Blast:crit=.25 | Fire Blast comes sooner and is often critical.
            Meteor | Flamestrike:lift=.9;Flamestrike:radius=.25 | Flamestrike throws everybody into the air.
            Sun in hand | Pyroblast:cooldown=.4;Pyroblast:cost=.3 | Pyroblast comes more often and costs less.
            Pyre | burst=.16 | Whoever dies bursts and burns those beside him.
            # Rime
            Cold blood | Frost:damage=.08 | Frost hits a twelfth harder.
            Sharp ice | Frostbolt:damage=.2 | Frostbolt hits a fifth harder.
            Thick ice | Ice Barrier:amount=.35 | Ice Barrier takes more.
            Shatter | versus frozen=.4 | Slowed and frozen enemies take four tenths more from critical blows and heavy attacks.
            Splinters | Frostbolt:count=2 | Frostbolt splits into three.
            Black ice | Frost Nova:cooldown=.35;Frost Nova:radius=.25 | Frost Nova is wider and comes sooner.
            Avalanche | Cone of Cold:stun=1.2;Cone of Cold:damage=.3 | Cone of Cold freezes whoever it hits for a moment.
            Winter's grasp | Frost Nova:pull=5;Frost Nova:damage=1 | Frost Nova first draws everybody to you.
            Glass heart | Ice Barrier:cooldown=.4;Ice Barrier:burst=1.6 | Ice Barrier comes sooner and bursts outward when it is raised.
            # Weave
            Clear thought | intellect=.06 | More intellect.
            Quick fingers | speed=.05;Icy Veins:cooldown=.3 | Everything is faster. Icy Veins comes sooner.
            Deep well | mana gain=.25 | A quarter more mana with every bolt.
            Extra thread | extra bolts=1 | Arcane Missiles and every volley have one bolt more.
            Slip | Blink:cooldown=.35;dodge refill=.15 | Blink and dodges come back sooner.
            Pressure | Arcane Explosion:damage=.35;Arcane Explosion:push=2 | Arcane Explosion hits harder, also when it comes out of your staff.
            Double step | Blink:burst=1.6 | Blink leaves a burst behind.
            Seeking bolts | bolt damage=.2;air damage=.2 | Bolts hit harder, in the air most of all.
            Overflow | style damage=.04 | Every rank of style makes all your spells 4 percent stronger.
            """,
        ["Shaman"] = """
            # Storm
            Static | light damage=.10 | Light attacks hit a tenth harder.
            Quick storm | speed=.05 | Everything is faster.
            High wind | lift=.25;air damage=.15 | Enemies thrown up hang longer and take more.
            Thunderhead | wave=.6 | The closing blow of every string sends lightning along the ground.
            Third strike | Stormstrike:count=1;Stormstrike:cost=.15 | Stormstrike strikes three times.
            Gale | Windfury Weapon:chance=.12 | Windfury comes far more often.
            Storm caller | Stormstrike:chain=.7 | Stormstrike sends lightning to two more enemies.
            Hammer of the sky | drop damage=.7;combo stun=.4 | The drop from a jump hits far harder.
            Eye of the storm | Heroism:cooldown=.4;crit=.05 | Heroism comes sooner. More critical blows.
            # Stone and flame
            Raw stone | Nature:damage=.07 | Nature hits harder.
            Kindle | Flame Shock:burn=.16 | Flame Shock burns hotter.
            Short breath | Earth Shock:cooldown=.3;Flame Shock:cooldown=.3;Frost Shock:cooldown=.3 | All shocks come back sooner.
            Forked | Chain Lightning:count=2 | Chain Lightning jumps to two more.
            Lava | spread=1;Fire:damage=.12 | When something burning dies, the fire jumps on.
            Upheaval | Earth Shock:lift=.5;Earth Shock:damage=.35 | Earth Shock hits harder and throws higher.
            Overload | Chain Lightning:echo=.45;Lightning Bolt:echo=.45 | Lightning strikes a second time.
            Deep frost | Frost Shock:stun=1.2;versus frozen=.3 | Frost Shock freezes for a moment. Slowed enemies take more.
            Conductor | Lightning Shield:amount=.8;Lightning Shield:lasts=1 | Lightning Shield strikes back much harder.
            # Tide
            Clean water | healing=.10 | All healing is a tenth stronger.
            Deep roots | stamina=.08 | A twelfth more stamina.
            Mana spring | mana gain=.25 | A quarter more mana with every blow.
            Tall totems | Searing Totem:lasts=.4;Magma Totem:lasts=.4;Earthbind Totem:lasts=.4 | Totems stand longer.
            Quick wave | Healing Wave:cooldown=.4;Healing Wave:cost=.2 | Healing Wave comes sooner and costs less.
            Twin totem | Searing Totem:count=1 | You set two Searing Totems.
            Quake totem | Earthbind Totem:stun=.7;Earthbind Totem:radius=.2 | Earthbind Totem shakes enemies for longer when it lands, and reaches further.
            Eruption | Magma Totem:lift=.9;Magma Totem:damage=.4;Fire Nova Totem:lift=.8 | Fire out of the ground throws enemies up, from Magma Totem and Fire Nova Totem.
            Ancestors | last chance=1;regen=.004 | Once in a while a deadly blow leaves you standing. You always heal a little.
            """,
        ["Priest"] = """
            # Dusk
            Long shadow | Shadow:damage=.08 | Shadow hits a twelfth harder.
            Lasting pain | Shadow Word: Pain:burn=.12 | Pain hurts more.
            Hunger | shadow drain=.03 | More of all shadow damage comes back as life.
            Contagion | spread=1 | When somebody in pain dies, the pain jumps to his neighbours.
            Four lashes | Mind Flay:count=2 | Mind Flay sends five bolts.
            Dark mirror | Mind Blast:cooldown=.35;Mind Blast:crit=.15 | Mind Blast comes sooner and is often critical.
            Black sun | Mind Blast:echo=.5;Mind Blast:lift=.4 | Mind Blast lifts higher and strikes again before the enemy is down.
            Full night | Shadowform:amount=.5;less damage=.05 | Shadowform is stronger.
            Mercy stroke | Shadow Word: Death:below=.10;Shadow Word: Death:reset=1 | Works below 35 percent. A kill with it makes it ready at once.
            # Lantern
            Soft light | healing=.10 | All healing is a tenth stronger.
            Bright shell | Power Word: Shield:amount=.35 | The shield takes more.
            White heat | Holy:damage=.10 | Holy spells hit harder.
            Wide nova | Holy Nova:radius=.3;Holy Nova:damage=.25 | Holy Nova is wider and hits harder.
            Shell of thorns | Power Word: Shield:burst=1.5 | The shield bursts outward when it is raised.
            Kind hours | Renew:amount=.4;Renew:cooldown=.3 | Renew heals more and comes sooner.
            Pillar | Holy Fire:lift=1;Holy Fire:damage=.3 | Holy Fire throws whoever it hits into the air.
            Rings of light | Holy Nova:echo=.6 | A second ring follows Holy Nova.
            Guardian | last chance=1;health=.06 | Once in a while a deadly blow leaves you standing.
            # Quiet mind
            Still water | spirit=.10 | A tenth more spirit.
            Light feet | dodge refill=.2 | Dodges come back sooner.
            Clear song | mana gain=.25 | A quarter more mana with every bolt.
            Extra verse | extra bolts=1 | Mind Flay and every volley have one bolt more.
            Slip away | Fade:cooldown=.35;after dodge=.2 | Fade comes sooner. After a dodge you hit harder.
            Panic | Psychic Scream:cooldown=.35;Psychic Scream:damage=2 | Psychic Scream comes sooner and hurts.
            Fourth step | dodges=1;dodge power=30 | One dodge more, and narrow ones give mana.
            Quick prayer | speed=.07;all costs=.08 | Everything is faster and costs less.
            Harmony | style damage=.04 | Every rank of style makes you 4 percent stronger.
            """,
    };
}
