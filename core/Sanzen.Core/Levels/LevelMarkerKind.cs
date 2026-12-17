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

    /// <summary>Una struttura in cui si lavora (SNZ-27), con l'id di <c>strutture.json</c>: <c>struttura &lt;x&gt; &lt;strato&gt; &lt;z&gt; &lt;struttura&gt;</c>.</summary>
    Structure,

    /// <summary>La grande cassa del gruppo (SNZ-254), che si apre e raccoglie le cose comuni di chi arriva: <c>grande_cassa &lt;x&gt; &lt;strato&gt; &lt;z&gt;</c>.</summary>
    GroupChest,
}
