using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Combat;
using Sanzen.Gameplay;

namespace Sanzen.Net;

/// <summary>
/// La sincronizzazione della partita (T-010, ARCHITETTURA §6.1, §6.3): sta nella scena di gioco, uguale su
/// ospite e client, con due <see cref="MultiplayerSpawner"/> dell'ospite, uno per i personaggi e uno per le
/// entità (nemici, oggetti a terra: i tipi li registra chi compone il gioco in <see cref="Kinds"/>).
/// <para>Personaggi (A-04): ognuno muove il proprio, che resta il nodo locale della scena; il client manda
/// all'ospite posizione, direzione, se è accovacciato e se scivola a 30 Hz, l'ospite le controlla con <see cref="MoveAuthority"/>
/// (Sanzen.Core) e, se non sono plausibili, riporta il client all'ultima posizione buona. Per ogni
/// giocatore l'ospite fa nascere una pedina, visibile a tutti tranne a lui, che si muove interpolata
/// (<see cref="ReplicatedBody"/>); chi esce sparisce per tutti. L'ospite ricorda l'ultima posizione buona di
/// ogni client anche dopo che è uscito (<see cref="TryGetLastPosition"/>): è dove si salva il suo personaggio
/// (T-011). Dove comincia lo decide l'ospite (<see cref="IMemberCharacters.StartOf"/>, D-42): la pedina nasce
/// lì, e il client ci mette il suo personaggio (<see cref="PlaceOwnState"/>) prima di mandare la sua prima
/// posizione, che così non è un salto.</para>
/// <para>Entità: le crea, le muove e le toglie solo l'ospite (<see cref="SpawnEntity"/>,
/// <see cref="RemoveEntity"/>); la raccolta la chiede chiunque (<see cref="RequestPickup"/>) e la decide
/// l'ospite con <see cref="EntityLedger"/>: la prima richiesta prende l'oggetto, che sparisce per tutti, le
/// altre ricevono un rifiuto silenzioso.</para>
/// <para>Oggetti (RF-13): le pile a terra sono entità (<see cref="GroundItem"/>); lasciarle, raccoglierle e dare
/// a un compagno lo decide <see cref="Items"/>, e qui ci sono le RPC che portano le richieste e le risposte, e
/// l'elenco dei personaggi presenti (<see cref="Present"/>).</para>
/// <para>Nodi di risorse e distruttibili (SNZ-34): i loro segni sono entità, e usare un nodo è chiederne la raccolta; decide
/// <see cref="Gathering"/>.</para>
/// <para>Combattimento (SNZ-92): lo decide <see cref="Combat"/>, e qui ci sono le RPC delle richieste (l'abilità, la
/// pozione), dei no, dei gesti, della vita di tutti e del livello di ognuno.</para>
/// <para>Luoghi di prova in gruppo (SNZ-130): coi comandi di prova l'ospite porta tutti in un luogo di prova (<see cref="Gather"/>), ognuno
/// al suo posto libero, e chi entra dopo arriva lì; il client lo costruisce e poi ci va (<see cref="GatherAt"/>, <see cref="GatherHandler"/>).</para>
/// <para>Un client riceve qualcosa solo da quando ha detto all'ospite di avere la scena pronta
/// (<see cref="Session.EnterWorld"/>). Senza sessione (si gioca da soli dal menu) non ci sono
/// pedine né messaggi, ma le entità ci sono lo stesso e le decide questo PC, con lo stesso codice dell'ospite.
/// Le RPC della partita stanno qui e in <see cref="Session"/>, e in nessun altro posto.</para>
/// </summary>
public partial class MatchSync : Node
{
    private const string Tag = "[Sanzen] partita:";
    private const string AvatarScene = "res://scenes/gameplay/player_avatar.tscn";
    /// <summary>Il peer dell'ospite.</summary>
    public const int HostPeer = 1;

    private readonly Dictionary<int, Node3D> _avatars = [];
    private readonly Dictionary<int, Node3D> _entities = [];
    private readonly Dictionary<int, MoveAuthority> _moves = [];
    private readonly Dictionary<int, Vector3> _lastPositions = [];
    private readonly Dictionary<int, Vector3> _summons = [];

    // Fino a quando (ReplicatedBody.Now) l'ultimo Gather aspetta i portati che non sono ancora arrivati (SNZ-405, relay.gatherSeconds).
    private long _gatherUntil;
    private readonly Dictionary<int, PendingLeap> _leaps = [];

    // Quanto, oltre al volo, l'ospite aspetta l'arrivo di un balzo di un client (SNZ-300): l'andata del messaggio e il ritardo dei pacchetti.
    private const long LeapGraceMsec = 1500;
    private readonly EntityLedger _ledger = new();
    private readonly RefusalLog _refusals = new();
    private Node3D _playerRoot = null!;
    private Node3D _entityRoot = null!;
    private MultiplayerSpawner _playerSpawner = null!;
    private MultiplayerSpawner _entitySpawner = null!;
    private PlayerController? _localPlayer;
    private Vector3 _spawnPoint;
    private MovementParameters _movement = null!;
    private GroundProbe? _ground;
    private int _epoch;
    private long _nextOwnState;
    private long _lastOwnState = -1;
    private double _ownClockMsec = -1;
    private bool _hostInWorld;
    private bool _placed;
    private bool _listening;
    private bool _decides;
    private string? _gathering;
    private Vector3 _gatherStart;

    /// <summary>La sessione di questo PC; la mette <c>Main</c> aprendo la scena. Senza, non c'è nessun altro.</summary>
    public Session? Session { get; set; }

    /// <summary>I tipi di entità; li mette <c>Main</c> aprendo la scena.</summary>
    public ReplicatedKinds Kinds { get; set; } = new();

    /// <summary>Gli oggetti che passano di mano; li mette <c>Main</c> aprendo la scena. Senza, le entità si raccolgono e basta.</summary>
    public MatchItems? Items { get; set; }

    /// <summary>Il combattimento; lo mette <c>Main</c> aprendo la scena. Senza, non combatte nessuno.</summary>
    public MatchCombat? Combat { get; set; }

    /// <summary>L'ora della partita (SNZ-23); la mette <c>Main</c> aprendo la scena. Senza, i client non la sanno.</summary>
    public MatchClock? Clock { get; set; }

    /// <summary>I luoghi del gioco (SNZ-24); li mette <c>Main</c> aprendo la scena. Senza, si sta tutti nella scena.</summary>
    public IMatchPlaces? Places { get; set; }

    /// <summary>Le espressioni (SNZ-147); le mette <c>Main</c> aprendo la scena. Senza, nessuno ne chiede.</summary>
    public MatchFaces? Faces { get; set; }

    /// <summary>La morte e la rinascita (SNZ-42); le mette <c>Main</c> aprendo la scena. Senza, chi muore resta a terra.</summary>
    public MatchDeaths? Deaths { get; set; }

    /// <summary>Chi cade nel vuoto torna al campo base (SNZ-114); la mette <c>Main</c> aprendo la scena. Senza, si cade senza fine.</summary>
    public MatchFalls? Falls { get; set; }

    /// <summary>Il KO e la rianimazione (SNZ-203); li mette <c>Main</c> aprendo la scena. Senza, nessuno invita a rianimare.</summary>
    public MatchKnockouts? Knockouts { get; set; }

    /// <summary>Le pile che aspettano a terra al campo base (SNZ-198); <c>null</c> se la scena non le segue.</summary>
    public MatchLeftovers? Leftovers { get; set; }

    /// <summary>Le strutture costruite sui lotti del campo base (SNZ-26); le mette <c>Main</c> aprendo la scena. Senza, i client non le sanno.</summary>
    public MatchBaseCamp? BaseCamp { get; set; }

    /// <summary>La mappa del gruppo nei dungeon (SNZ-243): la scrive chi decide e la dice a tutti.</summary>
    public MatchDungeonMap? DungeonMap { get; set; }

    /// <summary>L'albero della classe (SNZ-345): lo sblocco di un nodo, che decide chi decide.</summary>
    public MatchClasses? Classes { get; set; }

    /// <summary>La bacheca della gilda (SNZ-367): presa, consegna e diario, che decide chi decide.</summary>
    public MatchQuests? Quests { get; set; }

    /// <summary>I nodi di risorse e i distruttibili (SNZ-34); li mette <c>Main</c> aprendo la scena. Senza, nessun nodo si raccoglie.</summary>
    public MatchGathering? Gathering { get; set; }

    /// <summary>
    /// Sul client, coi luoghi di prova (SNZ-130): l'ospite porta il gruppo nel luogo di prova col nome dato. Chi lo riceve lo costruisce e
    /// poi chiama l'azione, che mette lì il personaggio di questo PC; senza, ci si va e basta. La mette chi tiene i luoghi di prova.
    /// </summary>
    public Action<string, Action>? GatherHandler { get; set; }

    /// <summary>
    /// Sull'ospite: se un punto è di un luogo di prova (SNZ-130). Chi ci era rimasto, quando il gruppo non c'è, comincia dal punto della
    /// scena e non nel vuoto. La mette chi tiene i luoghi di prova; senza, ogni punto vale.
    /// </summary>
    public Func<Vector3, bool>? GatherArea { get; set; }

    /// <summary>Sul client: l'ospite ha detto dove comincia il personaggio di questo PC, che da allora sta dove lo mette lui.</summary>
    public bool IsPlaced => _placed;

    /// <summary>Il personaggio del giocatore locale.</summary>
    [Export]
    public NodePath LocalPlayerPath { get; set; } = new();

    /// <summary>Questo PC ospita la partita.</summary>
    public bool IsHost => Session?.State == SessionState.Hosting;

    /// <summary>Questo PC è un client entrato nella partita.</summary>
    public bool IsClient => Session?.State == SessionState.Joined;

    /// <summary>Sul client: l'ospite ha la scena pronta e ha cominciato a mandare (dalla sua pedina).</summary>
    public bool HostInWorld => _hostInWorld;

    /// <summary>Le pedine dei giocatori presenti qui, per peer (sul client manca la propria).</summary>
    public IReadOnlyDictionary<int, Node3D> Avatars => _avatars;

    /// <summary>Le entità presenti qui, per numero.</summary>
    public IReadOnlyDictionary<int, Node3D> Entities => _entities;

    /// <summary>Le stesse entità, per chi le scorre a ogni fotogramma: il dizionario si scorre senza allocare.</summary>
    internal Dictionary<int, Node3D> EntityTable => _entities;

    /// <summary>I personaggi presenti, per peer: l'elenco lo fa l'ospite; da soli è vuoto.</summary>
    public IReadOnlyList<PresentCharacter> Present
    {
        get;
        private set
        {
            field = value;
            foreach (var peer in _avatars.Keys)
            {
                Dress(peer);
            }
        }
    } = [];

    /// <summary>Chi veste le pedine (SNZ-121); senza, restano nude.</summary>
    public Wardrobe? Wardrobe { get; set; }

    /// <summary>Il peer di questo PC: 1 per chi decide (l'ospite, o chi gioca da solo).</summary>
    public int OwnPeer => _decides ? HostPeer : Multiplayer.GetUniqueId();

    /// <summary>Un oggetto è stato raccolto (su tutti): il numero, il tipo e il peer che l'ha preso.</summary>
    public event Action<int, string, int>? ItemPickedUp;

    /// <summary>Sull'ospite: una richiesta di raccolta non è passata (per esempio l'oggetto l'aveva già preso un altro).</summary>
    public event Action<int, int, ClaimResult>? PickupRejected;

    /// <summary>Sull'ospite: uno stato del personaggio di un client non era plausibile, e il client torna indietro.</summary>
    public event Action<int>? MoveRejected;

    /// <summary>Sul client: l'ospite ha riportato il personaggio all'ultima posizione buona.</summary>
    public event Action? OwnStateCorrected;

    /// <summary>
    /// Sull'ospite: l'ultima posizione buona del personaggio del client <paramref name="peer"/> (quella
    /// d'ingresso finché non si muove), anche se è appena uscito; falso per un peer mai entrato.
    /// </summary>
    public bool TryGetLastPosition(int peer, out Vector3 position) => _lastPositions.TryGetValue(peer, out position);

    /// <summary>
    /// Sull'ospite (SNZ-400): l'ultimo <see cref="Gather"/> non è ancora finito, cioè qualcuno dei portati non ha ancora detto di essere al suo
    /// posto. Chi esce dalla partita non conta più. Dalla SNZ-405 l'attesa ha un tetto, <c>relay.gatherSeconds</c>: passato quello, il gruppo
    /// conta come arrivato anche se un portato non l'ha detto, così un client che non arriva non chiude i passaggi a tutti. Chi arriva tardi
    /// l'ospite lo accetta lo stesso al suo posto.
    /// </summary>
    public bool IsGathering => _summons.Count > 0 && ReplicatedBody.Now < _gatherUntil;

    /// <summary>Sull'ospite: se il client <paramref name="peer"/> tiene in mano la mappa del dungeon, nell'ultimo stato accettato (SNZ-243).</summary>
    public bool ReadsMap(int peer) => _moves.TryGetValue(peer, out var authority) && authority.LastGood.IsReadingMap;

    /// <summary>Sull'ospite: dove guarda il client <paramref name="peer"/>, nell'ultimo stato accettato; 0 se non si sa.</summary>
    public float YawOf(int peer) => _moves.TryGetValue(peer, out var authority) ? authority.LastGood.Yaw : 0f;

    /// <summary>
    /// Dov'è il personaggio del peer: il proprio dal nodo locale; gli altri, sull'ospite dall'ultima posizione
    /// buona e sul client dalla pedina; <c>null</c> se non si sa.
    /// </summary>
    public Vector3? PositionOf(int peer)
    {
        if (peer == OwnPeer)
        {
            return _localPlayer?.GlobalPosition;
        }

        if (_decides)
        {
            return _lastPositions.TryGetValue(peer, out var last) ? last : null;
        }

        return _avatars.TryGetValue(peer, out var avatar) ? avatar.GlobalPosition : null;
    }

    /// <summary>La faccia del personaggio del peer (SNZ-147): il proprio dal nodo locale, gli altri dalla pedina; <c>null</c> se non c'è.</summary>
    public CharacterFace? FaceOf(int peer) =>
        (peer == OwnPeer ? _localPlayer : _avatars.GetValueOrDefault(peer)) is { } character ? CharacterFace.Of(character) : null;

    /// <summary>Da chi decide: se il personaggio del peer è morto (<see cref="MatchCombat.IsDead"/>).</summary>
    public bool IsDead(int peer) => Combat?.IsDead(peer) ?? false;

    /// <summary>Sull'ospite (o da soli): se il personaggio del peer è KO (SNZ-203).</summary>
    public bool IsDown(int peer) => Combat?.IsDown(peer) ?? false;

    /// <summary>Sull'ospite: un rifiuto nel registro, al più una riga al secondo per client (<see cref="RefusalLog"/>).</summary>
    public void LogRefusal(int peer, string message)
    {
        if (_refusals.Add(peer, message, ReplicatedBody.Now) is { } line)
        {
            GD.Print(line);
        }
    }

    /// <summary>Il componente di rete di un'entità o di una pedina.</summary>
    public static ReplicatedBody BodyOf(Node3D root) => root.GetNode<ReplicatedBody>(ReplicatedBody.NodeName);

    public override void _Ready()
    {
        _playerRoot = new Node3D { Name = "Players" };
        _entityRoot = new Node3D { Name = "Entities" };
        AddChild(_playerRoot);
        AddChild(_entityRoot);
        _playerSpawner = new MultiplayerSpawner
        {
            Name = "PlayerSpawner",
            SpawnPath = new NodePath("../Players"),
            SpawnFunction = Callable.From<Godot.Collections.Array, Node>(SpawnAvatar),
        };
        _entitySpawner = new MultiplayerSpawner
        {
            Name = "EntitySpawner",
            SpawnPath = new NodePath("../Entities"),
            SpawnFunction = Callable.From<Godot.Collections.Array, Node>(SpawnEntityNode),
        };
        AddChild(_playerSpawner);
        AddChild(_entitySpawner);

        _localPlayer = GetNodeOrNull<PlayerController>(LocalPlayerPath);
        _spawnPoint = _localPlayer?.GlobalPosition ?? Vector3.Zero;
        _movement = LoadMovement();
        _decides = !IsClient;
        if (_decides)
        {
            _ground = new GroundProbe { Name = "GroundProbe" };
            AddChild(_ground);
            _ground.Prepare(_localPlayer, _movement);
        }

        Combat?.Open();
        Deaths?.Open();
        Knockouts?.Open();
        Gathering?.Open();
        Classes?.Open();
        if (Session is null || (!IsHost && !IsClient))
        {
            return;
        }

        if (IsHost)
        {
            Multiplayer.PeerConnected += OnPeerConnected;
            Multiplayer.PeerDisconnected += OnPeerDisconnected;
            Session.CharactersChanged += AnnouncePresent;
            Session.PeerEnteredWorld += SendStart;
            _listening = true;
            AddAvatar(HostPeer);
            foreach (var seat in Session.JoinedPlayers)
            {
                AddAvatar(seat.PeerId);
            }

            foreach (var peer in Session.PeersInWorld)
            {
                SendStart(peer);
            }

            GD.Print($"{Tag} l'ospite è nella scena di gioco, giocatori {Session.PlayerCount}");
        }
        else
        {
            _playerRoot.ChildEnteredTree += _ => _hostInWorld = true;
            Session.EnterWorld();
            GD.Print($"{Tag} scena di gioco pronta, detto all'ospite");
        }
    }

    public override void _ExitTree()
    {
        Combat?.Close();
        Deaths?.Close();
        Knockouts?.Close();
        Gathering?.Close();
        Classes?.Close();
        if (_listening)
        {
            _listening = false;
            Multiplayer.PeerConnected -= OnPeerConnected;
            Multiplayer.PeerDisconnected -= OnPeerDisconnected;
            Session!.CharactersChanged -= AnnouncePresent;
            Session!.PeerEnteredWorld -= SendStart;
        }
    }

    public override void _PhysicsProcess(double delta)
    {
        Combat?.Step(delta);
        Clock?.Step(delta);
        Faces?.Step(delta);
        Deaths?.Step();
        Falls?.Step();
        Knockouts?.Step(delta);
        Leftovers?.Step();
        Gathering?.Step();
        if (_decides)
        {
            Items?.StepArrivals();
            Classes?.Step();
        }

        var refused = _refusals.Due(ReplicatedBody.Now);
        for (var line = 0; line < refused.Count; line++)
        {
            GD.Print(refused[line]);
        }

        if (!IsClient || !_hostInWorld || !_placed || _localPlayer is null)
        {
            return;
        }

        // L'istante del proprio stato è il tempo della fisica, che ha mosso il personaggio: dopo un
        // fotogramma lento il motore recupera più passi di fila, e l'orologio di sistema li vedrebbe
        // nello stesso millisecondo con la distanza di molti (MoveAuthority li rifiuterebbe).
        _ownClockMsec = _ownClockMsec < 0 ? ReplicatedBody.Now : _ownClockMsec + (delta * 1000);
        if ((long)_ownClockMsec >= _nextOwnState)
        {
            SendOwnState();
        }
    }

    // In pausa i passi non arrivano: l'ospite dice ai client che l'ora è ferma, e poi che riprende (SNZ-23).
    public override void _Notification(int what)
    {
        if (what == NotificationPaused || what == NotificationUnpaused)
        {
            Clock?.TellAll(what == NotificationUnpaused);
        }
    }

    private void SendOwnState()
    {
        var now = (long)_ownClockMsec;
        if (!_placed || _localPlayer is null || now <= _lastOwnState || _localPlayer.IsLeaping)
        {
            return; // in volo nel balzo (SNZ-300) si manda solo l'arrivo
        }

        _lastOwnState = now;
        _nextOwnState = now + NetTiming.OwnStateIntervalMsec;
        var position = _localPlayer.GlobalPosition;
        RpcId(HostPeer, MethodName.SubmitOwnState, _epoch, now, position.X, position.Y, position.Z, _localPlayer.GlobalRotation.Y, _localPlayer.IsLow, (int)_localPlayer.Impulse, _localPlayer.IsAirborne, (int)_localPlayer.Jumps, _localPlayer.Animator.IsWeaponDrawn, _localPlayer.Combat.IsGuarding, _localPlayer.ReadsMap);
    }

    // ---------------------------------------------------------------- entità (chi decide: l'ospite, o da soli questo PC)

    /// <summary>
    /// Sull'ospite, o da soli: fa nascere per tutti un'entità del tipo <paramref name="kind"/>, col testo
    /// <paramref name="detail"/> che il suo tipo sa leggere; restituisce il suo numero, o 0 su un client.
    /// </summary>
    public int SpawnEntity(string kind, Vector3 position, float yaw, bool collectible, string detail = "")
    {
        if (!_decides)
        {
            return 0;
        }

        if (!Kinds.Contains(kind))
        {
            throw new ArgumentException($"tipo di entità non registrato: {kind}", nameof(kind));
        }

        var id = _ledger.Add(kind, collectible);
        var root = (Node3D)_entitySpawner.Spawn(new Godot.Collections.Array { id, kind, position.X, position.Y, position.Z, yaw, detail });
        BodyOf(root).PublishCurrent();
        return id;
    }

    /// <summary>Sull'ospite, o da soli: dove si posa ciò che si lascia in <paramref name="at"/> (SNZ-110).</summary>
    public Vector3 FloorUnder(Vector3 at) => _ground?.Under(at) ?? at;

    /// <summary>Se sotto <paramref name="at"/> c'è un pavimento su cui posare qualcosa, lì o più in basso (SNZ-114). Senza la sonda del terreno, sì.</summary>
    public bool HasFloorUnder(Vector3 at) => _ground?.HasFloorUnder(at) ?? true;

    /// <summary>
    /// Sull'ospite, coi comandi di prova (SNZ-130): il suo personaggio è in <paramref name="start"/>, l'inizio del luogo di prova
    /// <paramref name="place"/>, e ci porta tutti quelli che sono in partita, ognuno al suo posto libero (<see cref="GroupSeats"/>). Il client
    /// costruisce il luogo, ci mette il suo personaggio e lo dice con la sua posizione, che l'ospite accetta perché è il posto che gli ha dato.
    /// Chi entra dopo, o rientra, arriva lì. Da soli e su un client non fa niente.
    /// <para>Con <paramref name="fromTrialPlaces"/> (SNZ-404: dal dungeon) porta solo chi sta in un luogo di prova (<see cref="GatherArea"/>), o ci
    /// sta arrivando: chi si è estratto ed è in città (<see cref="SendAlone"/>) resta dov'è.</para>
    /// </summary>
    public void Gather(string place, Vector3 start, bool fromTrialPlaces = false)
    {
        if (!IsHost)
        {
            return;
        }

        var stay = fromTrialPlaces && GatherArea is { } area
            ? Session!.PeersInWorld.Where(peer => peer != HostPeer && WhereIs(peer) is { } at && !area(at)).ToHashSet()
            : [];
        (_gathering, _gatherStart) = (place, start);
        _summons.Clear();
        // Senza i parametri del relay (Session.Relay li ha sempre, da parametri.json) l'attesa resta senza tetto, come prima della SNZ-405.
        _gatherUntil = Session!.Relay is { } relay ? ReplicatedBody.Now + (long)(relay.GatherSeconds * 1000) : long.MaxValue;
        var taken = new List<Vector3> { start };
        foreach (var peer in Session!.PeersInWorld)
        {
            if (peer != HostPeer && !stay.Contains(peer) && _moves.TryGetValue(peer, out var authority))
            {
                var seat = SeatAmong(taken);
                taken.Add(seat);
                _summons[peer] = seat;
                RpcId(peer, MethodName.GatherAt, place, authority.Epoch, seat.X, seat.Y, seat.Z);
            }
        }

        GD.Print($"{Tag} l'ospite porta il gruppo in {place}: {_summons.Count} collegati{(stay.Count > 0 ? $", {stay.Count} restano dove sono" : string.Empty)}");
    }

    /// <summary>
    /// Sull'ospite (SNZ-404): porta solo il client <paramref name="peer"/> nel luogo <paramref name="place"/>, al primo posto libero accanto a
    /// <paramref name="start"/> (<see cref="GroupSeats"/>), con la stessa RPC del gruppo (<see cref="GatherAt"/>); gli altri restano dove sono, e chi
    /// entra dopo arriva ancora dove sta il gruppo. Finché non dice di essere arrivato, al più per <c>relay.gatherSeconds</c>, i passaggi aspettano
    /// (<see cref="IsGathering"/>). Falso se non è un client in partita.
    /// </summary>
    public bool SendAlone(int peer, string place, Vector3 start)
    {
        if (!IsHost || peer == HostPeer || !_moves.TryGetValue(peer, out var authority))
        {
            return false;
        }

        // Il luogo d'arrivo c'è sull'ospite, che ne guarda lo spazio e poi i passi.
        Places?.Prepare(start);
        var seat = SeatNear(start, OthersThan(peer));
        _summons[peer] = seat;
        var until = Session!.Relay is { } relay ? ReplicatedBody.Now + (long)(relay.GatherSeconds * 1000) : long.MaxValue;
        _gatherUntil = Math.Max(_gatherUntil, until);
        RpcId(peer, MethodName.GatherAt, place, authority.Epoch, seat.X, seat.Y, seat.Z);
        GD.Print($"{Tag} l'ospite porta solo il peer {peer} in {place}");
        return true;
    }

    // Dove sta, o sta arrivando, il client: il posto dato dall'ospite finché non ci è arrivato, se no l'ultima posizione buona.
    private Vector3? WhereIs(int peer) =>
        _summons.TryGetValue(peer, out var seat) ? seat : _lastPositions.TryGetValue(peer, out var at) ? at : null;

    // Il primo posto libero all'inizio del luogo di prova del gruppo, lontano da quelli presi: lo spazio lo guarda l'ospite, che ha il luogo.
    private Vector3 SeatAmong(List<Vector3> taken) => SeatNear(_gatherStart, taken);

    private Vector3 SeatNear(Vector3 start, List<Vector3> taken) =>
        ToGodot(GroupSeats.Pick(ToCore(start), [.. taken.Select(ToCore)], seat => _ground?.HasRoom(ToGodot(seat)) ?? true));

    // Dove stanno, o stanno arrivando, tutti gli altri presenti.
    private List<Vector3> OthersThan(int peer)
    {
        var taken = new List<Vector3>();
        if (_localPlayer is not null)
        {
            taken.Add(_localPlayer.GlobalPosition);
        }

        foreach (var (other, at) in _lastPositions)
        {
            if (other != peer && _avatars.ContainsKey(other))
            {
                taken.Add(_summons.TryGetValue(other, out var seat) ? seat : at);
            }
        }

        return taken;
    }

    private static System.Numerics.Vector3 ToCore(Vector3 at) => new(at.X, at.Y, at.Z);

    private static Vector3 ToGodot(System.Numerics.Vector3 at) => new(at.X, at.Y, at.Z);

    /// <summary>Sull'ospite, o da soli: toglie l'entità per tutti (un nemico ucciso, un oggetto che sparisce).</summary>
    public bool RemoveEntity(int id)
    {
        if (!_decides || !_ledger.Remove(id))
        {
            return false;
        }

        Despawn(id);
        return true;
    }

    /// <summary>Sull'ospite, o da soli: toglie per tutti l'entità di cui <paramref name="root"/> è la radice.</summary>
    public bool RemoveEntity(Node3D root) => RemoveEntity(_entities.FirstOrDefault(entity => entity.Value == root).Key);

    /// <summary>Il giocatore locale chiede di raccogliere l'oggetto <paramref name="id"/>; decide l'ospite.</summary>
    public void RequestPickup(int id)
    {
        if (_decides)
        {
            ResolvePickup(id, HostPeer);
        }
        else if (IsClient && _hostInWorld)
        {
            RpcId(HostPeer, MethodName.ClaimPickup, id);
        }
    }

    private void ResolvePickup(int id, int peer)
    {
        // Da morti e da KO (SNZ-203) non si raccoglie.
        if (IsDead(peer) || IsDown(peer))
        {
            Items?.Answer(peer, null);
            return;
        }

        if (Items is { } items && _entities.TryGetValue(id, out var entity) && entity is GroundItem item)
        {
            items.DecidePickUp(peer, id, item);
            return;
        }

        if (Gathering is { } gathering && _entities.TryGetValue(id, out var spot) && spot is Gameplay.Gathering.GatheringMark mark)
        {
            gathering.Decide(peer, id, mark);
            return;
        }

        if (TakeEntity(id, peer) != ClaimResult.Claimed)
        {
            // Chi arriva secondo riceve un no senza parole: l'oggetto sparisce anche per lui.
            Items?.Answer(peer, null);
        }
    }

    /// <summary>Sull'ospite, o da soli: il peer prende l'entità, che sparisce per tutti; la prima richiesta vince.</summary>
    public ClaimResult TakeEntity(int id, int peer)
    {
        if (!_decides)
        {
            return ClaimResult.Unknown;
        }

        var kind = _ledger.KindOf(id) ?? string.Empty;
        var result = _ledger.TryClaim(id, peer);
        if (result != ClaimResult.Claimed)
        {
            LogRefusal(peer, $"{Tag} raccolta di {id} dal peer {peer} rifiutata ({result})");
            PickupRejected?.Invoke(id, peer, result);
            return result;
        }

        Despawn(id);
        GD.Print($"{Tag} oggetto {id} ({kind}) raccolto dal peer {peer}");
        foreach (var other in Session?.PeersInWorld ?? [])
        {
            RpcId(other, MethodName.AnnouncePickup, id, kind, peer);
        }

        ItemPickedUp?.Invoke(id, kind, peer);
        return result;
    }

    private void Despawn(int id)
    {
        if (_entities.Remove(id, out var node))
        {
            // Lo spawner dell'ospite lo toglie a tutti quando esce dall'albero.
            node.QueueFree();
        }
    }

    private Node SpawnEntityNode(Godot.Collections.Array data)
    {
        var id = data[0].AsInt32();
        var kind = data[1].AsString();
        var root = Kinds.Create(kind, data[6].AsString());
        if (root is null)
        {
            GD.PushError($"{Tag} entità che questo PC non sa costruire: {kind}");
            root = new Node3D();
        }

        root.Name = $"E{id}";
        root.Position = new Vector3(data[2].AsSingle(), data[3].AsSingle(), data[4].AsSingle());
        root.Rotation = new Vector3(0f, data[5].AsSingle(), 0f);
        root.SetMeta("net_kind", kind);
        ReplicatedBody.Attach(root, IsInWorld, Kinds.IsStill(kind) ? BodyMode.Still : _decides ? BodyMode.Source : BodyMode.Remote);
        _entities[id] = root;
        root.TreeExiting += () =>
        {
            if (_entities.TryGetValue(id, out var current) && current == root)
            {
                _entities.Remove(id);
            }
        };
        return root;
    }

    // ---------------------------------------------------------------- oggetti che passano di mano (RF-13)

    /// <summary>Il giocatore di questo PC chiede di cedere una pila, a terra o a un compagno; decide l'ospite.</summary>
    public void RequestOffer(ItemOffer offer)
    {
        ArgumentNullException.ThrowIfNull(offer);
        if (_decides)
        {
            Items?.DecideOffer(HostPeer, offer);
        }
        else if (IsClient && _hostInWorld)
        {
            RpcId(HostPeer, MethodName.OfferItem, offer.ToBytes());
        }
    }

    /// <summary>Il giocatore di questo PC chiede di spostare una pila nella griglia del suo inventario (SNZ-198); decide l'ospite.</summary>
    public void RequestArrange(ItemArrange arrange)
    {
        ArgumentNullException.ThrowIfNull(arrange);
        if (_decides)
        {
            Items?.DecideArrange(HostPeer, arrange);
        }
        else if (IsClient && _hostInWorld)
        {
            RpcId(HostPeer, MethodName.ArrangeItem, arrange.ToBytes());
        }
    }

    /// <summary>Il giocatore di questo PC chiede di sbloccare un nodo dell'albero di una classe (SNZ-345); decide l'ospite.</summary>
    public void RequestClassNode(ClassNodeRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (_decides)
        {
            Classes?.Decide(HostPeer, request);
        }
        else if (IsClient && _hostInWorld)
        {
            RpcId(HostPeer, MethodName.AskClassNode, request.ToBytes());
        }
    }

    /// <summary>All'altare il giocatore di questo PC sceglie la classe della prossima run (SNZ-350); decide l'ospite.</summary>
    public void RequestRunClass(RunClassRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (_decides)
        {
            Classes?.DecideRunClass(HostPeer, request);
        }
        else if (IsClient && _hostInWorld)
        {
            RpcId(HostPeer, MethodName.AskRunClass, request.ToBytes());
        }
    }

    /// <summary>Il giocatore di questo PC guarda la bacheca, prende un annuncio o consegna una quest (SNZ-367); decide l'ospite.</summary>
    public void RequestQuest(QuestRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (_decides)
        {
            Quests?.Decide(HostPeer, request);
        }
        else if (IsClient && _hostInWorld)
        {
            RpcId(HostPeer, MethodName.AskQuest, request.ToBytes());
        }
    }

    /// <summary>Il giocatore di questo PC chiede di lavorare una ricetta (SNZ-27); decide l'ospite.</summary>
    public void RequestCraft(CraftRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (_decides)
        {
            Items?.DecideCraft(HostPeer, request);
        }
        else if (IsClient && _hostInWorld)
        {
            RpcId(HostPeer, MethodName.CraftRecipe, request.ToBytes());
        }
    }

    /// <summary>Il giocatore di questo PC comincia il lavoro a mano (SNZ-275); decide l'ospite.</summary>
    public void RequestHandworkStart(HandworkStart request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (_decides)
        {
            Items?.DecideHandworkStart(HostPeer, request);
        }
        else if (IsClient && _hostInWorld)
        {
            RpcId(HostPeer, MethodName.StartHandwork, request.ToBytes());
        }
    }

    /// <summary>Il giocatore di questo PC finisce la prima fase del lavoro a mano, la colata (SNZ-275); decide l'ospite.</summary>
    public void RequestHandworkPour(HandworkPour pour)
    {
        ArgumentNullException.ThrowIfNull(pour);
        if (_decides)
        {
            Items?.DecideHandworkPour(HostPeer, pour);
        }
        else if (IsClient && _hostInWorld)
        {
            RpcId(HostPeer, MethodName.PourHandwork, pour.ToBytes());
        }
    }

    /// <summary>Il giocatore di questo PC finisce le fasi del lavoro a mano dopo la colata (SNZ-275); decide l'ospite.</summary>
    public void RequestHandworkFinish(HandworkFinish finish)
    {
        ArgumentNullException.ThrowIfNull(finish);
        if (_decides)
        {
            Items?.DecideHandworkFinish(HostPeer, finish);
        }
        else if (IsClient && _hostInWorld)
        {
            RpcId(HostPeer, MethodName.FinishHandwork, finish.ToBytes());
        }
    }

    /// <summary>Il giocatore di questo PC smette il lavoro a mano (SNZ-275); decide l'ospite.</summary>
    public void RequestHandworkAbort(HandworkAbort abort)
    {
        ArgumentNullException.ThrowIfNull(abort);
        if (_decides)
        {
            Items?.DecideHandworkAbort(HostPeer, abort);
        }
        else if (IsClient && _hostInWorld)
        {
            RpcId(HostPeer, MethodName.AbortHandwork, abort.ToBytes());
        }
    }

    /// <summary>Un gesto del lavoro a mano del giocatore di questo PC, per gli altri nello stesso luogo (SNZ-275): due numeri, senza risposta.</summary>
    public void RequestHandworkGesture(int gesture, int hit)
    {
        if (_decides)
        {
            Items?.DecideGesture(HostPeer, gesture, hit);
        }
        else if (IsClient && _hostInWorld)
        {
            RpcId(HostPeer, MethodName.ShowHandworkGesture, gesture, hit);
        }
    }

    /// <summary>
    /// Lo stadio del calderone del giocatore di questo PC, per gli altri nello stesso luogo (SNZ-283): un numero, senza risposta, ma con
    /// conferma: il colore del liquido resta fino allo stadio dopo.
    /// </summary>
    public void RequestHandworkStage(int stage)
    {
        if (_decides)
        {
            Items?.DecideStage(HostPeer, stage);
        }
        else if (IsClient && _hostInWorld)
        {
            RpcId(HostPeer, MethodName.ShowHandworkStage, stage);
        }
    }

    /// <summary>Sull'ospite: la risposta a una richiesta del lavoro a mano del client <paramref name="peer"/> (SNZ-275).</summary>
    public void SendHandworkAnswer(int peer, HandworkAnswer answer)
    {
        ArgumentNullException.ThrowIfNull(answer);
        Send(peer, MethodName.AnswerHandwork, answer.ToBytes());
    }

    /// <summary>Sull'ospite: chi lavora a mano a una struttura, al client <paramref name="peer"/> (SNZ-275).</summary>
    public void SendHandworkBusy(int peer, HandworkBusy busy)
    {
        ArgumentNullException.ThrowIfNull(busy);
        Send(peer, MethodName.ShowHandworkBusy, busy.ToBytes());
    }

    /// <summary>
    /// Sull'ospite: lo stadio del calderone del peer <paramref name="worker"/> che lavora a mano, col colore del liquido, al client
    /// <paramref name="peer"/> nello stesso luogo (SNZ-283).
    /// </summary>
    public void SendHandworkStage(int peer, int worker, int stage, string color)
    {
        if (IsHost && IsInWorld(peer))
        {
            RpcId(peer, MethodName.SeeHandworkStage, worker, stage, color);
        }
    }

    /// <summary>Sull'ospite: il gesto del peer <paramref name="worker"/> che lavora a mano, al client <paramref name="peer"/> nello stesso luogo (SNZ-275).</summary>
    public void SendHandworkGesture(int peer, int worker, int gesture, int hit)
    {
        if (IsHost && IsInWorld(peer))
        {
            RpcId(peer, MethodName.SeeHandworkGesture, worker, gesture, hit);
        }
    }

    /// <summary>Le strutture che hanno un deposito (SNZ-216): l'ospite li dice tutti a chi entra. Lo mette <c>Main</c> coi dati.</summary>
    public IReadOnlyList<StructureId> StoreStructures { get; set; } = [];

    /// <summary>Il giocatore di questo PC chiede di prendere dal deposito di una struttura (SNZ-216); decide l'ospite.</summary>
    public void RequestStoreTake(StoreTake take)
    {
        ArgumentNullException.ThrowIfNull(take);
        if (_decides)
        {
            Items?.DecideStoreTake(HostPeer, take);
        }
        else if (IsClient && _hostInWorld)
        {
            RpcId(HostPeer, MethodName.TakeFromStore, take.ToBytes());
        }
    }

    /// <summary>Sull'ospite: un deposito com'è adesso, al client <paramref name="peer"/> (SNZ-216).</summary>
    public void SendStore(int peer, StoreContents contents)
    {
        ArgumentNullException.ThrowIfNull(contents);
        Send(peer, MethodName.ShowStore, contents.ToBytes());
    }

    /// <summary>Il giocatore di questo PC apre una cassa, ne prende o vi mette (SNZ-241); decide l'ospite.</summary>
    public void RequestChest(ChestRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (_decides)
        {
            Items?.DecideChest(HostPeer, request);
        }
        else if (IsClient && _hostInWorld)
        {
            RpcId(HostPeer, MethodName.UseChest, request.ToBytes());
        }
    }

    /// <summary>Sull'ospite: una cassa com'è adesso, al client <paramref name="peer"/> (SNZ-241).</summary>
    public void SendChest(int peer, ChestContents contents)
    {
        ArgumentNullException.ThrowIfNull(contents);
        Send(peer, MethodName.ShowChest, contents.ToBytes());
    }

    /// <summary>Sull'ospite: al client <paramref name="peer"/>, arrivato nel luogo della grande cassa, che cosa vi è andato da solo (SNZ-254).</summary>
    public void SendDeposit(int peer, DepositNotice notice)
    {
        ArgumentNullException.ThrowIfNull(notice);
        Send(peer, MethodName.ShowDeposit, notice.ToBytes());
    }

    /// <summary>Il giocatore di questo PC chiede di costruire su un lotto del campo base (SNZ-26); decide l'ospite.</summary>
    public void RequestBuild(BuildRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (_decides)
        {
            Items?.DecideBuild(HostPeer, request);
        }
        else if (IsClient && _hostInWorld)
        {
            RpcId(HostPeer, MethodName.BuildStructure, request.ToBytes());
        }
    }

    /// <summary>Sull'ospite: le strutture del campo base, al client <paramref name="peer"/> (SNZ-26).</summary>
    public void SendBaseCamp(int peer, BaseCampUpdate update)
    {
        ArgumentNullException.ThrowIfNull(update);
        Send(peer, MethodName.ShowBaseCamp, update.ToBytes());
    }

    /// <summary>Sull'ospite: la mappa del gruppo nei dungeon, al client <paramref name="peer"/> (SNZ-243).</summary>
    public void SendDungeonMap(int peer, DungeonMapUpdate update)
    {
        ArgumentNullException.ThrowIfNull(update);
        Send(peer, MethodName.ShowDungeonMap, update.ToBytes());
    }

    /// <summary>Il giocatore di questo PC chiede di prendere da un corpo (SNZ-43); decide l'ospite.</summary>
    public void RequestCorpseTake(CorpseTake take)
    {
        ArgumentNullException.ThrowIfNull(take);
        if (_decides)
        {
            Items?.DecideCorpseTake(HostPeer, take);
        }
        else if (IsClient && _hostInWorld)
        {
            RpcId(HostPeer, MethodName.LootCorpse, take.ToBytes());
        }
    }

    /// <summary>Sull'ospite: un cambio dell'inventario del client <paramref name="peer"/>, o la risposta alla sua richiesta.</summary>
    public void SendUpdate(int peer, InventoryUpdate update)
    {
        ArgumentNullException.ThrowIfNull(update);
        if (IsHost && IsInWorld(peer))
        {
            RpcId(peer, MethodName.UpdateInventory, update.ToBytes());
        }
    }

    /// <summary>
    /// Sull'ospite: chi c'è adesso col suo personaggio, per tutti; si richiama quando entra o esce qualcuno, o cambia chi ha un'arma o che
    /// cosa indossa (SNZ-209).
    /// </summary>
    public void AnnouncePresent()
    {
        if (!IsHost || Session?.Characters is not { } characters)
        {
            return;
        }

        var present = new List<PresentCharacter>();
        if (Items is { HasCharacter: true } && characters.CharacterOf(Session.MemberId) is { } own)
        {
            present.Add(new PresentCharacter(HostPeer, own.CharacterId, own.Name, Combat?.IsArmed(HostPeer) ?? false, own.CharacterClass.Value, own.Appearance, Combat?.WornOf(HostPeer)));
        }

        foreach (var seat in Session.JoinedPlayers)
        {
            if (IsInWorld(seat.PeerId) && characters.CharacterOf(seat.MemberId) is { } character)
            {
                present.Add(new PresentCharacter(seat.PeerId, character.CharacterId, character.Name, Combat?.IsArmed(seat.PeerId) ?? false, character.CharacterClass.Value, character.Appearance, Combat?.WornOf(seat.PeerId)));
            }
        }

        Present = present;
        var message = new PresentCharacters(present).ToBytes();
        foreach (var peer in Session.PeersInWorld)
        {
            RpcId(peer, MethodName.ShowPresent, message);
        }
    }

    // ---------------------------------------------------------------- combattimento (SNZ-92)

    /// <summary>
    /// Sul client: il personaggio usa un'abilità, e decide l'ospite. Prima parte la posizione di adesso, quella da cui il
    /// giocatore ha mirato: se no l'ospite partirebbe da quella di un trentesimo di secondo fa.
    /// </summary>
    public void RequestAbility(AbilityRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (IsClient && _hostInWorld)
        {
            SendOwnState();
            RpcId(HostPeer, MethodName.UseAbility, request.ToBytes());
        }
    }

    /// <summary>
    /// Sul client: il personaggio beve una <paramref name="potion"/> (SNZ-220, protocollo 29: quella del posto del rombo), e decide
    /// l'ospite; la risposta è un cambio dell'inventario.
    /// </summary>
    public void RequestPotion(ItemId potion)
    {
        if (IsClient && _hostInWorld)
        {
            RpcId(HostPeer, MethodName.DrinkPotion, potion.Value);
        }
    }

    /// <summary>Sul client: il personaggio comincia a rianimare un compagno KO, o si stacca (SNZ-203); conta e decide l'ospite.</summary>
    public void RequestRescue(RescueRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (IsClient && _hostInWorld)
        {
            SendOwnState();
            RpcId(HostPeer, MethodName.HoldRescue, request.ToBytes());
        }
    }

    /// <summary>Sull'ospite: il client <paramref name="peer"/> ha colpito, e finché il colpo dura non può correre (SNZ-111).</summary>
    public void Strike(int peer) => _moves.GetValueOrDefault(peer)?.Strike();

    /// <summary>
    /// Sull'ospite: il client <paramref name="peer"/> ha cominciato il balzo <paramref name="leap"/> (SNZ-300), che lo porta più lontano di quanto si
    /// corre, fino a <paramref name="landing"/>, l'arrivo che ha deciso l'ospite (coi compagni, i nemici e i muri che vede lui). Finché dura il volo, e
    /// per un po' dopo, la sua posizione si accetta solo se sta sul volo verso quell'arrivo (<see cref="GuardianLeap.OnTheWay"/>, col margine della
    /// rete <paramref name="slack"/>); arrivato lì, la finestra si chiude. Il resto lo giudica il controllo di sempre, che lo riporta indietro. Nessun
    /// messaggio nuovo.
    /// </summary>
    public void ExpectLeap(int peer, AbilityDef leap, Vector3 landing, double slack)
    {
        ArgumentNullException.ThrowIfNull(leap);
        if (IsHost && _moves.TryGetValue(peer, out var authority))
        {
            var start = authority.LastGood;
            _leaps[peer] = new PendingLeap(new System.Numerics.Vector3(start.X, start.Y, start.Z), new System.Numerics.Vector3(landing.X, landing.Y, landing.Z),
                ReplicatedBody.Now + (long)(leap.DurationSeconds * 1000) + LeapGraceMsec, leap.Targeting.ArcHeight, slack);
        }
    }

    /// <summary>
    /// Sull'ospite: il balzo del client <paramref name="peer"/> è atterrato in <paramref name="at"/>, come l'ha deciso l'ospite (SNZ-300). Finché
    /// aspetta il suo arrivo, l'ospite lo mette lì: gli altri lo vedono arrivare, e le regole (la protezione, la distanza dal compagno) contano da lì.
    /// Lo stato che arriva dopo dal client, se è un arrivo possibile, vale come sempre.
    /// </summary>
    public void Land(int peer, Vector3 at)
    {
        if (IsHost && _leaps.ContainsKey(peer) && _moves.TryGetValue(peer, out var authority) && _avatars.TryGetValue(peer, out var avatar))
        {
            authority.Arrive(authority.LastGood with { X = at.X, Y = at.Y, Z = at.Z }, ReplicatedBody.Now);
            Put(peer, avatar, authority.LastGood);
        }
    }

    // Un balzo di un client che l'ospite aspetta (SNZ-300): da dove, fin quando (sull'orologio dell'ospite), coi numeri del balzo e il margine.
    private readonly record struct PendingLeap(System.Numerics.Vector3 From, System.Numerics.Vector3 Landing, long Until, double ArcHeight, double Slack);

    /// <summary>Sull'ospite: il no a una richiesta del client <paramref name="peer"/>.</summary>
    public void SendRefusal(int peer, AbilityRefusal refusal)
    {
        ArgumentNullException.ThrowIfNull(refusal);
        Send(peer, MethodName.RefuseAbility, refusal.ToBytes());
    }

    /// <summary>Sull'ospite: la vita di qualcuno, al client <paramref name="peer"/>.</summary>
    public void SendHealth(int peer, HealthUpdate update)
    {
        ArgumentNullException.ThrowIfNull(update);
        Send(peer, MethodName.ShowHealth, update.ToBytes());
    }

    /// <summary>Sull'ospite: gli stati di qualcuno (SNZ-298), al client <paramref name="peer"/>.</summary>
    public void SendStatus(int peer, StatusUpdate update)
    {
        ArgumentNullException.ThrowIfNull(update);
        Send(peer, MethodName.ShowStatus, update.ToBytes());
    }

    /// <summary>Sull'ospite: il gesto di un altro giocatore, al client <paramref name="peer"/>.</summary>
    public void SendUsed(int peer, AbilityUsed used)
    {
        ArgumentNullException.ThrowIfNull(used);
        Send(peer, MethodName.ShowAbility, used.ToBytes());
    }

    /// <summary>Sull'ospite: la crescita del suo personaggio, al client <paramref name="peer"/>.</summary>
    public void SendProgress(int peer, ProgressUpdate update)
    {
        ArgumentNullException.ThrowIfNull(update);
        Send(peer, MethodName.ShowProgress, update.ToBytes());
    }

    /// <summary>Sull'ospite: la risposta alla richiesta di sblocco di un nodo, al client <paramref name="peer"/> (SNZ-345).</summary>
    public void SendClassNodeAnswer(int peer, ClassNodeAnswer answer)
    {
        ArgumentNullException.ThrowIfNull(answer);
        Send(peer, MethodName.ShowClassNodeAnswer, answer.ToBytes());
    }

    /// <summary>Sull'ospite: la risposta alla classe della run scelta all'altare, al client <paramref name="peer"/> (SNZ-350).</summary>
    public void SendRunClassAnswer(int peer, RunClassAnswer answer)
    {
        ArgumentNullException.ThrowIfNull(answer);
        Send(peer, MethodName.ShowRunClassAnswer, answer.ToBytes());
    }

    /// <summary>Sull'ospite: la chiamata all'altare, a tutti i client (SNZ-409).</summary>
    public void SendAltarCall(AltarCallUpdate update)
    {
        ArgumentNullException.ThrowIfNull(update);
        if (!IsHost)
        {
            return;
        }

        var message = update.ToBytes();
        foreach (var peer in Session!.PeersInWorld)
        {
            Send(peer, MethodName.ShowAltarCall, message);
        }
    }

    /// <summary>Sull'ospite: la run del suo personaggio è finita, coi punti della classe, al client <paramref name="peer"/> (SNZ-347).</summary>
    public void SendClassRunNotice(int peer, ClassRunNotice notice)
    {
        ArgumentNullException.ThrowIfNull(notice);
        Send(peer, MethodName.ShowClassRunNotice, notice.ToBytes());
    }

    /// <summary>Sull'ospite: la risposta a una presa o a una consegna, al client <paramref name="peer"/> (SNZ-367).</summary>
    public void SendQuestAnswer(int peer, QuestAnswer answer)
    {
        ArgumentNullException.ThrowIfNull(answer);
        Send(peer, MethodName.ShowQuestAnswer, answer.ToBytes());
    }

    /// <summary>Sull'ospite: il diario delle quest del personaggio del client <paramref name="peer"/>, solo a lui (SNZ-367).</summary>
    public void SendQuestJournal(int peer, QuestJournalUpdate update)
    {
        ArgumentNullException.ThrowIfNull(update);
        Send(peer, MethodName.ShowQuestJournal, update.ToBytes());
    }

    /// <summary>Sull'ospite: l'ora della partita, al client <paramref name="peer"/> (SNZ-23).</summary>
    public void SendTime(int peer, TimeUpdate update)
    {
        ArgumentNullException.ThrowIfNull(update);
        Send(peer, MethodName.ShowTime, update.ToBytes());
    }

    /// <summary>Sul client: una faccia per il personaggio di questo PC, e decide l'ospite (SNZ-147).</summary>
    public void RequestFace(FaceRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (IsClient && _hostInWorld)
        {
            RpcId(HostPeer, MethodName.AskFace, request.ToBytes());
        }
    }

    /// <summary>Sull'ospite: la faccia di qualcuno, al client <paramref name="peer"/> (SNZ-147).</summary>
    public void SendFace(int peer, FaceShown shown)
    {
        ArgumentNullException.ThrowIfNull(shown);
        Send(peer, MethodName.ShowFace, shown.ToBytes());
    }

    /// <summary>
    /// Sull'ospite (SNZ-213): un client chiede un comando della console di prova. Lo mette chi esegue i comandi, che controlla se il
    /// client li può chiedere; senza, nessun comando passa. Una richiesta illeggibile arriva come <c>null</c>.
    /// </summary>
    public Action<int, DebugCommandRequest?>? DebugCommandAsked { get; set; }

    /// <summary>Sul client (SNZ-213): l'esito di un comando della console di prova chiesto all'ospite.</summary>
    public event Action<DebugCommandOutcome>? DebugCommandAnswered;

    /// <summary>Sul client: un comando della console di prova, che esegue l'ospite (SNZ-213). Falso se non c'è a chi chiederlo.</summary>
    public bool RequestDebugCommand(DebugCommandRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!IsClient || !_hostInWorld)
        {
            return false;
        }

        RpcId(HostPeer, MethodName.AskDebugCommand, request.ToBytes());
        return true;
    }

    /// <summary>
    /// Sull'ospite (SNZ-400): un client chiede di usare un passaggio del dungeon, il portale della città, una discesa o un'uscita. Lo mette chi
    /// tiene i passaggi, che guarda se il personaggio di chi chiede è lì e poi lo usa per tutti; senza, nessuna richiesta passa.
    /// </summary>
    public Action<int, Passage>? PassageAsked { get; set; }

    /// <summary>
    /// Sul client (SNZ-400): il personaggio usa un passaggio del dungeon, e decide l'ospite, che porta tutti. Prima parte la posizione di adesso,
    /// quella da cui il giocatore l'ha usato: l'ospite guarda la portata da lì. Falso se non c'è a chi chiederlo.
    /// </summary>
    public bool RequestPassage(Passage passage)
    {
        if (!IsClient || !_hostInWorld)
        {
            return false;
        }

        SendOwnState();
        RpcId(HostPeer, MethodName.AskPassage, (int)passage);
        return true;
    }

    /// <summary>
    /// Sull'ospite (SNZ-404): un client chiede di estrarsi dalla stanza di riposo del piano col nome dato. Lo mette chi tiene la stanza di riposo,
    /// che guarda se il personaggio di chi chiede può e poi porta in città solo lui; senza, nessuna richiesta passa.
    /// </summary>
    public Action<int, string>? ExtractionAsked { get; set; }

    /// <summary>
    /// Sul client (SNZ-404): il personaggio si estrae dal piano <paramref name="place"/>, e decide l'ospite. Prima parte la posizione di adesso: l'ospite
    /// guarda la portata e la stanza di riposo da lì. Falso se non c'è a chi chiederlo o il nome non viaggia (<see cref="ExtractionAsk"/>).
    /// </summary>
    public bool RequestExtraction(string place)
    {
        if (!IsClient || !_hostInWorld || ExtractionAsk.Read(place) is null)
        {
            return false;
        }

        SendOwnState();
        RpcId(HostPeer, MethodName.AskExtraction, place);
        return true;
    }

    /// <summary>Sull'ospite: l'esito di un comando della console di prova, al client <paramref name="peer"/> che l'ha chiesto (SNZ-213).</summary>
    public void SendDebugOutcome(int peer, DebugCommandOutcome outcome)
    {
        ArgumentNullException.ThrowIfNull(outcome);
        Send(peer, MethodName.TellDebugOutcome, outcome.ToBytes());
    }

    private void Send(int peer, StringName method, byte[] message)
    {
        if (IsHost && IsInWorld(peer))
        {
            RpcId(peer, method, message);
        }
    }

    // ---------------------------------------------------------------- personaggi

    private void OnPeerConnected(long id)
    {
        if (IsHost)
        {
            AddAvatar((int)id);
        }
    }

    private void OnPeerDisconnected(long id)
    {
        if (!IsHost)
        {
            return;
        }

        _moves.Remove((int)id);
        _summons.Remove((int)id);
        _leaps.Remove((int)id);
        Faces?.Forget((int)id);
        Items?.ForgetArrival((int)id);
        Items?.ForgetHandwork((int)id);
        if (_avatars.Remove((int)id, out var avatar))
        {
            avatar.QueueFree();
            GD.Print($"{Tag} la pedina del peer {id} è tolta per tutti");
        }
    }

    private void AddAvatar(int peer)
    {
        if (_avatars.ContainsKey(peer))
        {
            return;
        }

        var start = StartOf(peer);
        Places?.Prepare(start);
        if (peer != HostPeer)
        {
            _moves[peer] = new MoveAuthority(new BodyState(0, start.X, start.Y, start.Z, 0f), LimitsOf(_movement));
            _lastPositions[peer] = start;
        }

        var root = (Node3D)_playerSpawner.Spawn(new Godot.Collections.Array { peer, start.X, start.Y, start.Z, 0f });
        BodyOf(root).PublishCurrent();
    }

    // Senza personaggi (la partita non si è letta) si comincia dal punto della scena. Col gruppo in un luogo di prova si arriva lì, al
    // proprio posto; senza, chi era rimasto in un luogo di prova comincia dal punto della scena (SNZ-130).
    private Vector3 StartOf(int peer)
    {
        if (peer != HostPeer && _gathering is not null)
        {
            return SeatAmong(OthersThan(peer));
        }

        var member = peer == HostPeer ? Session!.MemberId : Session!.JoinedPlayers.FirstOrDefault(seat => seat.PeerId == peer)?.MemberId;
        var saved = member is { } memberId && Session.Characters?.StartOf(memberId) is { } start ? Places?.PointOf(start) ?? new Vector3(start.X, start.Y, start.Z) : _spawnPoint;
        return peer != HostPeer && GatherArea?.Invoke(saved) == true ? _spawnPoint : saved;
    }

    /// <summary>
    /// Sull'ospite: dice al client, che ha la scena pronta, da dove comincia. Col gruppo in un luogo di prova (SNZ-130) il posto si sceglie
    /// adesso, fra quelli liberi in quel momento, e il client prima costruisce il luogo.
    /// </summary>
    private void SendStart(int peer)
    {
        if (IsHost && _moves.TryGetValue(peer, out var authority))
        {
            if (_gathering is { } place && _avatars.TryGetValue(peer, out var avatar))
            {
                // Il client non ha ancora mandato niente: il suo movimento comincia da qui.
                var seat = SeatAmong(OthersThan(peer));
                _moves[peer] = authority = new MoveAuthority(new BodyState(0, seat.X, seat.Y, seat.Z, 0f), LimitsOf(_movement));
                Put(peer, avatar, authority.LastGood);
                RpcId(peer, MethodName.GatherAt, place, authority.Epoch, seat.X, seat.Y, seat.Z);
            }
            else
            {
                var start = authority.LastGood;
                RpcId(peer, MethodName.PlaceOwnState, authority.Epoch, start.X, start.Y, start.Z);
            }

            Combat?.Welcome(peer);
            Clock?.Welcome(peer);
            Faces?.Welcome(peer);
            BaseCamp?.Welcome(peer);
            DungeonMap?.Welcome(peer);
            Items?.WelcomeStores(peer, StoreStructures);
            Items?.WelcomeChests(peer);
            Items?.WelcomeHandwork(peer);
        }
    }

    private Node SpawnAvatar(Godot.Collections.Array data)
    {
        var peer = data[0].AsInt32();
        var root = GameScenes.Instantiate<Node3D>(AvatarScene);
        root.Name = $"Player{peer}";
        root.Position = new Vector3(data[1].AsSingle(), data[2].AsSingle(), data[3].AsSingle());
        root.Rotation = new Vector3(0f, data[4].AsSingle(), 0f);
        ((PlayerAvatar)root).Animator.SetSpeeds(_movement);
        ((PlayerAvatar)root).CrouchDrop = _movement.StandHeight - _movement.CrouchHeight;
        var mode = !IsHost ? BodyMode.Remote : peer == HostPeer ? BodyMode.Source : BodyMode.Fed;
        var body = ReplicatedBody.Attach(root, other => other != peer && IsInWorld(other), mode);
        if (IsHost && peer == HostPeer)
        {
            // La pedina dell'ospite per gli altri: qui la copia del personaggio locale, che non si vede.
            body.FollowTarget = _localPlayer;
            root.Visible = false;
        }

        _avatars[peer] = root;
        Dress(peer);
        root.TreeExiting += () =>
        {
            if (_avatars.TryGetValue(peer, out var current) && current == root)
            {
                _avatars.Remove(peer);
            }
        };
        return root;
    }

    // La pedina e l'elenco dei presenti arrivano in qualunque ordine: si veste a tutti e due. Chi non ha ancora un personaggio resta nudo;
    // l'ospite senza personaggio non si vede.
    private void Dress(int peer)
    {
        var character = Present.FirstOrDefault(each => each.Peer == peer);
        if (IsClient && peer == HostPeer)
        {
            // L'ospite senza personaggio (il server dedicato, SNZ-291) ha la pedina, che dice ai client che è nella scena, ma non si vede.
            _avatars[peer].Visible = character is not null;
        }

        if (character is not null)
        {
            var body = _avatars[peer].GetNode<ModularRig>("Body");
            Wardrobe?.Dress(body, character.Appearance);
            Wardrobe?.WearInPlace(body, character.CharacterClass); // SNZ-352: la classe addosso solo dove vale, fuori dal dungeon niente armi
            Wardrobe?.Pieces.Show(body, character.Worn); // SNZ-209: ciò che indossa, come lo dice l'ospite
        }
    }

    private bool IsInWorld(int peer) => Session?.IsInWorld(peer) ?? false;

    private MovementParameters LoadMovement()
    {
        if (_localPlayer?.Parameters is { } parameters)
        {
            return parameters;
        }

        var loaded = ProvisionalParameters.LoadMovement();
        return loaded.IsSuccess ? loaded.Value : new MovementParameters(0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f, default, default, default, 0f, 0f, 0f);
    }

    /// <summary>Ciò che l'ospite ammette a un client, dai parametri del movimento.</summary>
    public static MoveLimits LimitsOf(MovementParameters movement)
    {
        ArgumentNullException.ThrowIfNull(movement);
        return new MoveLimits(
            movement.RunSpeed, movement.MoveSpeed, movement.RunMaxDegrees, movement.StrikeSeconds, movement.CrouchSpeed, movement.Slide, movement.Dash, movement.Jump, movement.GaitAcceleration,
            movement.MaxClimb, movement.Gravity, movement.MaxFallSpeed);
    }

    // ---------------------------------------------------------------- RPC

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.UnreliableOrdered)]
    private void SubmitOwnState(int epoch, long stamp, float x, float y, float z, float yaw, bool isLow, int impulse, bool isAirborne, int jumps, bool isDrawn, bool isGuarding, bool isReadingMap)
    {
        var peer = Multiplayer.GetRemoteSenderId();
        if (!IsHost || !_moves.TryGetValue(peer, out var authority) || !_avatars.TryGetValue(peer, out var avatar) || authority.IsStale(epoch, stamp))
        {
            return;
        }

        // Il terreno lo si guarda sulla scena dell'ospite, che ha costruito i luoghi di tutti.
        var last = authority.LastGood;
        var reported = new BodyState(stamp, x, y, z, yaw, isLow, IsDrawn: isDrawn);
        if (_summons.TryGetValue(peer, out var seat) && reported.IsFinite && new Vector3(x, y, z).DistanceTo(seat) <= MoveAuthority.DistanceSlack)
        {
            // È arrivato dove l'ospite ha portato il gruppo (SNZ-130).
            _summons.Remove(peer);
            authority.Arrive(reported, ReplicatedBody.Now);
            Put(peer, avatar, authority.LastGood);
            GD.Print($"{Tag} il peer {peer} è arrivato dove l'ospite l'ha portato");
            return;
        }

        if (_leaps.TryGetValue(peer, out var leap))
        {
            if (ReplicatedBody.Now > leap.Until)
            {
                _leaps.Remove(peer);
            }
            else if (reported.IsFinite && !IsDead(peer) && new System.Numerics.Vector3(x, y, z) is var at && GuardianLeap.OnTheWay(leap.From, leap.Landing, at, leap.ArcHeight, leap.Slack))
            {
                // In volo verso l'arrivo deciso qui, o appena atterrato lì (SNZ-300): l'ospite lo prende dov'è; arrivato, il movimento si controlla come sempre.
                authority.Arrive(reported with { IsGuarding = Combat?.Guard(peer, isGuarding, yaw) ?? false }, ReplicatedBody.Now);
                Put(peer, avatar, authority.LastGood);
                if (GuardianLeap.Arrived(leap.Landing, at, leap.Slack))
                {
                    _leaps.Remove(peer);
                }

                return;
            }
        }

        if (Places is { } places && !IsDead(peer) && IsTravel(places, last, reported))
        {
            places.Prepare(new Vector3(x, y, z));
            authority.Arrive(reported, ReplicatedBody.Now);
            Put(peer, avatar, authority.LastGood);
            GD.Print($"{Tag} il peer {peer} ha viaggiato: è in {places.NameAt(_lastPositions[peer])}");
            return;
        }

        var footing = _ground?.Read(new Vector3(last.X, last.Y, last.Z), last.IsLow, new Vector3(x, y, z), isLow);
        switch (authority.Submit(epoch, new BodyState(stamp, x, y, z, yaw, isLow, ToKind(impulse), isAirborne, (byte)jumps, isDrawn, isGuarding, isReadingMap), ReplicatedBody.Now, canMove: !IsDead(peer), footing))
        {
            case MoveVerdict.Accepted:
                // Lo scudo lo alza il comando del client, con le regole di qui (SNZ-190): gli altri lo vedono come l'ha deciso l'ospite.
                var now = authority.LastGood;
                now = now with { IsGuarding = Combat?.Guard(peer, now.IsGuarding, now.Yaw) ?? false };
                Put(peer, avatar, now);
                if (authority.Started is { DodgeSeconds: > 0f } started)
                {
                    Combat?.Dodge(peer, started.DodgeSeconds);
                }

                break;
            case MoveVerdict.Rejected:
                var good = authority.LastGood;
                Put(peer, avatar, good); // per aria, è tornato all'ultimo punto a terra
                LogRefusal(peer, $"{Tag} movimento non plausibile del peer {peer}: torna a ({good.X:0.00}, {good.Y:0.00}, {good.Z:0.00})");
                MoveRejected?.Invoke(peer);
                RpcId(peer, MethodName.CorrectOwnState, authority.Epoch, good.X, good.Y, good.Z);
                break;
        }
    }

    /// <summary>
    /// Sull'ospite: il personaggio del client <paramref name="peer"/> rinasce in <paramref name="at"/> (SNZ-42). L'arbitro del movimento lo mette
    /// lì con un'epoca nuova, così ciò che il client ha detto da dov'era morto non conta, e il client lo sa con una correzione, come quando
    /// l'ospite lo riporta indietro. Nessun messaggio nuovo. Falso se il peer non c'è.
    /// </summary>
    public bool Respawn(int peer, Vector3 at)
    {
        if (!IsHost || !_moves.TryGetValue(peer, out var authority) || !_avatars.TryGetValue(peer, out var avatar))
        {
            return false;
        }

        Places?.Prepare(at);
        authority.Respawn(new BodyState(0, at.X, at.Y, at.Z, avatar.GlobalRotation.Y), ReplicatedBody.Now);
        Put(peer, avatar, authority.LastGood);
        RpcId(peer, MethodName.CorrectOwnState, authority.Epoch, at.X, at.Y, at.Z);
        GD.Print($"{Tag} il peer {peer} rinasce in ({at.X:0.00}, {at.Y:0.00}, {at.Z:0.00})");
        return true;
    }

    // Un numero che non è di nessuno slancio resta tale anche stretto in un byte, e l'ospite lo respinge.
    private static ImpulseKind ToKind(int impulse) => impulse is >= 0 and <= byte.MaxValue ? (ImpulseKind)impulse : (ImpulseKind)byte.MaxValue;

    /// <summary>Se <paramref name="to"/>, detto da chi era in <paramref name="from"/>, è un viaggio: uscita usata e stato intero (un numero che non lo è non arriva mai: lo respinge il percorso di tutti i passi).</summary>
    public static bool IsTravel(IMatchPlaces places, BodyState from, BodyState to)
    {
        ArgumentNullException.ThrowIfNull(places);
        return to.IsFinite && places.IsTravel(new Vector3(from.X, from.Y, from.Z), new Vector3(to.X, to.Y, to.Z));
    }

    private void Put(int peer, Node3D avatar, BodyState at)
    {
        BodyOf(avatar).Feed(at);
        _lastPositions[peer] = new Vector3(at.X, at.Y, at.Z);
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void PlaceOwnState(int epoch, float x, float y, float z)
    {
        if (!IsClient || _localPlayer is null)
        {
            return;
        }

        _epoch = epoch;
        _placed = true;
        _localPlayer.PutBack(new Vector3(x, y, z));
    }

    /// <summary>
    /// Sul client (SNZ-130): l'ospite porta il gruppo nel luogo di prova <paramref name="place"/>, e questo personaggio nel suo posto. Il luogo
    /// lo costruisce <see cref="GatherHandler"/>, che poi ce lo mette; un posto che non è un numero non si prende.
    /// </summary>
    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void GatherAt(string place, int epoch, float x, float y, float z)
    {
        if (!IsClient || _localPlayer is null || !float.IsFinite(x) || !float.IsFinite(y) || !float.IsFinite(z))
        {
            return;
        }

        GD.Print($"{Tag} l'ospite porta il gruppo in {place}, a ({x:0.00}, {y:0.00}, {z:0.00})");

        // Una correzione arrivata intanto ha un'epoca più nuova, e vale quella.
        void Arrive() => PlaceOwnState(Math.Max(_epoch, epoch), x, y, z);
        if (GatherHandler is { } handler)
        {
            handler(place, Arrive);
        }
        else
        {
            Arrive();
        }
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void CorrectOwnState(int epoch, float x, float y, float z)
    {
        if (!IsClient || _localPlayer is null)
        {
            return;
        }

        PlaceOwnState(epoch, x, y, z);
        GD.Print($"{Tag} l'ospite ha riportato il personaggio a ({x:0.00}, {y:0.00}, {z:0.00})");
        OwnStateCorrected?.Invoke();
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ClaimPickup(int id)
    {
        var peer = Multiplayer.GetRemoteSenderId();
        if (IsHost && Session!.IsInWorld(peer))
        {
            ResolvePickup(id, peer);
        }
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void AnnouncePickup(int id, string kind, int peer)
    {
        if (IsClient)
        {
            // Non c'è più da subito: il nodo lo toglie lo spawner dell'ospite, un attimo dopo, e ciò che ne
            // resta a terra (un'entità nuova) può arrivare prima.
            if (_entities.Remove(id, out var taken))
            {
                taken.Visible = false;
            }

            ItemPickedUp?.Invoke(id, kind, peer);
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void OfferItem(byte[] data)
    {
        var peer = Multiplayer.GetRemoteSenderId();
        if (IsHost && Session!.IsInWorld(peer))
        {
            Items?.DecideOffer(peer, ItemOffer.FromBytes(data));
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ArrangeItem(byte[] data)
    {
        var peer = Multiplayer.GetRemoteSenderId();
        if (IsHost && Session!.IsInWorld(peer))
        {
            Items?.DecideArrange(peer, ItemArrange.FromBytes(data));
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void AskClassNode(byte[] data)
    {
        var peer = Multiplayer.GetRemoteSenderId();
        if (IsHost && Session!.IsInWorld(peer))
        {
            Classes?.Decide(peer, ClassNodeRequest.FromBytes(data));
        }
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ShowClassNodeAnswer(byte[] data)
    {
        if (IsClient)
        {
            Classes?.Receive(ClassNodeAnswer.FromBytes(data));
        }
    }

    // SNZ-350: la classe della run scelta all'altare da un client, e la risposta dell'ospite.
    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void AskRunClass(byte[] data)
    {
        var peer = Multiplayer.GetRemoteSenderId();
        if (IsHost && Session!.IsInWorld(peer))
        {
            Classes?.DecideRunClass(peer, RunClassRequest.FromBytes(data));
        }
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ShowRunClassAnswer(byte[] data)
    {
        if (IsClient)
        {
            Classes?.Receive(RunClassAnswer.FromBytes(data));
        }
    }

    // SNZ-409: la chiamata all'altare, dall'ospite.
    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ShowAltarCall(byte[] data)
    {
        if (IsClient)
        {
            Classes?.Receive(AltarCallUpdate.FromBytes(data));
        }
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ShowClassRunNotice(byte[] data)
    {
        if (IsClient)
        {
            Classes?.Receive(ClassRunNotice.FromBytes(data));
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void AskQuest(byte[] data)
    {
        var peer = Multiplayer.GetRemoteSenderId();
        if (IsHost && Session!.IsInWorld(peer))
        {
            Quests?.Decide(peer, QuestRequest.FromBytes(data));
        }
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ShowQuestAnswer(byte[] data)
    {
        if (IsClient)
        {
            Quests?.Receive(QuestAnswer.FromBytes(data));
        }
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ShowQuestJournal(byte[] data)
    {
        if (IsClient)
        {
            Quests?.Receive(QuestJournalUpdate.FromBytes(data));
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void CraftRecipe(byte[] data)
    {
        var peer = Multiplayer.GetRemoteSenderId();
        if (IsHost && Session!.IsInWorld(peer))
        {
            Items?.DecideCraft(peer, CraftRequest.FromBytes(data));
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void StartHandwork(byte[] data)
    {
        var peer = Multiplayer.GetRemoteSenderId();
        if (IsHost && Session!.IsInWorld(peer))
        {
            Items?.DecideHandworkStart(peer, HandworkStart.FromBytes(data));
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void PourHandwork(byte[] data)
    {
        var peer = Multiplayer.GetRemoteSenderId();
        if (IsHost && Session!.IsInWorld(peer))
        {
            Items?.DecideHandworkPour(peer, HandworkPour.FromBytes(data));
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void FinishHandwork(byte[] data)
    {
        var peer = Multiplayer.GetRemoteSenderId();
        if (IsHost && Session!.IsInWorld(peer))
        {
            Items?.DecideHandworkFinish(peer, HandworkFinish.FromBytes(data));
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void AbortHandwork(byte[] data)
    {
        var peer = Multiplayer.GetRemoteSenderId();
        if (IsHost && Session!.IsInWorld(peer))
        {
            Items?.DecideHandworkAbort(peer, HandworkAbort.FromBytes(data));
        }
    }

    // I gesti sono leggeri: uno perso non cambia niente, quindi senza conferma.
    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.UnreliableOrdered)]
    private void ShowHandworkGesture(int gesture, int hit)
    {
        var peer = Multiplayer.GetRemoteSenderId();
        if (IsHost && Session!.IsInWorld(peer))
        {
            Items?.DecideGesture(peer, gesture, hit);
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ShowHandworkStage(int stage)
    {
        var peer = Multiplayer.GetRemoteSenderId();
        if (IsHost && Session!.IsInWorld(peer))
        {
            Items?.DecideStage(peer, stage);
        }
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void AnswerHandwork(byte[] data)
    {
        if (IsClient)
        {
            Items?.Receive(HandworkAnswer.FromBytes(data));
        }
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ShowHandworkBusy(byte[] data)
    {
        if (IsClient)
        {
            Items?.Receive(HandworkBusy.FromBytes(data));
        }
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.UnreliableOrdered)]
    private void SeeHandworkGesture(int worker, int gesture, int hit)
    {
        if (IsClient)
        {
            Items?.SeeGesture(worker, gesture, hit);
        }
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void SeeHandworkStage(int worker, int stage, string color)
    {
        if (IsClient)
        {
            Items?.SeeStage(worker, stage, color);
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void TakeFromStore(byte[] data)
    {
        var peer = Multiplayer.GetRemoteSenderId();
        if (IsHost && Session!.IsInWorld(peer))
        {
            Items?.DecideStoreTake(peer, StoreTake.FromBytes(data));
        }
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ShowStore(byte[] data)
    {
        if (IsClient)
        {
            Items?.Receive(StoreContents.FromBytes(data));
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void UseChest(byte[] data)
    {
        var peer = Multiplayer.GetRemoteSenderId();
        if (IsHost && Session!.IsInWorld(peer))
        {
            Items?.DecideChest(peer, ChestRequest.FromBytes(data));
        }
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ShowChest(byte[] data)
    {
        if (IsClient)
        {
            Items?.Receive(ChestContents.FromBytes(data));
        }
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ShowDeposit(byte[] data)
    {
        if (IsClient)
        {
            Items?.Receive(DepositNotice.FromBytes(data));
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void BuildStructure(byte[] data)
    {
        var peer = Multiplayer.GetRemoteSenderId();
        if (IsHost && Session!.IsInWorld(peer))
        {
            Items?.DecideBuild(peer, BuildRequest.FromBytes(data));
        }
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ShowBaseCamp(byte[] data)
    {
        if (IsClient)
        {
            BaseCamp?.Receive(BaseCampUpdate.FromBytes(data));
        }
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ShowDungeonMap(byte[] data)
    {
        if (IsClient)
        {
            DungeonMap?.Receive(DungeonMapUpdate.FromBytes(data));
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void LootCorpse(byte[] data)
    {
        var peer = Multiplayer.GetRemoteSenderId();
        if (IsHost && Session!.IsInWorld(peer))
        {
            Items?.DecideCorpseTake(peer, CorpseTake.FromBytes(data));
        }
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void UpdateInventory(byte[] data)
    {
        if (IsClient)
        {
            Items?.Receive(InventoryUpdate.FromBytes(data));
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void UseAbility(byte[] data)
    {
        var peer = Multiplayer.GetRemoteSenderId();
        if (IsHost && Session!.IsInWorld(peer))
        {
            Combat?.DecideAbility(peer, AbilityRequest.FromBytes(data));
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void HoldRescue(byte[] data)
    {
        var peer = Multiplayer.GetRemoteSenderId();
        if (IsHost && Session!.IsInWorld(peer))
        {
            Knockouts?.Decide(peer, RescueRequest.FromBytes(data));
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void DrinkPotion(string potion)
    {
        var peer = Multiplayer.GetRemoteSenderId();
        if (IsHost && Session!.IsInWorld(peer))
        {
            // Un nome che non è una pozione dei dati non si beve: lo dicono le regole, con la loro risposta.
            Combat?.DecidePotion(peer, new ItemId(potion ?? string.Empty));
        }
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void RefuseAbility(byte[] data)
    {
        if (IsClient)
        {
            Combat?.Receive(AbilityRefusal.FromBytes(data));
        }
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ShowHealth(byte[] data)
    {
        if (IsClient)
        {
            Combat?.Receive(HealthUpdate.FromBytes(data));
        }
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ShowStatus(byte[] data)
    {
        if (IsClient)
        {
            Combat?.Receive(StatusUpdate.FromBytes(data));
        }
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ShowAbility(byte[] data)
    {
        if (IsClient)
        {
            Combat?.Receive(AbilityUsed.FromBytes(data));
        }
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ShowProgress(byte[] data)
    {
        if (IsClient)
        {
            Combat?.Receive(ProgressUpdate.FromBytes(data));
        }
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ShowTime(byte[] data)
    {
        if (IsClient)
        {
            Clock?.Receive(TimeUpdate.FromBytes(data));
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void AskFace(byte[] data)
    {
        var peer = Multiplayer.GetRemoteSenderId();
        if (IsHost && Session!.IsInWorld(peer))
        {
            Faces?.Decide(peer, FaceRequest.FromBytes(data));
        }
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ShowFace(byte[] data)
    {
        if (IsClient)
        {
            Faces?.Receive(FaceShown.FromBytes(data));
        }
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ShowPresent(byte[] data)
    {
        if (IsClient && PresentCharacters.FromBytes(data) is { } present)
        {
            foreach (var gone in Present.Where(known => present.Characters.All(now => now.CharacterId != known.CharacterId)))
            {
                Combat?.Forget(gone.CharacterId);
            }

            Present = present.Characters;
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void AskDebugCommand(byte[] data)
    {
        var peer = Multiplayer.GetRemoteSenderId();
        if (IsHost && Session!.IsInWorld(peer))
        {
            DebugCommandAsked?.Invoke(peer, DebugCommandRequest.FromBytes(data));
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void AskPassage(int passage)
    {
        var peer = Multiplayer.GetRemoteSenderId();
        if (IsHost && Session!.IsInWorld(peer) && Passages.Read(passage) is { } asked)
        {
            PassageAsked?.Invoke(peer, asked);
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void AskExtraction(string place)
    {
        var peer = Multiplayer.GetRemoteSenderId();
        if (IsHost && Session!.IsInWorld(peer) && ExtractionAsk.Read(place) is { } floor)
        {
            ExtractionAsked?.Invoke(peer, floor);
        }
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void TellDebugOutcome(byte[] data)
    {
        if (IsClient && DebugCommandOutcome.FromBytes(data) is { } outcome)
        {
            DebugCommandAnswered?.Invoke(outcome);
        }
    }
}
