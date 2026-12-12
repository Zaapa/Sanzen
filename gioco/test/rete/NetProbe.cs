using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Net.Protocol;
using Sanzen.Net;
using GameVersion = Sanzen.Core.Common.GameVersion;

namespace Sanzen.Tests.Net;

/// <summary>
/// Prova tecnica della rete (T-059, ARCHITETTURA §6.7). Lo stesso nodo fa l'ospite o il client
/// secondo <c>--role</c>; si lancia solo con strumenti/test-net, che avvia un ospite e quattro client
/// headless su 127.0.0.1. L'ospite conduce la prova e chiude col codice dell'esito (0 riuscita,
/// 1 controlli falliti, 2 errore o tempo scaduto); un client chiude con 0 se l'esito del suo
/// ingresso e' quello atteso (<c>--expect</c>).
/// E' una prova, non il modulo di rete del gioco: le RPC qui servono a misurare. Il codice d'invito,
/// l'ingresso e il suo controllo sono quelli del gioco (Sanzen.Core/Net/Protocol, T-009), come
/// l'apertura della porta (gioco/src/Net).
/// </summary>
public partial class NetProbe : Node
{
    private const string Tag = "[test-net]";
    private const float LocationSpacing = 2000f;
    private static readonly string[] LocationNames = ["A", "B"];

    private readonly ENetMultiplayerPeer _peer = new();
    private readonly Dictionary<string, Node3D> _locations = new(StringComparer.Ordinal);
    private readonly Dictionary<string, MultiplayerSpawner> _spawners = new(StringComparer.Ordinal);
    private readonly List<string> _results = [];
    private ProbeOptions _options = null!;
    private SceneMultiplayer _multiplayer = null!;
    private string _role = "?";
    private ulong _deadlineMsec;
    private int _failures;
    private bool _finished;

    // Ospite
    private readonly Dictionary<int, ProbeJoin> _accepted = [];
    private readonly Dictionary<int, ProbeJoin> _joined = [];
    private readonly Dictionary<int, string> _peerLocation = [];
    private readonly List<(string Name, string Reason)> _rejections = [];
    private readonly Dictionary<int, SeenReport> _reports = [];
    private IPortOpener? _portOpener;
    private int _port;
    private int _querySeq;
    private int _pingPeer;
    private int _pingSeq;
    private int _pongSeq = -1;
    private ulong _pongUsec;

    // Client
    private readonly HashSet<string> _everSeen = new(StringComparer.Ordinal);
    private string _expect = "join";
    private bool _endReceived;

    public override async void _Ready()
    {
        try
        {
            _options = new ProbeOptions(OS.GetCmdlineUserArgs());
            Engine.MaxFps = _options.GetInt("fps", 60);
            _deadlineMsec = Time.GetTicksMsec() + (ulong)(_options.GetInt("timeout", 90) * 1000);
            _multiplayer = (SceneMultiplayer)Multiplayer;
            _role = _options.Require("role");
            BuildWorld();
            switch (_role)
            {
                case "host":
                    await RunHost();
                    break;
                case "client":
                    StartClient();
                    break;
                default:
                    throw new ArgumentException($"--role sconosciuto: {_role}");
            }
        }
        catch (Exception e)
        {
            Log($"ERRORE: {e.Message}");
            GD.PrintErr(e.ToString());
            Finish(2);
        }
    }

    public override void _Process(double delta)
    {
        if (!_finished && Time.GetTicksMsec() > _deadlineMsec)
        {
            Log("tempo scaduto");
            Finish(2);
        }
    }

    // ---------------------------------------------------------------- mondo condiviso

    /// <summary>
    /// World con i luoghi A e B, spostati di 2000 m sull'asse X (§6.4), ognuno col suo
    /// MultiplayerSpawner che fa nascere le entita' con la stessa funzione su ospite e client.
    /// </summary>
    private void BuildWorld()
    {
        var world = new Node3D { Name = "World" };
        AddChild(world);
        for (var i = 0; i < LocationNames.Length; i++)
        {
            var name = LocationNames[i];
            var location = new Node3D { Name = name, Position = new Vector3(i * LocationSpacing, 0, 0) };
            world.AddChild(location);
            var spawner = new MultiplayerSpawner
            {
                Name = "Spawner",
                SpawnPath = new NodePath(".."),
                SpawnFunction = Callable.From<Variant, Node>(SpawnEntity),
            };
            location.AddChild(spawner);
            location.ChildEnteredTree += node =>
            {
                if (node is not MultiplayerSpawner)
                {
                    _everSeen.Add($"{name}/{node.Name}");
                }
            };
            _locations[name] = location;
            _spawners[name] = spawner;
        }
    }

    /// <summary>
    /// Un'entita': un Node3D con un MultiplayerSynchronizer che replica la posizione. Il filtro di
    /// visibilita' (usato solo dall'ospite) la rende visibile ai peer che stanno nel suo luogo.
    /// </summary>
    private Node SpawnEntity(Variant data)
    {
        var parts = data.AsString().Split('|');
        var location = parts[1];
        var entity = new Node3D
        {
            Name = parts[0],
            Position = new Vector3(float.Parse(parts[2], CultureInfo.InvariantCulture), 0, 0),
        };
        var config = new SceneReplicationConfig();
        var position = new NodePath(".:position");
        config.AddProperty(position);
        config.PropertySetSpawn(position, true);
        config.PropertySetReplicationMode(position, SceneReplicationConfig.ReplicationMode.Always);
        var sync = new MultiplayerSynchronizer
        {
            Name = "Sync",
            RootPath = new NodePath(".."),
            ReplicationConfig = config,
        };
        sync.AddVisibilityFilter(Callable.From<int, bool>(peer => IsPeerIn(peer, location)));
        entity.AddChild(sync);
        return entity;
    }

    private bool IsPeerIn(int peer, string location) =>
        _peerLocation.TryGetValue(peer, out var where) && where == location;

    // ---------------------------------------------------------------- ospite

    private async Task RunHost()
    {
        _port = _options.RequireInt("port");
        var bind = _options.Get("bind", "127.0.0.1");
        var bindAddress = IPAddress.Parse(bind);
        if (!IPAddress.IsLoopback(bindAddress))
        {
            throw new ArgumentException($"la prova ascolta solo sul loopback, non su {bind}");
        }

        var protocol = _options.RequireInt("protocol");
        var contentHash = _options.Require("content-hash");
        var identity = new HostIdentity(GameVersion.Current, protocol, contentHash);
        var expectedJoined = _options.GetInt("expect-joined", 2);
        var expectedRejections = _options.Get("expect-rejections", "").Split(',', StringSplitOptions.RemoveEmptyEntries);
        Log($"Godot {Engine.GetVersionInfo()["string"]}, .NET {System.Environment.Version}, protocolVersion {protocol}, contentHash {contentHash}");

        // 1. Apertura della porta col router: l'esito si scrive, un fallimento non ferma la prova.
        _portOpener = _options.Get("upnp", "finto-ko") switch
        {
            "finto-ok" => new FakePortOpener(true, "203.0.113.7"),
            "finto-ko" => new FakePortOpener(false, string.Empty),
            "vero" => new UpnpPortOpener(),
            var other => throw new ArgumentException($"--upnp sconosciuto: {other}"),
        };
        var opened = _portOpener.Open(_port, System.Threading.CancellationToken.None);
        Log($"UPnP: {(opened.Success ? "riuscito" : "fallito")} - {opened.Detail}" +
            (opened.PublicAddress is null ? string.Empty : $" (indirizzo pubblico {opened.PublicAddress})"));

        // 2. Ascolto su loopback e ingresso con l'autenticazione di SceneMultiplayer.
        _multiplayer.AuthCallback = Callable.From<int, byte[]>((id, data) => OnHostAuth(id, data, identity));
        _multiplayer.AuthTimeout = 5;
        _multiplayer.PeerAuthenticationFailed += id => Log($"peer {id}: autenticazione non completata, scollegato");
        _multiplayer.PeerConnected += OnHostPeerConnected;
        _multiplayer.PeerDisconnected += id =>
        {
            _joined.Remove((int)id);
            _peerLocation.Remove((int)id);
        };
        _peer.SetBindIP(bind);
        var error = _peer.CreateServer(_port, 8);
        if (error != Error.Ok)
        {
            throw new InvalidOperationException($"CreateServer su {bind}:{_port}: {error}");
        }

        _multiplayer.MultiplayerPeer = _peer;
        Log($"ospite in ascolto su {bind}:{_port} (UDP)");

        // 3. Codice d'invito, verificato decodificandolo, poi scritto per lo script.
        var publicAddress = opened.Success && IPAddress.TryParse(opened.PublicAddress, out var parsed) ? parsed : null;
        var invite = new InviteCode(publicAddress, bindAddress, _port).Encode();
        var decoded = InviteCode.TryDecode(invite, out var back);
        Check(decoded && back!.LocalAddress.Equals(bindAddress) && back.Port == _port
              && Equals(back.PublicAddress, publicAddress),
            decoded
                ? $"codice d'invito {invite}: decodificato da' {back!.LocalAddress}:{back.Port}, pubblico {back.PublicAddress?.ToString() ?? "assente"} (ascolto su {bind}:{_port})"
                : $"codice d'invito {invite} non decodificabile");
        WriteAtomically(_options.Require("invite-file"), invite);

        // 4. Ingressi: i giocatori attesi accolti, i rifiuti coi loro motivi.
        var arrived = await WaitUntil(() => _joined.Count >= expectedJoined && _rejections.Count >= expectedRejections.Length, 45);
        await Delay(1.5);
        var peers = _multiplayer.GetPeers();
        Check(arrived && _joined.Count == expectedJoined && peers.Length == expectedJoined,
            $"giocatori collegati: {_joined.Count} ({string.Join(", ", _joined.Values.Select(j => $"{j.Request.DisplayName} in {j.Location}"))}); peer della MultiplayerAPI: {peers.Length}");
        var reasons = _rejections.Select(r => r.Reason).Order(StringComparer.Ordinal);
        Check(reasons.SequenceEqual(expectedRejections.Order(StringComparer.Ordinal)),
            $"rifiuti: {(_rejections.Count == 0 ? "nessuno" : string.Join(", ", _rejections.Select(r => $"{r.Name} «{ProbeJoin.ReasonText(r.Reason)}»")))}");
        Check(_rejections.All(r => _joined.Values.All(j => j.Request.DisplayName != r.Name)), "nessun client rifiutato e' fra i collegati");

        var inA = _joined.Where(j => j.Value.Location == "A").Select(j => j.Key).FirstOrDefault();
        var inB = _joined.Where(j => j.Value.Location == "B").Select(j => j.Key).FirstOrDefault();
        if (inA != 0 && inB != 0)
        {
            await RunLocationScenario(inA, inB);
            foreach (var peer in new[] { inA, inB })
            {
                await MeasureLatency(peer, _options.GetInt("pings", 120));
            }
        }
        else
        {
            Check(false, "manca un client nel luogo A o nel luogo B: repliche e latenza non provate");
        }

        Rpc(MethodName.EndProbe);
        await Delay(0.5);
        Log(_failures == 0 ? "RIUSCITA: tutti i controlli passati" : $"FALLITA: {_failures} controlli falliti");
        var resultsFile = _options.Get("results-file", string.Empty);
        if (resultsFile.Length > 0)
        {
            WriteAtomically(resultsFile, string.Join('\n', _results) + "\n");
        }

        Finish(_failures == 0 ? 0 : 1);
    }

    private void OnHostAuth(int id, byte[] data, HostIdentity identity)
    {
        var join = ProbeJoin.FromBytes(data);
        var rejection = JoinPolicy.Check(join?.Request, identity, 1 + _accepted.Count + _joined.Count);
        _multiplayer.SendAuth(id, JoinReply.For(rejection).ToBytes());
        if (rejection is null)
        {
            _accepted[id] = join!;
            _peerLocation[id] = join!.Location;
            _multiplayer.CompleteAuth(id);
            return;
        }

        var name = join?.Request.DisplayName ?? "?";
        var code = rejection.Value.Code();
        _rejections.Add((name, code));
        Log($"ingresso rifiutato: {name} (peer {id}) «{ProbeJoin.ReasonText(code)}»");
        _ = DisconnectLater(id);
    }

    private void OnHostPeerConnected(long id)
    {
        if (_accepted.Remove((int)id, out var request))
        {
            _joined[(int)id] = request;
            Log($"ingresso accolto: {request.Request.DisplayName} (peer {id}) nel luogo {request.Location}; collegati {_joined.Count}");
        }
    }

    /// <summary>Il client rifiutato chiude da se' quando legge il motivo; se non lo fa, lo chiude l'ospite.</summary>
    private async Task DisconnectLater(int id)
    {
        await Delay(1.0);
        if (_multiplayer.GetAuthenticatingPeers().Contains(id))
        {
            _multiplayer.DisconnectPeer(id);
        }
    }

    private async Task RunLocationScenario(int inA, int inB)
    {
        var c1 = _joined[inA].Request.DisplayName;
        var c2 = _joined[inB].Request.DisplayName;

        SpawnAt("A", "A_1", 1);
        SpawnAt("B", "B_1", 1);
        await Delay(0.5);
        await ExpectSeen(inA, $"{c1} (luogo A) dopo la nascita di A_1 e B_1", ["A/A_1"]);
        await ExpectSeen(inB, $"{c2} (luogo B) dopo la nascita di A_1 e B_1", ["B/B_1"]);

        SpawnAt("A", "A_2", 3);
        await Delay(0.5);
        await ExpectSeen(inA, $"{c1} dopo la nascita di A_2", ["A/A_1", "A/A_2"]);
        await ExpectSeen(inB, $"{c2} dopo la nascita di A_2", ["B/B_1"]);

        _locations["A"].GetNode<Node3D>("A_2").Position = new Vector3(7, 0, 0);
        await ExpectSeen(inA, $"{c1} riceve la posizione nuova di A_2 (x=7)", ["A/A_1", "A/A_2"], "A/A_2=7");

        _locations["A"].GetNode("A_1").QueueFree();
        await Delay(0.5);
        await ExpectSeen(inA, $"{c1} dopo la sparizione di A_1", ["A/A_2"]);
        await ExpectSeen(inB, $"{c2} dopo la sparizione di A_1", ["B/B_1"]);
        var everB = _reports[inB].Ever;
        Check(!everB.Any(e => e.StartsWith("A/", StringComparison.Ordinal)),
            $"{c2} non ha mai ricevuto entita' di A mentre era in B (ricevute: {string.Join(", ", everB)})");

        // Il client 2 passa da B ad A.
        _peerLocation[inB] = "A";
        RefreshVisibility();
        await Delay(0.5);
        await ExpectSeen(inB, $"{c2} passato in A: riceve A_2 e perde B_1", ["A/A_2"]);
        SpawnAt("B", "B_2", 2);
        SpawnAt("A", "A_3", 4);
        await Delay(0.5);
        await ExpectSeen(inB, $"{c2} in A dopo la nascita di B_2 e A_3", ["A/A_2", "A/A_3"]);
        await ExpectSeen(inA, $"{c1} in A dopo la nascita di B_2 e A_3", ["A/A_2", "A/A_3"]);
        var everA = _reports[inA].Ever;
        Check(!everA.Any(e => e.StartsWith("B/", StringComparison.Ordinal)),
            $"{c1} non ha mai ricevuto entita' di B (ricevute: {string.Join(", ", everA)})");
        everB = _reports[inB].Ever;
        Check(!everB.Contains("A/A_1") && !everB.Contains("B/B_2"),
            $"{c2} non ha mai ricevuto A_1 (nata e tolta in A mentre era in B) ne' B_2 (nata in B dopo che e' uscito)");
    }

    private void SpawnAt(string location, string name, float x) =>
        _spawners[location].Spawn($"{name}|{location}|{x.ToString(CultureInfo.InvariantCulture)}");

    private void RefreshVisibility()
    {
        foreach (var location in _locations.Values)
        {
            foreach (var child in location.GetChildren())
            {
                child.GetNodeOrNull<MultiplayerSynchronizer>("Sync")?.UpdateVisibility(0);
            }
        }
    }

    private async Task ExpectSeen(int peer, string label, string[] expected, string? mustContain = null)
    {
        var wanted = expected.Order(StringComparer.Ordinal).ToArray();
        var deadline = Time.GetTicksMsec() + 5000;
        SeenReport? last = null;
        var ok = false;
        while (!ok && Time.GetTicksMsec() < deadline)
        {
            var seq = ++_querySeq;
            RpcId(peer, MethodName.QuerySeen, seq);
            await WaitUntil(() => _reports.TryGetValue(peer, out var r) && r.Seq == seq, 2);
            if (_reports.TryGetValue(peer, out last) && last.Seq == seq)
            {
                var names = last.Current.Select(e => e.Split('=')[0]).Order(StringComparer.Ordinal);
                ok = names.SequenceEqual(wanted) && (mustContain is null || last.Current.Contains(mustContain));
            }

            if (!ok)
            {
                await Delay(0.1);
            }
        }

        Check(ok, $"{label}: atteso [{string.Join(", ", wanted)}], visto [{string.Join(", ", last?.Current ?? [])}]");
    }

    private async Task MeasureLatency(int peer, int count)
    {
        var samples = new List<double>(count);
        for (var i = 0; i < count; i++)
        {
            var seq = ++_pingSeq;
            _pingPeer = peer;
            var sent = Time.GetTicksUsec();
            RpcId(peer, MethodName.Ping, seq);
            if (await WaitUntil(() => _pongSeq == seq, 2))
            {
                samples.Add((_pongUsec - sent) / 1000.0);
            }
        }

        var name = _joined.TryGetValue(peer, out var j) ? j.Request.DisplayName : peer.ToString(CultureInfo.InvariantCulture);
        Check(samples.Count == count, samples.Count == 0
            ? $"latenza {name}: nessuna risposta"
            : string.Create(CultureInfo.InvariantCulture,
                $"latenza ospite-{name} (RPC affidabile, {Engine.MaxFps} fps): {samples.Count}/{count} scambi, media {samples.Average():0.0} ms, massimo {samples.Max():0.0} ms, minimo {samples.Min():0.0} ms"));
    }

    // ---------------------------------------------------------------- client

    private void StartClient()
    {
        var name = _options.Require("name");
        _expect = _options.Get("expect", "join");
        var request = new ProbeJoin(
            new JoinRequest(GameVersion.Current, _options.RequireInt("protocol"), _options.Require("content-hash"), Guid.NewGuid(), name),
            _options.Get("location", "A"));
        var (address, port) = ResolveTarget();
        if (!IPAddress.IsLoopback(address))
        {
            throw new ArgumentException($"la prova si collega solo al loopback, non a {address}");
        }

        _role = $"client {name}";
        _multiplayer.AuthCallback = Callable.From<int, byte[]>(OnClientAuth);
        _multiplayer.PeerAuthenticating += id => _multiplayer.SendAuth((int)id, request.ToBytes());
        _multiplayer.ConnectedToServer += () => Log("collegato all'ospite (ingresso completato)");
        _multiplayer.ConnectionFailed += () =>
        {
            Log("collegamento fallito");
            Finish(1);
        };
        _multiplayer.ServerDisconnected += () =>
        {
            Log("l'ospite ha chiuso il collegamento");
            Finish(_endReceived && _expect == "join" ? 0 : 1);
        };
        _peer.SetBindIP("127.0.0.1");
        var error = _peer.CreateClient(address.ToString(), port, 0, 0, 0, _options.RequireInt("local-port"));
        if (error != Error.Ok)
        {
            throw new InvalidOperationException($"CreateClient verso {address}:{port}: {error}");
        }

        _multiplayer.MultiplayerPeer = _peer;
    }

    private (IPAddress Address, int Port) ResolveTarget()
    {
        var invite = _options.Get("invite", string.Empty);
        if (invite.Length > 0)
        {
            if (!InviteCode.TryDecode(invite, out var code))
            {
                throw new ArgumentException($"codice d'invito non valido: {invite}");
            }

            // In locale si usa l'indirizzo di rete locale; quello pubblico (se c'e') non si tocca.
            Log($"dal codice d'invito {invite}: locale {code!.LocalAddress}:{code.Port}, pubblico {code.PublicAddress?.ToString() ?? "assente"}");
            return (code.LocalAddress, code.Port);
        }

        var written = _options.Require("address");
        if (!IPEndPoint.TryParse(written, out var endpoint) || endpoint.Port == 0)
        {
            throw new ArgumentException($"indirizzo non valido: {written} (atteso ip:porta)");
        }

        Log($"dall'indirizzo scritto a mano {written}");
        return (endpoint.Address, endpoint.Port);
    }

    private void OnClientAuth(int id, byte[] data)
    {
        var reply = JoinReply.FromBytes(data);
        if (reply.IsAccepted)
        {
            _multiplayer.CompleteAuth(id);
            if (_expect != "join")
            {
                Log($"ACCOLTO, ma era atteso il rifiuto {_expect}");
                Finish(1);
            }

            return;
        }

        var reason = reply.Rejection!;
        var asExpected = reason == _expect;
        Log($"rifiutato dall'ospite: «{ProbeJoin.ReasonText(reason)}» ({(asExpected ? "atteso" : $"atteso {_expect}")})");
        Finish(asExpected ? 0 : 1);
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void QuerySeen(int seq)
    {
        var current = new List<string>();
        foreach (var (name, location) in _locations)
        {
            foreach (var child in location.GetChildren())
            {
                if (child is Node3D entity)
                {
                    current.Add(string.Create(CultureInfo.InvariantCulture, $"{name}/{entity.Name}={entity.Position.X:0}"));
                }
            }
        }

        RpcId(1, MethodName.ReportSeen, seq, current.ToArray(), _everSeen.ToArray());
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void ReportSeen(int seq, string[] current, string[] ever)
    {
        var from = _multiplayer.GetRemoteSenderId();
        if (_joined.ContainsKey(from))
        {
            _reports[from] = new SeenReport(seq, current, ever);
        }
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void Ping(int seq) => RpcId(1, MethodName.Pong, seq);

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void Pong(int seq)
    {
        if (_multiplayer.GetRemoteSenderId() == _pingPeer && seq == _pingSeq)
        {
            _pongUsec = Time.GetTicksUsec();
            _pongSeq = seq;
        }
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void EndProbe()
    {
        // Il client aspetta che sia l'ospite a chiudere (l'uscita normale di fine sessione, §6.6).
        Log("fine della prova dall'ospite");
        _endReceived = true;
    }

    // ---------------------------------------------------------------- comuni

    private void Finish(int code)
    {
        if (_finished)
        {
            return;
        }

        _finished = true;
        if (_portOpener is not null)
        {
            Log($"UPnP: {_portOpener.Close(_port)}");
        }

        // Il peer si chiude fuori dal giro di poll della MultiplayerAPI: chiuderlo dentro una sua
        // callback (per esempio quella dell'autenticazione) fa cadere il motore.
        Callable.From(() =>
        {
            _multiplayer.MultiplayerPeer = null;
            _peer.Close();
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

            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        }

        return true;
    }

    private async Task Delay(double seconds) =>
        await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);

    private static void WriteAtomically(string path, string content)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var temporary = path + ".tmp";
        File.WriteAllText(temporary, content);
        File.Move(temporary, path, true);
    }

    private sealed record SeenReport(int Seq, string[] Current, string[] Ever);
}
