namespace Sanzen.Net;

/// <summary>
/// I codici degli esiti del relay (ARCHITETTURA §6.2, A-27); la UI li traduce con <c>error.&lt;codice&gt;</c>.
/// Quelli di «Ospita» stanno accanto al codice d'invito, quelli di «Unisciti» in fondo alla schermata.
/// </summary>
public static class RelayErrors
{
    /// <summary>Ospita: il relay non ha risposto entro <c>relay.openTimeoutSeconds</c> (codice di formato 1).</summary>
    public const string Unreachable = "relay.unreachable";

    /// <summary>Ospita: c'è il relay ma nelle Opzioni manca la chiave del gruppo.</summary>
    public const string KeyMissing = "relay.key_missing";

    /// <summary>Ospita: il relay non riconosce la chiave del gruppo (o quella delle Opzioni non è valida).</summary>
    public const string KeyWrong = "relay.key_wrong";

    /// <summary>Ospita: l'orologio di questo PC è troppo lontano da quello del relay (più di 60 s).</summary>
    public const string ClockSkew = "relay.clock_skew";

    /// <summary>Ospita: il relay ha già tutte le partite che può tenere.</summary>
    public const string Full = "relay.full";

    /// <summary>Ospita: il relay parla un'altra versione del suo protocollo.</summary>
    public const string Outdated = "relay.outdated";

    /// <summary>Ospita: il relay ha chiuso la partita (inattività, durata massima, riavvio del relay).</summary>
    public const string MatchClosed = "relay.match_closed";

    /// <summary>Ospita: il relay ha smesso di rispondere dopo aver aperto la partita.</summary>
    public const string Lost = "relay.lost";

    /// <summary>Unisciti: il relay del codice d'invito non risponde.</summary>
    public const string JoinUnreachable = "join.relay_unreachable";

    /// <summary>Unisciti: il relay del codice d'invito parla un'altra versione del suo protocollo.</summary>
    public const string JoinOutdated = "join.relay_outdated";

    /// <summary>Unisciti: il relay risponde ma la partita del codice non c'è più (chiusa dall'ospite o scaduta).</summary>
    public const string JoinMatchClosed = "join.match_closed";

    /// <summary>
    /// Unisciti: il relay ha rifiutato il <c>JOIN</c> perché la partita ha già tutti i legami (risposta all'<c>ASK</c>,
    /// SNZ-74): «Partita al completo, riprova tra poco».
    /// </summary>
    public const string JoinMatchFull = "join.match_full";
}
