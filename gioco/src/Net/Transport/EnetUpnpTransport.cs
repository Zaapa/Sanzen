using Godot;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Net.Protocol;

namespace Sanzen.Net.Transport;

/// <summary>
/// Il trasporto diretto (ARCHITETTURA §6.2, A-07): ENet su UDP, con la porta aperta sul router da
/// <see cref="IPortOpener"/>, uno nuovo per ogni partita ospitata (UPnP nel gioco, un apritore finto
/// nelle prove). Non ha il relay: lo aggiunge <see cref="RelayTransport"/>, che lo usa per il suo ENet.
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

    public Error CreateClient(JoinDestination destination, string? bindAddress, int localPort, int relayControlPort, out MultiplayerPeer? peer)
    {
        peer = null;
        if (destination.ViaRelay)
        {
            return Error.Unavailable;
        }

        var enet = new ENetMultiplayerPeer();
        if (bindAddress is not null)
        {
            enet.SetBindIP(bindAddress);
        }

        var error = enet.CreateClient(destination.Endpoint.Address.ToString(), destination.Endpoint.Port, 0, 0, 0, localPort);
        peer = error == Error.Ok ? enet : null;
        return error;
    }

    public IRelayHost? OpenRelay(MultiplayerPeer hostPeer, RelayParameters relay, byte[] key, string bindAddress, uint fixedMatch = 0) => null;

    public void Poll()
    {
    }

    public string? JoinFailureCode() => null;

    public void Close()
    {
    }
}
