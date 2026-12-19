using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Events;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Combat;
using Sanzen.Gameplay;
using Sanzen.Net;
using Sanzen.Net.Transport;
using Sanzen.World;
using Foe = Sanzen.Gameplay.Enemies.Enemy;

namespace Sanzen.Tests.Net;

/// <summary>
/// La prova tecnica del server dedicato (SD-1, SNZ-291), lanciata solo da strumenti/test-server: il server è il gioco vero con
/// <c>--headless -- --server</c>, senza codice di prova; questa scena fa i client, ognuno una copia del gioco con la scena principale
/// vera e la sua cartella dei salvataggi (quindi il suo <c>memberId</c>). Un client entra col codice d'invito che il server ha scritto,
/// passando dal relay (<see cref="RelayProbeSetup"/>); la prima volta crea il personaggio, poi:
/// <list type="number">
/// <item>non vede un personaggio del server: fra chi c'è e fra le pedine non c'è l'ospite (peer 1);</item>
/// <item>vede l'altro client;</item>
/// <item>si muove coi tasti, come la persona, e il server non lo riporta indietro;</item>
/// <item>chiede dalla console di prova un nemico («nemico»), che il server fa nascere, e lo colpisce: la vita la dice il server;</item>
/// <item>esce, scrivendo dove, con quale personaggio e a che ora del gioco; rientrando (<c>--first-time=false</c>) ritrova lo stesso
/// personaggio, senza crearlo, nel punto in cui era uscito, e l'ora del gioco quasi uguale: senza nessuno il mondo è fermo (SNZ-292).</item>
/// </list>
/// Dalla modalità server (SNZ-292) ci sono altri due modi (<c>--mode</c>): <c>rifiutato</c>, un giocatore nuovo che trova le iscrizioni
/// chiuse e resta nel menu con «Questa partita non accoglie nuovi giocatori»; <c>resta</c>, un membro che entra e resta finché il
/// server si ferma, e torna al menu con «Il server si è fermato»; dalla SNZ-342 <c>versione</c>, una copia di un'altra versione del gioco
/// (<c>--game-version</c>) che resta nel menu con «Versione diversa» e la versione del server.
/// Dalla SNZ-394 il modo <c>boss</c> (<c>strumenti/test-server -Solo boss</c>): <c>aldo</c> entra e chiede il boss dalla console; <c>bruna</c> entra a
/// scontro in corso. Poi <c>aldo</c> chiede il buio («mossa»): tutti e due vedono il velo nero, insieme e per almeno 3 s, coi soli occhi del boss; e
/// l'Editto, che con due giocatori chiama un goblin in più, e mai più di quanti il boss ne vuole vivi insieme.
/// Dalla SNZ-22 il modo <c>difficolta</c> (<c>strumenti/test-server -Solo difficolta</c>): <c>aldo</c> entra da solo e chiede un nemico, che ha la vita
/// della specie; entra <c>bruna</c>, e il nemico chiesto dopo ha la vita della riga di 2 giocatori, mentre il primo resta com'era; tutti e due li
/// vedono così. Poi <c>aldo</c> va al piano 1: con due giocatori ogni punto nemico pieno fa nascere più nemici, con la vita di 2 giocatori.
/// Dalla SNZ-400 il modo <c>passaggi</c> (<c>strumenti/test-server -Solo passaggi</c>): un client usa uscita, portale e discesa del dungeon, chiedendoli
/// al server, che porta tutti (<see cref="Passages"/>).
/// Dalla SNZ-404 il modo <c>estrazione</c> (<c>strumenti/test-server -Solo estrazione</c>): un client si estrae dalla stanza di riposo chiedendolo al
/// server, che porta solo lui in città; l'altro resta nel piano (<see cref="Extraction"/>).
/// I due client si aspettano coi file dei passi nella cartella comune (<c>--steps-dir</c>). Tutto sul loopback.
/// </summary>
public partial class ServerProbe : Node
{
    private const string Tag = "[test-server]";
    private const string MainScene = "res://scenes/main.tscn";
    private const int HostPeer = 1;
    private const double StepTimeoutSec = 90;
    private const float PositionTolerance = 0.3f;
    private const float MovedAtLeast = 1f;
    private const int MaxStrikes = 40;

    // Il tempo del gioco passato fra l'uscita e il rientro: col mondo fermo, solo quello fra l'uscita dei due e l'ingresso del primo.
    private const double FrozenMinutesAtMost = 15;
    private const string ServerStoppedNotice = "menu.main.server_stopped";
    private const string ClosedToNewKey = "error.join.closed_to_new";
    private static readonly AbilityId Strike = new("basic_strike");
    private static readonly StringName[] Moves = ["move_right", "move_left"];

    private ProbeOptions _options = null!;
    private Main _main = null!;
    private string _role = "?";
    private string _steps = string.Empty;
    private ulong _deadlineMsec;
    private int _failures;
    private bool _finished;

    private TestPlay? Play => _main.World.GetChildCount() > 0 ? _main.World.GetChild(0) as TestPlay : null;

    private MatchSync Match => Play!.GetNode<MatchSync>("Match");

    public override async void _Ready()
    {
        try
        {
            _options = new ProbeOptions(OS.GetCmdlineUserArgs());
            _deadlineMsec = Time.GetTicksMsec() + (ulong)(_options.GetInt("timeout", 180) * 1000);
            _role = _options.Require("name");
            _steps = _options.Require("steps-dir");
            Localization.SetLanguage("it", persist: false);
            // Il server è la scena principale da sola, in /root/Main: le RPC cercano i nodi per percorso, quindi anche qui Main sta
            // sotto la radice, accanto a questa scena, e non dentro.
            _main = GD.Load<PackedScene>(MainScene).Instantiate<Main>();
            GetTree().Root.CallDeferred(Node.MethodName.AddChild, _main);
            await WaitUntil(() => _main.IsInsideTree() && _main.Menu is not null, 30);
            if (_main.Menu is null || _main.Simulation is null || _main.GetPath() != "/root/Main")
            {
                throw new InvalidOperationException("la scena principale non mostra il menu");
            }

            var session = _main.Session;
            session.Settings = NetworkSettings.Loopback(_options.RequireInt("port"), _options.GetInt("local-port", 0));
            session.Transport = new RelayTransport(new EnetUpnpTransport(() => new FakePortOpener(false, string.Empty)));
            RelayProbeSetup.Configure(_options, session);
            Log($"memberId {session.MemberId:D}");
            switch (_options.Get("mode", "gioca"))
            {
                case "rifiutato":
                    await Refused();
                    break;
                case "resta":
                    await StayUntilStopped();
                    break;
                case "versione":
                    await OtherVersion();
                    break;
                case "boss":
                    await BossFight();
                    break;
                case "difficolta":
                    await Difficulty();
                    break;
                case "passaggi":
                    await Passages();
                    break;
                case "estrazione":
                    await Extraction();
                    break;
                default:
                    await Run();
                    break;
            }

            Finish(_failures == 0 ? 0 : 1);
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

    private async Task Run()
    {
        var name = _options.Require("character");
        var firstTime = _options.Get("first-time", "true") == "true";
        var stateFile = _options.Require("state-file");
        var other = _options.Require("other");
        var round = firstTime ? "1" : "2";
        await Enter(name, firstTime);
        if (Play?.Play is null)
        {
            return;
        }

        var corrections = 0;
        Match.OwnStateCorrected += () => corrections++;
        var own = Play.Play.CharacterId;
        if (!firstTime)
        {
            // Ritrova lo stesso personaggio, nel punto in cui era uscito.
            var left = File.ReadAllText(stateFile).Split(' ');
            var (id, at) = (Guid.Parse(left[0]), new Vector3(Float(left[1]), Float(left[2]), Float(left[3])));
            var here = Play.Player.GlobalPosition;
            await Delay(0.5);
            var after = Play.Player.GlobalPosition;
            Check(own == id && here.DistanceTo(at) < PositionTolerance && after.DistanceTo(at) < PositionTolerance && corrections == 0,
                $"rientrando ritrova il suo personaggio {own:D} (uscito con {id:D}) dov'era uscito: in {At(here)}, poi in {At(after)}, uscito in {At(at)}, {corrections} correzioni");

            // SNZ-292: senza nessuno il mondo è fermo, quindi l'ora del gioco è quasi quella dell'uscita, anche dopo l'attesa a server vuoto.
            var leftAt = left.Length > 4 ? Float(left[4]) : double.NaN;
            var nowAt = GameMinutes();
            Check(nowAt >= leftAt && nowAt - leftAt <= FrozenMinutesAtMost,
                string.Create(CultureInfo.InvariantCulture, $"a server vuoto il tempo del gioco non è passato: uscito al minuto {leftAt:0.0}, rientrato al {nowAt:0.0} (al più {FrozenMinutesAtMost} di scarto)"));
        }

        // Il server non ha un personaggio: nessuna pedina e nessun presente col peer dell'ospite. L'altro client c'è.
        Step($"{_role}-dentro-{round}");
        await WaitStep($"{other}-dentro-{round}");
        await WaitUntil(() => Match.Present.Count >= 2 && Match.Avatars.Count >= 1, 30);
        var hostPawn = Match.Avatars.GetValueOrDefault(HostPeer);
        Check(Match.HostInWorld && hostPawn is not { Visible: true } && Match.Present.All(present => present.Peer != HostPeer),
            $"il server c'è ma non ha un personaggio: presenti {string.Join(", ", Match.Present.Select(present => $"{present.Name} (peer {present.Peer})"))}, la pedina del server {(hostPawn is null ? "non c'è" : hostPawn.Visible ? "si vede" : "non si vede")}");
        var otherName = _options.Require("other-character");
        Check(Match.Present.Any(present => present.Name == otherName && Match.Avatars.ContainsKey(present.Peer)), $"vede {otherName}, l'altro client");

        // Si muove coi tasti, come la persona: il server lo accetta.
        var from = Play.Player.GlobalPosition;
        var move = Moves[_options.GetInt("side", 0) % Moves.Length];
        Input.ActionPress(move);
        await Delay(1.0);
        Input.ActionRelease(move);
        await Delay(0.6);
        var moved = Play.Player.GlobalPosition;
        Check(moved.DistanceTo(from) > MovedAtLeast && corrections == 0, $"si muove: da {At(from)} a {At(moved)}, {corrections} correzioni del server");

        if (firstTime)
        {
            await Fight();
        }

        // Fermo, esce: scrive chi è e dove, per quando rientra.
        Step($"{_role}-fatto-{round}");
        await WaitStep($"{other}-fatto-{round}");
        await Delay(0.5);
        var last = Play.Player.GlobalPosition;
        var minutes = GameMinutes();
        StepFiles.WriteAtomically(stateFile, string.Create(CultureInfo.InvariantCulture, $"{own:D} {last.X} {last.Y} {last.Z} {minutes}"));
        Log(string.Create(CultureInfo.InvariantCulture, $"esce in {At(last)}, al minuto {minutes:0.0} del gioco"));
    }

    private double GameMinutes() => _main.Simulation!.State.Calendar.ElapsedMinutes;

    // SNZ-292: un giocatore nuovo, con le iscrizioni chiuse, non entra e resta nel menu col motivo.
    private async Task Refused()
    {
        var code = File.ReadAllText(_options.Require("invite-file")).Trim();
        var menu = _main.Menu!;
        menu.JoinButton.EmitSignal(BaseButton.SignalName.Pressed);
        menu.JoinScreen.Address.Text = code;
        menu.JoinScreen.JoinButton.EmitSignal(BaseButton.SignalName.Pressed);
        var expected = Tr(ClosedToNewKey);
        var answered = await WaitUntil(() => _main.JoinCreation is not null || Play?.Play is not null || (_main.Session.State == SessionState.Idle && menu.JoinScreen.Status.Text.Contains(expected, StringComparison.Ordinal)), StepTimeoutSec);
        Check(answered && expected != ClosedToNewKey && _main.JoinCreation is null && Play is null && _main.Session.State == SessionState.Idle,
            $"con le iscrizioni chiuse un giocatore nuovo non entra e legge «{menu.JoinScreen.Status.Text}»");
    }

    // SNZ-342 (§12.2): una copia di un'altra versione del gioco resta nel menu con «Versione diversa» e la versione del server, che
    // arriva nel rifiuto (serverGameVersion); la sua, cambiata solo nell'identità della sessione, la dice il parametro.
    private async Task OtherVersion()
    {
        var session = _main.Session;
        var own = _options.Require("game-version");
        session.Identity = session.Identity! with { GameVersion = own };
        var code = File.ReadAllText(_options.Require("invite-file")).Trim();
        var menu = _main.Menu!;
        menu.JoinButton.EmitSignal(BaseButton.SignalName.Pressed);
        menu.JoinScreen.Address.Text = code;
        menu.JoinScreen.JoinButton.EmitSignal(BaseButton.SignalName.Pressed);
        var answered = await WaitUntil(() => _main.JoinCreation is not null || Play is not null || (session.State == SessionState.Idle && menu.JoinScreen.Status.Text.Length > 0
            && !menu.JoinScreen.Status.Text.Contains("…", StringComparison.Ordinal)), StepTimeoutSec);
        var text = menu.JoinScreen.Status.Text;
        Check(answered && _main.JoinCreation is null && Play is null && session.State == SessionState.Idle && text.Contains("Versione diversa", StringComparison.Ordinal)
              && text.Contains(GameVersion.Current, StringComparison.Ordinal) && text.Contains(own, StringComparison.Ordinal),
            $"con la versione {own} non entra e legge «{text}», con la versione del server {GameVersion.Current}");
    }

    // SNZ-292: un membro entra, resta, e quando il server si ferma torna al menu con «Il server si è fermato».
    private async Task StayUntilStopped()
    {
        await Enter(_options.Require("character"), false);
        if (Play?.Play is null)
        {
            return;
        }

        Step($"{_role}-dentro-resta");
        var back = await WaitUntil(() => _main.Menu is { } menu && menu.Notice.Visible && Play is null, StepTimeoutSec * 2);
        var notice = _main.Menu?.Notice.Text ?? "nessun menu";
        Check(back && notice == ServerStoppedNotice && Tr(ServerStoppedNotice) != ServerStoppedNotice,
            $"quando il server si ferma torna al menu con «{Tr(notice)}» ({notice})");
    }

    private async Task Enter(string name, bool create)
    {
        var code = File.ReadAllText(_options.Require("invite-file")).Trim();
        var menu = _main.Menu!;
        menu.JoinButton.EmitSignal(BaseButton.SignalName.Pressed);
        menu.JoinScreen.Address.Text = code;
        menu.JoinScreen.JoinButton.EmitSignal(BaseButton.SignalName.Pressed);
        if (create)
        {
            await WaitUntil(() => _main.JoinCreation is not null, StepTimeoutSec);
            var screen = _main.JoinCreation;
            Check(screen is not null, "la prima volta il server chiede di creare il personaggio");
            if (screen is null)
            {
                return;
            }

            screen.CharacterNameEdit.Text = name;
            screen.CharacterNameEdit.EmitSignal(LineEdit.SignalName.TextChanged, name);
            var classes = _main.Simulation!.Content.Classes.All.ToList();
            var melee = classes.First(definition => CombatCheck.IsMelee(_main.Simulation.Content, definition));
            screen.StartingClass = melee.Id.Value; // SNZ-352: non si sceglie più a schermo, la dà la prova
            screen.CreateButton.EmitSignal(BaseButton.SignalName.Pressed);
        }

        await WaitUntil(() => Play?.Play is not null && Match.HostInWorld, StepTimeoutSec);
        Check(Play?.Play is not null && _main.JoinCreation is null && _main.Session.State == SessionState.Joined,
            $"{name} è in partita sul server{(create ? ", col personaggio appena creato" : ", senza crearlo di nuovo")}");
    }

    // Un nemico chiesto dalla console di prova: lo fa nascere il server, davanti a questo client; lo colpisce finché il server lo dice.
    private async Task Fight()
    {
        var content = _main.Simulation!.Content;
        var species = content.Species.All.OrderBy(each => each.Stages[0].BaseStats.MaxHealth).First();
        var commands = Play!.GetNode<DebugCommands>(DebugCommands.NodeName);
        var answers = new List<DebugCommandOutcome>();
        commands.Answered += answers.Add;
        var before = Match.Entities.Values.OfType<Foe>().ToHashSet();
        var console = Play.CommandConsole;
        Check(console is not null, "la console di prova c'è");
        console?.Enter($"nemico {species.Id.Value}");
        var born = await WaitUntil(() => answers.Count > 0 && Match.Entities.Values.OfType<Foe>().Any(foe => !before.Contains(foe)), 15);
        var foe = Match.Entities.Values.OfType<Foe>().Where(each => !before.Contains(each))
            .OrderBy(each => each.GlobalPosition.DistanceTo(Play.Player.GlobalPosition)).FirstOrDefault();
        Check(born && answers[0].Done && foe is not null && !foe.IsDeciding,
            $"il server fa nascere il nemico {species.Id.Value} chiesto dalla console ({(answers.Count > 0 ? answers[0].Key : "nessuna risposta")}), e qui non pensa");
        if (foe is null)
        {
            return;
        }

        var target = foe.Combatant.Id;
        var mine = Play.PlayerCombat.Combatant!;
        var hits = 0;
        void OnDamaged(CombatantDamaged damaged) => hits += damaged.TargetId == target && damaged.SourceId == mine.Id && damaged.Amount > 0 ? 1 : 0;
        _main.GameEvents.CombatantDamaged += OnDamaged;
        var full = foe.Combatant.Health.Max;
        for (var strike = 0; strike < MaxStrikes && !foe.Combatant.Health.IsDead && !foe.IsDying && !mine.Health.IsDown && !mine.Health.IsDead; strike++)
        {
            await WaitUntil(() => mine.Abilities.IsReady(Strike), 3);
            if (foe.GlobalPosition.DistanceTo(Play.Player.GlobalPosition) > 1.6f)
            {
                await WalkTowards(foe, 1.2f);
            }

            Play.Camera.SetLook(Towards(Play.Player.GlobalPosition, foe.GlobalPosition), 0f);
            await NextFrame();
            Play.PlayerCombat.Attack();
            await Delay(0.5);
        }

        _main.GameEvents.CombatantDamaged -= OnDamaged;
        var dead = await WaitUntil(() => foe.Combatant.Health.IsDead || foe.IsDying, 3);
        Check(hits > 0 && foe.Combatant.Health.Current < full,
            $"colpisce il nemico: {hits} colpi a segno detti dal server, vita {foe.Combatant.Health.Current}/{full}{(dead ? ", ucciso" : string.Empty)}; la sua vita {mine.Health.Current}/{mine.Health.Max}");
    }

    // ---------------------------------------------------------------- SNZ-394: il boss in gruppo, sul server dedicato

    private const int SweepMoveNumber = 1;
    private const int DarkMoveNumber = 4;
    private const int EdictMoveNumber = 3;
    private const double MoveWaitSec = 40;
    private const double TogetherSec = 0.35;
    private const double CapWatchSec = 9;

    private async Task BossFight()
    {
        var first = _role == "aldo";
        var other = _options.Require("other");
        if (!first)
        {
            await WaitStep("aldo-boss-in-corso"); // entra a scontro cominciato
        }

        await Enter(_options.Require("character"), true);
        if (Play?.Play is null)
        {
            return;
        }

        var content = _main.Simulation!.Content;
        var kingId = content.Species.All.First(species => species.Stages[0].Boss is not null).Id;
        var king = content.Species.Get(kingId).Stages[0].Boss!;
        var dark = king.Moves[DarkMoveNumber - 1];
        var summon = king.Moves[EdictMoveNumber - 1].Summon!;
        Check(dark.Kind == Core.Data.Definitions.BossMoveKind.Darkness && king.Moves[EdictMoveNumber - 1].Kind == Core.Data.Definitions.BossMoveKind.Edict
              && king.Moves[SweepMoveNumber - 1].Kind == Core.Data.Definitions.BossMoveKind.Sweep,
            $"la mossa {SweepMoveNumber} è la Giravolta, la {EdictMoveNumber} l'Editto e la {DarkMoveNumber} il buio");
        if (first)
        {
            // Solo la Giravolta, chiesta prima che il boss nasca: dalla sua prima mossa, niente Editto né buio a caso prima delle prove.
            Check((await Command($"mossa {SweepMoveNumber}")) is { Done: true }, "il prossimo boss farà solo la Giravolta");
            var asked = await Command($"nemico {kingId.Value}");
            Check(asked is { Done: true }, $"il server fa nascere il boss {kingId.Value} ({asked?.Key})");
        }

        await WaitUntil(() => Boss() is not null, 20);
        var boss = Boss();
        Check(boss is { IsDeciding: false, Boss: not null }, $"vede il boss {kingId.Value}, e qui non pensa");
        if (boss?.Boss is not { } fighter)
        {
            return;
        }

        if (first)
        {
            var engaged = await WaitUntil(() => fighter.Shown.Kind != Core.Rules.Ai.BossShowKind.None, MoveWaitSec);
            Check(engaged && fighter.IsEngaged, $"il boss comincia lo scontro ({fighter.Shown.Kind}, scontro {fighter.IsEngaged})");
            Step("aldo-boss-in-corso");
        }
        else
        {
            // SNZ-399: chi entra dopo sa dal byte dei gesti che lo scontro c'è, appena vede il boss: lì la grata della sala sarebbe chiusa.
            Check(fighter.IsEngaged, $"chi entra a scontro in corso lo vede già cominciato (gesti {boss.Gestures}, scontro {fighter.IsEngaged})");
        }

        Step($"{_role}-dentro-boss");
        await WaitStep($"{other}-dentro-boss");
        await Command("vita piena");

        // Il buio: lo chiede aldo, lo vedono tutti e due, insieme.
        if (first)
        {
            var asked = await Command($"mossa {DarkMoveNumber}");
            Check(asked is { Done: true }, $"chiede il buio dalla console ({asked?.Key})");
        }

        var covered = await WaitUntil(() => fighter.Veil is { IsCovering: true }, MoveWaitSec);
        var from = Time.GetUnixTimeFromSystem();
        if (first)
        {
            Check((await Command($"mossa {SweepMoveNumber}")) is { Done: true }, "dopo il buio di nuovo solo la Giravolta");
        }

        var (eyes, lit, flashes, blackFrames) = (0, 0, 0, 0);
        var wasFlash = false;
        while (covered && fighter.IsDark && !_finished)
        {
            var black = fighter.Shade == Core.Rules.Ai.BossShade.Black;
            blackFrames += black ? 1 : 0;
            lit += black && fighter.Veil is not { IsCovering: true } ? 1 : 0;
            eyes = Math.Max(eyes, fighter.Veil?.EyesDrawn ?? 0);
            var isFlash = fighter.Shade == Core.Rules.Ai.BossShade.Flash;
            flashes += isFlash && !wasFlash ? 1 : 0;
            wasFlash = isFlash;
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        }

        var seconds = Time.GetUnixTimeFromSystem() - from;
        var blackSeconds = blackFrames / (double)Engine.PhysicsTicksPerSecond;
        var least = Core.Data.Definitions.BossDef.LeastDarkSeconds - dark.Dark!.FlashSeconds - 0.3;
        Check(covered && lit == 0 && seconds >= least && blackSeconds >= least,
            string.Create(CultureInfo.InvariantCulture, $"al buio il velo nero copre lo schermo per {seconds:0.00} s (nero {blackSeconds:0.00} s, almeno {least:0.00}), occhi disegnati {eyes}, fotogrammi neri scoperti {lit}"));
        Check(flashes == (dark.Dark.FlashSeconds > 0 ? 1 : 0), $"un lampo prima dell'attacco: {flashes}");
        Check(fighter.Veil is { IsCovering: false } && fighter.Shade == Core.Rules.Ai.BossShade.Lit, $"poi la luce torna ({fighter.Shade})");
        StepFiles.WriteAtomically(StepPath($"{_role}-buio"), string.Create(CultureInfo.InvariantCulture, $"{from:0.000}"));
        await WaitStep($"{other}-buio");
        var theirs = double.Parse(StepFiles.ReadAllText(StepPath($"{other}-buio")), CultureInfo.InvariantCulture);
        Check(Math.Abs(theirs - from) <= TogetherSec,
            string.Create(CultureInfo.InvariantCulture, $"il buio arriva insieme a tutti e due: scarto {Math.Abs(theirs - from):0.000} s (al più {TogetherSec})"));
        await Command("vita piena");

        // L'Editto: con due giocatori uno in più; poi fino al tetto, e non oltre anche se lo rifà.
        var expected = Core.Rules.Ai.BossMoves.Summoned(summon, 2, 0);
        Check(expected > summon.Count && Goblins(summon.SpeciesId) == 0,
            $"con due giocatori l'Editto chiama {expected} {summon.SpeciesId.Value}, da soli {summon.Count}; prima dell'Editto ce ne sono {Goblins(summon.SpeciesId)}");
        foreach (var (round, want) in new[] { (1, expected), (2, summon.MostAllies), (3, summon.MostAllies) })
        {
            if (first)
            {
                if (round < 3)
                {
                    Check((await Command($"mossa {EdictMoveNumber}")) is { Done: true }, $"chiede l'Editto {round} dalla console");
                }

                var reached = await WaitUntil(() => Goblins(summon.SpeciesId) >= want, MoveWaitSec);
                if (round == 1)
                {
                    await Command($"mossa {SweepMoveNumber}"); // arrivati i primi, basta Editti fino al prossimo
                }
                else if (round == 3)
                {
                    await Delay(CapWatchSec); // rifà l'Editto, e non ne arrivano altri
                    await Command($"mossa {SweepMoveNumber}");
                }

                await Delay(1);
                Check(reached && Goblins(summon.SpeciesId) == want, $"Editto {round}: {Goblins(summon.SpeciesId)} {summon.SpeciesId.Value} vivi, attesi {want} (al più {summon.MostAllies})");
                await Command("vita piena");
                Step($"aldo-editto-{round}");
                await WaitStep($"{other}-editto-{round}");
            }
            else
            {
                await WaitStep($"aldo-editto-{round}");
                var reached = await WaitUntil(() => Goblins(summon.SpeciesId) >= want, 5);
                Check(reached && Goblins(summon.SpeciesId) == want, $"Editto {round}: qui {Goblins(summon.SpeciesId)} {summon.SpeciesId.Value} vivi, attesi {want}");
                await Command("vita piena");
                Step($"{_role}-editto-{round}");
            }
        }

        Step($"{_role}-fatto-boss");
        await WaitStep($"{other}-fatto-boss");
        await Delay(0.5);
    }

    // ---------------------------------------------------------------- SNZ-22: la difficoltà secondo i giocatori collegati, sul server dedicato

    private const double FloorWaitSec = 60;

    private async Task Difficulty()
    {
        var first = _role == "aldo";
        var other = _options.Require("other");
        if (!first)
        {
            await WaitStep("aldo-solo");
        }

        await Enter(_options.Require("character"), true);
        if (Play?.Play is null)
        {
            return;
        }

        var content = _main.Simulation!.Content;
        var species = content.Species.All.First(one => one.Stages.Count > 0 && one.Stages[0].Boss is null && one.Stages[0].BaseStats.MaxHealth >= 10);
        var stage = species.Stages[0];
        var alone = (int)Math.Round(stage.BaseStats.MaxHealth * Core.Rules.Dungeon.PlayerScaling.HealthMultiplier(content.Difficulty, 1), MidpointRounding.AwayFromZero);
        var two = (int)Math.Round(stage.BaseStats.MaxHealth * Core.Rules.Dungeon.PlayerScaling.HealthMultiplier(content.Difficulty, 2), MidpointRounding.AwayFromZero);
        Check(two > alone, $"la tabella dà più vita con 2 giocatori ({species.Id.Value}: {alone} da soli, {two} in due)");
        List<Foe> Asked() => [.. Match.Entities.Values.OfType<Foe>().Where(foe => foe.Species.Id == species.Id && !foe.IsDying).OrderBy(foe => foe.Combatant.Health.Max)];
        if (first)
        {
            // Da solo sul server: il server non è un giocatore, quindi la riga è quella di 1.
            Check((await Command($"nemico {species.Id.Value} 1")) is { Done: true }, $"il server fa nascere un {species.Id.Value}");
            await WaitUntil(() => Asked().Count == 1, 20);
            var lone = Asked().FirstOrDefault();
            Check(lone?.Combatant.Health.Max == alone, $"da solo il nemico ha la vita della specie ({lone?.Combatant.Health.Max}, attesa {alone})");
            Step("aldo-solo");
            await WaitStep("bruna-dentro");

            // Entrata Bruna: chi nasce adesso usa la riga di 2; il primo non cambia.
            await Delay(1);
            Check((await Command($"nemico {species.Id.Value} 1")) is { Done: true }, $"con Bruna dentro il server fa nascere un altro {species.Id.Value}");
            await WaitUntil(() => Asked().Count == 2, 20);
            Step("aldo-due");
        }
        else
        {
            Step("bruna-dentro");
            await WaitStep("aldo-due");
            await WaitUntil(() => Asked().Count == 2, 20);
        }

        var both = Asked();
        Check(both.Count == 2 && both[0].Combatant.Health.Max == alone && both[1].Combatant.Health.Max == two,
            $"vede il primo con la vita di 1 giocatore e quello nato dopo l'ingresso con quella di 2 ({string.Join(", ", both.Select(foe => foe.Combatant.Health.Max))}; attese {alone} e {two})");
        Step($"{_role}-visti");
        await WaitStep($"{other}-visti");

        // Il piano 1 con due giocatori: ogni punto pieno fa nascere almeno 3 nemici (2 x 1,5), con la vita di 2 giocatori.
        var before = Match.Entities.Values.OfType<Foe>().ToHashSet();
        if (first)
        {
            Check((await Command("piano 1")) is { Done: true }, "il server porta tutti al piano 1");
        }

        await WaitUntil(() => Match.Entities.Values.OfType<Foe>().Count(foe => !before.Contains(foe)) >= 3, FloorWaitSec);
        await Delay(2);
        var floor = Match.Entities.Values.OfType<Foe>().Where(foe => !before.Contains(foe) && foe.Stage.Boss is null).ToList();
        var wrong = floor.Where(foe => foe.Combatant.Health.Max != (int)Math.Round(foe.Stage.BaseStats.MaxHealth * Core.Rules.Dungeon.PlayerScaling.HealthMultiplier(content.Difficulty, 2), MidpointRounding.AwayFromZero)).ToList();
        Check(floor.Count >= 3 && wrong.Count == 0,
            $"al piano 1 vede {floor.Count} nemici, tutti con la vita di 2 giocatori ({wrong.Count} no: {string.Join(", ", wrong.Take(3).Select(foe => $"{foe.Species.Id.Value} {foe.Combatant.Health.Max}"))})");
        Step($"{_role}-fatto-difficolta");
        await WaitStep($"{other}-fatto-difficolta");
        await Delay(0.5);
    }

    private Foe? Boss() => Match.Entities.Values.OfType<Foe>().FirstOrDefault(foe => foe.Boss is not null && !foe.IsDying);

    private int Goblins(SpeciesId species) => Match.Entities.Values.OfType<Foe>().Count(foe => foe.Species.Id == species && !foe.IsDying && !foe.Combatant.Health.IsDead);

    private async Task<DebugCommandOutcome?> Command(string line)
    {
        var commands = Play!.GetNode<DebugCommands>(DebugCommands.NodeName);
        DebugCommandOutcome? outcome = null;
        void OnAnswered(DebugCommandOutcome answer) => outcome ??= answer;
        commands.Answered += OnAnswered;
        Play.CommandConsole?.Enter(line);
        await WaitUntil(() => outcome is not null, 15);
        commands.Answered -= OnAnswered;
        Log($"console «{line}»: {outcome?.Key ?? "nessuna risposta"}");
        return outcome;
    }

    private async Task WalkTowards(Node3D foe, float stop)
    {
        var player = Play!.Player;
        for (var frame = 0; frame < 120 && IsInstanceValid(foe) && player.GlobalPosition.DistanceTo(foe.GlobalPosition) > stop; frame++)
        {
            var to = foe.GlobalPosition with { Y = player.GlobalPosition.Y };
            player.GlobalPosition = player.GlobalPosition.MoveToward(to, 4f / 60f);
            await ToSignal(GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }

    private static float Towards(Vector3 from, Vector3 to) => Mathf.Atan2(from.X - to.X, from.Z - to.Z);

    private static float Float(string text) => float.Parse(text, CultureInfo.InvariantCulture);

    private static string At(Vector3 at) => string.Create(CultureInfo.InvariantCulture, $"({at.X:0.00}, {at.Y:0.00}, {at.Z:0.00})");

    // ---------------------------------------------------------------- passi e comuni

    private string StepPath(string name) => Path.Combine(_steps, name + ".txt");

    private void Step(string name) => StepFiles.WriteAtomically(StepPath(name), "ok");

    private async Task WaitStep(string name)
    {
        if (!await WaitUntil(() => File.Exists(StepPath(name)), StepTimeoutSec))
        {
            throw new TimeoutException($"il passo «{name}» non è arrivato");
        }
    }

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

    private void Log(string message) => GD.Print($"{Tag} {_role}: {message}");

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

    private async Task Delay(double seconds) => await ToSignal(GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
}
