using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Events;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Guild;
using Sanzen.Core.Save;
using Sanzen.Core.Sim;
using Sanzen.Net;
using Sanzen.Net.Transport;
using Sanzen.UI;
using Sanzen.World;

namespace Sanzen.Tests.Net;

/// <summary>
/// La prova a due giocatori della bacheca in rete (SNZ-367, BACHECA_QUEST §7 Q-4), lanciata solo da strumenti/test-bacheca: l'ospite e
/// <c>socio</c>, tutti e due coi comandi di prova. <c>socio</c> guarda la sua bacheca con «bacheca» nella console: il diario arriva dall'ospite,
/// è suo e ha gli annunci del suo seme (la bacheca è personale, D1). L'ospite prende per sé una caccia della bacheca di <c>socio</c>; <c>socio</c>
/// la prende con «prendi», e l'ospite rifiuta un annuncio che non è sulla sua bacheca e una consegna col conto vuoto. Un'uccisione con il solo
/// ospite nel piano non cambia il diario di <c>socio</c>; una con tutti e due conta per tutti e due (D3). Col conto pieno <c>socio</c> consegna con
/// «consegna»: le monete del premio entrano nel suo zaino, la quest è fra le consegnate e una seconda consegna ha il suo no. Se la sua bacheca ha
/// una raccolta, la prende, si fa dare gli oggetti con «dai» e la consegna: gli oggetti escono dallo zaino. L'ospite ha tutto nella partita salvata.
/// <para>Le uccisioni le pubblica l'ospite nella sua simulazione (<see cref="EnemyKilledOnFloor"/>, come <c>Sim/DungeonDeeds</c>): chi le
/// produce dal combattimento lo prova SNZ-365.</para>
/// </summary>
public partial class QuestProbe : Node
{
    private const string Tag = "[test-bacheca]";
    private const string MainScene = "res://scenes/main.tscn";
    private const string Host = "ospite";
    private const string Mate = "socio";

    private ProbeOptions _options = null!;
    private Main _main = null!;
    private string _role = "?";
    private string _steps = string.Empty;
    private ulong _deadlineMsec;
    private int _failures;
    private bool _finished;

    private TestPlay? Play => _main is { } main && main.World.GetChildCount() > 0 ? main.World.GetChild(0) as TestPlay : null;

    private MatchSync Match => Play!.GetNode<MatchSync>("Match");

    private Simulation Sim => _main.Simulation!;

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
            await (_role == Host ? RunHost() : RunMate());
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

        var mate = Guid.Parse(await WaitStep($"{Mate}-dentro"));
        var own = Play!.Play!.CharacterId;
        var mateBoard = (await WaitStep($"{Mate}-bacheca")).Split(',');
        var held = Sim.State.Quests.JournalOf(mate);
        Check(held is not null && held.Board.Select(quest => quest.Value).SequenceEqual(mateBoard),
            $"l'ospite ha aperto il diario di {Mate} con la bacheca che gli ha mandato: {string.Join(",", held?.Board.Select(quest => quest.Value) ?? [])}");

        // La caccia che i due prendono: dalla bacheca di socio; l'ospite la mette nella sua, al posto di un annuncio dello stesso posto.
        var hunt = mateBoard.Select(id => Sim.Content.Quests.Get(new QuestId(id))).First(quest => quest.Kind == QuestKind.Hunt);
        var week = DungeonFloorPlaces.Week;
        var ownBoard = QuestBoard.Draw(Sim.Content.Quests.All, Sim.Content.Parameters.Guild, own, week).ToList();
        if (!ownBoard.Contains(hunt.Id))
        {
            ownBoard[ownBoard.FindIndex(id => Sim.Content.Quests.Get(id).Band == hunt.Band)] = hunt.Id;
        }

        Sim.State.Quests.Load(own, new QuestJournal(week, ownBoard, [], []));
        var answers = new List<QuestAnswer>();
        Match.Quests!.Answered += answers.Add;
        Match.Quests.RequestTake(hunt.Id);
        Check(answers.Count == 1 && answers[0].Code is null && Sim.State.Quests.JournalOf(own)?.ActiveOf(hunt.Id) is { Count: 0 },
            $"l'ospite prende {hunt.Id.Value} per sé: {answers.FirstOrDefault()?.Code ?? "sì"}");
        Step("ospite-preso", $"{hunt.Id.Value}|{string.Join(",", ownBoard.Select(id => id.Value))}");

        await WaitStep($"{Mate}-preso");
        var floor = hunt.Floors is { Count: 2 } floors ? floors[0] : 1;
        void Kill(params Guid[] present) => Sim.Events.Publish(new EnemyKilledOnFloor("prova_bacheca", floor, hunt.Goal.SpeciesId, null, present));

        // Solo l'ospite nel piano: il diario di socio non cambia.
        Kill(own);
        Step("ospite-solo");
        await WaitStep($"{Mate}-solo");

        // Tutti e due nel piano: conta per tutti e due.
        Kill(own, mate);
        Check(Sim.State.Quests.JournalOf(own)?.ActiveOf(hunt.Id) is { Count: 2 } && Sim.State.Quests.JournalOf(mate)?.ActiveOf(hunt.Id) is { Count: 1 },
            $"l'uccisione nel piano con tutti e due conta per tutti e due: ospite {Sim.State.Quests.JournalOf(own)?.ActiveOf(hunt.Id)?.Count}, {Mate} {Sim.State.Quests.JournalOf(mate)?.ActiveOf(hunt.Id)?.Count}");
        Step("ospite-gruppo");
        await WaitStep($"{Mate}-conto");

        for (var count = 1; count < QuestJournals.GoalOf(hunt); count++)
        {
            Kill(mate);
        }

        Step("ospite-pieno");
        await WaitStep($"{Mate}-consegnato");
        var saved = _main.Campaign?.Characters.FirstOrDefault(character => character.CharacterId == mate)?.Quests;
        Check(saved is { } quests && quests.Done.Contains(hunt.Id) && quests.Active.All(active => active.Quest != hunt.Id) && quests.Week == week,
            $"nella partita salvata dall'ospite {Mate} ha {hunt.Id.Value} fra le consegnate: fatte {string.Join(",", saved?.Done.Select(quest => quest.Value) ?? [])}, prese {string.Join(",", saved?.Active.Select(active => $"{active.Quest.Value} {active.Count}") ?? [])}");
        var ownSaved = _main.Campaign?.Characters.FirstOrDefault(character => character.CharacterId == own)?.Quests;
        Check(ownSaved?.Active.FirstOrDefault(active => active.Quest == hunt.Id) is { Count: 2 }, $"nella partita salvata l'ospite ha {hunt.Id.Value} preso, col conto 2");

        Step($"{Mate}-esci");
        await WaitUntil(() => _main.Session.PeersInWorld.Count == 1, 30);
        Step("fine");
        await Delay(1);
    }

    // ---------------------------------------------------------------- socio

    private async Task RunMate()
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

        var own = Play!.Play!.CharacterId;
        var quests = Match.Quests!;
        var console = Play.CommandConsole ?? throw new InvalidOperationException("con i comandi di prova la console c'è");
        var answers = new List<QuestAnswer>();
        var journals = new List<QuestJournalUpdate>();
        quests.Answered += answers.Add;
        quests.JournalChanged += journals.Add;
        Step($"{Mate}-dentro", own.ToString("D"));

        // La bacheca: il diario arriva dall'ospite, è di questo personaggio e ha gli annunci del suo seme.
        console.Enter("bacheca");
        var week = DungeonFloorPlaces.Week;
        var expected = QuestBoard.Draw(Sim.Content.Quests.All, Sim.Content.Parameters.Guild, own, week).Select(quest => quest.Value).ToList();
        var looked = await WaitUntil(() => quests.Journal is not null && console.Lines.Any(line => line.Contains(expected[0], StringComparison.Ordinal)), 15);
        Check(looked && quests.Journal!.CharacterId == own && quests.Journal.Board.SequenceEqual(expected) && quests.Journal.Active.Count == 0,
            $"«bacheca»: l'ospite manda il diario di questo personaggio, coi suoi {expected.Count} annunci: {string.Join(",", quests.Journal?.Board ?? [])}; la console dice «{console.Lines.LastOrDefault()}»");
        Step($"{Mate}-bacheca", string.Join(",", quests.Journal?.Board ?? []));

        var told = (await WaitStep("ospite-preso")).Split('|');
        var hunt = Sim.Content.Quests.Get(new QuestId(told[0]));
        Check(journals.Count > 0 && journals.All(journal => journal.CharacterId == own && journal.Board.SequenceEqual(expected)),
            $"a questo PC arrivano solo i diari del suo personaggio, con la sua bacheca: {journals.Count}; quella dell'ospite è {told[1]}");

        // La presa: sì per la caccia della sua bacheca, no per un annuncio che non c'è e per la consegna col conto vuoto.
        console.Enter($"prendi {hunt.Id.Value}");
        var taken = await WaitUntil(() => answers.Count >= 1 && quests.Journal?.Active.Any(active => active.Quest == hunt.Id.Value) == true, 15);
        Check(taken && answers[0] is { Act: QuestActs.Take, Code: null } && console.Lines.Any(line => line.Contains(hunt.Id.Value, StringComparison.Ordinal)),
            $"«prendi {hunt.Id.Value}»: l'ospite risponde {answers.FirstOrDefault()?.Code ?? "sì"}, il diario ha {string.Join(",", quests.Journal?.Active.Select(active => $"{active.Quest} {active.Count}") ?? [])}");
        var elsewhere = Sim.Content.Quests.All.First(quest => !expected.Contains(quest.Id.Value)).Id.Value;
        console.Enter($"prendi {elsewhere}");
        var refused = await WaitUntil(() => answers.Count >= 2, 15);
        Check(refused && answers[1] is { Code: GuildErrorCodes.NotOnBoard } && quests.Journal?.Active.Count == 1, $"«prendi {elsewhere}», che non è sulla sua bacheca: {answers.ElementAtOrDefault(1)?.Code}");
        console.Enter($"consegna {hunt.Id.Value}");
        var early = await WaitUntil(() => answers.Count >= 3, 15);
        Check(early && answers[2] is { Act: QuestActs.TurnIn, Code: GuildErrorCodes.NotReady }, $"«consegna» col conto vuoto: {answers.ElementAtOrDefault(2)?.Code}");
        Step($"{Mate}-preso");

        // Un'uccisione col solo ospite nel piano non arriva qui.
        await WaitStep("ospite-solo");
        var before = journals.Count;
        await Delay(1);
        Check(journals.Count == before && Count(hunt) == 0, $"un'uccisione col solo ospite nel piano non cambia il diario di {Mate}: conto {Count(hunt)}, diari arrivati {journals.Count - before}");
        Step($"{Mate}-solo");

        // Con tutti e due nel piano, il conto sale anche qui.
        await WaitStep("ospite-gruppo");
        var counted = await WaitUntil(() => Count(hunt) == 1, 15);
        Check(counted, $"l'uccisione con tutti e due nel piano conta anche per {Mate}: conto {Count(hunt)}");
        Step($"{Mate}-conto");

        // Il conto pieno, poi la consegna: le monete entrano nello zaino, e una seconda consegna ha il suo no.
        await WaitStep("ospite-pieno");
        var goal = QuestJournals.GoalOf(hunt);
        var full = await WaitUntil(() => Count(hunt) == goal, 15);
        Check(full, $"il conto pieno arriva: {Count(hunt)}/{goal}");
        var coin = Sim.Content.Parameters.Guild.CoinItem;
        var coins = Held(coin);
        console.Enter($"consegna {hunt.Id.Value}");
        var paid = await WaitUntil(() => answers.Count >= 4 && Held(coin) == coins + hunt.Reward.Coins && quests.Journal?.Done.Contains(hunt.Id.Value) == true, 15);
        Check(paid && answers[3] is { Act: QuestActs.TurnIn, Code: null } answer && answer.Coins == hunt.Reward.Coins && quests.Journal!.Active.Count == 0,
            $"«consegna {hunt.Id.Value}»: l'ospite risponde {answers.ElementAtOrDefault(3)?.Code ?? "sì"} con {answers.ElementAtOrDefault(3)?.Coins} monete; nello zaino {Held(coin)} {coin}, prima {coins}; la console dice «{console.Lines.LastOrDefault()}»");
        console.Enter($"consegna {hunt.Id.Value}");
        var again = await WaitUntil(() => answers.Count >= 5, 15);
        Check(again && answers[4] is { Code: GuildErrorCodes.NotActive } && Held(coin) == coins + hunt.Reward.Coins, $"una seconda consegna: {answers.ElementAtOrDefault(4)?.Code}, monete {Held(coin)}");

        await Deliver(console, quests, answers, expected);
        Step($"{Mate}-consegnato");
        await WaitStep($"{Mate}-esci");
    }

    // Una raccolta della sua bacheca, se ce n'è una: gli oggetti si chiedono con «dai» e la consegna li toglie dallo zaino.
    private async Task Deliver(DebugConsole console, MatchQuests quests, List<QuestAnswer> answers, List<string> board)
    {
        if (board.Select(id => Sim.Content.Quests.Get(new QuestId(id))).FirstOrDefault(quest => quest.Kind == QuestKind.Deliver) is not { } gather)
        {
            Log($"OK la bacheca di {Mate} non ha raccolte: la consegna degli oggetti non si prova");
            return;
        }

        var item = gather.Goal.ItemId!.Value.Value;
        var count = gather.Goal.Count;
        var asked = answers.Count;
        console.Enter($"prendi {gather.Id.Value}");
        await WaitUntil(() => answers.Count > asked, 15);
        console.Enter($"dai {item} {count}");
        var given = await WaitUntil(() => Held(item) >= count, 15);
        var coin = Sim.Content.Parameters.Guild.CoinItem;
        var (items, coins) = (Held(item), Held(coin));
        console.Enter($"consegna {gather.Id.Value}");
        var paid = await WaitUntil(() => answers.Count > asked + 1 && Held(item) == items - count && Held(coin) == coins + gather.Reward.Coins, 15);
        Check(given && paid && answers[^1] is { Act: QuestActs.TurnIn, Code: null } && quests.Journal?.Done.Contains(gather.Id.Value) == true,
            $"«consegna {gather.Id.Value}»: {answers[^1].Code ?? "sì"}; {item} nello zaino {Held(item)}, prima {items}; monete {Held(coin)}, prima {coins}");
    }

    private int Count(QuestDef quest) => Match.Quests?.Journal?.Active.FirstOrDefault(active => active.Quest == quest.Id.Value)?.Count ?? -1;

    private int Held(string item) => Play?.Play?.Carried?.Inventory.Slots.Where(pile => pile?.ItemId.Value == item).Sum(pile => pile!.Quantity) ?? 0;

    // ---------------------------------------------------------------- comuni

    /// <summary>La partita salvata dell'ospite, col suo personaggio nella scena di prova.</summary>
    private static void CreateCampaign()
    {
        var content = GameComposition.Compose(new GodotContentSource("res://dati")).Value.Content;
        var storage = SaveLocation.OpenStorage();
        var member = new CampaignMember(new SettingsStore(storage).LoadOrCreate(Guid.NewGuid).Value.MemberId, "Ospite");
        var request = new NewGameRequest("Prova bacheca", "Ospite", new("human"), new("warrior"), new("blacksmith"));
        var store = new CampaignStore(storage, content);
        var created = NewGame.Create(store, content, Guid.NewGuid(), "Prova bacheca", request.ToCharacter(Guid.NewGuid(), member, new CharacterLocation("test_play", 0f, 0f, 0f)), "test", DateTimeOffset.Now);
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
