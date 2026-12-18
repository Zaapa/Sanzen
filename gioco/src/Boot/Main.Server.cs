using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using Godot;
using Sanzen.Core.Common;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Net.Relay;
using Sanzen.Core.Save;
using Sanzen.Gameplay;
using Sanzen.Net;
using Sanzen.Net.Transport;
using Sanzen.World;
using GameVersion = Sanzen.Core.Common.GameVersion;

namespace Sanzen.Boot;

/// <summary>
/// La modalità server (docs/proposte/SERVER_DEDICATO.md §2-§5, SNZ-292; la prova tecnica era SNZ-291): con <c>--server</c> dopo
/// <c>--</c> la scena principale non mostra il menu. Legge <c>server.json</c> nella cartella del server (<see cref="ServerOptions"/>,
/// <see cref="ServerConfig"/>), prende la sua partita o ne crea una nuova senza personaggi, la apre come l'ospite di oggi, solo sul
/// relay e mai con una porta sul router, ed entra nella scena senza personaggio proprio. In più dell'ospite di oggi:
/// <list type="bullet">
/// <item>i 4 posti sono dei client, e con <c>acceptNewMembers</c> falso entra solo chi è già membro della partita (§4.2);</item>
/// <item>salva ogni <c>autosaveMinutes</c> con una copia di riserva, quando esce l'ultimo giocatore e allo spegnimento, anche col segnale
/// di sistema (SIGTERM, Ctrl+C), dopo aver detto ai client che si ferma (§3, §6.6);</item>
/// <item>senza giocatori il mondo è fermo: la scena non fa passi, quindi tempo, nemici e reset non vanno avanti (§5, D-85);</item>
/// <item>il codice d'invito intero va in <see cref="ServerOptions.InviteFileName"/>, leggibile solo dal suo utente; nel registro mai
/// la chiave, il segreto, il codice, un <c>memberId</c> intero né il contenuto dei salvataggi (L-1).</item>
/// </list>
/// </summary>
public partial class Main
{
    private const string ServerTag = "[Sanzen] server:";
    private const double ServerTickSeconds = 0.25;
    private const double StopNoticeSeconds = 1.0;
    private const double EnrolmentReminderSeconds = 3600;

    private ServerOptions? _server;
    private ServerConfig? _serverConfig;
    private PosixSignalRegistration[] _serverSignals = [];
    private int _serverStopSignal;
    private int _serverStopRequested;
    private bool _serverStopping;
    private bool _serverStopped;
    private bool _worldPaused;
    private double _sinceAutosave;
    private double _sinceEnrolmentReminder;
    private int _backedUpRevision = -1;

    /// <summary>Se questo processo è il server dedicato (<c>--server</c>).</summary>
    public bool IsServer => _server is not null;

    private void StartServer()
    {
        var (options, error) = ServerOptions.Parse(OS.GetCmdlineUserArgs());
        if (options is null)
        {
            StopServer($"argomenti non validi: {error}");
            return;
        }

        var config = ReadServerConfig(options);
        var key = config is null ? null : ReadServerKey(options.KeyFile(config));
        if (config is null || key is null)
        {
            StopServer("impostazioni o chiave non valide");
            return;
        }

        _server = options;
        _serverConfig = config;

        // Senza finestra il ciclo del motore non aspetta lo schermo: il server fa al più un fotogramma per passo della fisica.
        Engine.MaxFps = Engine.PhysicsTicksPerSecond;
        if (DisplayServer.GetName() != "headless")
        {
            GD.Print($"{ServerTag} avviato senza --headless: il server non ha bisogno della finestra");
        }

        if (config.RelayMatch is not { } fixedMatch)
        {
            StopServer("manca relayMatch in server.json: il numero della partita fissa (fixedMatches nella configurazione del relay)");
            return;
        }

        var session = Session;
        session.Relay = ServerOptions.RelayFrom(config, session.Relay);
        if (session.Relay is not { Address.Length: > 0 })
        {
            StopServer("manca l'indirizzo del relay (relayAddress in server.json o relay in parametri.json): al server si entra solo dal relay");
            return;
        }

        var store = new CampaignStore(SaveLocation.OpenStorage(), Simulation!.Content);
        var campaign = ServerCampaign(store, options, config);
        if (campaign is null)
        {
            StopServer("nessuna partita da aprire");
            return;
        }

        session.Settings = ServerOptions.Network(config);
        session.Transport = new RelayTransport(new EnetUpnpTransport(() => new NoPortOpener()));
        session.GroupKeySource = () => key;
        session.HostPlays = false;
        session.RelayOnly = true;
        session.FixedMatch = fixedMatch;
        session.AdmitsMember = config.AcceptNewMembers ? null : IsMemberOfServerCampaign;
        session.RelayChanged += WriteInvite;
        session.PlayersChanged += OnServerPlayersChanged;
        var hosting = session.Host(campaign.CampaignId);
        if (hosting is not null)
        {
            StopServer($"la partita non si apre ({hosting})");
            return;
        }

        WriteInvite();
        EnterCampaign(Campaign ?? campaign, null);
        ListenForStopSignals();
        AddChild(ServerClock());
        GD.Print($"{ServerTag} partita {campaign.CampaignId:D} aperta senza personaggio proprio, porta locale {config.Port} (UDP) su {session.Settings.HostBindAddress}, "
            + $"{campaign.Characters.Count} personaggi, al più {NetProtocol.MaxPlayers} giocatori; salvataggio ogni {config.AutosaveMinutes} minuti, "
            + $"{config.BackupsKept} copie di riserva; mondo fermo senza giocatori: {(config.PauseWhenEmpty ? "sì" : "no")}; partita fissa {fixedMatch} del relay");
        TellEnrolment();
    }

    // server.json: senza, o sbagliato, il server non parte (§2.3).
    private static ServerConfig? ReadServerConfig(ServerOptions options)
    {
        string text;
        try
        {
            text = File.ReadAllText(options.ConfigFile);
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            GD.PrintErr($"{ServerTag} {options.ConfigFile} non si legge ({problem.GetType().Name}): crealo dal modello server.esempio.json");
            return null;
        }

        var read = ServerConfig.Read(text);
        if (!read.IsSuccess)
        {
            foreach (var problem in read.Errors)
            {
                GD.PrintErr($"{ServerTag} {problem.Detail}");
            }

            return null;
        }

        return read.Value;
    }

    // La chiave che apre la partita sul relay: dal suo file, che su Linux solo l'utente del server può leggere (K-4). Nel registro mai
    // il contenuto, nemmeno in un messaggio d'errore.
    private static string? ReadServerKey(string file)
    {
        try
        {
            if (!OperatingSystem.IsWindows() && KeyFilePermissions.Problem(File.GetUnixFileMode(file), file) is { } problem)
            {
                GD.PrintErr($"{ServerTag} {problem}");
                return null;
            }

            if (GroupKey.Normalize(File.ReadAllText(file).Trim()) is not { } key)
            {
                GD.PrintErr($"{ServerTag} il file della chiave {file} non contiene una chiave di 32 cifre esadecimali");
                return null;
            }

            return key;
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            GD.PrintErr($"{ServerTag} il file della chiave {file} non si legge ({problem.GetType().Name})");
            return null;
        }
    }

    // La partita del server: quella di server.json, o una nuova senza personaggi, il cui id si scrive in server.json (§3.3).
    private static Campaign? ServerCampaign(CampaignStore store, ServerOptions options, ServerConfig config)
    {
        if (config.CampaignId is { } id)
        {
            var loaded = store.Load(id);
            if (!loaded.IsSuccess)
            {
                GD.PrintErr($"{ServerTag} la partita {id:D} di server.json non si legge: {string.Join("; ", loaded.Errors.Select(problem => problem.Code))}");
                return null;
            }

            GD.Print($"{ServerTag} partita {id:D} «{loaded.Value.Name}» ripresa (revisione {loaded.Value.Revision}, {loaded.Value.Members.Count} membri)");
            return loaded.Value;
        }

        var now = DateTimeOffset.Now;
        var created = store.New(Guid.NewGuid(), config.CampaignName, GameVersion.Current, now);
        var saved = created.IsSuccess ? store.Save(created.Value, now) : created;
        if (!saved.IsSuccess)
        {
            GD.PrintErr($"{ServerTag} partita nuova non creata: {string.Join("; ", saved.Errors.Select(problem => problem.Code))}");
            return null;
        }

        try
        {
            var text = ServerConfig.WithCampaign(File.ReadAllText(options.ConfigFile), saved.Value.CampaignId);
            var temporary = options.ConfigFile + AtomicFile.TemporarySuffix;
            File.WriteAllText(temporary, text);
            File.Move(temporary, options.ConfigFile, overwrite: true);
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            GD.PrintErr($"{ServerTag} la partita nuova {saved.Value.CampaignId:D} non si scrive in {options.ConfigFile} ({problem.GetType().Name}): "
                + "scrivi il suo id in \"campaign\" a mano, o il prossimo avvio ne crea un'altra");
            return null;
        }

        GD.Print($"{ServerTag} partita nuova {saved.Value.CampaignId:D} «{saved.Value.Name}» creata, senza personaggi, e scritta in {options.ConfigFile}");
        return saved.Value;
    }

    private bool IsMemberOfServerCampaign(Guid memberId) => Campaign?.Members.Any(member => member.MemberId == memberId) == true;

    // C-3: le iscrizioni aperte sono la finestra pericolosa, e il registro lo ricorda a ogni avvio e ogni ora.
    private void TellEnrolment()
    {
        _sinceEnrolmentReminder = 0;
        GD.Print(_serverConfig!.AcceptNewMembers
            ? $"{ServerTag} Iscrizioni aperte: chiudile in server.json (\"acceptNewMembers\": false) quando tutti sono entrati"
            : $"{ServerTag} iscrizioni chiuse: entra solo chi è già membro della partita");
    }

    // La scena del server non ha un personaggio: la simulazione, i nemici e i comandi di prova girano lo stesso, per chi entra.
    private bool BindServerScene(Campaign campaign)
    {
        if (!IsServer || _remoteCharacter || World.GetChildCount() == 0 || World.GetChild(0) is not TestPlay testPlay || testPlay.Play is not null)
        {
            return false;
        }

        testPlay.Bind(LocalPlay.WithoutCharacter(Simulation!, GameEvents, Places.BaseCamp.LocationId, SaveCampaign, _match!.Combat!));
        GD.Print($"{ServerTag} scena della partita {campaign.CampaignId:D} pronta, senza personaggio proprio");
        Callable.From(UpdateWorldPause).CallDeferred();
        return true;
    }

    // ---------------------------------------------------------------- giocatori e mondo fermo (§5)

    private void OnServerPlayersChanged()
    {
        if (_serverStopping)
        {
            return;
        }

        if (Session.PlayerCount == 0 && !_worldPaused && Campaign is not null)
        {
            // L'ultimo è uscito: si salva, e il mondo si ferma così com'è salvato (§3.1).
            var saved = SaveCampaign();
            GD.Print($"{ServerTag} è uscito l'ultimo giocatore: partita {(saved.IsSuccess ? $"salvata (revisione {saved.Value.Revision})" : "NON salvata")}");
        }

        UpdateWorldPause();
    }

    // Senza giocatori la scena non fa passi: niente tempo, nemici, reset né corpi che scadono. La sessione resta fuori e risponde al relay.
    private void UpdateWorldPause()
    {
        if (!IsServer || _serverConfig is null || World.GetChildCount() == 0 || World.GetChild(0) is not Node scene)
        {
            return;
        }

        var pause = _serverConfig.PauseWhenEmpty && Session.PlayerCount == 0;
        if (pause == _worldPaused)
        {
            return;
        }

        _worldPaused = pause;
        scene.ProcessMode = pause ? ProcessModeEnum.Disabled : ProcessModeEnum.Inherit;
        GD.Print(pause
            ? $"{ServerTag} mondo fermo: nessun giocatore, alle {Simulation?.State.Calendar.Now}"
            : $"{ServerTag} il mondo riparte: {Session.PlayerCount} giocatori, dalle {Simulation?.State.Calendar.Now}");
    }

    // ---------------------------------------------------------------- salvataggi a intervalli e copie di riserva (§3)

    private Godot.Timer ServerClock()
    {
        var clock = new Godot.Timer { Name = "ServerClock", WaitTime = ServerTickSeconds, Autostart = true, ProcessMode = ProcessModeEnum.Always };
        clock.Timeout += OnServerTick;
        return clock;
    }

    private void OnServerTick()
    {
        var signal = Interlocked.Exchange(ref _serverStopSignal, 0);
        if (signal != 0)
        {
            BeginServerStop($"segnale {(PosixSignal)signal}");
        }

        if (_serverStopping || _serverConfig is null)
        {
            return;
        }

        _sinceAutosave += ServerTickSeconds;
        if (_sinceAutosave >= _serverConfig.AutosaveMinutes * 60)
        {
            _sinceAutosave = 0;
            Autosave();
        }

        _sinceEnrolmentReminder += ServerTickSeconds;
        if (_serverConfig.AcceptNewMembers && _sinceEnrolmentReminder >= EnrolmentReminderSeconds)
        {
            TellEnrolment();
        }
    }

    // Con qualcuno dentro si salva; senza, il mondo è fermo e salvato: si copia solo se la copia di riserva non è già quella.
    private void Autosave()
    {
        if (Campaign is null)
        {
            return;
        }

        if (Session.PlayerCount > 0)
        {
            if (SaveCampaign() is { IsSuccess: false })
            {
                return;
            }
        }
        else if (Campaign.Revision == _backedUpRevision)
        {
            return;
        }

        BackUp(Campaign);
    }

    private void BackUp(Campaign campaign)
    {
        var root = SaveLocation.ResolveRoot();
        var folder = Path.Combine(root, ServerBackups.Directory);
        var name = ServerBackups.NameOf(DateTimeOffset.Now);
        try
        {
            var storage = new DiskSaveStorage(root);
            AtomicFile.Write(storage, $"{ServerBackups.Directory}/{name}", storage.ReadAllText(CampaignStore.PathOf(campaign.CampaignId)));
            _backedUpRevision = campaign.Revision;
            var deleted = ServerBackups.ToDelete(Directory.EnumerateFiles(folder).Select(Path.GetFileName).OfType<string>(), _serverConfig!.BackupsKept, DateTimeOffset.Now);
            foreach (var old in deleted)
            {
                File.Delete(Path.Combine(folder, old));
            }

            GD.Print($"{ServerTag} salvataggio a intervalli: revisione {campaign.Revision}, copia di riserva {ServerBackups.Directory}/{name}{(deleted.Count > 0 ? $", {deleted.Count} copie vecchie tolte" : string.Empty)}");
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            GD.PrintErr($"{ServerTag} copia di riserva non scritta in {folder} ({problem.GetType().Name})");
        }
    }

    // ---------------------------------------------------------------- codice d'invito (§6.1)

    // Il codice intero porta il segreto di partita: va nel suo file, leggibile solo dal suo utente (C-1); nel registro solo dove sta.
    private void WriteInvite()
    {
        if (_server is null || Session.Invite is not { } invite)
        {
            return;
        }

        var path = _server.InviteFile;
        try
        {
            var temporary = path + AtomicFile.TemporarySuffix;
            using (var writer = new StreamWriter(OwnerOnly(temporary)))
            {
                writer.Write(invite.Encode() + "\n");
            }

            File.Move(temporary, path, overwrite: true);
            if (!OperatingSystem.IsWindows())
            {
                File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            }

            GD.Print($"{ServerTag} codice d'invito (formato {invite.Format}{(invite.IsRelayOnly ? ", solo dal relay" : string.Empty)}) in {path}");
        }
        catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
        {
            GD.PrintErr($"{ServerTag} codice d'invito non scritto in {path} ({problem.GetType().Name})");
        }
    }

    private static FileStream OwnerOnly(string path)
    {
        var options = new FileStreamOptions { Mode = FileMode.Create, Access = System.IO.FileAccess.Write, Share = FileShare.None };
        if (!OperatingSystem.IsWindows())
        {
            options.UnixCreateMode = UnixFileMode.UserRead | UnixFileMode.UserWrite;
        }

        return new FileStream(path, options);
    }

    // ---------------------------------------------------------------- spegnimento (§2.1, §6.6)

    // SIGTERM (systemctl stop) e SIGINT (Ctrl+C), e su Windows anche Ctrl+Break (SIGQUIT per .NET): il primo ferma il server pulito; un
    // secondo, mentre si ferma, lo chiude subito.
    private void ListenForStopSignals()
    {
        _serverSignals = OperatingSystem.IsWindows()
            ?
            [
                PosixSignalRegistration.Create(PosixSignal.SIGTERM, OnStopSignal),
                PosixSignalRegistration.Create(PosixSignal.SIGINT, OnStopSignal),
                PosixSignalRegistration.Create(PosixSignal.SIGQUIT, OnStopSignal),
            ]
            :
            [
                PosixSignalRegistration.Create(PosixSignal.SIGTERM, OnStopSignal),
                PosixSignalRegistration.Create(PosixSignal.SIGINT, OnStopSignal),
            ];
    }

    // Arriva da un altro thread: segna e basta, il resto lo fa il passo del server.
    private void OnStopSignal(PosixSignalContext context)
    {
        if (Interlocked.Exchange(ref _serverStopRequested, 1) == 1)
        {
            return;
        }

        context.Cancel = true;
        Interlocked.Exchange(ref _serverStopSignal, (int)context.Signal);
    }

    private void BeginServerStop(string why)
    {
        if (_serverStopping)
        {
            return;
        }

        _serverStopping = true;
        GD.Print($"{ServerTag} spegnimento ({why}): {Session.PlayerCount} giocatori dentro, si salva e si esce");
        Session.TellStopping();
        GetTree().CreateTimer(StopNoticeSeconds, processAlways: true).Timeout += FinishServerStop;
    }

    private void FinishServerStop()
    {
        var saved = SaveServer();
        GD.Print($"{ServerTag} spento: partita {(saved is { IsSuccess: true } ? $"salvata (revisione {saved.Value.Revision})" : "NON salvata")}");
        foreach (var registration in _serverSignals)
        {
            registration.Dispose();
        }

        GameExit.Quit(GetTree(), saved is { IsSuccess: true } ? 0 : 1);
    }

    // La chiusura della sessione salva coi personaggi di chi è dentro (§6.6); se non c'era niente da chiudere, si salva qui.
    private Result<Campaign>? SaveServer()
    {
        if (_serverStopped || Campaign is null)
        {
            return null;
        }

        _serverStopped = true;
        var before = Campaign.Revision;
        Session.Leave();
        return Campaign is null ? null : Campaign.Revision != before ? Result<Campaign>.Success(Campaign) : SaveCampaign();
    }

    private void SaveServerOnExit()
    {
        if (IsServer && !_serverStopped && Campaign is not null)
        {
            var saved = SaveServer();
            GD.Print($"{ServerTag} uscita: partita {(saved is { IsSuccess: true } ? $"salvata (revisione {saved.Value.Revision})" : "NON salvata")}");
        }
    }

    private void StopServer(string why)
    {
        GD.PrintErr($"{ServerTag} avvio fermato: {why}");
        Callable.From(() => GameExit.Quit(GetTree(), 1)).CallDeferred();
    }
}
