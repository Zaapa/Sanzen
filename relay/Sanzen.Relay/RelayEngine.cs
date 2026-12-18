using System.Buffers.Binary;
using System.Globalization;
using System.Net;
using Sanzen.Core.Net.Relay;

namespace Sanzen.Relay;

/// <summary>
/// Il cuore del relay (RELAY.md §3.1 e §5.1), senza socket: riceve i datagrammi dalle porte del relay,
/// decide, e manda con <see cref="IRelaySender"/>. Inoltra i datagrammi ENet senza leggerli, solo fra un
/// client che si è presentato col segreto di partita (<c>JOIN</c>) e l'ospite che ha legato la sua porta
/// col gettone (<c>BIND</c>): mai verso un indirizzo scritto in un pacchetto. Risponde solo sul canale di
/// controllo, solo a richieste ben formate, sempre con meno byte della richiesta. Non è thread-safe: chi
/// lo usa da più socket lo chiama sotto un lucchetto (<see cref="RelayServer"/>).
/// </summary>
public sealed class RelayEngine
{
    /// <summary>Le intestazioni UDP/IPv4 che la banda conta oltre ai dati.</summary>
    public const int UdpIpHeaderBytes = 28;

    /// <summary>Il datagramma più lungo che un legame in attesa tiene per il <c>BIND</c>.</summary>
    public const int MaxEarlyDatagram = 2048;

    /// <summary>
    /// Per quanto il relay ricorda un <c>JOIN</c> rifiutato per partita al completo, per rispondere all'<c>ASK</c>
    /// del client (che lo manda un secondo dopo il <c>JOIN</c>), in secondi.
    /// </summary>
    public const int FullRefusalMemorySeconds = 10;

    /// <summary>Quanti indirizzi rifiutati per partita al completo una partita ricorda insieme.</summary>
    public const int MaxFullRefusalsPerMatch = 16;

    // La chiave con cui si calcola l'HMAC di un CLAIM o RENEW per un numero sconosciuto: lo stesso lavoro, e nessuna risposta.
    private static readonly byte[] UnknownNumberKey = new byte[RelayFixedRequest.ServerKeyLength];

    private readonly RelayOptions _options;
    private readonly RelayLimits _limits;
    private readonly byte[] _groupKey;
    private readonly TimeProvider _time;
    private readonly IRelayRandom _random;
    private readonly IRelaySender _sender;
    private readonly IRelayLog _log;
    private readonly Dictionary<uint, RelayMatch> _matches = [];
    private readonly Dictionary<IPEndPoint, RelayLink> _linkByClient = [];
    private readonly Dictionary<int, RelayLink> _linkByPort = [];
    private readonly SortedSet<int> _freePorts;
    private readonly HashSet<int> _linkPorts;
    private readonly Dictionary<UInt128, long> _seenNonces = [];
    private readonly RefusalTally _tally = new();
    private readonly AddressGuard _guard;
    private readonly Dictionary<uint, FixedMatch> _fixed = [];

    // Il gettone che una partita fissa aveva prima dell'ultima ripresa: chi lo manda ancora riceve TakenOver (S-8 dalla sua parte).
    private readonly Dictionary<uint, ulong> _supersededTokens = [];
    private long _lastTallyFlush;
    private long _lastHourlyLine;
    private long _takeOvers;

    public RelayEngine(RelayOptions options, byte[] groupKey, TimeProvider time, IRelayRandom random, IRelaySender sender, IRelayLog log, IReadOnlyList<FixedMatch>? fixedMatches = null)
    {
        if (groupKey.Length != RelayOpenRequest.GroupKeyLength)
        {
            throw new ArgumentException("La chiave del gruppo è di 16 byte.", nameof(groupKey));
        }

        _options = options;
        _limits = options.Limits;
        _groupKey = groupKey.ToArray();
        _time = time;
        _random = random;
        _sender = sender;
        _log = log;
        _freePorts = [.. options.LinkPorts];
        _linkPorts = [.. options.LinkPorts];
        _guard = new AddressGuard(options.Limits, time);
        _lastTallyFlush = _lastHourlyLine = time.GetTimestamp();
        foreach (var f in fixedMatches ?? [])
        {
            if (f.ServerKey.Length != RelayFixedRequest.ServerKeyLength || f.Number == 0)
            {
                throw new ArgumentException("Una partita fissa ha il numero diverso da 0 e la chiave del server di 16 byte.", nameof(fixedMatches));
            }

            _fixed[f.Number] = f;
        }
    }

    public int MatchCount => _matches.Count;

    public int LinkCount => _linkByPort.Count;

    /// <summary>Gli indirizzi che la tabella dei limiti ricorda ora (per le prove).</summary>
    internal int TrackedAddressCount => _guard.Count;

    /// <summary>I conteggi dei rifiuti dall'ultima riga riassuntiva (per le prove).</summary>
    public long RefusalCount(RefusalKind kind) => _tally.Count(kind);

    /// <summary>La riga d'avvio: versione, porte, limiti in vigore.</summary>
    public void LogStart()
    {
        var l = _limits;
        var fixedPart = _fixed.Count == 0
            ? "nessuna partita fissa"
            : string.Create(CultureInfo.InvariantCulture, $"partite fisse {string.Join(", ", _fixed.Values.Select(f => $"{f.Number} ({f.MaxLinks} legami)"))}, affitto {l.FixedLeaseHours} h, fuori dal conto delle partite");
        _log.Write(string.Create(CultureInfo.InvariantCulture,
            $"avvio: protocollo del relay {RelayWire.ProtocolVersion}, ascolto su {AddressMask.Listen(IPAddress.Parse(_options.ListenAddress))}, "
            + $"porte UDP client {_options.ClientPort}, controllo {_options.ControlPort}, legami {_options.LinkPortFirst}-{_options.LinkPortLast}; "
            + $"limiti: partite {l.MaxMatches} ({l.MaxMatchesPerHostAddress} per indirizzo), legami per partita {l.MaxLinksPerMatch}, "
            + $"banda {l.MatchMbitPerSecond} Mbit/s per verso per partita, inattività {l.IdleSeconds} s, durata {l.MaxMatchHours} h, "
            + $"richieste {l.RequestsPerSecond}/s per indirizzo, blocco dopo {l.FailuresBeforeBlock} errori in {l.FailureWindowSeconds} s per {l.BlockMinutes} min; {fixedPart}"));
    }

    /// <summary>Un datagramma arrivato sulla porta locale <paramref name="localPort"/> da <paramref name="from"/>.</summary>
    public void OnDatagram(int localPort, IPEndPoint from, ReadOnlySpan<byte> data)
    {
        if (localPort == _options.ClientPort)
        {
            OnClientPort(from, data);
        }
        else if (localPort == _options.ControlPort)
        {
            OnControlPort(from, data);
        }
        else if (_linkPorts.Contains(localPort))
        {
            OnLinkPort(localPort, from, data);
        }
    }

    /// <summary>Il passo periodico (ogni ~250 ms): scadenze e riga riassuntiva dei rifiuti ogni minuto.</summary>
    public void Tick()
    {
        var now = _time.GetTimestamp();
        var idle = _limits.IdleSeconds * _time.TimestampFrequency;
        var maxDuration = (long)(_limits.MaxMatchHours * 3600 * _time.TimestampFrequency);
        foreach (var match in _matches.Values.ToList())
        {
            if (match.IsFixed ? now >= match.LeaseUntil : now - match.OpenedAt >= maxDuration)
            {
                CloseMatch(match, match.IsFixed ? CloseReason.LeaseExpired : CloseReason.MaxDuration);
            }
            else if (now - match.LastHostActivity >= idle)
            {
                CloseMatch(match, CloseReason.Idle);
            }
            else
            {
                ForgetFullRefusals(match, now);
            }
        }

        // Un legame senza traffico (o mai legato dall'ospite) per il tempo d'inattività libera la sua porta.
        foreach (var link in _linkByPort.Values.Where(l => now - l.LastActivity >= idle).ToList())
        {
            RemoveLink(link);
        }

        _guard.Prune(now);
        foreach (var nonce in _seenNonces.Where(n => n.Value <= now).Select(n => n.Key).ToList())
        {
            _seenNonces.Remove(nonce);
        }

        if (_time.GetElapsedTime(_lastTallyFlush, now).TotalSeconds >= 60)
        {
            FlushTally();
            _lastTallyFlush = now;
        }

        if (_fixed.Count > 0 && _time.GetElapsedTime(_lastHourlyLine, now).TotalHours >= 1)
        {
            LogFixedMatches();
            _lastHourlyLine = now;
        }
    }

    /// <summary>L'arresto: chiude ogni partita, scrive i rifiuti in sospeso e la riga d'arresto.</summary>
    public void Stop()
    {
        foreach (var match in _matches.Values.ToList())
        {
            CloseMatch(match, CloseReason.Shutdown);
        }

        FlushTally();
        _log.Write("arresto");
    }

    private void OnClientPort(IPEndPoint from, ReadOnlySpan<byte> data)
    {
        _linkByClient.TryGetValue(from, out var link);
        if (RelayWire.HasMagic(data))
        {
            // Un messaggio del relay non è mai traffico ENet (peerID 846): non si inoltra. Un JOIN ripetuto da
            // un client già legato si ignora.
            if (link is null)
            {
                OnJoinCandidate(from, data);
            }

            return;
        }

        if (link is null)
        {
            _tally.Add(RefusalKind.UnknownSender);
            return;
        }

        if (link.Host is null)
        {
            if (data.Length <= MaxEarlyDatagram)
            {
                link.Early = data.ToArray();
            }

            return;
        }

        var now = _time.GetTimestamp();
        var match = link.Match;
        if (!match.Up.TryTake(data.Length + UdpIpHeaderBytes, now))
        {
            _tally.Add(RefusalKind.BandwidthDropped);
            return;
        }

        match.BytesUp += data.Length;
        match.PacketsUp++;
        link.LastActivity = now;
        _sender.Send(link.Port, link.Host, data);
    }

    private void OnJoinCandidate(IPEndPoint from, ReadOnlySpan<byte> data)
    {
        if (!RelayJoin.TryDecode(data, out var join))
        {
            _tally.Add(RefusalKind.InvalidRequest);
            return;
        }

        var now = _time.GetTimestamp();
        if (_guard.IsBlocked(from.Address, now))
        {
            _tally.Add(RefusalKind.BlockedAddress);
            return;
        }

        if (!_matches.TryGetValue(join!.MatchId, out var match) || !SameSecret(match.Secret, join.MatchSecret))
        {
            _tally.Add(RefusalKind.JoinBadSecret);
            Fail(from.Address, now);
            return;
        }

        if (match.Links.Count >= match.MaxLinks || _freePorts.Count == 0)
        {
            // Il JOIN non ha risposta (il socket ENet del client non leggerebbe un messaggio del relay): il
            // rifiuto si ricorda per l'ASK che il client manda dal socket del PROBE.
            _tally.Add(RefusalKind.LinksFull);
            ForgetFullRefusals(match, now);
            if (match.FullRefusals.Count < MaxFullRefusalsPerMatch || match.FullRefusals.ContainsKey(from.Address))
            {
                match.FullRefusals[from.Address] = now;
            }

            return;
        }

        var port = _freePorts.Min;
        _freePorts.Remove(port);
        var link = new RelayLink(match, from, port, now);
        match.Links.Add(link);
        _linkByClient[from] = link;
        _linkByPort[port] = link;
        _guard.Protect(from.Address);
    }

    private void OnLinkPort(int port, IPEndPoint from, ReadOnlySpan<byte> data)
    {
        _linkByPort.TryGetValue(port, out var link);
        if (RelayWire.HasMagic(data))
        {
            OnBindCandidate(port, link, from, data);
            return;
        }

        if (link?.Host is null || !link.Host.Equals(from))
        {
            _tally.Add(RefusalKind.UnknownSender);
            return;
        }

        var now = _time.GetTimestamp();
        var match = link.Match;
        if (!match.Down.TryTake(data.Length + UdpIpHeaderBytes, now))
        {
            _tally.Add(RefusalKind.BandwidthDropped);
            return;
        }

        match.BytesDown += data.Length;
        match.PacketsDown++;
        match.LastHostActivity = now;
        link.LastActivity = now;
        _sender.Send(_options.ClientPort, link.Client, data);
    }

    private void OnBindCandidate(int port, RelayLink? link, IPEndPoint from, ReadOnlySpan<byte> data)
    {
        if (!RelayBind.TryDecode(data, out var bind) || bind!.Port != port)
        {
            _tally.Add(RefusalKind.InvalidRequest);
            return;
        }

        var now = _time.GetTimestamp();
        if (_guard.IsBlocked(from.Address, now))
        {
            _tally.Add(RefusalKind.BlockedAddress);
            return;
        }

        if (link is null || link.Match.Id != bind.MatchId)
        {
            _tally.Add(RefusalKind.BadHostToken);
            return;
        }

        var match = link.Match;
        if (!SameSecret(match.Secret, bind.MatchSecret) || !SameSecret(match.HostToken, bind.HostToken))
        {
            _tally.Add(RefusalKind.BadHostToken);
            Fail(from.Address, now);
            return;
        }

        if (link.Host is not null)
        {
            return;
        }

        link.Host = from;
        link.LastActivity = now;
        match.LastHostActivity = now;
        match.ClientsBound++;
        if (link.Early is { } early)
        {
            // Il primo pacchetto ENet arrivato prima del BIND (la connessione): consegnato subito, così
            // l'ingresso non aspetta la ritrasmissione di ENet (~0,5 s, prova R-1).
            link.Early = null;
            if (!match.Up.TryTake(early.Length + UdpIpHeaderBytes, now))
            {
                _tally.Add(RefusalKind.BandwidthDropped);
                return;
            }

            match.BytesUp += early.Length;
            match.PacketsUp++;
            _sender.Send(port, from, early);
        }
    }

    private void OnControlPort(IPEndPoint from, ReadOnlySpan<byte> data)
    {
        var now = _time.GetTimestamp();
        if (_guard.IsBlocked(from.Address, now))
        {
            _tally.Add(RefusalKind.BlockedAddress);
            return;
        }

        if (!RelayWire.TryReadRequestHeader(data, out var kind, out var version))
        {
            _tally.Add(RefusalKind.InvalidRequest);
            return;
        }

        if (!_guard.TryRequest(from.Address, now))
        {
            _tally.Add(RefusalKind.RateLimited);
            return;
        }

        if (kind == RelayMessageKind.Probe && RelayProbe.IsProbe(data))
        {
            Reply(from, data, new RelayProbeReply(RelayWire.ProtocolVersion).Encode());
            return;
        }

        if (kind is not (RelayMessageKind.Open or RelayMessageKind.Poll or RelayMessageKind.Close or RelayMessageKind.Release or RelayMessageKind.Ask
            or RelayMessageKind.Claim or RelayMessageKind.Renew))
        {
            _tally.Add(RefusalKind.InvalidRequest);
            return;
        }

        if (version != RelayWire.ProtocolVersion)
        {
            Reply(from, data, new RelayRefusal(RelayRefusalCode.VersionMismatch).Encode());
            return;
        }

        switch (kind)
        {
            case RelayMessageKind.Open when RelayOpenRequest.TryDecode(data, out var open):
                OnOpen(from, data, open!);
                break;
            case RelayMessageKind.Poll when RelayPoll.TryDecode(data, out var poll):
                OnPoll(from, data, poll!);
                break;
            case RelayMessageKind.Close when RelayClose.TryDecode(data, out var close):
                OnClose(from, data, close!);
                break;
            case RelayMessageKind.Release when RelayRelease.TryDecode(data, out var release):
                OnRelease(from, data, release!);
                break;
            case RelayMessageKind.Ask when RelayAsk.TryDecode(data, out var ask):
                OnAsk(from, data, ask!);
                break;
            case RelayMessageKind.Claim when RelayFixedRequest.TryDecode(data, kind, out var claim):
                OnClaim(from, data, claim!);
                break;
            case RelayMessageKind.Renew when RelayFixedRequest.TryDecode(data, kind, out var renew):
                OnRenew(from, data, renew!);
                break;
            default:
                _tally.Add(RefusalKind.InvalidRequest);
                break;
        }
    }

    private void OnOpen(IPEndPoint from, ReadOnlySpan<byte> data, RelayOpenRequest open)
    {
        var now = _time.GetTimestamp();
        if (!open.IsSignedWith(_groupKey))
        {
            _tally.Add(RefusalKind.OpenBadKey);
            Fail(from.Address, now);
            Reply(from, data, new RelayRefusal(RelayRefusalCode.BadKey).Encode());
            return;
        }

        var nowUnix = _time.GetUtcNow().ToUnixTimeSeconds();
        if (Math.Abs(nowUnix - open.UnixSeconds) > _limits.ClockSkewSeconds)
        {
            _tally.Add(RefusalKind.OpenClockSkew);
            Reply(from, data, new RelayRefusal(RelayRefusalCode.ClockSkew).Encode());
            return;
        }

        if (_seenNonces.ContainsKey(open.Nonce))
        {
            // La stessa richiesta già usata (ripetuta da chi l'ha vista passare): come una chiave sbagliata.
            _tally.Add(RefusalKind.OpenBadKey);
            Reply(from, data, new RelayRefusal(RelayRefusalCode.BadKey).Encode());
            return;
        }

        // Il nonce si ricorda finché una richiesta con quell'istante può ancora passare.
        _seenNonces[open.Nonce] = now + (2 * _limits.ClockSkewSeconds * _time.TimestampFrequency);

        // Al più tante partite per indirizzo dell'ospite: una nuova apertura chiude la più vecchia (l'ospite
        // che rilancia il gioco non aspetta l'inattività della partita di prima).
        // La partita fissa non conta: né qui né nel totale (il server può stare allo stesso indirizzo di chi ospita da casa).
        var ofThisHost = _matches.Values.Where(m => !m.IsFixed && m.HostAddress.Equals(from.Address)).OrderBy(m => m.OpenedAt).ToList();
        foreach (var old in ofThisHost.Take(ofThisHost.Count - _limits.MaxMatchesPerHostAddress + 1))
        {
            CloseMatch(old, CloseReason.Reopened);
        }

        if (_matches.Values.Count(m => !m.IsFixed) >= _limits.MaxMatches)
        {
            _tally.Add(RefusalKind.MatchesFull);
            Reply(from, data, new RelayRefusal(RelayRefusalCode.Full).Encode());
            return;
        }

        var bytesPerSecond = _limits.MatchMbitPerSecond * 1_000_000 / 8;
        var match = new RelayMatch(NewMatchId(), NewSecret(), NewSecret(), from.Address, now)
        {
            Up = new TokenBucket(bytesPerSecond, bytesPerSecond, now, _time.TimestampFrequency),
            Down = new TokenBucket(bytesPerSecond, bytesPerSecond, now, _time.TimestampFrequency),
            MaxLinks = _limits.MaxLinksPerMatch,
        };
        _matches[match.Id] = match;
        _guard.Protect(match.HostAddress);
        _log.Write($"partita {match.Id} aperta (partite aperte {_matches.Count})");
        Reply(from, data, new RelayOpened(match.Id, match.Secret, match.HostToken).Encode());
    }

    private void OnPoll(IPEndPoint from, ReadOnlySpan<byte> data, RelayPoll poll)
    {
        var match = HostMatch(from, poll.MatchId, poll.HostToken, out var refusal);
        if (match is null)
        {
            Reply(from, data, new RelayRefusal(refusal).Encode());
            return;
        }

        match.LastHostActivity = _time.GetTimestamp();
        var pending = match.Links.Where(l => l.Host is null).Select(l => l.Port).Order().ToList();
        Reply(from, data, new RelayPending(pending).Encode());
    }

    private void OnClose(IPEndPoint from, ReadOnlySpan<byte> data, RelayClose close)
    {
        var match = HostMatch(from, close.MatchId, close.HostToken, out var refusal);
        if (match is null)
        {
            Reply(from, data, new RelayRefusal(refusal).Encode());
            return;
        }

        CloseMatch(match, CloseReason.HostLeft);
        Reply(from, data, new RelayClosed(match.Id).Encode());
    }

    /// <summary>
    /// <c>RELEASE</c>: l'ospite dice che il client legato su quella porta non c'è più. Si libera solo un legame
    /// già legato (col <c>BIND</c>) e della partita del gettone; la risposta dice che la porta non ha più un
    /// legame di quella partita, così l'ospite smette di ripeterla.
    /// </summary>
    private void OnRelease(IPEndPoint from, ReadOnlySpan<byte> data, RelayRelease release)
    {
        var match = HostMatch(from, release.MatchId, release.HostToken, out var refusal);
        if (match is null)
        {
            Reply(from, data, new RelayRefusal(refusal).Encode());
            return;
        }

        match.LastHostActivity = _time.GetTimestamp();
        if (_linkByPort.TryGetValue(release.Port, out var link) && ReferenceEquals(link.Match, match) && link.Host is not null)
        {
            RemoveLink(link);
        }

        Reply(from, data, new RelayReleased(match.Id, release.Port).Encode());
    }

    /// <summary>
    /// <c>ASK</c>: il client chiede se il suo <c>JOIN</c> è stato rifiutato per partita al completo. Risponde solo
    /// <see cref="RelayRefusalCode.MatchFull"/>, solo con partita e segreto giusti e solo se da quell'indirizzo
    /// è arrivato da poco un <c>JOIN</c> così rifiutato; altrimenti tace. Un segreto sbagliato non dà nessuna
    /// risposta, quindi nessun oracolo, e non conta come credenziale sbagliata (il client che entra in una
    /// partita chiusa ne ha già spese due coi suoi <c>JOIN</c>).
    /// </summary>
    private void OnAsk(IPEndPoint from, ReadOnlySpan<byte> data, RelayAsk ask)
    {
        if (!_matches.TryGetValue(ask.MatchId, out var match) || !SameSecret(match.Secret, ask.MatchSecret))
        {
            _tally.Add(RefusalKind.AskBadSecret);
            return;
        }

        ForgetFullRefusals(match, _time.GetTimestamp());
        if (match.FullRefusals.ContainsKey(from.Address))
        {
            Reply(from, data, new RelayRefusal(RelayRefusalCode.MatchFull).Encode());
        }
    }

    private void ForgetFullRefusals(RelayMatch match, long now)
    {
        if (match.FullRefusals.Count == 0)
        {
            return;
        }

        var memory = FullRefusalMemorySeconds * _time.TimestampFrequency;
        foreach (var address in match.FullRefusals.Where(r => now - r.Value >= memory).Select(r => r.Key).ToList())
        {
            match.FullRefusals.Remove(address);
        }
    }

    /// <summary>
    /// La partita, se c'è e il gettone è il suo; un gettone sbagliato per una partita che c'è si conta. Il gettone che la partita fissa
    /// aveva prima di una ripresa non si conta e riceve <see cref="RelayRefusalCode.TakenOver"/>: lo ha solo il server che l'aveva.
    /// </summary>
    private RelayMatch? HostMatch(IPEndPoint from, uint matchId, ulong hostToken, out RelayRefusalCode refusal)
    {
        refusal = RelayRefusalCode.UnknownMatch;
        if (!_matches.TryGetValue(matchId, out var match))
        {
            return null;
        }

        if (!SameSecret(match.HostToken, hostToken))
        {
            if (match.IsFixed && _supersededTokens.TryGetValue(matchId, out var old) && SameSecret(old, hostToken))
            {
                refusal = RelayRefusalCode.TakenOver;
                return null;
            }

            _tally.Add(RefusalKind.BadHostToken);
            Fail(from.Address, _time.GetTimestamp());
            return null;
        }

        return match;
    }

    /// <summary>
    /// <c>CLAIM</c> (SNZ-295): apre la partita fissa, o la riprende. Prima l'HMAC della chiave del server, poi l'istante, il nonce e lo
    /// stato, come <c>OPEN</c>. Un numero che non è in configurazione o un HMAC sbagliato non hanno risposta (SV-6: nessun indizio su
    /// quali numeri siano partite fisse) e contano fra le credenziali sbagliate; un nonce già visto non ha risposta.
    /// </summary>
    private void OnClaim(IPEndPoint from, ReadOnlySpan<byte> data, RelayFixedRequest claim)
    {
        var now = _time.GetTimestamp();
        if (!IsSignedForAFixedMatch(claim, out var fixedMatch))
        {
            _tally.Add(RefusalKind.ClaimBadKey);
            Fail(from.Address, now);
            return;
        }

        if (!FreshAndNew(from, data, claim, now))
        {
            return;
        }

        if (_matches.TryGetValue(fixedMatch.Number, out var current))
        {
            // La ripresa: il server ripartito (o chi ha la chiave del server). Il gettone vecchio non vale più da subito.
            _takeOvers++;
            _supersededTokens[fixedMatch.Number] = current.HostToken;
            CloseMatch(current, CloseReason.TakenOver);
            _log.Write($"partita fissa {fixedMatch.Number} ripresa con un CLAIM (riprese dall'avvio {_takeOvers}): se non l'ha ripresa il server, la chiave del server va cambiata");
        }
        else
        {
            _supersededTokens.Remove(fixedMatch.Number);
        }

        var bytesPerSecond = _limits.MatchMbitPerSecond * 1_000_000 / 8;
        var match = new RelayMatch(fixedMatch.Number, fixedMatch.Secret, NewSecret(), from.Address, now)
        {
            Up = new TokenBucket(bytesPerSecond, bytesPerSecond, now, _time.TimestampFrequency),
            Down = new TokenBucket(bytesPerSecond, bytesPerSecond, now, _time.TimestampFrequency),
            MaxLinks = fixedMatch.MaxLinks,
            IsFixed = true,
            LeaseUntil = now + LeaseTicks,
        };
        _matches[match.Id] = match;
        _guard.Protect(match.HostAddress);
        _log.Write(string.Create(CultureInfo.InvariantCulture, $"partita fissa {match.Id} aperta col CLAIM (affitto {_limits.FixedLeaseHours} h, legami {match.MaxLinks})"));
        Reply(from, data, new RelayClaimed(match.Id, match.Secret, match.HostToken, LeaseSeconds).Encode());
    }

    /// <summary>
    /// <c>RENEW</c> (SNZ-295): l'affitto della partita fissa riparte, senza toccare legami, numero, segreto e gettone. HMAC sbagliato o
    /// numero sconosciuto: nessuna risposta, e conta; il gettone vecchio di una ripresa: <see cref="RelayRefusalCode.TakenOver"/>.
    /// </summary>
    private void OnRenew(IPEndPoint from, ReadOnlySpan<byte> data, RelayFixedRequest renew)
    {
        var now = _time.GetTimestamp();
        if (!IsSignedForAFixedMatch(renew, out _))
        {
            _tally.Add(RefusalKind.RenewBadKey);
            Fail(from.Address, now);
            return;
        }

        if (!FreshAndNew(from, data, renew, now))
        {
            return;
        }

        var match = HostMatch(from, renew.MatchId, renew.HostToken, out var refusal);
        if (match is null)
        {
            Reply(from, data, new RelayRefusal(refusal).Encode());
            return;
        }

        match.LeaseUntil = now + LeaseTicks;
        match.LastHostActivity = now;
        _log.Write(string.Create(CultureInfo.InvariantCulture, $"partita fissa {match.Id} rinnovata (affitto {_limits.FixedLeaseHours} h, legami {match.Links.Count})"));
        Reply(from, data, new RelayRenewed(match.Id, LeaseSeconds).Encode());
    }

    /// <summary>Se il numero è di una partita fissa e l'HMAC è della sua chiave; per un numero sconosciuto l'HMAC si calcola lo stesso.</summary>
    private bool IsSignedForAFixedMatch(RelayFixedRequest request, out FixedMatch fixedMatch)
    {
        var known = _fixed.TryGetValue(request.MatchId, out var found);
        fixedMatch = found!;
        var signed = request.IsSignedWith(known ? found!.ServerKey : UnknownNumberKey);
        return known && signed;
    }

    /// <summary>L'istante nello scarto (altrimenti <see cref="RelayRefusalCode.ClockSkew"/>) e il nonce mai visto (altrimenti nessuna risposta).</summary>
    private bool FreshAndNew(IPEndPoint from, ReadOnlySpan<byte> data, RelayFixedRequest request, long now)
    {
        var nowUnix = _time.GetUtcNow().ToUnixTimeSeconds();
        if (Math.Abs(nowUnix - request.UnixSeconds) > _limits.ClockSkewSeconds)
        {
            _tally.Add(RefusalKind.ClaimClockSkew);
            Reply(from, data, new RelayRefusal(RelayRefusalCode.ClockSkew).Encode());
            return false;
        }

        // I nonce di CLAIM e RENEW (64 bit) stanno con quelli di OPEN (128), col tipo nei bit alti.
        var nonce = ((UInt128)(byte)request.Kind << 64) | request.Nonce;
        if (_seenNonces.ContainsKey(nonce))
        {
            _tally.Add(RefusalKind.ClaimReplayed);
            return false;
        }

        _seenNonces[nonce] = now + (2 * _limits.ClockSkewSeconds * _time.TimestampFrequency);
        return true;
    }

    private long LeaseTicks => (long)(_limits.FixedLeaseHours * 3600 * _time.TimestampFrequency);

    private uint LeaseSeconds => (uint)(_limits.FixedLeaseHours * 3600);

    /// <summary>La riga di ogni ora delle partite fisse (R-4): aperta o chiusa, i legami, le riprese dall'avvio.</summary>
    private void LogFixedMatches()
    {
        foreach (var f in _fixed.Values)
        {
            var state = _matches.TryGetValue(f.Number, out var match)
                ? $"aperta, legami {match.Links.Count}, scadenza dell'affitto fra {(int)_time.GetElapsedTime(_time.GetTimestamp(), match.LeaseUntil).TotalMinutes} min"
                : "chiusa";
            _log.Write($"partita fissa {f.Number}: {state}, riprese dall'avvio {_takeOvers}");
        }
    }

    private void CloseMatch(RelayMatch match, CloseReason reason)
    {
        foreach (var link in match.Links.ToList())
        {
            RemoveLink(link);
        }

        _matches.Remove(match.Id);
        _guard.Unprotect(match.HostAddress);
        var duration = _time.GetElapsedTime(match.OpenedAt);
        _log.Write(string.Create(CultureInfo.InvariantCulture,
            $"partita {match.Id} chiusa ({Describe(reason)}): durata {(int)duration.TotalHours}:{duration:mm\\:ss}, client {match.ClientsBound}, "
            + $"client->ospite {match.BytesUp} byte in {match.PacketsUp} pacchetti, ospite->client {match.BytesDown} byte in {match.PacketsDown} pacchetti"));
    }

    private void RemoveLink(RelayLink link)
    {
        link.Match.Links.Remove(link);
        _linkByClient.Remove(link.Client);
        _linkByPort.Remove(link.Port);
        _freePorts.Add(link.Port);
        _guard.Unprotect(link.Client.Address);
    }

    /// <summary>La risposta va solo a chi ha chiesto, ed è sempre più corta della richiesta.</summary>
    private void Reply(IPEndPoint to, ReadOnlySpan<byte> request, byte[] reply)
    {
        if (reply.Length >= request.Length)
        {
            throw new InvalidOperationException("Una risposta del relay è sempre più corta della richiesta.");
        }

        _sender.Send(_options.ControlPort, to, reply);
    }

    /// <summary>Una credenziale sbagliata dall'indirizzo; se lo blocca, una riga col solo prefisso /24.</summary>
    private void Fail(IPAddress address, long now)
    {
        if (_guard.Fail(address, now))
        {
            _log.Write($"indirizzo {AddressMask.Prefix24(address)} bloccato per {_limits.BlockMinutes} min: "
                + $"{_limits.FailuresBeforeBlock} credenziali sbagliate in {_limits.FailureWindowSeconds} s");
        }
    }

    private void FlushTally()
    {
        if (_tally.Flush() is { } line)
        {
            _log.Write($"rifiuti: {line}");
        }
    }

    private uint NewMatchId()
    {
        Span<byte> bytes = stackalloc byte[4];
        uint id;
        do
        {
            _random.Fill(bytes);
            id = BinaryPrimitives.ReadUInt32BigEndian(bytes);
        }
        while (id == 0 || _matches.ContainsKey(id) || _fixed.ContainsKey(id));

        return id;
    }

    private ulong NewSecret()
    {
        Span<byte> bytes = stackalloc byte[8];
        _random.Fill(bytes);
        return BinaryPrimitives.ReadUInt64BigEndian(bytes);
    }

    private static bool SameSecret(ulong expected, ulong actual)
    {
        Span<byte> a = stackalloc byte[8];
        Span<byte> b = stackalloc byte[8];
        BinaryPrimitives.WriteUInt64BigEndian(a, expected);
        BinaryPrimitives.WriteUInt64BigEndian(b, actual);
        return System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(a, b);
    }

    private static string Describe(CloseReason reason) => reason switch
    {
        CloseReason.Idle => "inattività",
        CloseReason.MaxDuration => "durata massima",
        CloseReason.HostLeft => "ospite uscito",
        CloseReason.Reopened => "riaperta dallo stesso indirizzo",
        CloseReason.Shutdown => "arresto del relay",
        CloseReason.TakenOver => "ripresa con un CLAIM",
        CloseReason.LeaseExpired => "affitto scaduto",
        _ => reason.ToString(),
    };
}
