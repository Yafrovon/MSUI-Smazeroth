using Legends.Core;
namespace Legends.Duel;

/// <summary>What the bosses do. Each fight is built around what its boss is known for in the game, told with blows one can see coming and with the floor.</summary>
public static partial class Bosses
{
    // ───── the words the fights are written in ─────
    /// <summary>An ordinary blow, near by.</summary>
    static Feat Cut(string name, float damage, float reach, float arc, float wait = .5f, string? then = null, float lead = .55f, float rest = .55f, string[]? clip = null) => new(Hit(name, Way.Swing, lead, then is null ? rest : .18f, damage, reach, arc, clip ?? Chop), 0, 2.8f, wait) { Weight = 2, Then = then };
    /// <summary>What follows at once.</summary>
    static Feat And(string name, float damage, float reach, float arc, string? then = null, float lead = .40f, float rest = .6f, string[]? clip = null) => new(Hit(name, Way.Swing, damage > 12 ? MathF.Max(lead, .46f) : lead, then is null ? rest : .16f, damage, reach, arc, clip ?? Back), 0, 12, 0) { Follow = true, Then = then };
    /// <summary>One heavy blow straight ahead.</summary>
    static Feat Smash(string name, float damage, float reach, float arc, float wait, float lead = .85f, float rest = .75f, string[]? clip = null) => new(Hit(name, Way.Cone, lead, rest, damage, reach, arc, clip ?? Great) with { Up = 7, Away = 7, Low = true, Crush = 60 }, 0, reach - 2, wait) { Weight = 1.3f };
    /// <summary>All around, low: one jumps.</summary>
    static Feat Stamp(string name, float damage, float reach, float wait, float lead = .75f, School of = School.Steel) => new(Hit(name, Way.Round, lead, .75f, damage, reach, 360, Stomp) with { Up = 6, Away = 10, High = 1.2f, Low = true, School = of }, 0, reach - 2, wait) { Weight = 1.4f };
    static Feat Rush(string name, float damage, float wait, float speed = 25, float near = 3.5f, float reach = 20, string? then = null, float lead = .8f) => new(Hit(name, Way.Rush, lead, then is null ? .8f : .3f, damage, reach, 60, Great) with { Speed = speed, Up = 6, Away = 10 }, near, 40, wait) { Weight = 2, Then = then };
    static Feat Whirl(string name, float damage, float reach, int count, float wait, float gap = .4f) => new(Hit(name, Way.Round, 1.0f, 1.6f, damage, reach, 360, Spin) with { Count = count, Gap = gap, Walks = true, Up = 5, Away = 9 }, 0, 10, wait) { Weight = 2 };
    static Feat Volley(string name, School of, string spell, float damage, int count, float wait, float speed = 20, float wide = .8f, float homes = 0, float near = 4, float gap = .22f) => new(Hit(name, Way.Shot, .55f, .5f, damage, 40, 0, Hand) with { Speed = speed, Wide = wide, Count = count, Gap = gap, School = of, Spell = spell, Homes = homes }, near, 50, wait) { Weight = 1.7f };
    static Feat Ground(string name, School of, float damage, float wait, string[] clip, params Patch[] ground) => new(Floor(name, of, .5f, 1.2f, damage, clip, ground), 0, 40, wait) { Weight = 2 };
    /// <summary>It comes down where the hero stands, from the air or out of nothing.</summary>
    static Feat Pounce(string name, float damage, float reach, float wait, float near = 3.5f, bool blinks = false, School of = School.Steel, params Patch[] after) => new(Hit(name, Way.Leap, 1.05f, .7f, damage, reach, 360, Great) with { Up = 6, Away = 8, Low = true, High = 2, Blinks = blinks, School = of, Ground = after.Length > 0 ? after : null }, near, 40, wait) { Weight = 2 };
    /// <summary>It takes off, and what falls down from there is the floor's business.</summary>
    static Feat Flight(string name, School of, float damage, float wait, float high, float glide, params Patch[] ground) => new(Floor(name, of, .7f, ground.Max(p => p.After + p.Warn + MathF.Min(1.2f, p.Lasts)) + 1.0f, damage, ["Fly", "FlyAttack", "SpellCastOmni"], ground) with { Aloft = high, Glide = glide }, 0, 40, wait) { Weight = 3 };
    static Feat From(int part, Feat f) => f with { From = part }; static Feat Says(string words, Feat f) => f with { Say = words }; static Feat Often(float weight, Feat f) => f with { Weight = weight }; static Feat Then(string next, Feat f) => f with { Then = next, What = f.What with { Rest = MathF.Min(f.What.Rest, .3f) } }; static Feat After(Feat f) => f with { Follow = true, Near = 0, Far = 60 }; static Feat Rising(int who, float tall, Feat f) => f with { What = f.What with { Rises = who, RisesTall = tall } };
    static Patch[] Later(Patch[] p, float by) => [.. p.Select(x => x with { After = x.After + by })]; static Patch[] Longer(Patch[] p, float lasts) => [.. p.Select(x => x with { Lasts = lasts })];
    static Patch Breath(float wide, float reach, float lasts = .9f, float turn = 0) => new(Figure.Fan, reach) { Wide = wide * Deg, Warn = 1.1f, Lasts = lasts, Turn = turn * Deg };
    static readonly string[] Bite = ["AttackUnarmed", "Attack1H"], Breathe = ["SpellCastDirected", "Special1H", "BreathOfFire", "AttackUnarmed"], Shoot = ["AttackBow", "FireBow", "SpellCastDirected"];
    const School Steel = School.Steel, Fire = School.Fire, Frost = School.Frost, Arcane = School.Arcane, Dark = School.Shadow, Light = School.Holy, Nature = School.Nature;

    static readonly Dictionary<string, Func<Boss, Boss>> Fights = new()
    {
        // ═════ Act 1 ═════
        ["vancleef"] = b => b with
        {
            Title = "Master of the Defias", Tall = 3.9f, Girth = 1.0f, Bars = 4.0f, Pace = .86f, Cries = ["None may challenge the Brotherhood!", "Lapdogs, all of you!"], Feats =
            [
                Cut("Right blade", 6, 4.2f, 110, .4f, "Left blade", .42f), And("Left blade", 6, 4.2f, 120, "Both blades", .26f), And("Both blades", 9, 4.6f, 140, null, .42f),
                Says("Behind you.", Pounce("Out of the smoke", 14, 3.6f, 7, 4, true)), Volley("A handful of knives", Steel, "Deadly Throw", 7, 5, 6, 26, .5f, 0, 5, .12f),
                Often(2.2f, Rush("Cutthroat", 14, 7, 29)), Ground("Powder kegs", Fire, 15, 12, Hand, Grounds.Hail(9, 2.7f, 14, .16f)),
                From(1, Says("Fools! Our cause is righteous!", Whirl("Thrash", 7, 3.6f, 8, 14, .3f))), From(1, Ground("Smoke and fire", Fire, 14, 11, Hand, Grounds.Heels(5, 2.8f, .4f, .8f))), From(2, Ground("The whole powder store", Fire, 18, 16, Sky, Grounds.Plates(3))),
            ],
        },
        ["arugal"] = b => b with
        {
            Title = "Who opened the door to the worgen", Tall = 4.4f, Girth = 1.0f, Bars = 4.2f, Pace = .62f, Keep = 5, Cries = ["Release your rage!", "You, too, shall serve!"], Feats =
            [
                Volley("Void bolts", Dark, "Shadow Bolt", 8, 3, 3.5f, 21, .8f, 40, 0), Cut("Staff", 7, 4.2f, 110, .8f, null, .5f), Stamp("Void burst", 12, 5, 7, .7f, Dark),
                Pounce("Shadow port", 12, 4.2f, 9, 3, true, Dark), Ground("Thunder and rain", Nature, 13, 9, Sky, Grounds.Heels(5, 3, .5f)), Ground("Arugal's curse", Dark, 14, 10, Hand, Breath(80, 13)),
                From(1, Says("You, too, shall serve!", Ground("Cages of moonlight", Arcane, 16, 13, Sky, Grounds.Cage()))), From(1, Ground("Storm over the tower", Nature, 14, 12, Sky, Grounds.Hail(11, 2.6f, 15))), From(2, Often(3, Ground("The last ritual", Dark, 17, 17, Sky, Grounds.Beam(2, 32, 5, 24)))),
            ],
        },
        ["theradras"] = b => b with
        {
            Title = "Daughter of Therazane", Tall = 6.2f, Girth = 2.1f, Bars = 5.4f, Pace = .50f, Cries = ["I will grind you into dust!", "The earth remembers."], Feats =
            [
                Cut("Fist of stone", 11, 5.6f, 110, .6f, "Other fist", .7f), And("Other fist", 11, 5.6f, 120, null, .5f), Often(1.6f, Stamp("Repulse", 14, 6, 7)), Smash("Avalanche", 18, 9, 40, 7, 1.0f),
                Volley("Boulder", Steel, "Throw Rock", 14, 1, 5, 17, 1.4f), Ground("Dust field", Nature, 9, 10, Sky, new Patch(Figure.Disc, 7) { Follows = true, Warn = 1.2f, Lasts = 3 }),
                Ground("The earth quakes", Steel, 14, 11, Stomp, Waves(3, 24)), From(1, Ground("Roots of stone", Steel, 17, 12, Great, Grounds.Split(5, 34))), From(2, Ground("Landslide", Steel, 19, 17, Stomp, [.. Grounds.Rows(5, 4), .. Later(Grounds.Rows(5, 4, 44, 0, true), 2.2f)])),
            ],
        },
        ["thaurissan"] = b => b with
        {
            Title = "Lord of the Dark Iron dwarves", Tall = 4.0f, Girth = 1.2f, Bars = 4.8f, Pace = .68f, Cries = ["Come to aid the Throne!", "Hail to the king, baby!"], Feats =
            [
                Cut("The king's hammer", 10, 4.6f, 110, .5f, "And again"), And("And again", 10, 4.6f, 130), Says("The hand of Thaurissan!", Ground("Hand of Thaurissan", Fire, 15, 7, Hand, Grounds.Heels(4, 3.4f, .6f, 1.4f))),
                Smash("Anvil blow", 18, 7, 44, 6), Rush("Out of my hall", 15, 8), Ground("Sparks from the forge", Fire, 13, 10, Great, Waves(2, 20)),
                From(1, Says("I am the flame!", Ground("Avatar of flame", Fire, 15, 13, Sky, new Patch(Figure.Disc, 5.4f) { Follows = true, Warn = 1.3f, Lasts = 4 }))), From(1, Ground("Rivers of iron", Fire, 16, 12, Great, Grounds.Star(5))), From(2, Ground("The black forge", Fire, 19, 17, Sky, Grounds.Walls(3))),
            ],
        },
        ["gandling"] = b => b with
        {
            Title = "Headmaster of Scholomance", Tall = 4.4f, Girth = 1.0f, Bars = 4.6f, Pace = .60f, Keep = 5, Cries = ["School is in session!", "This lesson will be your last."], Feats =
            [
                Volley("Arcane missiles", Arcane, "Arcane Bolt", 5, 7, 4, 24, .55f, 60, 0, .16f), Cut("The cane", 8, 4.4f, 110, .8f, null, .5f), Stamp("Silence!", 12, 5, 7, .7f, Dark),
                Says("To the front of the class.", Pounce("Shadow portal", 13, 4, 8, 3, true, Dark)), Ground("Curse of the headmaster", Dark, 14, 9, Hand, Grounds.Heels(5, 2.8f, .5f, 1.2f)), Ground("A lesson in geometry", Arcane, 16, 12, Sky, Grounds.Plates(2)),
                From(1, Says("Everyone, take your seats!", Ground("Take your seats", Dark, 20, 16, Sky, Grounds.Tide(3)))), From(1, Ground("Shadow of the pupils", Dark, 14, 11, Sky, Grounds.Hail(11, 2.5f, 15))), From(2, Ground("Final examination", Arcane, 17, 16, Sky, [.. Grounds.Plates(4)])),
            ],
        },
        // ═════ Act 2 ═════
        ["lucifron"] = b => b with
        {
            Title = "The first of the flamewakers", Tall = 5, Girth = 1.6f, Bars = 5.0f, Pace = .66f, Cries = ["Your flesh is weak!", "Doom comes to you."], Feats =
            [
                Cut("Tail and staff", 10, 5, 120, .5f, "Back again"), And("Back again", 9, 5, 130), Volley("Shadow shock", Dark, "Shadow Bolt", 9, 3, 5, 22), Ground("Lucifron's curse", Dark, 14, 9, Hand, Breath(90, 14)),
                Says("Your doom is near.", Ground("Impending doom", Dark, 17, 9, Sky, Grounds.Cage(3, 10))), Rush("Slither", 14, 8, 23), Ground("Ring of ash", Fire, 14, 11, Sky, Grounds.Steps(3)),
                From(1, Ground("Shadows of the core", Dark, 15, 12, Sky, Grounds.Hail(12, 2.6f, 16))), From(2, Ground("Doom, everywhere", Dark, 18, 16, Sky, Grounds.Star(6, 24, 3))),
            ],
        },
        ["magmadar"] = b => b with
        {
            Title = "Father of the core hounds", Tall = 5.2f, Girth = 2.6f, Bars = 5.6f, Pace = .84f, Cries = ["The hound's two heads howl.", "Lava drips from its jaws."], Feats =
            [
                Cut("One head bites", 9, 5.4f, 80, .4f, "The other bites", .45f, .5f, Bite), And("The other bites", 9, 5.4f, 80, null, .28f, .55f, Bite), Often(2.4f, Rush("It runs you down", 16, 6, 28)), Ground("Lava breath", Fire, 16, 8, Breathe, Breath(66, 15, 1.2f)),
                Ground("Panic", Dark, 13, 10, Roar, Waves(2, 22)), Ground("Lava bombs", Fire, 14, 9, Roar, Longer(Grounds.Hail(9, 2.6f, 16, .18f), 2.4f)), Pounce("Hound's leap", 16, 4.6f, 9, 6),
                From(1, Says("Magmadar goes into a killing frenzy!", Then("It runs again", Rush("Frenzy", 14, 10, 31, 0, 22)))), After(Rush("It runs again", 14, 0, 31, 0, 22)), From(2, Ground("Magma spit", Fire, 16, 13, Breathe, Grounds.Sweep(6, 260, 17))),
            ],
        },
        ["geddon"] = b => b with
        {
            Title = "Living fire", Tall = 5.6f, Girth = 1.7f, Bars = 5.2f, Pace = .60f, Cries = ["The air itself is burning.", "It swells."], Feats =
            [
                Cut("Burning fist", 10, 5, 110, .6f, "Burning fist again"), And("Burning fist again", 10, 5, 120), Often(3, Says("Baron Geddon begins to burn!", Ground("Inferno", Fire, 13, 10, Sky, [new Patch(Figure.Disc, 5) { Follows = true, Warn = 1.4f, Lasts = 1.2f }, new Patch(Figure.Disc, 8) { Follows = true, After = 1.6f, Warn = 1.0f, Lasts = 1.2f }, new Patch(Figure.Disc, 11) { Follows = true, After = 3.0f, Warn = 1.0f, Lasts = 1.0f }]))),
                Says("You are the bomb!", Ground("Living bomb", Fire, 18, 9, Hand, Grounds.Cage(2.6f, 9, 1.5f))), Volley("Ignite", Fire, "Fireball", 9, 4, 5, 22), Ground("Trail of embers", Fire, 13, 10, Hand, Grounds.Trail(7, 2.4f, .4f, 3.5f)),
                From(1, Ground("Four winds of fire", Fire, 15, 13, Sky, Grounds.Beam(4, 26, 5, 20, 2.4f))), From(2, Says("Baron Geddon performs one last service for Ragnaros!", Ground("Armageddon", Fire, 26, 20, Sky, Grounds.Tide(2)))),
            ],
        },
        ["golemagg"] = b => b with
        {
            Title = "The Incinerator", Tall = 7.2f, Girth = 2.5f, Bars = 6.4f, Pace = .46f, Cries = ["The mountain walks.", "Molten stone, molten rage."], Feats =
            [
                Cut("Magma fist", 13, 6.4f, 100, .6f, "Second fist", .8f), And("Second fist", 13, 6.4f, 110, null, .6f), Often(1.7f, Smash("Both fists", 20, 9.5f, 50, 6, 1.05f)), Often(2.2f, Volley("Pyroblast", Fire, "Pyroblast", 16, 1, 6, 15, 1.5f, 34)),
                Ground("Magma splash", Fire, 13, 9, Great, Longer(Grounds.Hail(8, 2.8f, 13, .1f), 3)), Ground("Earthquake", Steel, 14, 9, Stomp, Waves(4, 26)),
                From(1, Ground("The floor melts", Fire, 16, 13, Great, Longer(Grounds.Split(5, 40), 4))), From(2, Then("Both fists", Ground("One quake after another", Steel, 15, 13, Stomp, Waves(6, 28)))),
            ],
        },
        ["majordomo"] = b => b with
        {
            Title = "Steward of the Firelord", Tall = 5, Girth = 1.5f, Bars = 5.4f, Pace = .66f, Cries = ["Reckless mortals, none may challenge the sons of the living flame!", "The runes of warding have been destroyed! Hunt down the infidels!"], Feats =
            [
                Cut("The steward's mace", 10, 5, 110, .5f, "Backhand"), And("Backhand", 10, 5, 130), Ground("Blast wave", Fire, 14, 8, Sky, Grounds.InAndOut(true)), Says("Into the fire with you.", Pounce("Teleport", 14, 4.4f, 9, 3, true, Fire)),
                Volley("Fire of the flamewakers", Fire, "Fireball", 8, 5, 6, 21), Ground("Magic reflection", Arcane, 13, 11, Sky, Grounds.Star(8, 20, 2)), Ground("Pillars of the hall", Fire, 15, 10, Hand, Grounds.Heels(6, 2.8f, .4f)),
                From(1, Ground("Burning coals", Fire, 15, 13, Sky, Longer(Grounds.Hail(12, 2.7f, 17, .1f), 3))), From(2, Says("Ashes to ashes!", Ground("The runes burn", Fire, 19, 17, Sky, [.. Grounds.Halves(3)]))),
            ],
        },
        ["mandokir"] = b => b with
        {
            Title = "Bloodlord of the Gurubashi", Tall = 5.2f, Girth = 1.6f, Bars = 5.2f, Pace = .84f, Cries = ["I'll feed your souls to Hakkar himself!", "Don't make me angry!"], Feats =
            [
                Cut("Mortal cleave", 10, 5.2f, 130, .4f, "Overpower"), And("Overpower", 12, 5.6f, 90, null, .36f, .6f), Often(2.6f, Rush("Charge", 16, 6, 29)), Whirl("Whirlwind", 9, 4.2f, 6, 13, .36f),
                Says("I'm keeping my eye on you!", Ground("Watched", Steel, 16, 9, Roar, Grounds.Heels(6, 2.8f, .36f))), Ground("Fear me", Dark, 13, 11, Roar, Waves(2, 20)), Pounce("Raptor's leap", 16, 4.2f, 8, 5),
                From(1, Says("Ding!", Then("And one more charge", Rush("Raptor charge", 14, 10, 31, 0, 24)))), After(Rush("And one more charge", 14, 0, 31, 0, 24)), From(2, Ground("Blood of the arena", Dark, 17, 14, Great, Grounds.Split(5, 30))),
            ],
        },
        ["hakkar"] = b => b with
        {
            Title = "The Soulflayer", Tall = 8.4f, Girth = 2.5f, Bars = 6.6f, Pace = .52f, Cries = ["Pride heralds the end of your world. Come, mortals! Face the wrath of the Soulflayer!", "Your blood is mine."], Feats =
            [
                Cut("Claws", 11, 6.4f, 120, .5f, "Claws again", .65f), And("Claws again", 11, 6.4f, 130, null, .5f), Ground("Corrupted Blood", Dark, 12, 7, Hand, Longer(Grounds.Heels(5, 2.8f, .5f), 3)), Often(1.6f, Stamp("Wing buffet", 14, 7, 8, .8f)),
                Volley("Poisonous blood", Nature, "Poison Bolt", 9, 5, 6, 19, .8f), Ground("Cause insanity", Dark, 15, 11, Sky, Grounds.Beam(2, -30, 4.5f, 26, 3)),
                From(1, Often(3, Says("Your blood feeds me!", Ground("Blood siphon", Dark, 22, 17, Sky, Grounds.Maw(20, 3.6f, 7.5f))))), From(1, Ground("Rain of blood", Dark, 14, 11, Sky, Grounds.Hail(13, 2.7f, 19))), From(2, Ground("The Soulflayer feeds", Dark, 22, 20, Sky, Grounds.Tide(3))),
            ],
        },
        // ═════ Act 3 ═════
        ["onyxia"] = b => b with
        {
            Title = "Broodmother of the black flight", Tall = 6.4f, Girth = 2.9f, Bars = 6.4f, Pace = .56f, Cries = ["How fortuitous. Usually, I must leave my lair to feed.", "This meaningless exertion bores me. I'll incinerate you all from above!"], Feats =
            [
                Cut("Claw", 11, 6.4f, 100, .5f, "Jaws", .6f, .5f, Bite), And("Jaws", 13, 6.8f, 60, null, .45f, .6f, Bite), Ground("Flame breath", Fire, 17, 8, Breathe, Breath(70, 17, 1.1f)), Often(1.6f, Stamp("Tail sweep", 14, 7, 7, .8f)), Ground("Wing buffet", Steel, 12, 10, Roar, [Breath(120, 12, .1f), new Patch(Figure.Disc, .1f) { Pull = -5, Hole = 14, Warn = 1.2f }]),
                From(1, Says("I'll incinerate you all from above!", Flight("Deep breath", Fire, 22, 15, 8, 18, new Patch(Figure.Lane, 40) { Wide = 8, Off = new(0, -4), After = .3f, Warn = 1.7f, Lasts = 1.0f }))), From(1, Flight("Fireballs from above", Fire, 14, 17, 9, 0, Later(Grounds.Heels(7, 3, .45f, 1), .5f))),
                From(2, Says("It seems you'll need another lesson, mortals!", Ground("The lair erupts", Fire, 18, 14, Roar, [.. Grounds.Plates(3)]))), From(2, Ground("Bellowing roar", Dark, 15, 12, Roar, Waves(4, 26))),
            ],
        },
        ["vaelastrasz"] = b => b with
        {
            Title = "The Corrupt", Tall = 6.6f, Girth = 2.9f, Bars = 5.8f, Might = 1.1f, Pace = .60f, Cries = ["Too late, friends! Nefarius' corruption has taken hold. I cannot control myself.", "I beg you, mortals, FLEE! Flee before I lose all sense of control."], Feats =
            [
                Cut("Cleave", 13, 6.6f, 130, .4f, "Jaws", .55f), And("Jaws", 13, 6.8f, 60, null, .42f, .6f, Bite), Ground("Flame breath", Fire, 19, 7, Breathe, Breath(64, 18, 1.2f)), Often(2.2f, Says("Burn with me!", Ground("Burning adrenaline", Fire, 20, 9, Hand, Grounds.Cage(3, 11, 1.2f)))),
                Ground("Fire nova", Fire, 14, 8, Sky, Grounds.Steps(3, 5.2f, .8f)), Stamp("Tail sweep", 14, 7, 8, .8f), From(1, Ground("The red flame", Fire, 17, 11, Breathe, Grounds.Sweep(6, 270, 18, .3f))), From(1, Ground("Essence of the red", Fire, 16, 12, Sky, Longer(Grounds.Hail(12, 2.8f, 18, .12f), 1.6f))),
                From(2, Says("You must stop me!", Ground("All the fire there is", Fire, 21, 14, Sky, Grounds.Walls(4)))),
            ],
        },
        ["broodlord"] = b => b with
        {
            Title = "Keeper of the brood", Tall = 5.4f, Girth = 1.8f, Bars = 5.8f, Pace = .72f, Cries = ["None of your kind should be here!", "You've doomed only yourselves!"], Feats =
            [
                Cut("Cleave", 11, 5.6f, 140, .4f, "Mortal strike"), And("Mortal strike", 16, 6, 60, null, .55f, .75f, Great), Often(2, Rush("Knock away", 17, 7, 27)), Ground("Blast wave", Fire, 14, 8, Sky, Grounds.InAndOut(true)), Smash("The keeper's sentence", 21, 8, 40, 7, .95f),
                Ground("Suppression", Nature, 11, 10, Hand, new Patch(Figure.Spokes, 20) { Arms = 4, Wide = 3, Warn = 1.4f, Lasts = 1.6f }), From(1, Ground("The eggs are hatching", Fire, 15, 12, Great, Longer(Grounds.Hail(11, 2.6f, 16, .1f), 1.2f))), From(1, Then("Mortal strike", Rush("Straight through", 14, 9, 30, 0))), From(2, Ground("Two waves", Fire, 17, 15, Sky, [.. Grounds.InAndOut(true), .. Later(Grounds.InAndOut(), 3.6f)])),
            ],
        },
        ["chromaggus"] = b => b with
        {
            Title = "Hound of five colours", Tall = 5.8f, Girth = 2.6f, Bars = 6.4f, Pace = .74f, Cries = ["His scales shimmer.", "Both heads draw breath."], Feats =
            [
                Cut("Bite", 11, 5.8f, 80, .4f, "Second bite", .5f, .5f, Bite), And("Second bite", 11, 5.8f, 80, null, .32f, .55f, Bite), Often(1.6f, Rush("The hunt", 16, 7, 28)), Ground("Incinerate", Fire, 17, 9, Breathe, Breath(60, 18, 1)), Ground("Frost burn", Frost, 16, 9, Breathe, new Patch(Figure.Lane, 30) { Wide = 6, Warn = 1.0f, Lasts = 1.2f }),
                Ground("Corrosive acid", Nature, 14, 11, Breathe, Longer(Grounds.Heels(4, 3.2f, .5f), 3)), Ground("Time lapse", Arcane, 15, 13, Breathe, Grounds.Cage(3.2f, 12)), From(1, Then("Shadow breath", Ground("Fire breath", Fire, 15, 13, Breathe, Breath(90, 17, .6f, -45)))), After(Ground("Shadow breath", Dark, 15, 0, Breathe, Breath(90, 17, .6f, 45))),
                From(2, Says("Chromaggus goes into a killing frenzy!", Ground("Five colours", Arcane, 18, 14, Breathe, Grounds.Sweep(5, 360, 20, .42f)))), From(2, Pounce("Frenzy", 17, 5, 8, 3)),
            ],
        },
        ["nefarian"] = b => b with
        {
            Title = "Lord of Blackrock", Tall = 7.2f, Girth = 3.1f, Bars = 7.2f, Pace = .56f, Cries = ["Well done, my minions. The mortals' courage begins to wane! Now, let's see how they contend with the true Lord of Blackrock Spire!", "Burn, you wretches! Burn!"], Feats =
            [
                Cut("Cleave", 12, 7, 130, .5f, "Jaws", .6f), And("Jaws", 14, 7.2f, 60, null, .45f, .65f, Bite), Often(2.2f, Ground("Shadow flame", Dark, 21, 8, Breathe, Breath(66, 19, 1.3f))), Stamp("Tail lash", 15, 7.4f, 8, .8f), Ground("Bellowing roar", Dark, 14, 10, Roar, Waves(3, 26)),
                Ground("Veil of shadow", Dark, 15, 10, Hand, Grounds.Heels(6, 3.2f, .45f)), From(1, Says("Enough! Now you vermin shall feel the force of my birthright, the fury of the earth itself!", Flight("From the balcony", Fire, 20, 16, 9, 16, [new Patch(Figure.Lane, 44) { Wide = 7, Off = new(0, -4), After = .3f, Warn = 1.6f, Lasts = .8f }, .. Later(Grounds.Rows(2, 6.5f, 44), 1.8f)]))),
                From(1, Says("Your turn, all of you!", Ground("The call", Arcane, 16, 13, Sky, Grounds.Plates(3)))), From(2, Says("Impossible! Rise, my minions! Serve your master once more!", Ground("Bones of the dead drakes", Dark, 23, 18, Sky, Grounds.Tide(3)))), From(2, Ground("Black fire", Dark, 18, 12, Breathe, Grounds.Sweep(7, 300, 20, .3f, true))),
            ],
        },
        ["ossirian"] = b => b with
        {
            Title = "The Unscarred", Tall = 7.4f, Girth = 2.4f, Bars = 6.6f, Might = 1.08f, Pace = .62f, Cries = ["Sands of the desert rise and block out the sun!", "I am rejuvenated!"], Feats =
            [
                Cut("Obsidian fist", 13, 6.4f, 110, .5f, "Second fist", .65f), And("Second fist", 13, 6.4f, 120, null, .5f), Often(1.8f, Ground("War stomp", Steel, 16, 9, Stomp, Waves(2, 24))), Smash("Strength of Ossirian", 23, 9.5f, 46, 8, 1.1f), Rush("The scarless one comes", 17, 8, 25),
                Ground("Enveloping winds", Nature, 14, 9, Sky, Grounds.Heels(4, 3.6f, .7f, 1.6f)), Ground("Curse of tongues", Dark, 13, 11, Hand, Breath(110, 15)), From(1, Says("Sands of the desert, rise!", Ground("The sandstorm", Nature, 15, 14, Sky, Grounds.Beam(3, 30, 6, 26, 3)))), From(2, Often(3, Says("Your weakness is my strength!", Ground("Only the crystals help", Arcane, 25, 19, Sky, Grounds.Tide(2))))),
            ],
        },
        ["veklor"] = b => b with
        {
            Title = "Twin Emperor", Tall = 6.2f, Girth = 1.7f, Bars = 6.0f, Pace = .58f, Keep = 6, Cries = ["To the aid of the brood!", "Your brazen arrogance will be your undoing."], Feats =
            [
                Volley("Shadow bolts", Dark, "Shadow Bolt", 10, 3, 5, 22, .8f, 26, 0), Stamp("Arcane burst", 15, 6.4f, 6, .7f, Arcane), Cut("The scepter", 11, 5.6f, 110, .8f, "And his brother's sword"), And("And his brother's sword", 14, 6, 130, null, .45f, .7f, Great), Ground("Blizzard", Frost, 11, 9, Sky, Longer(Grounds.Heels(4, 3.8f, .7f), 3)),
                Often(2.2f, Says("Brother!", Pounce("The twins change places", 16, 4.8f, 9, 0, true, Arcane))), From(1, Ground("Unity", Arcane, 16, 13, Sky, Grounds.Halves(3))), From(1, Ground("Swarm", Nature, 14, 12, Hand, Grounds.Trail(8, 2.5f, .36f, 3))), From(2, Says("Our fate is one!", Ground("Two emperors, one will", Dark, 18, 15, Sky, [.. Grounds.Star(6, 26, 2), .. Later(Grounds.Steps(2, 7), 3.2f)]))),
            ],
        },
        ["cthun"] = b => b with
        {
            Title = "The Old God", Tall = 12.5f, Girth = 7.5f, Bars = 6.6f, Fixed = true, Under = 15787, Cries = ["Death is close.", "Your courage will fail.", "You will betray your friends."], Feats =
            [
                // The eye looks around, and one walks with it.
                Often(3, Says("You are already dead.", Ground("Dark glare", Dark, 24, 17, Hand, Grounds.Beam(1, 24, 9, 46, 6)))), Often(2.2f, Volley("Eye beam", Nature, "Fel Fire", 11, 4, 5, 30, .8f, 40, 0, .3f)), Rising(15789, 5, Ground("Tentacles from below", Dark, 15, 6, Sky, Grounds.Heels(6, 3, .45f, 1.4f))),
                Often(2, Ground("A giant claw", Steel, 19, 8, Great, new Patch(Figure.Lane, 36) { Wide = 6, Warn = 1.3f, Lasts = 1 })), Rising(15788, 4.6f, Ground("Eyes in the floor", Dark, 13, 10, Sky, Longer(Wider(Grounds.Hail(14, 2.8f, 30, .1f), 2.8f), 1.5f))),
                From(1, Says("Your friends will abandon you.", Ground("It draws you in", Dark, 24, 18, Sky, Grounds.Maw(30, 3.6f, 12.5f)))), From(1, Ground("Whispers", Dark, 16, 12, Sky, Waves(4, 40))), From(2, Says("Your heart will explode.", Ground("Its stomach", Nature, 27, 21, Sky, Grounds.Tide(3)[0] with { Reach = 40, Warn = 2.6f, Lasts = 2.4f }))), From(2, Ground("Two eyes", Dark, 22, 20, Hand, Grounds.Beam(2, -20, 8, 46, 5))),
            ],
        },
        // ═════ Act 4 ═════
        ["azuregos"] = b => b with
        {
            Title = "Guardian of Azshara", Tall = 6.8f, Girth = 2.9f, Bars = 6.6f, Pace = .56f, Cries = ["Such is the price of curiosity.", "The secrets of magic are not for you."], Feats =
            [
                Cut("Claw", 11, 6.6f, 110, .5f, "Jaws", .6f, .5f, Bite), And("Jaws", 13, 6.8f, 60, null, .45f, .6f, Bite), Often(2, Ground("Frost breath", Frost, 17, 8, Breathe, Breath(70, 17, 1.2f))), Stamp("Tail", 14, 7, 8, .8f), Ground("Manastorm", Arcane, 12, 9, Sky, Longer(Grounds.Heels(3, 4.4f, .9f), 3)),
                Says("Come, little ones. Face me!", Then("Frost follows", Ground("Arcane vacuum", Arcane, 20, 14, Sky, Grounds.Maw(24, 5, 6.5f)))), After(Ground("Frost follows", Frost, 15, 0, Breathe, Breath(150, 14, .6f))), From(1, Flight("Over the bay", Frost, 18, 16, 8, 16, new Patch(Figure.Lane, 42) { Wide = 8, Off = new(0, -4), After = .3f, Warn = 1.6f, Lasts = 1.4f })),
                From(1, Ground("Reflection", Arcane, 16, 12, Sky, Grounds.Star(8, 24, 3))), From(2, Ground("Chill", Frost, 17, 13, Sky, Grounds.Walls(3))),
            ],
        },
        ["anubrekhan"] = b => b with
        {
            Title = "Lord of the crypt", Tall = 5.8f, Girth = 2.5f, Bars = 6.2f, Pace = .66f, Cries = ["Just a little taste.", "Yes, run! It makes the blood pump faster!"], Feats =
            [
                Cut("Claw", 11, 6, 110, .5f, "Other claw"), And("Other claw", 11, 6, 120), Often(2.6f, Ground("Impale", Steel, 18, 6, Stomp, [new Patch(Figure.Lane, 30) { Wide = 3.4f, Warn = 1.0f, Lasts = .4f }, new Patch(Figure.Lane, 30) { Wide = 3.4f, After = .7f, Warn = 1.0f, Lasts = .4f, OnHero = false, Turn = 24 * Deg }, new Patch(Figure.Lane, 30) { Wide = 3.4f, After = .7f, Warn = 1.0f, Lasts = .4f, Turn = -24 * Deg }])), Rush("Six legs", 16, 8, 26),
                Ground("Scarabs", Nature, 13, 9, Hand, Grounds.Trail(8, 2.4f, .34f, 2.6f)), From(1, Often(3, Says("Where to go? What to do? So many choices that all end in pain, end in death.", Whirl("Locust swarm", 7, 5.4f, 12, 18, .34f)))), From(1, Ground("Poison of the crypt", Nature, 14, 12, Sky, Longer(Grounds.Hail(11, 2.8f, 17, .1f), 2))), From(2, Ground("Spikes, row by row", Steel, 19, 14, Stomp, [.. Grounds.Rows(5, 3.6f), .. Later(Grounds.Rows(5, 3.6f, 44, 0, true), 1.9f)])),
            ],
        },
        ["faerlina"] = b => b with
        {
            Title = "The Grand Widow", Tall = 4.6f, Girth = 1.2f, Bars = 5.8f, Pace = .74f, Keep = 3, Cries = ["You cannot hide from me!", "Run while you still can!"], Feats =
            [
                Cut("Sceptre", 9, 4.8f, 120, .5f, "Venom kiss", .45f), And("Venom kiss", 12, 5.2f, 70, null, .4f), Often(2.2f, Volley("Poison bolt volley", Nature, "Poison Bolt", 8, 7, 6, 20, .7f, 0, 0, .12f)), Often(2, Ground("Rain of fire", Fire, 12, 8, Sky, Longer(Grounds.Heels(4, 3.8f, .7f), 2.8f))), Pounce("The widow's jump", 14, 4, 8, 5),
                Says("Slay them in the master's name!", Ground("The widow's web", Nature, 14, 11, Hand, Grounds.Split(5, 26))), From(1, Says("You cannot hide from me!", Then("Enrage once more", Rush("Enrage", 15, 10, 30, 0)))), After(Rush("Enrage once more", 15, 0, 30, 0)), From(1, Ground("Fire and poison", Fire, 15, 12, Sky, Grounds.Plates(3))), From(2, Ground("Widow's embrace", Nature, 18, 15, Sky, [.. Grounds.Cage(3, 12), .. Later(Grounds.Cage(3, 12), 3.2f)])),
            ],
        },
        ["patchwerk"] = b => b with
        {
            Title = "Avatar of war", Tall = 8, Girth = 2.5f, Bars = 8.0f, Might = 1.14f, Pace = .66f, Cries = ["Patchwerk want to play!", "Kel'Thuzad make Patchwerk his avatar of war!"], Feats =
            [
                Often(3, Cut("Hateful strike", 15, 6.4f, 90, .3f, "Hateful strike again", .55f)), And("Hateful strike again", 15, 6.4f, 90, "And the cleaver", .40f), And("And the cleaver", 19, 7.4f, 110, null, .6f, .9f, Great), Often(2.4f, Smash("The hook comes down", 24, 9.5f, 40, 6, .95f)),
                Often(2.2f, Then("Hateful strike", Ground("The hook pulls", Steel, 12, 8, Great, [new Patch(Figure.Lane, 26) { Wide = 3.6f, Warn = 1.0f }, new Patch(Figure.Disc, .1f) { Pull = 7, Hole = 24, After = .9f, Warn = 1.0f }]))), Rush("Patchwerk come", 18, 7, 23), Ground("Heavy steps", Steel, 14, 10, Stomp, Waves(3, 24)),
                From(1, Ground("Slime bolts", Nature, 13, 10, Great, Longer(Grounds.Hail(9, 2.8f, 15, .08f), 2))), From(2, Says("Patchwerk goes into a frenzy!", Whirl("Frenzy", 10, 5.2f, 7, 13, .38f))),
            ],
        },
        ["thaddius"] = b => b with
        {
            Title = "The abomination of lightning", Tall = 8.2f, Girth = 2.4f, Bars = 7.0f, Pace = .52f, Cries = ["You are too late. I must obey.", "Now you feel pain."], Feats =
            [
                Cut("Coil fist", 13, 6.6f, 110, .5f, "Second coil", .7f), And("Second coil", 13, 6.6f, 120, null, .5f), Often(3, Says("Polarity shift!", Ground("Polarity shift", Nature, 19, 9, Sky, Grounds.Halves(2, 30, 1.9f)))), Volley("Chain lightning", Nature, "Lightning Bolt", 9, 5, 5, 34, .7f, 0, 0, .16f), Volley("Ball lightning", Nature, "Lightning Bolt", 16, 1, 8, 13, 1.5f, 60, 0),
                Ground("Tesla coils", Nature, 15, 10, Sky, Grounds.Star(4, 28, 3)), Stamp("Discharge", 15, 7, 8, .8f, Nature), From(1, Ground("Magnetic pull", Nature, 21, 15, Sky, Grounds.Maw(24, 4, 7.5f))), From(1, Ground("Charged floor", Nature, 16, 12, Sky, Grounds.Plates(3))), From(2, Ground("Plus and minus", Nature, 20, 14, Sky, Grounds.Halves(4, 30, 1.5f))),
            ],
        },
        ["sapphiron"] = b => b with
        {
            Title = "Frost wyrm of the Lich King", Tall = 7.4f, Girth = 3.0f, Bars = 7.4f, Pace = .52f, Cries = ["The bones of an ancient dragon stir.", "The air freezes."], Feats =
            [
                Cut("Claw of bone", 12, 6.8f, 120, .5f, "Jaws of bone", .6f, .5f, Bite), And("Jaws of bone", 14, 7, 60, null, .45f, .6f, Bite), Often(1.6f, Stamp("Tail sweep", 15, 7.4f, 7, .8f)), Often(2, Ground("Blizzard", Frost, 12, 8, Sky, Grounds.Trail(8, 3, .42f, 3))), Ground("Life drain", Dark, 14, 10, Hand, Grounds.Heels(5, 2.8f, .5f)),
                Ground("Cold breath", Frost, 18, 9, Breathe, Breath(74, 18, 1.2f)), From(1, Often(4, Says("Sapphiron takes a deep breath.", Flight("Frost bomb", Frost, 30, 20, 9, 0, Grounds.Tide(3)[0] with { After = 1.0f, Reach = 26, Hole = 2.6f, Warn = 2.8f, Lasts = .8f })))), From(1, Ground("Icicles", Frost, 15, 11, Roar, Grounds.Hail(14, 2.5f, 19, .1f))), From(2, Ground("Frost aura", Frost, 17, 15, Sky, Grounds.Walls(4))),
            ],
        },
        ["kelthuzad"] = b => b with
        {
            Title = "Archlich of Naxxramas", Tall = 6.4f, Girth = 1.5f, Bars = 7.4f, Pace = .52f, Keep = 7, Cries = ["Pray for mercy!", "I will freeze the blood in your veins!", "The dark void awaits you!"], Feats =
            [
                Often(2.2f, Volley("Frostbolt", Frost, "Frostbolt", 13, 1, 3, 19, 1.0f, 70, 0)), Volley("Frostbolt volley", Frost, "Frostbolt", 9, 7, 7, 22, .7f, 0, 0, .1f), Cut("Claw of the lich", 12, 5.2f, 110, .8f), Often(2, Says("The dark void awaits you!", Ground("Shadow fissure", Dark, 26, 7, Hand, new Patch(Figure.Disc, 4.4f) { OnHero = true, Warn = 1.7f, Lasts = .6f }))),
                Says("I will freeze the blood in your veins!", Ground("Frost blast", Frost, 18, 9, Sky, Grounds.Cage(2.8f, 10, 1.4f))), Ground("Detonate mana", Arcane, 16, 10, Hand, Grounds.Heels(5, 3, .5f)), Says("Your soul is bound to me now!", Pounce("Chains of Kel'Thuzad", 15, 4.6f, 10, 0, true, Dark)),
                From(1, Ground("The circle", Arcane, 17, 13, Sky, Grounds.Beam(3, 26, 6, 26, 2.8f))), From(1, Ground("Guardians of Icecrown", Frost, 15, 12, Sky, Longer(Grounds.Hail(13, 2.8f, 18, .1f), 1.6f))), From(2, Says("Master! I require aid!", Ground("The Lich King's cold", Frost, 28, 19, Sky, Grounds.Tide(2)))), From(2, Ground("Walls of the citadel", Frost, 20, 15, Sky, Grounds.Walls(4))),
            ],
        },
        // ═════ Act 5 ═════
        ["kargath"] = b => b with
        {
            Title = "Bladefist", Tall = 4.6f, Girth = 1.3f, Bars = 6.0f, Pace = .88f, Cries = ["Ours is the true Horde! The only Horde!", "I'll carve the meat from your bones!"], Feats =
            [
                Cut("Blade hand", 10, 5, 120, .4f, "Fist", .42f), And("Fist", 9, 4.6f, 90, "Blade hand again", .3f), And("Blade hand again", 13, 5.2f, 140, null, .42f, .7f, Great), Often(3, Then("Second dance", Says("I am called Bladefist for a reason!", Rush("Blade dance", 12, 9, 32, 0, 20)))), After(Then("Third dance", Rush("Second dance", 12, 0, 34, 0, 20, null, .45f))), After(Rush("Third dance", 14, 0, 36, 0, 20, null, .45f)),
                Whirl("Whirling blades", 9, 4.4f, 7, 13, .34f), Pounce("Down on them", 17, 4.6f, 8, 5), From(1, Ground("Shattered floor", Steel, 17, 11, Great, Grounds.Split(5, 32))), From(1, Ground("Fire in the hall", Fire, 15, 12, Roar, Grounds.Rows(5, 4))), From(2, Says("For the real Horde!", Then("Down on them", Ground("Blades to all sides", Steel, 18, 14, Spin, Grounds.Star(6, 22, 2))))),
            ],
        },
        ["aeonus"] = b => b with
        {
            Title = "Harbinger of the infinite", Tall = 6.4f, Girth = 2.6f, Bars = 6.4f, Pace = .60f, Cries = ["The time has come to shatter this clockwork universe forever!", "Let us not dwell on what might have been."], Feats =
            [
                Cut("Cleave", 12, 6.4f, 140, .5f, "Jaws"), And("Jaws", 13, 6.6f, 60, null, .42f, .6f, Bite), Often(2, Ground("Sand breath", Light, 17, 8, Breathe, Breath(76, 17, 1.3f))), Often(2, Says("One less obstacle in my way!", Ground("Time stop", Arcane, 20, 10, Sky, Grounds.Cage(3, 13, 1.1f)))), Rush("Forward in time", 16, 9, 34),
                Pounce("Back in time", 15, 5, 9, 0, true, Arcane), Stamp("Tail", 14, 7, 9, .8f), From(1, Ground("The hands of the clock", Arcane, 18, 13, Sky, Grounds.Beam(2, 40, 6, 28, 3))), From(1, Ground("Sand runs out", Light, 15, 12, Sky, Grounds.Steps(4, 5, .8f, true))), From(2, Says("No! Damn this feeble mortal coil!", Ground("Yesterday, today, tomorrow", Arcane, 19, 15, Sky, [.. Grounds.Steps(3, 6, .8f), .. Later(Grounds.Steps(3, 6, .8f, true), 3)]))),
            ],
        },
        ["murmur"] = b => b with
        {
            Title = "The sound that ended Draenor's south", Tall = 13, Girth = 9, Bars = 6.6f, Fixed = true, Cries = ["The air trembles before a single word is spoken.", "Every breath of it is thunder."], Feats =
            [
                Often(3, Says("Murmur draws energy from the air.", Ground("Sonic boom", Nature, 30, 14, Sky, new Patch(Figure.Disc, 17) { Warn = 2.5f, Lasts = .5f }))), Often(2.2f, Ground("Resonance", Nature, 15, 7, Hand, Waves(3, 40))), Often(2, Says("Murmur whispers your name.", Ground("Murmur's touch", Nature, 20, 9, Hand, Grounds.Cage(3, 11, 1.4f)))), Ground("Shockwave", Nature, 17, 7, Great, Breath(60, 34, .6f)),
                Volley("Sound", Nature, "Lightning Bolt", 10, 6, 6, 26, .8f, 0, 0, .2f), From(1, Ground("Thundering storm", Nature, 18, 12, Sky, new Patch(Figure.Ring, 40) { Inner = 14.5f, Warn = 2.0f, Lasts = 1.8f })), From(1, Ground("Echo after echo", Nature, 15, 11, Sky, Grounds.Heels(8, 3, .36f))), From(2, Ground("Two voices", Nature, 21, 16, Sky, [.. Wider(Grounds.Halves(3), 40)])), From(2, Ground("The name of the end", Nature, 20, 18, Sky, Grounds.Beam(4, 18, 7, 42, 3.4f))),
            ],
        },
        ["attumen"] = b => b with
        {
            Title = "The Huntsman", Tall = 5.6f, Girth = 1.7f, Bars = 6.0f, Pace = .86f, Cries = ["Come, Midnight, let's disperse this petty rabble!", "It was inevitable."], Feats =
            [
                Cut("Shadow cleave", 12, 5.6f, 140, .4f, "Uppercut"), And("Uppercut", 13, 5.8f, 80, null, .42f, .7f, Great), Often(3.2f, Says("Always the hunter!", Then("Midnight turns", Rush("Berserker charge", 16, 7, 31, 2, 24)))), After(Then("Midnight turns again", Rush("Midnight turns", 15, 0, 31, 0, 24, null, .6f))), After(Rush("Midnight turns again", 15, 0, 33, 0, 24, null, .55f)), Stamp("Midnight rears up", 15, 6, 7),
                Ground("Curse of the huntsman", Dark, 14, 9, Hand, Grounds.Trail(7, 2.5f, .38f, 3)), From(1, Ground("The ghostly pack", Dark, 17, 12, Roar, [.. Grounds.Rows(4, 3.6f, 44, .5f)])), From(1, Ground("Knockdown", Steel, 16, 11, Stomp, Waves(3, 24))), From(2, Says("Weapons are merely a convenience for a warrior of my skill!", Ground("Midnight's hooves", Fire, 17, 14, Stomp, Longer(Grounds.Hail(13, 2.5f, 17, .08f), 2)))),
            ],
        },
        ["curator"] = b => b with
        {
            Title = "Warden of the menagerie", Tall = 7.6f, Girth = 2.3f, Bars = 6.8f, Pace = .46f, Cries = ["The Menagerie is for guests only.", "Your request cannot be processed."], Feats =
            [
                Cut("Metal arm", 13, 6.4f, 100, .6f, "Other arm", .75f), And("Other arm", 13, 6.4f, 110, null, .55f), Often(2.6f, Volley("Hateful bolt", Arcane, "Arcane Bolt", 17, 1, 4, 24, 1.2f, 45, 0)), Often(2, Ground("Astral flares", Arcane, 13, 7, Sky, Grounds.Trail(8, 2.4f, .4f, 2.6f))), Smash("Please leave", 21, 9, 44, 8, 1.1f),
                Ground("Gallery rules", Arcane, 16, 11, Sky, Grounds.Plates(3)), From(1, Ground("Guided tour", Arcane, 17, 13, Sky, Grounds.Beam(4, 22, 6, 28, 2.6f))), From(1, Ground("Do not touch", Arcane, 15, 11, Sky, Grounds.Steps(3, 6))), From(2, Says("This curator is equipped for gallery protection.", Ground("Overload", Arcane, 20, 14, Sky, [.. Grounds.Star(8, 26, 3)]))), new(Floor("Evocation", Arcane, 1.0f, 4.2f, 9, Sky, new Patch(Figure.Disc, 5) { Warn = 1.2f, Lasts = 2.6f }), 0, 40, 26) { Weight = 2, Say = "Your request cannot be processed." },
            ],
        },
        ["malchezaar"] = b => b with
        {
            Title = "Prince of the Burning Legion", Tall = 7.6f, Girth = 2.0f, Bars = 7.2f, Pace = .66f, Cries = ["Madness has brought you here to me. I shall be your undoing!", "All realities, all dimensions are open to me!"], Feats =
            [
                Cut("Axe", 13, 6.4f, 120, .4f, "Second axe", .5f), And("Second axe", 13, 6.4f, 130, "Both axes", .34f), And("Both axes", 17, 7, 100, null, .5f, .8f, Great), Often(2.2f, Ground("Shadow nova", Dark, 17, 8, Sky, [new Patch(Figure.Disc, 9) { Warn = 1.4f, Lasts = .4f }, .. Later(Waves(1, 24), .9f)])), Ground("Shadow Word: Pain", Dark, 13, 9, Hand, Grounds.Heels(6, 2.7f, .4f)),
                Often(2, Says("Infernals!", Rising(169, 4.2f, Ground("An infernal falls", Fire, 18, 11, Sky, Longer(Grounds.Hail(6, 3.4f, 17, .5f), 6))))), Volley("Flying axes", Dark, "Shadow Bolt", 11, 3, 7, 24, 1, 60), From(1, Says("You face not Malchezaar alone, but the legions I command!", Ground("Enfeeble", Dark, 28, 19, Sky, Grounds.Tide(3)))), From(1, Rush("The prince comes himself", 17, 9, 29)),
                From(2, Says("Time is the fire in which you'll burn!", Whirl("Axes unleashed", 11, 5.6f, 8, 13, .34f))), From(2, Ground("Other dimensions", Arcane, 19, 15, Sky, Grounds.Star(7, 26, 3))),
            ],
        },
        ["gruul"] = b => b with
        {
            Title = "The Dragonkiller", Tall = 10, Girth = 3.0f, Bars = 8.0f, Pace = .60f, Cries = ["Come and die.", "Scurry."], Feats =
            [
                Cut("Hurtful strike", 14, 7.6f, 110, .5f, "Second fist", .7f), And("Second fist", 14, 7.6f, 120, null, .5f), Often(1.8f, Smash("Fists of the mountain", 22, 11, 50, 7, 1.05f)), Often(2.2f, Says("Beg for life.", Ground("Cave in", Steel, 14, 7, Roar, Longer(Grounds.Heels(4, 3.6f, .7f), 3)))), Rush("Growth", 18, 9, 24),
                Often(2.4f, Says("Stay.", Then("Shatter", Ground("Ground slam", Steel, 13, 13, Stomp, Waves(1, 28))))), After(Ground("Shatter", Steel, 21, 0, Stomp, Grounds.Cage(3, 12, 1.0f))), From(1, Says("No more.", Ground("The gronn stamps", Steel, 16, 11, Stomp, Waves(4, 30)))), From(2, Says("Growing!", Ground("The mountain falls in", Steel, 18, 14, Roar, Longer(Grounds.Hail(16, 3, 21, .1f), 2.4f)))),
            ],
        },
        ["magtheridon"] = b => b with
        {
            Title = "Lord of Outland", Tall = 10.5f, Girth = 3.0f, Bars = 8.0f, Pace = .56f, Cries = ["I am unleashed!", "Thank you for releasing me. Now, die!"], Feats =
            [
                Cut("Cleave", 14, 7.8f, 140, .5f, "Backswing", .7f), And("Backswing", 14, 7.8f, 140, null, .5f), Smash("The pit lord's glaive", 23, 11.5f, 40, 7, 1.05f), Often(2, Ground("Quake", Steel, 14, 10, Stomp, [.. Waves(3, 30), new Patch(Figure.Disc, .1f) { Pull = -4, Hole = 22, Warn = 2.4f }])), Often(2, Ground("Conflagration", Fire, 15, 8, Breathe, Grounds.Trail(7, 3, .42f, 4))),
                Often(3, Says("Not again! Not again!", Ground("Blast nova", Fire, 30, 19, Sky, Grounds.Tide(3)[0] with { Reach = 28, Warn = 2.6f }))), From(1, Rush("The walls of the prison tremble", 18, 9, 23)), From(1, Ground("Fel breath", Fire, 19, 10, Breathe, Grounds.Sweep(6, 240, 20, .32f))), From(2, Says("I will not be taken so easily! Let the walls of this prison tremble... and FALL!", Ground("Debris", Steel, 18, 12, Roar, Grounds.Hail(16, 3.2f, 21, .1f)))),
            ],
        },
        // ═════ Act 6 ═════
        ["kazzak"] = b => b with
        {
            Title = "Doom Lord", Tall = 9, Girth = 2.6f, Bars = 7.6f, Pace = .60f, Cries = ["The Legion will conquer all!", "I remember well the sting of defeat at the conclusion of the Third War. I have waited far too long for my revenge."], Feats =
            [
                Cut("Cleave", 14, 7.2f, 130, .5f, "Second cleave", .65f), And("Second cleave", 14, 7.2f, 130, null, .48f), Often(2.2f, Volley("Shadow bolt volley", Dark, "Shadow Bolt", 9, 9, 7, 21, .8f, 0, 0, .08f)), Often(1.8f, Ground("Thunderclap", Nature, 16, 8, Stomp, new Patch(Figure.Disc, 10) { Warn = 1.3f, Lasts = .3f })), Volley("Void bolt", Dark, "Shadow Bolt", 18, 1, 7, 16, 1.5f, 70, 0),
                Says("All life must be eradicated!", Ground("Mark of Kazzak", Dark, 20, 10, Hand, Grounds.Cage(3, 11, 1.3f))), From(1, Rush("The doom lord walks", 18, 9, 26)), From(1, Ground("Twisted reflection", Dark, 16, 12, Sky, Grounds.Star(7, 26, 2))), From(2, Says("I will rip the flesh from your bones!", Ground("Supreme mode", Fire, 20, 14, Sky, [.. Grounds.InAndOut(), .. Later(Grounds.InAndOut(true), 4)]))), From(2, Ground("Fel rain", Fire, 17, 12, Sky, Longer(Grounds.Hail(14, 3, 21, .1f), 2))),
            ],
        },
        ["hydross"] = b => b with
        {
            Title = "The Unstable", Tall = 7.4f, Girth = 2.0f, Bars = 6.8f, Pace = .58f, Cries = ["I cannot allow you to interfere!", "Aaghh, the poison..."], Feats =
            [
                Cut("Arm of water", 12, 6.2f, 120, .5f, "Second arm", .55f), And("Second arm", 12, 6.2f, 130, null, .42f), Often(2.4f, Ground("Water tomb", Frost, 17, 7, Hand, Grounds.Cage(2.8f, 10, 1.2f))), Often(2.2f, Ground("Vile sludge, poison", Nature, 13, 8, Hand, Longer(Grounds.Heels(4, 3.2f, .5f), 3))), Volley("Water bolts", Frost, "Frostbolt", 9, 5, 6, 23, .8f),
                Often(2, Says("Better, much better.", Then("The poisoned half", Ground("The clean half", Frost, 18, 11, Sky, new Patch(Figure.Fan, 28) { Wide = 180 * Deg, Turn = 90 * Deg, Warn = 1.5f, Lasts = .8f })))), After(Says("Aaghh, the poison...", Ground("The poisoned half", Nature, 18, 0, Sky, new Patch(Figure.Fan, 28) { Wide = 180 * Deg, Turn = -90 * Deg, Warn = 1.5f, Lasts = .8f }))),
                From(1, Ground("Tide after tide", Frost, 18, 13, Sky, Grounds.Walls(3))), From(1, Ground("Mark of corruption, slime", Nature, 15, 12, Sky, Longer(Grounds.Hail(12, 2.7f, 18, .1f), 2.4f))), From(2, Ground("Both waters", Frost, 20, 15, Sky, [.. Grounds.Halves(4, 28, 1.6f)])),
            ],
        },
        ["leotheras"] = b => b with
        {
            Title = "The Blind", Tall = 5, Girth = 1.4f, Bars = 6.6f, Pace = .94f, Cries = ["Finally, my banishment ends!", "Be gone, trifling elf. I am in control now!"], Feats =
            [
                Cut("Glaive", 11, 5.4f, 130, .4f, "Second glaive", .42f), And("Second glaive", 11, 5.4f, 130, "Both glaives", .28f), And("Both glaives", 14, 5.8f, 150, null, .42f, .7f, Great), Often(3, Says("Whirl!", Whirl("Whirlwind", 8, 4.4f, 8, 14, .38f))), Often(2, Pounce("Demon hunter's leap", 17, 4.8f, 7, 5)), Rush("Blind rage", 15, 8, 33),
                From(1, Says("I am in control now!", Ground("Chaos blast", Fire, 18, 8, Hand, Grounds.Heels(6, 3, .4f)))), From(1, Says("We all have our demons...", Pounce("Inner demon", 17, 4.6f, 9, 0, true, Dark, Grounds.Star(6, 14, 1)))), From(2, Ground("Shadow and fel", Dark, 19, 13, Sky, [.. Grounds.Star(5, 24, 2), .. Later(Grounds.Star(5, 24, 1), 3.2f)])), From(2, Then("Demon hunter's leap", Volley("Chaos bolts", Fire, "Fel Fire", 10, 7, 8, 26, .8f, 0, 0, .1f))),
            ],
        },
        ["vashj"] = b => b with
        {
            Title = "Lady of Coilfang", Tall = 6, Girth = 1.6f, Bars = 7.2f, Pace = .72f, Keep = 5, Cries = ["I did not wish to lower myself by engaging your kind, but you leave me little choice.", "Seek your mark!"], Feats =
            [
                Cut("Tail and blade", 11, 5.6f, 130, .5f, "Shock blast", .5f), And("Shock blast", 15, 6, 90, null, .5f, .7f, Great), Often(2.4f, Says("Straight to the heart!", Volley("Multi-shot", Steel, "Multi-Shot", 9, 7, 5, 34, .6f, 0, 0, .06f))), Often(2, Ground("Static charge", Nature, 13, 9, Hand, Grounds.Trail(8, 3, .38f, 1.6f))), Ground("Entangle", Nature, 14, 9, Sky, Grounds.Cage(3, 9)),
                Rush("The naga strikes", 15, 9, 28), From(1, Says("The time is now! Leave none standing!", Ground("Forked lightning", Nature, 18, 10, Hand, [Breath(50, 24, .4f, -40), Breath(50, 24, .4f, 40), Breath(46, 24, .4f) with { After = 1.1f }]))), From(1, Ground("Toxic spores, poison", Nature, 15, 12, Sky, Longer(Grounds.Hail(13, 3, 20, .14f), 5))), From(2, Says("You may want to take cover.", Ground("Lady of the tides", Frost, 21, 15, Sky, Grounds.Walls(4)))), From(2, Ground("Persuasion", Dark, 22, 17, Sky, Grounds.Maw(22, 4, 7))),
            ],
        },
        ["alar"] = b => b with
        {
            Title = "The phoenix god", Tall = 6.4f, Girth = 2.4f, Bars = 6.6f, Pace = .84f, Cries = ["Fire sings.", "It burns, and is born again."], Feats =
            [
                Cut("Talon", 11, 6, 110, .4f, "Other talon", .45f, .5f, Bite), And("Other talon", 11, 6, 120, null, .32f, .55f, Bite), Often(2.4f, Pounce("Dive bomb", 19, 5.6f, 7, 3, false, Fire, new Patch(Figure.Ring, 13) { Inner = 6, After = .5f, Warn = .9f, Lasts = .5f })), Often(2, Ground("Flame patches", Fire, 13, 8, Sky, Longer(Grounds.Heels(4, 3.4f, .6f), 5))), Volley("Feathers of fire", Fire, "Fireball", 9, 7, 6, 25, .7f, 0, 0, .08f), Ground("Melt armor", Fire, 17, 9, Breathe, Breath(80, 15, 1)),
                From(1, Often(3, Flight("Flame quills", Fire, 20, 16, 9, 0, [.. Later(Grounds.Plates(3), .4f)]))), From(1, Flight("Across the hall", Fire, 18, 15, 5, 20, new Patch(Figure.Lane, 42) { Wide = 7, Off = new(0, -4), After = .2f, Warn = 1.3f, Lasts = 2 })), From(2, Often(3, Says("Al'ar burns, and rises.", Ground("Rebirth", Fire, 24, 17, Sky, Grounds.Steps(4, 5.5f, .7f))))), From(2, Ground("Wings of fire", Fire, 18, 13, Sky, Grounds.Beam(2, 44, 6, 26, 3.4f))),
            ],
        },
        ["voidreaver"] = b => b with
        {
            Title = "Loot reaver", Tall = 9.4f, Girth = 2.8f, Bars = 7.8f, Pace = .46f, Cries = ["Alert! You are marked for extermination.", "Alternative measure commencing."], Feats =
            [
                Cut("Blade arm", 14, 7.2f, 110, .6f, "Second arm", .8f), And("Second arm", 14, 7.2f, 120, null, .6f), Often(2.6f, Says("Pounding.", new(Hit("Pounding", Way.Round, 1.0f, .9f, 9, 7.4f, 360, Stomp) with { Count = 4, Gap = .6f, High = 1.2f, Low = true, Up = 3, Away = 4 }, 0, 7, 10))), Often(3, Ground("Arcane orbs", Arcane, 17, 5, Hand, Grounds.Heels(4, 4.6f, .8f, .5f))), Smash("Knock away", 21, 10, 60, 8, 1.0f), Volley("Orb", Arcane, "Arcane Bolt", 15, 1, 6, 17, 1.7f, 45),
                From(1, Ground("Extermination pattern", Arcane, 18, 12, Sky, Grounds.Beam(4, 24, 6, 28, 3))), From(1, Says("Alternative measure commencing.", Ground("Search pattern", Arcane, 17, 12, Sky, [.. Grounds.Rows(5, 4.2f), .. Later(Grounds.Rows(5, 4.2f, 44, 0, true), 2)]))), From(2, Ground("Orbs without end", Arcane, 18, 12, Sky, Grounds.Hail(18, 3.2f, 22, .14f))),
            ],
        },
        ["kaelthas"] = b => b with
        {
            Title = "Lord of the blood elves", Tall = 5, Girth = 1.3f, Bars = 7.6f, Pace = .68f, Keep = 6, Cries = ["Selama ashal'anore!", "I have not come this far to be stopped! The future I have planned will not be jeopardized!"], Feats =
            [
                Often(2.2f, Volley("Fireball", Fire, "Fireball", 11, 2, 4.4f, 21, .9f, 30, 0, .5f)), Cut("Verdant sphere", 10, 5, 120, .7f, "Felo'melorn", .45f), And("Felo'melorn", 14, 5.4f, 130, null, .42f, .7f, Great), Often(2.2f, Ground("Flamestrike", Fire, 19, 7, Sky, Grounds.Heels(3, 4.6f, .8f, 2.6f))), Often(1.6f, Says("Let us see how your nerves hold up.", Volley("Pyroblast", Fire, "Pyroblast", 22, 1, 11, 15, 1.6f, 36, 0))),
                Pounce("Arcane step", 13, 4.4f, 9, 0, true, Arcane), From(1, Says("Anar'anel belore!", Ground("The phoenix", Fire, 17, 10, Sky, Grounds.Trail(9, 3, .36f, 4)))), From(1, Says("Having trouble staying grounded?", Ground("Gravity lapse", Arcane, 24, 17, Sky, Grounds.Maw(24, 4.4f, 7.5f)))), From(1, Ground("Nether vapor", Dark, 15, 11, Sky, Longer(Grounds.Hail(12, 3, 19, .1f), 3))),
                From(2, Says("Don't look so smug! I know what you're thinking.", Ground("Nether beams", Arcane, 20, 13, Hand, Grounds.Star(7, 28, 3)))), From(2, Says("For Quel'Thalas!", Ground("The keep burns", Fire, 21, 15, Sky, Grounds.Walls(4)))),
            ],
        },
        // ═════ Act 7 ═════
        ["zuljin"] = b => b with
        {
            Title = "Warlord of the Amani", Tall = 5.8f, Girth = 1.6f, Bars = 7.2f, Pace = .90f, Cries = ["Nobody badder dan me!", "Da Amani gonna rule again!", "Got me some new tricks, like me brudda bear!"], Feats =
            [
                Cut("One arm is enough", 12, 5.6f, 130, .4f, "Again"), And("Again", 12, 5.6f, 130, null, .38f), Often(2.2f, Whirl("Whirlwind", 9, 4.8f, 7, 12, .34f)), Volley("Grievous throw", Steel, "Heroic Throw", 15, 1, 6, 28, .9f, 60), Rush("Like me brudda bear", 16, 7, 29),
                From(1, Says("Dere be no hidin' from da eagle!", Ground("Feather vortex", Nature, 15, 10, Sky, Grounds.Heels(5, 3.6f, .5f, 2)))), From(1, Often(2.6f, Says("Let me introduce you to me new bruddas: fang and claw!", Then("Claw rage", Pounce("Lynx rush", 13, 4, 9, 0))))), After(Then("Claw rage again", Pounce("Claw rage", 13, 4, 0, 0))), After(Pounce("Claw rage again", 15, 4.4f, 0, 0)),
                From(2, Says("Ya don' have to look to da sky to see da dragonhawk!", Ground("Flame breath", Fire, 19, 8, Breathe, Grounds.Sweep(6, 260, 18, .28f)))), From(2, Ground("Pillars of fire", Fire, 18, 11, Sky, Longer(Grounds.Hail(13, 2.8f, 19, .12f), 3))), From(2, Ground("Flame whirl", Fire, 18, 13, Spin, Grounds.Beam(3, 46, 5, 22, 2.8f))),
            ],
        },
        ["winterchill"] = b => b with
        {
            Title = "Lich of the Third War", Tall = 7, Girth = 1.8f, Bars = 7.0f, Pace = .52f, Keep = 6, Cries = ["The Legion's final conquest has begun!", "Crumble and rot!"], Feats =
            [
                Often(2.2f, Volley("Icebolt", Frost, "Frostbolt", 16, 1, 3.5f, 20, 1.1f, 65, 0)), Cut("Frost armour", 13, 5.6f, 120, .8f), Often(2.4f, Says("Crumble and rot!", Ground("Death and decay", Dark, 12, 8, Sky, new Patch(Figure.Disc, 6) { OnHero = true, Warn = 1.4f, Lasts = 5 }))), Often(1.8f, Ground("Frost nova", Frost, 17, 9, Sky, [.. Grounds.InAndOut(true)])),
                Ground("Hands of the ghouls", Dark, 15, 9, Hand, Grounds.Heels(7, 2.7f, .36f)), From(1, Ground("Winter", Frost, 16, 11, Sky, Grounds.Hail(16, 2.7f, 20, .1f))), From(1, Ground("Chill of the grave", Frost, 20, 13, Sky, Grounds.Walls(3))), From(2, Says("All life must perish!", Ground("Nothing grows here", Dark, 26, 18, Sky, Grounds.Tide(2)))), From(2, Ground("Ice, line by line", Frost, 18, 13, Sky, [.. Grounds.Rows(5, 4), .. Later(Grounds.Rows(5, 4, 44, 0, true), 1.8f)])),
            ],
        },
        ["azgalor"] = b => b with
        {
            Title = "Pit lord of the Legion", Tall = 9.6f, Girth = 2.9f, Bars = 8.0f, Pace = .58f, Cries = ["Abandon all hope! The Legion has returned to finish what was begun so many years ago.", "Your doom has come!"], Feats =
            [
                Cut("Cleave", 15, 7.8f, 140, .5f, "Back again", .65f), And("Back again", 15, 7.8f, 140, null, .48f), Smash("The pit lord's blade", 24, 11.5f, 42, 7, 1.0f), Often(2.4f, Ground("Fel rain of fire", Fire, 13, 7, Sky, Longer(Grounds.Heels(5, 3.6f, .55f), 3.4f))), Ground("Howl of Azgalor", Dark, 16, 10, Roar, Waves(3, 28)),
                Often(2, Says("Your doom has come!", Ground("Doom", Dark, 22, 11, Hand, Grounds.Cage(3, 12, 1.3f)))), From(1, Rush("Four legs", 19, 8, 26, 3, 24, "Cleave")), From(1, Ground("Fel breath", Fire, 19, 10, Breathe, Breath(90, 20, 1.4f))), From(2, Ground("The gate stands open", Fire, 21, 14, Sky, [.. Grounds.Split(7, 40)])), From(2, Ground("Hyjal burns", Fire, 18, 12, Sky, Longer(Grounds.Hail(17, 3, 22, .08f), 3))),
            ],
        },
        ["archimonde"] = b => b with
        {
            Title = "The Defiler", Tall = 11.5f, Girth = 3.0f, Bars = 8.4f, Pace = .54f, Cries = ["Your resistance is insignificant!", "This world will burn!", "Manach sheek-thrish."], Feats =
            [
                Cut("Hand of the Defiler", 15, 8, 110, .5f, "Second hand", .7f), And("Second hand", 15, 8, 120, null, .5f), Often(3, Says("This world will burn!", Ground("Doomfire", Fire, 13, 8, Hand, Grounds.Trail(9, 2.6f, .44f, 3.6f)))), Often(2, Ground("Air burst", Nature, 18, 8, Sky, Grounds.Heels(3, 4.4f, .9f)) is var air ? air with { What = air.What with { Up = 13, Away = 6 } } : air),
                Says("A-kreesh!", Volley("Finger of death", Dark, "Shadow Bolt", 20, 1, 9, 21, 1.4f, 45, 0)), Ground("Fear", Dark, 13, 11, Roar, Waves(2, 30)), From(1, Ground("Grip of the Legion", Dark, 22, 12, Hand, Grounds.Cage(3, 13, 1.2f))), From(1, Ground("Soul charges", Dark, 19, 11, Sky, Grounds.Star(8, 30, 3))), From(1, Rush("He walks to the tree", 20, 10, 22, 4, 24)),
                From(2, Often(3, Says("At last it is here!", Ground("The world tree burns", Fire, 28, 18, Sky, Grounds.Tide(3)[0] with { Reach = 30, Warn = 2.5f })))), From(2, Ground("Doomfire from all sides", Fire, 20, 13, Sky, Grounds.Beam(3, 30, 7, 30, 3.4f))),
            ],
        },
        ["gorefiend"] = b => b with
        {
            Title = "The first death knight", Tall = 6, Girth = 1.6f, Bars = 7.4f, Pace = .74f, Cries = ["I was the first, you know. For me, the wheel of death has spun many times.", "I have something for you."], Feats =
            [
                Cut("Runed blade", 13, 5.8f, 130, .4f, "And death"), And("And death", 14, 6, 120, null, .42f, .65f, Great), Often(2, Says("What are you afraid of?", Ground("Shadow of death", Dark, 22, 9, Hand, Grounds.Cage(3, 11, 1.4f)))), Often(2, Volley("Incinerate", Fire, "Fireball", 10, 4, 5, 24, .9f, 30, 0)), Ground("Crushing shadows", Dark, 16, 8, Sky, Grounds.Heels(6, 3, .42f)), Rush("Ride of the dead", 17, 8, 30),
                From(1, Says("Let the dead rise.", Ground("Shadowy constructs", Dark, 14, 11, Sky, Grounds.Trail(10, 2.6f, .34f, 4)))), From(1, Ground("Doom blossoms", Dark, 17, 12, Sky, Longer(Grounds.Hail(13, 3, 19, .12f), 2.4f))), From(1, Pounce("Out of the crypt", 17, 5, 9, 0, true, Dark)), From(2, Says("The wheel spins again.", Ground("The wheel of death", Dark, 21, 14, Sky, Grounds.Beam(5, 26, 7, 26, 2.6f)))), From(2, Ground("Nobody leaves", Dark, 27, 19, Sky, Grounds.Tide(2))),
            ],
        },
        ["shahraz"] = b => b with
        {
            Title = "Mother of pleasure and pain", Tall = 7, Girth = 1.9f, Bars = 7.6f, Pace = .76f, Cries = ["So... business or pleasure?", "You seem a little tense."], Feats =
            [
                Cut("Saber lash", 11, 6.2f, 140, .3f, "Second pair of arms", .45f), And("Second pair of arms", 11, 6.2f, 140, "Third pair of arms", .28f), And("Third pair of arms", 16, 6.6f, 150, null, .42f, .75f, Great), Often(2.4f, Says("Stay close.", Ground("Fatal attraction", Dark, 22, 10, Hand, [new Patch(Figure.Disc, 4) { OnHero = true, Warn = 1.0f, Lasts = 1 }, .. Later(Grounds.Cage(3, 12), 1.4f)]))), Ground("Sinister beam", Dark, 17, 8, Hand, new Patch(Figure.Lane, 34) { Wide = 5, Warn = 1.0f, Lasts = .8f }),
                Ground("Vile beam", Nature, 16, 9, Hand, [Breath(24, 28, .8f, -26), Breath(24, 28, .8f), Breath(24, 28, .8f, 26)]), Whirl("Six blades", 9, 5, 7, 14, .32f), From(1, Ground("Silencing shriek", Dark, 16, 10, Roar, Waves(3, 26))), From(1, Ground("Wicked beams", Arcane, 19, 12, Sky, Grounds.Star(6, 28, 3))), From(2, Says("Enough. Now I shall have my fun!", Then("Six blades", Pounce("Prismatic embrace", 18, 5, 9, 0, true, Arcane)))), From(2, Ground("Beam upon beam", Arcane, 21, 14, Sky, Grounds.Beam(3, -38, 6, 28, 3))),
            ],
        },
        ["illidan"] = b => b with
        {
            Title = "The Betrayer", Tall = 6.4f, Girth = 1.7f, Bars = 8.4f, Pace = .84f, Cries = ["You are not prepared!", "I can feel your hatred.", "Behold the power... of the demon within!"], Feats =
            [
                Cut("Glaive of Azzinoth", 12, 6, 130, .4f, "Second glaive", .42f), And("Second glaive", 12, 6, 130, "Shear", .28f), And("Shear", 17, 6.4f, 80, null, .5f, .8f, Great), Often(2.2f, Ground("Flame crash", Fire, 16, 8, Great, Longer(Grounds.Heels(4, 3.4f, .5f), 5))), Often(2, Ground("Draw soul", Dark, 18, 8, Hand, Breath(70, 16, .5f))), Often(2.2f, Pounce("Leap of the hunter", 18, 5, 7, 4)), Volley("Parasitic shadowfiends", Dark, "Shadow Bolt", 11, 4, 7, 21, .8f, 70),
                From(1, Often(3, Says("Behold the flames of Azzinoth!", Flight("Eye blast", Fire, 22, 15, 9, 0, [new Patch(Figure.Lane, 44) { Wide = 4.4f, Off = new(-7, -6), Turn = 18 * Deg, After = .6f, Warn = 1.3f, Lasts = 2 }, new Patch(Figure.Lane, 44) { Wide = 4.4f, Off = new(7, -6), Turn = -18 * Deg, After = 1.8f, Warn = 1.3f, Lasts = 2 }, .. Later(Grounds.Heels(4, 3, .5f, 1.4f), 2.4f)])))), From(1, Ground("Dark barrage", Dark, 17, 10, Sky, Grounds.Hail(15, 2.8f, 20, .1f))), From(1, Whirl("The dance of the glaives", 10, 5, 8, 13, .3f)),
                From(2, Says("Behold the power... of the demon within!", Ground("Flame burst", Fire, 19, 10, Sky, [.. Grounds.InAndOut(), .. Later(Grounds.Star(6, 26, 1), 3.4f)]))), From(2, Says("Who shall be next to taste my blades?", Ground("Agonizing flames", Fire, 24, 12, Hand, Grounds.Cage(3, 14, 1.1f)))), From(2, Ground("Shadow prison", Dark, 22, 15, Sky, Grounds.Walls(4))),
            ],
        },
        ["brutallus"] = b => b with
        {
            Title = "The one who never tires", Tall = 9.6f, Girth = 2.8f, Bars = 9.0f, Might = 1.1f, Pace = .68f, Cries = ["Ah, more lambs to the slaughter!", "Bring the fight to me!", "Another day, another glorious battle!"], Feats =
            [
                Often(2.6f, Cut("Fist", 14, 7.4f, 110, .3f, "Other fist", .55f)), And("Other fist", 14, 7.4f, 110, "Stomp", .38f), And("Stomp", 19, 8, 130, null, .6f, .8f, Stomp), Often(3, Says("Perfect! Now, this is a fight!", Ground("Meteor slash", Fire, 22, 6, Great, Breath(100, 17, .6f)))), Often(1.8f, Ground("Burn", Fire, 14, 9, Hand, Grounds.Trail(9, 2.6f, .36f, 4))), Rush("Bring the fight to me", 19, 7, 27),
                Smash("Slaughter", 25, 11, 44, 8, .95f), From(1, Ground("Meteor, meteor", Fire, 19, 10, Great, [Breath(100, 17, .5f, -50), Breath(100, 17, .5f, 50) with { After = 1.1f }])), From(1, Ground("The plateau shakes", Steel, 16, 11, Stomp, Waves(4, 30))), From(2, Says("So much for a challenge!", Ground("Glorious battle", Fire, 21, 12, Great, Grounds.Sweep(6, 330, 18, .3f)))), From(2, Pounce("He jumps, too", 22, 7, 9, 4)),
            ],
        },
        ["felmyst"] = b => b with
        {
            Title = "Madrigosa, risen again", Tall = 7.4f, Girth = 3.0f, Bars = 8.0f, Pace = .58f, Cries = ["I am stronger than ever before!", "Choke on your final breath!"], Feats =
            [
                Cut("Fel claw", 13, 7, 120, .5f, "Fel jaws", .55f, .5f, Bite), And("Fel jaws", 15, 7.2f, 60, null, .42f, .6f, Bite), Often(2.2f, Ground("Corrosion, acid", Nature, 19, 7, Breathe, Breath(76, 18, 1.4f))), Often(2, Ground("Gas nova, poison", Nature, 15, 9, Sky, Longer(Grounds.Hail(11, 3.2f, 18, .1f), 3))), Often(1.8f, Says("Choke on your final breath!", Ground("Encapsulate", Arcane, 21, 10, Hand, Grounds.Cage(3, 11, 1.2f)))), Stamp("Tail", 16, 7.6f, 8, .8f),
                From(1, Often(3.4f, Says("I am stronger than ever before!", Flight("Breath of fog, poison", Nature, 24, 16, 9, 18, [new Patch(Figure.Lane, 46) { Wide = 9, Off = new(0, -4), After = .4f, Warn = 1.5f, Lasts = 1.8f }, new Patch(Figure.Lane, 46) { Wide = 7, Off = new(12, -4), After = 2.4f, Warn = 1.3f, Lasts = 1.4f }, new Patch(Figure.Lane, 46) { Wide = 7, Off = new(-12, -4), After = 2.4f, Warn = 1.3f, Lasts = 1.4f }])))), From(1, Flight("Demonic vapor, poison", Nature, 15, 17, 9, 0, Later(Grounds.Trail(10, 2.8f, .38f, 4), .5f))), From(2, Ground("Fel fog, slime", Nature, 27, 18, Sky, Grounds.Tide(3))), From(2, Ground("The dead brood", Dark, 18, 12, Roar, Waves(5, 30))),
            ],
        },
        ["kiljaeden"] = b => b with
        {
            Title = "The Deceiver", Tall = 17, Girth = 8.5f, Bars = 8.0f, Fixed = true, Grown = 1.75f, Sheds = ["b006", "b012", "b013", "b018", "b019", "b021", "b022", "b023", "b024", "b025", "b026", "b027", "b028", "b029", "b030", "b031"], Cries = ["The expendible have perished. So be it! Now I shall succeed where Sargeras could not!", "Aggghh! The powers of the Sunwell... turned against me!"], Feats =
            [
                Often(2.2f, Ground("Hand of the Deceiver", Fire, 20, 5, Great, new Patch(Figure.Lane, 38) { Wide = 6, Warn = 1.2f, Lasts = 1.2f })), Often(2, Volley("Legion lightning", Nature, "Lightning Bolt", 10, 7, 6, 30, .8f, 30, 0, .12f)), Often(2, Ground("Fire bloom", Fire, 21, 8, Hand, Grounds.Cage(3.2f, 13, 1.3f))), Often(2, Says("Another falls!", Ground("Shadow spikes", Dark, 17, 7, Sky, Grounds.Heels(8, 3, .36f, 1)))), Ground("Soul flay", Dark, 18, 8, Hand, Breath(50, 36, 1.2f)),
                From(1, Often(3.4f, Says("Chaos!", Ground("Darkness of a thousand souls", Dark, 34, 21, Sky, Grounds.Tide(2)[0] with { Reach = 44, Hole = 3.6f, Warn = 2.9f, Lasts = 1.2f })))), From(1, Says("Destruction!", Ground("Flame dart", Fire, 18, 10, Sky, Grounds.Star(9, 44, 3)))), From(1, Ground("Sinister reflection", Dark, 19, 13, Sky, Waves(5, 44))),
                From(2, Says("Oblivion!", Ground("Armageddon", Fire, 20, 11, Sky, Longer([.. Grounds.Hail(18, 3.4f, 32, .12f)], 1.6f)))), From(2, Ground("The eyes of the Deceiver", Dark, 23, 17, Hand, Grounds.Beam(3, 18, 8, 46, 4.4f))), From(2, Ground("Walls of the Sunwell", Light, 23, 17, Sky, [.. Wider(Grounds.Walls(4, 28), 44).Select(p => p with { Inner = 5, Speed = 8.4f, Gap = 28 * Deg, GapAt = p.GapAt * .22f })])),
            ],
        },
    };
}
