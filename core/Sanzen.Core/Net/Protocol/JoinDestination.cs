using System.Net;

namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Una destinazione di «Unisciti» (ARCHITETTURA §6.2): diretta verso l'ospite (<see cref="Ticket"/>
/// <c>null</c>) o via relay (<see cref="Endpoint"/> è la porta client del relay e <see cref="Ticket"/> il
/// biglietto della partita). <see cref="Quick"/> vuol dire il tentativo breve del diretto in rete locale,
/// prima del relay (il tempo è il parametro <c>relay.directAttemptSeconds</c>).
/// </summary>
public sealed record JoinDestination(IPEndPoint Endpoint, RelayTicket? Ticket, bool Quick)
{
    public bool ViaRelay => Ticket is not null;

    /// <summary>Una destinazione diretta col tempo di tentativo normale.</summary>
    public static JoinDestination Direct(IPEndPoint endpoint) => new(endpoint, null, false);

    public override string ToString() => ViaRelay
        ? $"relay {Endpoint}, partita {Ticket!.MatchId}"
        : $"{Endpoint}{(Quick ? " (rete locale, tentativo breve)" : string.Empty)}";
}
