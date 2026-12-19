using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Save;
using Sanzen.Gameplay;
using Sanzen.Net;
using Sanzen.Net.Transport;
using Sanzen.UI;
using Sanzen.World;

namespace Sanzen.Tests.Net;

/// <summary>
/// La prova a più processi di T-011 (entrare e uscire durante la sessione): ogni processo è una copia del
/// gioco (la scena principale vera, coi suoi dati e la sua cartella dei salvataggi, quindi il suo
/// <c>memberId</c>) che usa il menu come la persona. L'ospite apre da «Ospita» una partita col suo
/// personaggio ed entra a giocare; un client che entra per la prima volta crea il suo personaggio dalla
/// schermata sopra la scena, gioca (si muove, sale di esperienza, riempie l'inventario) ed esce; rientrando
/// ritrova lo stesso personaggio nell'ultimo punto in cui era, dove lo vedono subito anche l'ospite e l'altro
/// client (e l'ospite comincia dal suo ultimo punto); una copia col <c>memberId</c> di un membro già dentro è
/// rifiutata; quando l'ospite chiude, chi è dentro torna al menu con «L'ospite ha lasciato la partita».
/// Tutto sul loopback, con le porte date da strumenti/test-membri, l'unico che la lancia.
/// </summary>
public partial class MembersProbe : Node
{
    private const string Tag = "[test-membri]";
    private const string MainScene = "res://scenes/main.tscn";
    private const string CampaignName = "Prova T-011";
    private const string HostCharacterName = "Ospite";
    private const float PositionTolerance = 0.3f;
    private const float FarFromBaseCamp = 2f;

    // Dove gira la camera chi gioca ed esce (T-067): gli altri lo vedono girato di lì.
    private const float LeaverLook = 0.3f;

    // SNZ-121: l'aspetto scelto dall'ospite; Aldo cambia il suo dalla schermata, Bruna ne manda uno che non esiste.
    private static readonly CharacterAppearance HostLook = new(
        new("skin_dark"), new("hair_long"), new("hair_red"), new("tunic"), new("cloth_green"), new("shorts"), new("cloth_brown"), new("low_shoes"), new("cloth_red"), new("eyes_almond"), new("eyes_violet"), default);

    // Con l'ultima barba dei dati, qualunque sia (SNZ-151).
    private static CharacterAppearance LookOfTheHost(ContentDb content) => HostLook with { Beard = Appearances.Of(content, WearablePart.Beard)[^1].Id };

    private const string AldoName = "Aldo";
    private const string BrunaName = "Bruna";

    private const string Camp = "campo_base";
    private const string Town = "citta";

    // L'ultimo punto dell'ospite, salvato nella partita di prova: nel campo, ma lontano da dove si comincia.
    private static readonly CharacterLocation HostLastPlace = new(Camp, 31.5f, 0f, 60.5f);
    private static readonly StringName MoveRight = "move_right";

    private readonly List<string> _results = [];
    private ProbeOptions _options = null!;
    private string _role = "?";
    private ulong _deadlineMsec;
    private int _failures;
    private bool _finished;
    private Main? _main;

    private static readonly Func<Vector3, bool> KitEverywhere = _ => true;

    private TestPlay? Play => _main is { } main && main.World.GetChildCount() > 0 ? main.World.GetChild(0) as TestPlay : null;

    public override async void _Ready()
    {
        try
        {
            _options = new ProbeOptions(OS.GetCmdlineUserArgs());
            _deadlineMsec = Time.GetTicksMsec() + (ulong)(_options.GetInt("timeout", 120) * 1000);
            _role = _options.Require("name");
            Localization.SetLanguage("it", persist: false);
            if (_options.Require("role") == "host")
            {
                CreateCampaign();
            }

            _main = GD.Load<PackedScene>(MainScene).Instantiate<Main>();
            AddChild(_main);
            await NextFrame();
            if (_main.Menu is null || _main.Simulation is null)
            {
                throw new InvalidOperationException("la scena principale non mostra il menu");
            }

            var session = _main.Session;
            session.Settings = NetworkSettings.Loopback(_options.RequireInt("port"), _options.GetInt("local-port", 0));
            session.Transport = new EnetUpnpTransport(() => new FakePortOpener(false, string.Empty));
            var received = _options.Get("received-file", string.Empty);
            if (received.Length > 0)
            {
                // SNZ-306: tutto ciò che arriva a questo client, dove lo script cerca i memberId degli altri.
                session.Transport = new RecordingTransport(session.Transport, received);
            }

            var memberId = _options.Get("member-id", string.Empty);
            if (memberId.Length > 0)
            {
                // L'identità di un altro membro (la prova del criterio «non prende il personaggio di un altro»).
                session.MemberId = Guid.Parse(memberId);
            }

            Log($"protocolVersion {session.Identity!.ProtocolVersion}, memberId {session.MemberId:D}");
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
        if (Play is { } play && play.ClassKitAt != KitEverywhere)
        {
            // SNZ-352: la partita comincia al campo base, dove fuori dal dungeon nessuno ha addosso la classe; la prova guarda i pezzi della
            // classe e le armi degli altri, quindi la dà ovunque.
            play.ClassKitAt = KitEverywhere;
        }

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
        var statusFile = _options.Require("status-file");
        var rejections = new List<(string Code, Guid? Member)>();
        session.JoinRejected += (rejection, member) => rejections.Add((rejection.Code(), member));

        // «Ospita», la partita salvata, poi «Entra in partita»: l'ospite gioca col suo personaggio.
        menu.HostButton.EmitSignal(BaseButton.SignalName.Pressed);
        screen.Picker.CampaignButtons.FirstOrDefault()?.EmitSignal(BaseButton.SignalName.Pressed);
        Check(session.State == SessionState.Hosting && session.Characters is not null, $"la partita è aperta e i personaggi dei membri li tiene l'ospite (stato {session.State})");
        var campaignId = session.CampaignId!.Value;
        var invite = screen.InviteCode.Text;
        screen.PlayButton.EmitSignal(BaseButton.SignalName.Pressed);
        await NextFrame();
        var own = Play?.Play;
        Check(own is not null && main.Campaign is { } hosted && MemberCharacters.Of(hosted, session.MemberId)?.CharacterId == own.CharacterId,
            "«Entra in partita»: l'ospite gioca col suo personaggio");
        Check(Play!.Player.GlobalPosition.DistanceTo(PointOf(HostLastPlace)) < PositionTolerance,
            $"anche l'ospite ricomincia dal suo ultimo punto {HostLastPlace}: è in {At(Play.Player.GlobalPosition)}");
        PressDraw();
        WriteAtomically(_options.Require("invite-file"), invite);
        WriteAtomically(statusFile, "aperta");

        // Due membri entrano per la prima volta e creano il loro personaggio.
        await WaitUntil(() => session.JoinedPlayers.Count == 2 && main.Campaign?.Characters.Count == 3, 60);
        var seats = session.JoinedPlayers.ToList();
        var onDisk = Load(main, campaignId);
        var aldo = onDisk?.Characters.FirstOrDefault(character => character.Name == "Aldo");
        var bruna = onDisk?.Characters.FirstOrDefault(character => character.Name == "Bruna");
        Check(seats.Count == 2 && aldo is not null && bruna is not null
              && seats.Select(seat => seat.MemberId).Order().SequenceEqual(new[] { aldo.MemberId, bruna.MemberId }.Order())
              && aldo.CharacterClass.Value == "archer" && (aldo.Classes ?? []).Count == 0,
            $"i due membri nuovi hanno creato il loro personaggio, legato al loro memberId e salvato: {Describe(onDisk)}");
        if (aldo is null || bruna is null)
        {
            Finish(1);
            return;
        }

        CheckLooks(Play!.GetNode<MatchSync>("Match"), "l'ospite", AldoName, BrunaName);
        await CheckWeapons(Play!.GetNode<MatchSync>("Match"), "l'ospite", AldoName, BrunaName);
        Check(Load(main, campaignId) is { } looks && LookOf(looks, AldoName) == ExpectedLook(main, AldoName) && LookOf(looks, BrunaName) == ExpectedLook(main, BrunaName),
            $"su disco l'aspetto scelto da Aldo, e quello di partenza a Bruna che ne ha mandato uno che non esiste: {LookOf(Load(main, campaignId)!, BrunaName)}");

        // La crescita la dà l'ospite (SNZ-92): Aldo, che si è spostato, riceve dei punti della sua classe (SNZ-348: niente più esperienza).
        var aldoSeat = seats.First(seat => seat.MemberId == aldo.MemberId);
        var sync = Play!.GetNode<MatchSync>("Match");
        await WaitUntil(() => sync.PositionOf(aldoSeat.PeerId) is { } at && at.DistanceTo(PointOf(_main!.Places.BaseCamp)) > FarFromBaseCamp, 30);
        var simulation = main.Simulation!;
        simulation.State.Progression.AddClassPoints(aldo.CharacterId, aldo.CharacterClass, GivenPoints);

        // Aldo esce: sparisce per gli altri, e il suo personaggio è salvato come l'ha lasciato.
        var aldoPeer = seats.First(seat => seat.MemberId == aldo.MemberId).PeerId;
        var match = Play!.GetNode<MatchSync>("Match");

        // SNZ-24: prima va in città, da solo: l'ospite resta al campo.
        var refusedTravels = 0;
        match.MoveRejected += _ => refusedTravels++;
        var travelled = await WaitUntil(() => match.PositionOf(aldoPeer) is { } at && Play!.Places!.NameAt(at) == Town, 60);
        await Delay(0.3);
        Check(travelled && refusedTravels == 1 && Play!.Places!.Current?.Name == Camp && match.Avatars.TryGetValue(aldoPeer, out var away) && Play.Places.NameAt(away.Position) == Town,
            $"Aldo è in città ({match.PositionOf(aldoPeer)}) e l'ospite è al campo; il viaggio da lontano dall'uscita non è passato ({refusedTravels} rifiuti)");
        await WaitUntil(() => !session.JoinedPlayers.Any(seat => seat.PeerId == aldoPeer), 60);
        await Delay(0.5);
        Check(!match.Avatars.ContainsKey(aldoPeer), $"la pedina di Aldo (peer {aldoPeer}) è tolta");
        var left = ReadState(_options.Require("aldo-file"));
        var saved = Load(main, campaignId)?.Characters.FirstOrDefault(character => character.CharacterId == aldo.CharacterId);
        Check(left is not null && saved is not null && PointsOf(saved) == left.Points && left.Points >= GivenPoints
              && Stacks(saved).SequenceEqual(left.Inventory) && left.Inventory.Length > 0
              && saved.Location.LocationId == Town
              && PointOf(saved.Location).DistanceTo(new Vector3(left.X, left.Y, left.Z)) < PositionTolerance,
            $"Aldo è salvato come l'ha lasciato: su disco {(saved is null ? 0 : PointsOf(saved))} punti, {saved?.Inventory.Count} pile, in {saved?.Location}; lui diceva {left?.Points} punti, {left?.Inventory.Length} pile, in ({left?.X:0.00}, {left?.Y:0.00}, {left?.Z:0.00})");
        var moveRejections = 0;
        match.MoveRejected += _ => moveRejections++;
        WriteAtomically(statusFile, "aldo-uscito");

        // Aldo rientra: ritrova lo stesso personaggio, nessuno nuovo, nel punto in cui era uscito.
        var back = await WaitUntil(() => session.JoinedPlayers.Any(seat => seat.MemberId == aldo.MemberId), 60);
        await Delay(1.0);
        Check(back && main.Campaign!.Characters.Count(character => character.MemberId == aldo.MemberId) == 1 && main.Campaign.Characters.Count == 3,
            "Aldo è rientrato col suo memberId e ha ancora un personaggio solo");
        var backPeer = session.JoinedPlayers.FirstOrDefault(seat => seat.MemberId == aldo.MemberId)?.PeerId ?? 0;
        var backPawn = match.Avatars.TryGetValue(backPeer, out var pawn) ? pawn.Position : Vector3.Inf;
        Check(left is not null && backPawn.DistanceTo(PointOf(left)) < PositionTolerance && moveRejections == 0,
            $"l'ospite vede Aldo nel suo ultimo punto: pedina in {At(backPawn)}, movimenti rifiutati {moveRejections}");
        CheckLooks(match, "l'ospite, con Aldo rientrato", AldoName, BrunaName);
        WriteAtomically(statusFile, "aldo-rientrato");

        // Una copia col memberId di Aldo, mentre Aldo è dentro: rifiutata, e la partita non cambia.
        await WaitUntil(() => rejections.Count > 0, 60);
        await Delay(1.0);
        Check(rejections.Count == 1 && rejections[0].Code == JoinRejectionCodes.MemberInGame && rejections[0].Member == aldo.MemberId
              && session.JoinedPlayers.Count == 2 && main.Campaign!.Characters.Count == 3,
            $"chi si presenta col memberId di Aldo è rifiutato: {string.Join(", ", rejections.Select(r => $"{r.Code} {r.Member:D}"))}; giocatori {session.PlayerCount}");
        WriteAtomically(statusFile, "impostore-rifiutato");
        await HitTheDummyWithBruna();

        // L'ospite chiude: salva, coi personaggi di chi è dentro.
        var revision = Load(main, campaignId)?.Revision ?? 0;
        Log(_failures == 0 ? "RIUSCITA (prima della chiusura): tutti i controlli passati" : $"FALLITA: {_failures} controlli falliti");
        Input.ActionPress(MoveRight);
        await Delay(0.4);
        Input.ActionRelease(MoveRight);
        await Delay(0.2);
        var hostAt = Play!.Player.GlobalPosition;

        // Dal menu in partita (SNZ-93): con qualcuno collegato chiede conferma, e intanto niente si ferma.
        main.OpenGameMenu();
        var gameMenu = main.GameMenu!;
        gameMenu.ReturnButton.EmitSignal(BaseButton.SignalName.Pressed);
        await Delay(0.3);
        Check(gameMenu.Confirm.IsVisibleInTree() && gameMenu.ConfirmText.Text.Contains("si chiude per tutti", StringComparison.Ordinal)
              && session.State == SessionState.Hosting && session.JoinedPlayers.Count == 2 && !GetTree().Paused,
            $"con due collegati «Torna al menu principale» chiede conferma, e la partita va avanti: «{gameMenu.ConfirmText.Text}»");
        gameMenu.ConfirmButton.EmitSignal(BaseButton.SignalName.Pressed);
        Check(session.State == SessionState.Idle && main.Menu is not null && main.World.GetChildCount() == 0, "confermando la partita è chiusa e si è nel menu principale");
        var closed = Load(main, campaignId);
        var hostSaved = closed is null ? null : MemberCharacters.Of(closed, session.MemberId)?.Location;
        Check(hostSaved is not null && PointOf(hostSaved).DistanceTo(hostAt) < PositionTolerance && hostAt.DistanceTo(PointOf(HostLastPlace)) > 1f,
            $"chiudendo, anche l'ospite è salvato dov'è: {hostSaved}, era in {At(hostAt)}");
        Check(closed is not null && closed.Revision > revision && closed.Characters.Count == 3
              && closed.Characters.Any(character => character.CharacterId == aldo.CharacterId)
              && closed.Characters.Any(character => character.CharacterId == bruna.CharacterId),
            $"chiudendo, l'ospite salva la partita coi personaggi di chi è dentro (revisione {revision} -> {closed?.Revision})");
        WriteAtomically(_options.Require("results-file"), string.Join('\n', _results) + "\n");
        await Delay(1.0);
        Finish(_failures == 0 ? 0 : 1);
    }

    // ---------------------------------------------------------------- client

    private async Task RunClient(Main main)
    {
        var session = main.Session;
        var menu = main.Menu!;
        var hostLeft = false;
        session.HostLeft += () => hostLeft = true;
        menu.JoinButton.EmitSignal(BaseButton.SignalName.Pressed);
        menu.JoinScreen.Address.Text = _options.Require("target");
        menu.JoinScreen.JoinButton.EmitSignal(BaseButton.SignalName.Pressed);
        await WaitUntil(() => session.State is SessionState.Joined or SessionState.Idle, 60);

        var expect = _options.Get("expect", "join");
        if (expect != "join")
        {
            var reason = menu.JoinScreen.Status.Text;
            Check(session.State == SessionState.Idle && main.World.GetChildCount() == 0 && reason.Contains("Questo membro è già in partita", StringComparison.Ordinal),
                $"col memberId di un altro membro che è dentro: rifiutato, resta nel menu con «{reason}»");
            Finish(_failures == 0 ? 0 : 1);
            return;
        }

        Check(session.State == SessionState.Joined && Play is not null, $"entrato nella partita dell'ospite (stato {session.State})");
        var match = Play!.GetNode<MatchSync>("Match");
        var corrections = 0;
        match.OwnStateCorrected += () => corrections++;
        var name = _options.Require("character");
        if (_options.Get("first-time", "false") == "true")
        {
            await CreateCharacter(main, name);
        }
        else
        {
            await WaitUntil(() => Play?.Play is not null || main.JoinCreation is not null, 30);
            var state = ReadState(_options.Require("state-file"));
            var mine = main.Campaign?.Characters.FirstOrDefault();
            Check(main.JoinCreation is null && Play?.Play is not null && mine is not null && mine.Name == name && state is not null
                  && PointsOf(mine) == state.Points && Stacks(mine).SequenceEqual(state.Inventory),
                $"rientrando ritrova il suo personaggio senza crearlo: {mine?.Name}, {(mine is null ? 0 : PointsOf(mine))} punti, {mine?.Inventory.Count} pile (uscito con {state?.Points} punti, {state?.Inventory.Length} pile)");
            var here = Play!.Player.GlobalPosition;
            await Delay(0.5);
            var after = Play!.Player.GlobalPosition;
            Check(state is not null && here.DistanceTo(PointOf(state)) < PositionTolerance && after.DistanceTo(PointOf(state)) < PositionTolerance
                  && here.DistanceTo(PointOf(_main!.Places.BaseCamp)) > FarFromBaseCamp && corrections == 0,
                $"compare dov'era uscito: in {At(here)}, poi in {At(after)}, e l'ospite non lo riporta indietro ({corrections} correzioni)");
        }

        // Si aspetta di vedere gli altri due (l'ospite e l'altro client) prima di giocare.
        await WaitUntil(() => match.Avatars.Count >= 2, 30);
        Check(match.Avatars.Count >= 2, $"vede gli altri giocatori ({match.Avatars.Count} pedine)");
        Check(match.Avatars.TryGetValue(1, out var hostPawn) && hostPawn.Position.DistanceTo(PointOf(HostLastPlace)) < PositionTolerance,
            $"vede l'ospite nel suo ultimo punto: {At(hostPawn?.Position ?? Vector3.Inf)}");

        // Chi rientra (aldo-2) arriva a partita cominciata: anche lui vede tutti vestiti come hanno scelto.
        var other = name == AldoName ? BrunaName : AldoName;
        await WaitUntil(() => match.Present.Count >= 3, 30);
        if (name == AldoName)
        {
            PressDraw();
        }

        CheckLooks(match, name, HostCharacterName, other);
        await CheckWeapons(match, name, HostCharacterName, other);
        Check(Play!.Player.GetNode<ModularRig>("Body").Look == ExpectedLook(main, name), $"{name} ha addosso il suo aspetto");
        Check(Play!.Player.GetNode<ModularRig>("Body").Outfit is { } own && own.Class.Value == ExpectedClass(name) && own.Shapes.Count > 0, $"{name} ha addosso i pezzi della sua classe");

        if (_options.Get("play-and-leave", "false") == "true")
        {
            await PlayAndLeave(main);
            return;
        }

        if (_options.Get("watch-leaver", "false") == "true")
        {
            // T-067: un altro giocatore si vede girato dove guarda la sua camera.
            var turned = await WaitUntil(() => match.Avatars.Any(avatar => avatar.Key != 1 && Math.Abs(avatar.Value.Rotation.Y - LeaverLook) < 0.01f), 30);
            Check(turned, $"vede l'altro girato dove guarda la sua camera, a {LeaverLook}");
            await WaitUntil(() => match.Avatars.Any(avatar => Play!.Places!.NameAt(avatar.Value.Position) == Town), 60);
            var near = new List<CompanionInSight>();
            new MatchCompanions(match).AddTo(near);
            Check(near.Count == 1 && near[0].Name == HostCharacterName && match.Avatars.Count == 2,
                $"chi resta al campo non ha più il segno di chi è in città: {string.Join(", ", near.Select(companion => companion.Name))}");
            var gone = await WaitUntil(() => match.Avatars.Count == 1, 60);
            Check(gone, "chi esce sparisce dal mondo anche per gli altri");
            await WatchTheReturn(match);
            await HitTheDummyAfterTheHost();
        }

        if (name == AldoName && _options.Get("first-time", "false") != "true")
        {
            // SNZ-20: Aldo rientrato vede partire la freccia di Bruna dalla sua pedina, con la mira e la carica che l'ospite gli ha detto.
            var seen = await WaitUntil(() => CasterOf(match, BrunaName) is { Shown: > 0 } || hostLeft, _options.GetInt("timeout", 120));
            var bruna = CasterOf(match, BrunaName);
            Check(seen && !hostLeft && bruna is { Shown: 1, Launched: 0 } && bruna.LastDraw is >= BrunaDraw and <= BrunaDraw + 0.25f,
                $"vede la freccia di Bruna partire dalla sua pedina: {bruna?.Shown} mostrate, {bruna?.Launched} decise qui, carica {bruna?.LastDraw:0.00}");
        }

        await WaitUntil(() => hostLeft, _options.GetInt("timeout", 120));
        await NextFrame();
        var notice = main.Menu is { } back ? back.Notice.Atr(back.Notice.Text) : string.Empty;
        Check(hostLeft && main.Menu is { } shown && shown.Notice.Visible && main.World.GetChildCount() == 0 && session.State == SessionState.Idle
              && notice == "L'ospite ha lasciato la partita",
            $"l'ospite ha chiuso: di nuovo nel menu con «{notice}»");
        Finish(_failures == 0 ? 0 : 1);
    }

    // SNZ-20: la carica a cui Bruna rilascia la freccia.
    private const float BrunaDraw = 0.5f;

    // Chi tira per il personaggio che si chiama così, su questo PC: la sua pedina.
    private static AbilityCaster? CasterOf(MatchSync match, string name) =>
        match.Present.FirstOrDefault(present => present.Name == name) is { } present && match.Avatars.GetValueOrDefault(present.Peer) is { } pawn
            ? pawn.GetNodeOrNull<AbilityCaster>("AbilityCaster") : null;

    private TrainingDummy? Dummy => Play?.Places?.Level?.GetChildren().OfType<TrainingDummy>().FirstOrDefault();

    /// <summary>SNZ-134: l'ospite colpisce il manichino del campo da davanti, e poi ci arriva Bruna, da destra; la reazione è la stessa per tutti.</summary>
    private async Task HitTheDummyWithBruna()
    {
        var player = Play!.Player;
        var before = player.GlobalPosition;
        var dummy = Dummy!;
        player.PutBack(dummy.GlobalPosition + new Vector3(1.2f, 0f, 0f));
        Play.Camera.SetLook(Mathf.Pi / 2f, 0f);
        await Delay(1.0); // la pedina dell'ospite arriva lì anche dagli altri
        Play.PlayerCombat.Attack();
        var landed = await WaitUntil(() => dummy.Hits == 1, 5); // quando la lama arriva
        Check(landed && dummy.LastSide == HitSide.Front, $"l'ospite colpisce il manichino: {dummy.Hits} colpi, da {dummy.LastSide}");
        var hit = await WaitUntil(() => dummy.Hits == 2, 40);
        Check(hit && dummy.LastSide == HitSide.Right && dummy.Combatant is { Health.IsDead: false }, $"l'ospite vede il colpo di Bruna sul manichino: {dummy.Hits} colpi, da {dummy.LastSide}");
        // SNZ-20: la freccia di Bruna l'ha fatta partire l'ospite con la carica della richiesta, non a carica piena.
        var shooter = CasterOf(Play.GetNode<MatchSync>("Match"), BrunaName);
        Check(shooter is { Launched: 1 } && shooter.LastDraw is >= BrunaDraw and <= BrunaDraw + 0.25f,
            $"l'ospite tira la freccia di Bruna con la carica di Bruna ({BrunaDraw:0.00} o poco più): {shooter?.Launched} frecce, carica {shooter?.LastDraw:0.00}");
        player.PutBack(before);
        await Delay(0.3);
    }

    // Bruna è entrata dopo: vede il colpo dell'ospite, ci cammina e colpisce anche lei.
    private async Task HitTheDummyAfterTheHost()
    {
        var play = Play!;
        var dummy = Dummy!;
        var progress = _main!.Simulation!.State.Progression.ProgressOf(play.Play!.CharacterId);
        var seen = await WaitUntil(() => dummy.Hits == 1, 60);
        Check(seen && dummy.LastSide == HitSide.Front && dummy.Animation.IsPlaying() && dummy.Straw.Count > 0, $"vede il colpo dell'ospite sul manichino: {dummy.Hits} colpi, da {dummy.LastSide}, {dummy.Straw.Count} fili");
        var goal = dummy.GlobalPosition + new Vector3(0f, 0f, 1.2f);
        Input.ActionPress("move_up");
        Input.ActionPress("run");
        var there = await WaitUntil(() =>
        {
            var way = goal - play.Player.GlobalPosition;
            play.Camera.SetLook(Mathf.Atan2(-way.X, -way.Z), 0f);
            return (way with { Y = 0f }).Length() < 0.4f;
        }, 25);
        Input.ActionRelease("run");
        Input.ActionRelease("move_up");
        // La sua classe tira (SNZ-20): tiene premuto l'attacco, tende la corda e rilascia; il colpo lo decide l'ospite.
        play.Camera.SetLook(0f, -0.25f);
        await Delay(0.6);
        Input.ActionPress("attack");
        // SNZ-20: rilascia a metà carica, perché l'ospite la deve usare (prima tirava i colpi dei client a carica piena).
        var drawn = await WaitUntil(() => play.PlayerCombat.Charge >= BrunaDraw, 6);
        var aiming = play.PlayerCombat.IsAiming;
        Input.ActionRelease("attack");
        var hit = await WaitUntil(() => dummy.Hits == 2, 10);
        Check(there && aiming && drawn && hit && dummy.LastSide == HitSide.Right,
            $"cammina fino al manichino e lo colpisce con una freccia a metà carica: è in {At(play.Player.GlobalPosition)}, mirava {aiming}, carica {drawn}, tiro riuscito {play.PlayerCombat.LastShot?.IsSuccess}, {dummy.Hits} colpi, da {dummy.LastSide}");
        var after = _main!.Simulation!.State.Progression.ProgressOf(play.Play!.CharacterId);
        Check(dummy.Combatant is { Health.IsDead: false } && after == progress, $"il manichino non muore e non dà esperienza: {after}");
    }

    /// <summary>Chi rientra si vede nel suo ultimo punto dal primo fotogramma, senza partire dal campo base.</summary>
    private async Task WatchTheReturn(MatchSync match)
    {
        var back = await WaitUntil(() => match.Avatars.Count == 2, 60);
        var left = ReadState(_options.Require("aldo-file"));
        var pawn = match.Avatars.FirstOrDefault(avatar => avatar.Key != 1).Value;
        if (!back || left is null || pawn is null)
        {
            Check(false, "chi rientra non si vede");
            return;
        }

        await WaitUntil(() => pawn.GetNode<ModularRig>("Body").Look is not null, 10);
        CheckLooks(match, BrunaName, HostCharacterName, AldoName);
        var first = pawn.Position;
        var farthest = 0f;
        var until = Time.GetTicksMsec() + 1000;
        while (Time.GetTicksMsec() < until)
        {
            farthest = Math.Max(farthest, pawn.Position.DistanceTo(PointOf(left)));
            await NextFrame();
        }

        Check(farthest < PositionTolerance, $"vede chi rientra nel suo ultimo punto, da subito: in {At(first)}, al più a {farthest:0.00} m da {At(PointOf(left))}");
    }

    private async Task CreateCharacter(Main main, string name)
    {
        await WaitUntil(() => main.JoinCreation is not null, 30);
        var screen = main.JoinCreation;
        Check(screen is not null && Play?.Play is null && screen.ForJoinedGame && screen.GetParent() is CanvasLayer && screen.CreateButton.Disabled,
            "la prima volta l'ospite chiede di creare il personaggio: la schermata del personaggio è sopra la scena, a tutto schermo, senza il passo del salvataggio");
        if (screen is null)
        {
            return;
        }

        // T-067: con la schermata aperta il puntatore è della persona, e col personaggio torna al gioco.
        var pointer = Play!.GetNode<PointerControl>("PointerControl");
        var freeWhileCreating = !pointer.Captured;

        screen.CharacterNameEdit.Text = name;
        screen.CharacterNameEdit.EmitSignal(LineEdit.SignalName.TextChanged, name);
        screen.StartingClass = screen.Choices.Classes[^1].Id; // SNZ-352: non si sceglie più a schermo, la dà la prova
        if (name == AldoName)
        {
            foreach (var slot in AppearanceSlots.All)
            {
                // La voce dopo quella scelta, fra quelle della scelta (SNZ-195).
                var options = screen.Look.OptionsOf(slot);
                var at = options.ToList().FindIndex(option => option.ButtonPressed);
                options[(at + 1) % options.Count].EmitSignal(BaseButton.SignalName.Pressed);
            }
        }

        if (name == BrunaName)
        {
            // Un client rovinato: un vestito che non esiste e una tinta che non è una tinta.
            main.Session.RequestCharacter(new CharacterCreateRequest(name, "human", screen.Choices.Classes[^1].Id, screen.Choices.Jobs[0].Id, HostLook with { Top = new("crown_of_thorns"), Skin = new("shirt") }));
        }
        else
        {
            screen.CreateButton.EmitSignal(BaseButton.SignalName.Pressed);
        }

        await WaitUntil(() => Play?.Play is not null, 30);
        var mine = main.Campaign?.Characters.FirstOrDefault();
        Check(Play?.Play is not null && main.JoinCreation is null && mine is not null && mine.Name == name && (mine.Classes ?? []).Count == 0 && mine.MemberId == main.Session.MemberId,
            $"«Crea»: l'ospite ha creato il personaggio {mine?.Name} ({mine?.CharacterClass}) e lo si gioca");
        Check(freeWhileCreating && pointer.Captured, $"il puntatore è libero creando il personaggio ({freeWhileCreating}) e poi lo prende il gioco ({pointer.Captured})");
        Check(Play!.Player.GlobalPosition.DistanceTo(PointOf(_main!.Places.BaseCamp)) < PositionTolerance,
            $"chi crea il personaggio comincia al campo base: in {At(Play.Player.GlobalPosition)}");
        Check(main.Places.BaseCamp.LocationId == Camp && Play.Places!.Current?.Name == Camp, $"e lo vede: è in {Play.Places!.Current?.Name}");
    }

    private async Task PlayAndLeave(Main main)
    {
        // Si muove, prende dall'ospite i punti della sua classe, riempie l'inventario: ogni cambio va all'ospite.
        var play = Play!;
        play.GetNode<ThirdPersonCamera>("ThirdPersonCamera").SetLook(LeaverLook, -0.2f);
        Input.ActionPress(MoveRight);
        await Delay(0.8);
        Input.ActionRelease(MoveRight);
        await Delay(0.5);
        Check(!play.SimulateKillNearby(), "sul client il comando di prova «nemico ucciso» non fa niente");
        var characterClass = play.Play!.Carried!.CharacterClass.Id;
        var risen = await WaitUntil(() => main.Simulation!.State.Progression.ProgressOf(play.Play!.CharacterId).Book.Of(characterClass).Points >= GivenPoints, 20);
        Check(risen, "i punti della classe arrivano quando lo dice l'ospite");

        var content = main.Simulation!.Content;
        var carried = play.Play!.Carried!;
        InventoryTestFill.Fill(new ItemRules(content.Items, content.Parameters.Inventory, Guid.NewGuid), content, carried.Inventory);
        Check(play.Play.Save().IsSuccess, "il salvataggio del client va all'ospite");
        await GoToTown(play);

        // Il tempo che l'ultima posizione arrivi; poi un cambio non ancora detto all'ospite: lo salva l'uscita (SNZ-93).
        await Delay(1.0);
        carried.Inventory.Set(0, null);
        var mine = carried.WriteTo(main.Campaign!.Characters[0]);
        var position = play.Player.GlobalPosition;
        WriteAtomically(_options.Require("state-file"), JsonSerializer.Serialize(new LeftState(PointsOf(mine), [.. Stacks(mine)], position.X, position.Y, position.Z)));
        Log($"esce con {PointsOf(mine)} punti, {mine.Inventory.Count} pile, in ({position.X:0.00}, {position.Y:0.00}, {position.Z:0.00})");

        // Esce dal menu in partita, che non ha fermato niente.
        main.OpenGameMenu();
        var gameMenu = main.GameMenu!;
        var running = !GetTree().Paused && !gameMenu.InviteButton.Visible;
        gameMenu.ReturnButton.EmitSignal(BaseButton.SignalName.Pressed);
        await Delay(0.5);
        Check(running && main.Session.State == SessionState.Idle && main.Menu is { Notice.Visible: false } && main.World.GetChildCount() == 0,
            $"«Torna al menu principale» esce dalla partita senza chiedere altro (stato {main.Session.State})");
        Finish(_failures == 0 ? 0 : 1);
    }

    // SNZ-24: da lontano dall'uscita l'ospite non lo lascia viaggiare, dall'uscita sì.
    private async Task GoToTown(TestPlay play)
    {
        var places = play.Places!;
        var match = play.GetNode<MatchSync>("Match");
        var corrections = 0;
        match.OwnStateCorrected += () => corrections++;
        var exit = places.Current!.Exits.Single();
        var before = play.Player.GlobalPosition;
        places.Travel(exit);
        await WaitUntil(() => corrections > 0, 10);
        await Delay(0.5);
        Check(corrections == 1 && places.Current?.Name == Camp && play.Player.GlobalPosition.DistanceTo(before) < PositionTolerance,
            $"chi dice di essere in città senza passare dall'uscita torna dov'era: in {At(play.Player.GlobalPosition)}, {places.Current?.Name}");

        var gate = places.Map.MiddleOf(exit);
        play.Camera.SetLook(Mathf.Pi, 0f);
        Input.ActionPress("move_up");
        var there = await WaitUntil(() => play.Player.GlobalPosition.Z > gate.Z - 2f, 20);
        Input.ActionRelease("move_up");
        await Delay(0.5);
        Check(there && places.Invite?.Label is { Visible: true, Text: "Vai in città" }, $"all'uscita del campo si legge «{places.Invite?.Label.Text}», in {At(play.Player.GlobalPosition)}");

        // A inizio fotogramma: dopo un timer i nodi hanno già fatto il loro, e «appena premuto» non lo vedrebbe nessuno.
        await NextFrame();
        Input.ActionPress("interact");
        await NextFrame();
        await NextFrame();
        Input.ActionRelease("interact");
        await WaitUntil(() => places.Current?.Name == Town, 10);
        await Delay(1.0);
        Check(corrections == 1 && places.Current?.Name == Town, $"dall'uscita si va in città e l'ospite è d'accordo: in {At(play.Player.GlobalPosition)}, {corrections} correzioni");
        CheckMerchants(places);
    }

    // I mercanti coi modelli (seguito di SNZ-30, SNZ-5): chi è entrato in partita e va in città li trova tutti, ognuno col suo modello
    // che respira con l'idle, e col loro invito «Parla con …».
    private void CheckMerchants(GamePlaces places)
    {
        var spots = places.Level?.GetChildren().OfType<Sanzen.Gameplay.Interactions.InteractionSpot>()
            .Where(spot => spot.Marker?.Kind == Sanzen.Core.Levels.LevelMarkerKind.Merchant).ToList() ?? [];
        var seen = spots.Select(spot =>
        {
            var id = spot.Marker!.Id!;
            var model = spot.GetNodeOrNull<Node3D>("Merchant/Body")?.GetChildren().OfType<Node3D>().SingleOrDefault();
            var player = model?.GetNodeOrNull<AnimationPlayer>("Model/AnimationPlayer");
            var ok = model?.SceneFilePath == Sanzen.Gameplay.Interactions.MerchantInteraction.ModelScene(id) && player is { } p && p.IsPlaying() && p.CurrentAnimation == "idle"
                && spot.Invitation().StartsWith("Parla con ", StringComparison.Ordinal);
            return (Id: id, Ok: ok, Text: $"{id}: {model?.SceneFilePath}, {player?.CurrentAnimation}, «{spot.Invitation()}»");
        }).ToList();
        Check(seen.Count == 2 && seen.All(merchant => merchant.Ok), $"in città, in partita, i mercanti hanno il loro modello in idle e il loro invito ({string.Join("; ", seen.Select(merchant => merchant.Text))})");
    }

    // ---------------------------------------------------------------- l'aspetto (SNZ-121)

    private static CharacterAppearance ExpectedLook(Main main, string name)
    {
        var content = main.Simulation!.Content;
        var starting = Appearances.Starting(content);
        return name switch
        {
            HostCharacterName => LookOfTheHost(content),
            AldoName => AppearanceSlots.All.Aggregate(starting, (look, slot) => AppearanceSlots.Step(content, look, slot, 1)),
            _ => starting,
        };
    }

    // L'ospite è guerriero, chi entra sceglie l'ultima classe dell'elenco.
    private static string ExpectedClass(string name) => name == HostCharacterName ? "warrior" : "archer";

    private static CharacterAppearance? LookOf(Campaign campaign, string name) => campaign.Characters.FirstOrDefault(character => character.Name == name)?.Appearance;

    private void CheckLooks(MatchSync match, string who, params string[] names)
    {
        foreach (var name in names)
        {
            var peer = match.Present.FirstOrDefault(character => character.Name == name)?.Peer ?? 0;
            var body = match.Avatars.TryGetValue(peer, out var avatar) ? avatar.GetNode<ModularRig>("Body") : null;
            var expected = ExpectedLook(_main!, name);
            var model = _main!.Simulation!.Content.Wearables.Get(expected.Top).Model!;
            var top = body is null ? null : Wardrobe.Worn(body, WearablePart.Top);
            Check(body?.Look == expected && top is not null && top.Mesh.ResourcePath.Contains(model, StringComparison.Ordinal),
                $"{who} vede {name} vestito come ha scelto: {body?.Look}, sopra {top?.Mesh.ResourcePath}");
            var (beard, hair) = body is null ? default : (Wardrobe.Worn(body, WearablePart.Beard), Wardrobe.Worn(body, WearablePart.Hair));
            var beardModel = _main.Simulation.Content.Wearables.Get(expected.Beard).Model;
            Check(body is not null && (beardModel is null ? beard is null : beard is not null && beard.Mesh.ResourcePath.Contains($"{beardModel}.", StringComparison.Ordinal) && beard.GetSurfaceOverrideMaterial(0) == hair!.GetSurfaceOverrideMaterial(0)),
                $"{who} vede {name} con la barba che ha scelto, del colore dei capelli: {beardModel ?? "nessuna"}, {beard?.Mesh.ResourcePath}");
            Check(body?.Outfit is { } outfit && outfit.Class.Value == ExpectedClass(name) && outfit.Shapes.Count > 0 && outfit.Shapes.All(shape => shape.IsInsideTree()) && outfit.Draw.StrikesWithWeapon == (ExpectedClass(name) == "warrior"),
                $"{who} vede {name} coi pezzi di {ExpectedClass(name)}: {body?.Outfit?.Class}, {body?.Outfit?.Shapes.Count} forme, colpisce con l'arma {body?.Outfit?.Draw.StrikesWithWeapon}");
        }
    }

    // Le armi riposte: col tasto le estraggono l'ospite e Aldo, e Bruna no. Lo vedono tutti, anche chi è entrato dopo, senza che nessuno colpisca.
    private void PressDraw() => Play!.PlayerCombat._UnhandledInput(new InputEventAction { Action = "draw_weapon", Pressed = true });

    private async Task CheckWeapons(MatchSync match, string who, params string[] names)
    {
        foreach (var name in names)
        {
            WornOutfit? Outfit() => match.Avatars.TryGetValue(match.Present.FirstOrDefault(character => character.Name == name)?.Peer ?? 0, out var avatar) ? avatar.GetNode<ModularRig>("Body").Outfit : null;
            var isDrawn = name != BrunaName;
            await WaitUntil(() => Outfit() is { } outfit && outfit.IsDrawn == isDrawn, 10);
            Check(Outfit() is { Weapons.Count: > 0 } worn && worn.IsDrawn == isDrawn && worn.Weapons.All(weapon => weapon.Piece.GetParent() == (isDrawn ? weapon.Hand : weapon.Stow)),
                $"{who} vede {name} con le armi {(isDrawn ? "in mano" : "riposte")}");
        }
    }

    // ---------------------------------------------------------------- comuni

    private sealed record LeftState(int Points, string[] Inventory, float X, float Y, float Z);

    /// <summary>I punti che l'ospite dà ad Aldo (SNZ-348: la crescita è solo a punti di classe).</summary>
    private const int GivenPoints = 2;

    /// <summary>I punti non spesi della classe del personaggio salvato.</summary>
    private static int PointsOf(CampaignCharacter character) => ClassBooks.Of(character.Classes).Of(character.CharacterClass).Points;

    private static Vector3 PointOf(LeftState state) => new(state.X, state.Y, state.Z);

    private Vector3 PointOf(CharacterLocation place) => _main!.PointOf(place);

    private static string At(Vector3 point) => $"({point.X:0.00}, {point.Y:0.00}, {point.Z:0.00})";

    private static IEnumerable<string> Stacks(CampaignCharacter character) =>
        character.Inventory.Select(placed => $"{placed.X}/{placed.Y}:{placed.Item.ItemId.Value}:{placed.Item.Quantity.ToString(CultureInfo.InvariantCulture)}");

    private static LeftState? ReadState(string path) =>
        File.Exists(path) ? JsonSerializer.Deserialize<LeftState>(StepFiles.ReadAllText(path)) : null;

    private static Campaign? Load(Main main, Guid campaignId)
    {
        var loaded = new CampaignStore(SaveLocation.OpenStorage(), main.Simulation!.Content).Load(campaignId);
        return loaded.IsSuccess ? loaded.Value : null;
    }

    private static string Describe(Campaign? campaign) => campaign is null
        ? "partita non letta"
        : string.Join(", ", campaign.Characters.Select(character => $"{character.Name} ({character.CharacterClass}, membro {character.MemberId:D})"));

    /// <summary>La partita salvata dell'ospite, col suo personaggio (il membro di questo PC).</summary>
    private static void CreateCampaign()
    {
        var content = GameComposition.Compose(new GodotContentSource("res://dati")).Value.Content;
        var storage = SaveLocation.OpenStorage();
        var store = new CampaignStore(storage, content);
        if (store.List().Count > 0)
        {
            return;
        }

        var settings = new SettingsStore(storage).LoadOrCreate(Guid.NewGuid).Value;
        var member = new CampaignMember(settings.MemberId, HostCharacterName);
        var request = new NewGameRequest(CampaignName, HostCharacterName, new("human"), new("warrior"), new("blacksmith"), LookOfTheHost(content));
        var created = NewGame.Create(store, content, Guid.NewGuid(), CampaignName, request.ToCharacter(Guid.NewGuid(), member, HostLastPlace), "test", DateTimeOffset.Now);
        if (!created.IsSuccess)
        {
            throw new InvalidOperationException($"partita di prova non creata: {string.Join("; ", created.Errors)}");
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
}
