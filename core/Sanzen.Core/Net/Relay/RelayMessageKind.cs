namespace Sanzen.Core.Net.Relay;

/// <summary>
/// Il terzo byte di un messaggio del relay (<see cref="RelayWire"/>): maiuscola per una richiesta,
/// minuscola per la risposta che il relay manda a chi l'ha fatta.
/// </summary>
public enum RelayMessageKind : byte
{
    /// <summary>Controllo: l'ospite apre una partita, con l'HMAC della chiave del gruppo.</summary>
    Open = (byte)'O',

    /// <summary>Risposta ad <see cref="Open"/>: numero di partita, segreto di partita, gettone dell'ospite.</summary>
    Opened = (byte)'o',

    /// <summary>Controllo: l'ospite chiede le porte dei client in attesa di <see cref="Bind"/>.</summary>
    Poll = (byte)'P',

    /// <summary>Risposta a <see cref="Poll"/>: le porte in attesa.</summary>
    Pending = (byte)'p',

    /// <summary>Controllo: l'ospite chiude la sua partita.</summary>
    Close = (byte)'C',

    /// <summary>Risposta a <see cref="Close"/>.</summary>
    Closed = (byte)'c',

    /// <summary>Controllo: l'ospite dice che il client legato su una porta non c'è più (dalla versione 2).</summary>
    Release = (byte)'R',

    /// <summary>Risposta a <see cref="Release"/>: la porta non ha più un legame.</summary>
    Released = (byte)'r',

    /// <summary>Controllo: il client chiede se il suo <c>JOIN</c> è stato rifiutato per partita al completo (dalla versione 2).</summary>
    Ask = (byte)'A',

    /// <summary>
    /// Controllo: il server dedicato apre la partita fissa della configurazione del relay, con l'HMAC della chiave del server
    /// (dalla versione 3, SNZ-295; <see cref="RelayFixedRequest"/>).
    /// </summary>
    Claim = (byte)'F',

    /// <summary>Risposta a <see cref="Claim"/>: numero e segreto della partita fissa, gettone nuovo, durata dell'affitto (<see cref="RelayClaimed"/>).</summary>
    Claimed = (byte)'f',

    /// <summary>Controllo: il server dedicato rinnova l'affitto della partita fissa, col gettone e l'HMAC della chiave del server (dalla versione 3).</summary>
    Renew = (byte)'N',

    /// <summary>Risposta a <see cref="Renew"/>: la durata del nuovo affitto (<see cref="RelayRenewed"/>).</summary>
    Renewed = (byte)'n',

    /// <summary>Controllo: chiunque chiede la versione del protocollo del relay («Relay da aggiornare»).</summary>
    Probe = (byte)'V',

    /// <summary>Risposta a <see cref="Probe"/>: la versione è nell'intestazione.</summary>
    ProbeReply = (byte)'v',

    /// <summary>Rifiuto di una richiesta di controllo ben formata, col suo <see cref="RelayRefusalCode"/>.</summary>
    Refused = (byte)'x',

    /// <summary>Dal socket ENet del client alla porta client del relay: entra in una partita. Senza risposta.</summary>
    Join = (byte)'J',

    /// <summary>Dal socket ENet dell'ospite a una porta di legame: lega quel client. Senza risposta.</summary>
    Bind = (byte)'B',
}
