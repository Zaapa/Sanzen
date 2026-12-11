using Godot;

namespace Sanzen.Net.Transport;

/// <summary>
/// Il trasporto della MVP (ARCHITETTURA §6.2, A-07): ENet su UDP, con la porta aperta sul router da
/// <see cref="IPortOpener"/>, uno nuovo per ogni partita ospitata (UPnP nel gioco, un apritore finto
/// nelle prove).
/// </summary>
public sealed class EnetUpnpTransport(System.Func<IPortOpener> createPortOpener) : ITransportFactory
{
    public IPortOpener CreatePortOpener() => createPortOpener();

    public Error CreateHost(string bindAddress, int port, int maxClients, out MultiplayerPeer? peer)
    {
        var enet = new ENetMultiplayerPeer();
        enet.SetBindIP(bindAddress);
        var error = enet.CreateServer(port, maxClients);
        peer = error == Error.Ok ? enet : null;
        return error;
    }

    public Error CreateClient(string address, int port, string? bindAddress, int localPort, out MultiplayerPeer? peer)
    {
        var enet = new ENetMultiplayerPeer();
        if (bindAddress is not null)
        {
            enet.SetBindIP(bindAddress);
        }

        var error = enet.CreateClient(address, port, 0, 0, 0, localPort);
        peer = error == Error.Ok ? enet : null;
        return error;
    }
}
