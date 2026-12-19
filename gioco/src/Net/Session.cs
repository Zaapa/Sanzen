using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Godot;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Net.Relay;
using Sanzen.Net.Transport;

namespace Sanzen.Net;

/// <summary>
/// La sessione di rete di questo PC (ARCHITETTURA §6, §7.3): ospita una partita o entra in quella di un
/// ospite, con l'unica <c>MultiplayerAPI</c> della scena. L'ospite decide: l'ingresso passa
/// dall'autenticazione di <c>SceneMultiplayer</c> (dalla prova T-059), dove il client manda
/// <see cref="JoinRequest"/> e l'ospite risponde con <see cref="JoinReply"/> dopo il controllo di
/// <see cref="SessionRoster"/> e <see cref="JoinPolicy"/> (Sanzen.Core): finché l'ospite non lo accoglie,
/// il client non è un peer collegato e la partita non cambia. La porta sul router la apre
/// <see cref="IPortOpener"/> su un thread, senza fermare l'ascolto: un fallimento si scrive e si mostra.
/// Ogni partita ospitata ha il suo apritore e la sua mappatura; chiudendo la partita (anche uscendo dal
/// gioco, anche mentre la porta si sta aprendo) l'apertura si annulla e la mappatura si toglie prima che
/// la sessione si chiuda, così non resta aperta sul router e non tocca quella di una partita dopo.
/// Nessuna regola di gioco qui. Per la sincronizzazione (T-010) la sessione sa chi ha il mondo caricato:
/// il client lo dice all'ospite con <see cref="EnterWorld"/> quando la sua scena di gioco è pronta, e
/// l'ospite replica le entità solo a chi c'è (<see cref="IsInWorld"/>), così niente arriva a un client che
/// non ha ancora dove metterlo. La partita vera e propria la sincronizza <see cref="MatchSync"/>.
/// Dalla 1.3 (R-3, ARCHITETTURA §6.2, A-27) c'è il relay: «Ospita», se ha la chiave del gruppo e
/// l'indirizzo del relay, apre la partita anche sul relay e il codice d'invito diventa di formato 2
/// (senza risposta entro <c>relay.openTimeoutSeconds</c> resta il formato 1, col motivo in
/// <see cref="RelayFailure"/>); «Unisciti» prova le destinazioni del codice nell'ordine di §6.2, il diretto in
/// rete locale col tempo breve <c>relay.directAttemptSeconds</c>. Il passo per fotogramma del trasporto
/// (canale di controllo dell'ospite, <c>JOIN</c> del client) lo chiama <see cref="_Process"/>. La chiave del
/// gruppo e il segreto di partita non vanno nei log.
/// <para>T-011 (ARCHITETTURA §6.5, §6.6): il personaggio di ogni membro vive nella partita dell'ospite. Un
/// membro entra una volta sola (lo stesso <c>memberId</c> di chi è dentro, ospite compreso, trova «Questo
/// membro è già in partita»). Quando un client ha la scena di gioco pronta (<see cref="EnterWorld"/>), l'ospite gli offre il suo personaggio o gli chiede di
/// crearlo (<see cref="CharacterOffer"/>, con <see cref="Characters"/> che decide con le regole di
/// Sanzen.Core); il client crea con <see cref="RequestCharacter"/> e, a ogni suo salvataggio, dice com'è il
/// personaggio con <see cref="ReportCharacter"/>. Chi esce o cade si salva dall'ospite; chiudendo la partita
/// l'ospite salva anche chi è ancora dentro.</para>
/// </summary>
public partial class Session : Node
{
    // I valori di ENet: ogni quanto misura, e la quota piena (32 su 32 pacchetti mandati).
    private const int ThrottleIntervalMsec = 5000;
    private const int ThrottleFull = 32;

    private const string Tag = "[Sanzen] rete:";
    private const int AuthTimeoutSec = 5;
    private const double AttemptTimeoutSec = 6;
    private const double RejectedCloseDelaySec = 1;

    // Quanto si aspetta, chiudendo, che un'apertura in corso si fermi (la scoperta del router dura al più 2 s).
    private const int PortCloseWaitMsec = 5000;

    // I posti veri li conta SessionRoster; ENet ne tiene qualcuno in più per poter rispondere «Partita piena».
    private const int ExtraTransportSlots = NetProtocol.MaxPlayers;

    private ITransportFactory? _transport;
    private MultiplayerPeer? _peer;
    private SessionRoster? _roster;
    private Task<PortOpenResult>? _portTask;
    private IPortOpener? _portOpener;
    private CancellationTokenSource? _portCancel;
    private IReadOnlyList<JoinDestination> _destinations = [];
    private IRelayHost? _relayHost;
    private IPAddress? _publicAddress;
    private IPAddress _inviteAddress = IPAddress.Loopback;
    private string? _relayJoinFailure;
    private readonly HashSet<int> _inWorld = [];
    private int _attempt;
    private int _generation;
    private bool _replied;

    /// <summary>Il trasporto; se manca, quello del gioco: il relay sopra ENet con l'apertura UPnP vera. Le prove ne mettono uno con l'apritore finto.</summary>
    public ITransportFactory Transport
    {
        get => _transport ??= new RelayTransport(new EnetUpnpTransport(() => new UpnpPortOpener()));
        set => _transport = value;
    }

    /// <summary>Il relay (<c>relay</c> di <c>parametri.json</c>, lo mette <c>Main</c>); <c>null</c> o senza indirizzo: niente relay. Le prove mettono il loro.</summary>
    public RelayParameters? Relay { get; set; }

    /// <summary>La chiave del gruppo come sta nelle impostazioni locali (<c>null</c> se non c'è); si legge a ogni «Ospita».</summary>
    public Func<string?> GroupKeySource { get; set; } = () => null;

    /// <summary>Gli indirizzi di questo PC per l'ordine dei tentativi del formato 2; le prove li sostituiscono.</summary>
    public Func<IEnumerable<IPAddress>> JoinAddresses { get; set; } = LocalAddresses;

    /// <summary>Lo stato della partita sul relay, se questo PC ospita e la sta aprendo o l'ha aperta.</summary>
    public RelayHostStatus? RelayStatus => _relayHost?.Status;

    /// <summary>
    /// Perché la partita ospitata non è (o non è più) sul relay, come codice da tradurre con
    /// <c>error.&lt;codice&gt;</c> (<see cref="RelayErrors"/>); <c>null</c> se è aperta, si sta aprendo o il
    /// relay non è configurato.
    /// </summary>
    public string? RelayFailure { get; private set; }

    /// <summary>Scatta quando cambia lo stato della partita sul relay (e con lui il codice d'invito).</summary>
    public event Action? RelayChanged;

    /// <summary>
    /// Sull'ospite: chi tiene i personaggi dei membri (T-011); lo mette chi compone il gioco quando la partita
    /// si apre (<see cref="HostingStarted"/>). Senza, nessuna offerta: il client resta senza personaggio.
    /// </summary>
    public IMemberCharacters? Characters { get; set; }

    /// <summary>Sul client: l'ultima offerta del personaggio arrivata dall'ospite, finché si è dentro.</summary>
    public CharacterOffer? Offer { get; private set; }

    /// <summary>Sul client: l'ospite ha mandato il personaggio, la richiesta di crearlo o il motivo del no.</summary>
    public event Action<CharacterOffer>? CharacterOffered;

    /// <summary>Sull'ospite: un membro ha il suo personaggio in partita, o è uscito (chi c'è è cambiato).</summary>
    public event Action? CharactersChanged;

    /// <summary>Questo PC ha aperto una partita (<see cref="CampaignId"/>): è il momento di dare <see cref="Characters"/>.</summary>
    public event Action? HostingStarted;

    /// <summary>La partita ospitata è chiusa (dopo il salvataggio dei personaggi).</summary>
    public event Action? HostingEnded;

    /// <summary>Indirizzi e porte; le prove mettono il loopback e le loro porte.</summary>
    public NetworkSettings Settings { get; set; } = NetworkSettings.Game;

    /// <summary>Versioni e impronta dei dati di questa copia del gioco; le mette <c>Main</c> all'avvio.</summary>
    public HostIdentity? Identity { get; set; }

    /// <summary>Il <c>memberId</c> di <c>settings.json</c>, che il client manda all'ingresso; vuoto sul server dedicato, che non è un membro.</summary>
    public Guid MemberId { get; set; }

    /// <summary>
    /// Se chi ospita è anche un giocatore e occupa un posto: sì per l'ospite di oggi; no per il server dedicato (A-46, SNZ-292), che
    /// lascia i 4 posti ai client. Si legge a ogni <see cref="Host"/>.
    /// </summary>
    public bool HostPlays { get; set; } = true;

    /// <summary>
    /// Sul server dedicato con le iscrizioni chiuse (SNZ-292): se un <c>memberId</c> può entrare; <c>null</c>, tutti. Si legge a ogni
    /// <see cref="Host"/>, e la funzione a ogni ingresso.
    /// </summary>
    public Func<Guid, bool>? AdmitsMember { get; set; }

    /// <summary>
    /// Se la partita si raggiunge solo dal relay (il server dedicato, SNZ-292): il codice d'invito è di formato 2 con <c>0.0.0.0:0</c>
    /// come indirizzo di rete locale, e finché la partita non è sul relay non c'è un codice.
    /// </summary>
    public bool RelayOnly { get; set; }

    /// <summary>
    /// Il numero della partita fissa del relay (il server dedicato, SNZ-295), o 0. Con un numero la chiave di <see cref="GroupKeySource"/>
    /// è quella del server, e la partita si prende con <c>CLAIM</c>: il codice d'invito non cambia fra un avvio e l'altro.
    /// </summary>
    public uint FixedMatch { get; set; }

    /// <summary>Sul client: l'ultima uscita dalla partita è stata del server dedicato che si è fermato, e l'ha detto prima.</summary>
    public bool HostStopped { get; private set; }

    public string? DisplayName { get; set; }

    /// <summary>
    /// Se questo PC ha i comandi di prova (SNZ-213): il client lo dice all'ingresso, e l'ospite esegue i comandi della console solo a chi
    /// li ha (<see cref="DebugCommandPolicy"/>). Lo mette la scena principale.
    /// </summary>
    public bool DebugCommands { get; set; }

    public SessionState State { get; private set; } = SessionState.Idle;

    /// <summary>La partita ospitata, se questo PC ospita.</summary>
    public Guid? CampaignId { get; private set; }

    /// <summary>Il codice d'invito della partita ospitata; prende l'indirizzo pubblico se la porta si apre sul router.</summary>
    public InviteCode? Invite { get; private set; }

    /// <summary>L'esito dell'apertura della porta sul router; <c>null</c> finché è in corso.</summary>
    public PortOpenResult? PortResult { get; private set; }

    /// <summary>Gli indirizzi di questo PC da dire agli amici (rete di casa e rete privata virtuale).</summary>
    public IReadOnlyList<IPAddress> ShareableAddresses { get; private set; } = [];

    /// <summary>I giocatori della partita ospitata, ospite compreso; 0 se questo PC non ospita.</summary>
    public int PlayerCount => _roster?.PlayerCount ?? 0;

    /// <summary>I giocatori collegati alla partita ospitata (SNZ-22): i client entrati e, se gioca, l'ospite; non i posti. 0 se questo PC non ospita.</summary>
    public int ConnectedPlayers => _roster?.ConnectedPlayers ?? 0;

    /// <summary>I client entrati nella partita ospitata.</summary>
    public IReadOnlyList<SessionSeat> JoinedPlayers => _roster?.Joined ?? [];

    /// <summary>Scatta quando l'apertura della porta sul router finisce, riuscita o no.</summary>
    public event Action? PortOpenFinished;

    /// <summary>Scatta quando cambia il numero di giocatori della partita ospitata.</summary>
    public event Action? PlayersChanged;

    /// <summary>L'ospite ha rifiutato un ingresso: il motivo e il membro, se la richiesta si è letta.</summary>
    public event Action<JoinRejection, Guid?>? JoinRejected;

    /// <summary>Questo PC è entrato nella partita dell'ospite.</summary>
    public event Action? Joined;

    /// <summary>L'ingresso non è riuscito: il codice da tradurre con <c>error.&lt;codice&gt;</c>.</summary>
    public event Action<string>? JoinFailed;

    /// <summary>
    /// Col rifiuto «Versione diversa», la versione del gioco dell'ospite da mostrare (§12.2, <see cref="JoinReply.ShownServerVersion"/>);
    /// <c>null</c> se non c'è o non si mostra. Vale per l'ultimo <see cref="JoinFailed"/>.
    /// </summary>
    public string? RejectedServerVersion { get; private set; }

    /// <summary>L'ospite ha chiuso la partita mentre questo PC era dentro.</summary>
    public event Action? HostLeft;

    /// <summary>Sull'ospite: il client ha la scena di gioco pronta e da ora riceve le entità.</summary>
    public event Action<int>? PeerEnteredWorld;

    private SceneMultiplayer Api => (SceneMultiplayer)Multiplayer;

    /// <summary>
    /// Sull'ospite: se il peer ha la scena di gioco pronta. L'ospite stesso (peer 1) c'è sempre mentre
    /// ospita; un client da quando lo dice con <see cref="EnterWorld"/> finché non esce.
    /// </summary>
    public bool IsInWorld(int peerId) => State == SessionState.Hosting && (peerId == 1 || _inWorld.Contains(peerId));

    /// <summary>
    /// Sull'ospite: i client con la scena di gioco pronta, in ordine di peer, ancora collegati per ENet (SNZ-256): chi sta uscendo non c'è
    /// già più, anche prima che arrivi la sua uscita.
    /// </summary>
    public IReadOnlyList<int> PeersInWorld => [.. _inWorld.Order().Where(IsReachable)];

    /// <summary>
    /// Sull'ospite: se al peer si può ancora mandare (SNZ-256). Quando due client escono insieme, ENet li stacca tutti e due nello stesso
    /// giro, ma le uscite arrivano una alla volta: mentre l'ospite gestisce la prima, il secondo non ha più canali, e un invio a lui scrive
    /// «Unable to send packet on channel 0, max channels: 0». Senza ENet (le prove con un altro trasporto) si può sempre.
    /// </summary>
    public bool IsReachable(int peerId)
    {
        if (Multiplayer.MultiplayerPeer is not ENetMultiplayerPeer enet)
        {
            return true;
        }

        using var peer = enet.GetPeer(peerId);
        return peer is not null && peer.IsActive() && peer.GetState() == ENetPacketPeer.PeerState.Connected;
    }

    /// <summary>Sul client: la scena di gioco è pronta, l'ospite può mandare le entità.</summary>
    public void EnterWorld()
    {
        if (State == SessionState.Joined)
        {
            RpcId(1, MethodName.ReportInWorld);
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ReportInWorld()
    {
        var peer = Multiplayer.GetRemoteSenderId();
        if (State != SessionState.Hosting || _roster is null || !_roster.Holds(peer) || !_inWorld.Add(peer))
        {
            return;
        }

        GD.Print($"{Tag} il peer {peer} ha la scena di gioco pronta");
        PeerEnteredWorld?.Invoke(peer);

        // T-011: con la scena pronta il client riceve il suo personaggio, o la richiesta di crearlo.
        if (Characters is { } characters && _roster.SeatOf(peer) is { } seat)
        {
            SendOffer(peer, characters.Arrive(seat));
        }
    }

    public override void _ExitTree() => Leave();

    /// <summary>Il passo per fotogramma del trasporto (canale di controllo del relay, <c>JOIN</c> ripetuto).</summary>
    public override void _Process(double delta) => _transport?.Poll();

    // ---------------------------------------------------------------- ospite

    /// <summary>
    /// Apre la partita <paramref name="campaignId"/> agli altri: ascolta, prepara il codice d'invito e
    /// comincia ad aprire la porta sul router. Restituisce il codice dell'errore, o <c>null</c> se ascolta.
    /// </summary>
    public string? Host(Guid campaignId)
    {
        if (State != SessionState.Idle)
        {
            return SessionErrors.Busy;
        }

        var identity = Identity ?? throw new InvalidOperationException("La sessione non ha l'identità del gioco (Main la mette all'avvio).");
        var transport = Transport;
        var error = transport.CreateHost(Settings.HostBindAddress, Settings.Port, NetProtocol.MaxPlayers + ExtraTransportSlots, out var peer);
        if (error != Error.Ok || peer is null)
        {
            GD.PrintErr($"{Tag} non si ascolta su {Settings.HostBindAddress}:{Settings.Port} ({error})");
            return SessionErrors.ListenFailed;
        }

        var api = Api;
        api.AuthCallback = Callable.From<int, byte[]>(OnHostAuth);
        api.AuthTimeout = AuthTimeoutSec;
        // SNZ-256: i client parlano solo con l'ospite, che non inoltra niente fra loro: senza l'inoltro non avvisa gli altri dell'uscita di
        // uno, che quando escono insieme è un invio a un peer già staccato. Il motore lo lascia cambiare solo senza un peer attivo (anche
        // quello fuori linea lo è): prima si toglie.
        api.MultiplayerPeer = null;
        api.ServerRelay = false;
        ConnectHostSignals(api, true);
        api.MultiplayerPeer = peer;
        _peer = peer;
        _roster = new SessionRoster(MemberId, HostPlays, AdmitsMember);
        CampaignId = campaignId;
        State = SessionState.Hosting;

        var listening = Settings.HostBindAddress == NetworkSettings.AllInterfaces;
        var local = RelayOnly ? [] : listening ? LocalAddresses() : [IPAddress.Parse(Settings.HostBindAddress)];
        ShareableAddresses = RelayOnly ? [] : listening ? HostAddresses.Shareable(local) : local;
        _inviteAddress = RelayOnly ? IPAddress.Any : listening ? HostAddresses.InviteAddress(local) : local[0];
        _publicAddress = null;
        UpdateInvite();
        PortResult = null;
        GD.Print($"{Tag} partita {campaignId:D} ospitata su {Settings.HostBindAddress}:{Settings.Port} (UDP), codice d'invito {(Invite is null ? "dopo l'apertura sul relay" : Invite)}, contentHash {identity.ContentHash}");

        var generation = ++_generation;
        var opener = transport.CreatePortOpener();
        var cancel = new CancellationTokenSource();
        var port = Settings.Port;
        _portOpener = opener;
        _portCancel = cancel;
        _portTask = Task.Run(() => OpenPort(opener, port, cancel.Token));
        _portTask.ContinueWith(task => Callable.From(() => OnPortOpened(generation, task.Result)).CallDeferred(), TaskScheduler.Default);
        StartRelay(peer);
        HostingStarted?.Invoke();
        return null;
    }

    private static PortOpenResult OpenPort(IPortOpener opener, int port, CancellationToken cancel)
    {
        try
        {
            return opener.Open(port, cancel);
        }
        catch (Exception exception)
        {
            return new PortOpenResult(false, null, PortOpenFailures.DiscoveryFailed, $"errore nell'apertura della porta: {exception.Message}");
        }
    }

    private void OnPortOpened(int generation, PortOpenResult result)
    {
        if (!IsInstanceValid(this) || generation != _generation || State != SessionState.Hosting)
        {
            return;
        }

        PortResult = result;
        if (result.Success && IPAddress.TryParse(result.PublicAddress, out var publicAddress) && publicAddress.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
        {
            _publicAddress = publicAddress;
            UpdateInvite();
        }

        GD.Print($"{Tag} apertura della porta {Settings.Port} sul router {(result.Success ? "riuscita" : "non riuscita")}: {result.Detail}; codice d'invito {Invite}");
        PortOpenFinished?.Invoke();
    }

    /// <summary>
    /// Apre la partita anche sul relay, se c'è il relay e la chiave del gruppo (ARCHITETTURA §6.2); senza
    /// chiave non lo prova, e la UI lo dice. Fino alla risposta il codice resta di formato 1.
    /// </summary>
    private void StartRelay(MultiplayerPeer peer)
    {
        RelayFailure = null;
        if (Relay is not { Address.Length: > 0 } relay)
        {
            return;
        }

        var keyText = GroupKeySource();
        if (keyText is null)
        {
            RelayFailure = RelayErrors.KeyMissing;
            GD.Print($"{Tag} relay non provato: nelle Opzioni manca la chiave del gruppo (codice di formato 1)");
            return;
        }

        if (!GroupKey.TryParse(keyText, out var key))
        {
            RelayFailure = RelayErrors.KeyWrong;
            GD.Print($"{Tag} relay non provato: la chiave del gruppo delle impostazioni non è di 32 cifre esadecimali (codice di formato 1)");
            return;
        }

        var host = Transport.OpenRelay(peer, relay, key!, Settings.HostBindAddress, FixedMatch);
        if (host is null)
        {
            return;
        }

        _relayHost = host;
        var generation = _generation;
        host.Changed += () =>
        {
            if (generation == _generation && ReferenceEquals(host, _relayHost))
            {
                OnRelayChanged();
            }
        };
        if (host.Status != RelayHostStatus.Opening)
        {
            OnRelayChanged();
        }
    }

    private void OnRelayChanged()
    {
        if (State != SessionState.Hosting || _relayHost is null)
        {
            return;
        }

        RelayFailure = _relayHost.Status == RelayHostStatus.Failed ? _relayHost.FailureCode : null;
        UpdateInvite();
        if (RelayOnly)
        {
            // Il server dedicato: nel registro né il codice né l'indirizzo del relay (L-1, L-3).
            GD.Print(_relayHost is { Status: RelayHostStatus.Open, Ticket: { } ticket }
                ? $"{Tag} {ticket} aperta sul relay: codice d'invito solo dal relay"
                : $"{Tag} partita non sul relay: chi gioca cade, e rientra con lo stesso codice quando torna");
            RelayChanged?.Invoke();
            return;
        }

        GD.Print(RelayFailure is null
            ? $"{Tag} partita aperta sul relay: {Invite}"
            : $"{Tag} partita non sul relay ({RelayFailure}): {Invite}");
        RelayChanged?.Invoke();
    }

    /// <summary>
    /// Il codice d'invito: formato 2 con la partita aperta sul relay, se no formato 1 (con l'indirizzo pubblico, se UPnP è riuscito).
    /// Il server dedicato (<see cref="RelayOnly"/>) ha solo il formato 2 con <c>0.0.0.0:0</c>, e nessun codice finché il relay non c'è.
    /// </summary>
    private void UpdateInvite()
    {
        var onRelay = _relayHost is { Status: RelayHostStatus.Open, Ticket: { } ticket } && Relay is { } relay
            ? new RelayInvite(new IPEndPoint(IPAddress.Parse(relay.Address), relay.ClientPort), ticket)
            : null;
        Invite = RelayOnly
            ? onRelay is null ? null : InviteCode.RelayOnly(onRelay)
            : onRelay is null ? new InviteCode(_publicAddress, _inviteAddress, Settings.Port) : new InviteCode(null, _inviteAddress, Settings.Port, onRelay);
    }

    private void OnHostAuth(int id, byte[] data)
    {
        if (State != SessionState.Hosting || _roster is null || Identity is null)
        {
            return;
        }

        if (_roster.Holds(id))
        {
            // Un client già accolto che rimanda l'ingresso: l'ospite ha già risposto e completato il suo
            // lato, un secondo CompleteAuth sarebbe un errore del motore. Si ignora.
            GD.Print($"{Tag} ingresso ripetuto dal peer {id}, già accolto: ignorato");
            return;
        }

        var request = JoinRequest.FromBytes(data);
        var rejection = _roster.Admit(id, request, Identity);
        var api = Api;
        api.SendAuth(id, JoinReply.For(rejection, Identity).ToBytes());
        if (rejection is null)
        {
            api.CompleteAuth(id);
            GD.Print($"{Tag} ingresso accolto: peer {id}, membro {MemberTag.Of(request!.MemberId)}; giocatori {_roster.PlayerCount}/{NetProtocol.MaxPlayers}");
            PlayersChanged?.Invoke();
            return;
        }

        GD.Print($"{Tag} ingresso rifiutato: peer {id}, membro {(request is null ? "illeggibile" : MemberTag.Of(request.MemberId))}, motivo {rejection.Value.Code()}; giocatori {_roster.PlayerCount}/{NetProtocol.MaxPlayers}");
        JoinRejected?.Invoke(rejection.Value, request?.MemberId);

        // Il rifiutato chiude da sé quando legge il motivo; se non lo fa, lo chiude l'ospite dopo un attimo.
        // Mai subito: il motivo andrebbe perso (T-059).
        var generation = _generation;
        GetTree().CreateTimer(RejectedCloseDelaySec).Timeout += () =>
        {
            if (IsInstanceValid(this) && generation == _generation && State == SessionState.Hosting
                && Api.GetAuthenticatingPeers().Contains(id))
            {
                Api.DisconnectPeer(id);
            }
        };
    }

    // ENet, quando un peer risponde più lento del solito (chi entra carica la scena), butta via i pacchetti non
    // affidabili per secondi: sono le posizioni e gli stati, e chi è appena entrato vede tutto fermo. La banda è poca,
    // quindi non li butta mai; l'impostazione vale per i due versi.
    private void KeepStatesFlowing(int id)
    {
        if (Multiplayer.MultiplayerPeer is ENetMultiplayerPeer enet)
        {
            enet.GetPeer(id)?.ThrottleConfigure(ThrottleIntervalMsec, ThrottleFull, 0);
        }
    }

    /// <summary>Sull'ospite: quanto ci mette un messaggio ad andare da <paramref name="id"/> e tornare, in secondi, come lo misura ENet; 0 se non si sa.</summary>
    public double RoundTripSeconds(int id)
    {
        if (Multiplayer.MultiplayerPeer is not ENetMultiplayerPeer enet)
        {
            return 0;
        }

        using var peer = enet.GetPeer(id);
        return (peer?.GetStatistic(ENetPacketPeer.PeerStatistic.RoundTripTime) ?? 0) / 1000;
    }

    private void OnHostPeerConnected(long id)
    {
        KeepStatesFlowing((int)id);
        if (_roster is not null && _roster.Confirm((int)id))
        {
            GD.Print($"{Tag} giocatore entrato: peer {id}; giocatori {_roster.PlayerCount}/{NetProtocol.MaxPlayers}");
            PlayersChanged?.Invoke();
        }
    }

    private void OnHostPeerDisconnected(long id) => ReleaseSeat(id, "uscito");

    private void OnHostPeerAuthenticationFailed(long id) => ReleaseSeat(id, "ingresso non completato");

    private void ReleaseSeat(long id, string why)
    {
        _inWorld.Remove((int)id);
        var seat = _roster?.SeatOf((int)id);
        if (_roster is not null && _roster.Release((int)id))
        {
            GD.Print($"{Tag} giocatore {why}: peer {id}; giocatori {_roster.PlayerCount}/{NetProtocol.MaxPlayers}");
            if (seat is { Connected: true })
            {
                Characters?.Leave(seat);
                CharactersChanged?.Invoke();
            }

            PlayersChanged?.Invoke();
        }
    }

    // ---------------------------------------------------------------- personaggi (T-011)

    private void SendOffer(int peer, CharacterOffer offer)
    {
        var what = offer.Character is { } character ? $"il personaggio {character.CharacterId:D}" : offer.MustCreate ? "di crearlo" : $"il rifiuto {offer.Refusal}";
        GD.Print($"{Tag} al peer {peer}: {what}");
        RpcId(peer, MethodName.OfferCharacter, offer.ToBytes());
        if (offer.Character is not null)
        {
            CharactersChanged?.Invoke();
        }
    }

    /// <summary>Sul client: chiede all'ospite di creare il personaggio con queste scelte; la risposta arriva con <see cref="CharacterOffered"/>.</summary>
    public void RequestCharacter(CharacterCreateRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (State == SessionState.Joined)
        {
            RpcId(1, MethodName.CreateCharacter, request.ToBytes());
        }
    }

    /// <summary>
    /// Sul client: dice all'ospite com'è ora il proprio personaggio (a ogni salvataggio del client), fin dove ha
    /// applicato i cambi dell'ospite e che cosa non gli è entrato (<see cref="MatchItems"/>).
    /// </summary>
    public void ReportCharacter(NetCharacter character, int applied, IReadOnlyList<NetSpill> spilled)
    {
        ArgumentNullException.ThrowIfNull(character);
        if (State == SessionState.Joined)
        {
            RpcId(1, MethodName.SubmitCharacter, new CharacterReport(character, applied, spilled).ToBytes());
        }
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void OfferCharacter(byte[] data)
    {
        if (State != SessionState.Joined)
        {
            return;
        }

        var offer = CharacterOffer.FromBytes(data);
        if (offer is null)
        {
            GD.PrintErr($"{Tag} offerta del personaggio illeggibile: scartata");
            return;
        }

        Offer = offer;
        GD.Print($"{Tag} dall'ospite: {(offer.Character is { } character ? $"il personaggio {character.CharacterId:D} ({character.Name})" : offer.MustCreate ? "crea il tuo personaggio" : $"creazione rifiutata ({offer.Refusal})")}");
        CharacterOffered?.Invoke(offer);
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void CreateCharacter(byte[] data)
    {
        var peer = Multiplayer.GetRemoteSenderId();
        if (State != SessionState.Hosting || Characters is not { } characters || _roster?.SeatOf(peer) is not { Connected: true } seat)
        {
            return;
        }

        var request = CharacterCreateRequest.FromBytes(data);
        if (request is null)
        {
            GD.Print($"{Tag} richiesta di creazione illeggibile dal peer {peer}: scartata");
            return;
        }

        SendOffer(peer, characters.Create(seat, request));
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void SubmitCharacter(byte[] data)
    {
        var peer = Multiplayer.GetRemoteSenderId();
        if (State != SessionState.Hosting || Characters is not { } characters || _roster?.SeatOf(peer) is not { Connected: true } seat)
        {
            return;
        }

        var report = CharacterReport.FromBytes(data);
        var refusal = report is null ? "illeggibile" : characters.Report(seat, report);
        if (refusal is not null)
        {
            // Un rapporto che non torna si scarta in silenzio (ARCHITETTURA §6.1): resta solo nel log.
            GD.Print($"{Tag} rapporto sul personaggio dal peer {peer} (membro {MemberTag.Of(seat.MemberId)}) scartato: {refusal}");
        }
    }

    // ---------------------------------------------------------------- client

    /// <summary>
    /// Entra nella partita indicata da <paramref name="codeOrAddress"/> (codice d'invito o
    /// <c>ip:porta</c>). Restituisce il codice dell'errore se il testo non va bene, o <c>null</c> se il
    /// collegamento è partito: l'esito arriva con <see cref="Joined"/> o <see cref="JoinFailed"/>.
    /// </summary>
    public string? Join(string codeOrAddress)
    {
        if (State != SessionState.Idle)
        {
            return SessionErrors.Busy;
        }

        if (Identity is null)
        {
            throw new InvalidOperationException("La sessione non ha l'identità del gioco (Main la mette all'avvio).");
        }

        var target = JoinTarget.Parse(codeOrAddress, JoinAddresses());
        if (!target.IsSuccess)
        {
            return target.Errors[0].Code;
        }

        var api = Api;
        api.AuthCallback = Callable.From<int, byte[]>(OnClientAuth);
        api.AuthTimeout = AuthTimeoutSec;
        ConnectClientSignals(api, true);
        _destinations = target.Value.Destinations;
        HostStopped = false;
        RejectedServerVersion = null;
        _attempt = -1;
        _relayJoinFailure = null;
        State = SessionState.Connecting;
        GD.Print($"{Tag} ingresso verso {(target.Value.FromInvite ? "il codice d'invito" : "l'indirizzo scritto a mano")}: {string.Join(", ", _destinations)}");
        TryNextCandidate();
        return null;
    }

    private void TryNextCandidate()
    {
        if (State != SessionState.Connecting)
        {
            return;
        }

        // Perché un tentativo via relay non è riuscito (relay muto, da aggiornare, partita chiusa): se è
        // l'ultimo, è il messaggio per la persona.
        if (_attempt >= 0 && _attempt < _destinations.Count && _destinations[_attempt].ViaRelay)
        {
            _relayJoinFailure = Transport.JoinFailureCode() ?? _relayJoinFailure;
        }

        ClosePeer();
        _replied = false;
        var generation = ++_generation;
        _attempt++;
        if (_attempt >= _destinations.Count)
        {
            FailJoin(_relayJoinFailure ?? SessionErrors.Unreachable);
            return;
        }

        var destination = _destinations[_attempt];
        var error = Transport.CreateClient(destination, Settings.ClientBindAddress, Settings.ClientLocalPort, Relay?.ControlPort ?? 0, out var peer);
        if (error != Error.Ok || peer is null)
        {
            GD.Print($"{Tag} collegamento a {destination} non avviato ({error})");
            Callable.From(TryNextCandidate).CallDeferred();
            return;
        }

        _peer = peer;
        Api.MultiplayerPeer = peer;
        var timeout = destination.Quick ? Relay?.DirectAttemptSeconds ?? AttemptTimeoutSec : AttemptTimeoutSec;
        GD.Print($"{Tag} collegamento a {destination}…");
        GetTree().CreateTimer(timeout).Timeout += () =>
        {
            if (IsInstanceValid(this) && generation == _generation && State == SessionState.Connecting && !_replied)
            {
                GD.Print($"{Tag} {destination} non risponde entro {timeout} s");
                TryNextCandidate();
            }
        };
    }

    private void OnClientAuthenticating(long id)
    {
        if (State == SessionState.Connecting && Identity is not null)
        {
            Api.SendAuth((int)id, JoinRequest.From(Identity, MemberId, DisplayName, DebugCommands).ToBytes());
        }
    }

    private void OnClientAuth(int id, byte[] data)
    {
        if (State != SessionState.Connecting)
        {
            return;
        }

        _replied = true;
        var reply = JoinReply.FromBytes(data);
        if (reply.IsAccepted)
        {
            Api.CompleteAuth(id);
            return;
        }

        // Chiudere il peer dentro la callback dell'autenticazione fa cadere il motore (T-059): si chiude dopo.
        var code = reply.Reason!.Value.Code();
        var serverVersion = reply.ShownServerVersion(Identity!.GameVersion);
        GD.Print($"{Tag} ingresso rifiutato dall'ospite: {code}{(serverVersion is null ? string.Empty : $", versione dell'ospite {serverVersion}")}");
        Callable.From(() => FailJoin(code, serverVersion)).CallDeferred();
    }

    private void OnClientAuthenticationFailed(long id)
    {
        if (State == SessionState.Connecting && !_replied)
        {
            Callable.From(TryNextCandidate).CallDeferred();
        }
    }

    private void OnConnectedToServer()
    {
        if (State != SessionState.Connecting)
        {
            return;
        }

        State = SessionState.Joined;
        GD.Print($"{Tag} entrato nella partita dell'ospite ({_destinations[_attempt]}), membro {MemberTag.Of(MemberId)}");
        Joined?.Invoke();
    }

    private void OnConnectionFailed()
    {
        if (State == SessionState.Connecting && !_replied)
        {
            Callable.From(TryNextCandidate).CallDeferred();
        }
    }

    private void OnServerDisconnected()
    {
        if (State == SessionState.Joined)
        {
            GD.Print($"{Tag} l'ospite ha chiuso la partita");
            Callable.From(() =>
            {
                Leave();
                HostLeft?.Invoke();
            }).CallDeferred();
        }
        else if (State == SessionState.Connecting && !_replied)
        {
            Callable.From(TryNextCandidate).CallDeferred();
        }
    }

    private void FailJoin(string code, string? serverVersion = null)
    {
        if (State != SessionState.Connecting)
        {
            return;
        }

        Leave();
        RejectedServerVersion = serverVersion;
        JoinFailed?.Invoke(code);
    }

    // ---------------------------------------------------------------- il server dedicato si ferma

    /// <summary>
    /// Sull'ospite: dice a ogni client che il server dedicato si sta fermando (SNZ-292, ARCHITETTURA §6.6), così chi esce legge «Il
    /// server si è fermato» e non «L'ospite ha lasciato la partita». La sessione la chiude chi chiama, poco dopo, con <see cref="Leave"/>.
    /// </summary>
    public void TellStopping()
    {
        if (State == SessionState.Hosting && _roster is not null)
        {
            foreach (var seat in _roster.Joined)
            {
                RpcId(seat.PeerId, MethodName.ReceiveStopping);
            }
        }
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ReceiveStopping()
    {
        if (State == SessionState.Joined && Multiplayer.GetRemoteSenderId() == 1)
        {
            GD.Print($"{Tag} il server dedicato si sta fermando");
            HostStopped = true;
        }
    }

    // ---------------------------------------------------------------- comuni

    /// <summary>
    /// Chiude la sessione: l'ospite smette di ascoltare e toglie la porta dal router, il client esce.
    /// Non va chiamata dentro una callback della <c>MultiplayerAPI</c> (si differisce).
    /// </summary>
    public void Leave()
    {
        if (State == SessionState.Idle)
        {
            return;
        }

        var wasHosting = State == SessionState.Hosting;
        if (wasHosting && Characters is { } characters && _roster is not null)
        {
            // L'ospite che esce salva, coi personaggi di chi è ancora dentro (ARCHITETTURA §6.6).
            characters.Close(_roster.Joined);
        }

        Characters = null;
        Offer = null;
        _generation++;
        var api = Api;
        if (wasHosting)
        {
            ConnectHostSignals(api, false);
        }
        else
        {
            ConnectClientSignals(api, false);
        }

        api.AuthCallback = default;
        _relayHost?.Close();
        _relayHost = null;
        _transport?.Close();
        ClosePeer();
        State = SessionState.Idle;
        if (wasHosting)
        {
            ClosePort();
            GD.Print($"{Tag} partita {CampaignId:D} chiusa");
        }

        _roster = null;
        _inWorld.Clear();
        CampaignId = null;
        Invite = null;
        PortResult = null;
        RelayFailure = null;
        _publicAddress = null;
        ShareableAddresses = [];
        _destinations = [];
        if (wasHosting)
        {
            HostingEnded?.Invoke();
        }
    }

    private void ConnectHostSignals(SceneMultiplayer api, bool connect)
    {
        if (connect)
        {
            api.PeerConnected += OnHostPeerConnected;
            api.PeerDisconnected += OnHostPeerDisconnected;
            api.PeerAuthenticationFailed += OnHostPeerAuthenticationFailed;
        }
        else
        {
            api.PeerConnected -= OnHostPeerConnected;
            api.PeerDisconnected -= OnHostPeerDisconnected;
            api.PeerAuthenticationFailed -= OnHostPeerAuthenticationFailed;
        }
    }

    private void ConnectClientSignals(SceneMultiplayer api, bool connect)
    {
        if (connect)
        {
            api.PeerAuthenticating += OnClientAuthenticating;
            api.PeerAuthenticationFailed += OnClientAuthenticationFailed;
            api.ConnectedToServer += OnConnectedToServer;
            api.ConnectionFailed += OnConnectionFailed;
            api.ServerDisconnected += OnServerDisconnected;
        }
        else
        {
            api.PeerAuthenticating -= OnClientAuthenticating;
            api.PeerAuthenticationFailed -= OnClientAuthenticationFailed;
            api.ConnectedToServer -= OnConnectedToServer;
            api.ConnectionFailed -= OnConnectionFailed;
            api.ServerDisconnected -= OnServerDisconnected;
        }
    }

    private void ClosePort()
    {
        var opener = _portOpener;
        var task = _portTask;
        var cancel = _portCancel;
        var port = Settings.Port;
        _portOpener = null;
        _portTask = null;
        _portCancel = null;
        if (opener is null || task is null || cancel is null)
        {
            return;
        }

        // Un'apertura in corso si annulla e si aspetta: la mappatura di questa partita si toglie qui,
        // prima che la sessione si chiuda (anche all'uscita dal gioco) e prima che un'altra ne apra una.
        cancel.Cancel();
        if (!task.IsCompleted)
        {
            GD.Print($"{Tag} router: apertura della porta {port} in corso, si annulla");
            task.Wait(PortCloseWaitMsec);
        }

        if (task.IsCompleted)
        {
            GD.Print($"{Tag} router: {opener.Close(port)}");
            cancel.Dispose();
            return;
        }

        // Un router che non risponde entro il tetto: la mappatura (se arriva) la toglie l'apritore stesso,
        // perché l'apertura è annullata.
        GD.PrintErr($"{Tag} router: l'apertura della porta {port} non si è fermata entro {PortCloseWaitMsec} ms");
        task.ContinueWith(_ =>
        {
            opener.Close(port);
            cancel.Dispose();
        }, TaskScheduler.Default);
    }

    private void ClosePeer()
    {
        if (_peer is null)
        {
            return;
        }

        var api = Api;
        if (api.MultiplayerPeer == _peer)
        {
            // Il peer di default della scena: senza rete, e chi chiede i peer non trova un errore.
            api.MultiplayerPeer = new OfflineMultiplayerPeer();
        }

        _peer.Close();
        _peer = null;
    }

    private static IPAddress[] LocalAddresses() =>
        [.. IP.GetLocalAddresses().Select(text => IPAddress.TryParse(text, out var address) ? address : null).OfType<IPAddress>()];
}
