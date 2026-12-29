namespace Legends.Core;

/// <summary>Sweep: before the hero. Around: everybody near. Bolt: flies. Strike: at once, at a distance. Chain: jumps from one to the next. Cone, Dash, Blink. Ground: where the enemy stands. Near: where the hero stands. Totem: stands and shoots. Self.</summary>
public enum Form { Sweep, Around, Bolt, Strike, Cone, Dash, Blink, Ground, Self, Chain, Near, Totem }

/// <summary>
/// A skill of the hero. Everything is instant: `Lead` is only the moment until the hand or the blade arrives, and the old cast time lives on in cost, cooldown and `Rest`, during which the hero can dodge but not strike.
/// `Power` counts in ordinary weapon hits. `Clip` is the movement, tried from left to right. `Burn` is damage per second over `Lasts`, `Heals` a share of all health, `Drain` a share of the damage that comes back as health.
/// </summary>
public sealed record Skill(string Name, Form Form, School School, float Cost, float Cooldown, float Power, float Range, float Radius, float Lead, float Rest, string[] Clip, string Text)
{
    public float Stun, Slow, SlowTime, Push, Gain, Below = 1, Lasts, Burn, Heals, Drain, Lift, Amount, Hunts, Pull, Echo; public bool Heavy, Shield, Quake, Fear; /// <summary>Single: only one enemy. Smash: it hits the ground. End: it ends a string. Raised: the weapon goes up and waits there first.</summary>
    public bool Single, Smash, End, Raised; public int Count = 1; public float Speed = 24; public string? Mark; /// <summary>A seal or blessing that this blow puts on the weapon at the end of a string.</summary>
    public string? Brings; /// <summary>Seconds until it comes down out of the sky. The enemy stands still that long already.</summary>
    public float Falls;
}

/// <summary>The skills of each class. Names are WoW's; what they do here is ours. They lie at the end of the strings, see `Tricks`.</summary>
public static class Skills
{
    static readonly string[] Swing2 = ["Special2H", "Attack2H", "Attack1H"], Swing1 = ["Special1H", "Attack1H"], Bash = ["ShieldBash", "Attack1H"], Shout = ["BattleRoar", "EmoteShout"], Throw = ["SpellCastDirected", "SpellCast"], Raise = ["SpellCastOmni", "SpellCastArea", "SpellCast"], Stomp = ["DragonStomp", "Special1H"], Toss = ["AttackThrown", "ShieldBash", "Attack1H"];
    public static readonly Skill[] Warrior =
    [
        new("Charge", Form.Dash, School.Steel, 0, 9, .8f, 22, 2.4f, .06f, .18f, Bash, "Rush at an enemy and stun it. Gives 25 rage.") { Stun = 1.1f, Gain = 25, Push = 1.5f, Heavy = true },
        new("Mortal Strike", Form.Sweep, School.Steel, 28, 4.5f, 3.1f, 3.6f, 70, .17f, .34f, Swing2, "One hard blow. It cuts off healing.") { Heavy = true, Push = 1.2f, Single = true },
        new("Whirlwind", Form.Around, School.Steel, 26, 7, 1.7f, 0, 4.4f, .12f, .42f, ["Whirlwind", "Attack2H"], "Strike everybody around you.") { Push = 1 },
        new("Thunder Clap", Form.Around, School.Nature, 40, 4, 1.1f, 0, 7, .16f, .26f, Stomp, "Stomp the ground: everybody around you is stunned for 2.2 seconds, then slowed. Less each time in a row. The heaviest enemies stay on their feet.") { Slow = .5f, SlowTime = 5, Stun = 2.2f, Quake = true, Smash = true },
        new("Shield Slam", Form.Sweep, School.Steel, 18, 6, 1.9f, 3.2f, 80, .10f, .28f, Bash, "Interrupts whatever the enemy is doing. Needs a shield.") { Stun = 1.3f, Heavy = true, Shield = true, Push = 2, Single = true },
        new("Execute", Form.Sweep, School.Steel, 15, 2.5f, 6, 3.6f, 60, .15f, .36f, Swing2, "Finishes an enemy below a quarter of its health. Little use before that.") { Below = .25f, Heavy = true, Single = true },
        new("Battle Shout", Form.Self, School.Holy, 10, 20, 0, 0, 0, .10f, .25f, Shout, "A quarter more damage for 12 seconds.") { Lasts = 12, Mark = "rage", Amount = .25f },
        new("Last Stand", Form.Self, School.Holy, 0, 75, 0, 0, 0, .05f, .20f, Shout, "Brings back a third of your health at once.") { Heals = .34f },
        new("Bloodthirst", Form.Sweep, School.Steel, 24, 5, 2.2f, 3.4f, 80, .12f, .26f, Swing1, "A quick cut. A third of the damage comes back as health.") { Drain = .33f, Single = true },
        new("Overpower", Form.Sweep, School.Steel, 5, 6, 1.8f, 3.6f, 90, .09f, .24f, Swing1, "Throws an enemy into the air. Cheap, and quick after a dodge.") { Lift = 1.05f, Heavy = true },
        new("Spell Reflection", Form.Self, School.Arcane, 15, 14, 0, 0, 0, .05f, .16f, Bash, "For 4 seconds bolts fly back at whoever sent them.") { Lasts = 4, Mark = "mirror", Amount = 1 },
        new("Recklessness", Form.Self, School.Fire, 0, 60, 0, 0, 0, .10f, .24f, Shout, "For 10 seconds every blow is critical, and you take a fifth more.") { Lasts = 10, Mark = "reckless", Amount = 1 },
        new("Heroic Strike", Form.Sweep, School.Steel, 14, 0, 4.2f, 3.8f, 70, .16f, .32f, Swing2, "One enemy, struck as hard as you can.") { Heavy = true, Push = 1.4f, Single = true },
        new("Cleave", Form.Sweep, School.Steel, 18, 0, 2.1f, 4.2f, 160, .15f, .32f, Swing2, "One wide blow through everybody before you.") { Heavy = true, Push = .8f },
        new("Slam", Form.Sweep, School.Steel, 24, 5, 3.4f, 5.2f, 110, .24f, .38f, Swing2, "Brings the weapon down so hard that the ground breaks. Everybody before you is stunned for a moment.") { Heavy = true, Stun = 1.1f, Smash = true },
        new("Hamstring", Form.Sweep, School.Steel, 8, 0, 1.5f, 3.8f, 140, .11f, .24f, Swing1, "A low cut. Everybody it hits is slowed by six tenths for 6 seconds.") { Slow = .6f, SlowTime = 6 },
        new("Pummel", Form.Sweep, School.Steel, 8, 6, 1.2f, 3.2f, 80, .09f, .24f, ["Kick", "ShieldBash", "Attack1H"], "Interrupts whatever the enemy is doing. Needs no shield.") { Stun = 1, Heavy = true, Push = 1.5f, Single = true },
    ];
    public static readonly Skill[] Paladin =
    [
        new("Crusader Strike", Form.Sweep, School.Holy, 34, 4, 2.4f, 3.5f, 80, .14f, .28f, Swing2, "A hard blow full of light. It puts Seal of Command on your weapon: for half a minute every blow strikes a second time.") { Heavy = true, Push = 1, Brings = "Seal of Command" },
        new("Judgement", Form.Strike, School.Holy, 30, 6, 1.8f, 18, 0, .08f, .22f, Throw, "Three swords of light fall on one enemy and break off what it does. It puts Seal of Light on your weapon: for half a minute every blow heals you a little.") { Heavy = true, Stun = .5f, Falls = .15f, Brings = "Seal of Light" },
        new("Consecration", Form.Near, School.Holy, 66, 9, .5f, 0, 5.5f, .14f, .28f, Raise, "The ground around you burns with light for 6 seconds.") { Lasts = 6, Burn = .55f, Smash = true },
        new("Hammer of Justice", Form.Strike, School.Holy, 28, 16, .6f, 14, 0, .08f, .22f, Raise, "A great hammer falls out of the sky onto one enemy and stuns it for 3 seconds.") { Stun = 3, Falls = .26f, Heavy = true },
        new("Avenger's Shield", Form.Chain, School.Holy, 58, 11, 1.7f, 24, 9, .12f, .30f, Toss, "Throw your shield. It jumps to two more enemies and slows them. Needs a shield.") { Count = 3, Slow = .5f, SlowTime = 4, Shield = true, Heavy = true },
        new("Seal of Command", Form.Self, School.Holy, 24, 1, 0, 0, 0, .05f, .16f, Raise, "For 30 seconds your blows strike a second time with light.") { Lasts = 30, Mark = "command", Amount = .32f },
        new("Seal of Light", Form.Self, School.Holy, 24, 1, 0, 0, 0, .05f, .16f, Raise, "For 30 seconds every blow heals you a little.") { Lasts = 30, Mark = "light", Amount = .011f },
        new("Flash of Light", Form.Self, School.Holy, 74, 3, 0, 0, 0, .12f, .28f, Raise, "Heals a fifth of your health.") { Heals = .20f },
        new("Holy Shield", Form.Self, School.Holy, 40, 12, 0, 0, 0, .05f, .16f, Bash, "For 8 seconds your block lets nothing through and burns whoever strikes it. Needs a shield.") { Lasts = 8, Mark = "holy shield", Amount = .8f, Shield = true },
        new("Exorcism", Form.Strike, School.Holy, 56, 8, 2.1f, 24, 0, .10f, .26f, Throw, "A pillar of light that throws one enemy up. Demons and undead feel it twice as hard.") { Hunts = 2, Lift = .9f, Heavy = true },
        new("Hammer of Wrath", Form.Bolt, School.Holy, 34, 4, 4.8f, 28, 0, .12f, .28f, Toss, "A thrown hammer for enemies below a quarter of their health.") { Below = .25f, Speed = 30, Heavy = true },
        new("Divine Shield", Form.Self, School.Holy, 40, 90, 0, 0, 0, .02f, .14f, Raise, "Nothing can hurt you for 5 seconds.") { Lasts = 5, Mark = "immune", Amount = 1 },
        new("Pursuit of Justice", Form.Dash, School.Holy, 22, 9, .8f, 20, 2.4f, .06f, .18f, Bash, "Rush at an enemy on a trail of light and stun it.") { Stun = 1, Push = 1.5f, Heavy = true },
        new("Holy Wrath", Form.Around, School.Holy, 60, 6, 1.6f, 0, 6.5f, .16f, .28f, Raise, "Your weapon strikes the ground and light breaks out all around. Demons and undead feel it half as hard again and are stunned.") { Hunts = 1.5f, Stun = 1.2f, Smash = true },
        new("Holy Shock", Form.Strike, School.Holy, 60, 6, 4.4f, 20, 0, .12f, .30f, Throw, "The light in your weapon goes off inside one enemy. A little of it comes back to you.") { Heavy = true, Heals = .04f },
        new("Avenging Wrath", Form.Self, School.Holy, 30, 70, 0, 0, 0, .06f, .20f, Raise, "Wings of light. For 15 seconds everything you do hits a third harder.") { Lasts = 15, Mark = "wrath", Amount = .33f },
    ];
    public static readonly Skill[] Mage =
    [
        new("Fireball", Form.Bolt, School.Fire, 62, .9f, 2.6f, 34, 2.2f, .12f, .34f, Throw, "A slow, heavy ball that bursts and burns.") { Speed = 21, Lasts = 4, Burn = .16f },
        new("Frostbolt", Form.Bolt, School.Frost, 42, .5f, 1.7f, 34, 0, .10f, .24f, Throw, "Slows by half.") { Speed = 27, Slow = .5f, SlowTime = 4 },
        new("Fire Blast", Form.Strike, School.Fire, 38, 6, 1.9f, 22, 0, .05f, .16f, Throw, "Hits at once, interrupts whatever the enemy does and throws it into the air.") { Stun = .5f, Heavy = true, Lift = .9f },
        new("Frost Nova", Form.Around, School.Frost, 48, 14, .7f, 0, 7, .10f, .26f, Raise, "Freezes everybody around you to the ground for 4 seconds.") { SlowTime = 4 },
        new("Cone of Cold", Form.Cone, School.Frost, 66, 7, 2, 9, 70, .10f, .32f, Throw, "Cold in a wide fan before you. Slows and pushes back.") { Slow = .5f, SlowTime = 5, Push = 3 },
        new("Blink", Form.Blink, School.Arcane, 28, 9, 0, 13, 0, .02f, .08f, Throw, "Jump 13 yards ahead, out of any stun.") { },
        new("Flamestrike", Form.Ground, School.Fire, 88, 8, 2.8f, 26, 4.2f, .16f, .42f, Raise, "A pillar of fire that goes on burning on the ground.") { Lasts = 5, Burn = .5f },
        new("Ice Barrier", Form.Self, School.Frost, 70, 24, 0, 0, 0, .06f, .22f, Raise, "Ice that takes the next blows for you.") { Lasts = 30, Mark = "shield", Amount = .38f },
        new("Arcane Explosion", Form.Around, School.Arcane, 52, 2.5f, 1.3f, 0, 6.5f, .06f, .20f, Raise, "A burst around you. Quick, and it can be used again soon.") { Push = 1.5f },
        new("Pyroblast", Form.Bolt, School.Fire, 130, 14, 6, 36, 3, .26f, .50f, Throw, "The biggest ball of fire there is. It throws whoever it hits into the air.") { Speed = 19, Lasts = 6, Burn = .35f, Heavy = true, Lift = 1 },
        new("Dragon's Breath", Form.Cone, School.Fire, 74, 16, 1.6f, 10, 80, .10f, .32f, Throw, "Fire in a wide fan. Whoever stands in it does not know what to do for 2.5 seconds.") { Stun = 2.5f },
        new("Mana Shield", Form.Self, School.Arcane, 20, 18, 0, 0, 0, .05f, .16f, Raise, "For 10 seconds half of every blow costs mana, not health.") { Lasts = 10, Mark = "mana shield", Amount = .5f },
        new("Arcane Missiles", Form.Bolt, School.Arcane, 48, 0, .72f, 34, 0, .10f, .36f, Throw, "Five bolts, one after the other. All of them find the same enemy.") { Count = 5, Speed = 34 },
        new("Icy Veins", Form.Self, School.Frost, 20, 60, 0, 0, 0, .06f, .18f, Raise, "Cast, strike and run a quarter faster for 12 seconds.") { Lasts = 12, Mark = "haste", Amount = .25f },
        new("Combustion", Form.Self, School.Fire, 20, 60, 0, 0, 0, .06f, .18f, Raise, "For 8 seconds everything you do is critical.") { Lasts = 8, Mark = "reckless", Amount = 1 },
    ];
    public static readonly Skill[] Shaman =
    [
        new("Stormstrike", Form.Sweep, School.Nature, 36, 5, 1.35f, 3.6f, 90, .13f, .30f, Swing1, "Two blows at once, full of lightning. It puts Windfury on your weapon: for half a minute one blow in five strikes twice more.") { Count = 2, Heavy = true, Brings = "Windfury Weapon" },
        new("Earth Shock", Form.Strike, School.Nature, 40, 6, 1.7f, 20, 0, .05f, .16f, Throw, "Hits at once, breaks off what an enemy does and throws it into the air.") { Stun = .6f, Heavy = true, Lift = .9f },
        new("Flame Shock", Form.Strike, School.Fire, 42, 6, .8f, 20, 0, .05f, .16f, Throw, "Sets an enemy on fire for 9 seconds.") { Lasts = 9, Burn = .42f },
        new("Frost Shock", Form.Strike, School.Frost, 38, 6, 1.3f, 20, 0, .05f, .16f, Throw, "Slows by two thirds for 5 seconds.") { Slow = .66f, SlowTime = 5 },
        new("Chain Lightning", Form.Chain, School.Nature, 74, 5, 2, 26, 10, .12f, .30f, Throw, "Jumps to three more enemies and grows no weaker.") { Count = 4 },
        new("Searing Totem", Form.Totem, School.Fire, 44, 12, .5f, 18, 0, .10f, .20f, Raise, "A totem that shoots fire at the nearest enemy for 14 seconds.") { Lasts = 14 },
        new("Magma Totem", Form.Near, School.Fire, 60, 12, .4f, 0, 6, .10f, .22f, Raise, "You drive a totem into the ground. It burns everybody around it for 8 seconds.") { Lasts = 8, Burn = .55f, Smash = true },
        new("Healing Wave", Form.Self, School.Nature, 86, 4, 0, 0, 0, .14f, .30f, Raise, "Heals a quarter of your health.") { Heals = .25f },
        new("Lightning Shield", Form.Self, School.Nature, 34, 2, 0, 0, 0, .05f, .16f, Raise, "Whoever strikes you is struck by lightning. Lasts 40 seconds.") { Lasts = 40, Mark = "thorns", Amount = .7f },
        new("Earthbind Totem", Form.Near, School.Nature, 28, 14, .1f, 0, 9, .10f, .20f, Raise, "You drive a totem into the ground. It shakes everybody around it and slows them by two thirds for 8 seconds.") { Lasts = 8, Slow = .66f, SlowTime = 1.6f, Burn = .02f, Stun = .8f, Smash = true },
        new("Windfury Weapon", Form.Self, School.Nature, 40, 1, 0, 0, 0, .06f, .18f, Raise, "For 30 seconds one blow in five strikes twice more.") { Lasts = 30, Mark = "windfury", Amount = .2f },
        new("Heroism", Form.Self, School.Fire, 60, 75, 0, 0, 0, .10f, .24f, Shout, "Strike, cast and run a third faster for 12 seconds.") { Lasts = 12, Mark = "haste", Amount = .33f },
        new("Ghost Wolf", Form.Dash, School.Nature, 20, 9, .8f, 22, 2.4f, .06f, .18f, Bash, "Leap at an enemy as a ghostly wolf and stun it.") { Stun = 1, Push = 1.5f, Heavy = true },
        new("Fire Nova Totem", Form.Around, School.Fire, 58, 4, 1.7f, 0, 6.5f, .16f, .28f, Raise, "You drive a totem into the ground and it goes off at once: fire all around you.") { Push = 2, Lasts = 3, Burn = .14f, Smash = true },
        new("Lightning Bolt", Form.Strike, School.Nature, 62, 5, 4.6f, 24, 0, .14f, .32f, Throw, "Lightning out of the clear sky into one enemy.") { Heavy = true, Stun = .5f },
        new("Shamanistic Rage", Form.Self, School.Nature, 0, 60, 0, 0, 0, .06f, .20f, Shout, "For 12 seconds you take a third less, and every blow gives three times the mana.") { Lasts = 12, Mark = "endure", Amount = .33f },
    ];
    public static readonly Skill[] Priest =
    [
        new("Mind Blast", Form.Strike, School.Shadow, 48, 4, 2.5f, 26, 0, .10f, .26f, Throw, "Strikes the mind at once and lifts its owner off the ground.") { Heavy = true, Stun = .5f, Lift = .9f },
        new("Shadow Word: Pain", Form.Cone, School.Shadow, 40, .6f, .5f, 13, 80, .06f, .22f, Throw, "One word, and everybody before you suffers for 12 seconds.") { Lasts = 12, Burn = .30f },
        new("Mind Flay", Form.Bolt, School.Shadow, 44, .4f, .8f, 24, 0, .08f, .26f, Throw, "Three quick bolts of shadow that slow.") { Count = 3, Speed = 34, Slow = .5f, SlowTime = 2.5f },
        new("Vampiric Touch", Form.Strike, School.Shadow, 46, 8, .4f, 28, 0, .08f, .22f, Throw, "For 12 seconds the enemy loses health and you gain mana with every blow.") { Lasts = 12, Burn = .34f, Mark = "touched" },
        new("Shadow Word: Death", Form.Strike, School.Shadow, 40, 7, 4.6f, 26, 0, .06f, .20f, Throw, "Finishes an enemy below a quarter of its health. If it lives, you are hurt.") { Below = .25f, Heavy = true },
        new("Psychic Scream", Form.Around, School.Shadow, 58, 18, .4f, 0, 8, .08f, .24f, Raise, "Everybody around you runs away for 3 seconds. The heaviest enemies do not.") { Stun = 3, Quake = true, Fear = true, Push = 6 },
        new("Power Word: Shield", Form.Self, School.Holy, 66, 9, 0, 0, 0, .04f, .16f, Raise, "Light that takes the next blows for you.") { Lasts = 20, Mark = "shield", Amount = .28f },
        new("Holy Nova", Form.Around, School.Holy, 64, 4, 1.5f, 0, 7, .07f, .24f, Raise, "A burst of light that hurts enemies and heals you.") { Heals = .035f, Push = 1 },
        new("Holy Fire", Form.Bolt, School.Holy, 72, 8, 3, 32, 2, .16f, .36f, Throw, "A ball of white fire. It goes on burning.") { Speed = 22, Lasts = 6, Burn = .3f, Heavy = true },
        new("Renew", Form.Self, School.Holy, 60, 10, 0, 0, 0, .04f, .16f, Raise, "Heals a third of your health over 9 seconds.") { Lasts = 9, Mark = "mend", Amount = .037f },
        new("Shadowform", Form.Self, School.Shadow, 40, 2, 0, 0, 0, .10f, .20f, Raise, "A quarter more shadow damage and a sixth less damage taken, until you press it again.") { Lasts = 600, Mark = "shadowform", Amount = .25f },
        new("Fade", Form.Blink, School.Shadow, 24, 8, 0, 11, 0, .02f, .08f, Throw, "Slip 11 yards away, out of any stun.") { },
        new("Smite", Form.Strike, School.Holy, 46, .5f, 2.4f, 32, 0, .10f, .26f, Throw, "Light falls out of the sky on one enemy.") { Heavy = true },
        new("Power Infusion", Form.Self, School.Holy, 20, 60, 0, 0, 0, .06f, .18f, Raise, "Cast, strike and run a quarter faster for 14 seconds.") { Lasts = 14, Mark = "haste", Amount = .25f },
    ];
    // The four that only fight in the arena. How hard and how far is in `Duel.Kit`; here is what they are made of.
    static Skill New(string name, School school, string text, bool smash = false) => new(name, Form.Strike, school, 30, 5, 2, 20, 4, .12f, .28f, Throw, text) { Heavy = true, Smash = smash };
    public static readonly Skill[] Rogue =
    [
        New("Sinister Strike", School.Steel, "One cut across, one back."), New("Gouge", School.Steel, "From below, under the chin."), New("Blade Flurry", School.Steel, "Both blades all around."), New("Eviscerate", School.Steel, "Everything that was saved up, in one blow."), New("Ambush", School.Shadow, "Out of the shadow, straight in."), New("Kidney Shot", School.Steel, "Where it hurts. Nobody moves after it."), New("Deadly Throw", School.Steel, "A dagger that finds its way."), New("Shadowstep", School.Shadow, "At once behind the opponent."),
        New("Mutilate", School.Nature, "Both daggers, poisoned, three times."), New("Backstab", School.Steel, "Down into whoever hangs in the air."), New("Slice and Dice", School.Steel, "Round and round and round."), New("Cheap Shot", School.Shadow, "Short, low and unfair."), New("Envenom", School.Nature, "All the poison at once."), New("Riposte", School.Steel, "A long thrust."), New("Rupture", School.Steel, "A low cut that opens."), New("Ghostly Strike", School.Shadow, "Out of the air, half a ghost."),
    ];
    public static readonly Skill[] Hunter =
    [
        New("Arcane Shot", School.Arcane, "An arrow of light."), New("Raptor Strike", School.Nature, "Claws from below."), New("Explosive Trap", School.Fire, "It lies at your own feet, and it goes off.", true), New("Aimed Shot", School.Steel, "Drawn as far as the bow goes."), New("Kill Command", School.Nature, "The bear strikes for you."), New("Freezing Trap", School.Frost, "Whoever steps in it stays."), New("Serpent Sting", School.Nature, "A snake that flies."), New("Disengage", School.Steel, "Away, before it gets close."),
        New("Multi-Shot", School.Steel, "Three arrows at once."), New("Volley", School.Steel, "A dozen from above."), New("Immolation Trap", School.Fire, "Fire that jumps out of the ground.", true), New("Wing Clip", School.Steel, "A quick cut at the legs."), New("Bestial Wrath", School.Nature, "A boar runs them down."), New("Mongoose Bite", School.Nature, "Quick as the mongoose."), New("Scatter Shot", School.Steel, "Close, wide and loud."), New("Steady Shot", School.Steel, "Out of the air."),
    ];
    public static readonly Skill[] Warlock =
    [
        New("Shadow Bolt", School.Shadow, "The oldest answer."), New("Shadowburn", School.Shadow, "Fire that is dark, from below."), New("Hellfire", School.Fire, "It burns everybody, and you do not mind.", true), New("Soul Fire", School.Fire, "A soul, set on fire and thrown."), New("Shadowfury", School.Shadow, "The ground bursts under them.", true), New("Howl of Terror", School.Shadow, "They run."), New("Death Coil", School.Shadow, "A skull that bites."), New("Summon Felsteed", School.Fire, "You ride them down."),
        New("Incinerate", School.Fire, "Two bolts of fire."), New("Rain of Fire", School.Fire, "Out of the sky.", true), New("Seed of Corruption", School.Shadow, "It grows, and then it bursts.", true), New("Searing Pain", School.Fire, "Quick and hot."), New("Conflagrate", School.Fire, "What burns blows up."), New("Drain Life", School.Shadow, "Theirs becomes yours."), New("Curse of Agony", School.Shadow, "A word that hurts, low over the ground."), New("Immolate", School.Fire, "Fire from above."),
    ];
    public static readonly Skill[] Druid =
    [
        New("Mangle", School.Nature, "The paw of the cat, twice."), New("Maul", School.Nature, "The paw of the bear, from below."), New("Hurricane", School.Nature, "Wind and leaves all around.", true), New("Starfire", School.Arcane, "A star falls."), New("Swipe", School.Nature, "The bear strikes at everything before it.", true), New("Entangling Roots", School.Nature, "The ground takes hold of them."), New("Wrath", School.Nature, "A green bolt."), New("Feral Charge", School.Nature, "As a bear, straight at them."),
        New("Rake", School.Nature, "Claws, claws, claws."), New("Moonfire", School.Arcane, "Moonlight that presses down."), New("Barkskin", School.Nature, "Bark grows, and it has thorns.", true), New("Bash", School.Nature, "One slap. Nobody moves after it."), New("Ferocious Bite", School.Nature, "The cat bites."), New("Pounce", School.Nature, "A leap out of the grass."), New("Cyclone", School.Nature, "The wind takes their feet away."), New("Shred", School.Nature, "Claws out of the air."),
    ];
    // What the longer strings of the five older classes end in.
    static readonly Dictionary<string, Skill[]> longer = new()
    {
        ["Warrior"] = [New("Heroic Throw", School.Steel, "The axe flies."), New("Victory Rush", School.Steel, "Down out of the air."), New("Devastate", School.Steel, "A long thrust.")],
        ["Paladin"] = [New("Repentance", School.Holy, "They kneel for a moment."), New("Seal of the Crusader", School.Holy, "Down out of the air."), New("Seal of Justice", School.Holy, "A low cut that takes the feet away.")],
        ["Shaman"] = [New("Rockbiter Weapon", School.Nature, "Stone on the weapon.", true), New("Stoneclaw Totem", School.Nature, "Claws of stone."), New("Flametongue Weapon", School.Fire, "Fire on the weapon."), New("Frostbrand Weapon", School.Frost, "Ice on the weapon.")],
        ["Priest"] = [New("Circle of Healing", School.Holy, "Light goes round."), New("Starshards", School.Arcane, "Two splinters of a star."), New("Shadowfiend", School.Shadow, "Something comes out of the shadow."), New("Devouring Plague", School.Shadow, "It eats."), New("Chastise", School.Holy, "Down with them.")],
        ["Mage"] = [New("Blast Wave", School.Fire, "Fire in a ring.", true), New("Scorch", School.Fire, "Quick and hot."), New("Ice Lance", School.Frost, "Thin, cold and fast.")],
    };
    static readonly Dictionary<string, Skill[]> all = new() { ["Rogue"] = Rogue, ["Hunter"] = Hunter, ["Warlock"] = Warlock, ["Druid"] = Druid, ["Warrior"] = Warrior, ["Paladin"] = Paladin, ["Mage"] = Mage, ["Shaman"] = Shaman, ["Priest"] = Priest };
    public static Skill[] Of(string hero) => all[hero]; /// <summary>A skill of a class. A boss has none of its own.</summary>
    public static Skill? Find(string hero, string name) => all.TryGetValue(hero, out var l) ? l.FirstOrDefault(s => s.Name == name) ?? longer.GetValueOrDefault(hero)?.FirstOrDefault(s => s.Name == name) : null;
}

/// <summary>One step of the ordinary attack. `Lift` throws light enemies into the air, `Hits` strikes several times, `Slam` comes down from a jump.</summary>
public sealed record Step(float Power, float Lead, float Rest, float Range, float Arc, string[] Clip, float Lunge = 0, float Push = 0, bool Heavy = false, bool Round = false, int Bolts = 0, float Spread = 0) { public float Lift, Stun, Pull; public int Hits = 1; public bool Slam; /// <summary>A string that ends without its skill.</summary>
    public bool Bare; /// <summary>The weapon goes over the head first and then comes down.</summary>
    public bool Raised; public string Name = ""; }

/// <summary>
/// The strings of light (L) and heavy (H). An `a` in front means in the air, an `S` light with the guard up. Every weapon has its own: a string that does not stand here begins anew.
/// In all of them light, heavy throws into the air and light, light, heavy goes all around.
/// </summary>
public static class Combos
{
    static readonly string[] A = ["Attack1H", "AttackUnarmed"], B = ["Attack1HPierce", "Attack1H"], C = ["Special1H", "Attack1H"], D = ["Attack2H", "Attack1H"], E = ["Attack2HL", "Attack2H", "Attack1H"], F = ["Special2H", "Attack2H"], Spin = ["Whirlwind", "Attack2H"], Bolt = ["SpellCastDirected", "Attack1H"], Wide = ["SpellCastOmni", "SpellCastDirected"], Kick = ["Kick", "ShieldBash", "Attack1H"], Bash = ["ShieldBash", "Attack1H"], Fist = ["AttackUnarmed", "Attack1H"], Off = ["AttackOff", "AttackUnarmed", "Attack1H"], Stab = ["Attack1HPierce", "Attack1H"], OffStab = ["AttackOffPierce", "AttackOff", "Attack1H"], Twice = ["Mutilate", "Special1H", "Attack1H"], Shoot = ["AttackBow", "AttackThrown", "SpellCastDirected"];
    /// <summary>What the strings are called when they are shown. The same way has the same name with every weapon.</summary>
    static readonly string[] ways = ["L", "LL", "LLL", "H", "HH", "LH", "LLH", "LLLH", "aL", "aLL", "aLLL", "aH", "LLS"];
    static Dictionary<string, Step> Named(string[] names, Dictionary<string, Step> s) { foreach (var k in s.Keys.ToArray()) s[k] = s[k] with { Name = names[Array.IndexOf(ways, k)] }; return s; }
    static readonly string[] order = ["Cut", "Back cut", "Third cut", "Heavy blow", "Second heavy blow", "Rising blow", "All around", "Long thrust", "Air cut", "Air back cut", "Air closing blow", "Drop"];
    public static readonly Dictionary<string, Step> Sword = Named(order, new()
    {
        ["L"] = new(.85f, .11f, .17f, 3.2f, 110, A, .7f), ["LL"] = new(.95f, .10f, .17f, 3.2f, 110, B, .7f), ["LLL"] = new(1.05f, .11f, .18f, 3.3f, 120, A, .8f),         ["H"] = new(1.7f, .24f, .30f, 3.5f, 80, C, 1.2f, 1.5f, true), ["HH"] = new(2.3f, .28f, .38f, 3.7f, 80, C, 1.6f, 2.5f, true), ["LH"] = new(1.4f, .13f, .24f, 3.4f, 100, C, .8f, 0, true) { Lift = 1 }, ["LLH"] = new(1.9f, .16f, .36f, 4, 360, Spin, 0, 2, true, true), ["LLLH"] = new(2.4f, .18f, .36f, 4.4f, 60, B, 4.5f, 2, true),
        ["aL"] = new(.8f, .09f, .15f, 3.3f, 130, A), ["aLL"] = new(.9f, .09f, .15f, 3.3f, 130, B), ["aLLL"] = new(1.6f, .12f, .26f, 3.6f, 140, C, 0, 3, true), ["aH"] = new(2, .10f, .34f, 4.4f, 360, C, 0, 2, true, true) { Slam = true, Stun = .8f },
    });
    public static readonly Dictionary<string, Step> Greatsword = Named(order, new()
    {
        ["L"] = new(1.35f, .17f, .24f, 3.9f, 130, D, .7f, .5f), ["LL"] = new(1.45f, .16f, .24f, 3.9f, 130, E, .7f, .5f), ["LLL"] = new(1.6f, .17f, .26f, 4, 140, D, .9f, .5f),         ["H"] = new(2.7f, .34f, .40f, 4.2f, 90, F, 1.3f, 2.2f, true), ["HH"] = new(3.7f, .38f, .50f, 4.4f, 90, F, 1.8f, 3.5f, true), ["LH"] = new(2.1f, .19f, .32f, 4, 120, F, .8f, 0, true) { Lift = 1.1f }, ["LLH"] = new(3, .22f, .46f, 4.8f, 360, Spin, 0, 3, true, true), ["LLLH"] = new(3.6f, .26f, .48f, 5, 70, F, 4.5f, 3, true),
        ["aL"] = new(1.25f, .13f, .19f, 4, 140, D), ["aLL"] = new(1.35f, .13f, .19f, 4, 140, E), ["aLLL"] = new(2.4f, .17f, .32f, 4.3f, 150, F, 0, 4, true), ["aH"] = new(3.1f, .14f, .42f, 5.4f, 360, F, 0, 3, true, true) { Slam = true, Stun = 1 },
    });
    /// <summary>A hammer is slower and breaks more: every heavy blow stuns a little.</summary>
    public static readonly Dictionary<string, Step> Maul = Named(order, new()
    {
        ["L"] = new(1.45f, .19f, .26f, 3.8f, 120, D, .7f, 1), ["LL"] = new(1.55f, .18f, .26f, 3.8f, 120, E, .7f, 1), ["LLL"] = new(3.2f, .28f, .46f, 4.2f, 130, F, 1.4f, 3, true) { Stun = .7f },
        ["H"] = new(3, .38f, .44f, 4.2f, 90, F, 1.2f, 2, true) { Stun = .8f }, ["HH"] = new(4.2f, .42f, .56f, 5, 360, F, 1, 2, true, true) { Stun = 1.3f }, ["LH"] = new(2.2f, .21f, .34f, 4, 120, F, .8f, 0, true) { Lift = 1.25f }, ["LLH"] = new(3, .24f, .48f, 4.8f, 360, Spin, 0, 4, true, true),
        ["aL"] = new(1.35f, .15f, .21f, 3.9f, 130, D), ["aLL"] = new(2.5f, .19f, .34f, 4.2f, 150, F, 0, 4, true), ["aH"] = new(3.6f, .16f, .48f, 6, 360, F, 0, 2, true, true) { Slam = true, Stun = 1.5f },
    });
    /// <summary>A polearm reaches furthest and strikes narrowest.</summary>
    public static readonly Dictionary<string, Step> Spear = Named(order, new()
    {
        ["L"] = new(1.2f, .15f, .22f, 5, 60, E, .6f), ["LL"] = new(1.25f, .14f, .22f, 5, 60, E, .6f), ["LLL"] = new(1.3f, .15f, .24f, 5, 150, D, .6f),         ["H"] = new(2.5f, .30f, .38f, 5.4f, 60, E, 1.6f, 2, true), ["HH"] = new(3.3f, .34f, .46f, 5.4f, 200, F, .8f, 3.5f, true), ["LH"] = new(2, .18f, .32f, 4.8f, 80, F, .6f, 0, true) { Lift = 1.05f }, ["LLH"] = new(2.8f, .21f, .46f, 5.8f, 360, Spin, 0, 3, true, true), ["LLLH"] = new(3.4f, .24f, .46f, 6, 50, E, 6, 2, true),
        ["aL"] = new(1.1f, .12f, .18f, 5, 90, E), ["aLL"] = new(1.2f, .12f, .18f, 5, 90, D), ["aLLL"] = new(2.2f, .16f, .32f, 5.4f, 120, F, 0, 4, true), ["aH"] = new(2.8f, .13f, .40f, 4.8f, 360, E, 0, 2, true, true) { Slam = true, Stun = .9f },
    });
    /// <summary>Fists and daggers: quick, short, many.</summary>
    public static readonly Dictionary<string, Step> Fists = Named(order, new()
    {
        ["L"] = new(.62f, .08f, .13f, 2.9f, 110, Fist, .8f), ["LL"] = new(.62f, .08f, .13f, 2.9f, 110, Off, .8f), ["LLL"] = new(.72f, .08f, .14f, 3, 110, Fist, .8f),         ["H"] = new(1.4f, .18f, .26f, 3.1f, 80, C, 1.8f, 2, true), ["HH"] = new(1.9f, .21f, .32f, 3.2f, 80, Kick, 1.4f, 5, true), ["LH"] = new(1.1f, .11f, .22f, 3, 100, Kick, .8f, 0, true) { Lift = .95f }, ["LLH"] = new(1.5f, .14f, .32f, 3.6f, 360, Spin, 0, 2, true, true), ["LLLH"] = new(2, .15f, .32f, 3.6f, 70, B, 5, 1, true),
        ["aL"] = new(.6f, .07f, .12f, 3, 130, Fist), ["aLL"] = new(.6f, .07f, .12f, 3, 130, Off), ["aLLL"] = new(.55f, .09f, .24f, 3.2f, 140, Kick, 0, 3, true) { Hits = 2 }, ["aH"] = new(1.7f, .09f, .32f, 4, 360, Kick, 0, 2, true, true) { Slam = true, Stun = .8f },
    });
    /// <summary>Two daggers: the quickest of all, and one hand after the other.</summary>
    public static readonly Dictionary<string, Step> Daggers = Named(order, new()
    {
        ["L"] = new(.62f, .08f, .13f, 3.0f, 110, Stab, .8f), ["LL"] = new(.62f, .08f, .13f, 3.0f, 110, OffStab, .8f), ["LLL"] = new(.72f, .08f, .14f, 3.1f, 110, A, .8f),         ["H"] = new(1.4f, .18f, .26f, 3.3f, 80, C, 1.8f, 2, true), ["HH"] = new(1.9f, .21f, .32f, 3.3f, 80, Twice, 1.4f, 3, true), ["LH"] = new(1.1f, .11f, .22f, 3.1f, 100, Kick, .8f, 0, true) { Lift = .95f }, ["LLH"] = new(1.5f, .14f, .32f, 3.6f, 360, Spin, 0, 2, true, true), ["LLLH"] = new(2, .15f, .32f, 3.6f, 70, Twice, 5, 1, true),
        ["aL"] = new(.6f, .07f, .12f, 3.1f, 130, A), ["aLL"] = new(.6f, .07f, .12f, 3.1f, 130, Off), ["aLLL"] = new(.8f, .09f, .24f, 3.3f, 140, Twice, 0, 3, true), ["aH"] = new(1.7f, .09f, .32f, 4, 360, C, 0, 2, true, true) { Slam = true, Stun = .8f },
    });
    static readonly string[] hunt = ["Arrow", "Second arrow", "Third arrow", "Kick", "Second kick", "Rising kick", "Burst", "Fan", "Air arrow", "Second air arrow", "Air volley", "Drop", "Wave"];
    /// <summary>A bow. The heavy button kicks whoever comes too close.</summary>
    public static readonly Dictionary<string, Step> Bow = Named(hunt, new()
    {
        ["L"] = new(.75f, .10f, .17f, 30, 0, Shoot, Bolts: 1), ["LL"] = new(.75f, .10f, .17f, 30, 0, Shoot, Bolts: 1), ["LLL"] = new(.8f, .11f, .18f, 30, 0, Shoot, Bolts: 1),         ["H"] = new(1.5f, .18f, .30f, 3.4f, 120, Kick, 1.2f, 5, true), ["HH"] = new(2, .22f, .38f, 3.6f, 120, Kick, 1.2f, 5, true), ["LH"] = new(1.3f, .13f, .28f, 3.6f, 120, Kick, 0, 0, true) { Lift = 1.1f }, ["LLH"] = new(2.1f, .16f, .40f, 5, 360, Wide, 0, 6, true, true), ["LLLH"] = new(.7f, .13f, .36f, 30, 0, Shoot, Bolts: 7, Spread: 14),
        ["aL"] = new(.75f, .09f, .15f, 30, 0, Shoot, Bolts: 1), ["aLL"] = new(.75f, .09f, .15f, 30, 0, Shoot, Bolts: 1), ["aLLL"] = new(.7f, .11f, .26f, 30, 0, Shoot, Bolts: 4, Spread: 10), ["aH"] = new(2, .11f, .36f, 4.6f, 360, Kick, 0, 3, true, true) { Slam = true, Stun = 1 },
    });
    static readonly string[] magic = ["Bolt", "Second bolt", "Third bolt", "Staff blow", "Round blow", "Rising blow", "Burst", "Fan", "Air bolt", "Second air bolt", "Air volley", "Drop", "Wave"];
    /// <summary>Casters strike with bolts. The heavy button is for whoever comes too close.</summary>
    public static readonly Dictionary<string, Step> Staff = Named(magic, new()
    {
        ["L"] = new(.75f, .09f, .17f, 30, 0, Bolt, Bolts: 1), ["LL"] = new(.75f, .09f, .17f, 30, 0, Bolt, Bolts: 1), ["LLL"] = new(.8f, .10f, .18f, 30, 0, Bolt, Bolts: 1),         ["H"] = new(1.5f, .20f, .32f, 3.7f, 150, F, .6f, 4, true), ["HH"] = new(2, .24f, .42f, 4.2f, 360, Spin, 0, 5, true, true), ["LH"] = new(1.3f, .13f, .28f, 4.6f, 160, Wide, 0, 0, true) { Lift = 1.1f }, ["LLH"] = new(2.1f, .16f, .40f, 5, 360, Wide, 0, 6, true, true), ["LLLH"] = new(.7f, .13f, .36f, 30, 0, Wide, Bolts: 7, Spread: 14),
        ["LLS"] = new(1.9f, .18f, .38f, 9, 80, Wide, 0, 5, true) { Stun = 1 },
        ["aL"] = new(.75f, .08f, .15f, 30, 0, Bolt, Bolts: 1), ["aLL"] = new(.75f, .08f, .15f, 30, 0, Bolt, Bolts: 1), ["aLLL"] = new(.7f, .11f, .26f, 30, 0, Wide, Bolts: 4, Spread: 10), ["aH"] = new(2, .11f, .36f, 5.4f, 360, Wide, 0, 3, true, true) { Slam = true, Stun = 1 },
    });
    /// <summary>A wand hand and a thing in the other: quicker bolts, weaker blows.</summary>
    public static readonly Dictionary<string, Step> Wand = Named(magic, Staff.ToDictionary(k => k.Key, k => k.Value.Bolts > 0 ? k.Value with { Power = k.Value.Power * .86f, Lead = k.Value.Lead * .85f, Rest = k.Value.Rest * .85f } : k.Value with { Power = k.Value.Power * .8f, Lead = k.Value.Lead * .85f, Rest = k.Value.Rest * .85f, Clip = k.Value.Clip == F ? C : k.Value.Clip }));
    /// <summary>Which strings a weapon has, by WoW's number for its kind.</summary>
    public static Dictionary<string, Step> For(bool caster, Base? weapon) => caster ? weapon?.TwoHanded == true ? Staff : Wand : weapon is null ? Fists : weapon.sub switch { 5 => Maul, 6 => Spear, 10 => Spear, 1 or 8 => Greatsword, 13 or 15 => Fists, _ => weapon.TwoHanded ? Greatsword : Sword };
}

/// <summary>
/// How well the hero fights. Different blows one after the other, parries and narrow dodges raise it, the same blow again hardly does, and being hit costs a rank. A higher rank gives more rage or mana with every blow and better drops.
/// </summary>
public sealed class Style
{
    public static readonly string[] Ranks = ["", "Bold", "Fierce", "Savage", "Brilliant", "Legendary"]; public const float Each = 100; public float Points { get; private set; } readonly Queue<string> last = new(); float quiet; public int Best { get; private set; }
    public int Rank => Math.Min(5, (int)(Points / Each)); public float Share => Rank == 5 ? 1 : Points % Each / Each; public float Gain => 1 + Rank * .14f; public float Luck => Rank * .3f; public Action<int>? Rose;
    void Add(float n) { int was = Rank; Points = Math.Clamp(Points + n, 0, Each * 5.8f); quiet = 0; if (Rank > was) { Best = Math.Max(Best, Rank); Rose?.Invoke(Rank); } }
    /// <summary>A blow has landed. `many`: on how many enemies.</summary>
    public void Hit(string what, float power, int many = 1, bool air = false) { int again = last.Count(x => x == what); last.Enqueue(what); if (last.Count > 6) last.Dequeue(); Add((7 + 5 * power) * (1 + .3f * Math.Min(4, many - 1)) * (air ? 1.4f : 1) * MathF.Pow(.45f, again) / (1 + Rank * .22f)); }
    public void Good(float n) => Add(n); public void Hurt(bool heavy) { Points = Math.Max(0, Points - (heavy ? 1.3f : .6f) * Each); quiet = 0; }
    public void Tick(float dt) { quiet += dt; if (quiet > 2.2f) Points = Math.Max(0, Points - (14 + Rank * 9) * dt); } public void Clear() { Points = 0; last.Clear(); }
}
