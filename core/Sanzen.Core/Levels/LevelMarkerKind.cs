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

    /// <summary>Un punto con un nome (SNZ-40), che il gioco cerca per nome, come quelli della sala del boss (<see cref="BossPoints"/>): <c>punto &lt;x&gt; &lt;strato&gt; &lt;z&gt; &lt;nome&gt;</c>.</summary>
    Point,

    /// <summary>
    /// Il posto dell'albero della classe, alla gilda (SNZ-351, D-98): con E apre la schermata dell'albero. <c>albero_classe &lt;x&gt; &lt;strato&gt; &lt;z&gt;</c>;
    /// nelle stanze del dungeon non offre niente (<see cref="PlaceUse"/>).
    /// </summary>
    ClassTree,

    /// <summary>La bacheca degli incarichi della gilda (SNZ-368, docs/BACHECA_QUEST.md §1): <c>bacheca &lt;x&gt; &lt;strato&gt; &lt;z&gt;</c>; con E si legge.</summary>
    QuestBoard,

    /// <summary>
    /// Il bancone delle segretarie della gilda (SNZ-368): <c>bancone &lt;x&gt; &lt;strato&gt; &lt;z&gt; &lt;dialogo&gt;</c>, col dialogo di
    /// <c>dialoghi.json</c> che E apre: si parla con la segretaria, si consegnano gli incarichi e si ritira il premio.
    /// </summary>
    QuestDesk,
}
