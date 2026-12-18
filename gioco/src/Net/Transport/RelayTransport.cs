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
/// bloccano l'indirizzo per dieci minuti (RELAY.md §5.1). Insieme al primo <c>JOIN</c> parte anche la
/// domanda della versione (<c>PROBE</c>) al canale di controllo: la risposta, o il suo silenzio, serve solo a
/// dire perché un ingresso già fallito non è riuscito (relay muto, da aggiornare, partita chiusa) e non
/// ferma mai il <c>JOIN</c>: sotto un'ondata il relay può non rispondere al <c>PROBE</c> e lasciar passare il
/// <c>JOIN</c> (SNZ-72). Dalla versione 2 del relay (SNZ-74), se un secondo dopo il primo <c>JOIN</c> ENet non
/// si è ancora collegato, dallo stesso socket parte una volta <c>ASK</c> (numero e segreto di partita): il
/// relay risponde solo se ha rifiutato il <c>JOIN</c> perché la partita ha tutti i legami, e allora l'ingresso
/// fallito dice «Partita al completo» invece di «Partita chiusa». Il socket resta aperto finché ENet non si
/// collega o l'ingresso finisce. Si crede solo alla risposta dal relay; <see cref="Close"/> chiude il socket.</item>
/// </list>
/// </summary>
public sealed class RelayTransport(ITransportFactory direct) : ITransportFactory
{
    private const double JoinRetrySec = 1.0;
    private const int MaxJoins = 2;
    private const double ProbeRetrySec = 1.0;
    private const double AskAfterSec = 1.0;

    private RelayHostChannel? _host;
    private ENetMultiplayerPeer? _joining;
    private JoinDestination? _joinTo;
    private byte[] _join = [];
    private byte[] _ask = [];
    private double _firstJoinSent;
    private bool _askSent;
    private bool _matchFull;
    private double _lastJoinSent;
    private int _joinsSent;
    private PacketPeerUdp? _probe;
    private int _probePort;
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
        _matchFull = false;
        _askSent = false;
        var error = direct.CreateClient(destination with { Ticket = null }, bindAddress, localPort, 0, out peer);
        if (error != Error.Ok || !destination.ViaRelay || peer is not ENetMultiplayerPeer enet)
        {
            return error;
        }

        _relayAttempted = true;
        _joining = enet;
        _joinTo = destination;
        _join = new RelayJoin(destination.Ticket!.MatchId, destination.Ticket.MatchSecret).Encode();
        _ask = new RelayAsk(destination.Ticket.MatchId, destination.Ticket.MatchSecret).Encode();
        _joinsSent = 0;
        var now = Now();
        _firstJoinSent = now;
        SendJoin(now);
        if (relayControlPort > 0)
        {
            _probe = new PacketPeerUdp();
            if (_probe.Bind(0, bindAddress ?? "*") == Error.Ok)
            {
                _probe.SetDestAddress(destination.Endpoint.Address.ToString(), relayControlPort);
                _probePort = relayControlPort;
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

    public IRelayHost? OpenRelay(MultiplayerPeer hostPeer, RelayParameters relay, byte[] key, string bindAddress, uint fixedMatch = 0)
    {
        if (hostPeer is not ENetMultiplayerPeer enet)
        {
            return null;
        }

        _host?.Close();
        _host = new RelayHostChannel(enet, relay, key, bindAddress, fixedMatch);
        return _host;
    }

    /// <summary>Se il trasporto tiene aperto un socket per l'ingresso via relay (per le prove).</summary>
    public bool HasClientSockets => _probe is not null;

    public void Close()
    {
        StopClient();
        _host?.Close();
        _host = null;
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
        if (_matchFull)
        {
            return RelayErrors.JoinMatchFull;
        }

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

            if (_probe is not null && !_askSent && now - _firstJoinSent >= AskAfterSec)
            {
                // Una volta sola: a un ASK il relay non risponde se non per dire «al completo».
                _askSent = true;
                _probe.PutPacket(_ask);
            }
        }
        else
        {
            // Collegato (o chiuso): il JOIN non serve più; la versione del relay e il rifiuto restano per
            // JoinFailureCode. Collegato, il socket del PROBE non serve più.
            _joining = null;
            if (status == MultiplayerPeer.ConnectionStatus.Connected)
            {
                _probe?.Close();
                _probe = null;
            }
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
            // Solo la risposta del relay (il suo indirizzo e la porta di controllo) dice la sua versione, o che
            // la partita è al completo.
            var data = _probe.GetPacket();
            if (_probe.GetPacketIP() != _joinTo?.Endpoint.Address.ToString() || _probe.GetPacketPort() != _probePort)
            {
                continue;
            }

            if (RelayProbeReply.TryDecode(data, out var reply))
            {
                _relayVersion = reply!.RelayVersion;
            }
            else if (RelayRefusal.TryDecode(data, out var refusal))
            {
                if (refusal!.Code == RelayRefusalCode.MatchFull && refusal.RelayVersion == RelayWire.ProtocolVersion)
                {
                    _matchFull = true;
                }
                else if (refusal.Code == RelayRefusalCode.VersionMismatch)
                {
                    _relayVersion ??= refusal.RelayVersion;
                }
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
