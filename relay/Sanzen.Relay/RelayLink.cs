using System.Net;

namespace Sanzen.Relay;

/// <summary>
/// Un legame: un client (il suo <c>ip:porta</c>, quello del socket ENet) e la porta di legame che il relay
/// gli dà verso l'ospite. Finché l'ospite non manda il <c>BIND</c> il legame è in attesa e tiene l'ultimo
/// datagramma del client (<see cref="Early"/>), che consegna al <c>BIND</c>.
/// </summary>
internal sealed class RelayLink(RelayMatch match, IPEndPoint client, int port, long now)
{
    public RelayMatch Match { get; } = match;

    public IPEndPoint Client { get; } = client;

    public int Port { get; } = port;

    /// <summary>L'<c>ip:porta</c> del socket ENet dell'ospite, dal <c>BIND</c>; <c>null</c> finché è in attesa.</summary>
    public IPEndPoint? Host { get; set; }

    public long LastActivity { get; set; } = now;

    /// <summary>L'ultimo datagramma arrivato dal client prima del <c>BIND</c> (di solito la connessione ENet).</summary>
    public byte[]? Early { get; set; }
}
