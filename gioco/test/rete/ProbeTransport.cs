using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Net.Protocol;
using Sanzen.Net;
using Sanzen.Net.Transport;

namespace Sanzen.Tests.Net;

/// <summary>
/// Il trasporto della prova di sincronizzazione: quello del gioco (<see cref="RelayTransport"/> sopra
/// <see cref="EnetUpnpTransport"/>, con l'apritore finto: dalla R-3 il relay vero passa da lì), più due cose
/// di sola prova per la prova tecnica del relay (R-1, SNZ-66):
/// <list type="bullet">
/// <item>misura ogni secondo il traffico ENet del processo e l'andata-ritorno verso i peer;</item>
/// <item>con <c>--relay=ip:porta-client:porta-controllo</c> passa dal relay di prova (prova/relay): il
/// client, creato il peer verso la porta client del relay, manda <c>JOIN</c> con
/// <see cref="ENetConnection.SocketSend(string, int, byte[])"/>, cioè dal socket ENet; l'ospite interroga
/// il controllo e per ogni porta in attesa manda <c>BIND</c> allo stesso modo, dal suo socket ENet.</item>
/// </list>
/// I messaggi sono quelli del relay di prova (prova/relay/RelayProva/RelayMessages.cs), non il formato di R-2.
/// </summary>
public sealed class ProbeTransport : ITransportFactory
{
    private const double PollEverySec = 0.2;
    private const double BindRetrySec = 0.5;
    private const int UdpIpHeaderBytes = 28;

    private readonly RelayTransport _inner = new(new EnetUpnpTransport(() => new FakePortOpener(false, string.Empty)));
    private readonly Action<string> _log;
    private readonly string? _relayAddress;
    private readonly int _relayClientPort;
    private readonly int _relayControlPort;
    private readonly uint _match;
    private readonly byte[] _secret = [];
    private readonly Dictionary<int, double> _bindsSent = [];
    private readonly List<Sample> _samples = [];
    private ENetMultiplayerPeer? _peer;
    private PacketPeerUdp? _control;
    private double _lastPoll = -1;
    private double _lastSample = -1;

    public ProbeTransport(ProbeOptions options, Action<string> log)
    {
        _log = log;
        var relay = options.Get("relay", string.Empty);
        if (relay.Length == 0)
        {
            return;
        }

        var parts = relay.Split(':');
        _relayAddress = parts[0];
        _relayClientPort = int.Parse(parts[1], CultureInfo.InvariantCulture);
        _relayControlPort = int.Parse(parts[2], CultureInfo.InvariantCulture);
        _match = uint.Parse(options.Require("relay-match"), CultureInfo.InvariantCulture);
        _secret = Convert.FromHexString(options.Require("relay-secret"));
    }

    /// <summary>Se questo processo passa dal relay: quello di prova di R-1 o, dalla R-3, quello vero.</summary>
    public bool ViaRelay => _relayAddress is not null || _gameRelay;

    private bool _gameRelay;

    public IPortOpener CreatePortOpener() => _inner.CreatePortOpener();

    public Error CreateHost(string bindAddress, int port, int maxClients, out MultiplayerPeer? peer)
    {
        var error = _inner.CreateHost(bindAddress, port, maxClients, out peer);
        Started(peer);
        _gameRelay = false;
        if (error == Error.Ok && _relayAddress is not null)
        {
            _control = new PacketPeerUdp();
            _control.Bind(0, bindAddress);
            _control.SetDestAddress(_relayAddress, _relayControlPort);
            _log($"relay: ospite su {bindAddress}:{port}, controllo verso {_relayAddress}:{_relayControlPort}");
        }

        return error;
    }

    public Error CreateClient(JoinDestination destination, string? bindAddress, int localPort, int relayControlPort, out MultiplayerPeer? peer)
    {
        var error = _inner.CreateClient(destination, bindAddress, localPort, relayControlPort, out peer);
        Started(peer);
        _gameRelay = destination.ViaRelay;
        if (error == Error.Ok && _relayAddress is not null && _peer is not null)
        {
            var (address, port) = (destination.Endpoint.Address.ToString(), destination.Endpoint.Port);
            var join = Message('J', 16);
            _peer.Host.SocketSend(address, port, join);
            _peer.Host.SocketSend(address, port, join);
            _log($"relay: JOIN mandato a {address}:{port} con SocketSend dal socket ENet (porta locale {localPort})");
        }

        return error;
    }

    public IRelayHost? OpenRelay(MultiplayerPeer hostPeer, RelayParameters relay, byte[] groupKey, string bindAddress, uint fixedMatch = 0)
    {
        var host = _inner.OpenRelay(hostPeer, relay, groupKey, bindAddress, fixedMatch);
        _gameRelay = host is not null;
        return host;
    }

    public string? JoinFailureCode() => _inner.JoinFailureCode();

    public void Close() => _inner.Close();

    /// <summary>A ogni fotogramma (lo chiama la sessione): il trasporto del gioco, il controllo del relay di prova (ospite) e la misura.</summary>
    public void Poll()
    {
        _inner.Poll();
        var now = Time.GetTicksMsec() / 1000.0;
        if (_control is not null && _peer is not null && Connected && now - _lastPoll >= PollEverySec)
        {
            _lastPoll = now;
            _control.PutPacket(Message('Q', 16));
            while (_control.GetAvailablePacketCount() > 0)
            {
                var reply = _control.GetPacket();
                for (var i = 4; i + 1 < reply.Length; i += 2)
                {
                    var linkPort = BinaryPrimitives.ReadUInt16BigEndian(reply.AsSpan(i));
                    if (now - _bindsSent.GetValueOrDefault(linkPort, -10) < BindRetrySec)
                    {
                        continue;
                    }

                    var bind = Message('B', 18);
                    BinaryPrimitives.WriteUInt16BigEndian(bind.AsSpan(16), linkPort);
                    _peer.Host.SocketSend(_relayAddress!, linkPort, bind);
                    _log($"relay: BIND per la porta {linkPort} mandato con SocketSend dal socket ENet dell'ospite");
                    _bindsSent[linkPort] = now;
                }
            }
        }

        if (_peer is not null && Connected && now - _lastSample >= 1.0)
        {
            var seconds = _lastSample < 0 ? 1.0 : now - _lastSample;
            _lastSample = now;
            var host = _peer.Host;
            var peers = ConnectedPeers();
            var sent = host.PopStatistic(ENetConnection.HostStatistic.SentData);
            var sentPackets = host.PopStatistic(ENetConnection.HostStatistic.SentPackets);
            var received = host.PopStatistic(ENetConnection.HostStatistic.ReceivedData);
            var receivedPackets = host.PopStatistic(ENetConnection.HostStatistic.ReceivedPackets);
            _samples.Add(new Sample(peers.Count, sent / seconds, sentPackets / seconds, received / seconds, receivedPackets / seconds,
                [.. peers.Select(p => p.GetStatistic(ENetPacketPeer.PeerStatistic.RoundTripTime))],
                [.. peers.Select(p => p.GetStatistic(ENetPacketPeer.PeerStatistic.LastRoundTripTime))]));
        }
    }

    /// <summary>I peer ENet connessi, come li vede questo processo: <c>ip:porta</c> ciascuno.</summary>
    public IReadOnlyList<string> PeerEndpoints() =>
        _peer is null || !Connected ? [] : [.. ConnectedPeers().Select(p => $"{p.GetRemoteAddress()}:{p.GetRemotePort()}")];

    /// <summary>
    /// La misura sui secondi con almeno <paramref name="minPeers"/> peer: traffico ENet del processo (dati
    /// UDP, e con le intestazioni UDP/IP) e andata-ritorno di ENet (media liscia e ultima misura).
    /// </summary>
    public string Summary(int minPeers)
    {
        // I primi 5 s dopo l'ingresso no: la media dell'andata-ritorno di ENet parte da 500 ms.
        var full = _samples.Skip(5).Where(s => s.Peers >= minPeers).ToList();
        if (full.Count == 0)
        {
            return $"nessun secondo con {minPeers} peer";
        }

        var sent = full.Average(s => s.Sent);
        var sentP = full.Average(s => s.SentPackets);
        var received = full.Average(s => s.Received);
        var receivedP = full.Average(s => s.ReceivedPackets);
        var rtt = full.SelectMany(s => s.Rtt).ToList();
        var last = full.SelectMany(s => s.LastRtt).Order().ToList();
        return string.Create(CultureInfo.InvariantCulture,
            $"{(ViaRelay ? "via relay" : "diretto")}, {full.Count} s con {minPeers}+ peer: inviati {sent / 1024:F1} KB/s ({sentP:F0} pacchetti/s; con UDP/IP {(sent + (sentP * UdpIpHeaderBytes)) / 1024:F1} KB/s), "
            + $"ricevuti {received / 1024:F1} KB/s ({receivedP:F0} pacchetti/s; con UDP/IP {(received + (receivedP * UdpIpHeaderBytes)) / 1024:F1} KB/s); "
            + $"andata-ritorno ENet media {rtt.Average():F1} ms, ultima misura mediana {last[last.Count / 2]:F0} ms, 95° {last[(int)(last.Count * 0.95)]:F0} ms, massima {last[^1]:F0} ms");
    }

    private bool Connected => _peer!.GetConnectionStatus() == MultiplayerPeer.ConnectionStatus.Connected;

    private List<ENetPacketPeer> ConnectedPeers() =>
        [.. _peer!.Host.GetPeers().Where(p => p.GetState() == ENetPacketPeer.PeerState.Connected)];

    private void Started(MultiplayerPeer? peer)
    {
        _peer = peer as ENetMultiplayerPeer;
        _samples.Clear();
        _lastSample = -1;
    }

    private byte[] Message(char kind, int length)
    {
        var message = new byte[length];
        "SNZ"u8.CopyTo(message);
        message[3] = (byte)kind;
        BinaryPrimitives.WriteUInt32BigEndian(message.AsSpan(4), _match);
        _secret.CopyTo(message.AsSpan(8));
        return message;
    }

    private sealed record Sample(int Peers, double Sent, double SentPackets, double Received, double ReceivedPackets, double[] Rtt, double[] LastRtt);
}
