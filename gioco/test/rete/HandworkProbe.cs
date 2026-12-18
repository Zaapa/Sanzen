using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Rules.Crafting;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Save;
using Sanzen.Gameplay;
using Sanzen.Net;
using Sanzen.Net.Transport;
using Sanzen.World;

namespace Sanzen.Tests.Net;

/// <summary>
/// La prova a più processi del lavoro a mano in rete (SNZ-275, MINIGIOCO_FABBRO §6): l'ospite e un client, ognuno una copia del gioco con la
/// scena principale vera, Fabbri tutti e due. Aldo, da client, lavora a mano un elmo con <see cref="IHandwork"/>, come farà l'interfaccia
/// (SNZ-276): la Fucina è sua, e l'ospite non la usa né usa il suo deposito; un client che bara (la colata subito, la fine subito, una fase in
/// meno) ha un no e il lavoro resta aperto; nei tempi giusti l'ospite toglie i materiali meno il risparmio e dà il Capolavoro con
/// l'esperienza del grado. L'ospite vede i colpi di Aldo. Smettere prima della colata non toglie niente; il lavoro dopo la colata sta nel
/// salvataggio, e quando Aldo esce l'ospite lo chiude come un Comune. I processi si aspettano coi file dei passi nella cartella comune. Tutto
/// sul loopback, con le porte date da strumenti/test-fucina, l'unico che la lancia.
/// </summary>
public partial class HandworkProbe : Node
{
    private const string Tag = "[test-fucina]";
    private const string MainScene = "res://scenes/main.tscn";
    private const string CampaignName = "Prova fucina";
    private const string HostName = "Ospite";
    private const string Aldo = "Aldo";
    private const double StepTimeoutSec = 60;

    // Il margine sopra i minimi delle fasi: l'ospite misura da quando risponde, quindi il client che aspetta il minimo da quando riceve passa.
    private const double Margin = 0.4;

    private static readonly ItemId Ore = new("iron_ore");
    private static readonly ItemId Helmet = new("iron_helmet");
    private static readonly StructureId Forge = new("forge");
    private static readonly RecipeId HelmetRecipe = new("iron_helmet");

    // Un oggetto da una cella che riempie il deposito.
    private static readonly ItemId Filler = new("coin");

    private ProbeOptions _options = null!;
    private string _role = "?";
    private string _steps = string.Empty;
    private ulong _deadlineMsec;
    private int _failures;
    private bool _finished;
    private Main _main = null!;
    private readonly List<HandworkReply> _replies = [];
    private readonly List<string?> _answers = [];
    private int _strikesSeen;

    private TestPlay? Play => _main.World.GetChildCount() > 0 ? _main.World.GetChild(0) as TestPlay : null;

    private MatchSync Match => Play!.GetNode<MatchSync>("Match");

    private MatchItems Items => Match.Items ?? throw new InvalidOperationException("la partita non ha gli oggetti");

    private CharacterInventory Mine => Play!.Play!.Carried!.Inventory;

    private HandworkRules Rules => new(_main.Simulation!.Content.Parameters.Crafting);

    private RecipeDef HelmetDef => _main.Simulation!.Content.Recipes.Get(HelmetRecipe);

    public override async void _Ready()
    {
        try
        {
            _options = new ProbeOptions(OS.GetCmdlineUserArgs());
            _deadlineMsec = Time.GetTicksMsec() + (ulong)(_options.GetInt("timeout", 180) * 1000);
            _role = _options.Require("name");
            _steps = _options.Require("steps-dir");
            Localization.SetLanguage("it", persist: false);
            if (_role == "ospite")
            {
                CreateCampaign();
            }

            _main = GD.Load<PackedScene>(MainScene).Instantiate<Main>();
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
                case "aldo":
                    await RunAldo();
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

    // ---------------------------------------------------------------- ospite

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
        Items.GestureSeen += (peer, gesture, hit) => _strikesSeen += gesture == HandworkGesture.Strike && hit == HandworkHit.Perfect ? 1 : 0;
        Carry((Ore, 5));
        Step("aperta");

        // 1. La Fucina è di Aldo: l'ospite non ci lavora a mano, né col clic, né prende dal deposito.
        await WaitStep("aldo-al-lavoro");
        var turn = Items.WorkAt(Forge);
        Check(turn is { IsOwn: false, Peer: > 1 } && turn.Recipe == HelmetRecipe, $"l'ospite vede la Fucina occupata da Aldo ({turn})");
        Items.StartHandwork(HelmetRecipe);
        var busy = _replies.LastOrDefault();
        Items.Craft(HelmetRecipe);
        var craftBusy = _answers.LastOrDefault();
        Check(busy is { Step: HandworkReplyStep.Start, Refusal: CraftingErrorCodes.StructureBusy } && craftBusy == CraftingErrorCodes.StructureBusy && Count(Ore) == 5,
            $"l'ospite non usa la Fucina occupata: a mano «{busy?.Refusal}», col clic «{craftBusy}», minerali {Count(Ore)}");
        Step("ospite-respinto");

        // 2. I colpi di Aldo arrivano all'ospite, nello stesso luogo.
        var strikes = int.Parse(await WaitStep("aldo-colpi"), System.Globalization.CultureInfo.InvariantCulture);
        await WaitUntil(() => _strikesSeen >= strikes, 5);
        Check(_strikesSeen == strikes, $"l'ospite vede i colpi di Aldo: {_strikesSeen} di {strikes}");
        Step("colpi-visti");

        // 3. Il Capolavoro di Aldo è nel deposito, deciso qui; Aldo ha 30 di esperienza del job e due minerali in meno (il risparmio del 30%).
        await WaitStep("aldo-finito");
        var masterwork = InStore(Helmet, ItemGrade.Masterwork);
        Check(masterwork == 1 && Items.WorkAt(Forge) is null && JobOf(Aldo) == 30 && Truth(Aldo, Ore) == 5,
            $"dopo il lavoro di Aldo: Capolavori nel deposito {masterwork}, Fucina {Items.WorkAt(Forge)?.ToString() ?? "libera"}, esperienza {JobOf(Aldo)}, minerali {Truth(Aldo, Ore)}");
        Step("ospite-visto-finito");

        // 4. Il lavoro di Aldo dopo la colata sta nella partita su disco.
        await WaitStep("aldo-colato-2");
        var open = Load(campaignId)?.OpenHandwork ?? [];
        var aldoId = CharacterOf(Aldo);
        Check(open.Count == 1 && open[0].RecipeId == HelmetRecipe && open[0].StructureId == Forge && open[0].CharacterId == aldoId && Truth(Aldo, Ore) == 3,
            $"il lavoro aperto di Aldo è su disco: {string.Join(", ", open)}; minerali di Aldo {Truth(Aldo, Ore)}");
        Step("ospite-visto-aperto");

        // 5. Aldo esce col lavoro aperto: l'ospite lo chiude come un Comune nel deposito, con l'esperienza del clic, e libera la Fucina.
        await WaitUntil(() => Items.WorkAt(Forge) is null && InStore(Helmet, ItemGrade.Common) == 1, StepTimeoutSec);
        await NextFrame();
        var saved = Load(campaignId);
        Check(Items.WorkAt(Forge) is null && InStore(Helmet, ItemGrade.Common) == 1 && JobOf(Aldo) == 40 && saved?.OpenHandwork is { Count: 0 },
            $"Aldo uscito: Fucina {Items.WorkAt(Forge)?.ToString() ?? "libera"}, Comuni nel deposito {InStore(Helmet, ItemGrade.Common)}, esperienza {JobOf(Aldo)}, aperti su disco {saved?.OpenHandwork?.Count}");

        // 6. Da soli sull'ospite: smettere prima della colata non toglie niente e libera la Fucina.
        _replies.Clear();
        Items.StartHandwork(HelmetRecipe);
        var started = _replies.LastOrDefault();
        Items.AbortHandwork();
        var stopped = _replies.LastOrDefault();
        Check(started is { Refusal: null, IsOpen: true } && stopped is { Step: HandworkReplyStep.Abort, Refusal: null, Grade: null } && Count(Ore) == 5 && Items.WorkAt(Forge) is null,
            $"l'ospite comincia («{started?.Refusal}») e smette prima della colata («{stopped?.Refusal}», grado {stopped?.Grade}): minerali {Count(Ore)}");

        // 7. Un lavoro salvato il cui Comune, alla lettura, non entra nel deposito pieno: la Fucina resta libera e il Comune aspetta un posto
        // (resta nel salvataggio); appena dal deposito si prende qualcosa entra, con l'esperienza del clic, e non aspetta più.
        var store = Items.Stores!.Of(Forge)!;
        for (var cell = 0; cell < store.Slots.Count; cell++)
        {
            if (store.CoveredBy(cell) is null && store.Fits(cell, Filler))
            {
                store.Set(cell, new ItemPile(Guid.NewGuid(), Filler, 1));
            }
        }

        var hostJob = JobOf(HostName);
        Items.CloseSavedHandwork([new CampaignHandwork(Forge, HelmetRecipe, CharacterOf(HostName)!.Value)]);
        Items.StartHandwork(HelmetRecipe);
        var free = _replies.LastOrDefault();

        // Il no è quello del deposito pieno, non della Fucina occupata.
        Check(Items.WorkAt(Forge) is null && free is { Step: HandworkReplyStep.Start, Refusal: CraftingErrorCodes.StoreFull } && Items.OpenHandworkToSave().Count == 1 && InStore(Helmet, ItemGrade.Common) == 1,
            $"col deposito pieno il Comune salvato aspetta: Fucina {Items.WorkAt(Forge)?.ToString() ?? "libera"}, a mano «{free?.Refusal}», in attesa {Items.OpenHandworkToSave().Count}, Comuni {InStore(Helmet, ItemGrade.Common)}");
        _answers.Clear();
        Items.TakeFromStore(Forge, store.Slots.ToList().FindIndex(pile => pile?.ItemId == Filler));
        await WaitUntil(() => _answers.Count > 0, 5);
        Check(_answers.FirstOrDefault() == IRecipeWork.Taken && InStore(Helmet, ItemGrade.Common) == 2 && Items.OpenHandworkToSave().Count == 0 && JobOf(HostName) == hostJob + 10
              && Load(campaignId)?.OpenHandwork is { Count: 0 },
            $"preso dal deposito («{_answers.FirstOrDefault()}»): Comuni {InStore(Helmet, ItemGrade.Common)}, in attesa {Items.OpenHandworkToSave().Count}, esperienza {hostJob} → {JobOf(HostName)}, aperti su disco {Load(campaignId)?.OpenHandwork?.Count}");
    }

    // ---------------------------------------------------------------- Aldo

    private async Task RunAldo()
    {
        await Enter(Aldo);
        Listen();
        Carry((Ore, 7));
        await WaitUntil(() => Items.Stores?.Of(Forge) is not null, 5);

        // 1. Comincia: la Fucina è sua, con il seme dei segni.
        var start = await Ask(() => Items.StartHandwork(HelmetRecipe), HandworkReplyStep.Start);
        var since = Time.GetTicksMsec();
        await WaitUntil(() => Items.WorkAt(Forge) is { IsOwn: true }, 5);
        Check(start is { Refusal: null, IsOpen: true } && Items.WorkAt(Forge) is { IsOwn: true } && Count(Ore) == 7,
            $"Aldo comincia a mano: «{start?.Refusal}», seme {start?.Seed}, Fucina {Items.WorkAt(Forge)}, minerali {Count(Ore)} (niente tolto)");
        Step("aldo-al-lavoro");

        // 2. Bara: la colata subito, perfetta. L'ospite dice di no, niente si toglie e il lavoro resta aperto.
        var smelt = Report(8.0, HandworkHit.Perfect);
        var cheat = await Ask(() => Items.Pour(smelt), HandworkReplyStep.Pour);
        Check(cheat is { Refusal: CraftingErrorCodes.HandworkRejected, IsOpen: true } && Count(Ore) == 7,
            $"la colata subito è respinta: «{cheat?.Refusal}», aperto {cheat?.IsOpen}, minerali {Count(Ore)}");
        await WaitStep("ospite-respinto");

        // 3. La colata dopo il mantice e lo stampo: si tolgono 2 minerali di 3 (il 30% risparmiato).
        await WaitFor(since, Rules.LeastSeconds(HelmetDef.Handwork!.Phases[0], smelt));
        var pour = await Ask(() => Items.Pour(smelt), HandworkReplyStep.Pour);
        var poured = Time.GetTicksMsec();
        await WaitUntil(() => Count(Ore) == 5, 5);
        Check(pour is { Refusal: null, IsOpen: true } && pour.Taken.SequenceEqual([new RecipeItem(Ore, 2)]) && Count(Ore) == 5,
            $"la colata nei tempi: «{pour?.Refusal}», tolti {string.Join(", ", pour?.Taken ?? [])}, minerali {Count(Ore)}");

        // 4. I colpi si vedono dall'ospite.
        for (var strike = 0; strike < 8; strike++)
        {
            Items.ShowGesture(HandworkGesture.Strike, HandworkHit.Perfect);
            await NextFrame();
        }

        Step("aldo-colpi", "8");
        await WaitStep("colpi-visti");

        // 5. Bara ancora: tutto perfetto subito, o una fase in meno. Di no, e il lavoro resta aperto.
        var rest = PerfectRest();
        var instant = await Ask(() => Items.FinishHandwork(rest), HandworkReplyStep.Finish);
        var shorter = await Ask(() => Items.FinishHandwork([.. rest.Take(2)]), HandworkReplyStep.Finish);
        Check(instant is { Refusal: CraftingErrorCodes.HandworkRejected, IsOpen: true } && shorter is { Refusal: CraftingErrorCodes.HandworkRejected, IsOpen: true }
              && Items.WorkAt(Forge) is { IsOwn: true },
            $"la fine subito e quella con una fase in meno sono respinte: «{instant?.Refusal}», «{shorter?.Refusal}»; Fucina {Items.WorkAt(Forge)}");

        // 6. La fine nei tempi: il Capolavoro, col grado e l'esperienza calcolati dall'ospite, nel deposito.
        var least = HelmetDef.Handwork!.Phases.Skip(1).Select((phase, index) => Rules.LeastSeconds(phase, rest[index])).Sum();
        await WaitFor(poured, least);
        var done = await Ask(() => Items.FinishHandwork(rest), HandworkReplyStep.Finish);
        await WaitUntil(() => Items.WorkAt(Forge) is null && InStore(Helmet, ItemGrade.Masterwork) == 1, 5);
        await WaitUntil(() => OwnJob() == 30, 5);
        Check(done is { Refusal: null, IsOpen: false, Grade: ItemGrade.Masterwork, Score: 100, Experience: 30 } && Items.WorkAt(Forge) is null
              && InStore(Helmet, ItemGrade.Masterwork) == 1 && OwnJob() == 30,
            $"la fine nei tempi: «{done?.Refusal}», {done?.Grade} {done?.Score}, esperienza {done?.Experience} (sua {OwnJob()}), Capolavori nel deposito {InStore(Helmet, ItemGrade.Masterwork)}");
        Step("aldo-finito");
        await WaitStep("ospite-visto-finito");

        // 7. Smettere prima della colata: niente si toglie e niente si dà.
        await Ask(() => Items.StartHandwork(HelmetRecipe), HandworkReplyStep.Start);
        var stopped = await Ask(() => Items.AbortHandwork(), HandworkReplyStep.Abort);
        await WaitUntil(() => Items.WorkAt(Forge) is null, 5);
        Check(stopped is { Refusal: null, IsOpen: false, Grade: null, Experience: 0 } && Count(Ore) == 5 && Items.WorkAt(Forge) is null,
            $"smesso prima della colata: «{stopped?.Refusal}», grado {stopped?.Grade}, minerali {Count(Ore)}, Fucina {Items.WorkAt(Forge)?.ToString() ?? "libera"}");

        // 8. Di nuovo, fino alla colata; poi esce col lavoro aperto.
        await Ask(() => Items.StartHandwork(HelmetRecipe), HandworkReplyStep.Start);
        since = Time.GetTicksMsec();
        await WaitFor(since, Rules.LeastSeconds(HelmetDef.Handwork!.Phases[0], smelt));
        var again = await Ask(() => Items.Pour(smelt), HandworkReplyStep.Pour);
        await WaitUntil(() => Count(Ore) == 3, 5);
        Check(again is { Refusal: null, IsOpen: true } && Count(Ore) == 3, $"la seconda colata: «{again?.Refusal}», minerali {Count(Ore)}");
        Step("aldo-colato-2");
        await WaitStep("ospite-visto-aperto");
    }

    // ---------------------------------------------------------------- comuni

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
        Log($"risposta {step}: «{reply?.Refusal}», aperto {reply?.IsOpen}, grado {reply?.Grade}");
        return reply;
    }

    // Aspetta che dall'istante «since» siano passati i secondi «least», e un margine.
    private async Task WaitFor(ulong since, double least)
    {
        var until = since + (ulong)((least + Margin) * 1000);
        await WaitUntil(() => Time.GetTicksMsec() >= until, least + Margin + 5);
    }

    private static List<HandworkPhaseReport> PerfectRest() =>
        [Report(0, [.. Enumerable.Repeat(HandworkHit.Perfect, 8)]), Report(1.5, HandworkHit.Perfect), Report(0, [.. Enumerable.Repeat(HandworkHit.Perfect, 4)])];

    private static HandworkPhaseReport Report(double seconds, params HandworkHit[] hits) => new(hits, seconds);

    private int OwnJob() => Play!.Play!.Simulation.State.Progression.ProgressOf(Play.Play.CharacterId).JobExperience;

    private Guid? CharacterOf(string name) => _main.Campaign?.Characters.FirstOrDefault(character => character.Name == name)?.CharacterId;

    private int JobOf(string name) =>
        CharacterOf(name) is { } id && Play!.Play!.Simulation.State.Progression.Characters.Contains(id)
            ? Play.Play.Simulation.State.Progression.ProgressOf(id).JobExperience
            : -1;

    private int InStore(ItemId item, ItemGrade grade) =>
        Items.Stores?.Of(Forge)?.Slots.Where(pile => pile?.ItemId == item && pile.Grade == grade).Sum(pile => pile!.Quantity) ?? -1;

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
        screen.CreateButton.EmitSignal(BaseButton.SignalName.Pressed);
        await WaitUntil(() => Play?.Play is not null && Match.HostInWorld, StepTimeoutSec);
        Check(Play?.Play is not null && Play.Play.Carried!.Job == new JobId("blacksmith"), $"{name} è in partita, Fabbro");
        await NextFrame();
    }

    private Campaign? Load(Guid campaignId)
    {
        var loaded = new CampaignStore(SaveLocation.OpenStorage(), _main.Simulation!.Content).Load(campaignId);
        return loaded.IsSuccess ? loaded.Value : null;
    }

    private static void CreateCampaign()
    {
        var content = GameComposition.Compose(new GodotContentSource("res://dati")).Value.Content;
        var storage = SaveLocation.OpenStorage();
        var settings = new SettingsStore(storage).LoadOrCreate(Guid.NewGuid).Value;
        var member = new CampaignMember(settings.MemberId, HostName);
        var request = new NewGameRequest(CampaignName, HostName, new("human"), new("warrior"), new("blacksmith"));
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
