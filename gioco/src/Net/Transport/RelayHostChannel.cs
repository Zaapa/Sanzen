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
/// Il server dedicato (SNZ-295, <c>fixedMatch</c> diverso da 0) non apre con <c>OPEN</c>: prende la partita fissa della configurazione
/// del relay con <c>CLAIM</c> e la chiave del server, la rinnova con <c>RENEW</c> ogni ora e, se la perde, la richiede senza smettere
/// coi tempi di <see cref="FixedMatchPlan"/>; non passa mai a <see cref="RelayHostStatus.Failed"/>, e torna a
/// <see cref="RelayHostStatus.Opening"/> finché non la riprende. Nel registro una riga per cambio di stato, senza l'indirizzo del relay
/// (L-3), la chiave, il segreto né il gettone.
/// Dalla versione 2 del relay (SNZ-74), a ogni giro di <c>POLL</c> l'ospite guarda i peer del suo socket ENet:
/// per una porta di legame il cui client non c'è più (uscito, caduto, rifiutato e chiuso; o mai arrivato
/// entro <see cref="UnseenReleaseSec"/> dal <c>BIND</c>) manda <c>RELEASE</c> col gettone, ripetuto a ogni giro
/// finché il relay non risponde <c>RELEASED</c> (al più <see cref="MaxReleases"/> volte): il legame si libera
/// subito invece di occupare un posto della partita per i 30 s d'inattività.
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

    // Un legame a cui dopo il BIND non arriva nessun peer ENet si libera dopo tanto.
    private const double UnseenReleaseSec = 3.0;

    // RELEASE senza risposta si ripete a ogni giro di POLL, al più tante volte (poi resta l'inattività del relay).
    private const int MaxReleases = 3;

    private readonly ENetMultiplayerPeer _peer;
    private readonly RelayParameters _relay;
    private readonly byte[] _key;
    private readonly PacketPeerUdp _control = new();
    private readonly Dictionary<int, double> _bindsSent = [];

    // Le porte legate col BIND: l'istante del BIND, e se il loro peer ENet si è già visto.
    private readonly Dictionary<int, (double BoundAt, bool Seen)> _bound = [];

    // Le porte per cui si manda RELEASE, coi tentativi fatti.
    private readonly Dictionary<int, int> _releasing = [];
    private readonly double _openedAt;

    // Il server dedicato: il numero della partita fissa e i suoi tempi (null per l'ospite di oggi).
    private readonly uint _fixedMatch;
    private readonly FixedMatchPlan? _plan;
    private ulong _hostToken;
    private double _lastOpenSent = double.NegativeInfinity;
    private double _lastPoll = double.NegativeInfinity;
    private double _lastReply;
    private bool _closed;

    public RelayHostChannel(ENetMultiplayerPeer peer, RelayParameters relay, byte[] key, string bindAddress, uint fixedMatch = 0)
    {
        _peer = peer;
        _relay = relay;
        _key = [.. key];
        _fixedMatch = fixedMatch;
        _openedAt = _lastReply = Now();
        var bound = _control.Bind(0, bindAddress);
        if (bound != Error.Ok)
        {
            GD.Print($"{Tag} canale di controllo non aperto ({bound})");
            Fail(RelayErrors.Unreachable);
            return;
        }

        _control.SetDestAddress(relay.Address, relay.ControlPort);
        if (fixedMatch != 0)
        {
            _plan = new FixedMatchPlan(_openedAt);
            GD.Print($"{Tag} richiesta della partita fissa {fixedMatch} al relay (controllo {relay.ControlPort}) con la chiave del server");
            return;
        }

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

        if (_plan is not null)
        {
            PollFixed(now);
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
            ReleaseGoneClients(now);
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
        if (_plan is not null)
        {
            OnFixedReply(_plan, data, now);
            return;
        }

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
                _bound.Clear();
                _releasing.Clear();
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

        if (RelayReleased.TryDecode(data, out var released))
        {
            _lastReply = now;
            if (released!.MatchId == Ticket?.MatchId)
            {
                _releasing.Remove(released.Port);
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
            // In attesa del BIND: un client nuovo su quella porta, che non si libera.
            _releasing.Remove(port);
            if (now - _bindsSent.GetValueOrDefault(port, double.NegativeInfinity) < BindRetrySec)
            {
                continue;
            }

            _bindsSent[port] = now;
            _bound[port] = (now, false);
            _peer.Host.SocketSend(_relay.Address, port, new RelayBind(Ticket!.MatchId, Ticket.MatchSecret, _hostToken, port).Encode());
            GD.Print($"{Tag} client in arrivo sulla porta {port} del relay: BIND dal socket ENet dell'ospite");
        }
    }

    /// <summary>
    /// Le porte legate il cui client non c'è più passano a <c>RELEASE</c>; quelle già lì lo rimandano finché il
    /// relay non risponde. Un client c'è se il socket ENet ha un peer attivo da <c>relay:porta</c>.
    /// </summary>
    private void ReleaseGoneClients(double now)
    {
        if (_bound.Count == 0 && _releasing.Count == 0)
        {
            return;
        }

        var alive = LinkPortsWithAPeer();
        foreach (var (port, (boundAt, seen)) in new List<KeyValuePair<int, (double, bool)>>(_bound))
        {
            if (alive.Contains(port))
            {
                _bound[port] = (boundAt, true);
            }
            else if (seen || now - boundAt >= UnseenReleaseSec)
            {
                _bound.Remove(port);
                _bindsSent.Remove(port);
                _releasing[port] = 0;
                GD.Print($"{Tag} il client della porta {port} del relay non c'è più: RELEASE");
            }
        }

        foreach (var port in new List<int>(_releasing.Keys))
        {
            if (_releasing[port] >= MaxReleases)
            {
                _releasing.Remove(port);
                continue;
            }

            _releasing[port]++;
            _control.PutPacket(new RelayRelease(Ticket!.MatchId, _hostToken, port).Encode());
        }
    }

    private HashSet<int> LinkPortsWithAPeer()
    {
        var ports = new HashSet<int>();
        if (_peer.GetConnectionStatus() != MultiplayerPeer.ConnectionStatus.Connected)
        {
            return ports;
        }

        foreach (var peer in _peer.Host.GetPeers())
        {
            if (peer.IsActive() && IsUp(peer.GetState()) && peer.GetRemoteAddress() == _relay.Address)
            {
                ports.Add(peer.GetRemotePort());
            }
        }

        return ports;
    }

    private static bool IsUp(ENetPacketPeer.PeerState state) => state is ENetPacketPeer.PeerState.Connecting
        or ENetPacketPeer.PeerState.AcknowledgingConnect or ENetPacketPeer.PeerState.ConnectionPending
        or ENetPacketPeer.PeerState.ConnectionSucceeded or ENetPacketPeer.PeerState.Connected;

    // ---------------------------------------------------------------- la partita fissa del server dedicato (SNZ-295)

    private void PollFixed(double now)
    {
        var plan = _plan!;
        switch (plan.Next(now))
        {
            case FixedMatchAction.Claim:
                // Insieme alla domanda della versione: se il relay risponde a quella e tace al CLAIM, la chiave o il numero non sono i suoi.
                _control.PutPacket(RelayFixedRequest.Claim(_key, _fixedMatch, NewNonce(), DateTimeOffset.UtcNow.ToUnixTimeSeconds()).Encode());
                _control.PutPacket(RelayProbe.Encode());
                break;
            case FixedMatchAction.Renew:
                _control.PutPacket(RelayFixedRequest.Renew(_key, _fixedMatch, _hostToken, NewNonce(), DateTimeOffset.UtcNow.ToUnixTimeSeconds()).Encode());
                break;
        }

        FollowPlan(plan);
        if (Status == RelayHostStatus.Open && now - _lastPoll >= _relay.PollSeconds)
        {
            _lastPoll = now;
            _control.PutPacket(new RelayPoll(Ticket!.MatchId, _hostToken).Encode());
            ReleaseGoneClients(now);
        }
    }

    private void OnFixedReply(FixedMatchPlan plan, byte[] data, double now)
    {
        if (RelayClaimed.TryDecode(data, out var claimed))
        {
            if (claimed!.MatchId != _fixedMatch)
            {
                return;
            }

            // L'ultimo CLAIM che ha avuto risposta: il suo gettone è quello che vale (un CLAIM di prima è stato ripreso da questo).
            Ticket = new RelayTicket(claimed.MatchId, claimed.MatchSecret);
            _hostToken = claimed.HostToken;
            _bindsSent.Clear();
            _bound.Clear();
            _releasing.Clear();
            _lastPoll = double.NegativeInfinity;
            plan.Claimed(now);
            if (Status != RelayHostStatus.Open)
            {
                Status = RelayHostStatus.Open;
                FollowPlan(plan);
                Changed?.Invoke();
            }

            return;
        }

        if (RelayRenewed.TryDecode(data, out var renewed))
        {
            if (renewed!.MatchId == _fixedMatch)
            {
                plan.Renewed(now);
            }
        }
        else if (RelayPending.TryDecode(data, out var pending))
        {
            plan.Answered(now);
            if (Status == RelayHostStatus.Open)
            {
                Bind(pending!.Ports, now);
            }
        }
        else if (RelayReleased.TryDecode(data, out var released))
        {
            plan.Answered(now);
            if (released!.MatchId == Ticket?.MatchId)
            {
                _releasing.Remove(released.Port);
            }
        }
        else if (RelayProbeReply.TryDecode(data, out var probe))
        {
            if (probe!.RelayVersion == RelayWire.ProtocolVersion)
            {
                plan.RelayAnswered();
            }
            else
            {
                plan.Refused(RelayRefusalCode.VersionMismatch, now);
            }
        }
        else if (RelayRefusal.TryDecode(data, out var refusal))
        {
            plan.Refused(refusal!.Code, now);
        }

        FollowPlan(plan);
    }

    // Lo stato del canale segue quello della partita fissa: persa, si torna ad aspettarla (il codice d'invito resta nel suo file, ed è
    // lo stesso quando torna). Una riga nel registro a ogni cambio (R-3).
    private void FollowPlan(FixedMatchPlan plan)
    {
        if (plan.TakeChange() is { } change)
        {
            GD.Print($"{Tag} {FixedMatchPlan.Describe(change)} (partita {_fixedMatch})");
        }

        if (!plan.IsOpen && Status == RelayHostStatus.Open)
        {
            Status = RelayHostStatus.Opening;
            _bindsSent.Clear();
            _bound.Clear();
            _releasing.Clear();
            Changed?.Invoke();
        }
    }

    private static ulong NewNonce()
    {
        Span<byte> nonce = stackalloc byte[8];
        System.Security.Cryptography.RandomNumberGenerator.Fill(nonce);
        return BinaryPrimitives.ReadUInt64BigEndian(nonce);
    }

    private void SendOpen(double now)
    {
        _lastOpenSent = now;
        Span<byte> nonce = stackalloc byte[16];
        System.Security.Cryptography.RandomNumberGenerator.Fill(nonce);
        var request = RelayOpenRequest.Create(_key, BinaryPrimitives.ReadUInt128BigEndian(nonce), DateTimeOffset.UtcNow.ToUnixTimeSeconds());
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
