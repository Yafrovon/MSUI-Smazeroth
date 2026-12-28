using System.Numerics;
namespace Legends.Core;

public enum Way { Swing, Leap, Rush, Bolt, Rain, Ring, Buff, Heal, Call, Guard, /* breath or spray in front */ Cone, /* draws the hero near */ Pull, /* the floor itself, see `Grounds` */ Floor }

/// <summary>
/// One thing an enemy can do. `Tell` is the time from the first sign to the blow. Ordinary enemies cast at once, so their spells only have the moment of a raised hand; `Slow` marks a real cast of a boss or healer that can be interrupted.
/// `Power` counts in the enemy's ordinary hits, `Near` and `Far` say from where it is tried, `Reach` and `Arc` what it hits.
/// </summary>
public sealed record Move(string Name, Way Way, float Power, float Near, float Far, float Tell, float Rest, float Wait, string[] Clip)
{
    public float Reach = 3.2f, Arc = 100, Stun, Push, Chill, ChillTime, Speed = Tune.BoltSpeed, Radius = 3.4f, Delay = 1, Lasts, Spread = 12, Below = 1, Turn = .6f; public int Count = 1, /* who comes when it calls */ Calls; public bool Heavy, Unblockable, Slow, Once, Steady; public School School = School.Steel; public string? Then, Say, Fx; /// <summary>What the floor does. It strikes with `Power` and then burns with a third of it, twice a second.</summary>
    public Patch[]? Ground; /// <summary>How long the floor keeps working after the move. The boss does not wait for it: it walks at the hero with `StirPace` of its speed and goes on striking and shooting, but starts nothing else on the floor.</summary>
    public float Stir, StirPace = .6f;
}
public sealed record Breed(string Name, float Keep, Move[] Moves) { public float Pace = 6.2f, Size = 1, /* times the usual health of a boss */ Sturdy = 1, /* times the damage WoW gave it */ Strong = 1, /* how far the ring reaches in which one is locked up with it, from where it stands at first */ Arena; /// <summary>How much of its strength goes into a move.</summary>
    public float Weight(Move m) => !Boss || Small ? 1 : m.Way is Way.Floor or Way.Cone or Way.Ring or Way.Rain or Way.Rush or Way.Leap || m.Unblockable ? Tune.BossBig : Tune.BossSmall; /// <summary>What a boss calls out as its second and its third part begin.</summary>
    public string[] Cries = []; public bool Beast, Boss, Shy, Stout, /* a named one in the open: a small boss */ Small; public float Sight = Tune.Sight; }

/// <summary>Who does what in Hellfire Ramparts. Names and spells are WoW's; how they fight is ours.</summary>
public static class Breeds
{
    static readonly string[] One = ["Attack1H", "AttackUnarmed"], Pierce = ["Attack1HPierce", "Attack1H"], Off = ["AttackOff", "Attack1H"], Two = ["Attack2H", "Attack1H"], Big = ["Special2H", "Attack2H"], Bite = ["AttackUnarmed"], Shoot = ["AttackBow", "AttackRifle", "AttackThrown"], Hand = ["SpellCastDirected", "SpellCast", "AttackUnarmed"], Sky = ["SpellCastOmni", "SpellCastArea", "SpellCastDirected"], Roar = ["BattleRoar", "EmoteRoar", "AttackUnarmed"], Hop = ["JumpStart", "AttackUnarmed"], Stab = ["Special1H", "Attack1H"], Stomp = ["DragonStomp", "Special2H", "Attack2H"], Upper = ["AttackUnarmed", "Kick"];
    static Breed Dual(string name) => new(name, 0,
    [
        new("Slash", Way.Swing, .6f, 0, 3.4f, .42f, .10f, 0, One) { Then = "Second slash" }, new("Second slash", Way.Swing, .6f, 99, 99, .24f, .12f, 0, Off) { Then = "Last slash" }, new("Last slash", Way.Swing, 1, 99, 99, .40f, .75f, 0, Stab) { Push = 1 },
        new("Kidney Shot", Way.Rush, .7f, 5, 11, .5f, .8f, 9, Stab) { Stun = .8f, Heavy = true, Reach = 2.2f, Speed = 19 },
    ]) { Pace = 6.6f };
    public static readonly Dictionary<int, Breed> All = new()
    {
        [17271] = new("Bonechewer Destroyer", 0,
        [
            new("Cleave", Way.Swing, 1.1f, 0, 4, .62f, .7f, 0, Two) { Reach = 4.2f, Arc = 130 }, new("Mortal Strike", Way.Swing, 1.9f, 0, 4, .85f, .95f, 7, Big) { Reach = 4.4f, Arc = 70, Heavy = true, Push = 2 },
            new("Knock Away", Way.Swing, .8f, 0, 3.4f, .45f, .8f, 11, ["Kick", "ShieldBash"]) { Heavy = true, Push = 7, Arc = 80 },
        ]) { Pace = 5.4f, Stout = true },
        [17270] = new("Bleeding Hollow Archer", 13,
        [
            new("Shoot", Way.Bolt, .75f, 5, 28, .42f, .95f, 0, Shoot) { Speed = 25 }, new("Multi-Shot", Way.Bolt, .7f, 5, 22, .42f, 1, 8, Shoot) { Count = 3, Spread = 14, Speed = 23 },
            new("Aimed Shot", Way.Bolt, 1.7f, 9, 30, .95f, 1, 11, Shoot) { Speed = 38, Heavy = true, Turn = .8f }, new("Kick", Way.Swing, .5f, 0, 3, .35f, .6f, 5, ["Kick", "AttackUnarmed"]) { Push = 5, Heavy = true },
        ]) { Shy = true },
        [17269] = new("Bleeding Hollow Darkcaster", 14,
        [
            new("Scorch", Way.Bolt, .8f, 4, 26, Tune.InstantTell, 1.1f, 0, Hand) { School = School.Fire }, new("Rain of Fire", Way.Rain, .55f, 4, 26, .45f, 1.2f, 9, Sky) { School = School.Fire, Radius = 4.4f, Delay = .9f, Lasts = 3.6f },
            new("Staff", Way.Swing, .6f, 0, 3, .4f, .8f, 3, One) { Push = 2 },
        ]) { Shy = true },
        [17478] = new("Bleeding Hollow Scryer", 14,
        [
            new("Shadow Bolt", Way.Bolt, 1, 4, 27, Tune.InstantTell, 1.35f, 0, Hand) { School = School.Shadow, Speed = 15, Radius = .8f }, new("Fear", Way.Bolt, .1f, 3, 16, .5f, 1, 14, Sky) { School = School.Shadow, Speed = 9, Stun = 1.2f, Radius = 1.1f },
            new("Fel Infusion", Way.Buff, 0, 0, 30, .5f, .6f, 16, Sky) { School = School.Shadow, Lasts = 8 }, new("Staff", Way.Swing, .6f, 0, 3, .4f, .8f, 3, One) { Push = 2 },
        ]) { Shy = true },
        [17264] = Dual("Bonechewer Ravener"), [17517] = Dual("Hellfire Sentry"),
        [17259] = new("Bonechewer Hungerer", 0,
        [
            new("Strike", Way.Swing, .8f, 0, 3.4f, .45f, .5f, 0, One), new("Chop", Way.Swing, .8f, 0, 3.4f, .45f, .5f, 2, Pierce) { Then = "Strike" }, new("Demoralizing Shout", Way.Ring, .3f, 0, 6, .6f, .8f, 14, Roar) { Radius = 6, Chill = .4f, ChillTime = 3, Delay = 0 },
        ]),
        [17281] = new("Bonechewer Ripper", 0,
        [
            new("Rip", Way.Swing, .7f, 0, 3.2f, .34f, .12f, 0, One) { Then = "Tear" }, new("Tear", Way.Swing, .7f, 99, 99, .22f, .5f, 0, Off), new("Jump", Way.Leap, 1.2f, 6, 14, .4f, .7f, 6, Hop) { Radius = 2.8f, Heavy = true, Speed = 17 },
            new("Enrage", Way.Buff, 0, 0, 40, .5f, .3f, 99, Roar) { Below = .35f, Once = true, Lasts = 30, School = School.Fire },
        ]) { Pace = 7.2f },
        [17280] = new("Shattered Hand Warhound", 0,
        [
            new("Bite", Way.Swing, .8f, 0, 2.8f, .32f, .7f, 0, Bite) { Reach = 2.8f, Arc = 80 }, new("Pounce", Way.Leap, 1.2f, 5, 11, .38f, .8f, 5, Hop) { Radius = 2, Speed = 16 },
        ]) { Pace = 7.8f, Beast = true },
        [17455] = new("Bonechewer Beastmaster", 0,
        [
            new("Strike", Way.Swing, .8f, 0, 3.4f, .42f, .4f, 0, One) { Then = "Uppercut" }, new("Uppercut", Way.Swing, 1.3f, 99, 99, .5f, .9f, 0, Upper) { Heavy = true, Push = 5 }, new("Battle Shout", Way.Buff, 0, 0, 40, .6f, .4f, 18, Roar) { Lasts = 10, School = School.Holy },
        ]),
        [17309] = new("Hellfire Watcher", 13,
        [
            new("Shadow Bolt", Way.Bolt, .9f, 4, 26, Tune.InstantTell, 1.6f, 0, Hand) { School = School.Shadow, Speed = 15, Radius = .8f }, new("Heal", Way.Heal, .16f, 0, 40, 2, .5f, 10, Sky) { School = School.Holy, Slow = true },
        ]) { Shy = true },
        [17306] = new("Watchkeeper Gargolmar", 0,
        [
            new("Slash", Way.Swing, .8f, 0, 5, .55f, .12f, 0, Two) { Reach = 5.4f, Arc = 120, Then = "Backhand" }, new("Backhand", Way.Swing, .8f, 99, 99, .38f, .14f, 0, ["Attack2HL", "Attack2H"]) { Reach = 5.4f, Arc = 140, Then = "Overpower" },
            new("Overpower", Way.Swing, 1.4f, 99, 99, .70f, 1.25f, 0, Big) { Reach = 5.8f, Arc = 70, Heavy = true, Push = 3 },
            new("Mortal Wound", Way.Swing, 1.9f, 0, 5, 1.05f, 1.3f, 11, Big) { Reach = 6, Arc = 55, Unblockable = true, Heavy = true, Push = 3, Turn = .72f, Fx = "Mortal Wound" },
            new("Surge", Way.Rush, 1.6f, 8, 30, .85f, 1.5f, 9, Roar) { Reach = 3.4f, Speed = 30, Heavy = true, Push = 8, Turn = .75f, Steady = true, Say = "One little hero, all alone? Good. No line at the pot tonight.", Fx = "Surge" },
            new("Shock wave", Way.Floor, 1.1f, 0, 15, .8f, 1.1f, 12, Stomp) { Ground = Grounds.Shock(1), Push = 4, Below = .85f, Heavy = true }, new("Three shock waves", Way.Floor, 1.1f, 0, 15, .9f, 1.1f, 17, Stomp) { Stir = 2.8f, StirPace = .8f, Ground = Grounds.Shock(3), Push = 4, Below = .5f, Heavy = true, Steady = true, Say = "Hop, little one. Hop!" },
            new("Split the ground", Way.Floor, 1.2f, 0, 20, .9f, .8f, 14, Big) { Stir = 3, StirPace = .9f, Ground = Grounds.Split(), Heavy = true, Push = 2 },
            new("Call the watchers", Way.Call, 0, 0, 60, .8f, .5f, 99, Roar) { Below = .5f, Once = true, Say = "Watchers! Earn your keep!", Steady = true },
            new("Retaliation", Way.Guard, 2.2f, 0, 7, .5f, 3.4f, 16, ["Ready2H", "Ready1H"]) { Below = .4f, Lasts = 3.4f, Steady = true, Fx = "Retaliation", Say = "Go on. Hit me. I dare you." },
        ]) { Boss = true, Pace = 6, Sight = 24, Sturdy = 1.75f, Arena = 22, Cries = ["You still stand? Good. I was getting bored.", "Enough! I will grind you into the stones!"] },
        [17308] = new("Omor the Unscarred", 3.6f,
        [
            new("Shadow Bolt", Way.Bolt, .7f, 0, 34, .45f, .7f, .6f, Hand) { School = School.Shadow, Speed = 17, Radius = .9f, Count = 3, Spread = 16 }, new("Shadow storm", Way.Bolt, .7f, 0, 40, 1.4f, 1.2f, 13, Sky) { School = School.Shadow, Speed = 11, Radius = 1, Count = 14, Spread = 25.7f, Slow = true, Below = .8f },
            new("Bane of Treachery", Way.Floor, .95f, 8, 40, .6f, .9f, 10, Hand) { School = School.Shadow, Ground = Grounds.Heels(5), Heavy = true, Say = "Run, then." }, new("Treachery underfoot", Way.Floor, .8f, 0, 8, .5f, .5f, 7, Hand) { School = School.Shadow, Ground = Grounds.Heels(3, 2.7f, .55f), Heavy = true }, new("Endless treachery", Way.Floor, .95f, 8, 40, .6f, .9f, 14, Hand) { School = School.Shadow, Ground = Grounds.Heels(9, 3.4f, .42f), Heavy = true, Below = .5f }, new("Claw", Way.Swing, 1, 0, 5, .55f, .8f, 3, One) { Reach = 5.4f, Arc = 130, Push = 3 },
            new("Wheel of shadow", Way.Floor, .9f, 0, 40, .9f, .9f, 24, Sky) { Stir = 6.8f, StirPace = .62f, School = School.Shadow, Ground = Grounds.Wheel(3, .55f, 6), Below = .92f, Steady = true, Say = "Round and round. They all fall in the end." }, new("Great wheel of shadow", Way.Floor, .9f, 0, 40, .9f, .9f, 21, Sky) { Stir = 7.8f, StirPace = .7f, School = School.Shadow, Ground = Grounds.Wheel(4, -.62f, 7), Below = .45f, Steady = true },
            new("Call hounds", Way.Call, 0, 0, 60, .8f, .5f, 24, Roar) { Below = .85f, Calls = 17540, Count = 2, Say = "Up, my darlings. Supper came to us.", Steady = true },
        ]) { Boss = true, Pace = 6.5f, Sight = 26, Strong = .85f, Arena = 24, Cries = ["You bleed so prettily. More.", "Nobody leaves a mark on me. Nobody!"] },
        // The end of the Ramparts: first the rider on foot while his dragon spits from above, then the dragon itself.
        [17537] = new("Vazruden", 0,
        [
            new("Cut", Way.Swing, .75f, 0, 4, .48f, .12f, 0, One) { Reach = 4.2f, Arc = 110, Then = "Back cut" }, new("Back cut", Way.Swing, .75f, 99, 99, .34f, .12f, 0, Pierce) { Reach = 4.2f, Arc = 120, Then = "Revenge" }, new("Revenge", Way.Swing, 1.5f, 99, 99, .72f, 1.2f, 0, Big) { Reach = 4.8f, Arc = 80, Heavy = true, Push = 3 },
            new("Run down", Way.Rush, 1.4f, 9, 28, .75f, 1.3f, 9, Roar) { Reach = 3, Speed = 27, Heavy = true, Push = 7, Turn = .75f, Steady = true, Fx = "Surge" }, new("Point of the spear", Way.Swing, 1.8f, 0, 5, 1, 1.2f, 11, Pierce) { Reach = 6.4f, Arc = 40, Unblockable = true, Heavy = true, Turn = .7f, Fx = "Mortal Wound" },
            new("Leap", Way.Leap, 1.3f, 8, 18, .45f, .9f, 8, Hop) { Radius = 3.4f, Heavy = true, Speed = 18, Below = .7f },
        ]) { Boss = true, Pace = 6.8f, Sight = 40, Strong = 2.7f, Arena = 26 },
        [17536] = new("Nazan", 0,
        [
            new("Claw", Way.Swing, .8f, 0, 6, .55f, .5f, 0, Bite) { Reach = 6.6f, Arc = 110, Then = "Bite" }, new("Bite", Way.Swing, 1.2f, 99, 99, .6f, 1.1f, 0, Bite) { Reach = 7, Arc = 60, Heavy = true, Push = 3 },
            new("Cone of fire", Way.Cone, 1.08f, 0, 13, 1.3f, 1.3f, 9, Sky) { School = School.Fire, Reach = 15, Arc = 58, Unblockable = true, Heavy = true, Turn = .42f, Fx = "Flame Breath" }, new("Fireball", Way.Bolt, .95f, 7, 40, .5f, .8f, 3, Hand) { School = School.Fire, Speed = 18, Radius = .9f, Count = 3, Spread = 17 },
            new("Liquid fire", Way.Rain, .7f, 0, 40, .7f, .9f, 12, Sky) { School = School.Fire, Radius = 4.4f, Delay = 1.1f, Lasts = 8, Count = 3, Spread = 9 }, new("Far fire, near fire", Way.Floor, 1.2f, 0, 40, .8f, 1.2f, 17, Sky) { Stir = 3.6f, StirPace = .45f, School = School.Fire, Ground = Grounds.InAndOut(), Heavy = true, Steady = true, Fx = "Flame Breath" }, new("Near fire, far fire", Way.Floor, 1.2f, 0, 40, .8f, 1.2f, 19, Sky) { Stir = 3.6f, StirPace = .45f, School = School.Fire, Ground = Grounds.InAndOut(true), Heavy = true, Steady = true, Below = .55f, Fx = "Flame Breath" }, new("Beat of wings", Way.Ring, .9f, 0, 9, .85f, .9f, 13, Roar) { Radius = 10, Delay = .1f, Push = 9, Heavy = true, Below = .7f },
        ]) { Boss = true, Pace = 6, Sight = 60, Strong = .72f, Arena = 26 },
        // The Blood Furnace.
        [17381] = new("The Maker", 0,
        [
            new("Slash", Way.Swing, .7f, 0, 4, .5f, .12f, 0, One) { Reach = 4.4f, Arc = 110, Then = "Stab" }, new("Stab", Way.Swing, 1.1f, 99, 99, .55f, .9f, 0, Pierce) { Reach = 4.8f, Arc = 60, Heavy = true },
            new("Acid flasks", Way.Rain, .7f, 0, 40, .6f, .8f, 8, Hand) { School = School.Nature, Radius = 3.6f, Delay = 1, Lasts = 7, Count = 3, Spread = 8, Fx = "Acid Spit" }, new("Exploding flask", Way.Rain, 1.3f, 0, 40, .5f, .9f, 10, Hand) { School = School.Fire, Radius = 5, Delay = 1.25f, Heavy = true, Push = 9 },
            new("Bolt of the forge", Way.Bolt, .8f, 7, 36, .4f, .7f, 3, Hand) { School = School.Shadow, Speed = 18, Count = 3, Spread = 15, Fx = "Shadow Bolt" }, new("Gaze", Way.Bolt, .3f, 0, 30, 1.1f, .9f, 15, Sky) { School = School.Shadow, Speed = 10, Stun = 1.8f, Radius = 1.2f, Slow = true, Fx = "Shadow Bolt" },
            new("Acid under the plates", Way.Floor, 1.1f, 0, 40, .8f, .9f, 18, Sky) { Stir = 4.2f, StirPace = .75f, School = School.Nature, Ground = Grounds.Plates(), Fx = "Acid Spit", Say = "Mind the floor. Or do not." }, new("Acid under all plates", Way.Floor, 1.1f, 0, 40, .8f, .9f, 21, Sky) { Stir = 8.6f, StirPace = .75f, School = School.Nature, Ground = Grounds.Plates(4), Below = .4f, Fx = "Acid Spit", Steady = true },
            new("Open the tubes", Way.Call, 0, 0, 60, .8f, .6f, 99, Roar) { Below = .72f, Once = true, Calls = 17398, Count = 2, Steady = true, Say = "Fresh ones! Out with you, and mind the glass." }, new("Open all of them", Way.Call, 0, 0, 60, .8f, .6f, 99, Roar) { Below = .36f, Once = true, Calls = 17398, Count = 3, Steady = true, Say = "My work is not finished! Hold that one down!" },
        ]) { Boss = true, Pace = 6.2f, Sight = 26, Sturdy = 1.25f, Strong = .6f, Arena = 21, Cries = ["Fascinating. You do not break where the others break.", "Then spill! Spill all of it!"] },
        [17380] = new("Broggok", 0,
        [
            new("Slam", Way.Swing, 1.1f, 0, 6, .7f, .7f, 0, Bite) { Reach = 6.4f, Arc = 100 }, new("Crush", Way.Swing, 1.8f, 0, 6, 1, 1.2f, 9, Bite) { Reach = 7, Arc = 60, Heavy = true, Push = 5 },
            new("Slime spray", Way.Cone, 1.4f, 0, 13, 1.3f, 1.2f, 9, Sky) { School = School.Nature, Reach = 14, Arc = 60, Unblockable = true, Turn = .42f, Chill = .5f, ChillTime = 3, Fx = "Acid Spit" }, new("Poison cloud", Way.Rain, .6f, 0, 40, .5f, .9f, 7, Sky) { School = School.Nature, Radius = 5, Delay = 1, Lasts = 16, Fx = "Acid Spit" },
            new("The slime rises", Way.Floor, 1.4f, 0, 40, .9f, 1.4f, 21, Sky) { Stir = 3.6f, StirPace = .5f, School = School.Nature, Ground = Grounds.Tide(3), Below = .9f, Fx = "Acid Spit", Steady = true, Heavy = true, Say = "Drrrown..." },
            new("Poison volley", Way.Bolt, .7f, 5, 40, .5f, .8f, 4, Hand) { School = School.Nature, Speed = 14, Radius = .9f, Count = 5, Spread = 15, Fx = "Poison Bolt" }, new("Burst", Way.Bolt, .7f, 0, 40, 1.4f, 1.2f, 14, Sky) { School = School.Nature, Speed = 9.5f, Radius = 1, Count = 16, Spread = 22.5f, Slow = true, Below = .6f, Fx = "Poison Bolt" },
        ]) { Boss = true, Pace = 5.2f, Sight = 40, Sturdy = 1.05f, Arena = 24, Cries = ["Hhhurts...", "Eat you. Eat all of you."] },
        [17377] = new("Keli'dan the Breaker", 4,
        [
            new("Shadow Bolt", Way.Bolt, .55f, 4, 40, .5f, .75f, 1.3f, Hand) { School = School.Shadow, Speed = 16, Radius = .9f, Count = 3, Spread = 17 }, new("Staff", Way.Swing, 1.1f, 0, 5, .6f, .8f, 4.5f, Two) { Reach = 5, Arc = 140, Heavy = true, Push = 4 },
            new("Come closer", Way.Pull, 0, 0, 40, .7f, .15f, 17, Sky) { School = School.Shadow, Steady = true, Then = "Burning nova", Say = "Closer... come a little closer... and burn." }, new("Burning nova", Way.Ring, 2.7f, 99, 99, 2.3f, 1.8f, 0, Sky) { School = School.Fire, Radius = 13, Delay = 0, Unblockable = true, Heavy = true, Push = 8, Steady = true },
            new("Walls of fire", Way.Floor, 1.3f, 0, 40, .9f, 1, 19, Sky) { Stir = 5, StirPace = .7f, School = School.Fire, Ground = Grounds.Walls(2), Heavy = true, Push = 3, Steady = true, Say = "There is one way through. Find it." }, new("Many walls of fire", Way.Floor, 1.3f, 0, 40, .9f, 1, 22, Sky) { Stir = 9.5f, StirPace = .7f, School = School.Fire, Ground = Grounds.Walls(4, -115), Heavy = true, Push = 3, Steady = true, Below = .5f },
            new("Fields of flame", Way.Rain, .7f, 0, 40, .6f, .8f, 10, Sky) { School = School.Fire, Radius = 4.2f, Delay = 1.1f, Lasts = 6, Count = 4, Spread = 10 }, new("Shadow storm", Way.Bolt, .7f, 0, 40, 1.4f, 1.1f, 14, Sky) { School = School.Shadow, Speed = 11, Radius = 1, Count = 14, Spread = 25.7f, Slow = true, Below = .6f },
        ]) { Boss = true, Pace = 6.2f, Sight = 40, Sturdy = 1.5f, Strong = .74f, Arena = 27, Cries = ["The circle was only the door. Come in.", "Burn with me, then!"] },
        // The machine that walks through the open land. Nobody is meant to beat it early; running is the way.
        [18733] = new("Fel Reaver", 0,
        [
            new("Sweep", Way.Swing, 1, 0, 10, .8f, .6f, 0, Bite) { Reach = 11, Arc = 150, Heavy = true, Push = 9 }, new("Trample", Way.Ring, 1.1f, 0, 11, 1, 1, 7, Stomp) { Radius = 12, Delay = .1f, Heavy = true, Push = 10, Unblockable = true }, new("The ground jumps", Way.Floor, .3f, 0, 20, 1, 1.2f, 14, Stomp) { Ground = Grounds.Shock(2, 20), Heavy = true, Push = 6 },
            new("Shell", Way.Rain, .8f, 12, 60, .7f, 1, 6, Sky) { School = School.Fire, Radius = 6, Delay = 1.3f, Heavy = true, Push = 6, Count = 3, Spread = 12 },
        ]) { Boss = true, Pace = 6.4f, Sight = 34, Stout = true },
        [17540] = new("Fiendish Hound", 0, [new("Bite", Way.Swing, .7f, 0, 2.8f, .34f, .7f, 0, Bite) { Reach = 2.8f, Arc = 80 }]) { Pace = 7.4f, Beast = true },
    };
}

public enum Mood { Still, Going, Seen, Hunting, Telling, Resting, Stunned, Home, Dead }

/// <summary>An enemy without a picture: decides what to do, and says when a blow lands. Places are the ground plane, in yards.</summary>
public sealed class Foe : Fighter
{
    public readonly Breed Breed; public readonly int Kind; public int Level; public float Damage; public Vector2 At, Home, Want; public float Facing, HomeFacing; public Mood Mood { get; private set; } public float Clock { get; private set; } public Move? Doing { get; private set; } public Vector2 Mark; public bool Swinger;
    /// <summary>Fills up under heavy blows. When it is full a boss breaks down for a while.</summary>
    public float Poise { get; private set; }
    public Action<Move>? Began, Lands; public Action? Woke, Broke, Interrupted; float stir, stirPace; /// <summary>Its floor is at work and it comes along with it.</summary>
    public bool Stirring => stir > 0; readonly float[] wait; readonly HashSet<string> done = []; readonly Random dice; float side = 1, sideLeft, stunned, bored, blind, quakeLeft, flown; int quakes; /// <summary>How long this one still hangs in the air.</summary>
    public float Air { get; private set; } /// <summary>Takes no part yet: sees nothing and cannot be hurt.</summary>
    public bool Held; public bool Fleeing { get; private set; } /// <summary>Whether a stomp has just left this one standing.</summary>
    public bool Stood { get; private set; } public float Guarding => Doing is { Way: Way.Guard } && Mood == Mood.Resting ? 1 : 0; public bool Awake => Mood is not (Mood.Still or Mood.Going or Mood.Home or Mood.Dead);
    public Foe(int kind, Breed breed, float health, float damage, int seed) { Kind = kind; Breed = breed; Name = breed.Name; Health = Most = health; Damage = damage; dice = new(seed); wait = [.. breed.Moves.Select(m => m.Wait < 90 ? m.Wait * (.2f + .5f * dice.NextSingle()) : 0)]; }
    void Set(Mood m) { Mood = m; Clock = 0; }
    public void Wake() { if (!Held && Mood is Mood.Still or Mood.Going or Mood.Home) { Set(Mood.Seen); Woke?.Invoke(); } }
    public void Leave() { if (Awake) { Doing = null; Set(Mood.Home); } }
    public void Reset() { Health = Most; Marks.Clear(); done.Clear(); stir = 0; Part = 0; Poise = 0; quakes = 0; Air = 0; Fleeing = false; At = Home; Facing = HomeFacing; Doing = null; Want = default; Set(Mood.Still); }
    static float Angle(Vector2 d) => MathF.Atan2(d.X, d.Y); public static float Off(float a, float b) { float d = (a - b) % MathF.Tau; return d > MathF.PI ? d - MathF.Tau : d < -MathF.PI ? d + MathF.Tau : d; }
    void Face(Vector2 d, float dt, float fast) { if (d.LengthSquared() > .0001f) Facing += Math.Clamp(Off(Angle(d), Facing), -fast * dt, fast * dt); }
    public Vector2 Ahead => new(MathF.Sin(Facing), MathF.Cos(Facing));

    /// <summary>`sees`: nothing stands between the two. `mine`: this one may swing now, because not too many others do.</summary>
    public void Think(float dt, Vector2 hero, bool sees, bool mine, bool heroDead)
    {
        Tick(dt); Clock += dt; stir -= dt; Want = default; quakeLeft -= dt; if (quakeLeft <= 0) quakes = 0; for (int i = 0; i < wait.Length; i++) wait[i] -= dt; if (Dead) { if (Mood != Mood.Dead) { Doing = null; Set(Mood.Dead); } return; } Poise = Math.Max(0, Poise - dt * 6);
        var to = hero - At; float far = to.Length(); if (heroDead && Awake) Leave();
        switch (Mood)
        {
            case Mood.Still: case Mood.Going: break;
            case Mood.Home: var back = Home - At; if (back.Length() < 1 || Clock > 14) { Reset(); break; } Want = Vector2.Normalize(back) * Breed.Pace * 1.3f; Face(back, dt, 10); Health = Math.Min(Most, Health + Most * dt * .3f); break;
            case Mood.Seen: Face(to, dt, 9); if (Clock > (Breed.Boss ? 1.1f : .35f)) Set(Mood.Hunting); break;
            case Mood.Stunned: if (Air > 0) { Air -= dt; flown += dt; } if (Fleeing && Air <= 0 && far > .1f) { Want = -to / far * Breed.Pace * .9f; Face(-to, dt, 10); } if (Clock >= stunned) { Fleeing = false; Set(Mood.Hunting); } break;
            case Mood.Telling:
                // The body follows the hero at first and then commits. After that a step aside is enough.
                if (Clock < Doing!.Tell * Doing.Turn) { Face(to, dt, Breed.Boss ? 7 : 9); Mark = hero; }
                if (Clock >= Doing.Tell) { var m = Doing; if (m.Stir > 0) { stir = m.Stir; stirPace = m.StirPace; } Set(Mood.Resting); Lands?.Invoke(m); } break;
            case Mood.Resting:
                if (Doing!.Way is Way.Guard) Face(to, dt, 2.6f); if (Clock >= Doing.Rest) { var then = Doing.Then is { } n && far < 7 ? Breed.Moves.First(m => m.Name == n) : null; Doing = null; if (then is not null) Begin(then); else Set(Mood.Hunting); } break;
            case Mood.Hunting: Hunt(dt, hero, to, far, sees, mine); break;
        }
        // A boss never stands about: it keeps coming while it shoots, and while the floor does its work.
        if (Breed is { Boss: true, Small: false } && !heroDead && Doing is { Way: Way.Bolt } or { Way: Way.Floor, Stir: > 0 } && Mood is Mood.Telling or Mood.Resting && (Mood == Mood.Resting || Doing.Way == Way.Bolt) && far > (Stirring ? 3 : Math.Max(4, Breed.Keep)) + 1) { Want = to / far * Breed.Pace * Pace * (Doing.Slow ? .35f : Stirring ? stirPace : .6f); if (Mood == Mood.Resting) Face(to, dt, 6); }
        // Whoever has lost sight of the hero for long gives up. Nobody stays angry behind a wall for ever.
        blind = Mood is Mood.Hunting && !sees ? blind + dt : 0; if (blind > 8 && !(Breed.Boss && !Breed.Small)) { blind = 0; Leave(); }
        if (Mood is Mood.Hunting && (At - Home).Length() > Tune.Leash * (Breed.Boss ? 1.4f : 1)) { bored += dt; if (bored > 2.5f && far > 8) { bored = 0; Leave(); } } else bored = 0;
    }
    void Hunt(float dt, Vector2 hero, Vector2 to, float far, bool sees, bool mine)
    {
        Turn(); Face(to, dt, 9); sideLeft -= dt; if (sideLeft <= 0) { side = dice.Next(3) - 1; sideLeft = .8f + 1.6f * dice.NextSingle(); } var dir = far > .01f ? to / far : new(0, 1); var across = new Vector2(dir.Y, -dir.X); float pace = Breed.Pace * Pace * (Stirring ? stirPace : 1);
        if (Clock > .12f && sees)
        {
            var can = Breed.Moves.Select((m, i) => (m, i)).Where(x => wait[x.i] <= 0 && far >= x.m.Near && far <= x.m.Far && Share <= x.m.Below && !(x.m.Once && done.Contains(x.m.Name)) && (mine || x.m.Way is not (Way.Swing or Way.Leap or Way.Rush)) && !(x.m.Way == Way.Heal && Needs?.Invoke() != true) && (!Stirring || x.m.Way is Way.Swing or Way.Bolt or Way.Call && !x.m.Slow)).ToArray();
            // What was longest in coming goes first; the plain blow is what is left.
            if (can.Length > 0) { var (m, i) = can.OrderByDescending(x => x.m.Once ? 1000 : Part > 0 && x.m.Way == Way.Floor && wait[x.i] > -.6f ? 100 : x.m.Wait + dice.NextSingle() * 4).First(); wait[i] = m.Wait * (.85f + .4f * dice.NextSingle()) * (1 - .14f * Part); done.Add(m.Name); Begin(m); return; }
        }
        float keep = Stirring ? 3 : Breed.Keep > 0 ? Breed.Keep : mine ? 2.3f + (Breed.Boss ? 1.2f : 0) : 6.5f;
        if (!sees || far > keep + (mine && Breed.Keep == 0 ? .3f : 1.5f)) Want = dir * pace; else if (Breed.Shy && far < 6) Want = -dir * pace * .62f + across * side * pace * .3f; else if (!mine || Breed.Keep > 0) Want = across * side * pace * .38f + (far < keep - 1.5f ? -dir * pace * .3f : default);
    }
    /// <summary>A dungeon boss fights in three parts. At two thirds and at one third of its health the floor comes at once, and from then on everything comes sooner.</summary>
    public int Part { get; private set; } public Action<int>? Turned; void Turn() { if (!Breed.Boss || Breed.Small) return; int p = Share < .34f ? 2 : Share < .67f ? 1 : 0; if (p <= Part) return; Part = p; for (int i = 0; i < wait.Length; i++) if (Breed.Moves[i].Way == Way.Floor && Share <= Breed.Moves[i].Below) wait[i] = 0; Turned?.Invoke(p); }
    /// <summary>For healers: whether a friend is hurt.</summary>
    public Func<bool>? Needs;
    /// <summary>Has it do one thing now. For tests.</summary>
    public void Do(Move m) { if (!Dead) Begin(m); }
    void Begin(Move m) { Doing = m; Set(Mood.Telling); Began?.Invoke(m); }
    /// <summary>A blow of the hero lands. Returns the damage.</summary>
    public float Take(Blow b)
    {
        if (Dead || Held) return 0; Stood = false; if (b.Quake)
        {
            if (Breed.Boss || Breed.Stout) { Stood = true; b = b with { Stun = Breed.Boss ? .25f : 0 }; } else { b = b with { Stun = b.Stun * Tune.QuakeAgain[Math.Min(quakes, Tune.QuakeAgain.Length - 1)] }; quakes++; quakeLeft = Tune.QuakeForget; }
        }
        bool aloft = Air > 0; float lost = Lose(b.Damage * (Mood == Mood.Stunned && Breed.Boss ? 1.35f : aloft ? Tune.AirPower : 1)); if (Dead) { Doing = null; Set(Mood.Dead); return lost; } Wake(); if (b.SlowTime > 0) if (b.Slow > 0) Put("slowed", "slow", b.Slow, b.SlowTime); else if (!Breed.Boss) Put("frozen", "root", 1, b.SlowTime);
        bool cast = Mood == Mood.Telling && Doing!.Slow; if (cast && (b.Stun > 0 || b.Heavy)) { Interrupted?.Invoke(); Stun(1.4f); return lost; }
        if (Breed.Boss) { Poise += ((b.Heavy ? 9 : 2.5f) + b.Stun * 7 + b.Lift * 6) * b.Stagger; if (Poise >= 100 && !Doing.IsSteady()) { Poise = 0; Broke?.Invoke(); Stun(3); } return lost; }
        // Into the air, or held there a little longer. Whoever is too heavy only staggers.
        if (Breed.Stout && b.Lift > 0) { Stun(.45f * b.Stagger); return lost; }
        if (b.Lift > 0 && !aloft) { Air = Tune.AirTime * b.Lift; flown = 0; Fleeing = false; stunned = Air + Tune.DownTime; Doing = null; Set(Mood.Stunned); return lost; }
        if (aloft) { if (b.Heavy && b.Push > 0) { Air = Math.Min(Air, .12f); stunned = Clock + .12f + Tune.DownTime + b.Stun; } else if (flown < Tune.AirMost) { Air += Tune.AirHold; stunned = Clock + Air + Tune.DownTime; } return lost; }
        if (b.Fear && !Stood) { Stun(b.Stun); Fleeing = true; return lost; }
        if (b.Stun > 0) Stun(b.Stun); else if (b.Heavy || lost / Most > Tune.Flinch && Mood != Mood.Telling) { if (!(Mood == Mood.Telling && Doing!.Heavy && !b.Heavy)) Stun((b.Heavy ? .5f : .22f) * Math.Min(1.8f, b.Stagger)); }
        return lost;
    }
    public void Stun(float time) { if (Dead) return; if (Mood == Mood.Stunned && stunned - Clock > time) return; Doing = null; Fleeing = false; stunned = time; Set(Mood.Stunned); }
    public float StunLeft => Mood == Mood.Stunned ? stunned - Clock : 0;
}
static class MoveIs { public static bool IsSteady(this Move? m) => m is { Steady: true }; }
