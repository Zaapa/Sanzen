using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Save;
using Sanzen.Net;
using Sanzen.Net.Transport;
using Sanzen.UI;

namespace Sanzen.Tests.Net;

/// <summary>
/// La prova a più processi di T-009: ogni processo è una copia del gioco (la scena principale vera, coi
/// suoi dati e la sua cartella dei salvataggi) che usa il menu come la persona. Con <c>--role=host</c>
/// apre una partita salvata da «Ospita» (router finto che fallisce) e scrive il codice d'invito; con
/// <c>--role=client</c> entra da «Unisciti» col codice o con l'indirizzo scritto a mano e controlla di
/// essere entrato, o di essere rimasto nel menu col messaggio atteso. Tutto sul loopback, con le porte
/// date da strumenti/test-sessione, l'unico che la lancia. L'ospite chiude col codice dell'esito.
/// </summary>
public partial class SessionProbe : Node
{
    private const string Tag = "[test-sessione]";
    private const string MainScene = "res://scenes/main.tscn";
    private const string CampaignName = "Prova T-009";

    private readonly List<string> _results = [];
    private ProbeOptions _options = null!;
    private string _role = "?";
    private ulong _deadlineMsec;
    private int _failures;
    private bool _finished;
    private Main? _main;

    public override async void _Ready()
    {
        try
        {
            _options = new ProbeOptions(OS.GetCmdlineUserArgs());
            _deadlineMsec = Time.GetTicksMsec() + (ulong)(_options.GetInt("timeout", 90) * 1000);
            _role = _options.Require("name");
            ReplaceTexts();
            Localization.SetLanguage("it", persist: false);

            var dataDirectory = _options.Get("data-dir", string.Empty);
            IContentSource? source = dataDirectory.Length > 0 ? new DiskContentSource(dataDirectory) : null;
            if (_options.Require("role") == "host")
            {
                CreateCampaign(source);
            }

            _main = GD.Load<PackedScene>(MainScene).Instantiate<Main>();
            _main.ContentSource = source;
            AddChild(_main);
            await NextFrame();
            if (_main.Menu is null || _main.Simulation is null)
            {
                throw new InvalidOperationException("la scena principale non mostra il menu");
            }

            var session = _main.Session;
            var port = _options.RequireInt("port");
            session.Settings = NetworkSettings.Loopback(port, _options.GetInt("local-port", 0));
            session.Transport = new EnetUpnpTransport(() => new FakePortOpener(false, string.Empty));
            session.Identity = session.Identity! with
            {
                GameVersion = _options.Get("game-version", session.Identity.GameVersion),
                ProtocolVersion = _options.GetInt("protocol", session.Identity.ProtocolVersion),
            };
            Log($"gameVersion {session.Identity.GameVersion}, protocolVersion {session.Identity.ProtocolVersion}, contentHash {session.Identity.ContentHash}, memberId {session.MemberId:D}");

            switch (_options.Require("role"))
            {
                case "host":
                    await RunHost(_main);
                    break;
                case "client":
                    await RunClient(_main);
                    break;
                default:
                    throw new ArgumentException("--role sconosciuto");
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

    // ---------------------------------------------------------------- ospite

    private async Task RunHost(Main main)
    {
        var session = main.Session;
        var menu = main.Menu!;
        var screen = menu.HostScreen;
        var expectedJoined = _options.GetInt("expect-joined", 3);
        var expectedRejections = _options.Get("expect-rejections", string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries);
        var rejections = new List<(string Code, Guid? Member)>();
        session.JoinRejected += (rejection, member) => rejections.Add((rejection.Code(), member));
        var statusFile = _options.Require("status-file");
        session.PlayersChanged += () => WriteAtomically(statusFile, session.PlayerCount.ToString(System.Globalization.CultureInfo.InvariantCulture));

        // «Ospita», poi la partita salvata.
        menu.HostButton.EmitSignal(BaseButton.SignalName.Pressed);
        var campaign = screen.Picker.CampaignButtons.FirstOrDefault();
        Check(campaign is not null && campaign.Text.Contains(CampaignName, StringComparison.Ordinal),
            $"«Ospita» mostra la partita salvata ({campaign?.Text ?? "nessuna"})");
        campaign?.EmitSignal(BaseButton.SignalName.Pressed);
        Check(session.State == SessionState.Hosting && screen.Lobby.Visible, $"la partita è aperta (stato {session.State})");
        await WaitUntil(() => session.PortResult is not null, 5);
        Check(screen.PortStatus.Text.Contains("non riuscita", StringComparison.Ordinal) && screen.Guide.Visible
              && screen.Guide.Text.Contains("Tailscale", StringComparison.Ordinal),
            $"col router finto che fallisce, «Ospita» lo dice e indica la guida: «{screen.PortStatus.Text}»");

        var copied = string.Empty;
        screen.CopyToClipboard = text => copied = text;
        screen.CopyButton.EmitSignal(BaseButton.SignalName.Pressed);
        var invite = screen.InviteCode.Text;
        Check(copied == invite && InviteCode.TryDecode(invite, out var decoded) && decoded!.Port == session.Settings.Port,
            $"codice d'invito a schermo {invite}, copiato «{copied}»");
        var campaignFile = CampaignFilePath(session.CampaignId);
        var campaignBefore = FileHash(campaignFile);
        WriteAtomically(statusFile, "1");
        WriteAtomically(_options.Require("invite-file"), invite);

        // Gli ingressi: i giocatori attesi entrano; poi, con la partita piena, i rifiuti nell'ordine dei controlli.
        var full = await WaitUntil(() => session.JoinedPlayers.Count >= expectedJoined, 60);
        var joinedWhenFull = session.JoinedPlayers.Select(seat => seat.MemberId).Order().ToArray();
        Check(full, $"entrati {session.JoinedPlayers.Count} client su {expectedJoined}");
        await WaitUntil(() => rejections.Count >= expectedRejections.Length, 60);
        await Delay(1.5);

        foreach (var seat in session.JoinedPlayers)
        {
            Log($"entrato: peer {seat.PeerId}, memberId {seat.MemberId:D}");
        }

        foreach (var (code, member) in rejections)
        {
            Log($"rifiutato: «{ProbeJoin.ReasonText(code)}» ({code}), memberId {member?.ToString("D") ?? "illeggibile"}");
        }

        var peers = main.Multiplayer.GetPeers();
        Check(session.JoinedPlayers.Count == expectedJoined && peers.Length == expectedJoined && session.PlayerCount == expectedJoined + 1,
            $"giocatori {session.PlayerCount} (ospite e {session.JoinedPlayers.Count} client), peer della MultiplayerAPI {peers.Length}");
        Check(screen.Players.Text == $"Giocatori: {expectedJoined + 1}/{NetProtocol.MaxPlayers}", $"a schermo «{screen.Players.Text}»");
        var codes = rejections.Select(r => r.Code).Order(StringComparer.Ordinal);
        Check(codes.SequenceEqual(expectedRejections.Order(StringComparer.Ordinal), StringComparer.Ordinal),
            $"rifiuti: {string.Join(", ", rejections.Select(r => ProbeJoin.ReasonText(r.Code)))}; attesi: {string.Join(", ", expectedRejections.Select(ProbeJoin.ReasonText))}");
        Check(session.JoinedPlayers.Select(seat => seat.MemberId).Order().SequenceEqual(joinedWhenFull)
              && rejections.All(r => r.Member is null || !joinedWhenFull.Contains(r.Member.Value)),
            "i rifiutati non cambiano i giocatori della partita");
        Check(campaignBefore is not null && campaignBefore == FileHash(campaignFile), "il salvataggio della partita ospitata non è cambiato");

        // L'ospite entra a giocare con gli altri dentro (la sincronizzazione è di T-010).
        screen.PlayButton.EmitSignal(BaseButton.SignalName.Pressed);
        await NextFrame();
        Check(main.Menu is null && main.World.GetChildCount() == 1 && session.State == SessionState.Hosting,
            "«Entra in partita»: l'ospite è nella scena di prova e la partita resta aperta");

        Log(_failures == 0 ? "RIUSCITA: tutti i controlli passati" : $"FALLITA: {_failures} controlli falliti");
        var resultsFile = _options.Get("results-file", string.Empty);
        if (resultsFile.Length > 0)
        {
            WriteAtomically(resultsFile, string.Join('\n', _results) + "\n");
        }

        // L'ospite chiude la partita: i client se ne accorgono e chiudono.
        session.Leave();
        await Delay(1.0);
        Finish(_failures == 0 ? 0 : 1);
    }

    // ---------------------------------------------------------------- client

    private async Task RunClient(Main main)
    {
        var session = main.Session;
        var menu = main.Menu!;
        var screen = menu.JoinScreen;
        var expect = _options.Get("expect", "join");
        var hostLeft = false;
        session.HostLeft += () => hostLeft = true;
        var label = _options.Get("expect-join-label", string.Empty);
        if (label.Length > 0)
        {
            Check(menu.JoinButton.Atr(menu.JoinButton.Text) == label,
                $"questa copia ha i testi cambiati: la voce del menu è «{menu.JoinButton.Atr(menu.JoinButton.Text)}»");
        }

        // «Unisciti», il codice o l'indirizzo nel campo, poi il pulsante.
        menu.JoinButton.EmitSignal(BaseButton.SignalName.Pressed);
        var target = _options.Require("target");
        screen.Address.Text = target;
        screen.JoinButton.EmitSignal(BaseButton.SignalName.Pressed);
        Log($"«Unisciti» con «{target}»");
        await WaitUntil(() => session.State is SessionState.Joined or SessionState.Idle, 60);

        if (expect == "join")
        {
            Check(session.State == SessionState.Joined && main.Menu is null && main.World.GetChildCount() == 1
                  && main.Multiplayer.GetUniqueId() != 1 && main.Multiplayer.GetPeers().Contains(1),
                $"entrato nella partita dell'ospite (stato {session.State}, scena di prova {(main.World.GetChildCount() == 1 ? "aperta" : "no")}, messaggio «{(main.Menu is null ? string.Empty : screen.Status.Text)}»)");
            if (_failures == 0)
            {
                await WaitUntil(() => hostLeft, 120);
                Check(hostLeft, "l'ospite ha chiuso la partita");
            }
        }
        else
        {
            var reason = ProbeJoin.ReasonText(expect);
            Check(session.State == SessionState.Idle && main.Menu is not null && screen.Visible && main.World.GetChildCount() == 0
                  && screen.Status.Text.Contains(reason, StringComparison.Ordinal) && main.Multiplayer.GetPeers().Length == 0,
                $"rifiutato, resta nel menu col messaggio «{screen.Status.Text}» (atteso «{reason}»)");
        }

        Finish(_failures == 0 ? 0 : 1);
    }

    // ---------------------------------------------------------------- comuni

    /// <summary>Questa copia del gioco ha la sua tabella dei testi, se la prova gliene dà una.</summary>
    private void ReplaceTexts()
    {
        var path = _options.Get("texts-file", string.Empty);
        if (path.Length == 0)
        {
            return;
        }

        var table = TranslationTable.Parse(File.ReadAllText(path)).Value;
        TranslationServer.Clear();
        foreach (var language in Languages.Supported)
        {
            var translation = new Translation { Locale = language };
            foreach (var (key, text) in table.TextsOf(language))
            {
                translation.AddMessage(key, text);
            }

            TranslationServer.AddTranslation(translation);
        }

        Log($"testi da {Path.GetFileName(path)}");
    }

    private static void CreateCampaign(IContentSource? source)
    {
        var content = GameComposition.Compose(source ?? new GodotContentSource("res://dati")).Value.Content;
        var store = new CampaignStore(SaveLocation.OpenStorage(), content);
        if (store.List().Count == 0)
        {
            store.Create(Guid.NewGuid(), CampaignName, "test", DateTimeOffset.Now);
        }
    }

    private static string CampaignFilePath(Guid? campaignId) => Path.Combine(
        SaveLocation.ResolveRoot(), CampaignStore.CampaignsDirectory, campaignId?.ToString("D") ?? "?", CampaignStore.CampaignFile);

    private static string? FileHash(string path) =>
        File.Exists(path) ? Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))) : null;

    private void Finish(int code)
    {
        if (_finished)
        {
            return;
        }

        _finished = true;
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

        var temporary = path + ".tmp";
        File.WriteAllText(temporary, content);
        File.Move(temporary, path, true);
    }
}
