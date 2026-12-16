using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Common;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Save;
using Sanzen.Gameplay;
using Sanzen.Net;
using Sanzen.Net.Transport;
using Sanzen.World;
using CoreVector2 = System.Numerics.Vector2;

namespace Sanzen.Tests.Net;

/// <summary>
/// La prova a più processi di T-010 (livello 3), lanciata solo da strumenti/test-sync: ogni processo è una
/// copia del gioco (la scena principale vera, con la sua cartella dei salvataggi) che entra nella scena di
/// gioco, con un bot che preme le azioni di movimento come la persona. L'ospite (<c>--role=host</c>)
/// conduce, con le RPC di questa prova (solo qui, nel codice di prova):
/// <list type="number">
/// <item>chi entra tardi: c3 entra solo dopo che l'ospite ha fatto nascere le entità, ne ha tolta una e
/// ha fatto raccogliere un oggetto; riceve le entità che ci sono e non vede mai quelle già sparite;</item>
/// <item>tempi: ognuno dei 4 si muove da fermo, gli altri 3 dicono quando la sua pedina si è mossa a
/// schermo (orologio di sistema, la stessa macchina): ogni ritardo entro mezzo secondo;</item>
/// <item>un client salta di 25 m: l'ospite non lo accetta e lo riporta all'ultima posizione buona;</item>
/// <item>lo stesso client sale la scala della scena di prova, cammina sul soppalco e cade dal bordo senza ringhiera (SNZ-110):
/// nessuno stato rifiutato, e tutti gli altri lo vedono coi piedi sulla rampa e sul soppalco; poi dice di salire per aria, e
/// l'ospite lo riporta giù;</item>
/// <item>oggetti a terra contesi da più giocatori nello stesso momento: uno solo li prende, sparisce per
/// tutti, e tutti sanno chi;</item>
/// <item>per <c>--duration</c> secondi i 4 bot camminano a caso mentre l'ospite fa nascere e toglie
/// entità che si muovono («nemici uccisi»), mette oggetti e li fa contendere; ogni 5 s confronta lo stato
/// di ogni client col suo: le stesse entità, e per ognuna l'ultimo stato ricevuto è uno di quelli che
/// l'ospite ha deciso, identico e recente;</item>
/// <item>un client esce: la sua pedina sparisce per tutti; poi l'ospite chiude.</item>
/// </list>
/// Tutto sul loopback, con le porte date dallo script. L'ospite chiude col codice dell'esito.
/// Con <c>--relay-address=…</c> (R-3, strumenti/test-relay-gioco) la stessa prova passa dal relay vero
/// (<see cref="RelayProbeSetup"/>): l'ospite prima vede «Relay non raggiungibile» e «chiave sbagliata»
/// col codice di formato 1, poi apre la partita sul relay e scrive il codice di formato 2 in
/// <c>--invite-file</c>; i client entrano con quel codice, via relay o diretti secondo <c>--lan</c>; un client
/// con <c>--expect-fail=&lt;codice&gt;</c> deve vedere l'ingresso fallire con quel motivo.
/// </summary>
public partial class SyncProbe : Node
{
    private const string Tag = "[test-sync]";
    private const string MainScene = "res://scenes/main.tscn";
    private const string CampaignName = "Prova T-010";

    // Come salta un client truccato (SNZ-118).
    private const string TooHigh = "più in alto della regola";
    private const string Hanging = "e resta sospeso";
    private const string Twice = "di nuovo a mezz'aria";

    private const int HostPeer = 1;
    private const double SeenThresholdMeters = 0.05;
    private const long MaxSeenMsec = 500;
    private const long CheckLagMsec = 400;
    private const long MaxSampleAgeMsec = 150;
    private const long MaxHostSilenceMsec = 1500;

    // Chi entra tardi (SNZ-71): prima del confronto si aspetta che riceva gli stati con regolarità, cioè
    // per ogni pedina ed entità il primo aggiornamento dopo la nascita e poi SteadyWindowMsec di stati senza
    // salti oltre MaxSampleAgeMsec; al più SteadyWaitSec. Con la macchina sotto carico chi entra si
    // ferma qualche centinaio di ms e ENet, che vede il tempo di andata e ritorno salire, per qualche secondo
    // manda all'ultimo arrivato solo una parte degli stati (il «packet throttle»): il secondo fisso di prima
    // non bastava.
    private const double SteadyWaitSec = 20;
    private const long SteadyWindowMsec = 500;
    private const double FullRate = 32;

    // Le attese di chi conduce finiscono in tempo per chiudere la prova e scriverne l'esito.
    private const long ConcludeReserveMsec = 30_000;
    private const long TrackEveryMsec = 100;

    // La storia dell'ospite (gli ultimi NetTiming.HistoryMsec) può avere un buco oltre MaxSampleAgeMsec: un
    // processo che si è fermato una volta. Di più, la fonte manda gli stati radi.
    private const int MaxSourceGaps = 1;

    // Un buco solo per storia si tollera se non torna: è un errore se buchi nuovi compaiono in
    // MaxGapChecks degli ultimi GapCheckWindow confronti. Né un numero assoluto né una quota su tutta la
    // corsa: in 30 minuti (centinaia di confronti) i blocchi innocui, circa uno su cento sotto carico,
    // arrivano da soli a 3, e una quota diluirebbe un guasto cominciato tardi. La corsa corta ha 7-8
    // confronti e sta tutta in una finestra; in quella lunga la finestra scorre.
    // SNZ-122: con la macchina sotto carico un client fermo per 160-430 ms (non l'ospite, che si riconosce dalle sue pause) ha dato buchi nuovi in 3 confronti
    // su 8 in una corsa su 20; una fonte guasta li ha in tutti (prova con -FonteGuastaMs).
    private const int MaxGapChecks = 4;
    private const int GapCheckWindow = 8;
    private const int CheckEverySec = 5;
    private const float BotRange = 6f;

    private static readonly StringName RunAction = "run";
    private static readonly StringName[] MoveActions = ["move_left", "move_right", "move_up", "move_down"];

    private readonly List<string> _results = [];
    private readonly Dictionary<int, int> _pickups = [];
    private readonly Dictionary<int, string> _names = [];
    private readonly Dictionary<int, long> _moveStarts = [];
    private readonly Dictionary<int, Dictionary<int, long>> _moveSeen = [];
    private readonly Dictionary<int, List<string>> _digests = [];
    private readonly Dictionary<int, List<int>> _rejections = [];
    private readonly List<(int Id, int Participants)> _contests = [];
    private readonly HashSet<int> _gone = [];
    private readonly Dictionary<int, HashSet<int>> _goneBefore = [];
    private readonly HashSet<int> _everSeen = [];
    private readonly Dictionary<int, Dictionary<string, (long Stamp, long FirstMsec, long SteadyMsec)>> _steadyStreams = [];
    private readonly Dictionary<string, (long Arrived, long FirstMsec)> _bodiesArrived = [];
    private readonly HashSet<string> _bodiesSteady = [];
    private readonly Dictionary<int, long> _lastThrottled = [];
    private long _nextTrackMsec;
    private readonly HashSet<(string Key, long Start)> _knownGaps = [];
    private readonly Queue<string?> _gapChecks = [];
    private bool _recurringGapsTold;
    private bool _trackStreams;
    private ProbeOptions _options = null!;
    private string _role = "?";
    private ulong _deadlineMsec;
    private int _failures;
    private bool _finished;
    private Main? _main;
    private Random _random = new(1);
    private bool _botWalking;
    private double _botTurnIn;
    private int _moveRejections;
    private bool _corrected;
    private string? _cheatReport;
    private readonly Dictionary<int, string> _heights = [];
    private bool _leaveRequested;
    private ProbeTransport? _transport;

    private MatchSync Match => _main!.World.GetChild(0).GetNode<MatchSync>("Match");

    private PlayerController LocalPlayer => _main!.World.GetChild(0).GetNode<PlayerController>("Player");

    public override async void _Ready()
    {
        try
        {
            _options = new ProbeOptions(OS.GetCmdlineUserArgs());

            // Senza finestra i fotogrammi non hanno un ritmo: su Windows, col timer a 15 ms, arrivano a coppie (14 ms e 1 ms), e il passo che
            // Godot dà loro è lisciato (8 ms l'uno). L'animatore, che ricava la velocità dalle posizioni sul passo, legge allora 16 e 1 m/s
            // a turno, scarta come salto di posizione il primo e vede un personaggio fermo: la corsa e la falcata degli altri cadevano
            // a caso (SNZ-122). Col passo vero, il tempo trascorso, le velocità tornano quelle giuste.
            Engine.PhysicsJitterFix = 0.0;
            _deadlineMsec = Time.GetTicksMsec() + (ulong)(_options.GetInt("timeout", 120) * 1000);
            _role = _options.Require("name");
            _random = new Random(_role.GetHashCode(StringComparison.Ordinal) & 0x7fff);
            var isHost = _options.Require("role") == "host";
            if (isHost)
            {
                CreateCampaign();
                RelayProbeSetup.WriteGroupKey(_options);
            }

            _main = GD.Load<PackedScene>(MainScene).Instantiate<Main>();
            _main.StartsInTestScene = true;
            _main.EntityKinds.Register(TestMover.Kind, TestMover.Create);
            _main.EntityKinds.Register(TestMover.PickupKind, TestMover.CreatePickup);
            AddChild(_main);
            await NextFrame();
            if (_main.Menu is null || _main.Simulation is null)
            {
                throw new InvalidOperationException("la scena principale non mostra il menu");
            }

            var session = _main.Session;
            session.Settings = NetworkSettings.Loopback(_options.RequireInt("port"), _options.GetInt("local-port", 0));
            session.Transport = _transport = new ProbeTransport(_options, Log);
            if (RelayProbeSetup.Enabled(_options))
            {
                RelayProbeSetup.Configure(_options, session);
            }
            if (isHost)
            {
                try
                {
                    await RunHost(_main);
                }
                catch (StreamWaitException expired)
                {
                    // Senza quel flusso i controlli dopo cadrebbero a cascata: una riga, e la prova finisce.
                    Check(false, expired.Message);
                    await Conclude(_main);
                }
            }
            else
            {
                await RunClient(_main);
            }
        }
        catch (Exception e)
        {
            Log($"ERRORE: {e.Message}");
            GD.PrintErr(e.ToString());
            Finish(2);
        }
    }

    // I fotogrammi di questo processo che hanno tardato (SNZ-122): una pausa del processo, o della macchina, ferma anche gli stati che
    // l'ospite riceve, e nella sua storia resta un buco che non viene dalla fonte.
    private const long StallMsec = 80;
    private readonly List<(long Start, long Length)> _stalls = [];
    private long _lastFrameMsec;

    private void NoteFrame()
    {
        var now = (long)Time.GetTicksMsec();
        if (_lastFrameMsec > 0 && now - _lastFrameMsec >= StallMsec)
        {
            _stalls.Add((_lastFrameMsec, now - _lastFrameMsec));
            _stalls.RemoveAll(stall => stall.Start < now - 60_000);
        }

        _lastFrameMsec = now;
    }

    /// <summary>Un buco della storia che una pausa di questo processo basta a spiegare: la pausa lo copre, e ci sta tutto meno al più due intervalli fra gli stati.</summary>
    private bool IsExplainedByStall((long Start, long Length) gap) =>
        _stalls.Any(stall => stall.Start < gap.Start + gap.Length && stall.Start + stall.Length > gap.Start && gap.Length <= stall.Length + (2 * (long)(NetTiming.StateIntervalSec * 1000)));

    // Per provare la prova (SNZ-122): una fonte guasta, che ogni secondo smette di mandare i suoi stati per --sparse-source ms.
    // La prova deve restare rossa, e dire «fonte a salti che torna».
    private long _nextSparse;

    private void MakeSourceSparse()
    {
        var gap = _options.GetInt("sparse-source", 0);
        var now = (long)Time.GetTicksMsec();
        if (gap <= 0 || now < _nextSparse || _role != "c2" || _main?.World is not { } world || world.GetChildCount() == 0 || world.GetChild(0).GetNodeOrNull<MatchSync>("Match") is not { } match)
        {
            return;
        }

        _nextSparse = now + 1000;
        var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
        var clock = (double)typeof(MatchSync).GetField("_ownClockMsec", flags)!.GetValue(match)!;
        typeof(MatchSync).GetField("_nextOwnState", flags)!.SetValue(match, (long)clock + gap);
    }

    public override void _Process(double delta)
    {
        NoteFrame();
        MakeSourceSparse();
        if (!_finished && Time.GetTicksMsec() > _deadlineMsec)
        {
            Log("tempo scaduto");
            Finish(2);
        }

        DriveBot(delta);
        if (!_finished && ReplicatedBody.Now >= _nextTrackMsec)
        {
            // Non a ogni fotogramma: GetPeer crea ogni volta un oggetto da finalizzare.
            _nextTrackMsec = ReplicatedBody.Now + TrackEveryMsec;
            TrackStreams();
            TrackThrottle();
        }
    }

    // ---------------------------------------------------------------- ospite

    private async Task RunHost(Main main)
    {
        var session = main.Session;
        var campaignId = new CampaignStore(SaveLocation.OpenStorage(), main.Simulation!.Content).List()[0].Campaign!.CampaignId;
        var viaRelay = RelayProbeSetup.Enabled(_options);
        if (viaRelay && _options.Get("relay-checks", "false") == "true")
        {
            await RelayHostChecks(session, campaignId);
        }

        Check(session.Host(campaignId) is null, $"partita ospitata su 127.0.0.1:{session.Settings.Port}");
        if (viaRelay)
        {
            await WaitUntil(() => session.RelayStatus != RelayHostStatus.Opening, 10);
            Check(session.RelayStatus == RelayHostStatus.Open && session.Invite is { Format: 2, Relay: { } relay }
                  && relay.Endpoint.Port == _options.RequireInt("relay-client-port"),
                $"partita aperta sul relay con la chiave delle impostazioni: {session.Invite} (stato {session.RelayStatus}, motivo {session.RelayFailure ?? "nessuno"})");
            WriteAtomically(_options.Require("invite-file"), session.Invite!.Encode());
        }
        main.StartTestPlay();
        await NextFrame();
        var match = Match;
        match.MoveRejected += _ => _moveRejections++;
        match.ItemPickedUp += (id, _, peer) => _pickups[id] = peer;
        match.PickupRejected += (id, peer, _) =>
        {
            if (!_rejections.TryGetValue(id, out var list))
            {
                _rejections[id] = list = [];
            }

            list.Add(peer);
        };
        session.PeerEnteredWorld += peer => _goneBefore[peer] = [.. _gone];
        WriteAtomically(_options.Require("ready-file"), "pronto");

        // Prima i primi due client; entità, un nemico tolto e un oggetto raccolto; poi entra il terzo.
        var expected = _options.GetInt("expect-joined", 3);
        var early = await WaitUntil(() => session.PeersInWorld.Count >= expected - 1 && _names.Count >= expected - 1, 90);
        Check(early, $"{_names.Count} client entrati prima delle entità");
        await WaitUntil(() => _names.Keys.All(peer => match.Avatars.ContainsKey(peer)), 5);
        var movers = new List<int> { match.SpawnEntity(TestMover.Kind, new Vector3(-4, 0, -4), 0, false), match.SpawnEntity(TestMover.Kind, new Vector3(4, 0, -4), 0, false) };
        var free = new List<int> { SpawnPickup(match), SpawnPickup(match), SpawnPickup(match) };

        // Per la misura della banda (R-1, SNZ-66): nemici di prova in più, in cerchio, che restano fino alla fine.
        var extra = _options.GetInt("extra-movers", 0);
        for (var i = 0; i < extra; i++)
        {
            var angle = i * Mathf.Tau / extra;
            match.SpawnEntity(TestMover.Kind, new Vector3(Mathf.Cos(angle) * 7, 0, Mathf.Sin(angle) * 7), 0, false);
        }

        if (extra > 0)
        {
            Log($"{extra} nemici di prova in più per la misura della banda");
        }
        await Delay(1.0);
        var killedEarly = movers[0];
        Check(match.RemoveEntity(killedEarly), $"prima che entri c3: nemico di prova {killedEarly} ucciso e tolto");
        _gone.Add(killedEarly);
        movers[0] = match.SpawnEntity(TestMover.Kind, new Vector3(-4, 0, 4), 0, false);
        var pickedEarly = free[0];
        free.RemoveAt(0);
        await Contest(match, pickedEarly, withHost: false);
        await Delay(0.5);

        // SNZ-112: l'ospite e c1 sono già accovacciati quando c3 entra.
        var already = _names.FirstOrDefault(n => n.Value == "c1").Key;
        ToggleCrouch();
        RpcId(already, MethodName.ToggleCrouch);
        await WaitUntil(() => LocalPlayer.IsLow && ((PlayerAvatar)match.Avatars[already]).IsLow, 3);
        WriteAtomically(_options.Require("late-file"), "entra");

        var joined = await WaitUntil(() => session.PeersInWorld.Count >= expected && _names.Count >= expected, 90);
        Check(joined && session.PlayerCount == expected + 1,
            $"{session.PlayerCount} giocatori nella scena di gioco ({string.Join(", ", _names.OrderBy(n => n.Key).Select(n => $"{n.Value}=peer {n.Key}"))})");
        if (!joined)
        {
            await Conclude(main);
            return;
        }

        await WaitUntil(() => _names.Keys.All(peer => match.Avatars.ContainsKey(peer)), 5);
        CheckPeerEndpoints(expected);
        var late = _names.FirstOrDefault(n => n.Value == "c3").Key;
        await WaitSteadyStreams(match, late);
        await CompareStates(match, $"c3 entrato tardi (non deve mai aver visto il nemico {killedEarly} né l'oggetto {pickedEarly})");
        Check(_goneBefore.GetValueOrDefault(late)?.SetEquals([killedEarly, pickedEarly]) == true && _lastEverSeen.TryGetValue(late, out var lateSeen)
              && match.Entities.Keys.All(lateSeen.Contains) && !lateSeen.Contains(killedEarly) && !lateSeen.Contains(pickedEarly),
            $"c3 entrato tardi: ha ricevuto le {match.Entities.Count} entità che c'erano, mai il nemico {killedEarly} tolto né l'oggetto {pickedEarly} raccolto prima");

        _heights.Clear();
        RpcId(late, MethodName.SeeWhoIsLow, already);
        await WaitUntil(() => _heights.ContainsKey(late), 5);
        Check(_heights.GetValueOrDefault(late) == "ok", $"c3 entrato tardi: l'ospite e c1 erano già accovacciati, e li vede bassi ({_heights.GetValueOrDefault(late, "nessuna risposta")})");
        ToggleCrouch();
        RpcId(already, MethodName.ToggleCrouch);
        await Delay(0.5);

        var honestBefore = _moveRejections;
        await MeasureLatencies(match);
        var honestDuringLatency = _moveRejections - honestBefore;
        await CheckImplausibleMove(match);
        await CheckTheStairs(match);
        await CheckTheRun(match);
        await CheckTheCrouch(match);
        await CheckTheSlide(match);
        await CheckTheDash(match);
        await CheckTheJump(match);
        await CheckTheWalls(match);
        var afterCheat = _moveRejections;
        await Contest(match, free[0], withHost: false);
        await Contest(match, free[1], withHost: true);
        free.Clear();
        await Delay(1.0);
        await CompareStates(match, "dopo i tempi, il salto e le raccolte");

        // La corsa: bot a caso, entità che nascono, muoiono e si raccolgono; il confronto ogni 5 s.
        var duration = _options.GetInt("duration", 30);
        Log($"corsa di {duration} s con 4 giocatori");
        SetWalking(true);
        RpcToClients(MethodName.Walk, true);
        var start = Time.GetTicksMsec();
        var slot = 0;
        var checks = 0;
        while ((Time.GetTicksMsec() - start) / 1000.0 < duration && !_finished)
        {
            await Delay(0.5);
            switch (slot++ % 4)
            {
                case 0:
                    movers.Add(match.SpawnEntity(TestMover.Kind, RandomSpot(), 0, false));
                    break;
                case 1:
                    if (movers.Count > 1)
                    {
                        Check(match.RemoveEntity(movers[0]), $"nemico di prova {movers[0]} ucciso e tolto");
                        _gone.Add(movers[0]);
                        movers.RemoveAt(0);
                    }

                    break;
                case 2:
                    free.Add(SpawnPickup(match));
                    break;
                case 3:
                    var item = free[0];
                    free.RemoveAt(0);
                    await Contest(match, item, withHost: slot % 8 == 0);
                    break;
            }

            await Delay(CheckEverySec - 1.5);
            await CompareStates(match, $"confronto {++checks}");
        }

        // Fine: fermi, l'ultimo confronto con 4 giocatori; poi c3 esce e la sua pedina sparisce per tutti.
        SetWalking(false);
        RpcToClients(MethodName.Walk, false);
        await Delay(1.5);
        await CompareStates(match, "finale con 4 giocatori, tutti fermi");
        var leaver = _names.FirstOrDefault(n => n.Value == "c3").Key;
        RpcId(leaver, MethodName.LeaveNow);
        var left = await WaitUntil(() => !session.PeersInWorld.Contains(leaver) && !match.Avatars.ContainsKey(leaver), 10);
        Check(left, $"c3 (peer {leaver}) è uscito: la sua pedina è tolta dall'ospite");
        _names.Remove(leaver);
        await Delay(1.5);
        await CompareStates(match, "dopo l'uscita di c3 (la sua pedina non c'è più per nessuno)");
        Check(honestBefore == 0 && honestDuringLatency == 0 && _moveRejections == afterCheat,
            $"nessuno stato onesto rifiutato dall'ospite (rifiuti fuori dal salto: {honestBefore + honestDuringLatency + _moveRejections - afterCheat})");
        Log($"confronti dello stato: {checks + 4}");
        await Conclude(main);
    }

    private async Task Conclude(Main main)
    {
        Log($"misura: {_transport!.Summary(_options.GetInt("expect-joined", 3))}");
        Log(_failures == 0 ? "RIUSCITA: tutti i controlli passati" : $"FALLITA: {_failures} controlli falliti");
        WriteAtomically(_options.Require("results-file"), string.Join('\n', _results) + "\n");
        main.Session.Leave();
        await Delay(1.0);
        Finish(_failures == 0 ? 0 : 1);
    }

    /// <summary>
    /// R-3: prima della partita vera, «Ospita» con il relay muto (nessuno sulla porta di controllo) e poi con
    /// una chiave sbagliata: ogni volta il motivo giusto e il codice di formato 1, poi la partita si chiude.
    /// </summary>
    private async Task RelayHostChecks(Session session, Guid campaignId)
    {
        var relay = session.Relay!;
        var keySource = session.GroupKeySource;

        session.Relay = RelayProbeSetup.Parameters(_options, _options.RequireInt("relay-dead-port"));
        var start = Time.GetTicksMsec();
        Check(session.Host(campaignId) is null && session.RelayStatus == RelayHostStatus.Opening && session.Invite?.Format == 1,
            "relay muto: «Ospita» apre la partita e intanto prova il relay, col codice di formato 1");
        await WaitUntil(() => session.RelayStatus != RelayHostStatus.Opening, 10);
        var waited = (Time.GetTicksMsec() - start) / 1000.0;
        Check(session.RelayFailure == RelayErrors.Unreachable && session.Invite?.Format == 1 && waited is >= 4.5 and < 7,
            $"relay muto: dopo {waited:F1} s «{session.RelayFailure}» e il codice resta di formato 1");
        session.Leave();

        session.Relay = relay;
        session.GroupKeySource = () => "ffeeddccbbaa99887766554433221100";
        Check(session.Host(campaignId) is null, "chiave sbagliata: «Ospita» apre la partita e prova il relay");
        await WaitUntil(() => session.RelayStatus != RelayHostStatus.Opening, 10);
        Check(session.RelayFailure == RelayErrors.KeyWrong && session.Invite?.Format == 1,
            $"chiave sbagliata: il relay rifiuta, «{session.RelayFailure}», e il codice resta di formato 1");
        session.Leave();

        session.GroupKeySource = () => null;
        Check(session.Host(campaignId) is null && session.RelayFailure == RelayErrors.KeyMissing && session.RelayStatus is null && session.Invite?.Format == 1,
            $"senza chiave: il relay non si prova, «{session.RelayFailure}», codice di formato 1");
        session.Leave();
        session.GroupKeySource = keySource;
        await Delay(0.2);
    }

    // I peer ENet dell'ospite: via relay, tutti dallo stesso IP (il relay) con porte diverse (R-1, SNZ-66).
    private void CheckPeerEndpoints(int expected)
    {
        var endpoints = _transport!.PeerEndpoints();
        var addresses = endpoints.Select(e => e[..e.LastIndexOf(':')]).Distinct().Count();
        Check(endpoints.Count == expected && endpoints.Distinct().Count() == expected && (!_transport.ViaRelay || addresses == 1),
            $"l'ospite ha {endpoints.Count} peer ENet {(_transport.ViaRelay ? "via relay" : "diretti")}: {string.Join(", ", endpoints)} ({addresses} IP, {endpoints.Distinct().Count()} porte distinte)");
        if (RelayProbeSetup.Enabled(_options))
        {
            var viaRelay = endpoints.Count(e => RelayProbeSetup.IsLinkPort(_options, int.Parse(e[(e.LastIndexOf(':') + 1)..], CultureInfo.InvariantCulture)));
            var wanted = _options.GetInt("expect-via-relay", expected);
            Check(viaRelay == wanted, $"{viaRelay} client entrati via relay (porte di legame {_options.Require("relay-link-ports")}), {endpoints.Count - viaRelay} diretti; attesi {wanted} via relay");
        }
    }

    private int SpawnPickup(MatchSync match) => match.SpawnEntity(TestMover.PickupKind, RandomSpot(), 0, true);

    private Vector3 RandomSpot() => new((float)((_random.NextDouble() * 10) - 5), 0, (float)((_random.NextDouble() * 10) - 5));

    private async Task MeasureLatencies(MatchSync match)
    {
        var movers = new[] { HostPeer }.Concat(_names.Keys.Order()).ToArray();
        var all = new List<long>();
        foreach (var mover in movers)
        {
            _moveStarts.Remove(mover);
            _moveSeen[mover] = [];
            RpcToClients(MethodName.MoveTest, mover);
            _ = OnMoveTest(mover);
            var observers = movers.Where(peer => peer != mover).ToArray();
            await WaitUntil(() => _moveStarts.ContainsKey(mover) && observers.All(_moveSeen[mover].ContainsKey), 5);
            var start = _moveStarts.GetValueOrDefault(mover, -1);
            var delays = observers.Select(o => _moveSeen[mover].TryGetValue(o, out var seen) && seen >= 0 && start >= 0 ? seen - start : -1).ToArray();
            all.AddRange(delays.Where(d => d >= 0));
            Check(delays.All(d => d >= 0 && d <= MaxSeenMsec),
                $"{NameOf(mover)} si muove: lo vedono muoversi {string.Join(", ", observers.Select((o, i) => $"{NameOf(o)} in {delays[i]} ms"))} (entro {MaxSeenMsec} ms)");
            await Delay(1.5);
        }

        if (all.Count > 0)
        {
            Log($"ritardo fra il movimento di uno e la sua pedina a schermo degli altri: medio {all.Average():0} ms, massimo {all.Max()} ms su {all.Count} misure");
        }
    }

    private async Task CheckImplausibleMove(MatchSync match)
    {
        var cheater = _names.FirstOrDefault(n => n.Value == "c2").Key;
        var before = _moveRejections;
        _cheatReport = null;
        var avatar = match.Avatars[cheater];
        var rest = avatar.Position;
        RpcId(cheater, MethodName.Cheat);
        await WaitUntil(() => _cheatReport is not null, 5);
        var maxSeen = 0f;
        foreach (var _ in Enumerable.Range(0, 10))
        {
            maxSeen = Math.Max(maxSeen, avatar.Position.DistanceTo(rest));
            await NextFrame();
        }

        Check(_moveRejections > before && _cheatReport == "ok" && avatar.Position.DistanceTo(rest) < 1f && maxSeen < 1f,
            $"c2 salta di 25 m: l'ospite rifiuta ({_moveRejections - before} stati non plausibili), c2 torna indietro ({_cheatReport ?? "nessuna risposta"}), la sua pedina resta a {avatar.Position.DistanceTo(rest):0.00} m");
    }

    // SNZ-110: chi sale, cammina sul soppalco e cade è visto alla quota giusta e mai respinto; chi vola sì.
    private async Task CheckTheStairs(MatchSync match)
    {
        var climber = _names.FirstOrDefault(n => n.Value == "c2").Key;
        var before = _moveRejections;
        _cheatReport = null;
        _heights.Clear();
        RpcToClients(MethodName.ClimbTheStairs, climber);
        _ = OnClimbTheStairs(climber);
        await WaitUntil(() => _cheatReport is not null && _heights.Count == _names.Count, 25);
        var refused = _moveRejections - before;
        Check(refused == 0 && _cheatReport == "ok" && _heights.Count == _names.Count && _heights.Values.All(seen => seen == "ok"),
            $"c2 sale la scala, va sul soppalco e cade dal bordo ({_cheatReport ?? "nessuna risposta"}): {refused} stati rifiutati; visto da {string.Join(", ", _heights.Select(seen => $"{NameOf(seen.Key)}: {seen.Value}"))}");

        var avatar = match.Avatars[climber];
        var rest = avatar.Position;
        before = _moveRejections;
        _cheatReport = null;
        RpcId(climber, MethodName.Fly);
        var highest = 0f;
        await WaitUntil(
            () =>
            {
                highest = Math.Max(highest, avatar.Position.Y - rest.Y);
                return _cheatReport is not null;
            },
            8);
        Check(_moveRejections > before && _cheatReport == "ok" && highest < 0.3f,
            $"c2 sale per aria: l'ospite rifiuta ({_moveRejections - before} stati non plausibili), c2 torna giù ({_cheatReport ?? "nessuna risposta"}), la sua pedina sale al più di {highest:0.00} m");
    }

    // SNZ-111: chi corre, e chi colpisce correndo, non è mai respinto e gli altri lo vedono correre; chi corre più in fretta
    // della regola, o all'indietro, sì.
    private async Task CheckTheRun(MatchSync match)
    {
        var runner = _names.FirstOrDefault(n => n.Value == "c1").Key;
        var before = _moveRejections;
        _cheatReport = null;
        _heights.Clear();
        RpcToClients(MethodName.RunTheLane, runner);
        _ = OnRunTheLane(runner);
        await WaitUntil(() => _cheatReport is not null && _heights.Count == _names.Count, 30);
        var refused = _moveRejections - before;
        Check(refused == 0 && _cheatReport == "ok" && _heights.Count == _names.Count && _heights.Values.All(seen => seen == "ok"),
            $"c1 corre, e colpisce correndo ({_cheatReport ?? "nessuna risposta"}): {refused} stati rifiutati; visto da {string.Join(", ", _heights.Select(seen => $"{NameOf(seen.Key)}: {seen.Value}"))}");

        foreach (var (lie, backwards) in new[] { ("più in fretta della regola", false), ("all'indietro", true) })
        {
            before = _moveRejections;
            _cheatReport = null;
            RpcId(runner, MethodName.RunAgainstTheRule, backwards);
            await WaitUntil(() => _cheatReport is not null, 10);
            Check(_moveRejections > before && _cheatReport == "ok", $"c1 corre {lie}: l'ospite rifiuta ({_moveRejections - before} stati non plausibili; {_cheatReport ?? "nessuna risposta"})");
        }
    }

    // SNZ-112: chi si accovaccia di corsa, passa sotto una trave e si rialza non è mai respinto, e gli altri lo vedono. La trave
    // c'è solo qui: chi non si abbassa la passerebbe in piedi, e l'ospite lo ferma; e così chi da accovacciato va di corsa.
    private async Task CheckTheCrouch(MatchSync match)
    {
        var crouched = _names.FirstOrDefault(n => n.Value == "c1").Key;
        var beam = new StaticBody3D { CollisionLayer = ThirdPersonCamera.BodiesLayer | ThirdPersonCamera.CameraLayer, Position = new Vector3(4f, 2.1f, 9f) };
        beam.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(2f, 1f, 2f) } });
        match.GetParent().AddChild(beam);

        var before = _moveRejections;
        _cheatReport = null;
        _heights.Clear();
        RpcToClients(MethodName.CrouchTheLane, crouched);
        _ = OnCrouchTheLane(crouched);
        await WaitUntil(() => _cheatReport is not null && _heights.Count == _names.Count, 30);
        var refused = _moveRejections - before;
        Check(refused == 0 && _cheatReport == "ok" && _heights.Count == _names.Count && _heights.Values.All(seen => seen == "ok"),
            $"c1 si accovaccia di corsa, passa sotto la trave e si rialza ({_cheatReport ?? "nessuna risposta"}): {refused} stati rifiutati; visto da {string.Join(", ", _heights.Select(seen => $"{NameOf(seen.Key)}: {seen.Value}"))}");

        foreach (var (lie, stands) in new[] { ("sta in piedi dove non ci sta", true), ("va di corsa da accovacciato", false) })
        {
            before = _moveRejections;
            _cheatReport = null;
            RpcId(crouched, MethodName.CrouchAgainstTheRule, stands);
            await WaitUntil(() => _cheatReport is not null, 15);
            Check(_moveRejections > before && _cheatReport == "ok", $"c1 {lie}: l'ospite rifiuta ({_moveRejections - before} stati non plausibili; {_cheatReport ?? "nessuna risposta"})");
            if (stands)
            {
                beam.Free();
            }
        }
    }

    // SNZ-119: chi scivola non è mai respinto, e gli altri vedono la scivolata intera; chi la fa più lunga della regola, o la ripete
    // senza aspettare, sì.
    private async Task CheckTheSlide(MatchSync match)
    {
        var sliding = _names.FirstOrDefault(n => n.Value == "c1").Key;
        var before = _moveRejections;
        _cheatReport = null;
        _heights.Clear();
        RpcToClients(MethodName.SlideTheLane, sliding);
        _ = OnSlideTheLane(sliding);
        await WaitUntil(() => _cheatReport is not null && _heights.Count == _names.Count, 30);
        var refused = _moveRejections - before;
        Check(refused == 0 && _cheatReport == "ok" && _heights.Count == _names.Count && _heights.Values.All(seen => seen == "ok"),
            $"c1 scivola in corsa ({_cheatReport ?? "nessuna risposta"}): {refused} stati rifiutati; visto da {string.Join(", ", _heights.Select(seen => $"{NameOf(seen.Key)}: {seen.Value}"))}");

        foreach (var (lie, longer) in new[] { ("più a lungo della regola", true), ("di nuovo senza aspettare", false) })
        {
            before = _moveRejections;
            _cheatReport = null;
            RpcId(sliding, MethodName.SlideAgainstTheRule, longer);
            await WaitUntil(() => _cheatReport is not null, 15);
            Check(_moveRejections > before && _cheatReport == "ok", $"c1 scivola {lie}: l'ospite rifiuta ({_moveRejections - before} stati non plausibili; {_cheatReport ?? "nessuna risposta"})");
        }
    }

    // SNZ-113: chi scatta non è mai respinto, e gli altri vedono il movimento intero, con la posa e le scie; chi lo fa più lungo della regola, o
    // lo ripete senza aspettare, sì.
    private async Task CheckTheDash(MatchSync match)
    {
        var dashing = _names.FirstOrDefault(n => n.Value == "c1").Key;
        var before = _moveRejections;
        _cheatReport = null;
        _heights.Clear();
        RpcToClients(MethodName.DashTheLane, dashing);
        _ = OnDashTheLane(dashing);
        await WaitUntil(() => _cheatReport is not null && _heights.Count == _names.Count, 30);
        var refused = _moveRejections - before;
        Check(refused == 0 && _cheatReport == "ok" && _heights.Count == _names.Count && _heights.Values.All(seen => seen == "ok"),
            $"c1 scatta ({_cheatReport ?? "nessuna risposta"}): {refused} stati rifiutati; visto da {string.Join(", ", _heights.Select(seen => $"{NameOf(seen.Key)}: {seen.Value}"))}");

        foreach (var (lie, longer) in new[] { ("più a lungo della regola", true), ("di nuovo senza aspettare", false) })
        {
            before = _moveRejections;
            _cheatReport = null;
            RpcId(dashing, MethodName.DashAgainstTheRule, longer);
            await WaitUntil(() => _cheatReport is not null, 15);
            Check(_moveRejections > before && _cheatReport == "ok", $"c1 scatta {lie}: l'ospite rifiuta ({_moveRejections - before} stati non plausibili; {_cheatReport ?? "nessuna risposta"})");
        }
    }

    // SNZ-118: chi salta da fermo, camminando e di corsa due volte di fila non è mai respinto, e gli altri vedono stacco, volo e
    // atterraggio di ogni salto; chi sale più della regola, resta sospeso o salta di nuovo a mezz'aria sì.
    private async Task CheckTheJump(MatchSync match)
    {
        var jumping = _names.FirstOrDefault(n => n.Value == "c1").Key;
        var before = _moveRejections;
        _cheatReport = null;
        _heights.Clear();
        RpcToClients(MethodName.JumpTheLane, jumping);
        _ = OnJumpTheLane(jumping);
        await WaitUntil(() => _cheatReport is not null && _heights.Count == _names.Count, 40);
        var refused = _moveRejections - before;
        Check(refused == 0 && _cheatReport == "ok" && _heights.Count == _names.Count && _heights.Values.All(seen => seen == "ok"),
            $"c1 salta da fermo, camminando e di corsa ({_cheatReport ?? "nessuna risposta"}): {refused} stati rifiutati; visto da {string.Join(", ", _heights.Select(seen => $"{NameOf(seen.Key)}: {seen.Value}"))}");

        foreach (var lie in new[] { TooHigh, Hanging, Twice })
        {
            before = _moveRejections;
            _cheatReport = null;
            RpcId(jumping, MethodName.JumpAgainstTheRule, lie);
            await WaitUntil(() => _cheatReport is not null, 15);
            Check(_moveRejections > before && _cheatReport == "ok", $"c1 salta {lie}: l'ospite rifiuta ({_moveRejections - before} stati non plausibili; {_cheatReport ?? "nessuna risposta"})");
        }
    }

    // SNZ-127: un muro che c'è solo sull'ospite (il client non lo sa, e lo attraversa): chi si accovaccia, scivola, scatta o salta e ci passa in mezzo è
    // respinto, e la sua pedina non lo oltrepassa. Il muro è alto 3 m, spesso 1 m, sulla strada di chi va verso est.
    private async Task CheckTheWalls(MatchSync match)
    {
        var cheater = _names.FirstOrDefault(n => n.Value == "c1").Key;
        var avatar = match.Avatars[cheater];
        foreach (var how in new[] { "low", "slide", "dash", "jump" })
        {
            // Prima al punto di partenza, senza muro: chi venisse da est lo attraverserebbe, e giustamente.
            _cheatReport = null;
            RpcId(cheater, MethodName.WallAgainstTheRule, "start");
            await WaitUntil(() => _cheatReport is not null, 20);
            var wall = new StaticBody3D { CollisionLayer = ThirdPersonCamera.BodiesLayer | ThirdPersonCamera.CameraLayer, Position = new Vector3(3f, 1.5f, 9f) };
            wall.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(1f, 3f, 8f) } });
            match.GetParent().AddChild(wall);

            var before = _moveRejections;
            _cheatReport = null;
            var farthest = float.MinValue;
            RpcId(cheater, MethodName.WallAgainstTheRule, how);
            await WaitUntil(
                () =>
                {
                    farthest = Math.Max(farthest, avatar.Position.X);
                    return _cheatReport is not null;
                },
                25);
            Check(_moveRejections > before && _cheatReport == "ok" && farthest < 2.4f,
                $"c1 attraversa un muro {how}: l'ospite rifiuta ({_moveRejections - before} stati non plausibili; {_cheatReport ?? "nessuna risposta"}), la sua pedina arriva al più a x {farthest:0.00} (il muro comincia a 2,5)");
            wall.Free();
        }
    }

    private async Task Contest(MatchSync match, int id, bool withHost)
    {
        var participants = _names.Count + (withHost ? 1 : 0);
        _contests.Add((id, participants));
        RpcToClients(MethodName.ContestPickup, id);
        if (withHost)
        {
            match.RequestPickup(id);
        }

        var done = await WaitUntil(() => _pickups.ContainsKey(id) && _rejections.GetValueOrDefault(id)?.Count >= participants - 1, 5);
        _gone.Add(id);
        var rejected = _rejections.GetValueOrDefault(id) ?? [];
        Check(done && !match.Entities.ContainsKey(id) && rejected.Count == participants - 1 && !rejected.Contains(_pickups[id]),
            $"oggetto {id} conteso da {participants} giocatori{(withHost ? " (ospite compreso)" : string.Empty)}: lo prende {(_pickups.TryGetValue(id, out var w) ? NameOf(w) : "nessuno")}, {rejected.Count} rifiuti silenziosi, sparito da terra");
    }

    /// <summary>
    /// Chi entra tardi (SNZ-71): prima del confronto l'ospite aspetta che c3 abbia ricevuto, per ogni pedina
    /// ed entità che c'è, il primo aggiornamento dopo lo stato della nascita e poi stati regolari
    /// (<see cref="TrackStreams"/>), e che l'istante del confronto (400 ms fa) venga dopo; non un tempo fisso,
    /// che sotto carico può non bastare. Se il tetto scade, la prova finisce con quella riga sola.
    /// </summary>
    private async Task WaitSteadyStreams(MatchSync match, int late)
    {
        var limit = StreamWaitSec();
        var steady = await WaitUntil(() => _steadyStreams.TryGetValue(late, out var streams) && Keys(match, exceptAvatar: late).All(streams.ContainsKey), limit);
        var streams = _steadyStreams.GetValueOrDefault(late) ?? [];
        if (!steady)
        {
            var missing = Keys(match, exceptAvatar: late).Where(key => !streams.ContainsKey(key)).Order(StringComparer.Ordinal);
            throw new StreamWaitException($"c3 entrato tardi: attesa scaduta, entro {limit:0} s non riceve con regolarità gli stati di {string.Join(", ", missing)}");
        }

        var first = streams.MaxBy(pair => pair.Value.FirstMsec);
        var slowest = streams.MaxBy(pair => pair.Value.SteadyMsec);
        Log($"c3 entrato tardi: il primo aggiornamento dopo la nascita entro {first.Value.FirstMsec} ms ({first.Key}), stati regolari entro {slowest.Value.SteadyMsec} ms ({slowest.Key})");
        var last = streams.Values.Max(stream => stream.Stamp);
        await WaitUntil(() => ReplicatedBody.Now - CheckLagMsec > last, 5);
    }

    /// <summary>
    /// Il confronto: l'ospite chiede a ogni client, per un istante di 400 ms fa, l'ultimo stato ricevuto di
    /// ogni entità e chi ha preso gli oggetti; deve avere le stesse entità dell'ospite (tranne la propria
    /// pedina), stati identici a quelli che l'ospite ha deciso, non più indietro di 150 ms rispetto all'ultimo
    /// che l'ospite aveva in quell'istante. Si misura dall'ospite e non dall'istante (SNZ-71): se l'ospite
    /// stesso non ha stati nuovi (il client di quella pedina si è fermato, o l'ospite ha saltato dei passi
    /// della fisica), un client non può averne; ma una fonte che tace oltre 1,5 s, o che
    /// ha più di un buco nella sua storia o buchi che tornano (<see cref="SparseSources"/>), è un errore.
    /// </summary>
    private async Task CompareStates(MatchSync match, string label)
    {
        await WaitFullRate();
        var sparse = await SparseSources(match, label);
        var at = ReplicatedBody.Now - CheckLagMsec;
        _digests.Clear();
        _lastEverSeen.Clear();
        RpcToClients(MethodName.RequestDigest, at);
        var peers = _names.Keys.Order().ToArray();
        await WaitUntil(() => peers.All(_digests.ContainsKey), 5);
        var differences = new List<string>(sparse);
        foreach (var peer in peers)
        {
            if (!_digests.TryGetValue(peer, out var entries))
            {
                differences.Add($"{NameOf(peer)} non risponde");
                continue;
            }

            var expected = Keys(match, exceptAvatar: peer);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var entry in entries)
            {
                var parts = entry.Split('|');
                var key = parts[0];
                if (key.StartsWith('S'))
                {
                    var everId = int.Parse(key[1..], CultureInfo.InvariantCulture);
                    if (!_lastEverSeen.TryGetValue(peer, out var ever))
                    {
                        _lastEverSeen[peer] = ever = [];
                    }

                    ever.Add(everId);
                    if (_goneBefore.GetValueOrDefault(peer)?.Contains(everId) == true)
                    {
                        differences.Add($"{NameOf(peer)} ha visto l'entità {everId}, sparita prima che entrasse");
                    }

                    continue;
                }

                seen.Add(key);
                if (key.StartsWith('P'))
                {
                    var id = int.Parse(key[1..], CultureInfo.InvariantCulture);
                    var winner = int.Parse(parts[1], CultureInfo.InvariantCulture);
                    if (_pickups.GetValueOrDefault(id) != winner)
                    {
                        differences.Add($"{NameOf(peer)}: l'oggetto {id} l'ha preso {NameOf(winner)}, per l'ospite {NameOf(_pickups.GetValueOrDefault(id))}");
                    }

                    continue;
                }

                if (!expected.Contains(key))
                {
                    differences.Add($"{NameOf(peer)} ha {key}, l'ospite no");
                    continue;
                }

                if (parts[1] == "-")
                {
                    differences.Add($"{NameOf(peer)}: {key} senza uno stato prima di {at}");
                    continue;
                }

                var state = new BodyState(long.Parse(parts[1], CultureInfo.InvariantCulture), Parse(parts[2]), Parse(parts[3]), Parse(parts[4]), Parse(parts[5]), parts[6] == "1", (ImpulseKind)int.Parse(parts[7], CultureInfo.InvariantCulture), parts[8] == "1", byte.Parse(parts[9], CultureInfo.InvariantCulture));
                var body = MatchSync.BodyOf(BodyNode(match, key)!);
                if (!body.History.TryGetExact(state.Stamp, out var decided) || decided != state)
                {
                    differences.Add($"{NameOf(peer)}: {key} a {state.Stamp} è ({state.X:0.000}, {state.Z:0.000}), l'ospite non l'ha mai deciso");
                }
                else if (body.History.LatestAtOrBefore(at) is not { } own || at - own.Stamp > MaxHostSilenceMsec)
                {
                    differences.Add($"{key}: l'ospite non ne pubblica lo stato da oltre {MaxHostSilenceMsec} ms prima dell'istante del confronto");
                }
                else if (own.Stamp - state.Stamp > MaxSampleAgeMsec)
                {
                    differences.Add($"{NameOf(peer)}: {key} indietro di {own.Stamp - state.Stamp} ms rispetto all'ultimo stato dell'ospite prima dell'istante del confronto ({at - own.Stamp} ms prima; {Throttle(peer, at)})");
                }
            }

            foreach (var missing in expected.Where(key => !seen.Contains(key)))
            {
                differences.Add($"{NameOf(peer)} non ha {missing}");
            }

            foreach (var (id, winner) in _pickups)
            {
                // Chi è entrato dopo una raccolta non ne sa niente: l'oggetto per lui non c'è mai stato.
                if (!seen.Contains($"P{id}") && _goneBefore.GetValueOrDefault(peer)?.Contains(id) != true)
                {
                    differences.Add($"{NameOf(peer)} non sa che {NameOf(winner)} ha preso l'oggetto {id}");
                }
            }
        }

        var entities = match.Entities.Count;
        Check(differences.Count == 0,
            $"{label}: {peers.Length} client uguali all'ospite ({match.Avatars.Count} pedine, {entities} entità, {_pickups.Count} oggetti raccolti){(differences.Count == 0 ? string.Empty : "; differenze: " + string.Join("; ", differences.Take(8)))}");
    }

    private readonly Dictionary<int, HashSet<int>> _lastEverSeen = [];

    /// <summary>
    /// Prima di ogni confronto (SNZ-71): se da poco ENet mandava fra l'ospite e un client, in un verso o
    /// nell'altro, solo una parte degli stati (il «packet throttle», dopo che un processo si è fermato),
    /// aspetta che li mandi tutti da una storia intera: così i buchi che restano sono della fonte. L'attesa si
    /// scrive; se il tetto scade, la prova finisce con quella riga.
    /// </summary>
    private async Task WaitFullRate()
    {
        var start = ReplicatedBody.Now;
        var limit = StreamWaitSec();
        if (!await WaitUntil(() => Throttled().Count == 0, limit))
        {
            throw new StreamWaitException($"attesa scaduta: in {limit:0} s ENet non è tornato a mandare tutti gli stati per {NetTiming.HistoryMsec} ms di fila fra l'ospite e {string.Join(", ", Throttled().Select(NameOf))}");
        }

        var waited = ReplicatedBody.Now - start;
        if (waited > MaxSampleAgeMsec)
        {
            Log($"confronto rimandato di {waited} ms: ENet mandava solo una parte degli stati");
        }
    }

    private List<int> Throttled() =>
        [.. _names.Keys.Where(peer => _lastThrottled.TryGetValue(peer, out var last) && ReplicatedBody.Now - last <= NetTiming.HistoryMsec)];

    // Il tetto di un'attesa: SteadyWaitSec, o meno se la prova sta per scadere.
    private double StreamWaitSec() =>
        Math.Clamp(((long)_deadlineMsec - ReplicatedBody.Now - ConcludeReserveMsec) / 1000.0, 0, SteadyWaitSec);

    // Segna l'ultimo istante in cui ENet non mandava tutti gli stati (32 su 32): l'ospite verso ogni client,
    // e ogni client verso l'ospite, a cui lo dice (anche il proprio stato viaggia senza conferma).
    private void TrackThrottle()
    {
        if (_finished || Multiplayer.MultiplayerPeer is not ENetMultiplayerPeer enet
            || enet.GetConnectionStatus() != MultiplayerPeer.ConnectionStatus.Connected)
        {
            return;
        }

        var now = ReplicatedBody.Now;
        // Un client ha un collegamento ENet solo con l'ospite, anche se conosce gli altri peer.
        foreach (var peer in Multiplayer.IsServer() ? Multiplayer.GetPeers() : [HostPeer])
        {
            if (enet.GetPeer(peer) is not { } link || link.GetStatistic(ENetPacketPeer.PeerStatistic.PacketThrottle) >= FullRate)
            {
                continue;
            }

            if (Multiplayer.IsServer())
            {
                _lastThrottled[peer] = now;
            }
            else if (_trackStreams)
            {
                RpcId(HostPeer, MethodName.OwnStateThrottled);
            }
        }
    }

    /// <summary>
    /// Le pedine e le entità di cui l'ospite ha gli stati a salti, più di un buco (<see cref="SourceGaps"/>),
    /// in due storie intere di fila: una fonte guasta resta rada, i blocchi dei processi sotto carico passano.
    /// Ogni buco si scrive, anche uno solo, e conta per <see cref="CountGapCheck"/>.
    /// </summary>
    private async Task<IReadOnlyCollection<string>> SparseSources(MatchSync match, string label)
    {
        var isNew = false;
        var first = Gaps(Keys(match, exceptAvatar: 0));
        if (first.Count > 0)
        {
            Log($"fonte a salti prima di «{label}»: {string.Join("; ", first.Values.Select(gaps => gaps.Text))}");
        }

        var sparse = first.Where(pair => pair.Value.Count > MaxSourceGaps).Select(pair => pair.Key).ToArray();
        string[] still = [];
        if (sparse.Length > 0)
        {
            Log("più di un buco: si guarda un'altra storia intera");
            await Delay((NetTiming.HistoryMsec + CheckLagMsec) / 1000.0);
            still = [.. Gaps(sparse).Values.Where(gaps => gaps.Count > MaxSourceGaps).Select(gaps => gaps.Text)];
        }

        CountGapCheck(isNew ? label : null);
        return still;

        SortedDictionary<string, (int Count, string Text)> Gaps(IEnumerable<string> keys)
        {
            var found = new SortedDictionary<string, (int Count, string Text)>(StringComparer.Ordinal);
            foreach (var key in keys)
            {
                if (BodyNode(match, key) is not { } root || SourceGaps(MatchSync.BodyOf(root).History).Where(gap => !IsExplainedByStall(gap)).ToList() is not { Count: > 0 } gaps)
                {
                    continue;
                }

                foreach (var (start, _) in gaps)
                {
                    isNew |= _knownGaps.Add((key, start));
                }

                found[key] = (gaps.Count, $"{key}: buchi oltre {MaxSampleAgeMsec} ms negli ultimi {NetTiming.HistoryMsec} ms della storia dell'ospite: {gaps.Count} (il più lungo {gaps.Max(gap => gap.Length)} ms)");
            }

            return found;
        }
    }

    /// <summary>
    /// Un buco che torna (SNZ-71): segna se questo confronto ne ha di nuovi (<paramref name="withGaps"/> è il
    /// suo nome) e, se è successo in troppi degli ultimi, è un errore, detto una volta. Un buco già visto non
    /// conta di nuovo: due confronti vicini guardano in parte la stessa storia.
    /// </summary>
    private void CountGapCheck(string? withGaps)
    {
        _gapChecks.Enqueue(withGaps);
        if (_gapChecks.Count > GapCheckWindow)
        {
            _gapChecks.Dequeue();
        }

        var labels = _gapChecks.OfType<string>().ToArray();
        if (labels.Length >= MaxGapChecks && !_recurringGapsTold)
        {
            _recurringGapsTold = true;
            Check(false, $"fonte a salti che torna: buchi nuovi nella storia dell'ospite in {labels.Length} degli ultimi {_gapChecks.Count} confronti (al più {MaxGapChecks - 1}): {string.Join("; ", labels)}");
        }
    }

    /// <summary>
    /// La fonte (SNZ-71): i buchi oltre 150 ms nella storia che l'ospite ha di una pedina o di un'entità,
    /// compreso quello aperto fino ad adesso: l'istante in cui cominciano e quanto durano. Il confronto coi
    /// client non li vede, perché anche l'ospite non ha niente di più nuovo.
    /// </summary>
    private static List<(long Start, long Length)> SourceGaps(InterpolationBuffer history)
    {
        var gaps = new List<(long Start, long Length)>();
        var next = ReplicatedBody.Now;
        for (var state = history.Latest; state is { } current; state = history.LatestAtOrBefore(current.Stamp - 1))
        {
            if (next - current.Stamp > MaxSampleAgeMsec)
            {
                gaps.Add((current.Stamp, next - current.Stamp));
            }

            next = current.Stamp;
        }

        return gaps;
    }

    private string Throttle(int peer, long at) => _lastThrottled.TryGetValue(peer, out var last)
        ? $"ENet non mandava tutti gli stati fino a {at - last} ms prima"
        : "ENet ha sempre mandato tutti gli stati";

    private static HashSet<string> Keys(MatchSync match, int exceptAvatar)
    {
        var keys = new HashSet<string>(StringComparer.Ordinal);
        foreach (var peer in match.Avatars.Keys.Where(peer => peer != exceptAvatar))
        {
            keys.Add($"A{peer}");
        }

        foreach (var (id, _) in Compared(match))
        {
            keys.Add($"E{id}");
        }

        return keys;
    }

    // Il nemico di prova sta fermo e si manda solo alla nascita: non ha stati da confrontare istante per istante.
    private static IEnumerable<KeyValuePair<int, Node3D>> Compared(MatchSync match) => match.Entities.Where(entity => entity.Value is not TestDummy);

    private static Node3D? BodyNode(MatchSync match, string key)
    {
        var number = int.Parse(key[1..], CultureInfo.InvariantCulture);
        return key[0] == 'A' ? match.Avatars.GetValueOrDefault(number) : match.Entities.GetValueOrDefault(number);
    }

    private static float Parse(string text) => float.Parse(text, CultureInfo.InvariantCulture);

    private string NameOf(int peer) => peer == HostPeer ? "ospite" : _names.GetValueOrDefault(peer, $"peer {peer}");

    private void RpcToClients(StringName method, params Variant[] args)
    {
        foreach (var peer in _names.Keys)
        {
            RpcId(peer, method, args);
        }
    }

    // ---------------------------------------------------------------- client

    private async Task RunClient(Main main)
    {
        var session = main.Session;
        GetTree().NodeAdded += node =>
        {
            if (node.GetParent()?.Name == "Entities" && node.Name.ToString().StartsWith('E')
                && int.TryParse(node.Name.ToString()[1..], NumberStyles.None, CultureInfo.InvariantCulture, out var id))
            {
                _everSeen.Add(id);
            }
        };
        var hostLeft = false;
        session.HostLeft += () => hostLeft = true;
        string? failure = null;
        session.JoinFailed += code => failure = code;
        var expectFail = _options.Get("expect-fail", string.Empty);
        Check(session.Join(_options.Require("target")) is null, "«Unisciti» partito");
        if (expectFail.Length > 0)
        {
            await WaitUntil(() => session.State == SessionState.Idle, 30);
            Check(failure == expectFail && main.World.GetChildCount() == 0, $"l'ingresso non riesce col motivo «{failure}» (atteso «{expectFail}»)");
            Finish(_failures == 0 ? 0 : 1);
            return;
        }

        await WaitUntil(() => session.State is SessionState.Joined or SessionState.Idle, 60);
        Check(session.State == SessionState.Joined && main.World.GetChildCount() == 1, $"entrato nella scena di gioco (stato {session.State})");
        var match = Match;
        match.ItemPickedUp += (id, _, peer) => _pickups[id] = peer;
        match.OwnStateCorrected += () => _corrected = true;
        _trackStreams = true;
        await WaitUntil(() => match.HostInWorld, 30);
        Check(match.HostInWorld && match.Avatars.ContainsKey(HostPeer), "la pedina dell'ospite è arrivata");

        // La prima volta l'ospite chiede di creare il personaggio (T-011), e finché la schermata ha il focus il
        // personaggio non si muove (T-016): lo si crea, come fa la persona.
        await WaitUntil(() => main.JoinCreation is not null, 30);
        var content = main.Simulation!.Content;
        session.RequestCharacter(new CharacterCreateRequest(_role, content.Races.All[0].Id.Value, content.Classes.All[0].Id.Value, content.Jobs.All[0].Id.Value));
        Check(await WaitUntil(() => main.JoinCreation is null && main.Campaign is not null, 30), "il suo personaggio è creato");
        RpcId(HostPeer, MethodName.Hello, _role);

        await WaitUntil(() => hostLeft || _leaveRequested, _options.GetInt("timeout", 120));
        if (_leaveRequested)
        {
            session.Leave();
            Log("uscito dalla partita");
            await Delay(0.5);
        }
        else
        {
            Check(hostLeft, "l'ospite ha chiuso la partita");
        }

        Log($"misura: {_transport!.Summary(1)}");
        Finish(_failures == 0 ? 0 : 1);
    }

    /// <summary>
    /// Sul client (SNZ-71): per ogni pedina ed entità che arriva, dice all'ospite quando riceve i suoi stati
    /// con regolarità: dopo il primo aggiornamento successivo alla nascita, gli ultimi
    /// <see cref="SteadyWindowMsec"/> (istanti dell'ospite) senza salti oltre <see cref="MaxSampleAgeMsec"/>.
    /// Manda l'istante dell'ultimo stato e quanto ha aspettato qui il primo aggiornamento e la regolarità.
    /// </summary>
    private void TrackStreams()
    {
        if (!_trackStreams || _finished || _main is null || _main.World.GetChildCount() == 0)
        {
            return;
        }

        var match = Match;
        var now = ReplicatedBody.Now;
        foreach (var (key, root) in match.Avatars.Select(pair => ($"A{pair.Key}", pair.Value)).Concat(match.Entities.Select(pair => ($"E{pair.Key}", pair.Value))))
        {
            if (_bodiesSteady.Contains(key) || !IsInstanceValid(root))
            {
                continue;
            }

            if (!_bodiesArrived.TryGetValue(key, out var body))
            {
                _bodiesArrived[key] = body = (now, -1);
            }

            var history = MatchSync.BodyOf(root).History;
            if (history.Count < 2 || history.Latest is not { } latest)
            {
                continue;
            }

            if (body.FirstMsec < 0)
            {
                _bodiesArrived[key] = body = (body.Arrived, now - body.Arrived);
            }

            if (IsSteady(history, latest))
            {
                _bodiesSteady.Add(key);
                RpcId(HostPeer, MethodName.StreamSteady, key, latest.Stamp, body.FirstMsec, now - body.Arrived);
            }
        }
    }

    private static bool IsSteady(InterpolationBuffer history, BodyState latest)
    {
        var state = latest;
        while (state.Stamp > latest.Stamp - SteadyWindowMsec)
        {
            if (history.LatestAtOrBefore(state.Stamp - 1) is not { } previous || state.Stamp - previous.Stamp > MaxSampleAgeMsec)
            {
                return false;
            }

            state = previous;
        }

        return true;
    }

    // ---------------------------------------------------------------- bot

    private void SetWalking(bool walking)
    {
        _botWalking = walking;
        _botTurnIn = 0;
        if (!walking)
        {
            SetInput(CoreVector2.Zero);
        }
    }

    private void DriveBot(double delta)
    {
        if (!_botWalking || _main is null || _main.World.GetChildCount() == 0)
        {
            return;
        }

        _botTurnIn -= delta;
        if (_botTurnIn > 0)
        {
            return;
        }

        _botTurnIn = 0.4 + _random.NextDouble();
        var player = LocalPlayer;
        var position = new CoreVector2(player.GlobalPosition.X, player.GlobalPosition.Z);
        var yaw = GetViewport().GetCamera3D()?.GlobalRotation.Y ?? 0f;
        var choices = new[] { new CoreVector2(1, 0), new CoreVector2(-1, 0), new CoreVector2(0, 1), new CoreVector2(0, -1), new CoreVector2(1, 1), new CoreVector2(-1, -1), new CoreVector2(1, -1), new CoreVector2(-1, 1), CoreVector2.Zero };
        var input = choices[_random.Next(choices.Length)];
        if (position.Length() > BotRange)
        {
            // Lontano dal centro: la direzione che ci riporta.
            input = choices[..^1].MaxBy(choice => CoreVector2.Dot(Movement.ScreenToWorld(choice, yaw), -position));
        }

        SetInput(input);

        // Ogni tanto ci si accovaccia o ci si rialza (SNZ-112), e ogni tanto si corre: lì si scivola (SNZ-119). E spesso si salta (SNZ-118).
        SetAction(RunAction, _random.Next(3) == 0);
        if (_random.Next(4) == 0)
        {
            ToggleCrouch();
        }

        if (_random.Next(3) == 0)
        {
            Jump();
        }

        // E ogni tanto si scatta (SNZ-113).
        if (_random.Next(3) == 0)
        {
            Dash();
        }
    }

    private static void SetInput(CoreVector2 input)
    {
        SetAction(MoveActions[0], input.X < 0);
        SetAction(MoveActions[1], input.X > 0);
        SetAction(MoveActions[2], input.Y < 0);
        SetAction(MoveActions[3], input.Y > 0);
    }

    private static void SetAction(StringName action, bool pressed)
    {
        if (pressed)
        {
            Input.ActionPress(action);
        }
        else
        {
            Input.ActionRelease(action);
        }
    }

    // ---------------------------------------------------------------- RPC della prova

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void Hello(string name) => _names[Multiplayer.GetRemoteSenderId()] = name;

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void OwnStateThrottled() => _lastThrottled[Multiplayer.GetRemoteSenderId()] = ReplicatedBody.Now;

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void StreamSteady(string key, long stamp, long firstMsec, long steadyMsec)
    {
        var peer = Multiplayer.GetRemoteSenderId();
        if (!_steadyStreams.TryGetValue(peer, out var streams))
        {
            _steadyStreams[peer] = streams = [];
        }

        streams[key] = (stamp, firstMsec, steadyMsec);
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void Walk(bool walking) => SetWalking(walking);

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void LeaveNow() => _leaveRequested = true;

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ContestPickup(int id) => Match.RequestPickup(id);

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void MoveTest(int mover) => _ = OnMoveTest(mover);

    /// <summary>Chi si muove parte da fermo e lo dice; gli altri dicono quando la sua pedina si è mossa a schermo.</summary>
    private async Task OnMoveTest(int mover)
    {
        var me = Multiplayer.GetUniqueId();
        if (me == mover)
        {
            var start = WallMsec();
            SetInput(new CoreVector2(1, 0));
            Report(MethodName.ReportMoveStart, mover, start);
            await Delay(0.6);
            SetInput(CoreVector2.Zero);
            return;
        }

        var match = Match;
        if (!match.Avatars.TryGetValue(mover, out var avatar))
        {
            Report(MethodName.ReportMoveSeen, mover, -1L);
            return;
        }

        var rest = avatar.Position;
        var deadline = WallMsec() + 3000;
        while (IsInstanceValid(avatar) && avatar.Position.DistanceTo(rest) < SeenThresholdMeters && WallMsec() < deadline)
        {
            await NextFrame();
        }

        Report(MethodName.ReportMoveSeen, mover, IsInstanceValid(avatar) && avatar.Position.DistanceTo(rest) >= SeenThresholdMeters ? WallMsec() : -1L);
    }

    private void Report(StringName method, int mover, long msec)
    {
        if (Multiplayer.GetUniqueId() == HostPeer)
        {
            Call(method, mover, msec);
        }
        else
        {
            RpcId(HostPeer, method, mover, msec);
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ReportMoveStart(int mover, long msec) => _moveStarts[mover] = msec;

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ReportMoveSeen(int mover, long msec)
    {
        var observer = Multiplayer.GetRemoteSenderId();
        _moveSeen[mover][observer == 0 ? HostPeer : observer] = msec;
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private async void Cheat()
    {
        var player = LocalPlayer;
        var rest = player.GlobalPosition;
        _corrected = false;
        player.GlobalPosition = rest + new Vector3(25, 0, 0);
        await WaitUntil(() => _corrected, 3);
        await Delay(0.3);
        var back = player.GlobalPosition.DistanceTo(rest);
        var report = _corrected && back < 1f ? "ok" : $"corretto {_corrected}, a {back:0.00} m da prima";
        Log($"salto di 25 m: {report}");
        RpcId(HostPeer, MethodName.ReportCheat, report);
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ClimbTheStairs(int climber) => _ = OnClimbTheStairs(climber);

    private async Task OnClimbTheStairs(int climber)
    {
        if (Multiplayer.GetUniqueId() == climber)
        {
            var report = await WalkUpAndFall();
            Log($"scala: {report}");
            RpcId(HostPeer, MethodName.ReportCheat, report);
            return;
        }

        // Il corpo degli altri è un punto fra due stati: sulla rampa sta sulla rampa, salvo in fondo e in cima, dove taglia l'angolo.
        var avatar = Match.Avatars[climber];
        var (highest, worst, worstAt) = (0f, 0f, Vector3.Zero);
        var landed = await WaitUntil(
            () =>
            {
                var at = avatar.Position;
                highest = Math.Max(highest, at.Y);
                var off = Math.Abs(at.Y - (at is { X: > -12f and < -10f, Z: > 0.375f and < 6f } ? (at.Z - 0.375f) * 0.8f : at is { X: < -7.5f, Z: > 6f } ? 4.5f : at.Y));
                (worst, worstAt) = off > worst ? (off, at) : (worst, worstAt);
                return highest > 4.4f && at.Y < 0.05f;
            },
            20);
        var seen = landed && highest < 4.6f && worst < 0.35f ? "ok" : $"a terra {landed}, al più a {highest:0.00} m, fuori dalla rampa di {worst:0.00} m in {worstAt}";
        Log($"c2 sulla scala, visto da qui: al più a {highest:0.00} m, fuori dalla rampa o dal soppalco di {worst:0.00} m");
        if (Multiplayer.GetUniqueId() == HostPeer)
        {
            _heights[HostPeer] = seen;
        }
        else
        {
            RpcId(HostPeer, MethodName.ReportHeights, seen);
        }
    }

    // Coi tasti, girandosi verso un punto dopo l'altro: il piede della scala, la cima, il soppalco, e giù dal bordo.
    private async Task<string> WalkUpAndFall()
    {
        var player = LocalPlayer;
        _corrected = false;
        if (await WalkTo((-4f, 3f), (-8f, -1.5f), (-11f, -1.5f), (-11f, 6.8f), (-9f, 7.5f), (-5.5f, 7.5f)) is { } stuck)
        {
            return stuck;
        }

        await Delay(1.5);
        return !_corrected && player.GlobalPosition is { Y: < 0.02f and > -0.02f, X: > -7f } ? "ok" : $"corretto {_corrected}, finito in {player.GlobalPosition}";
    }

    // Un punto dopo l'altro, girandosi verso ognuno; restituisce dove si è fermato, se non ci arriva.
    private async Task<string?> WalkTo(params (float X, float Z)[] points)
    {
        var player = LocalPlayer;
        var camera = (ThirdPersonCamera)GetViewport().GetCamera3D();
        foreach (var (x, z) in points)
        {
            var there = await WaitUntil(
                () =>
                {
                    var toward = new CoreVector2(x - player.GlobalPosition.X, z - player.GlobalPosition.Z);
                    camera.SetLook(Facing.YawOf(toward, 0f), 0f);
                    SetInput(new CoreVector2(0, -1));
                    return toward.Length() < 0.3f;
                },
                5);
            if (!there)
            {
                SetInput(CoreVector2.Zero);
                return $"fermo in {player.GlobalPosition}, andando verso ({x}, {z})";
            }
        }

        SetInput(CoreVector2.Zero);
        return null;
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void RunTheLane(int runner) => _ = OnRunTheLane(runner);

    // Da (-5, 9) a (8, 9): il prato libero a sud della scena. A metà un colpo, col comando della corsa sempre giù.
    private async Task OnRunTheLane(int runner)
    {
        if (Multiplayer.GetUniqueId() == runner)
        {
            var report = await WalkTo((-4f, 3f), (-5f, 9f));
            if (report is null)
            {
                await Delay(0.5);
                _corrected = false;
                SetAction(RunAction, true);
                var running = WalkTo((8f, 9f));
                await Delay(0.8);
                var hit = LocalPlayer.Combat.Attack();
                report = await running ?? (hit is not { IsSuccess: true } ? $"il colpo non parte ({hit?.Errors[0]})" : null);
                SetAction(RunAction, false);
                await Delay(0.5);
                report ??= _corrected ? "corretto" : "ok";
            }

            Log($"corsa: {report}");
            RpcId(HostPeer, MethodName.ReportCheat, report);
            return;
        }

        // La velocità si misura sugli stati arrivati, coi loro istanti, e su 11 metri: l'orologio di qui, sotto carico, dice altro.
        // Lì ci sta il colpo, mezzo secondo al passo: in media meno di 8 m/s, e ben più dei 5 di chi cammina.
        var avatar = (PlayerAvatar)Match.Avatars[runner];
        var history = MatchSync.BodyOf(avatar).History;
        BodyState? first = null, last = null;
        var shown = 0f;
        var arrived = await WaitUntil(
            () =>
            {
                shown = Math.Max(shown, avatar.Animator.Motion?.RunWeight ?? 0f);
                if (history.Latest is { Z: > 8f } now)
                {
                    first = first is null && now.X is > -4f and < 0f ? now : first;
                    last = first is not null && last is null && now.X > 7f ? now : last;
                }

                return avatar.Position is { X: > 7.5f, Z: > 8f };
            },
            25);
        var speed = first is { } from && last is { } to && to.Stamp > from.Stamp ? from.DistanceTo(to) * 1000f / (to.Stamp - from.Stamp) : 0f;
        var seen = arrived && speed is > 5.8f and < 8f && shown > 0.75f ? "ok" : $"arrivato {arrived}, in media a {speed:0.0} m/s, la corsa conta {shown:0.00}";
        Log($"c1 di corsa, visto da qui: in media a {speed:0.0} m/s, colpo compreso, l'animazione della corsa conta {shown:0.00}");
        if (Multiplayer.GetUniqueId() == HostPeer)
        {
            _heights[HostPeer] = seen;
        }
        else
        {
            RpcId(HostPeer, MethodName.ReportHeights, seen);
        }
    }

    // Un client coi parametri cambiati: 11 m/s in avanti, o la corsa anche all'indietro. Torna a ovest, dov'è libero.
    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private async void RunAgainstTheRule(bool backwards)
    {
        var (player, camera) = (LocalPlayer, (ThirdPersonCamera)GetViewport().GetCamera3D());
        var honest = player.Parameters!;
        player.Parameters = backwards ? honest with { RunMaxDegrees = 180f } : honest with { RunSpeed = 11f };
        camera.SetLook(backwards ? -Mathf.Pi / 2f : Mathf.Pi / 2f, 0f);
        await Delay(0.4);
        _corrected = false;
        SetInput(new CoreVector2(0, backwards ? 1 : -1));
        SetAction(RunAction, true);
        await WaitUntil(() => _corrected, 1.5);
        SetAction(RunAction, false);
        SetInput(CoreVector2.Zero);
        player.Parameters = honest;
        await Delay(0.5);
        RpcId(HostPeer, MethodName.ReportCheat, _corrected ? "ok" : $"mai corretto, finito in {player.GlobalPosition}");
    }

    // Come premere il tasto.
    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ToggleCrouch()
    {
        GetViewport().PushInput(new InputEventAction { Action = "crouch", Pressed = true });
        GetViewport().PushInput(new InputEventAction { Action = "crouch", Pressed = false });
    }

    // Chi entra dopo: chi è accovacciato è basso subito, e chi sta in piedi no.
    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private async void SeeWhoIsLow(int client)
    {
        await NextFrame();
        var seen = string.Join(", ", Match.Avatars.Where(pair => ((PlayerAvatar)pair.Value).IsLow != (pair.Key == HostPeer || pair.Key == client)).Select(pair => pair.Key));
        RpcId(HostPeer, MethodName.ReportHeights, seen.Length == 0 ? "ok" : $"sbagliati: {seen}");
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void CrouchTheLane(int crouched) => _ = OnCrouchTheLane(crouched);

    // Nello stesso prato della corsa: di corsa fino a metà, lì si scivola fin sotto la trave col tasto tenuto giù (SNZ-119), e
    // si arriva in fondo accovacciati.
    private async Task OnCrouchTheLane(int crouched)
    {
        if (Multiplayer.GetUniqueId() == crouched)
        {
            var report = await WalkTo((-4f, 3f), (-5f, 9f));
            if (report is null)
            {
                await Delay(0.5);
                _corrected = false;
                SetAction(RunAction, true);
                report = await WalkTo((-1f, 9f));
                SetInput(new CoreVector2(0, -1));
                SetAction("crouch", true);
                ToggleCrouch();
                await Delay(0.1);
                SetAction(RunAction, false);
                report ??= await WalkTo((4.5f, 9f));
                SetAction("crouch", false);
                report ??= await WalkTo((8f, 9f));
                var wasLow = LocalPlayer.IsLow;
                ToggleCrouch();
                await Delay(1.0);
                report ??= _corrected || !wasLow || LocalPlayer.IsLow ? $"corretto {_corrected}, basso {wasLow} e poi {LocalPlayer.IsLow}" : "ok";
            }

            Log($"accovacciato: {report}");
            RpcId(HostPeer, MethodName.ReportCheat, report);
            return;
        }

        // La velocità si misura sugli stati arrivati, coi loro istanti, come per la corsa.
        var avatar = (PlayerAvatar)Match.Avatars[crouched];
        var (history, hurtbox) = (MatchSync.BodyOf(avatar).History, avatar.GetNode<Hurtbox>("Hurtbox"));
        var (standing, lowest, shown) = (hurtbox.HalfHeight, hurtbox.HalfHeight, 0f);
        BodyState? first = null, last = null;
        var arrived = await WaitUntil(
            () =>
            {
                shown = Math.Max(shown, avatar.Animator.Motion?.LowWeight ?? 0f);
                lowest = Math.Min(lowest, hurtbox.HalfHeight);
                if (history.Latest is { Z: > 8f, IsLow: true, Impulse: ImpulseKind.None } now)
                {
                    first = first is null && now.X is > 1f and < 5.5f ? now : first;
                    last = first is not null && last is null && now.X > 7f ? now : last;
                }

                return last is not null && !avatar.IsLow && avatar.Animator.Motion?.LowWeight is 0f or null;
            },
            25);
        var speed = first is { } from && last is { } to && to.Stamp > from.Stamp ? from.DistanceTo(to) * 1000f / (to.Stamp - from.Stamp) : 0f;
        var lowered = (standing - lowest) * 2f;
        var seen = arrived && speed is > 2.2f and < 2.7f && shown == 1f && lowered > 0.3f && hurtbox.HalfHeight == standing
            ? "ok" : $"rialzato {arrived}, a {speed:0.0} m/s, la posa conta {shown:0.00}, ciò che si colpisce scende di {lowered:0.00} m";
        Log($"c1 accovacciato, visto da qui: a {speed:0.0} m/s, la posa conta {shown:0.00}, ciò che si colpisce scende di {lowered:0.00} m");
        if (Multiplayer.GetUniqueId() == HostPeer)
        {
            _heights[HostPeer] = seen;
        }
        else
        {
            RpcId(HostPeer, MethodName.ReportHeights, seen);
        }
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void SlideTheLane(int sliding) => _ = OnSlideTheLane(sliding);

    // Nello stesso prato, la trave non c'è più: di corsa, una scivolata col solo tocco del tasto, e di nuovo di corsa.
    private async Task OnSlideTheLane(int sliding)
    {
        if (Multiplayer.GetUniqueId() == sliding)
        {
            var report = await WalkTo((-4f, 3f), (-5f, 9f));
            if (report is null)
            {
                await Delay(0.5);
                _corrected = false;
                SetAction(RunAction, true);
                report = await WalkTo((-1f, 9f));
                SetInput(new CoreVector2(0, -1));
                ToggleCrouch();
                report ??= await WalkTo((8f, 9f));
                SetAction(RunAction, false);
                await Delay(1.0);
                report ??= _corrected || LocalPlayer.IsLow ? $"corretto {_corrected}, basso {LocalPlayer.IsLow}" : "ok";
            }

            Log($"scivolata: {report}");
            RpcId(HostPeer, MethodName.ReportCheat, report);
            return;
        }

        // Durata e distanza si misurano sugli stati arrivati, coi loro istanti, come per la corsa.
        var avatar = (PlayerAvatar)Match.Avatars[sliding];
        var (history, effects) = (MatchSync.BodyOf(avatar).History, avatar.GetNode<RunEffects>("RunEffects"));
        var (shown, dust) = (0f, 0);
        var ended = await WaitUntil(
            () =>
            {
                if (avatar.Impulse == ImpulseKind.Slide)
                {
                    shown = Math.Max(shown, avatar.Animator.Motion?.SlideWeight ?? 0f);
                    dust = Math.Max(dust, effects.Dust.Count);
                }

                return shown > 0f && avatar is { Impulse: ImpulseKind.None, IsLow: false } && avatar.Animator.Motion?.SlideWeight is 0f or null;
            },
            25);

        // Gli stati arrivano radi, e di più sotto carico: la scivolata vera, 4,48 m in 0,8 s, sta fra quella vista dentro i suoi stati e
        // quella fra l'ultimo prima e il primo dopo. E di stati suoi se ne devono vedere almeno quattro.
        BodyState? before = null, first = null, last = null, after = null;
        var count = 0;
        for (var state = history.Latest; state is { } one && before is null; state = history.LatestAtOrBefore(one.Stamp - 1))
        {
            if (one.Impulse == ImpulseKind.Slide)
            {
                (first, last) = (one, last ?? one);
                count++;
            }
            else if (last is null)
            {
                after = one;
            }
            else
            {
                before = one;
            }
        }

        var (way, time) = first is { } from && last is { } to ? (from.DistanceTo(to), to.Stamp - from.Stamp) : (0f, 0L);
        var (around, longest) = before is { } start && after is { } end ? (start.DistanceTo(end), end.Stamp - start.Stamp) : (0f, 0L);
        var seen = ended && count >= 4 && way < 4.6f && around > 4.4f && time < 850 && longest > 750 && shown > 0.95f && dust > 0
            ? "ok" : $"finita {ended}, {count} stati, fra {way:0.0} e {around:0.0} m in {time}-{longest} ms, la posa conta {shown:0.00}, {dust} cubetti di polvere";
        Log($"c1 scivola, visto da qui: {count} stati, fra {way:0.0} e {around:0.0} m, in {time}-{longest} ms, la posa conta {shown:0.00}, fino a {dust} cubetti di polvere");
        if (Multiplayer.GetUniqueId() == HostPeer)
        {
            _heights[HostPeer] = seen;
        }
        else
        {
            RpcId(HostPeer, MethodName.ReportHeights, seen);
        }
    }

    // Un client coi parametri cambiati: una scivolata di 2 s, o una dietro l'altra. Torna a ovest, dov'è libero.
    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private async void SlideAgainstTheRule(bool longer)
    {
        var (player, camera) = (LocalPlayer, (ThirdPersonCamera)GetViewport().GetCamera3D());
        var report = await WalkTo((-4f, 3f), (-5f, 9f), (8f, 9f));
        var honest = player.Parameters!;
        player.Parameters = honest with { Slide = longer ? honest.Slide with { Seconds = 2f } : honest.Slide with { RestSeconds = 0f } };
        camera.SetLook(Mathf.Pi / 2f, 0f);
        await Delay(0.6);
        _corrected = false;
        SetInput(new CoreVector2(0, -1));
        SetAction(RunAction, true);
        await Delay(0.3);
        var slides = 0;
        await WaitUntil(
            () =>
            {
                if (player.Impulse == ImpulseKind.None && !_corrected)
                {
                    slides++;
                    ToggleCrouch();
                }

                return _corrected;
            },
            1.6);
        SetAction(RunAction, false);
        SetInput(CoreVector2.Zero);
        player.Parameters = honest;
        await Delay(1.0);
        if (player.IsLow)
        {
            ToggleCrouch();
            await Delay(0.3);
        }

        report ??= _corrected && slides > 0 ? "ok" : $"corretto {_corrected} dopo {slides} tentativi, finito in {player.GlobalPosition}";
        RpcId(HostPeer, MethodName.ReportCheat, report);
    }

    private void Dash()
    {
        GetViewport().PushInput(new InputEventAction { Action = "dash", Pressed = true });
        GetViewport().PushInput(new InputEventAction { Action = "dash", Pressed = false });
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void DashTheLane(int dashing) => _ = OnDashTheLane(dashing);

    // Nello stesso prato, verso est: un dash da fermo.
    private async Task OnDashTheLane(int dashing)
    {
        if (Multiplayer.GetUniqueId() == dashing)
        {
            var report = await WalkTo((-4f, 3f), (-5f, 9f));
            if (report is null)
            {
                ((ThirdPersonCamera)GetViewport().GetCamera3D()).SetLook(-Mathf.Pi / 2f, 0f);
                await Delay(0.8);
                _corrected = false;
                var from = LocalPlayer.GlobalPosition;
                Dash();
                await Delay(1.2);
                var moved = LocalPlayer.GlobalPosition - from;
                report = _corrected || moved.X is < 3.9f or > 4.15f ? $"corretto {_corrected}, spostato di {moved}" : "ok";
            }

            Log($"dash: {report}");
            RpcId(HostPeer, MethodName.ReportCheat, report);
            return;
        }

        // Le scie non restano se sono dietro la camera di chi guarda. A schermo, fotogramma per fotogramma: si passa per tutta la strada, e il passo più lungo è quello della velocità di partenza.
        var avatar = (PlayerAvatar)Match.Avatars[dashing];
        var wind = avatar.GetNode<RunEffects>("RunEffects").DashWind;
        var (pose, trails, fastest, way, last) = (0f, 0, 0f, 0f, avatar.Position);
        var (clock, around) = (Time.GetTicksUsec(), avatar.Position);
        var started = false;
        var ended = await WaitUntil(
            () =>
            {
                var now = Time.GetTicksUsec();
                var step = avatar.Position.DistanceTo(last);
                last = avatar.Position;
                if (now - clock >= 100_000)
                {
                    // Senza finestra i fotogrammi vengono a coppie (14 ms e 1 ms) e leggono la posizione prima che il fotogramma la sposti: su una finestra breve l'errore è enorme.
                    // Su 100 ms (due intervalli fra gli stati) è al più un fotogramma: il dash vero arriva a 24 m/s, uno scatto visto come un salto di 4 m a più di 40.
                    fastest = started ? Math.Max(fastest, avatar.Position.DistanceTo(around) / ((now - clock) / 1e6f)) : 0f;
                    (clock, around) = (now, avatar.Position);
                }

                started |= avatar.Impulse == ImpulseKind.Dash;
                if (started)
                {
                    (way, trails) = (way + step, Math.Max(trails, wind.Count));
                    pose = Math.Max(pose, avatar.Animator.Motion?.DashWeight ?? 0f);
                }

                return started && avatar.Impulse == ImpulseKind.None && avatar.Animator.Motion?.DashWeight is 0f or null;
            },
            25);

        var seen = ended && way is > 3.7f and < 4.3f && fastest < 32f && pose > 0.95f && trails > 0
            ? "ok" : $"finito {ended}, {way:0.0} m, fino a {fastest:0} m/s, la posa conta {pose:0.00}, {trails} scie";
        Log($"c1 scatta, visto da qui: {way:0.0} m, fino a {fastest:0} m/s, la posa conta {pose:0.00}, fino a {trails} scie");
        if (Multiplayer.GetUniqueId() == HostPeer)
        {
            _heights[HostPeer] = seen;
        }
        else
        {
            RpcId(HostPeer, MethodName.ReportHeights, seen);
        }
    }

    // Un client coi parametri cambiati: un dash di 0,6 s, o uno dietro l'altro.
    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private async void DashAgainstTheRule(bool longer)
    {
        var (player, camera) = (LocalPlayer, (ThirdPersonCamera)GetViewport().GetCamera3D());
        var report = await WalkTo((-4f, 3f), (-5f, 9f));
        var honest = player.Parameters!;
        player.Parameters = honest with { Dash = longer ? honest.Dash with { Seconds = 0.6f } : honest.Dash with { RestSeconds = 0f } };
        camera.SetLook(-Mathf.Pi / 2f, 0f);
        await Delay(0.8);
        _corrected = false;
        var (dashes, wasDashing, next) = (0, false, 0UL);
        await WaitUntil(
            () =>
            {
                // Il comando si legge a ogni passo della fisica: il prossimo si chiede quando quello di prima è cominciato e finito.
                (dashes, wasDashing) = (dashes + (player.IsDashing && !wasDashing ? 1 : 0), player.IsDashing);
                if (!wasDashing && !_corrected && dashes < (longer ? 1 : 3) && Time.GetTicksMsec() >= next)
                {
                    next = Time.GetTicksMsec() + 100;
                    Dash();
                }

                return _corrected;
            },
            1.6);
        player.Parameters = honest;
        await Delay(1.2);
        report ??= _corrected && dashes > 0 ? "ok" : $"corretto {_corrected} dopo {dashes} tentativi, finito in {player.GlobalPosition}";
        RpcId(HostPeer, MethodName.ReportCheat, report);
    }

    private void Jump()
    {
        GetViewport().PushInput(new InputEventAction { Action = "jump", Pressed = true });
        GetViewport().PushInput(new InputEventAction { Action = "jump", Pressed = false });
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void JumpTheLane(int jumping) => _ = OnJumpTheLane(jumping);

    // Nello stesso prato: un salto da fermo, uno camminando verso est e, tornando, due di corsa, il secondo chiesto un attimo prima
    // di toccare terra.
    private async Task OnJumpTheLane(int jumping)
    {
        const int jumps = 4;
        if (Multiplayer.GetUniqueId() == jumping)
        {
            var camera = (ThirdPersonCamera)GetViewport().GetCamera3D();
            var report = await WalkTo((-4f, 3f), (-5f, 9f));
            if (report is null)
            {
                camera.SetLook(-Mathf.Pi / 2f, 0f);
                await Delay(0.8);
                _corrected = false;
                var first = LocalPlayer.Jumps;
                Jump();
                await Delay(1.4);
                SetInput(new CoreVector2(0, -1));
                await Delay(0.2);
                Jump();
                await Delay(0.9);
                report = await WalkTo((9f, 9f));
                camera.SetLook(Mathf.Pi / 2f, 0f);
                SetInput(new CoreVector2(0, -1));
                SetAction(RunAction, true);
                await Delay(0.3);
                Jump();
                await Delay(0.7);
                Jump();
                await Delay(0.6);
                SetAction(RunAction, false);
                SetInput(CoreVector2.Zero);
                await Delay(0.5);
                report ??= await WalkTo((4f, 9f));
                await Delay(1.0);
                var made = (byte)(LocalPlayer.Jumps - first);
                report ??= _corrected || LocalPlayer.IsAirborne || made != jumps ? $"corretto {_corrected}, per aria {LocalPlayer.IsAirborne}, {made} salti" : "ok";
            }

            Log($"salto: {report}");
            RpcId(HostPeer, MethodName.ReportCheat, report);
            return;
        }

        // L'altezza si misura sugli stati arrivati; la polvere e il piegarsi atterrando su ciò che si vede, ai primi due salti, da fermo e camminando.
        var avatar = (PlayerAvatar)Match.Avatars[jumping];
        var (history, effects) = (MatchSync.BodyOf(avatar).History, avatar.GetNode<RunEffects>("RunEffects"));
        var count = avatar.Jumps;
        var (top, air, leap, land, dust) = (0f, 0f, 0f, 0f, 0);
        var ended = await WaitUntil(
            () =>
            {
                var (motion, made) = (avatar.Animator.Motion!, (byte)(avatar.Jumps - count));
                top = history.Latest is { IsAirborne: true } now ? Math.Max(top, now.Y) : top;
                if (made > 0)
                {
                    (air, land) = (Math.Max(air, motion.AirWeight), Math.Max(land, motion.LandWeight));
                    // Se l'atterraggio visto non arriva a 0,5 (land) la polvere non c'è e va bene così. // La polvere dell'atterraggio c'è solo se la velocità vista in arrivo basta (Touchdown, 0,5): dagli stati a 20 Hz cambia di salto in salto, quindi si guardano i due primi.
                    dust = made <= 2 ? Math.Max(dust, effects.Dust.Count) : dust;
                    leap = made > 2 ? Math.Max(leap, motion.AirWeight * motion.LeapShare) : leap;
                }

                return made == jumps && !avatar.IsAirborne && motion is { AirWeight: 0f, LandWeight: 0f };
            },
            30);
        var what = $"{(byte)(avatar.Jumps - count)} salti, fino a {top:0.00} m; il volo conta {air:0.00}, la falcata {leap:0.00}, l'atterraggio {land:0.00}, {dust} cubetti di polvere";
        // L'atterraggio visto dagli altri è più debole di quello di chi salta (la velocità è lisciata: con la gravità a 20 sono 0,57 per i client e 0,7 per l'ospite);
        // sotto 0,25 (SoftLanding) non ci si piega affatto, e 0,4 sta in mezzo.
        var seen = ended && top is > 1f and < 1.15f && air == 1f && leap > 0.6f && land > 0.4f && (dust > 0 || land < 0.5f) ? "ok" : $"finiti {ended}, {what}";
        Log($"c1 salta, visto da qui: {what}");
        if (Multiplayer.GetUniqueId() == HostPeer)
        {
            _heights[HostPeer] = seen;
        }
        else
        {
            RpcId(HostPeer, MethodName.ReportHeights, seen);
        }
    }

    // Un client truccato: un salto di 3 m; la gravità tolta in cima; o un altro salto dalla cima del primo.
    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private async void JumpAgainstTheRule(string lie)
    {
        var player = LocalPlayer;
        var honest = player.Parameters!;
        await Delay(0.6);
        _corrected = false;
        player.Parameters = lie == TooHigh ? honest with { Jump = honest.Jump with { Height = 3f } } : honest;
        Jump();
        await Delay(honest.Jump.SecondsUp(honest.Gravity));
        var wasHonest = !_corrected;
        if (lie == Hanging)
        {
            player.Parameters = honest with { Gravity = 0.001f };
        }
        else if (lie == Twice)
        {
            // Il personaggio vero non lo fa: si passa dalla regola che tiene dentro.
            var rule = (Core.Rules.Characters.Jump)typeof(PlayerController).GetField("_jump", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(player)!;
            rule.Start(rule.Across, honest);
        }

        await WaitUntil(() => _corrected, 3);
        player.Parameters = honest;
        await Delay(1.5);
        var isRight = _corrected && (wasHonest || lie == TooHigh) && player is { IsAirborne: false, GlobalPosition.Y: < 0.05f };
        RpcId(HostPeer, MethodName.ReportCheat, isRight ? "ok" : $"corretto {_corrected}, fin lì onesto {wasHonest}, finito in {player.GlobalPosition}");
    }

    // Verso est, dove l'ospite ha un muro che il client non vede: il muro comincia a x 2,5. Da accovacciato, o di corsa con una scivolata, un
    // dash o un salto cominciati da x 0.
    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private async void WallAgainstTheRule(string how)
    {
        var (player, camera) = (LocalPlayer, (ThirdPersonCamera)GetViewport().GetCamera3D());
        var report = await WalkTo((-4f, 3f), (-5f, 9f));
        if (report is null && how != "start")
        {
            camera.SetLook(-Mathf.Pi / 2f, 0f);
            await Delay(0.8);
            _corrected = false;
            if (how == "low")
            {
                ToggleCrouch();
                await Delay(0.6);
            }

            SetInput(new CoreVector2(0, -1));
            SetAction(RunAction, how != "low");
            if (how != "low")
            {
                await WaitUntil(() => player.GlobalPosition.X > -0.5f || _corrected, 4);
                if (how == "slide")
                {
                    ToggleCrouch();
                }
                else if (how == "dash")
                {
                    Dash();
                }
                else
                {
                    Jump();
                }
            }

            await WaitUntil(() => _corrected, 5);
            SetAction(RunAction, false);
            SetInput(CoreVector2.Zero);
            await Delay(1.2);
            if (player.IsLow)
            {
                ToggleCrouch();
            }

            await Delay(0.4);
            report = _corrected ? "ok" : $"mai corretto, finito in {player.GlobalPosition}";
        }

        RpcId(HostPeer, MethodName.ReportCheat, report ?? "ok");
    }

    // In piedi verso la trave, che qui non c'è; o accovacciato, coi parametri cambiati, a 8 m/s.
    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private async void CrouchAgainstTheRule(bool stands)
    {
        var (player, camera) = (LocalPlayer, (ThirdPersonCamera)GetViewport().GetCamera3D());
        var honest = player.Parameters!;
        if (!stands)
        {
            ToggleCrouch();
            await Delay(1.0);
            player.Parameters = honest with { CrouchSpeed = 8f };
        }

        camera.SetLook(Mathf.Pi / 2f, 0f);
        await Delay(0.4);
        _corrected = false;
        SetInput(new CoreVector2(0, -1));
        await WaitUntil(() => _corrected, 1.5);
        SetInput(CoreVector2.Zero);
        player.Parameters = honest;
        if (!stands)
        {
            ToggleCrouch();
        }

        await Delay(0.5);
        RpcId(HostPeer, MethodName.ReportCheat, _corrected ? "ok" : $"mai corretto, finito in {player.GlobalPosition}");
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private async void Fly()
    {
        var player = LocalPlayer;
        var rest = player.GlobalPosition;
        var start = WallMsec();
        _corrected = false;
        await WaitUntil(
            () =>
            {
                player.GlobalPosition = rest + new Vector3(0, (WallMsec() - start) * 0.002f, 0);
                return _corrected;
            },
            3);
        await Delay(1.5);
        var back = player.GlobalPosition.DistanceTo(rest);
        RpcId(HostPeer, MethodName.ReportCheat, _corrected && back < 0.3f ? "ok" : $"corretto {_corrected}, a {back:0.00} m da prima");
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ReportHeights(string seen) => _heights[Multiplayer.GetRemoteSenderId()] = seen;

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ReportCheat(string report) => _cheatReport = report;

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void RequestDigest(long at)
    {
        var match = Match;
        var entries = new List<string>();
        foreach (var (peer, avatar) in match.Avatars)
        {
            entries.Add(Entry($"A{peer}", MatchSync.BodyOf(avatar).History.LatestAtOrBefore(at)));
        }

        foreach (var (id, entity) in Compared(match))
        {
            entries.Add(Entry($"E{id}", MatchSync.BodyOf(entity).History.LatestAtOrBefore(at)));
        }

        foreach (var (id, winner) in _pickups)
        {
            entries.Add(string.Create(CultureInfo.InvariantCulture, $"P{id}|{winner}"));
        }

        foreach (var id in _everSeen)
        {
            entries.Add(string.Create(CultureInfo.InvariantCulture, $"S{id}"));
        }

        RpcId(HostPeer, MethodName.ReportDigest, entries.ToArray());
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ReportDigest(string[] entries) => _digests[Multiplayer.GetRemoteSenderId()] = [.. entries];

    private static string Entry(string key, BodyState? state) => state is { } s
        ? string.Create(CultureInfo.InvariantCulture, $"{key}|{s.Stamp}|{s.X:R}|{s.Y:R}|{s.Z:R}|{s.Yaw:R}|{(s.IsLow ? 1 : 0)}|{(int)s.Impulse}|{(s.IsAirborne ? 1 : 0)}|{s.Jumps}|{(s.IsDrawn ? 1 : 0)}")
        : $"{key}|-";

    // ---------------------------------------------------------------- comuni

    private static long WallMsec() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

    private static void CreateCampaign()
    {
        var content = GameComposition.Compose(new GodotContentSource("res://dati")).Value.Content;
        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        if (store.List().Count == 0)
        {
            store.Create(Guid.NewGuid(), CampaignName, "test", DateTimeOffset.Now);
        }
    }

    private void Finish(int code)
    {
        if (_finished)
        {
            return;
        }

        _finished = true;
        SetWalking(false);
        Callable.From(() =>
        {
            _main?.Session.Leave();
            Log($"uscita col codice {code}");
            GameExit.Quit(GetTree(), code);
        }).CallDeferred();
    }

    private void Check(bool ok, string message)
    {
        Log((ok ? "OK " : "FALLITO ") + message);
        if (!ok)
        {
            _failures++;
        }
    }

    private void Log(string message)
    {
        var line = $"{Tag} {_role}: {message}";
        _results.Add(line);
        GD.Print(line);
    }

    private async Task<bool> WaitUntil(Func<bool> condition, double timeoutSec)
    {
        var deadline = Time.GetTicksMsec() + (ulong)(timeoutSec * 1000);
        while (!condition())
        {
            if (_finished || Time.GetTicksMsec() > deadline)
            {
                return false;
            }

            await NextFrame();
        }

        return true;
    }

    private async Task NextFrame() => await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);

    private async Task Delay(double seconds) =>
        await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);

    private static void WriteAtomically(string path, string content)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        StepFiles.WriteAtomically(path, content);
    }

    /// <summary>Un'attesa dei flussi è scaduta: la prova finisce con questa sola riga.</summary>
    private sealed class StreamWaitException(string message) : Exception(message);
}
