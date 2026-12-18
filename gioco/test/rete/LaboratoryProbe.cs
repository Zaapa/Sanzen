using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Rules.Crafting;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Save;
using Sanzen.Gameplay;
using Sanzen.Net;
using Sanzen.Net.Transport;
using Sanzen.World;

namespace Sanzen.Tests.Net;

/// <summary>
/// La prova a più processi del lavoro a mano al Laboratorio (SNZ-283, MINIGIOCO_ALCHIMISTA §7): l'ospite e un client, ognuno una copia del
/// gioco con la scena principale vera, Alchimisti tutti e due. Lina, da client, lavora a mano una pozione di vigore con
/// <see cref="IHandwork"/>, come farà l'interfaccia (SNZ-284), e l'ospite guarda. I messaggi sono quelli del fabbro: il Laboratorio è di Lina,
/// e l'ospite non lo usa; il versamento del mortaio toglie gli ingredienti meno il risparmio, e il lavoro aperto sta nel salvataggio; alla fine
/// l'ospite calcola il Capolavoro (col calderone, che conta anche la mescolata) e mette nel deposito le boccette, con quella in più tirata dal
/// suo seme. L'ospite vede i battiti del mortaio, gli stadi del calderone col colore della pozione, i tagli e il riempimento dell'alambicco;
/// uno stadio che il calderone non ha non arriva. Le ricette di oggi non hanno ancora il loro <c>handwork</c> (lo scrive la card dei dati): la
/// prova lo dà alla pozione di vigore, coi colori del calderone e gli stadi corti, uguale per i due processi. I processi si aspettano coi file
/// dei passi nella cartella comune. Tutto sul loopback, con le porte date da strumenti/test-laboratorio, l'unico che la lancia.
/// </summary>
public partial class LaboratoryProbe : Node
{
    private const string Tag = "[test-laboratorio]";
    private const string MainScene = "res://scenes/main.tscn";
    private const string DataDirectory = "res://dati";
    private const string CampaignName = "Prova laboratorio";
    private const string HostName = "Ospite";
    private const string Lina = "Lina";
    private const double StepTimeoutSec = 60;

    // Gli stadi del calderone della prova durano poco: la prova non aspetta 28 s.
    private const double StageSeconds = 2.0;

    // Il margine sopra i minimi delle fasi: l'ospite misura da quando risponde, quindi il client che aspetta il minimo da quando riceve passa.
    private const double Margin = 0.4;

    // I battiti del mortaio della prova.
    private const int Beats = 6;

    // I colori del calderone della pozione della prova, uno per stadio.
    private static readonly string[] Colors = ["#3a6a8a", "#d0a020"];

    private static readonly ItemId Herb = new("healing_herb");
    private static readonly ItemId Ore = new("iron_ore");
    private static readonly ItemId Vigor = new("vigor_potion");
    private static readonly StructureId Laboratory = new("laboratory");
    private static readonly RecipeId VigorRecipe = new("vigor_potion");
    private static readonly JobId Alchemist = new("alchemist");

    private ProbeOptions _options = null!;
    private string _role = "?";
    private string _steps = string.Empty;
    private ulong _deadlineMsec;
    private int _failures;
    private bool _finished;
    private Main _main = null!;
    private readonly List<HandworkReply> _replies = [];
    private readonly List<string?> _answers = [];
    private readonly List<(HandworkGesture Gesture, HandworkHit Hit)> _gestures = [];
    private readonly List<(int Stage, string Color)> _stages = [];

    private TestPlay? Play => _main.World.GetChildCount() > 0 ? _main.World.GetChild(0) as TestPlay : null;

    private MatchSync Match => Play!.GetNode<MatchSync>("Match");

    private MatchItems Items => Match.Items ?? throw new InvalidOperationException("la partita non ha gli oggetti");

    private CharacterInventory Mine => Play!.Play!.Carried!.Inventory;

    private HandworkRules Rules => new(_main.Simulation!.Content.Parameters.Crafting);

    private RecipeDef VigorDef => _main.Simulation!.Content.Recipes.Get(VigorRecipe);

    public override async void _Ready()
    {
        try
        {
            _options = new ProbeOptions(OS.GetCmdlineUserArgs());
            _deadlineMsec = Time.GetTicksMsec() + (ulong)(_options.GetInt("timeout", 180) * 1000);
            _role = _options.Require("name");
            _steps = _options.Require("steps-dir");
            Localization.SetLanguage("it", persist: false);
            var content = LaboratoryContent();
            if (_role == "ospite")
            {
                CreateCampaign(content);
            }

            _main = GD.Load<PackedScene>(MainScene).Instantiate<Main>();
            _main.ContentSource = content;
            _main.StartsInTestScene = true;
            AddChild(_main);
            await NextFrame();
            _main.Session.Settings = NetworkSettings.Loopback(_options.RequireInt("port"), _options.GetInt("local-port", 0));
            _main.Session.Transport = new EnetUpnpTransport(() => new FakePortOpener(false, string.Empty));
            switch (_role)
            {
                case "ospite":
                    await RunHost();
                    break;
                case "lina":
                    await RunLina();
                    break;
                default:
                    throw new ArgumentException("--name sconosciuto");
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

    // ---------------------------------------------------------------- ospite: guarda

    private async Task RunHost()
    {
        var session = _main.Session;
        var menu = _main.Menu!;
        menu.HostButton.EmitSignal(BaseButton.SignalName.Pressed);
        menu.HostScreen.Picker.CampaignButtons.FirstOrDefault()?.EmitSignal(BaseButton.SignalName.Pressed);
        var campaignId = session.CampaignId!.Value;
        menu.HostScreen.PlayButton.EmitSignal(BaseButton.SignalName.Pressed);
        await WaitUntil(() => Play?.Play is not null, StepTimeoutSec);
        Listen();
        Items.GestureSeen += (peer, gesture, hit) => _gestures.Add((gesture, hit));
        Items.StageSeen += (peer, stage, color) => _stages.Add((stage, color));
        Carry((Herb, 4), (Ore, 2));
        Step("aperta");

        // 1. Il Laboratorio è di Lina: l'ospite non ci lavora a mano né col clic, e i suoi ingredienti restano.
        await WaitStep("lina-al-lavoro");
        var turn = Items.WorkAt(Laboratory);
        Check(turn is { IsOwn: false, Peer: > 1 } && turn.Recipe == VigorRecipe, $"l'ospite vede il Laboratorio occupato da Lina ({turn})");
        Items.StartHandwork(VigorRecipe);
        var busy = _replies.LastOrDefault();
        Items.Craft(VigorRecipe);
        var craftBusy = _answers.LastOrDefault();
        Check(busy is { Step: HandworkReplyStep.Start, Refusal: CraftingErrorCodes.StructureBusy } && craftBusy == CraftingErrorCodes.StructureBusy && Count(Herb) == 4,
            $"l'ospite non usa il Laboratorio occupato: a mano «{busy?.Refusal}», col clic «{craftBusy}», erbe {Count(Herb)}");
        Step("ospite-respinto");

        // 2. I battiti del mortaio di Lina arrivano qui, col loro esito. Dopo il versamento il lavoro aperto di Lina sta nella partita su disco,
        // con gli ingredienti già tolti.
        await WaitStep("lina-versato");
        await WaitUntil(() => _gestures.Count >= Beats, 5);
        Check(_gestures.SequenceEqual([.. Enumerable.Repeat((HandworkGesture.Beat, HandworkHit.Perfect), Beats - 1), (HandworkGesture.Beat, HandworkHit.Good)]),
            $"l'ospite vede i battiti di Lina: {string.Join(", ", _gestures)}");
        var open = Load(campaignId)?.OpenHandwork ?? [];
        Check(open.Count == 1 && open[0].RecipeId == VigorRecipe && open[0].StructureId == Laboratory && open[0].CharacterId == CharacterOf(Lina)
              && Truth(Lina, Herb) == 3 && Truth(Lina, Ore) == 1,
            $"il lavoro aperto di Lina è su disco: {string.Join(", ", open)}; erbe {Truth(Lina, Herb)}, minerali {Truth(Lina, Ore)}");
        Step("ospite-visto-versato");

        // 3. Gli stadi del calderone arrivano col colore della pozione, quello che non c'è no; poi i tagli e il riempimento dell'alambicco.
        await WaitStep("lina-gesti");
        await WaitUntil(() => _stages.Count >= 2 && _gestures.Count >= Beats + 3, 5);
        await NextFrame();
        Check(_stages.SequenceEqual([(0, Colors[0]), (1, Colors[1])]), $"l'ospite vede gli stadi del calderone col colore: {string.Join(", ", _stages)}");
        Check(_gestures.Skip(Beats).SequenceEqual([(HandworkGesture.Cut, HandworkHit.Perfect), (HandworkGesture.Cut, HandworkHit.Perfect), (HandworkGesture.Fill, HandworkHit.Perfect)]),
            $"l'ospite vede i tagli e il riempimento: {string.Join(", ", _gestures.Skip(Beats))}");
        Step("ospite-visto-gesti");

        // 4. Il Capolavoro di Lina è nel deposito, deciso qui: due boccette, con quella in più, e 30 di esperienza del job.
        await WaitStep("lina-finito");
        var masterwork = InStore(Vigor, ItemGrade.Masterwork);
        Check(masterwork == 2 && Items.WorkAt(Laboratory) is null && JobOf(Lina) == 30,
            $"dopo il lavoro di Lina: Capolavori nel deposito {masterwork}, Laboratorio {Items.WorkAt(Laboratory)?.ToString() ?? "libero"}, esperienza {JobOf(Lina)}");
        Step("ospite-visto-finito");
    }

    // ---------------------------------------------------------------- Lina: lavora

    private async Task RunLina()
    {
        await Enter(Lina);
        Listen();
        Carry((Herb, 4), (Ore, 2));
        await WaitUntil(() => Items.Stores?.Of(Laboratory) is not null, 5);
        var handwork = VigorDef.Handwork!;

        // 1. Comincia: il Laboratorio è suo, col seme dell'ospite; niente si toglie.
        var start = await Ask(() => Items.StartHandwork(VigorRecipe), HandworkReplyStep.Start);
        var since = Time.GetTicksMsec();
        await WaitUntil(() => Items.WorkAt(Laboratory) is { IsOwn: true }, 5);
        Check(start is { Refusal: null, IsOpen: true } && Items.WorkAt(Laboratory) is { IsOwn: true } && Count(Herb) == 4,
            $"Lina comincia a mano: «{start?.Refusal}», seme {start?.Seed}, Laboratorio {Items.WorkAt(Laboratory)}, erbe {Count(Herb)} (niente tolto)");
        Step("lina-al-lavoro");
        await WaitStep("ospite-respinto");

        // 2. Il mortaio, tutti i battiti perfetti, e il versamento: col 30% risparmiato si tolgono un'erba di due e il minerale. Chi guarda vede
        // i battiti (l'ultimo, solo per lui, buono: l'esito viaggia).
        var grind = Report(0, 0, [.. Enumerable.Repeat(HandworkHit.Perfect, Beats)]);
        for (var beat = 0; beat < Beats; beat++)
        {
            Items.ShowGesture(HandworkGesture.Beat, beat < Beats - 1 ? HandworkHit.Perfect : HandworkHit.Good);
            await NextFrame();
        }

        await WaitFor(since, Rules.LeastSeconds(handwork.Phases[0], grind));
        var pour = await Ask(() => Items.Pour(grind), HandworkReplyStep.Pour);
        var poured = Time.GetTicksMsec();
        await WaitUntil(() => Count(Herb) == 3, 5);
        Check(pour is { Refusal: null, IsOpen: true } && pour.Taken.SequenceEqual([new RecipeItem(Herb, 1), new RecipeItem(Ore, 1)]) && Count(Herb) == 3 && Count(Ore) == 1,
            $"il versamento: «{pour?.Refusal}», tolti {string.Join(", ", pour?.Taken ?? [])}, erbe {Count(Herb)}, minerali {Count(Ore)}");
        Step("lina-versato");
        await WaitStep("ospite-visto-versato");

        // 3. Il calderone passa per i suoi due stadi (uno stadio che non ha non conta), poi l'alambicco: i due tagli e il riempimento.
        Items.ShowStage(7);
        Items.ShowStage(0);
        Items.ShowStage(1);
        Items.ShowGesture(HandworkGesture.Cut, HandworkHit.Perfect);
        await NextFrame();
        Items.ShowGesture(HandworkGesture.Cut, HandworkHit.Perfect);
        await NextFrame();
        Items.ShowGesture(HandworkGesture.Fill, HandworkHit.Perfect);
        Step("lina-gesti");
        await WaitStep("ospite-visto-gesti");

        // 4. Il calderone col calore e la mescolata sempre nella fascia, e l'alambicco perfetto: il Capolavoro, deciso dall'ospite, con la
        // boccetta in più, tirata dal seme che l'ospite ha dato all'inizio (col Capolavoro c'è sempre).
        var stages = StageSeconds * HandworkRules.BrewStagesOf(handwork);
        List<HandworkPhaseReport> rest = [Report(stages, stages), Report(0, 0, HandworkHit.Perfect, HandworkHit.Perfect, HandworkHit.Perfect)];
        var least = handwork.Phases.Skip(1).Select((phase, index) => Rules.LeastSeconds(phase, rest[index])).Sum();
        await WaitFor(poured, least);
        var done = await Ask(() => Items.FinishHandwork(rest), HandworkReplyStep.Finish);
        await WaitUntil(() => Items.WorkAt(Laboratory) is null && InStore(Vigor, ItemGrade.Masterwork) == 2, 5);
        await WaitUntil(() => OwnJob() == 30, 5);
        Check(done is { Refusal: null, IsOpen: false, Grade: ItemGrade.Masterwork, Score: 100, Experience: 30, ExtraProducts: 1 }
              && done.ExtraProducts == Rules.ExtraProductsOf(handwork, ItemGrade.Masterwork, start!.Seed)
              && Items.WorkAt(Laboratory) is null && InStore(Vigor, ItemGrade.Masterwork) == 2 && OwnJob() == 30,
            $"la fine: «{done?.Refusal}», {done?.Grade} {done?.Score}, boccette in più {done?.ExtraProducts}, esperienza {done?.Experience} (sua {OwnJob()}), Capolavori nel deposito {InStore(Vigor, ItemGrade.Masterwork)}");
        Step("lina-finito");
        await WaitStep("ospite-visto-finito");
    }

    // ---------------------------------------------------------------- comuni

    // I dati del gioco, con il lavoro a mano della pozione di vigore: il mortaio, il calderone a due stadi coi suoi colori, l'alambicco.
    private static MemoryContentSource LaboratoryContent()
    {
        var recipes = JsonNode.Parse(Godot.FileAccess.GetFileAsString($"{DataDirectory}/ricette.json"))!.AsObject();
        recipes["entries"]!.AsArray().Single(entry => entry!["id"]!.GetValue<string>() == VigorRecipe.Value)!["handwork"] = JsonNode.Parse($$"""
            { "phases": [ { "type": "grind", "beats": {{Beats}} }, { "type": "brew", "heat": [ "medium", "high" ] }, { "type": "distill" } ] }
            """);
        var items = JsonNode.Parse(Godot.FileAccess.GetFileAsString($"{DataDirectory}/oggetti.json"))!.AsObject();
        items["entries"]!.AsArray().Single(entry => entry!["id"]!.GetValue<string>() == Vigor.Value)!["brewColors"] = new JsonArray([.. Colors.Select(color => JsonValue.Create(color))]);
        var parameters = JsonNode.Parse(Godot.FileAccess.GetFileAsString($"{DataDirectory}/{ContentLoader.ParametersFile}"))!.AsObject();
        parameters["crafting"]!["handwork"]!["brew"]!["stageSeconds"] = StageSeconds;
        return MemoryContentSource.FromDirectory(DataDirectory, new Dictionary<string, string>
        {
            ["ricette.json"] = recipes.ToJsonString(),
            ["oggetti.json"] = items.ToJsonString(),
            [ContentLoader.ParametersFile] = parameters.ToJsonString(),
        });
    }

    private void Listen()
    {
        Items.HandworkAnswered += _replies.Add;
        Items.Answered += _answers.Add;
    }

    /// <summary>Fa la richiesta e aspetta la sua risposta.</summary>
    private async Task<HandworkReply?> Ask(Action request, HandworkReplyStep step)
    {
        var before = _replies.Count;
        request();
        await WaitUntil(() => _replies.Count > before, 10);
        var reply = _replies.Skip(before).FirstOrDefault(reply => reply.Step == step);
        Log($"risposta {step}: «{reply?.Refusal}», aperto {reply?.IsOpen}, grado {reply?.Grade}, punteggio {reply?.Score}");
        return reply;
    }

    // Aspetta che dall'istante «since» siano passati i secondi «least», e un margine.
    private async Task WaitFor(ulong since, double least)
    {
        var until = since + (ulong)((least + Margin) * 1000);
        await WaitUntil(() => Time.GetTicksMsec() >= until, least + Margin + 5);
    }

    private static HandworkPhaseReport Report(double seconds, double stirSeconds, params HandworkHit[] hits) => new(hits, seconds, stirSeconds);

    private int OwnJob() => Play!.Play!.Simulation.State.Progression.ProgressOf(Play.Play.CharacterId).JobExperience;

    private Guid? CharacterOf(string name) => _main.Campaign?.Characters.FirstOrDefault(character => character.Name == name)?.CharacterId;

    private int JobOf(string name) =>
        CharacterOf(name) is { } id && Play!.Play!.Simulation.State.Progression.Characters.Contains(id)
            ? Play.Play.Simulation.State.Progression.ProgressOf(id).JobExperience
            : -1;

    private int InStore(ItemId item, ItemGrade grade) =>
        Items.Stores?.Of(Laboratory)?.Slots.Where(pile => pile?.ItemId == item && pile.Grade == grade).Sum(pile => pile!.Quantity) ?? -1;

    private int Count(ItemId item) => Mine.Slots.Where(pile => pile?.ItemId == item).Sum(pile => pile!.Quantity);

    /// <summary>Quanti <paramref name="item"/> ha il personaggio nella partita dell'ospite, adesso.</summary>
    private int Truth(string name, ItemId item) =>
        _main.Campaign?.Characters.FirstOrDefault(character => character.Name == name)?.Inventory
            .Where(stack => stack.Item.ItemId == item).Sum(stack => stack.Item.Quantity) ?? -1;

    /// <summary>Addosso solo queste pile (il comando della prova), e il rapporto all'ospite.</summary>
    private void Carry(params (ItemId Item, int Quantity)[] piles)
    {
        for (var slot = 0; slot < Mine.Slots.Count; slot++)
        {
            Mine.Set(slot, null);
        }

        foreach (var (item, quantity) in piles)
        {
            var cell = Enumerable.Range(0, Mine.Slots.Count).First(cell => Mine.Fits(cell, item));
            Mine.Set(cell, new ItemPile(Guid.NewGuid(), item, quantity));
        }

        _main.SaveCampaign();
    }

    private async Task Enter(string name)
    {
        var menu = _main.Menu!;
        menu.JoinButton.EmitSignal(BaseButton.SignalName.Pressed);
        menu.JoinScreen.Address.Text = $"127.0.0.1:{_options.RequireInt("port")}";
        menu.JoinScreen.JoinButton.EmitSignal(BaseButton.SignalName.Pressed);
        await WaitUntil(() => _main.JoinCreation is not null, StepTimeoutSec);
        var screen = _main.JoinCreation ?? throw new InvalidOperationException("l'ospite non chiede di creare il personaggio");
        screen.CharacterNameEdit.Text = name;
        screen.CharacterNameEdit.EmitSignal(LineEdit.SignalName.TextChanged, name);
        screen.JobButtons[screen.Choices.Jobs.ToList().FindIndex(choice => choice.Id == Alchemist.Value)].ButtonPressed = true;
        screen.CreateButton.EmitSignal(BaseButton.SignalName.Pressed);
        await WaitUntil(() => Play?.Play is not null && Match.HostInWorld, StepTimeoutSec);
        Check(Play?.Play is not null && Play.Play.Carried!.Job == Alchemist, $"{name} è in partita, Alchimista");
        await NextFrame();
    }

    private Campaign? Load(Guid campaignId)
    {
        var loaded = new CampaignStore(SaveLocation.OpenStorage(), _main.Simulation!.Content).Load(campaignId);
        return loaded.IsSuccess ? loaded.Value : null;
    }

    private static void CreateCampaign(IContentSource source)
    {
        var content = GameComposition.Compose(source).Value.Content;
        var storage = SaveLocation.OpenStorage();
        var settings = new SettingsStore(storage).LoadOrCreate(Guid.NewGuid).Value;
        var member = new CampaignMember(settings.MemberId, HostName);
        var request = new NewGameRequest(CampaignName, HostName, new("human"), new("warrior"), Alchemist);
        var created = NewGame.Create(new CampaignStore(storage, content), content, Guid.NewGuid(), CampaignName, request.ToCharacter(Guid.NewGuid(), member, Main.BaseCampStart), "test", DateTimeOffset.Now);
        if (!created.IsSuccess)
        {
            throw new InvalidOperationException($"partita di prova non creata: {string.Join("; ", created.Errors)}");
        }
    }

    private string StepPath(string name) => Path.Combine(_steps, name + ".txt");

    private void Step(string name, string content = "ok")
    {
        Directory.CreateDirectory(_steps);
        StepFiles.WriteAtomically(StepPath(name), content);
    }

    private async Task<string> WaitStep(string name)
    {
        if (!await WaitUntil(() => File.Exists(StepPath(name)), StepTimeoutSec))
        {
            throw new TimeoutException($"il passo «{name}» non è arrivato");
        }

        return StepFiles.ReadAllText(StepPath(name));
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

    private void Log(string message) => GD.Print($"{Tag} {DateTime.Now:HH:mm:ss.fff} {_role}: {message}");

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
}
