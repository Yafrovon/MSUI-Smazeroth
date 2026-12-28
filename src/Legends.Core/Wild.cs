namespace Legends.Core;

/// <summary>What the database says about a creature, as tools/zone.py wrote it.</summary>
public sealed record Creature(string side, string name, string? sub, int[] displays, int rank, int low, int high, float health, float[] damage, float swing, float run, float walk, float sight, int type, int family, int faction, int npc, int unit, string[] held, float scale, int loot, int[] gold, int cls, int spells, int vendor, int extra, bool fly)
{
    public bool Elite => rank is 1 or 2 or 4; public bool Vendor => (npc & 128) != 0; public bool Giver => (npc & 2) != 0; public bool Flight => (npc & 8192) != 0; public bool Inn => (npc & 65536) != 0; public bool Trainer => (npc & 16) != 0; public bool Smith => (npc & 4096) != 0; public bool Talks => npc != 0;
}

/// <summary>
/// How everybody in the open country fights. WoW gives most of them one blow and one spell; here each kind gets a way of fighting from what it is and what it holds, so that a group is always a mixture. Named ones get one move more and fight like small bosses.
/// </summary>
public static class Wild
{
    static readonly string[] One = ["Attack1H", "AttackUnarmed"], Pierce = ["Attack1HPierce", "Attack1H", "AttackUnarmed"], Off = ["AttackOff", "AttackUnarmed", "Attack1H"], Two = ["Attack2H", "Attack1H", "AttackUnarmed"], Big = ["Special2H", "Attack2H", "Special1H", "Attack1H", "AttackUnarmed"], Bite = ["AttackUnarmed", "Attack1H"], Shoot = ["AttackBow", "AttackRifle", "AttackThrown", "AttackUnarmed"], Hand = ["SpellCastDirected", "SpellCast", "AttackUnarmed"], Sky = ["SpellCastOmni", "SpellCastArea", "SpellCastDirected", "SpellCast", "AttackUnarmed"], Roar = ["BattleRoar", "EmoteRoar", "EmoteShout", "SpellCast", "AttackUnarmed"], Hop = ["JumpStart", "Jump", "AttackUnarmed"], Kick = ["Kick", "ShieldBash", "AttackUnarmed"], Stand = ["ShieldBlock", "Parry1H", "ReadyUnarmed", "Stand"];
    // ───────────── single moves ─────────────
    static Move Hit(string n, float power = .85f, float tell = .45f, float rest = .55f, string[]? clip = null) => new(n, Way.Swing, power, 0, 3.4f, tell, rest, 0, clip ?? One);
    static Move Smash(string n, float wait = 7, float power = 1.8f) => new(n, Way.Swing, power, 0, 4, .85f, .95f, wait, Big) { Reach = 4.2f, Arc = 75, Heavy = true, Push = 2.5f };
    static Move Bolt(string n, School s, string look, float power = .95f, float speed = 17) => new(n, Way.Bolt, power, 4, 26, Tune.InstantTell, 1.25f, 0, Hand) { School = s, Speed = speed, Fx = look };
    static Move Pool(string n, School s, float wait = 9, float radius = 4) => new(n, Way.Rain, .55f, 4, 26, .45f, 1.2f, wait, Sky) { School = s, Radius = radius, Delay = .95f, Lasts = 3.4f };
    static Move Burst(string n, School s, float wait = 9, float radius = 5.5f, float power = 1.1f, float tell = .7f) => new(n, Way.Ring, power, 0, 5, tell, .8f, wait, Sky) { School = s, Radius = radius, Delay = 0 };
    static Move Jump(string n, float wait = 6, float power = 1.15f) => new(n, Way.Leap, power, 5, 13, .4f, .75f, wait, Hop) { Radius = 2.4f, Speed = 16 };
    static Move Run(string n, float wait = 8, float power = 1.1f, float far = 13) => new(n, Way.Rush, power, 5, far, .6f, .9f, wait, Big) { Heavy = true, Reach = 2.6f, Speed = 19, Push = 4 };
    static Move Rage(float below = .4f) => new Move("Enrage", Way.Buff, 0, 0, 40, .5f, .3f, 99, Roar) { Below = below, Once = true, Lasts = 30, School = School.Fire };
    static Move Mend(float power = .22f) => new Move("Heal", Way.Heal, power, 0, 40, 1.6f, .7f, 9, Sky) { Slow = true, School = School.Holy };
    static Move Shot(string n = "Shoot") => new(n, Way.Bolt, .75f, 5, 28, .42f, 1, 0, Shoot) { Speed = 25 }; static Move Fan(string n, int count, float wait = 8) => new(n, Way.Bolt, .7f, 4, 22, .45f, 1, wait, Shoot) { Count = count, Spread = 14, Speed = 22 };
    static readonly Move Poke = new Move("Staff", Way.Swing, .6f, 0, 3, .4f, .8f, 3, One) { Push = 2 };

    // ───────────── ways of fighting ─────────────
    static Breed B(Creature c, float keep, float pace, params Move[] m) => new(c.name, keep, m) { Pace = pace };
    static Breed Shy(Creature c, params Move[] m) => B(c, 14, 6, [.. m, Poke]) with { Shy = true };
    static bool Is(Creature c, params string[] words) => words.Any(w => c.name.Contains(w, StringComparison.OrdinalIgnoreCase));
    /// <summary>`held`: the kinds of weapon in both hands, by WoW's slot numbers: 13 one-handed, 14 shield, 17 two-handed, 15 and 26 for shooting.</summary>
    public static Breed For(int id, Creature c, int[] held, bool only)
    {
        if (Breeds.All.TryGetValue(id, out var own)) return own; var b = Pick(c, held); b = b with { Beast = c.type == 1, Stout = b.Stout || c.rank == 1 && c.type is 5 or 9, Sight = c.high >= 70 && c.rank > 0 ? 20 : Math.Clamp(c.sight > 0 ? c.sight * .75f : 15, 11, 17) };
        // Somebody there is only one of, with a name of his own, is meant to be remembered.
        if (only && (c.rank > 0 || Named(c)) && c.type is not (8 or 10)) b = b with { Boss = true, Small = true, Moves = [.. b.Moves, .. Extra(c, b, id)], Pace = Math.Max(5.8f, b.Pace) }; return b;
    }
    static bool Named(Creature c) => c.name.Contains(' ') ? !Is(c, "Shattered Hand", "Bonechewer", "Bleeding Hollow", "Hellfire", "Fel ", "Razorthorn", "Kil'Jaeden") : true;
    static IEnumerable<Move> Extra(Creature c, Breed b, int id)
    {
        // Each of them also has the floor do one thing, always the same one, smaller than in a dungeon.
        var first = b.Moves[0]; yield return new Move("Floor", Way.Floor, .8f, 0, b.Keep > 0 ? 26 : 13, .8f, 1, 15, b.Keep > 0 ? Sky : Roar) { Name = b.Keep > 0 ? "Turning beams" : (id % 3) switch { 0 => "Shock wave", 1 => "Split ground", _ => "Ring of fire" }, School = b.Keep > 0 ? first.School == School.Steel ? School.Shadow : first.School : id % 3 == 2 ? School.Fire : School.Steel, Fx = b.Keep > 0 ? first.Fx : id % 3 == 2 ? "Flame Breath" : null, Heavy = true, Below = .9f, Stir = b.Keep > 0 ? 5.6f : 0, Ground = b.Keep > 0 ? Grounds.Wheel(2, id % 2 == 0 ? .5f : -.5f, 4) : (id % 3) switch { 0 => Grounds.Shock(1, 13), 1 => Grounds.Split(3, 40), _ => [new Patch(Figure.Ring, 13) { Inner = 5, Warn = 1.5f, Lasts = 1.2f }] } };
        bool magic = b.Keep > 0; if (magic) { yield return Burst("Shadow Nova", School.Shadow, 11, 7, 1.4f, .95f) with { Far = 9, Unblockable = true }; yield return new Move("Volley", Way.Bolt, .8f, 4, 26, .8f, 1.1f, 9, Sky) { Count = 5, Spread = 16, School = b.Moves[0].School, Fx = b.Moves[0].Fx, Speed = 14 }; }
        else { yield return new Move("War Stomp", Way.Ring, 1.2f, 0, 6, .9f, .9f, 10, Roar) { Radius = 7, Delay = 0, Unblockable = true, Heavy = true, Stun = .6f }; yield return Run("Charge", 9, 1.4f, 20) with { Tell = .75f }; }
        yield return Rage(.35f);
    }
    static Breed Pick(Creature c, int[] held)
    {
        int main = held.FirstOrDefault(), other = held.Skip(1).FirstOrDefault(); bool two = main == 17, shield = held.Contains(14), dual = main is 13 or 21 && other is 13 or 21 or 22, bow = held.Any(h => h is 15 or 26 or 25);
        if (Is(c, "Fel Reaver") && !Is(c, "Sentry")) return new(c.name, 0, [new("Stomp", Way.Ring, 2.2f, 0, 9, 1.1f, .9f, 0, Roar) { Radius = 9, Delay = 0, Heavy = true, Unblockable = true, Push = 7 }, new Move("Fist", Way.Swing, 2.6f, 0, 8, 1, .9f, 2, Big) { Reach = 9, Arc = 90, Heavy = true, Unblockable = true, Push = 8 }]) { Pace = 7.4f, Boss = true };
        if (Is(c, "Cannon", "Eye of Grillok")) return B(c, 60, 0, new Move("Fel Fire", Way.Bolt, 1.1f, 0, 42, .9f, 1.6f, 0, Hand) { School = School.Fire, Fx = "Fireball", Speed = 15, Radius = 1.2f }) with { Stout = true };
        if (Is(c, "Crust Burster", "Tunneler", "Razorsaw")) return B(c, 60, 0, new Move("Bite", Way.Swing, 1.2f, 0, 4.6f, .5f, .7f, 0, Bite) { Reach = 5, Arc = 120 }, new Move("Acid Spit", Way.Bolt, .8f, 4, 24, .5f, 1.3f, 0, Bite) { School = School.Nature, Fx = "Poison Bolt", Speed = 14 }, new Move("Dust Cloud", Way.Ring, .9f, 0, 6, .7f, .9f, 8, Bite) { Radius = 6.5f, Delay = 0, School = School.Nature, Chill = .5f, ChillTime = 3 }) with { Stout = true };
        if (Is(c, "Colossus", "Infernal", "Mekthorg")) return B(c, 0, 4.6f, Hit("Fist", 1.1f, .6f, .7f, Bite), Smash("Stone Fist", 6), new Move("Ground Slam", Way.Ring, 1.3f, 0, 6, .95f, .9f, 8, Bite) { Radius = 7, Delay = 0, Heavy = true, Push = 4 }, new Move("Throw Rock", Way.Rain, 1.2f, 8, 26, .8f, 1.2f, 9, Bite) { Radius = 3.4f, Delay = 1, School = School.Fire }) with { Stout = true };
        if (Is(c, "Rot", "Oozeling", "Ooze")) return B(c, 0, 4.4f, Hit("Slime", .8f, .5f, .6f, Bite), new Move("Hop", Way.Leap, 1, 3, 11, .5f, .8f, 5, Bite) { Radius = 2.6f, Speed = 13 }, Burst("Acid Burst", School.Nature, 9, 4.5f, .9f, .8f));
        if (Is(c, "Voidwalker", "Voidcaller", "Fel Spark", "Z'kral", "Urga'zz")) return c.cls == 2 && Is(c, "caller") ? Shy(c, Bolt("Shadow Bolt", School.Shadow, "Shadow Bolt"), Pool("Void Rift", School.Shadow, 8, 4.5f), Burst("Consume", School.Shadow, 10)) : B(c, 0, 5.6f, Hit("Void Strike", .95f, .48f, .5f, Bite), Burst("Consuming Shadows", School.Shadow, 9, 5), new Move("Grasp", Way.Bolt, .5f, 7, 20, .5f, .9f, 9, Hand) { School = School.Shadow, Fx = "Shadow Bolt", Chill = .55f, ChillTime = 3, Speed = 14 });
        if (Is(c, "Imp", "Sprite")) return Shy(c, Bolt("Firebolt", School.Fire, "Firebolt", .6f, 19) with { Rest = .8f }, new Move("Double Firebolt", Way.Bolt, .55f, 4, 22, .5f, .9f, 6, Hand) { School = School.Fire, Fx = "Firebolt", Count = 2, Spread = 10, Speed = 18 }) with { Pace = 7 };
        if (Is(c, "Netherhound", "Felhound", "Fulgorge")) return B(c, 0, 7.6f, Hit("Bite", .85f, .34f, .5f, Bite), Jump("Pounce", 6), new Move("Mana Bite", Way.Swing, 1.2f, 0, 3.2f, .6f, .7f, 8, Bite) { School = School.Shadow, Heavy = true });
        if (Is(c, "Terrorfiend", "whisperer", "Dread", "Doomspeaker", "Arazzius", "Tactician", "Warbringer Arix")) return B(c, 0, 5.8f, Hit("Claw", 1, .48f, .4f, Bite) with { Then = "Second claw" }, new Move("Second claw", Way.Swing, 1.1f, 99, 99, .35f, .7f, 0, Off), new Move("Carrion Swarm", Way.Bolt, .7f, 3, 18, .7f, 1, 8, Hand) { School = School.Shadow, Fx = "Shadow Bolt", Count = 5, Spread = 11, Speed = 13 }, new Move("Fear", Way.Bolt, .1f, 3, 15, .7f, 1, 14, Sky) { School = School.Shadow, Speed = 9, Stun = 1.1f, Radius = 1.1f }) with { Stout = c.scale >= 1 && c.rank > 0 };
        if (Is(c, "Sister", "Maiden", "Mistress", "Shi'aziv")) return B(c, 0, 6.6f, Hit("Lash", .85f, .42f, .45f) with { Reach = 4.8f, Far = 4.6f }, new Move("Lash of Pain", Way.Swing, 1.4f, 0, 5, .7f, .8f, 6, Two) { Reach = 5.4f, Arc = 60, School = School.Shadow, Heavy = true }, new Move("Soothing Kiss", Way.Bolt, .1f, 4, 16, .6f, 1, 13, Hand) { School = School.Shadow, Fx = "Fear", Speed = 10, Stun = 1.2f });
        if (Is(c, "Gan'arg")) return B(c, 0, 6.2f, Hit("Wrench", .7f, .38f, .45f), new Move("Fel Bomb", Way.Rain, 1.1f, 5, 18, .5f, 1, 6, Shoot) { School = School.Fire, Radius = 3.2f, Delay = 1.1f });
        if (Is(c, "Mo'arg", "Terrorguard", "Forgefiend", "Overseer")) return B(c, 0, 4.8f, Hit("Claw", 1.1f, .55f, .6f, Bite), Smash("Hook", 7), new Move("Fel Flame", Way.Bolt, .5f, 2, 12, .7f, 1, 7, Hand) { School = School.Fire, Fx = "Firebolt", Count = 7, Spread = 9, Speed = 13 }) with { Stout = true };
        if (Is(c, "Felguard", "Wrathguard", "Legionnaire", "Fel Soldier", "Wrath Master", "Wrath Herald", "Fel Handler", "Taskmaster", "Commander Gorax", "Pit Commander", "Warbringer", "Yalqiz", "Arzeth")) return dual ? B(c, 0, 6, Hit("Slash", .8f, .45f, .12f) with { Then = "Cross slash" }, new Move("Cross slash", Way.Swing, .9f, 99, 99, .3f, .7f, 0, Off), Run("Intercept", 9), Smash("Whirl", 8, 1.5f) with { Arc = 360, Reach = 4.4f }) : B(c, 0, 5.8f, Hit("Cleave", 1.05f, .58f, .65f, Two) with { Reach = 4.2f, Arc = 130 }, Smash("Mortal Cleave", 7), Run("Intercept", 9)) with { Stout = c.rank > 0 || Is(c, "Felguard") };
        if (Is(c, "Helboar", "Boar", "Razorfang Ravager") || c.family == 5) return B(c, 0, 7, Hit("Gore", .9f, .40f, .6f, Bite), Run("Boar Charge", 6, 1.1f) with { Clip = Bite, Tell = .55f, Heavy = !Is(c, "Starving") });
        if (Is(c, "Hatchling", "Skitterer", "Whelp")) return Is(c, "Stonescythe") ? B(c, 0, 7, Hit("Claw", .8f, .40f, .45f, Bite), Jump("Leap", 6)) : B(c, 0, 7.8f, Hit("Snap", .65f, .32f, .45f, Bite), Jump("Pounce", 7, .9f));
        if (Is(c, "Ravager", "Worg", "Ripp", "Feng", "Alpha", "Ambusher", "Blacktalon", "Flayer")) return B(c, 0, 7.4f, Hit("Claw", .85f, .36f, .10f, Bite) with { Then = "Tear" }, new Move("Tear", Way.Swing, .9f, 99, 99, .26f, .6f, 0, Bite), Jump("Pounce", 5.5f, 1.25f), Rage(.3f));
        if (Is(c, "Venomspitter")) return B(c, 11, 6.6f, new Move("Venom Spit", Way.Bolt, .85f, 3, 22, .42f, 1.1f, 0, Bite) { School = School.Nature, Fx = "Poison Bolt", Speed = 16 }, Hit("Snap", .8f, .36f, .5f, Bite)) with { Shy = true };
        if (Is(c, "Buzzard", "Vulture", "Swooper", "Matriarch", "Kaliri", "Bat", "Hawk") || c.fly) return B(c, 0, 7.6f, Hit("Peck", .7f, .34f, .5f, Bite), Jump("Dive", 5, 1.2f) with { Far = 16, Speed = 20 });
        if (Is(c, "Talonguard", "Avruu", "Talonite", "Wing Guard")) return Is(c, "Avruu") ? Shy(c, Bolt("Shadow Bolt", School.Shadow, "Shadow Bolt"), Pool("Dark Feathers", School.Shadow), Jump("Dive", 9) with { Far = 18 }) : B(c, 0, 6.6f, Hit("Talon", .8f, .40f, .12f) with { Then = "Talon back" }, new Move("Talon back", Way.Swing, .8f, 99, 99, .28f, .6f, 0, Off), new Move("Feathers", Way.Bolt, .55f, 5, 17, .45f, .9f, 7, Shoot) { Count = 3, Spread = 12, Speed = 21 });
        if (Is(c, "Windwalker")) return Shy(c, Bolt("Lightning Bolt", School.Nature, "Lightning Bolt", .9f, 22), Mend(), Burst("Gust", School.Nature, 10, 5) with { Push = 7, Power = .5f });
        if (Is(c, "Grenadier", "Sapper", "Raider")) return Is(c, "Raider") ? B(c, 0, 7.4f, Hit("Axe", .95f, .45f, .5f), Run("Ride Down", 7)) : B(c, 12, 6, new Move("Grenade", Way.Rain, 1, 4, 22, .5f, 1.4f, 0, Shoot) { School = School.Fire, Radius = 3.2f, Delay = 1 }, Hit("Kick", .6f, .4f, .7f, Kick) with { Push = 4 }) with { Shy = true };
        if (Is(c, "Shaman", "Geomancer", "Grillok")) return Shy(c, Is(c, "Geomancer") ? new Move("Throw Rock", Way.Bolt, 1, 4, 24, .5f, 1.2f, 0, Shoot) { Fx = "Throw Rock", Speed = 18 } : Bolt("Lightning Bolt", School.Nature, "Lightning Bolt", .95f, 22), Pool("Bloodlust Totem", School.Fire, 10), Mend());
        if (Is(c, "Necrolyte", "Evoker", "Warlock", "Tormentor", "Neophyte", "Caster", "Initiate", "Doom", "Kazzak", "Tagar")) return Is(c, "Evoker") ? Shy(c, Bolt("Scorch", School.Fire, "Scorch"), Pool("Rain of Fire", School.Fire, 9, 4.4f)) : Is(c, "Tormentor") ? B(c, 0, 6, Hit("Whip", .9f, .45f, .5f) with { Reach = 4.6f, Far = 4.4f }, Bolt("Shadow Bolt", School.Shadow, "Shadow Bolt", .8f) with { Wait = 5 }) : Shy(c, Bolt("Shadow Bolt", School.Shadow, "Shadow Bolt"), Is(c, "Necrolyte") ? Mend(.18f) : new Move("Fear", Way.Bolt, .1f, 3, 16, .5f, 1, 14, Sky) { School = School.Shadow, Speed = 9, Stun = 1.1f, Radius = 1.1f });
        if (Is(c, "Sorcerer", "Xintor", "Magister", "Mage")) return Shy(c, Bolt("Frostbolt", School.Frost, "Frostbolt", .9f, 20) with { Chill = .35f, ChillTime = 2.5f }, Burst("Frost Nova", School.Frost, 11, 6, .7f, .55f) with { Chill = .6f, ChillTime = 3 });
        if (bow || Is(c, "Archer", "Hunter", "Marksman")) return Shy(c, Shot(), Fan("Multi-Shot", 3));
        if (Is(c, "Captain", "Morkh", "Nekrogg", "Zurok", "Kruush", "Thalvos")) return B(c, 0, 6, Hit("Strike", .95f, .45f, .12f) with { Then = "Backswing" }, new Move("Backswing", Way.Swing, .95f, 99, 99, .32f, .65f, 0, Pierce), Smash("Heavy Strike", 6), new Move("Battle Shout", Way.Buff, 0, 0, 30, .6f, .5f, 18, Roar) { Lasts = 10 });
        if (Is(c, "Berserker", "Mutant", "Brute")) return B(c, 0, 6.8f, Hit("Wild Swing", .9f, .40f, .10f, Two) with { Then = "Wild Backswing" }, new Move("Wild Backswing", Way.Swing, .95f, 99, 99, .30f, .55f, 0, Off), Jump("Leaping Blow", 7, 1.3f) with { Heavy = true, Radius = 2.8f }, Rage(.5f));
        if (Is(c, "Knight", "Rider", "Cavalry")) return B(c, 0, 7, Hit("Lance", 1, .5f, .55f, Two), Run("Ride Down", 7, 1.3f, 17));
        if (shield) return B(c, 0, 5.8f, Hit("Strike", .85f, .45f, .5f), new Move("Shield Bash", Way.Swing, .7f, 0, 3.2f, .5f, .7f, 8, Kick) { Stun = .6f, Heavy = true, Arc = 70 }, new Move("Shield Wall", Way.Guard, 0, 0, 6, .3f, 1.5f, 11, Stand));
        if (two) return B(c, 0, 5.8f, Hit("Chop", 1.05f, .58f, .6f, Two) with { Reach = 4, Arc = 120 }, Smash("Mortal Strike", 7)); if (dual) return B(c, 0, 6.6f, Hit("Slash", .65f, .40f, .10f) with { Then = "Second slash" }, new Move("Second slash", Way.Swing, .65f, 99, 99, .24f, .6f, 0, Off), Jump("Leap", 8));
        if (c.cls is 2 or 8 && c.type is 3 or 6 or 7) return Shy(c, Bolt("Shadow Bolt", School.Shadow, "Shadow Bolt"), Pool("Dark Ground", School.Shadow));
        if (c.type == 1) return B(c, 0, 7, Hit("Bite", .85f, .36f, .5f, Bite), Jump("Pounce", 6)); return B(c, 0, 6, Hit("Strike", .85f, .45f, .5f), Hit("Chop", .9f, .45f, .5f, Pierce) with { Wait = 2 }, new Move("Kick", Way.Swing, .6f, 0, 3, .5f, .6f, 8, Kick) { Push = 5, Heavy = true, Arc = 70 });
    }

    /// <summary>
    /// Health and damage for one hero instead of a group. An enemy grows with the hero, but only two levels above what WoW gave it, so that old ground becomes easier and never empty.
    /// </summary>
    public static (int Level, float Health, float Damage) Strength(Creature c, Breed b, int hero, bool dungeon)
    {
        int real = (c.low + c.high + 1) / 2, level = Math.Clamp(hero, c.low, c.high + 2); float grow = 1 + (level - real) * .05f, d = (c.damage[0] + c.damage[1]) / 2;
        // A few have three times the damage of their comrades in the database. Nobody would see why.
        if (dungeon && !b.Boss) d = Math.Min(d, 860);
        if (dungeon) return (level, c.health * grow * (b.Boss ? Tune.BossHealth * b.Sturdy : b.Beast ? Tune.BeastHealth : Tune.FoeHealth), d * grow * Tune.FoeDamage * (b.Beast ? Tune.BeastDamage : 1) * b.Strong);
        bool great = b.Boss && !b.Small;
        // A few carry numbers that were only ever meant for fights among themselves, such as the demons before the portal. They are brought back to what their level does.
        if (!great) { d = c.rank > 0 ? Math.Clamp(d, 150, 260 + Math.Max(0, level - 63) * 40) : Math.Clamp(d, 70, 165); } float sturdy = great || c.rank > 0 ? c.health : Math.Clamp(c.health, 2200, 6600); float health = great ? .5f : b.Boss ? (c.rank > 0 ? .30f : 1.1f) * Tune.ProudHealth : c.rank > 0 ? .24f * Tune.ProudHealth : Tune.WildHealth, damage = c.rank > 0 ? Tune.ProudDamage : b.Boss ? 2.5f : Tune.WildDamage; return (level, sturdy * grow * health, d * grow * damage * (b.Small ? 1.15f : 1) * (great ? 1 : 1 + Math.Max(0, hero - 60) * Tune.Harder));
    }
}
