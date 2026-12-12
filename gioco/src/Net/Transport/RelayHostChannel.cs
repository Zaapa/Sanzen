using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using Godot;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Net.Relay;

namespace Sanzen.Net.Transport;

/// <summary>
/// Il canale di controllo dell'ospite verso il relay (RELAY.md §3.1, relay/README.md «Il protocollo in
/// breve»), sulla forma provata in R-1 (<c>ProbeTransport</c>): <c>OPEN</c> con l'HMAC della chiave del
/// gruppo (la chiave non viaggia e non si scrive), poi <c>POLL</c> col gettone dell'ospite ogni
/// <c>relay.pollSeconds</c> e, per ogni porta in attesa, <c>BIND</c> mandato dal socket ENet dell'ospite
/// (<see cref="ENetConnection.SocketSend"/>), così il relay inoltra verso lo stesso peer ENet dei client
/// diretti; <c>CLOSE</c> alla chiusura. Gettone e segreto non vanno nei log. Si crede solo al relay: una
/// risposta che non arriva dal suo indirizzo e dalla sua porta di controllo si scarta, e a partita aperta un
/// <c>OPENED</c> di un'altra partita si ignora (un datagramma falso non fa fallire né cambia la partita, e
/// non fa mandare <c>POLL</c> con un gettone sbagliato, che il relay conterebbe come credenziale sbagliata).
/// Un <c>OPENED</c> arrivato dopo il tempo d'attesa riceve subito un <c>CLOSE</c>.
/// </summary>
internal sealed class RelayHostChannel : IRelayHost
{
    private const string Tag = "[Sanzen] relay:";

    // OPEN si ripete (con un nonce nuovo: il relay rifiuta un nonce già visto) finché non risponde.
    private const double OpenRetrySec = 1.0;

    // Un BIND per la stessa porta non si ripete prima di questo (il POLL dopo la ridà se il BIND si è perso).
    private const double BindRetrySec = 0.5;

    // Senza nessuna risposta per tanti giri di POLL (almeno questi secondi) il relay è perso.
    private const int LostAfterPolls = 5;
    private const double LostAfterMinSec = 10;

    private readonly ENetMultiplayerPeer _peer;
    private readonly RelayParameters _relay;
    private readonly byte[] _groupKey;
    private readonly PacketPeerUdp _control = new();
    private readonly Dictionary<int, double> _bindsSent = [];
    private readonly double _openedAt;
    private ulong _hostToken;
    private double _lastOpenSent = double.NegativeInfinity;
    private double _lastPoll = double.NegativeInfinity;
    private double _lastReply;
    private bool _closed;

    public RelayHostChannel(ENetMultiplayerPeer peer, RelayParameters relay, byte[] groupKey, string bindAddress)
    {
        _peer = peer;
        _relay = relay;
        _groupKey = [.. groupKey];
        _openedAt = _lastReply = Now();
        var bound = _control.Bind(0, bindAddress);
        if (bound != Error.Ok)
        {
            GD.Print($"{Tag} canale di controllo non aperto ({bound})");
            Fail(RelayErrors.Unreachable);
            return;
        }

        _control.SetDestAddress(relay.Address, relay.ControlPort);
        GD.Print($"{Tag} apertura della partita sul relay {relay.Address} (controllo {relay.ControlPort})");
        SendOpen(_openedAt);
    }

    public RelayHostStatus Status { get; private set; } = RelayHostStatus.Opening;

    public string? FailureCode { get; private set; }

    public RelayTicket? Ticket { get; private set; }

    public event Action? Changed;

    public void Poll()
    {
        if (_closed)
        {
            return;
        }

        var now = Now();
        while (_control.GetAvailablePacketCount() > 0)
        {
            var data = _control.GetPacket();
            if (_control.GetPacketIP() == _relay.Address && _control.GetPacketPort() == _relay.ControlPort)
            {
                OnReply(data, now);
            }
        }

        if (_closed || Status == RelayHostStatus.Failed)
        {
            return;
        }

        if (Status == RelayHostStatus.Opening)
        {
            if (now - _openedAt >= _relay.OpenTimeoutSeconds)
            {
                GD.Print($"{Tag} il relay non ha risposto entro {_relay.OpenTimeoutSeconds} s");
                Fail(RelayErrors.Unreachable);
            }
            else if (now - _lastOpenSent >= OpenRetrySec)
            {
                SendOpen(now);
            }

            return;
        }

        if (now - _lastReply >= Math.Max(LostAfterMinSec, LostAfterPolls * _relay.PollSeconds))
        {
            GD.Print($"{Tag} il relay non risponde più da {now - _lastReply:F0} s");
            Fail(RelayErrors.Lost);
            return;
        }

        if (now - _lastPoll >= _relay.PollSeconds)
        {
            _lastPoll = now;
            _control.PutPacket(new RelayPoll(Ticket!.MatchId, _hostToken).Encode());
        }
    }

    public void Close()
    {
        if (_closed)
        {
            return;
        }

        _closed = true;
        if (Status == RelayHostStatus.Open && Ticket is not null)
        {
            // Due volte: è UDP, e una partita lasciata aperta resta solo fino all'inattività (30 s).
            var close = new RelayClose(Ticket.MatchId, _hostToken).Encode();
            _control.PutPacket(close);
            _control.PutPacket(close);
            GD.Print($"{Tag} {Ticket} chiusa sul relay");
        }

        _control.Close();
    }

    private void OnReply(byte[] data, double now)
    {
        if (RelayOpened.TryDecode(data, out var opened))
        {
            if (Status == RelayHostStatus.Failed)
            {
                // Arriva dopo l'attesa (o dopo un rifiuto): la partita non serve più, si chiude subito.
                _control.PutPacket(new RelayClose(opened!.MatchId, opened.HostToken).Encode());
                GD.Print($"{Tag} partita {opened.MatchId} aperta dal relay in ritardo: chiusa subito");
                return;
            }

            _lastReply = now;
            if (Status == RelayHostStatus.Opening)
            {
                // Vale la prima risposta; un OPENED di un'altra partita a partita aperta si ignora.
                Ticket = new RelayTicket(opened!.MatchId, opened.MatchSecret);
                _hostToken = opened.HostToken;
                _bindsSent.Clear();
                Status = RelayHostStatus.Open;
                _lastPoll = double.NegativeInfinity;
                GD.Print($"{Tag} {Ticket} aperta sul relay in {(now - _openedAt) * 1000:F0} ms");
                Changed?.Invoke();
            }

            return;
        }

        if (RelayPending.TryDecode(data, out var pending))
        {
            _lastReply = now;
            if (Status == RelayHostStatus.Open)
            {
                Bind(pending!.Ports, now);
            }

            return;
        }

        if (Status != RelayHostStatus.Failed && RelayRefusal.TryDecode(data, out var refusal))
        {
            _lastReply = now;
            var code = refusal!.Code switch
            {
                RelayRefusalCode.BadKey => RelayErrors.KeyWrong,
                RelayRefusalCode.ClockSkew => RelayErrors.ClockSkew,
                RelayRefusalCode.Full => RelayErrors.Full,
                RelayRefusalCode.VersionMismatch => RelayErrors.Outdated,
                _ => RelayErrors.MatchClosed,
            };

            // Un rifiuto di una partita già chiusa mentre se ne apre un'altra non vale per quella nuova.
            if (refusal.Code == RelayRefusalCode.UnknownMatch && Status != RelayHostStatus.Open)
            {
                return;
            }

            GD.Print($"{Tag} il relay rifiuta: {refusal.Code} (relay versione {refusal.RelayVersion}, gioco {RelayWire.ProtocolVersion})");
            Fail(code);
        }
    }

    private void Bind(IReadOnlyList<int> ports, double now)
    {
        foreach (var port in ports)
        {
            if (now - _bindsSent.GetValueOrDefault(port, double.NegativeInfinity) < BindRetrySec)
            {
                continue;
            }

            _bindsSent[port] = now;
            _peer.Host.SocketSend(_relay.Address, port, new RelayBind(Ticket!.MatchId, Ticket.MatchSecret, _hostToken, port).Encode());
            GD.Print($"{Tag} client in arrivo sulla porta {port} del relay: BIND dal socket ENet dell'ospite");
        }
    }

    private void SendOpen(double now)
    {
        _lastOpenSent = now;
        Span<byte> nonce = stackalloc byte[16];
        System.Security.Cryptography.RandomNumberGenerator.Fill(nonce);
        var request = RelayOpenRequest.Create(_groupKey, BinaryPrimitives.ReadUInt128BigEndian(nonce), DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        _control.PutPacket(request.Encode());
    }

    private void Fail(string code)
    {
        if (Status == RelayHostStatus.Failed)
        {
            return;
        }

        FailureCode = code;
        Status = RelayHostStatus.Failed;
        Changed?.Invoke();
    }

    private static double Now() => Time.GetTicksMsec() / 1000.0;
}
