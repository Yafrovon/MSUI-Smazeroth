namespace Legends.Core;

/// <summary>Every number that is this game's own choice and not WoW's. All of them are working values: change them here and nowhere else.</summary>
public static class Tune
{
    // The hero. Lengths are yards, times are seconds.
    public const float Run = 8.4f, Turn = 16, Jump = 8.6f, Gravity = 21;
    public const float DodgeTime = .46f, DodgeSafe = .30f, DodgeLength = 5.6f, DodgeRefill = 1.7f, DodgeRest = .06f;
    public const int Dodges = 3, Flasks = 4;
    public const float FlaskHeal = .42f, FlaskTime = .55f;
    /// <summary>A block that begins this shortly before the blow is a parry.</summary>
    public const float ParryWindow = .20f, ParryStun = 1.9f, ParryPause = .35f;
    public const float ShieldBlock = .85f, WeaponBlock = .55f, BlockAngle = 75, BlockWalk = 3.4f;
    /// <summary>How long a button press waits for the hero to be free.</summary>
    public const float Buffer = .28f, ChainWait = .80f;
    /// <summary>What a skill costs and how soon it is ready again when a string has led to it, against using it by itself.</summary>
    public const float NearMana = 2.5f, EndCost = .7f, EndWait = .4f, EndFree = 3, LiftedTakes = .5f;
    /// <summary>What a skill at the end of a string does, measured so that one boss takes as long as he did when the skills lay on keys: three plain presses now carry one, which they did not before.</summary>
    public const float EndRage = .66f, EndMana = .85f;
    /// <summary>An enemy thrown up hangs this long, and every blow in the air holds it a little longer and hits harder.</summary>
    public const float AirTime = 1.15f, AirHold = .34f, AirMost = 3.6f, AirPower = 1.25f, DownTime = .55f;
    /// <summary>Potions: how long a sip takes, how long until the next, and how fast the hero still runs.</summary>
    public const float PotionTime = .5f, PotionWait = 1.0f, PotionPace = .8f;
    public const float RageDecay = 1.6f, RageCalm = 6, ManaBack = 5.5f, ManaPerHit = 14;
    public const float CritChance = .14f, CritPower = 1.8f, Behind = 1.2f;

    // Enemies. WoW made these for five players; this is one hero.
    /// <summary>A boss lasts one to two minutes, and whoever ignores what it announces dies. The big things that one sees coming hurt, the ordinary blows in between only wear one down.</summary>
    public const float BossBig = 1.75f, BossSmall = .54f;
    /// <summary>All heroes hit this much harder than their gear says.</summary>
    public const float Heroic = 1.12f;
    public const float FoeHealth = .155f, BossHealth = 1.44f, FoeDamage = .80f, BeastHealth = .30f, BeastDamage = 2.3f;
    /// <summary>How much harder everybody in the open land hits with each level of the hero, because good gear takes away more than half of it.</summary>
    public const float Harder = .13f;
    /// <summary>In the open, where ordinary enemies were made for one player already.</summary>
    public const float WildHealth = .74f, WildDamage = 3.7f, ProudHealth = 1.3f, ProudDamage = 1.45f;
    /// <summary>Who stands this near to somebody who saw the hero comes along.</summary>
    public const float Sight = 15, PullTogether = 8, Leash = 48;
    /// <summary>How many may swing at the hero at once. The others circle and wait.</summary>
    public const int Swinging = 2;
    /// <summary>An instant spell still needs a raised hand. This long.</summary>
    public const float InstantTell = .34f, BoltSpeed = 17;
    /// <summary>A stomp stuns the same enemy for less each time, until it has been left alone for a while.</summary>
    public static readonly float[] QuakeAgain = [1, .65f, .4f]; public const float QuakeForget = 9;
    // How fast the hero still runs while he strikes or uses a skill. The pace of the fight must not break off for it.
    public const float LightPace = .85f, HeavyPace = .7f, SkillPace = .9f, CastPace = .72f;
    /// <summary>Share of health that a blow has to take to make somebody flinch.</summary>
    public const float Flinch = .07f;

    // Dying.
    public const float DeathToll = .10f; public const int LeastToll = 50;
}
