namespace Sanzen.Core.Net.Protocol;

/// <summary>L'esito di una richiesta di raccolta, deciso dall'ospite (T-010, ARCHITETTURA §6.1).</summary>
public enum ClaimResult
{
    /// <summary>La prima richiesta per quell'oggetto: lo prende chi l'ha mandata, e l'oggetto sparisce.</summary>
    Claimed,

    /// <summary>L'oggetto l'ha già preso un altro: rifiuto silenzioso.</summary>
    AlreadyTaken,

    /// <summary>L'entità c'è ma non si raccoglie.</summary>
    NotCollectible,

    /// <summary>L'entità non c'è (mai esistita o tolta).</summary>
    Unknown,
}
