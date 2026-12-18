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
            screen.ClassButtons[classes.IndexOf(melee)].ButtonPressed = true;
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
