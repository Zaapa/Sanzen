using System.Net;

namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// La parte del relay di un codice d'invito di formato 2 (ARCHITETTURA §6.2): l'IPv4 e la porta client
/// del relay, e il biglietto della partita.
/// </summary>
public sealed record RelayInvite(IPEndPoint Endpoint, RelayTicket Ticket);
