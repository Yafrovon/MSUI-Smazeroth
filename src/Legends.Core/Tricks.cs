namespace Legends.Core;

/// <summary>
/// One string of buttons and the skills that can end it. `Path` is what is pressed: L light, H heavy, S light and T heavy with the guard held up, M the class's own move, U its last resort.
/// `Plain` is the string of the weapon that comes instead while the skill is not ready or not paid for, so a button is never dead. `More` and `Wide` make the skill stronger and wider here than its ordinary self, `Lead` is a moment of its own for the blow to arrive.
/// </summary>
public sealed record Trick(string Path, string Name, string[] Ends, string Plain, string Text, float More = 1, float Wide = 1, float Lead = 0, float Rest = 0)
{
    /// <summary>A key of its own, which needs no string before it.</summary>
    public bool Own => Path is "M" or "U" or "T"; public bool Deep => Path.Length > 1;
}

/// <summary>
/// The skills lie in the buttons and not on a bar. Every string ends in one of WoW's skills, and the player chooses which: the plain triple can become one hard blow or a wide one.
/// All classes have the same ten ways, so whoever knows one knows them all. What they end in makes the class.
/// </summary>
public static class Tricks
{
    static readonly Trick[] warrior =
    [
        new("LLL", "Triple", ["Heroic Strike", "Cleave", "Bloodthirst"], "LLL", "What you do most. One hard blow, a wide one, or one that heals."),
        new("LH", "Rising blow", ["Overpower", "Hamstring"], "LH", "Throws one enemy up, or cuts the legs of all before you."),
        new("LLH", "Ground smash", ["Thunder Clap", "Whirlwind"], "LLH", "For when they stand all around you."),
        new("LLLH", "Long finish", ["Mortal Strike", "Execute", "Slam"], "LLLH", "Four presses, the hardest blow you have."),
        new("LLS", "Guarded finish", ["Whirlwind", "Thunder Clap", "Shield Slam"], "LLH", "Two light blows, then light with the guard up."),
        new("MH", "Out of the charge", ["Slam", "Cleave"], "HH", "Charge, then heavy as you arrive. Light blows before the charge make it stronger."),
        new("S", "Over the guard", ["Shield Slam", "Pummel"], "H", "Light from behind the guard. Breaks off what an enemy is doing."),
        new("T", "Behind the guard", ["Battle Shout", "Spell Reflection"], "H", "Heavy from behind the guard."),
        new("M", "Your move", ["Charge"], "", "A string goes on through it."),
        new("U", "Last resort", ["Last Stand", "Recklessness"], "", "Rarely ready, so choose well."),
    ];
    static readonly Trick[] mage =
    [
        new("LLL", "Triple", ["Fireball", "Frostbolt", "Arcane Missiles"], "LLL", "What you do most. It also decides what your light bolts are made of."),
        new("LH", "Rising blow", ["Fire Blast", "Dragon's Breath"], "LH", "Throws one enemy up, or leaves all before you dazed."),
        new("LLH", "All around", ["Arcane Explosion", "Frost Nova"], "LLH", "The staff goes up, gathers light and comes down. For when they stand all around you.", 1.7f, 1.05f, .62f, .40f),
        new("LLLH", "Long finish", ["Pyroblast", "Flamestrike"], "LLLH", "Four presses, the biggest spell you have."),
        new("LLS", "Guarded finish", ["Cone of Cold", "Dragon's Breath", "Flamestrike"], "LLS", "Two light bolts, then light with the guard up."),
        new("MH", "Staff slam", ["Arcane Explosion", "Frost Nova"], "HH", "Blink among them, then heavy: the staff goes up, gathers light and comes down. Bolts before the blink make it bigger.", 2.6f, 1.2f, .74f, .44f),
        new("S", "Over the guard", ["Frost Nova", "Dragon's Breath"], "H", "Light from behind the guard. Gets them off you."),
        new("T", "Behind the guard", ["Ice Barrier", "Mana Shield"], "H", "Heavy from behind the guard."),
        new("M", "Your move", ["Blink"], "", "In a string it takes you to your enemy, unless you steer away. The string goes on through it."),
        new("U", "Last resort", ["Icy Veins", "Combustion"], "", "Rarely ready, so choose well."),
    ];
    static readonly Trick[] paladin =
    [
        new("LLL", "Triple", ["Crusader Strike", "Judgement"], "LLL", "What you do most. It also decides which seal your weapon carries."),
        new("LH", "Rising blow", ["Hammer of Justice", "Exorcism"], "LH", "Takes one enemy out of the fight for a while, or throws it up."),
        new("LLH", "Ground smash", ["Consecration", "Holy Wrath"], "LLH", "The weapon goes up, gathers light and comes down. For when they stand all around you."),
        new("LLLH", "Long finish", ["Holy Shock", "Hammer of Wrath", "Avenger's Shield"], "LLLH", "Four presses, the hardest thing you have."),
        new("LLS", "Guarded finish", ["Avenger's Shield", "Holy Wrath", "Consecration"], "LLH", "Two light blows, then light with the guard up."),
        new("MH", "Out of the rush", ["Holy Wrath", "Crusader Strike"], "HH", "Rush, then heavy as you arrive. Light blows before the rush make it stronger."),
        new("S", "Over the guard", ["Hammer of Justice", "Judgement"], "H", "Light from behind the guard. Breaks off what an enemy is doing."),
        new("T", "Behind the guard", ["Flash of Light", "Holy Shield"], "H", "Heavy from behind the guard."),
        new("M", "Your move", ["Pursuit of Justice"], "", "A string goes on through it."),
        new("U", "Last resort", ["Divine Shield", "Avenging Wrath"], "", "Rarely ready, so choose well."),
    ];
    static readonly Trick[] shaman =
    [
        new("LLL", "Triple", ["Stormstrike", "Flame Shock", "Frost Shock"], "LLL", "What you do most. Two blows full of lightning, fire that goes on burning, or cold that slows."),
        new("LH", "Rising blow", ["Earth Shock", "Frost Shock"], "LH", "Throws one enemy up, or slows it."),
        new("LLH", "Ground smash", ["Fire Nova Totem", "Magma Totem", "Earthbind Totem"], "LLH", "You drive a totem into the ground. For when they stand all around you."),
        new("LLLH", "Long finish", ["Lightning Bolt", "Chain Lightning"], "LLLH", "Four presses, and the sky answers."),
        new("LLS", "Guarded finish", ["Chain Lightning", "Searing Totem", "Magma Totem"], "LLH", "Two light blows, then light with the guard up."),
        new("MH", "Out of the leap", ["Fire Nova Totem", "Stormstrike"], "HH", "Leap, then heavy as you arrive. Light blows before the leap make it stronger."),
        new("S", "Over the guard", ["Earth Shock", "Frost Shock"], "H", "Light from behind the guard. Breaks off what an enemy is doing."),
        new("T", "Behind the guard", ["Healing Wave", "Lightning Shield"], "H", "Heavy from behind the guard."),
        new("M", "Your move", ["Ghost Wolf"], "", "A string goes on through it."),
        new("U", "Last resort", ["Heroism", "Shamanistic Rage"], "", "Rarely ready, so choose well."),
    ];
    static readonly Trick[] priest =
    [
        new("LLL", "Triple", ["Smite", "Mind Flay"], "LLL", "What you do most. It also decides whether your light bolts are light or shadow."),
        new("LH", "Rising blow", ["Mind Blast", "Vampiric Touch"], "LH", "Lifts one enemy off the ground, or lets it feed you with mana."),
        new("LLH", "All around", ["Holy Nova", "Psychic Scream"], "LLH", "The staff goes up, gathers light and comes down. For when they stand all around you.", 1.5f, 1.05f, .62f, .40f),
        new("LLLH", "Long finish", ["Holy Fire", "Shadow Word: Death"], "LLLH", "Four presses, the hardest spell you have."),
        new("LLS", "Guarded finish", ["Shadow Word: Pain", "Vampiric Touch", "Holy Fire"], "LLS", "Two light bolts, then light with the guard up."),
        new("MH", "Staff slam", ["Holy Nova", "Psychic Scream"], "HH", "Slip among them, then heavy: the staff goes up, gathers light and comes down. Bolts before it make it bigger.", 2.3f, 1.2f, .74f, .44f),
        new("S", "Over the guard", ["Psychic Scream", "Mind Blast"], "H", "Light from behind the guard. Gets them off you."),
        new("T", "Behind the guard", ["Power Word: Shield", "Renew"], "H", "Heavy from behind the guard."),
        new("M", "Your move", ["Fade"], "", "Takes you back out of reach. In a string it takes you to your enemy, unless you steer away. The string goes on through it."),
        new("U", "Last resort", ["Power Infusion", "Shadowform"], "", "One is rarely ready, the other stays until you end it."),
    ];
    public static Trick[] Of(string hero) => hero switch { "Warrior" => warrior, "Mage" => mage, "Paladin" => paladin, "Shaman" => shaman, _ => priest };
}
