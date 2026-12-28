using Legends.Core;
namespace Legends.Duel;

/// <summary>How an attack reaches the other one. Swing: with the weapon. Round: all around. Shot: flies. Fall: comes down where the other one stood. Cone: along the ground before the hero. Rush: carries the hero there. Slip: at once somewhere else. Floor: the ground itself, only for bosses.</summary>
public enum Way { Swing, Round, Shot, Fall, Cone, Rush, Slip, Floor }

/// <summary>
/// One attack. `Lead` is the time until it arrives and `Rest` what comes after it. `Damage` counts in hundredths of a full bar.
/// `Stun`: how long whoever is struck cannot do anything. `Push`: how fast it shoves on the ground. `Up` and `Away`: how fast it throws into the air and back.
/// </summary>
public sealed record Attack(string Name, Way Way, float Lead, float Rest, float Damage, float Reach, float Arc, string[] Clip)
{
    public float Stun = .36f, Push = 3, Up, Away, Lunge, Speed = 30, Wide = .4f, Delay, High = 3, Hold; public int Count = 1; public float Gap = .1f; public bool Heavy, Slam, Raised, Low;
    /// <summary>What it takes out of a guard, and how much of the damage comes through one.</summary>
    public float Crush = 9, Chip; /// <summary>One of WoW's spells: its picture, its colour and its sound.</summary>
    public string? Spell; /// <summary>For bosses: what the ground does, what it is made of, and whether the body goes on walking meanwhile.</summary>
    public Patch[]? Ground; public School School; public bool Walks; public bool End => Spell is not null; public float Long => Lead + Rest;
}

/// <summary>Everything a class can do. The strings are those of the game this came from: light and heavy in a row, and one of WoW's spells at the end.</summary>
public sealed class Kit
{
    public readonly string Class; public readonly Dictionary<string, Attack> Strings = []; public float Pace = 1, Tough = 1, Might = 1, Quick = 1; /// <summary>How much harder it strikes something very large. Whoever fights from afar has fewer openings there than close up.</summary>
    public float Siege = 1; public bool Caster, Shield; public string[] Grab = ["AttackUnarmed", "Attack1H"];
    Kit(string cls) => Class = cls;
    static readonly Dictionary<string, Kit> all = []; public static readonly string[] Classes = ["Warrior", "Paladin", "Shaman", "Priest", "Mage"];
    public static Kit Of(string cls) { lock (all) return all.TryGetValue(cls, out var k) ? k : all[cls] = Make(cls); }

    static readonly string[] Two = ["Special2H", "Attack2H", "Attack1H"], One = ["Special1H", "Attack1H"], Bash = ["ShieldBash", "Attack1H"], Cast = ["SpellCastDirected", "SpellCast"], Raise = ["SpellCastOmni", "SpellCastArea", "SpellCast"], Toss = ["AttackThrown", "ShieldBash", "Attack1H"], Stomp = ["DragonStomp", "Special1H"], Kick = ["Kick", "ShieldBash", "Attack1H"];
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
                k.Shield = true; k.Pace = 1.04f; k.Tough = 1.10f; k.Might = 1.04f; k.Weapon(Combos.Sword, 3.0f, 6.2f);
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
                k.Pace = 1.0f; k.Tough = 1.15f; k.Might = 1.10f; k.Quick = .82f; k.Weapon(Combos.Greatsword, 3.7f, 7.4f);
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
                k.Shield = true; k.Pace = 1.02f; k.Tough = 1.09f; k.Might = 1.09f; k.Weapon(Combos.Sword, 3.0f, 6.2f);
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
                k.Caster = true; k.Siege = 1.45f; k.Pace = 1.0f; k.Tough = .90f; k.Might = .90f; k.Weapon(Combos.Staff, 2.5f, 6);
                k.End("LLL", "Smite", Way.Fall, .16f, .30f, 5.5f, 24, 0, Cast, a => a with { Delay = .10f, Wide = 1.5f, Push = 7, Stun = .48f });
                k.End("LH", "Mind Blast", Way.Fall, .15f, .28f, 5, 16, 0, Cast, a => a with { Delay = .10f, Wide = 1.4f, Up = 10, Away = 1 });
                k.End("LLH", "Holy Nova", Way.Round, .30f, .36f, 7, 6, 360, Raise, a => a with { Up = 6.5f, Away = 9, High = 3, Raised = true });
                k.End("LLLH", "Holy Fire", Way.Shot, .24f, .40f, 9.5f, 28, 0, Cast, a => a with { Speed = 24, Wide = .8f, Up = 6.5f, Away = 9, Crush = 28 });
                k.End("HH", "Shadow Word: Death", Way.Swing, .24f, .38f, 9, 5.2f, 150, Two, a => a with { Up = 5.5f, Away = 10, Crush = 30 });
                k.End("S", "Psychic Scream", Way.Round, .13f, .34f, 4, 5, 360, Raise, a => a with { Push = 17, Stun = .72f, Crush = 38 });
                k.End("T", "Shadow Word: Pain", Way.Cone, .20f, .34f, 5.5f, 12, 46, Cast, a => a with { High = .9f, Low = true, Push = 3, Stun = .56f });
                k.End("M", "Fade", Way.Slip, .03f, .14f, 0, 10, 0, Cast, a => a with { Heavy = false }); break;
            default:
                k.Caster = true; k.Siege = 1.5f; k.Pace = 1.02f; k.Tough = .85f; k.Might = .86f; k.Weapon(Combos.Staff, 2.5f, 6);
                k.End("LLL", "Fireball", Way.Shot, .16f, .30f, 5.5f, 28, 0, Cast, a => a with { Speed = 25, Wide = .6f, Push = 7, Stun = .48f });
                k.End("LH", "Fire Blast", Way.Fall, .12f, .28f, 5, 15, 0, Cast, a => a with { Delay = .06f, Wide = 1.4f, Up = 10, Away = 1 });
                k.End("LLH", "Arcane Explosion", Way.Round, .30f, .36f, 7, 6, 360, Raise, a => a with { Up = 6.5f, Away = 9, High = 3, Raised = true });
                k.End("LLLH", "Pyroblast", Way.Shot, .28f, .42f, 10.5f, 30, 0, Cast, a => a with { Speed = 21, Wide = .9f, Up = 7, Away = 11, Crush = 30 });
                k.End("HH", "Dragon's Breath", Way.Cone, .22f, .38f, 8, 7.5f, 75, Cast, a => a with { Up = 5, Away = 8, Crush = 28 });
                k.End("S", "Frost Nova", Way.Round, .12f, .34f, 4, 5, 360, Raise, a => a with { Stun = .85f, Push = 1, High = 1.4f, Crush = 34, Low = true });
                k.End("T", "Cone of Cold", Way.Cone, .20f, .34f, 5.5f, 9, 65, Cast, a => a with { Push = 8, Stun = .54f });
                k.End("M", "Blink", Way.Slip, .03f, .14f, 0, 11, 0, Cast, a => a with { Heavy = false }); break;
        }
        return k;
    }
    /// <summary>For the page of moves: what the buttons lead to.</summary>
    public static readonly (string Path, string Buttons)[] Pages = [("LLL", "Light, light, light"), ("LH", "Light, heavy"), ("LLH", "Light, light, heavy"), ("LLLH", "Light, light, light, heavy"), ("HH", "Heavy, heavy"), ("S", "Guard and light"), ("T", "Guard and heavy"), ("M", "Rush"), ("aH", "Heavy in the air")];
}
