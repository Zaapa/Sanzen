namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Perché l'ospite rifiuta un ingresso (ARCHITETTURA §6.5), nell'ordine in cui li controlla. La UI
/// traduce ognuno con la chiave <c>error.&lt;codice&gt;</c> (<see cref="JoinRejectionCodes"/>).
/// </summary>
public enum JoinRejection
{
    /// <summary>Versione del gioco o del protocollo diversa: «Versione diversa».</summary>
    VersionMismatch,

    /// <summary>Stessa versione, <c>contentHash</c> diverso: «Dati di gioco diversi».</summary>
    ContentMismatch,

    /// <summary>Ci sono già <see cref="NetProtocol.MaxPlayers"/> giocatori: «Partita piena».</summary>
    SessionFull,

    /// <summary>Il <c>memberId</c> è già in partita (un client o l'ospite): «Questo membro è già in partita» (T-011).</summary>
    MemberInGame,

    /// <summary>
    /// Il server dedicato non accoglie nuovi membri (<c>acceptNewMembers</c> falso, SNZ-292) e il <c>memberId</c> non è fra i membri della
    /// partita: «Questa partita non accoglie nuovi giocatori».
    /// </summary>
    ClosedToNewMembers,
}
