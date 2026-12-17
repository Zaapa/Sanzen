using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Levels;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Building;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Save;
using Sanzen.Gameplay;
using Sanzen.Net;
using Sanzen.Net.Transport;
using Sanzen.World;

namespace Sanzen.Tests.Net;

/// <summary>
/// La prova a più processi della costruzione sui lotti (SNZ-26), lanciata solo da strumenti/test-costruire: decide l'ospite. Il
/// <c>cliente</c> entra nel campo base vero, riceve monete e minerale coi comandi di prova, chiede il Laboratorio senza abbastanza e l'ospite
/// glielo rifiuta (niente cambia); poi chiede la Fucina sul lotto 18_38, e l'ospite la costruisce: il costo è tolto al cliente, l'edificio è sul
/// lotto per tutti e due, e la partita salvata dell'ospite lo porta. La Fucina chiesta di nuovo, su un altro lotto, è rifiutata. Il cliente
/// esce e <c>ritorno</c>, con la stessa cartella, rientra: trova la Fucina sul lotto e le monete che gli erano rimaste.
/// </summary>
public partial class BuildProbe : Node
{
    private const string Tag = "[test-costruire]";
    private const string MainScene = "res://scenes/main.tscn";
    private const string Host = "ospite";
    private const string Client = "cliente";
    private const string Back = "ritorno";
    private const string Plot = "18_38";
    private const string OtherPlot = "58_58";
    private const int Coins = 70;
    private const int Ore = 8;

    // Dove l'ospite comincia: al campo base vero, come la persona (lo stesso punto di test-gruppo).
    private static readonly CharacterLocation HostStart = new("campo_base", 31.5f, 0f, 60.5f);
    private static readonly StructureId Forge = new("forge");
    private static readonly StructureId Laboratory = new("laboratory");

    private ProbeOptions _options = null!;
    private Main _main = null!;
    private string _role = "?";
    private string _steps = string.Empty;
    private ulong _deadlineMsec;
    private int _failures;
    private bool _finished;

    private TestPlay? Play => _main is { } main && main.World.GetChildCount() > 0 ? main.World.GetChild(0) as TestPlay : null;

    private MatchSync Match => Play!.GetNode<MatchSync>("Match");

    private GamePlaces Places => Play!.Places!;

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
            _main.DebugCommandsOverride = true;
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
        Check(Places.Current?.Name == HostStart.LocationId && FreePlots().Count == 4, $"l'ospite è nel campo base ({Places.Current?.Name}) coi lotti liberi {string.Join(", ", FreePlots())}");
        Step("aperta");

        await WaitStep($"{Client}-costruito");
        await SeesTheForge();
        var saved = new CampaignStore(SaveLocation.OpenStorage(), _main.Simulation!.Content).Load(_main.Campaign!.CampaignId);
        Check(saved.IsSuccess && saved.Value.BaseCamp!.Plots.SequenceEqual([new CampaignPlot(Plot, Forge)]),
            $"la partita salvata dell'ospite ha la Fucina sul lotto: {(saved.IsSuccess ? string.Join(", ", saved.Value.BaseCamp!.Plots) : saved.Errors[0].ToString())}");
        Step("ospite-visto");

        await WaitStep($"{Client}-fatto");
        Step($"{Client}-esci");
        await WaitUntil(() => _main.Session.PeersInWorld.Count == 0, 30);
        Step($"{Back}-vieni");
        await WaitStep($"{Back}-visto");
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

        if (_role == Client)
        {
            await WaitUntil(() => _main.JoinCreation is not null, 60);
            var screen = _main.JoinCreation ?? throw new InvalidOperationException("l'ospite non chiede di creare il personaggio");
            screen.CharacterNameEdit.Text = _role;
            screen.CharacterNameEdit.EmitSignal(LineEdit.SignalName.TextChanged, _role);
            screen.CreateButton.EmitSignal(BaseButton.SignalName.Pressed);
        }

        if (!await WaitUntil(() => Play?.Play?.Carried is not null && Places.Current is not null, 60))
        {
            throw new InvalidOperationException("non gioca col suo personaggio");
        }

        if (_role == Client)
        {
            await Builds();
            Step($"{Client}-fatto");
            await WaitStep($"{Client}-esci");
        }
        else
        {
            await SeesTheForge();
            Check(Held("coin") == Coins - 60 && Held("iron_ore") == Ore - 8, $"rientrato ha {Held("coin")} monete e {Held("iron_ore")} minerali, attesi {Coins - 60} e {Ore - 8}");
            Step($"{Back}-visto");
            await WaitStep("fine");
        }
    }

    // Monete e minerale dai comandi di prova; il Laboratorio senza abbastanza, rifiutato; la Fucina, costruita; di nuovo, rifiutata.
    private async Task Builds()
    {
        Check(Places.Current?.Name == HostStart.LocationId && FreePlots().Count == 4, $"il cliente è nel campo base ({Places.Current?.Name}) coi lotti liberi {string.Join(", ", FreePlots())}");
        var outcomes = new List<DebugCommandOutcome>();
        Match.DebugCommandAnswered += outcomes.Add;
        Match.RequestDebugCommand(new DebugCommandRequest($"dai coin {Coins}"));
        Match.RequestDebugCommand(new DebugCommandRequest($"dai iron_ore {Ore}"));
        var given = await WaitUntil(() => Held("coin") == Coins && Held("iron_ore") == Ore, 15);
        Check(given, $"coi comandi di prova ha {Held("coin")} monete e {Held("iron_ore")} minerali ({string.Join(", ", outcomes.Select(outcome => outcome.Key))})");

        var work = (IStructureBuild)Match.Items!;
        var answers = new List<string?>();
        work.Answered += answers.Add;

        work.Build(OtherPlot, Laboratory);
        await WaitUntil(() => answers.Count > 0, 15);
        await Delay(0.5);
        Check(answers.FirstOrDefault() == BuildingErrorCodes.MissingCost && Held("coin") == Coins && FreePlots().Count == 4 && !Match.BaseCamp!.Built.IsBuilt(Laboratory),
            $"il Laboratorio senza abbastanza: l'ospite risponde {answers.FirstOrDefault()}, restano {Held("coin")} monete e {FreePlots().Count} lotti liberi");

        answers.Clear();
        work.Build(Plot, Forge);
        await WaitUntil(() => answers.Count > 0, 15);
        Check(answers.FirstOrDefault() == IStructureBuild.Built, $"la Fucina: l'ospite risponde {answers.FirstOrDefault()}");
        await WaitUntil(() => Held("coin") == Coins - 60, 10);
        Check(Held("coin") == Coins - 60 && Held("iron_ore") == Ore - 8, $"dopo la Fucina restano {Held("coin")} monete e {Held("iron_ore")} minerali");
        await SeesTheForge();
        Step($"{Client}-costruito");
        await WaitStep("ospite-visto");

        await UsesFromFar();

        answers.Clear();
        work.Build(OtherPlot, Forge);
        await WaitUntil(() => answers.Count > 0, 15);
        Check(answers.FirstOrDefault() == BuildingErrorCodes.AlreadyBuilt && Held("coin") == Coins - 60, $"la Fucina di nuovo: l'ospite risponde {answers.FirstOrDefault()}, restano {Held("coin")} monete");
    }

    // SNZ-230: da dove sta (14 m dal lotto della Fucina, lontano) il cliente non lavora e non prende dal deposito: l'ospite rifiuta con un codice
    // e niente cambia. Anche il Laboratorio, che non è costruito, ha il suo no: l'ospite non guarda solo la distanza.
    private async Task UsesFromFar()
    {
        var work = (IRecipeWork)Match.Items!;
        var answers = new List<string?>();
        work.Answered += answers.Add;
        var ore = Held("iron_ore");

        work.Craft(new RecipeId("iron_helmet"));
        await WaitUntil(() => answers.Count > 0, 15);
        Check(answers.FirstOrDefault() == BuildingErrorCodes.StructureTooFar && Held("iron_ore") == ore && Held("iron_helmet") == 0,
            $"lavora alla Fucina da lontano: l'ospite risponde {answers.FirstOrDefault()}, minerali {Held("iron_ore")} (erano {ore})");

        // La copia del deposito è solo del cliente: la pila c'è qui e non sull'ospite, che comunque non guarda nemmeno la pila.
        answers.Clear();
        Match.Items!.Stores!.Of(Forge)!.Set(0, new ItemPile(Guid.NewGuid(), new ItemId("iron_helmet"), 1));
        work.TakeFromStore(Forge, 0);
        await WaitUntil(() => answers.Count > 0, 15);
        Check(answers.FirstOrDefault() == BuildingErrorCodes.StructureTooFar && Held("iron_helmet") == 0,
            $"prende dal deposito della Fucina da lontano: l'ospite risponde {answers.FirstOrDefault()}, elmi {Held("iron_helmet")}");
        Match.Items.Stores.Of(Forge)!.Set(0, null);

        answers.Clear();
        Match.Items.Stores.Of(Laboratory)!.Set(0, new ItemPile(Guid.NewGuid(), new ItemId("iron_helmet"), 1));
        work.TakeFromStore(Laboratory, 0);
        await WaitUntil(() => answers.Count > 0, 15);
        Check(answers.FirstOrDefault() == BuildingErrorCodes.StructureNotBuilt && Held("iron_helmet") == 0,
            $"prende dal deposito del Laboratorio non costruito: l'ospite risponde {answers.FirstOrDefault()}");
        Match.Items.Stores.Of(Laboratory)!.Set(0, null);
        work.Answered -= answers.Add;
    }

    // La Fucina è sul lotto: ricostruito il campo, il lotto non c'è più e c'è la sua incudine.
    private async Task SeesTheForge()
    {
        var seen = await WaitUntil(
            () => Match.BaseCamp?.Built.On(Plot) == Forge && Places.Level is { } level && !FreePlots().Contains(Plot)
                && level.Plan.Markers.Any(marker => marker is { Kind: LevelMarkerKind.Structure, Id: "forge" }),
            20);
        Check(seen, $"vede la Fucina sul lotto {Plot}: sul lotto {Match.BaseCamp?.Built.On(Plot)?.Value}, lotti liberi {string.Join(", ", FreePlots())}");
    }

    private List<string> FreePlots() => Places.Level is { } level ? [.. Plots.Of(level.Plan.Markers).Select(Plots.IdOf)] : [];

    private int Held(string item) => Play?.Play?.Carried?.Inventory.Slots.Where(pile => pile?.ItemId.Value == item).Sum(pile => pile!.Quantity) ?? 0;

    // ---------------------------------------------------------------- comuni

    /// <summary>La partita salvata dell'ospite, col suo personaggio al campo base.</summary>
    private static void CreateCampaign()
    {
        var content = GameComposition.Compose(new GodotContentSource("res://dati")).Value.Content;
        var storage = SaveLocation.OpenStorage();
        var member = new CampaignMember(new SettingsStore(storage).LoadOrCreate(Guid.NewGuid).Value.MemberId, "Ospite");
        var request = new NewGameRequest("Prova costruire", "Ospite", new("human"), new("warrior"), new("blacksmith"));
        var store = new CampaignStore(storage, content);
        var created = NewGame.Create(store, content, Guid.NewGuid(), "Prova costruire", request.ToCharacter(Guid.NewGuid(), member, HostStart), "test", DateTimeOffset.Now);
        if (!created.IsSuccess)
        {
            throw new InvalidOperationException($"partita di prova non creata: {string.Join("; ", created.Errors)}");
        }
    }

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
