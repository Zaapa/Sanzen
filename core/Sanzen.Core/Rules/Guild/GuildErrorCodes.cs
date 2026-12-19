namespace Sanzen.Core.Rules.Guild;

/// <summary>
/// I codici dei no della bacheca e del bancone della gilda (SNZ-366, docs/BACHECA_QUEST.md §1): stabili, e a schermo con
/// <c>error.&lt;codice&gt;</c>. Il dettaglio dell'errore è l'ID dell'annuncio di cui si parla.
/// </summary>
public static class GuildErrorCodes
{
    /// <summary>L'annuncio non è sulla bacheca del giocatore questa settimana.</summary>
    public const string NotOnBoard = "quest_not_on_board";

    /// <summary>La quest è già presa e non consegnata.</summary>
    public const string AlreadyActive = "quest_already_active";

    /// <summary>La quest è già stata consegnata questa settimana: una volta per giocatore per settimana.</summary>
    public const string AlreadyDone = "quest_already_done";

    /// <summary>Il giocatore ha già tutte le quest attive che può avere (<c>guild.activePerPlayer</c>).</summary>
    public const string TooManyActive = "quest_too_many_active";

    /// <summary>Al bancone: la quest non è fra quelle prese (mai presa, già consegnata o scaduta al reset).</summary>
    public const string NotActive = "quest_not_active";

    /// <summary>Al bancone: il conto della quest non è pieno.</summary>
    public const string NotReady = "quest_not_ready";

    /// <summary>Al bancone: per una raccolta, lo zaino non ha abbastanza oggetti.</summary>
    public const string MissingItems = "quest_missing_items";
}
