using Legends.Core;
namespace Legends.Duel;

/// <summary>How an attack reaches the other one. Swing: with the weapon. Round: all around. Shot: flies. Fall: comes down where the other one stood. Cone: along the ground before the hero. Rush: carries the hero there. Slip: at once somewhere else. Floor: the ground itself, only for bosses.</summary>
public enum Way { Swing, Round, Shot, Fall, Cone, Rush, Slip, Floor, /* a boss comes down where the hero stands */ Leap }

/// <summary>
/// One attack. `Lead` is the time until it arrives and `Rest` what comes after it. `Damage` counts in hundredths of a full bar.
/// `Stun`: how long whoever is struck cannot do anything. `Push`: how fast it shoves on the ground. `Up` and `Away`: how fast it throws into the air and back.
/// </summary>
public sealed record Attack(string Name, Way Way, float Lead, float Rest, float Damage, float Reach, float Arc, string[] Clip)
{
    public float Stun = .36f, Push = 3, Up, Away, Lunge, Speed = 30, Wide = .4f, Delay, High = 3, Hold; public int Count = 1; public float Gap = .1f; public bool Heavy, Slam, Raised, Low; /// <summary>A leap that goes away from the opponent unless it is steered.</summary>
    public bool Back;
    /// <summary>What it takes out of a guard, and how much of the damage comes through one.</summary>
    public float Crush = 9, Chip; /// <summary>One of WoW's spells: its picture, its colour and its sound.</summary>
    public string? Spell; /// <summary>For bosses: what the ground does, what it is made of, and whether the body goes on walking meanwhile.</summary>
    public Patch[]? Ground; public School School; public bool Walks; /// <summary>For bosses: it does not jump there but is gone and there again. How high it flies meanwhile, out of reach of everybody, and how far it flies ahead. How sharply its shots turn after the hero, in degrees a second.</summary>
    public bool Blinks; public float Aloft, Glide, Homes; /// <summary>One of the client's creatures that breaks out of the ground where the floor strikes, and how tall it stands there.</summary>
    public int Rises; public float RisesTall = 4; public bool End => Spell is not null; public float Long => Lead + Rest;
}

/// <summary>Everything a class can do. The strings are those of the game this came from: light and heavy in a row, and one of WoW's spells at the end.</summary>
public sealed class Kit
{
    public readonly string Class; public readonly Dictionary<string, Attack> Strings = []; public float Pace = 1, Tough = 1, Might = 1, Quick = 1; /// <summary>How much harder it strikes something very large. Whoever fights from afar has fewer openings there than close up, and daggers alone would take too long: a Rogue who stands that near has little health for it.</summary>
    public float Siege = 1; public bool Caster, Shield, Bow; public string[] Grab = ["AttackUnarmed", "Attack1H"];
    Kit(string cls) => Class = cls;
    static readonly Dictionary<string, Kit> all = []; public static readonly string[] Classes = ["Warrior", "Paladin", "Hunter", "Rogue", "Priest", "Shaman", "Mage", "Warlock", "Druid"];
    public static Kit Of(string cls) { lock (all) return all.TryGetValue(cls, out var k) ? k : all[cls] = Make(cls); }

    static readonly string[] Two = ["Special2H", "Attack2H", "Attack1H"], One = ["Special1H", "Attack1H"], Bash = ["ShieldBash", "Attack1H"], Cast = ["SpellCastDirected", "SpellCast"], Raise = ["SpellCastOmni", "SpellCastArea", "SpellCast"], Toss = ["AttackThrown", "ShieldBash", "Attack1H"], Stomp = ["DragonStomp", "Special1H"], Kick = ["Kick", "ShieldBash", "Attack1H"], Stab = ["Attack1HPierce", "Attack1H"], Twice = ["Mutilate", "Special1H", "Attack1H"], Whirl = ["Whirlwind", "Attack2H"], Shoot = ["AttackBow", "AttackThrown", "SpellCastDirected"], Fist = ["SpecialUnarmed", "AttackUnarmed", "Attack1H"];
    /// <summary>A plain blow out of the weapon's own string.</summary>
    static Attack Plain(string name, Step s, float damage, bool caster)
    {
        bool bolt = s.Bolts > 0; return new(name, bolt ? Way.Shot : s.Round ? Way.Round : Way.Swing, s.Lead, s.Rest, damage, bolt ? 26 : s.Range, s.Arc, s.Clip) { Heavy = s.Heavy, Lunge = s.Lunge, Stun = bolt ? .27f : s.Heavy ? .52f : .37f, Push = bolt ? 2 : s.Heavy ? 7 : 3, Crush = bolt ? 5 : s.Heavy ? 24 : 9, Slam = s.Slam, Speed = 27, Count = bolt ? s.Bolts : 1, Chip = bolt ? .12f : 0 };
    }
    /// <summary>A boss has no strings. Its moves are in `Bosses`.</summary>
    public static Kit For(Boss b, float might) => new(b.Name) { Pace = b.Pace, Might = might, Tough = 1 };
    void Weapon(Dictionary<string, Step> s, float light, float heavy)
    {
        Attack P(string path, float damage) { var a = Plain(s[path].Name, s[path], damage, Caster); return a with { Lead = a.Lead * Quick, Rest = a.Rest * Quick }; } Strings["L"] = P("L", light); Strings["LL"] = P("LL", light * 1.1f); Strings["LLL"] = P("LLL", light * 1.2f); Strings["H"] = P("H", heavy) with { Stun = .55f }; Strings["aL"] = P("aL", light) with { Stun = .40f }; Strings["aLL"] = P("aLL", light * 1.1f) with { Stun = .40f, Count = 1 };
        if (s.TryGetValue("aLLL", out var last)) Strings["aLLL"] = Plain(last.Name, last, light * 1.9f, Caster) with { Away = Caster ? 0 : 11, Up = Caster ? 0 : -9, Heavy = true, Count = Caster ? 3 : 1, Crush = 16 }; Strings["aH"] = P("aH", heavy * 1.15f) with { Up = 5.5f, Away = 5, Stun = .6f, High = 2.6f };
    }
    void End(string path, string spell, Way way, float lead, float rest, float damage, float reach, float arc, string[] clip, Func<Attack, Attack> more) => Strings[path] = more(new Attack(spell, way, lead, rest, damage, reach, arc, clip) { Spell = spell, Heavy = true, Crush = 20, Chip = .15f, Stun = .5f, Push = 6 });
    static Kit Make(string cls)
    {
        var k = new Kit(cls); switch (cls)
        {
            // Quick and close. Everything he has wants to be in your face.
            case "Warrior":
                k.Shield = true; k.Pace = 1.04f; k.Tough = 1.13f; k.Might = 1.07f; k.Weapon(Combos.Sword, 3.0f, 6.2f);
                k.End("LLL", "Heroic Strike", Way.Swing, .16f, .30f, 6.5f, 3.8f, 80, Two, a => a with { Push = 11, Stun = .52f, Lunge = 1 });
                k.End("LH", "Overpower", Way.Swing, .13f, .24f, 5, 3.7f, 95, One, a => a with { Up = 10.5f, Away = 1.6f, Lunge = 1 });
                k.End("LLH", "Thunder Clap", Way.Round, .30f, .34f, 7, 5.4f, 360, Stomp, a => a with { Up = 6.5f, Away = 5, High = 1.3f, Raised = true, Low = true });
                k.End("LLLH", "Mortal Strike", Way.Swing, .20f, .38f, 10.5f, 4.2f, 75, Two, a => a with { Up = 5.5f, Away = 15, Lunge = 2.6f, Crush = 30 });
                k.End("HH", "Slam", Way.Cone, .34f, .40f, 9, 6.2f, 70, Two, a => a with { Up = 7, Away = 4, High = 1.2f, Raised = true, Crush = 34, Low = true });
                k.End("S", "Shield Slam", Way.Swing, .11f, .30f, 5, 3.3f, 90, Bash, a => a with { Push = 13, Stun = .62f, Crush = 38, Lunge = 1.4f });
                k.End("T", "Heroic Throw", Way.Shot, .20f, .30f, 5.5f, 26, 0, Toss, a => a with { Speed = 25, Wide = .55f, Push = 5, Stun = .5f });
                k.End("M", "Charge", Way.Rush, .07f, .26f, 5, 17, 60, Bash, a => a with { Speed = 32, Push = 4, Stun = .60f }); break;
            // Slower and heavier. The hammer reaches further, and the light falls from above.
            case "Paladin":
                k.Pace = 1.0f; k.Tough = 1.16f; k.Might = 1.11f; k.Quick = .82f; k.Weapon(Combos.Greatsword, 3.7f, 7.4f);
                k.End("LLL", "Crusader Strike", Way.Swing, .19f, .32f, 7, 4, 90, Two, a => a with { Push = 11, Stun = .52f, Lunge = 1.2f });
                k.End("LH", "Exorcism", Way.Swing, .19f, .28f, 5.5f, 4.2f, 100, Two, a => a with { Up = 10.5f, Away = 1.5f, Lunge = 1 });
                k.End("LLH", "Holy Wrath", Way.Round, .32f, .36f, 7.5f, 5.8f, 360, Raise, a => a with { Up = 7.5f, Away = 5, High = 2.2f, Raised = true });
                k.End("LLLH", "Holy Shock", Way.Swing, .22f, .40f, 11, 4.6f, 80, Two, a => a with { Up = 5.5f, Away = 14, Lunge = 2.6f, Crush = 30 });
                k.End("HH", "Judgement", Way.Fall, .22f, .34f, 8.5f, 11, 0, Cast, a => a with { Delay = .20f, Wide = 1.7f, Up = 5, Away = 3, Crush = 30 });
                k.End("S", "Hammer of Justice", Way.Fall, .12f, .34f, 5.5f, 8, 0, Raise, a => a with { Delay = .28f, Wide = 1.6f, Stun = .95f, Push = 1, Crush = 40 });
                k.End("T", "Avenger's Shield", Way.Shot, .20f, .30f, 5.5f, 26, 0, Toss, a => a with { Speed = 26, Wide = .7f, Push = 5, Stun = .5f });
                k.End("M", "Pursuit of Justice", Way.Rush, .08f, .28f, 5, 16, 60, Bash, a => a with { Speed = 30, Push = 4, Stun = .60f }); break;
            // Shocks at every distance, and a wolf that leaps.
            case "Shaman":
                k.Shield = true; k.Pace = 1.02f; k.Tough = 1.105f; k.Might = 1.105f; k.Weapon(Combos.Sword, 3.0f, 6.2f);
                k.End("LLL", "Stormstrike", Way.Swing, .16f, .30f, 3.6f, 3.8f, 95, One, a => a with { Count = 2, Push = 9, Stun = .52f, Lunge = 1 });
                k.End("LH", "Earth Shock", Way.Swing, .14f, .24f, 5, 4.2f, 100, Cast, a => a with { Up = 10.5f, Away = 1.2f, Lunge = 1 });
                k.End("LLH", "Fire Nova Totem", Way.Round, .31f, .36f, 7, 5.8f, 360, Raise, a => a with { Up = 7, Away = 6, High = 2.4f, Raised = true });
                k.End("LLLH", "Lightning Bolt", Way.Fall, .20f, .36f, 10, 12, 0, Cast, a => a with { Delay = .06f, Wide = 1.9f, Up = 7, Away = 9, Crush = 28 });
                k.End("HH", "Flame Shock", Way.Fall, .22f, .34f, 8, 10, 0, Cast, a => a with { Delay = .16f, Wide = 1.7f, Up = 6, Away = 3, Crush = 30 });
                k.End("S", "Frost Shock", Way.Fall, .10f, .30f, 4.5f, 6, 0, Cast, a => a with { Delay = .08f, Wide = 1.5f, Stun = .85f, Push = 1, Crush = 34 });
                k.End("T", "Chain Lightning", Way.Shot, .22f, .30f, 5, 24, 0, Cast, a => a with { Speed = 44, Wide = .5f, Push = 4, Stun = .46f });
                k.End("M", "Ghost Wolf", Way.Rush, .07f, .26f, 5, 18, 60, Bash, a => a with { Speed = 32, Push = 4, Stun = .60f }); break;
            // Strong from afar. Close up the staff has to make room.
            case "Priest":
                k.Caster = true; k.Siege = 1.45f; k.Pace = 1.0f; k.Tough = .9f; k.Might = .9f; k.Weapon(Combos.Staff, 2.5f, 6);
                k.End("LLL", "Smite", Way.Fall, .16f, .30f, 5.5f, 24, 0, Cast, a => a with { Delay = .10f, Wide = 1.5f, Push = 7, Stun = .48f });
                k.End("LH", "Mind Blast", Way.Fall, .15f, .28f, 5, 16, 0, Cast, a => a with { Delay = .10f, Wide = 1.4f, Up = 10, Away = 1 });
                k.End("LLH", "Holy Nova", Way.Round, .30f, .36f, 7, 6, 360, Raise, a => a with { Up = 6.5f, Away = 9, High = 3, Raised = true });
                k.End("LLLH", "Holy Fire", Way.Shot, .24f, .40f, 9.5f, 28, 0, Cast, a => a with { Speed = 24, Wide = .8f, Up = 6.5f, Away = 9, Crush = 28 });
                k.End("HH", "Shadow Word: Death", Way.Swing, .24f, .38f, 9, 5.2f, 150, Two, a => a with { Up = 5.5f, Away = 10, Crush = 30 });
                k.End("S", "Psychic Scream", Way.Round, .13f, .34f, 4, 5, 360, Raise, a => a with { Push = 17, Stun = .72f, Crush = 38 });
                k.End("T", "Shadow Word: Pain", Way.Cone, .20f, .34f, 5.5f, 12, 46, Cast, a => a with { High = .9f, Low = true, Push = 3, Stun = .56f });
                k.End("M", "Fade", Way.Slip, .03f, .14f, 0, 10, 0, Cast, a => a with { Heavy = false }); break;
            // The quickest of all, and the thinnest skin. Two daggers and no manners.
            case "Rogue":
                k.Siege = 1.32f; k.Pace = 1.10f; k.Tough = .938f; k.Might = .957f; k.Weapon(Combos.Daggers, 2.5f, 5.6f);
                k.End("LLL", "Sinister Strike", Way.Swing, .13f, .26f, 3.1f, 3.5f, 95, Twice, a => a with { Count = 2, Gap = .09f, Push = 8, Stun = .50f, Lunge = 1.4f });
                k.End("LH", "Gouge", Way.Swing, .11f, .23f, 4.6f, 3.5f, 95, Kick, a => a with { Up = 10.5f, Away = 1.4f, Lunge = 1.2f });
                k.End("LLH", "Blade Flurry", Way.Round, .16f, .32f, 3.4f, 4.6f, 360, Whirl, a => a with { Count = 2, Gap = .14f, Up = 5.5f, Away = 4, High = 2 });
                k.End("LLLH", "Eviscerate", Way.Swing, .19f, .36f, 10, 3.9f, 80, Twice, a => a with { Up = 5.5f, Away = 13, Lunge = 3.2f, Crush = 28 });
                k.End("HH", "Ambush", Way.Swing, .24f, .34f, 9, 4.0f, 80, One, a => a with { Up = 6, Away = 5, Lunge = 3.4f, Crush = 30 });
                k.End("S", "Kidney Shot", Way.Swing, .09f, .28f, 4, 3.1f, 90, Bash, a => a with { Push = 3, Stun = .82f, Crush = 34, Lunge = 1.4f });
                k.End("T", "Deadly Throw", Way.Shot, .16f, .28f, 5, 26, 0, Toss, a => a with { Speed = 32, Wide = .5f, Push = 4, Stun = .5f });
                k.End("M", "Shadowstep", Way.Slip, .03f, .12f, 0, 13, 0, Cast, a => a with { Heavy = false }); break;
            // Arrows for whoever is far away, a kick and a trap for whoever is not.
            case "Hunter":
                k.Caster = true; k.Bow = true; k.Siege = 1.3f; k.Pace = 1.06f; k.Tough = .944f; k.Might = .944f; k.Weapon(Combos.Bow, 2.5f, 5.8f); foreach (string path in new[] { "L", "LL", "LLL", "aL", "aLL", "aLLL" }) k.Strings[path] = k.Strings[path] with { Speed = 36, Wide = .34f };
                k.End("LLL", "Arcane Shot", Way.Shot, .15f, .28f, 5.4f, 30, 0, Shoot, a => a with { Speed = 38, Wide = .45f, Push = 7, Stun = .48f });
                k.End("LH", "Raptor Strike", Way.Swing, .13f, .26f, 5, 4.2f, 110, Fist, a => a with { Up = 10.5f, Away = 1.6f, Lunge = 1.2f });
                k.End("LLH", "Explosive Trap", Way.Round, .30f, .36f, 7, 5.8f, 360, Stomp, a => a with { Up = 7, Away = 9, High = 2.4f, Raised = true });
                k.End("LLLH", "Aimed Shot", Way.Shot, .34f, .40f, 10.5f, 34, 0, Shoot, a => a with { Speed = 46, Wide = .5f, Up = 5.5f, Away = 14, Crush = 30 });
                k.End("HH", "Kill Command", Way.Fall, .20f, .36f, 8, 9, 0, Cast, a => a with { Delay = .18f, Wide = 1.8f, Up = 6, Away = 6, Crush = 30 });
                k.End("S", "Freezing Trap", Way.Round, .12f, .32f, 4, 4.6f, 360, Stomp, a => a with { Stun = .85f, Push = 1, High = 1.4f, Crush = 34, Low = true });
                k.End("T", "Serpent Sting", Way.Shot, .18f, .30f, 5.2f, 28, 0, Shoot, a => a with { Speed = 26, Wide = .6f, Push = 3, Stun = .56f });
                k.End("M", "Disengage", Way.Slip, .03f, .14f, 0, 10, 0, Cast, a => a with { Heavy = false, Back = true }); break;
            // Slow, dark and patient. What does not burn yet will burn soon.
            case "Warlock":
                k.Caster = true; k.Siege = 1.5f; k.Pace = .98f; k.Tough = .824f; k.Might = .772f; k.Weapon(Combos.Staff, 2.5f, 6);
                k.End("LLL", "Shadow Bolt", Way.Shot, .17f, .30f, 5.7f, 28, 0, Cast, a => a with { Speed = 24, Wide = .65f, Push = 7, Stun = .50f });
                k.End("LH", "Shadowburn", Way.Fall, .14f, .28f, 5, 15, 0, Cast, a => a with { Delay = .08f, Wide = 1.4f, Up = 10, Away = 1 });
                k.End("LLH", "Hellfire", Way.Round, .30f, .36f, 7.2f, 6, 360, Raise, a => a with { Up = 7, Away = 8, High = 2.6f, Raised = true });
                k.End("LLLH", "Soul Fire", Way.Shot, .30f, .42f, 11, 30, 0, Cast, a => a with { Speed = 20, Wide = .95f, Up = 7, Away = 10, Crush = 32 });
                k.End("HH", "Shadowfury", Way.Fall, .22f, .36f, 8, 13, 0, Raise, a => a with { Delay = .22f, Wide = 2.0f, Up = 6.5f, Away = 3, Crush = 30 });
                k.End("S", "Howl of Terror", Way.Round, .13f, .34f, 4, 5, 360, Raise, a => a with { Push = 16, Stun = .74f, Crush = 38 });
                k.End("T", "Death Coil", Way.Shot, .20f, .32f, 5.2f, 24, 0, Cast, a => a with { Speed = 22, Wide = .7f, Push = 9, Stun = .62f });
                k.End("M", "Summon Felsteed", Way.Rush, .08f, .28f, 4.6f, 16, 60, Bash, a => a with { Speed = 30, Push = 5, Stun = .56f }); break;
            // A paw, a claw and the moon. Good at every distance, best at none.
            case "Druid":
                k.Pace = 1.05f; k.Tough = 1.136f; k.Might = 1.104f; k.Weapon(Combos.Spear, 3.0f, 6.4f); foreach (string path in new[] { "L", "LL", "LLL", "H", "aL", "aLL", "aLLL" }) k.Strings[path] = k.Strings[path] with { Reach = 4.2f, Arc = Math.Max(90, k.Strings[path].Arc) };
                k.End("LLL", "Mangle", Way.Swing, .16f, .30f, 3.6f, 3.9f, 110, Two, a => a with { Count = 2, Gap = .12f, Push = 9, Stun = .52f, Lunge = 1.2f });
                k.End("LH", "Maul", Way.Swing, .15f, .26f, 5.2f, 3.9f, 110, Two, a => a with { Up = 10.5f, Away = 1.4f, Lunge = 1 });
                k.End("LLH", "Hurricane", Way.Round, .30f, .36f, 7, 5.8f, 360, Raise, a => a with { Up = 8, Away = 5, High = 2.6f, Raised = true });
                k.End("LLLH", "Starfire", Way.Fall, .22f, .38f, 10, 14, 0, Cast, a => a with { Delay = .10f, Wide = 1.9f, Up = 7, Away = 9, Crush = 28 });
                k.End("HH", "Swipe", Way.Cone, .28f, .38f, 8.6f, 5.8f, 100, Two, a => a with { Up = 6, Away = 7, High = 2, Crush = 32 });
                k.End("S", "Entangling Roots", Way.Fall, .10f, .30f, 4.2f, 7, 0, Cast, a => a with { Delay = .10f, Wide = 1.5f, Stun = .90f, Push = 0, Crush = 34 });
                k.End("T", "Wrath", Way.Shot, .18f, .30f, 5.2f, 26, 0, Cast, a => a with { Speed = 27, Wide = .6f, Push = 5, Stun = .48f });
                k.End("M", "Feral Charge", Way.Rush, .07f, .26f, 5, 17, 60, Bash, a => a with { Speed = 32, Push = 4, Stun = .60f }); break;
            case "Mage":
                k.Caster = true; k.Siege = 1.5f; k.Pace = 1.02f; k.Tough = .847f; k.Might = .857f; k.Weapon(Combos.Staff, 2.5f, 6);
                k.End("LLL", "Fireball", Way.Shot, .16f, .30f, 5.5f, 28, 0, Cast, a => a with { Speed = 25, Wide = .6f, Push = 7, Stun = .48f });
                k.End("LH", "Fire Blast", Way.Fall, .12f, .28f, 5, 15, 0, Cast, a => a with { Delay = .06f, Wide = 1.4f, Up = 10, Away = 1 });
                k.End("LLH", "Arcane Explosion", Way.Round, .30f, .36f, 7, 6, 360, Raise, a => a with { Up = 6.5f, Away = 9, High = 3, Raised = true });
                k.End("LLLH", "Pyroblast", Way.Shot, .28f, .42f, 10.5f, 30, 0, Cast, a => a with { Speed = 21, Wide = .9f, Up = 7, Away = 11, Crush = 30 });
                k.End("HH", "Dragon's Breath", Way.Cone, .22f, .38f, 8, 7.5f, 75, Cast, a => a with { Up = 5, Away = 8, Crush = 28 });
                k.End("S", "Frost Nova", Way.Round, .12f, .34f, 4, 5, 360, Raise, a => a with { Stun = .85f, Push = 1, High = 1.4f, Crush = 34, Low = true });
                k.End("T", "Cone of Cold", Way.Cone, .20f, .34f, 5.5f, 9, 65, Cast, a => a with { Push = 8, Stun = .54f });
                k.End("M", "Blink", Way.Slip, .03f, .14f, 0, 11, 0, Cast, a => a with { Heavy = false }); break;
        }
        k.Longer(); return k;
    }

    // ───────────── the longer ways ─────────────
    /// <summary>Light four times: many quick blows.</summary>
    void Flurry(string spell, int count, float each, string[] clip, Func<Attack, Attack>? more = null) => End("LLLL", spell, Way.Swing, .11f, .32f, each, 3.8f, 110, clip, a => (more ?? Same)(a with { Count = count, Gap = .10f, Push = 7, Stun = .46f, Lunge = 1.4f, Crush = 12 }));
    /// <summary>Light, heavy, heavy: down again with whoever was thrown up.</summary>
    void Spike(string spell, float damage, string[] clip, Func<Attack, Attack>? more = null) => End("LHH", spell, Way.Swing, .17f, .36f, damage, 4.2f, 120, clip, a => (more ?? Same)(a with { Up = -15, Away = 6, High = 5, Stun = .6f, Lunge = 1.4f, Crush = 26 }));
    /// <summary>Light, light, heavy, heavy: once more all around, and everybody is gone.</summary>
    void Clear(string spell, float damage, string[] clip, Func<Attack, Attack>? more = null) => End("LLHH", spell, Way.Round, .20f, .42f, damage, 6.2f, 360, clip, a => (more ?? Same)(a with { Up = 5, Away = 14, High = 4.5f, Crush = 28 }));
    /// <summary>Heavy, light: short, and whoever it meets stands still.</summary>
    void Stop(string spell, float damage, string[] clip, Func<Attack, Attack>? more = null) => End("HL", spell, Way.Swing, .10f, .24f, damage, 3.6f, 100, clip, a => (more ?? Same)(a with { Push = 2, Stun = .64f, Crush = 26, Lunge = 1.2f }));
    /// <summary>Heavy three times: slow, and no guard holds it.</summary>
    void Break(string spell, float damage, string[] clip, Func<Attack, Attack>? more = null) => End("HHH", spell, Way.Swing, .40f, .50f, damage, 4.8f, 110, clip, a => (more ?? Same)(a with { Up = 7, Away = 15, High = 5, Crush = 70, Lunge = 2.2f, Raised = true }));
    /// <summary>Towards them and heavy: a long step and a thrust.</summary>
    void Thrust(string spell, float damage, string[] clip, Func<Attack, Attack>? more = null) => End("F", spell, Way.Swing, .22f, .34f, damage, 4.6f, 60, clip, a => (more ?? Same)(a with { Push = 11, Stun = .54f, Crush = 26, Lunge = 3.6f }));
    /// <summary>Away from them and heavy: low, and it takes their feet away. A jump goes over it.</summary>
    void Trip(string spell, float damage, string[] clip, Func<Attack, Attack>? more = null) => End("B", spell, Way.Swing, .17f, .32f, damage, 4.4f, 170, clip, a => (more ?? Same)(a with { Up = 4.6f, Away = 3, High = .9f, Low = true, Crush = 22 }));
    /// <summary>In the air light, heavy: down with them.</summary>
    void Dive(string spell, float damage, string[] clip, Func<Attack, Attack>? more = null) => End("aLH", spell, Way.Swing, .12f, .30f, damage, 4.2f, 150, clip, a => (more ?? Same)(a with { Up = -16, Away = 7, High = 4, Stun = .6f, Crush = 24 }));
    static Attack Same(Attack a) => a; /// <summary>The same as something that flies, or that falls on them, for those who fight from afar.</summary>
    static Attack Fly(Attack a, float speed, float wide, float reach = 26) => a with { Way = Way.Shot, Speed = speed, Wide = wide, Reach = reach, Arc = 0, Lunge = 0 }; static Attack Drops(Attack a, float reach, float wide, float delay) => a with { Way = Way.Fall, Reach = reach, Wide = wide, Delay = delay, Arc = 0, Lunge = 0 };
    void Longer()
    {
        switch (Class)
        {
            case "Warrior": Flurry("Bloodthirst", 3, 2.3f, One); Spike("Execute", 6.5f, Two); Clear("Whirlwind", 6, Whirl); Stop("Pummel", 3.4f, Kick); Break("Cleave", 12, Two); Thrust("Devastate", 7, Stab); Trip("Hamstring", 5, One); Dive("Victory Rush", 5.6f, Two); break;
            case "Paladin": Flurry("Seal of Command", 2, 3.6f, Two); Spike("Hammer of Wrath", 7, Two); Clear("Consecration", 6.4f, Raise); Stop("Repentance", 3.6f, Bash); Break("Avenging Wrath", 13, Two); Thrust("Holy Shield", 7, Bash); Trip("Seal of Justice", 5.4f, Two); Dive("Seal of the Crusader", 6.2f, Two); break;
            case "Shaman": Flurry("Windfury Weapon", 3, 2.3f, One); Spike("Rockbiter Weapon", 6.5f, One); Clear("Magma Totem", 6.2f, Raise); Stop("Stoneclaw Totem", 3.4f, Cast); Break("Flametongue Weapon", 12, One); Thrust("Frostbrand Weapon", 7, Stab); Trip("Earthbind Totem", 5, Stomp, a => a with { Way = Way.Round, Reach = 5.2f }); Dive("Lightning Shield", 5.6f, One); break;
            case "Priest": Flurry("Mind Flay", 3, 2.0f, Cast, a => Fly(a, 34, .45f)); Spike("Vampiric Touch", 5.6f, Cast, a => Drops(a, 14, 1.5f, .06f)); Clear("Circle of Healing", 6, Raise); Stop("Starshards", 3.4f, Cast, a => Fly(a, 34, .5f, 18)); Break("Shadowfiend", 11, Raise, a => Drops(a, 13, 2.0f, .10f)); Thrust("Power Word: Shield", 5.6f, Two, a => a with { Push = 15 }); Trip("Devouring Plague", 5, Cast, a => a with { Way = Way.Cone, Reach = 8, Arc = 70 }); Dive("Chastise", 5.4f, Cast, a => Drops(a, 14, 1.6f, .04f)); break;
            case "Mage": Flurry("Arcane Missiles", 4, 1.6f, Cast, a => Fly(a, 34, .45f)); Spike("Flamestrike", 6, Raise, a => Drops(a, 14, 1.8f, .08f)); Clear("Blast Wave", 6.2f, Raise); Stop("Scorch", 3.6f, Cast, a => Fly(a, 38, .5f, 18)); Break("Combustion", 11.5f, Raise, a => Drops(a, 12, 2.1f, .10f)); Thrust("Ice Lance", 6, Cast, a => Fly(a, 48, .4f)); Trip("Ice Barrier", 4.6f, Raise, a => a with { Way = Way.Round, Reach = 4.8f, High = 2.2f, Low = false, Up = 4, Away = 12 }); Dive("Frostbolt", 5.4f, Cast, a => Fly(a, 34, .6f)); break;
            case "Rogue": Flurry("Mutilate", 4, 1.7f, Twice); Spike("Backstab", 6.4f, One); Clear("Slice and Dice", 2.4f, Whirl, a => a with { Count = 3, Gap = .12f }); Stop("Cheap Shot", 3.2f, Bash); Break("Envenom", 11.5f, Twice); Thrust("Riposte", 6.4f, Stab, a => a with { Lunge = 4.4f }); Trip("Rupture", 5, One); Dive("Ghostly Strike", 5.4f, Twice); break;
            case "Hunter": Flurry("Multi-Shot", 3, 2.1f, Shoot, a => Fly(a, 40, .4f)); Spike("Volley", 5.8f, Shoot, a => Drops(a, 16, 1.8f, .08f)); Clear("Immolation Trap", 6.2f, Stomp); Stop("Wing Clip", 3.6f, Fist); Break("Bestial Wrath", 11, Raise, a => a with { Way = Way.Cone, Reach = 10, Arc = 34 }); Thrust("Mongoose Bite", 6, Kick); Trip("Scatter Shot", 5, Shoot, a => a with { Way = Way.Cone, Reach = 6.5f, Arc = 70, High = 2.4f, Low = false, Up = 4, Away = 11 }); Dive("Steady Shot", 5.4f, Shoot, a => Fly(a, 42, .5f)); break;
            case "Warlock": Flurry("Incinerate", 2, 3.2f, Cast, a => Fly(a, 30, .55f)); Spike("Rain of Fire", 6, Raise, a => Drops(a, 14, 1.8f, .08f)); Clear("Seed of Corruption", 6.2f, Raise); Stop("Searing Pain", 3.6f, Cast, a => Fly(a, 38, .5f, 18)); Break("Conflagrate", 11.5f, Raise, a => Drops(a, 13, 2.0f, .10f)); Thrust("Drain Life", 5.4f, Cast, a => a with { Way = Way.Cone, Reach = 9, Arc = 40, Lunge = 0, Push = 2, Stun = .66f }); Trip("Curse of Agony", 5, Cast, a => a with { Way = Way.Cone, Reach = 8, Arc = 70 }); Dive("Immolate", 5.4f, Cast, a => Fly(a, 32, .6f)); break;
            case "Druid": Flurry("Rake", 3, 2.3f, Two); Spike("Moonfire", 6.2f, Cast, a => Drops(a, 12, 1.7f, .06f)); Clear("Barkskin", 6.2f, Raise); Stop("Bash", 3.6f, Bash); Break("Ferocious Bite", 12, Two); Thrust("Pounce", 6.6f, Two, a => a with { Lunge = 4.6f }); Trip("Cyclone", 5, Raise, a => a with { Way = Way.Round, Reach = 5, Up = 7 }); Dive("Shred", 5.6f, Two); break;
        }
    }
    /// <summary>For the page of moves: what the buttons lead to.</summary>
    public static readonly (string Path, string Buttons)[] Pages = [("LLL", "Light, light, light"), ("LH", "Light, heavy"), ("LLH", "Light, light, heavy"), ("LLLH", "Light, light, light, heavy"), ("HH", "Heavy, heavy"), ("S", "Guard and light"), ("T", "Guard and heavy"), ("M", "Rush"), ("F", "Towards them and heavy"), ("B", "Away from them and heavy"), ("LLLL", "Light four times"), ("LHH", "Light, heavy, heavy"), ("LLHH", "Light, light, heavy, heavy"), ("HL", "Heavy, light"), ("HHH", "Heavy three times"), ("aLH", "In the air light, heavy"), ("aH", "In the air heavy")];
}
