namespace Sanzen.Core.Levels;

/// <summary>I punti che contano di un luogo (ARCHITETTURA §7.5). Per ora si leggono e si controllano: li usano le card dopo.</summary>
public enum LevelMarkerKind
{
    Start,
    Exit,
    Portal,
    DungeonEntrance,
    Enemy,
    Loot,
    Breakable,
    OreNode,
    HerbNode,
    Plot,
    Bed,
    Chest,
    Merchant,
    Light,
}
