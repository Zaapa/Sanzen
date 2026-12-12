using System.Net;
using System.Net.Sockets;

namespace Sanzen.Prova.Relay;

/// <summary>
/// Un legame del relay di prova: un client (il suo <c>ip:porta</c> ENet) e la porta propria
/// <see cref="Port"/> da cui il relay gli parla con l'ospite. L'ospite vede il client come
/// <c>127.0.0.1:Port</c>.
/// </summary>
public sealed class RelayLink(IPEndPoint client, Socket socket, int port, int earlyDatagrams)
{
    public IPEndPoint Client { get; } = client;

    public Socket Socket { get; } = socket;

    public int Port { get; } = port;

    /// <summary>I datagrammi arrivati dallo stesso <c>ip:porta</c> prima del <c>JOIN</c>: i pacchetti ENet di connessione, scartati.</summary>
    public int EarlyDatagrams { get; } = earlyDatagrams;

    /// <summary>Da dove è arrivato il <c>BIND</c>: l'ospite. Finché è <c>null</c> non si inoltra niente.</summary>
    public IPEndPoint? Host { get; set; }

    /// <summary>L'istante del <c>JOIN</c>, per misurare quanto tarda il primo inoltro.</summary>
    public long JoinTicks { get; init; }

    /// <summary>Vero dal primo inoltro verso l'ospite.</summary>
    public bool Forwarding { get; set; }

    /// <summary>Vero dal primo datagramma non <c>JOIN</c> dal client.</summary>
    public bool EnetSeen { get; set; }

    public long LastUpTicks { get; set; }

    public long LastDownTicks { get; set; }
}
