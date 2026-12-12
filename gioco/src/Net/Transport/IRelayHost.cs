using System;
using Sanzen.Core.Net.Protocol;

namespace Sanzen.Net.Transport;

/// <summary>
/// La partita aperta sul relay da questo ospite (ARCHITETTURA §6.2, RELAY.md §3.1): si apre con
/// <see cref="ITransportFactory.OpenRelay"/>, vive col passo per fotogramma del trasporto e si chiude con
/// <see cref="Close"/> (<c>CLOSE</c> al relay). Il gettone dell'ospite resta qui dentro.
/// </summary>
public interface IRelayHost
{
    RelayHostStatus Status { get; }

    /// <summary>Con <see cref="RelayHostStatus.Failed"/>: il codice da tradurre con <c>error.&lt;codice&gt;</c> (<see cref="RelayErrors"/>).</summary>
    string? FailureCode { get; }

    /// <summary>Con <see cref="RelayHostStatus.Open"/>: numero e segreto della partita, per il codice d'invito di formato 2.</summary>
    RelayTicket? Ticket { get; }

    /// <summary>Scatta quando cambia lo stato, o il biglietto (una riapertura).</summary>
    event Action? Changed;

    /// <summary>Chiude la partita sul relay (se è aperta) e il canale di controllo.</summary>
    void Close();
}
