namespace Arpg.Core;

// The few types that the runtime borrowed from SuperUI-ARPG needs from that project's core.
public enum GearSlot { MainHand, OffHand, Head, Shoulder, Chest, Hands, Wrist, Waist, Legs, Feet, Neck, Ring1, Ring2, Back, Shirt, Tabard, Trinket1, Trinket2, Ranged }
public sealed record AppearanceReference
{
    public string? Race { get; init; }
    public string? Sex { get; init; }
    public int? SkinId { get; init; }
    public int? FaceId { get; init; }
    public int? HairStyleId { get; init; }
    public int? HairColorId { get; init; }
    public int? FacialHairId { get; init; }
}
public sealed record ExteriorBuilding(int Col, int Row, float MinX, float MaxX, float MinY, float MaxY)
{
    public bool Covers(float x, float y, float margin = 0) => x >= MinX - margin && x <= MaxX + margin && y >= MinY - margin && y <= MaxY + margin;
}
public static class HeroIdentity
{
    public static readonly string[] Races = ["Human", "Orc", "Dwarf", "Night Elf", "Undead", "Tauren", "Gnome", "Troll", "", "Blood Elf", "Draenei"];
    public static int Number(string race) => Array.IndexOf(Races, race) + 1;
}
