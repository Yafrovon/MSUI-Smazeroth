namespace Legends.Duel;

/// <summary>How hard a boss strikes, how little it rests and how many full bars it has. Measured, not guessed: `duels fit 1,2,3,4,5,6,7` lets every class fight each of them in the armour of its act, and changes these three until heroes win as often as the act wants: nine times in ten in the first, about two times in three against the last of all.</summary>
public static partial class Bosses
{
    static readonly Dictionary<string, (float Might, float Haste, float Bars)> Measured = new()
    {
        ["vancleef"] = (0.9f, 1, 4), ["arugal"] = (1.31f, 1.28f, 4.5f), ["herod"] = (0.92f, 1, 4.4f), ["theradras"] = (0.88f, 1, 5.4f),
        ["thaurissan"] = (0.78f, 0.78f, 4.8f), ["gandling"] = (0.92f, 1, 4.6f), ["rivendare"] = (1.08f, 1, 5.2f), ["drakkisath"] = (1.2f, 1.64f, 7),
        ["lucifron"] = (1.6f, 1.9f, 6.3f), ["magmadar"] = (1.6f, 1.9f, 7.1f), ["geddon"] = (0.85f, 0.61f, 5.2f), ["golemagg"] = (0.78f, 0.78f, 6.4f),
        ["majordomo"] = (1.44f, 1, 5.4f), ["mandokir"] = (1.31f, 1, 5.2f), ["hakkar"] = (1.31f, 1.28f, 7.1f), ["ragnaros"] = (0.75f, 1, 6.4f),
        ["onyxia"] = (1.31f, 1, 6.4f), ["vaelastrasz"] = (1.25f, 1, 5.8f), ["broodlord"] = (1.6f, 1.9f, 7.3f), ["chromaggus"] = (1.6f, 1.9f, 8.1f),
        ["nefarian"] = (0.79f, 0.78f, 7.2f), ["ossirian"] = (1.23f, 1, 6.6f), ["veklor"] = (0.85f, 0.61f, 6), ["cthun"] = (1.14f, 1, 6.6f),
        ["azuregos"] = (1.44f, 1, 6.6f), ["anubrekhan"] = (1.2f, 1.9f, 7.8f), ["faerlina"] = (0.88f, 1, 5.8f), ["patchwerk"] = (1.26f, 1.28f, 8.6f),
        ["thaddius"] = (1.4f, 1, 7), ["sapphiron"] = (1.09f, 1, 7.4f), ["kelthuzad"] = (1.4f, 1, 7.4f), ["kargath"] = (1.33f, 1, 6),
        ["aeonus"] = (1.6f, 1.9f, 8.1f), ["murmur"] = (1.31f, 1.64f, 7.7f), ["attumen"] = (1.31f, 1.28f, 6.5f), ["curator"] = (0.93f, 1, 6.8f),
        ["malchezaar"] = (1.09f, 1, 7.2f), ["gruul"] = (1.27f, 1, 8), ["magtheridon"] = (0.79f, 1, 8), ["kazzak"] = (1.32f, 1.28f, 8.2f),
        ["hydross"] = (1.37f, 1.64f, 7.9f), ["leotheras"] = (1, 1, 6.6f), ["vashj"] = (1.37f, 1.28f, 7.8f), ["alar"] = (0.96f, 1, 6.6f),
        ["voidreaver"] = (1.44f, 1, 7.8f), ["kaelthas"] = (0.72f, 0.75f, 7.4f), ["zuljin"] = (1.4f, 1, 7.2f), ["winterchill"] = (1.4f, 1, 7),
        ["azgalor"] = (1.27f, 1, 8), ["archimonde"] = (0.85f, 0.78f, 8.4f), ["gorefiend"] = (1.27f, 1, 7.4f), ["shahraz"] = (1.27f, 1, 7.6f),
        ["illidan"] = (1.09f, 1, 8.4f), ["brutallus"] = (1.25f, 1, 9), ["felmyst"] = (1.4f, 1, 8), ["kiljaeden"] = (1.4f, 1, 8),
    };
}
