namespace Sanzen.Core.Net.Relay;

/// <summary>Perché il relay rifiuta una richiesta di controllo ben formata (<see cref="RelayRefusal"/>).</summary>
public enum RelayRefusalCode : byte
{
    /// <summary>L'HMAC non torna con la chiave del gruppo, o la richiesta è già stata usata.</summary>
    BadKey = 1,

    /// <summary>L'istante della richiesta è troppo lontano dall'orologio del relay (scarto massimo 60 s).</summary>
    ClockSkew = 2,

    /// <summary>Il relay ha già tutte le partite che può tenere.</summary>
    Full = 3,

    /// <summary>La richiesta è di un'altra versione del protocollo del relay: «Relay da aggiornare».</summary>
    VersionMismatch = 4,

    /// <summary>La partita non c'è (chiusa, scaduta) o il gettone dell'ospite non è quello giusto.</summary>
    UnknownMatch = 5,

    /// <summary>
    /// Risposta a <c>ASK</c> (dalla versione 2): il <c>JOIN</c> di questo indirizzo è stato rifiutato perché la
    /// partita ha già tutti i legami. «Partita al completo, riprova tra poco».
    /// </summary>
    MatchFull = 6,

    /// <summary>
    /// Dalla versione 3: la richiesta porta il gettone che la partita fissa aveva prima di un <c>CLAIM</c> che l'ha ripresa. Lo riceve
    /// solo chi ha quel gettone (il server che l'aveva aperta): «partita ripresa da un altro».
    /// </summary>
    TakenOver = 7,
}
