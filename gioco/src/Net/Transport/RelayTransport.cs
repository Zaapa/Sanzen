using Godot;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Net.Relay;

namespace Sanzen.Net.Transport;

/// <summary>
/// Il trasporto del gioco dalla 1.3 (ARCHITETTURA §6.2, A-27), sulla forma provata in R-1 (SNZ-66,
/// <c>ProbeTransport</c>): lo stesso ENet del diretto (<paramref name="direct"/>) più i messaggi del relay,
/// mandati dal socket di ENet con <see cref="ENetConnection.SocketSend"/>.
/// <list type="bullet">
/// <item>Ospite: un solo peer ENet per i client diretti e per quelli via relay; <see cref="OpenRelay"/>
/// apre la partita sul relay (<see cref="RelayHostChannel"/>: <c>OPEN</c>, <c>POLL</c>, <c>BIND</c>,
/// <c>CLOSE</c>).</item>
/// <item>Client: per una destinazione via relay il peer ENet va alla porta client del relay e, dallo stesso
/// socket, parte subito <c>JOIN</c> (numero e segreto di partita), ripetuto una volta dopo un secondo se ENet
/// non si è ancora collegato (un <c>JOIN</c> perso; uno ripetuto il relay non lo inoltra). Non di più: per il
/// relay un <c>JOIN</c> di una partita che non c'è è una credenziale sbagliata, e cinque in un minuto
/// bloccano l'indirizzo per dieci minuti (RELAY.md §5.1). Intanto chiede la versione al relay
/// (<c>PROBE</c>) dal canale di controllo, per dire se l'ingresso non riesce perché il relay non risponde,
/// è da aggiornare o la partita non c'è più.</item>
/// </list>
/// </summary>
public sealed class RelayTransport(ITransportFactory direct) : ITransportFactory
{
    private const double JoinRetrySec = 1.0;
    private const int MaxJoins = 2;
    private const double ProbeRetrySec = 1.0;

    private RelayHostChannel? _host;
    private ENetMultiplayerPeer? _joining;
    private JoinDestination? _joinTo;
    private byte[] _join = [];
    private double _lastJoinSent;
    private int _joinsSent;
    private PacketPeerUdp? _probe;
    private double _lastProbeSent;
    private byte? _relayVersion;
    private bool _relayAttempted;

    public IPortOpener CreatePortOpener() => direct.CreatePortOpener();

    public Error CreateHost(string bindAddress, int port, int maxClients, out MultiplayerPeer? peer)
    {
        StopClient();
        _host?.Close();
        _host = null;
        return direct.CreateHost(bindAddress, port, maxClients, out peer);
    }

    public Error CreateClient(JoinDestination destination, string? bindAddress, int localPort, int relayControlPort, out MultiplayerPeer? peer)
    {
        StopClient();
        _relayAttempted = false;
        _relayVersion = null;
        var error = direct.CreateClient(destination with { Ticket = null }, bindAddress, localPort, 0, out peer);
        if (error != Error.Ok || !destination.ViaRelay || peer is not ENetMultiplayerPeer enet)
        {
            return error;
        }

        _relayAttempted = true;
        _joining = enet;
        _joinTo = destination;
        _join = new RelayJoin(destination.Ticket!.MatchId, destination.Ticket.MatchSecret).Encode();
        _joinsSent = 0;
        var now = Now();
        SendJoin(now);
        if (relayControlPort > 0)
        {
            _probe = new PacketPeerUdp();
            if (_probe.Bind(0, bindAddress ?? "*") == Error.Ok)
            {
                _probe.SetDestAddress(destination.Endpoint.Address.ToString(), relayControlPort);
                SendProbe(now);
            }
            else
            {
                _probe.Close();
                _probe = null;
            }
        }

        return error;
    }

    public IRelayHost? OpenRelay(MultiplayerPeer hostPeer, RelayParameters relay, byte[] groupKey, string bindAddress)
    {
        if (hostPeer is not ENetMultiplayerPeer enet)
        {
            return null;
        }

        _host?.Close();
        _host = new RelayHostChannel(enet, relay, groupKey, bindAddress);
        return _host;
    }

    public void Poll()
    {
        _host?.Poll();
        PollClient();
    }

    public string? JoinFailureCode()
    {
        if (!_relayAttempted)
        {
            return null;
        }

        ReadProbe();
        return _relayVersion switch
        {
            null => RelayErrors.JoinUnreachable,
            RelayWire.ProtocolVersion => RelayErrors.JoinMatchClosed,
            _ => RelayErrors.JoinOutdated,
        };
    }

    private void PollClient()
    {
        if (_joining is null)
        {
            return;
        }

        var now = Now();
        ReadProbe();
        if (_probe is not null && _relayVersion is null && now - _lastProbeSent >= ProbeRetrySec)
        {
            SendProbe(now);
        }

        var status = _joining.GetConnectionStatus();
        if (status == MultiplayerPeer.ConnectionStatus.Connecting)
        {
            if (_joinsSent < MaxJoins && now - _lastJoinSent >= JoinRetrySec)
            {
                SendJoin(now);
            }
        }
        else
        {
            // Collegato (o chiuso): il JOIN non serve più; la versione del relay resta per JoinFailureCode.
            _joining = null;
        }
    }

    private void SendJoin(double now)
    {
        _lastJoinSent = now;
        _joinsSent++;
        var to = _joinTo!.Endpoint;
        _joining!.Host.SocketSend(to.Address.ToString(), to.Port, _join);
    }

    private void SendProbe(double now)
    {
        _lastProbeSent = now;
        _probe!.PutPacket(RelayProbe.Encode());
    }

    private void ReadProbe()
    {
        while (_probe is not null && _probe.GetAvailablePacketCount() > 0)
        {
            if (RelayProbeReply.TryDecode(_probe.GetPacket(), out var reply))
            {
                _relayVersion = reply!.RelayVersion;
                _probe.Close();
                _probe = null;
            }
        }
    }

    private void StopClient()
    {
        _joining = null;
        _joinTo = null;
        _probe?.Close();
        _probe = null;
    }

    private static double Now() => Time.GetTicksMsec() / 1000.0;
}
