namespace Sanzen.Core.Net.Relay;

/// <summary>
/// Lo stato della partita fissa visto dal server dedicato (R-3 del parere di sicurezza): il registro ne scrive una riga solo quando
/// cambia (<see cref="FixedMatchPlan"/>).
/// </summary>
public enum FixedMatchStatus
{
    /// <summary>Il relay ha risposto al <c>CLAIM</c> (o a un <c>RENEW</c>): la partita fissa è del server.</summary>
    Open,

    /// <summary>Persa: il relay non risponde né al <c>CLAIM</c> né alla domanda della versione, o a partita aperta nessun <c>POLL</c> ha risposta per 30 s.</summary>
    Unreachable,

    /// <summary>Persa: il relay risponde che la partita non c'è (riavviato, inattività o affitto scaduto). Il server la riprende subito.</summary>
    Gone,

    /// <summary>Rifiutata: il relay risponde alla domanda della versione ma tace al <c>CLAIM</c> (chiave del server o numero sbagliati).</summary>
    RefusedKey,

    /// <summary>Rifiutata: l'orologio del server è troppo lontano da quello del relay.</summary>
    RefusedClock,

    /// <summary>Rifiutata: il relay parla un'altra versione del protocollo.</summary>
    RefusedVersion,

    /// <summary>Ripresa da un altro: un <c>CLAIM</c> che il server non ha fatto (S-8 dalla parte del server).</summary>
    TakenOver,

    /// <summary>
    /// Persa per un <c>CLAIM</c> di questo stesso server arrivato in ritardo (un relay lento): dopo due <c>CLAIM</c> di fila, una
    /// ripresa entro 30 s dall'apertura non è di un altro. Il server la riprende subito.
    /// </summary>
    LateOwnClaim,
}
