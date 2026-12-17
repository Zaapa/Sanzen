using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Save;
using Sanzen.Core.Sim;
using Sanzen.Gameplay;
using Sanzen.Net;
using Sanzen.Net.Transport;
using Sanzen.World;

namespace Sanzen.Tests.Net;

/// <summary>
/// La prova a più processi della console di prova (SNZ-213), lanciata solo da strumenti/test-console: i comandi passano dall'ospite come
/// gli altri gesti. L'ospite e <c>prova</c> hanno i comandi di prova, <c>senza</c> no. <c>prova</c> scrive nella sua console «dai», «ora» e
/// «vai» con un luogo di una sottocartella di <c>gioco/livelli</c>: l'oggetto entra nel suo inventario, l'ora cambia per lui, e l'ospite va nel
/// luogo e ci porta tutti, anche <c>senza</c>. Poi <c>senza</c>, che la console non ce l'ha, manda lo stesso una richiesta all'ospite: l'ospite
/// la rifiuta, glielo dice, e il suo inventario non cambia.
/// <para>SNZ-170: <c>prova</c> scrive «piano 1»; l'ospite va all'ingresso del primo piano del dungeon e ci porta tutti, e ognuno costruisce
/// lo stesso piano da sé, col solo nome: le stesse misure dell'ospite.</para>
/// <para>SNZ-243: al piano 1 l'ospite scrive nella mappa del gruppo la zona in cui è arrivato il gruppo, e i due client hanno la stessa mappa;
/// <c>senza</c> estrae la pergamena, e l'ospite e <c>prova</c> la vedono in mano alla sua pedina.</para>
/// </summary>
public partial class ConsoleProbe : Node
{
    private const string Tag = "[test-console]";
    private const string MainScene = "res://scenes/main.tscn";
    private const string Host = "ospite";
    private const string With = "prova";
    private const string Without = "senza";

    // Nello stesso luogo: ognuno al suo posto, accanto agli altri.
    private const float SameRoom = 12f;

    private ProbeOptions _options = null!;
    private Main _main = null!;
    private string _role = "?";
    private string _steps = string.Empty;
    private ulong _deadlineMsec;
    private int _failures;
    private bool _finished;

    private TestPlay? Play => _main is { } main && main.World.GetChildCount() > 0 ? main.World.GetChild(0) as TestPlay : null;

    private MatchSync Match => Play!.GetNode<MatchSync>("Match");

    private LevelTrial Trial => Play!.GetNode<LevelTrial>("LevelTrial");

    private Vector3 Here => Play!.Player.GlobalPosition;

    public override async void _Ready()
    {
        try
        {
            _options = new ProbeOptions(OS.GetCmdlineUserArgs());
            _deadlineMsec = Time.GetTicksMsec() + (ulong)(_options.GetInt("timeout", 200) * 1000);
            _role = _options.Require("name");
            _steps = _options.Require("steps-dir");
            Localization.SetLanguage("it", persist: false);
            if (_role == Host)
            {
                CreateCampaign();
            }

            _main = GD.Load<PackedScene>(MainScene).Instantiate<Main>();
            _main.DebugCommandsOverride = _role != Without;
            AddChild(_main);
            await NextFrame();
            _main.Session.Settings = NetworkSettings.Loopback(_options.RequireInt("port"), _options.GetInt("local-port", 0));
            _main.Session.Transport = new EnetUpnpTransport(() => new FakePortOpener(false, string.Empty));
            await (_role == Host ? RunHost() : RunClient());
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

    // ---------------------------------------------------------------- ospite

    private async Task RunHost()
    {
        var menu = _main.Menu!;
        menu.HostButton.EmitSignal(BaseButton.SignalName.Pressed);
        menu.HostScreen.Picker.CampaignButtons.FirstOrDefault()?.EmitSignal(BaseButton.SignalName.Pressed);
        menu.HostScreen.PlayButton.EmitSignal(BaseButton.SignalName.Pressed);
        await WaitUntil(() => Play?.Play is not null, 30);
        Step("aperta");

        await WaitStep($"{With}-dentro");
        await WaitStep($"{Without}-dentro");
        var seats = _main.Session.JoinedPlayers;
        Check(seats.Count == 2 && seats.Count(seat => seat.DebugCommands) == 1, $"l'ospite sa chi è entrato coi comandi di prova: {string.Join(", ", seats.Select(seat => $"{seat.PeerId} {seat.DisplayName} {seat.DebugCommands}"))}");
        Step("tutti-dentro");

        // «vai» di prova: l'ospite è nel luogo, e tutti accanto a lui.
        var level = await WaitStep($"{With}-vai");
        var built = await WaitUntil(() => Trial.Level?.Plan.Level.Name == level, 30);
        var peers = _main.Session.PeersInWorld.ToList();
        var together = await WaitUntil(() => peers.All(peer => Match.PositionOf(peer) is { } there && there.DistanceTo(Here) < SameRoom), 30);
        Check(built && together, $"«vai {level}» chiesto da {With}: l'ospite è nel luogo ({Trial.Level?.Plan.Level.Name}, in {Format(Here)}) e ci sono tutti: {string.Join(", ", peers.Select(peer => $"{peer} in {Format(Match.PositionOf(peer) ?? Vector3.Inf)}"))}");
        Step("ospite-vai");

        // «piano 1»: l'ospite all'ingresso del piano, tutti accanto a lui, e le misure del piano per chi l'ha costruito da sé.
        var floor = await WaitStep($"{With}-piano");
        built = await WaitUntil(() => Trial.Level?.Plan.Level.Name == floor, 60);
        together = await WaitUntil(() => peers.All(peer => Match.PositionOf(peer) is { } there && there.DistanceTo(Here) < SameRoom), 30);
        Check(built && together, $"«piano 1» chiesto da {With}: l'ospite è in {Trial.Level?.Plan.Level.Name} ({Format(Here)}) e ci sono tutti: {string.Join(", ", peers.Select(peer => $"{peer} in {Format(Match.PositionOf(peer) ?? Vector3.Inf)}"))}");
        Step("ospite-piano", FloorSize());

        // SNZ-243: la mappa del piano la scrive l'ospite, e la sanno tutti; chi estrae la pergamena la mostra a tutti.
        var written = await WaitUntil(() => KnownHere() != string.Empty, 15);
        Check(written, "al piano 1 l'ospite non ha scritto nella mappa la zona in cui è arrivato il gruppo");
        Step("ospite-mappa", KnownHere());
        await WaitStep($"{Without}-mappa");
        var held = await WaitUntil(() => peers.Any(Match.ReadsMap) && Match.Avatars.Values.OfType<PlayerAvatar>().Count(HoldsOpenMap) == 1, 15);
        Check(held, "l'ospite non vede la pergamena in mano a chi l'ha estratta");
        Step("ospite-vede-mappa");

        await WaitStep($"{Without}-fatto");

        // Si esce uno alla volta: chi esce mentre l'ospite dice all'altro chi è rimasto farebbe un errore del motore.
        Step($"{Without}-esci");
        await WaitUntil(() => _main.Session.PeersInWorld.Count == 1, 30);
        Step("fine");
        await Delay(1);
    }

    // ---------------------------------------------------------------- client

    private async Task RunClient()
    {
        var menu = _main.Menu!;
        menu.JoinButton.EmitSignal(BaseButton.SignalName.Pressed);
        menu.JoinScreen.Address.Text = $"127.0.0.1:{_options.RequireInt("port")}";
        menu.JoinScreen.JoinButton.EmitSignal(BaseButton.SignalName.Pressed);
        if (!await WaitUntil(() => Play is not null && Match.HostInWorld, 60))
        {
            throw new InvalidOperationException("non è entrato nella partita");
        }

        await WaitUntil(() => _main.JoinCreation is not null, 60);
        var screen = _main.JoinCreation ?? throw new InvalidOperationException("l'ospite non chiede di creare il personaggio");
        screen.CharacterNameEdit.Text = _role;
        screen.CharacterNameEdit.EmitSignal(LineEdit.SignalName.TextChanged, _role);
        screen.CreateButton.EmitSignal(BaseButton.SignalName.Pressed);
        if (!await WaitUntil(() => Play?.Play?.Carried is not null, 60))
        {
            throw new InvalidOperationException("non gioca col suo personaggio");
        }

        var answers = new List<DebugCommandOutcome>();
        Match.DebugCommandAnswered += answers.Add;
        Step($"{_role}-dentro");
        await WaitStep("tutti-dentro");
        if (_role == With)
        {
            await Commands(answers);
        }
        else
        {
            await Refused(answers);
        }

        await WaitStep(_role == Without ? $"{Without}-esci" : "fine");
    }

    // La console di chi ha i comandi di prova: «dai», «ora» e «vai», eseguiti dall'ospite.
    private async Task Commands(List<DebugCommandOutcome> answers)
    {
        var console = Play!.CommandConsole;
        Check(console is not null, "con i comandi di prova la console c'è");
        if (console is null)
        {
            return;
        }

        var item = _main.Simulation!.Content.Items.All.First(definition => definition.MaxStack >= 2);
        var before = Held(item.Id.Value);
        console.Enter($"dai {item.Id.Value} 2");
        var given = await WaitUntil(() => answers.Count > 0 && Held(item.Id.Value) == before + 2, 15);
        Check(given && answers[0] is { Done: true, Key: DebugCommands.GiveKey } && console.Lines.LastOrDefault()?.Contains(item.Id.Value, StringComparison.Ordinal) == true,
            $"«dai {item.Id.Value} 2»: nell'inventario {Held(item.Id.Value)}, prima {before}; l'ospite risponde {answers.FirstOrDefault()?.Key}, la console dice «{console.Lines.LastOrDefault()}»");

        console.Enter("ora 21:00");
        var calendar = _main.Simulation.State.Calendar;
        var clock = await WaitUntil(() => calendar.Now is { Hour: 21 }, 15);
        Check(clock, $"«ora 21:00»: l'orologio di questo client dice {calendar.Now}");

        var level = Play.Levels!.All.Where(level => level.File.Contains('/', StringComparison.Ordinal)).OrderBy(level => level.Name, StringComparer.Ordinal).First().Name;
        console.Enter($"vai {level}");
        Step($"{With}-vai", level);
        await Arrive(level);
        await WaitStep("ospite-vai");

        var floor = Trial.Floors!.Floors!.PlaceOf(1);
        console.Enter("piano 1");
        Step($"{With}-piano", floor);
        await SameFloor(floor);
    }

    // Il piano del gruppo, costruito anche qui dal solo nome: lo stesso dell'ospite; e la sua mappa, detta dall'ospite (SNZ-243).
    private async Task SameFloor(string floor)
    {
        await Arrive(floor);
        var size = await WaitStep("ospite-piano");
        Check(size == FloorSize(), $"{floor} qui è {FloorSize()}, dall'ospite {size}");
        var known = await WaitStep("ospite-mappa");
        var same = await WaitUntil(() => KnownHere() == known, 15);
        Check(same, $"la mappa del piano qui ha le zone «{KnownHere()}», dall'ospite «{known}»");
        if (_role == Without)
        {
            // Estrae la pergamena: in mano per sé, e gli altri la vedono.
            Play!.Player.ToggleMap();
            Check(Play.Player.ReadsMap, "al piano 1 la pergamena non si estrae");
            Step($"{Without}-mappa");
            await WaitStep("ospite-vede-mappa");
            await WaitStep($"{With}-vede-mappa");
            Play.Player.ToggleMap();
        }
        else
        {
            await WaitStep($"{Without}-mappa");
            var seen = await WaitUntil(() => Match.Avatars.Values.OfType<PlayerAvatar>().Count(HoldsOpenMap) == 1, 15);
            Check(seen, "chi è nel piano non vede la pergamena in mano a chi l'ha estratta");
            Step($"{With}-vede-mappa");
        }
    }

    // La pedina con la pergamena in mano, aperta (SNZ-243).
    private static bool HoldsOpenMap(PlayerAvatar pawn) =>
        pawn.IsReadingMap && pawn.FindChild("MapScroll", true, false) is MapScroll { Visible: true, Openness: >= 1f };

    // Le zone scritte nella mappa del piano aperto, in ordine: vuoto fuori dai piani.
    private string KnownHere() =>
        Trial.Level?.Plan.Level.Name is { } name && Trial.Floors is { Dungeon: { } dungeon } floors && floors.FloorOf(name) is { } floor && Match.DungeonMap is { } map
            ? string.Join(',', map.Charts.Known(dungeon, DungeonFloorPlaces.Week, floor))
            : string.Empty;

    private string FloorSize() =>
        Trial.Level?.Plan is { } plan ? string.Create(CultureInfo.InvariantCulture, $"{plan.Level.Width}x{plan.Level.Depth} {plan.Pieces.Count} pezzi {plan.Markers.Count} marcatori") : "-";

    // Chi non ha i comandi di prova: niente console, e l'ospite rifiuta la richiesta mandata lo stesso.
    private async Task Refused(List<DebugCommandOutcome> answers)
    {
        Check(Play!.CommandConsole is null, "senza i comandi di prova la console non c'è");
        var level = await WaitStep($"{With}-vai");
        await Arrive(level);
        await WaitStep("ospite-vai");
        await SameFloor(await WaitStep($"{With}-piano"));

        var item = _main.Simulation!.Content.Items.All.First(definition => definition.MaxStack >= 2);
        var before = Held(item.Id.Value);
        Check(Match.RequestDebugCommand(new DebugCommandRequest($"dai {item.Id.Value} 2")), "la richiesta parte lo stesso");
        var answered = await WaitUntil(() => answers.Count > 0, 15);
        await Delay(1);
        Check(answered && answers[0] is { Done: false, Key: DebugCommands.RefusedKey } && Held(item.Id.Value) == before,
            $"l'ospite rifiuta il comando di chi non ha i comandi di prova: risponde {answers.FirstOrDefault()?.Key} ({answers.FirstOrDefault()?.Done}), nell'inventario {Held(item.Id.Value)}, prima {before}");
        Step($"{Without}-fatto");
    }

    // Il gruppo è nel luogo: costruito anche qui, e gli altri accanto.
    private async Task Arrive(string level)
    {
        var arrived = await WaitUntil(() => Trial.Level?.Plan.Level.Name == level && Trial.Level.GlobalPosition.DistanceTo(Here) < 300f + Trial.Level.Plan.Level.Width + Trial.Level.Plan.Level.Depth, 30);
        var seen = await WaitUntil(() => Match.Avatars.Count == 2 && Match.Avatars.Values.All(pawn => pawn.GlobalPosition.DistanceTo(Here) < SameRoom), 20);
        Check(arrived && seen, $"è in {level} con gli altri: lui in {Format(Here)}, gli altri {string.Join(", ", Match.Avatars.Select(pawn => $"{pawn.Key} in {Format(pawn.Value.GlobalPosition)}"))}");
    }

    private int Held(string item) => Play?.Play?.Carried?.Inventory.Slots.Where(pile => pile?.ItemId.Value == item).Sum(pile => pile!.Quantity) ?? 0;

    // ---------------------------------------------------------------- comuni

    /// <summary>La partita salvata dell'ospite, col suo personaggio nella scena di prova.</summary>
    private static void CreateCampaign()
    {
        var content = GameComposition.Compose(new GodotContentSource("res://dati")).Value.Content;
        var storage = SaveLocation.OpenStorage();
        var member = new CampaignMember(new SettingsStore(storage).LoadOrCreate(Guid.NewGuid).Value.MemberId, "Ospite");
        var request = new NewGameRequest("Prova console", "Ospite", new("human"), new("warrior"), new("blacksmith"));
        var store = new CampaignStore(storage, content);
        var created = NewGame.Create(store, content, Guid.NewGuid(), "Prova console", request.ToCharacter(Guid.NewGuid(), member, new CharacterLocation("test_play", 0f, 0f, 0f)), "test", DateTimeOffset.Now);
        if (!created.IsSuccess)
        {
            throw new InvalidOperationException($"partita di prova non creata: {string.Join("; ", created.Errors)}");
        }
    }

    private static string Format(Vector3 at) => string.Create(CultureInfo.InvariantCulture, $"({at.X:0.00}, {at.Y:0.00}, {at.Z:0.00})");

    private void Step(string name, string content = "ok") => StepFiles.WriteAtomically(Path.Combine(_steps, name + ".txt"), content);

    private async Task<string> WaitStep(string name)
    {
        var path = Path.Combine(_steps, name + ".txt");
        if (!await WaitUntil(() => File.Exists(path), _options.GetInt("timeout", 200)))
        {
            throw new TimeoutException($"il passo «{name}» non è arrivato");
        }

        return StepFiles.ReadAllText(path);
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
