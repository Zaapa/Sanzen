using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Trees;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Save;
using Sanzen.Core.Sim;
using Sanzen.Gameplay.Gathering;
using Sanzen.Gameplay.Interactions;
using Sanzen.Net;
using Sanzen.Net.Transport;
using Sanzen.UI;
using Sanzen.World;

namespace Sanzen.Tests.Net;

/// <summary>
/// La prova a più processi di SNZ-130, lanciata solo da strumenti/test-gruppo: in gruppo, coi comandi di prova, F7 e F6 dell'ospite portano
/// tutti nel campo campione e nel dungeon campione. Ogni processo è una copia del gioco con la scena principale e il menu veri, e la sua
/// cartella dei salvataggi (quindi il suo <c>memberId</c>). L'ospite comincia al campo base vero; <c>primo</c> entra e crea il personaggio;
/// l'ospite preme F7 e tutti e due sono nel campo, ognuno al suo posto, col luogo costruito; <c>primo</c> preme F7 e legge l'avviso, poi
/// cammina, corre e salta; <c>secondo</c> entra a partita iniziata e arriva al campo; l'ospite preme F6 e tutti sono nel dungeon, dove i
/// due client passano dalla porta della stanza; <c>secondo</c> esce e rientra (<c>secondo-2</c>, la stessa cartella) e arriva nel dungeon.
/// Nessuno è mai riportato indietro dall'ospite, e ognuno vede gli altri. Prima di tutti (SNZ-342), <c>versione</c>, una copia di un'altra
/// versione del gioco, resta nel menu con «Versione diversa» e la versione dell'ospite.
/// <para>La raccolta (SNZ-34), nel campo campione: <c>primo</c> vede interi tutti i nodi e i distruttibili (i segni nati dalle entità
/// dell'ospite), cammina fino a un ciuffo d'erba e lo raccoglie con l'invito, poi fino a una cassa e la colpisce; l'ospite li vede
/// consumati e li ha nel salvataggio; <c>secondo</c>, che entra dopo, li vede consumati e gli altri interi.</para>
/// <para>L'albero della classe (SNZ-345): <c>primo</c>, appena entrato, chiede all'ospite lo sblocco di due nodi dell'albero della sua classe,
/// presi dai dati: senza punti l'ospite dice di no, col motivo («Serve prima: ‹nodo›», «Punti insufficienti»); l'ospite gli dà i punti
/// del primo nodo, e allora il primo si sblocca, il secondo no; <c>primo</c> vede punti e nodi detti dall'ospite, e l'ospite li ha nella
/// partita salvata, solo per quella classe.</para>
/// <para>I punti a fine run (SNZ-347): <c>secondo</c> gioca da Arciere, gli altri da Guerriero. Dopo la porta l'ospite porta tutti nel piano 1 del
/// dungeon (la console, «vai»), dove la run di ognuno comincia con la sua classe, e vi abbatte dieci nemici, che contano per chi è vicino;
/// <c>secondo</c> esce a metà run; l'ospite porta in città chi è rimasto, poi di nuovo nel dungeon campione, e <c>secondo</c> rientra
/// (<c>secondo-2</c>) lì, fuori dal dungeon, dove la sua stessa run finisce. Ognuno riceve i punti della sua classe una volta sola, e solo di
/// quella, e legge «‹Classe›: +N punti»; l'ospite li ha nella partita salvata, senza run aperte.</para>
/// </summary>
public partial class GroupProbe : Node
{
    private const string Tag = "[test-gruppo]";
    private const string MainScene = "res://scenes/main.tscn";
    private const string Host = "ospite";
    private const string First = "primo";
    private const string Second = "secondo";
    private const string Back = "secondo-2";
    private const string OtherVersion = "versione";

    // Il testo dell'avviso a chi si è unito e preme F7 o F6.
    private const string HostDecidesKey = StyleSamples.HostDecidesKey;

    // Dove l'ospite comincia: al campo base vero, come la persona (lo stesso punto di test-membri).
    private static readonly CharacterLocation HostStart = new("campo_base", 31.5f, 0f, 60.5f);

    // Nello stesso luogo, ma ognuno al suo posto: due corpi più vicini di così si toccano.
    private const float SameRoom = 12f;
    private const float OwnSpot = 0.85f;

    // La porta della stanza del dungeon campione è la riga 9 del .livello, da z = 9 a 10 m dall'angolo del luogo: a 7,5 m si è ben dentro la stanza.
    private const float RoomSide = 7.5f;

    // I posti della raccolta del campo campione (prova/campo_campione.livello) che primo raccoglie e rompe, vicini all'inizio (15 1 21).
    private const string Herb = "campo_campione/HerbNode/18/1/14";
    private const string Crate = "campo_campione/Breakable/13/1/19";

    // SNZ-241: il baule del campo campione (SNZ-261), che non si rompe ma si apre; fuori dal dungeon è un deposito vuoto.
    private const string Chest = "campo_campione/Chest/19/1/19";

    // SNZ-254: la grande cassa del campo campione, che raccoglie le cose comuni di chi arriva; primo arriva col minerale e la spada.
    private const string GroupChest = "campo_campione/GroupChest/15/1/26";
    private const int ArrivingOre = 7;

    // Quanti posti della raccolta ha il campo campione: due nodi di minerale, due d'erba, due distruttibili, il baule e la grande cassa.
    private const int CampSpots = 8;

    private static readonly StringName MoveUp = "move_up";
    private static readonly StringName MoveDown = "move_down";
    private static readonly StringName Run = "run";

    private ProbeOptions _options = null!;
    private Main _main = null!;
    private string _role = "?";
    private string _steps = string.Empty;
    private ulong _deadlineMsec;
    private int _failures;
    private int _corrections;
    private bool _finished;

    // SNZ-347: sul client, l'avviso della fine della run e ciò che diceva il banner quando è arrivato.
    private readonly List<(ClassRunNotice Notice, string Banner)> _runNotices = [];

    // SNZ-347: sull'ospite, i punti di ognuno quando entra nel piano.
    private readonly Dictionary<Guid, ClassBook> _pointsBefore = [];

    private TestPlay? Play => _main is { } main && main.World.GetChildCount() > 0 ? main.World.GetChild(0) as TestPlay : null;

    private MatchSync Match => Play!.GetNode<MatchSync>("Match");

    private StyleSamples Samples => Play!.GetNode<StyleSamples>("StyleSamples");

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
            _main.DebugCommandsOverride = true;
            AddChild(_main);
            await NextFrame();
            _main.Session.Settings = NetworkSettings.Loopback(_options.RequireInt("port"), _options.GetInt("local-port", 0));
            _main.Session.Transport = new EnetUpnpTransport(() => new FakePortOpener(false, string.Empty));
            await (_role switch
            {
                Host => RunHost(),
                OtherVersion => RunOtherVersion(),
                _ => RunClient(),
            });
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
        var rejected = new List<int>();
        Match.MoveRejected += rejected.Add;
        Step("aperta");

        await GivePoints(await WaitStep($"{First}-punti"));
        await WaitStep($"{First}-dentro");
        CheckClassTree(await WaitStep($"{First}-albero"));
        await Gather(StyleSamples.CampKey, StyleSamples.CampLevel, 1);
        await WaitStep($"{First}-campo-fatto");
        CheckGathering("l'ospite");
        var savedOre = _main.Campaign?.Chests?.FirstOrDefault(chest => chest.Key == GroupChest)?.Items.Where(entry => entry.Item.ItemId.Value == "iron_ore").Sum(entry => entry.Item.Quantity) ?? 0;
        Check(GroupChestOre() == ArrivingOre && savedOre == ArrivingOre, $"l'ospite ha nella grande cassa il minerale lasciato da primo ({GroupChestOre()}), e nel salvataggio ({savedOre})");
        CheckShatter("l'ospite", true);
        var spent = _main.Campaign?.SpentSpots?.Select(spot => spot.Key).ToList() ?? [];
        Check(spent.Contains(Herb) && spent.Contains(Crate), $"l'ospite ha nel salvataggio il ciuffo e la cassa: {string.Join(", ", spent)}");
        var herbs = ChestHerbs();
        var saved = _main.Campaign?.Chests?.FirstOrDefault(chest => chest.Key == Chest)?.Items.Where(entry => entry.Item.ItemId.Value == "healing_herb").Sum(entry => entry.Item.Quantity) ?? 0;
        Check(herbs > 0 && saved == herbs, $"l'ospite ha nella cassa le erbe messe da primo ({herbs}), e nel salvataggio ({saved})");
        Step($"{Second}-vieni", herbs.ToString(CultureInfo.InvariantCulture));
        await WaitStep($"{Second}-campo-fatto");
        Check(ChestHerbs() == 0, $"l'ospite vede vuota la cassa svuotata da secondo: {ChestHerbs()} erbe");
        await Gather(StyleSamples.DungeonKey, StyleSamples.DungeonLevel, 2);
        await WaitStep($"{First}-porta");
        await WaitStep($"{Second}-porta");
        await IntoTheFirstFloor();
        Step($"{Second}-esci");
        await OutOfTheDungeon();
        await Gather(StyleSamples.DungeonKey, StyleSamples.DungeonLevel, 1);
        Step("gruppo-fuori");
        await WaitStep($"{Back}-dentro");
        await BackAfterTheRun();
        Check(rejected.Count == 0, $"l'ospite non ha riportato indietro nessuno: {rejected.Count} movimenti respinti ({string.Join(", ", rejected)})");
        Step("fine");
        await Delay(1);
    }

    // F7 o F6 sull'ospite: lui è nel luogo, e dopo poco anche tutti quelli collegati, vicini a lui.
    private async Task Gather(Key key, string level, int clients)
    {
        Push(key);
        var built = await WaitUntil(() => Samples.Level?.Name == level, 30);
        var at = Here;
        Check(built, $"F7/F6 porta l'ospite in {level}: è in {Format(at)}");
        var peers = _main.Session.PeersInWorld.ToList();
        var arrived = await WaitUntil(() => peers.Count == clients && peers.All(peer => Match.PositionOf(peer) is { } there && there.DistanceTo(at) < SameRoom), 30);
        Check(arrived, $"tutti i {clients} collegati arrivano in {level}: {string.Join(", ", peers.Select(peer => $"{peer} in {Format(Match.PositionOf(peer) ?? Vector3.Inf)}"))}");
        Step(level == StyleSamples.CampLevel ? "campo" : "dungeon", Format(at));
    }

    // SNZ-347: l'ospite porta tutti nel piano 1 del dungeon: la run di ognuno comincia con la sua classe. Vi abbatte i nemici di un punto, che
    // contano per chi gli è vicino.
    private async Task IntoTheFirstFloor()
    {
        var trial = Play!.GetNode<LevelTrial>("LevelTrial");
        var floor = trial.Floors!.Floors!.PlaceOf(1);
        Check(trial.Go(floor) is null, $"l'ospite porta tutti in {floor}");
        var built = await WaitUntil(() => trial.Level?.Plan.Level.Name == floor && trial.Arrival is { } at && Here.DistanceTo(at) < 3f, 30);
        var peers = _main.Session.PeersInWorld.ToList();
        var arrived = await WaitUntil(() => peers.Count == 2 && peers.All(peer => Match.PositionOf(peer) is { } there && there.DistanceTo(Here) < SameRoom), 30);
        var runs = _main.Simulation!.State.Runs;
        var everyone = Everyone();
        var begun = await WaitUntil(() => everyone.All(character => runs.Of(character.CharacterId) is not null), 15);
        Check(built && arrived && begun && everyone.All(character => runs.Of(character.CharacterId) == ClassRun.Begin(character.CharacterClass)),
            $"nel piano la run di ognuno comincia con la sua classe: {string.Join(", ", everyone.Select(character => $"{character.Name} {runs.Of(character.CharacterId)}"))}");
        Check(everyone.Select(character => character.CharacterClass).Distinct().Count() == 2, $"nel gruppo ci sono due classi: {string.Join(", ", everyone.Select(character => $"{character.Name} {character.CharacterClass.Value}"))}");

        foreach (var character in everyone)
        {
            _pointsBefore[character.CharacterId] = _main.Simulation.State.Progression.ProgressOf(character.CharacterId).Book;
        }

        var kills = _main.Simulation.Content.Parameters.ClassPoints.KillsPerPoint;
        for (var kill = 0; kill < kills; kill++)
        {
            Play.SimulateKillNearby();
        }

        Check(everyone.All(character => runs.Of(character.CharacterId)?.Kills == kills),
            $"i {kills} nemici abbattuti contano nella run di tutti, vicini: {string.Join(", ", everyone.Select(character => $"{character.Name} {runs.Of(character.CharacterId)}"))}");
    }

    // SNZ-347: secondo è uscito a metà run; l'ospite porta in città chi è rimasto, e la run di ognuno dà i punti alla sua classe, una volta sola.
    // Quella di secondo resta aperta, con ciò che aveva contato.
    private async Task OutOfTheDungeon()
    {
        var trial = Play!.GetNode<LevelTrial>("LevelTrial");
        var runs = _main.Simulation!.State.Runs;
        var everyone = Everyone();
        var gone = await WaitUntil(() => _main.Session.PeersInWorld.Count() == 1, 30);
        var city = trial.Floors!.Biome!.ExitTo!;
        Check(gone && trial.BackToAltar(), $"secondo è uscito a metà run, e l'ospite porta all'altare di {city} chi è rimasto");

        // ND-01: dall'uscita del dungeon si arriva nella città vera, davanti al portale dell'altare, e primo con lui, al suo posto accanto.
        var places = Play.Places!;
        var altar = places.Map.AltarOf(city)!.Value;
        var point = places.Map.PointOf(altar.Place, altar.At);
        var front = new Vector3(point.X, point.Y, point.Z);
        var peers = _main.Session.PeersInWorld.ToList();
        var there = await WaitUntil(() => places.Current?.Name == city && trial.Shown is null && Here.DistanceTo(front) < 3f
            && peers.All(peer => Match.PositionOf(peer) is { } at && at.DistanceTo(front) < SameRoom), 30);
        Check(there, $"l'ospite e primo sono in {city} davanti al portale ({Format(front)}): l'ospite in {places.Current?.Name} a {Format(Here)}, "
            + string.Join(", ", peers.Select(peer => $"{peer} in {Format(Match.PositionOf(peer) ?? Vector3.Inf)}")));
        Step("altare", city);
        await WaitStep($"{First}-altare");
        var ended = await WaitUntil(() => everyone.Take(2).All(character => runs.Of(character.CharacterId) is null), 30);
        var banner = Play.LevelNotice.Label.Text;
        await Delay(0.5);
        foreach (var character in everyone.Take(2))
        {
            CheckPaid(character, ended);
        }

        Check(banner == $"{ClassName(everyone[0].CharacterClass)}: +{Paid} punti", $"l'ospite legge «{banner}»");
        var away = everyone[2];
        Check(runs.Of(away.CharacterId) is { Kills: var counted } && counted == _main.Simulation.Content.Parameters.ClassPoints.KillsPerPoint,
            $"la run di secondo, uscito, resta aperta con ciò che aveva contato: {runs.Of(away.CharacterId)}");
    }

    // SNZ-347: secondo rientra fuori dal dungeon: la sua run, la stessa, finisce e dà i punti alla sua classe, una volta sola; nella partita
    // salvata nessuno è in una run.
    private async Task BackAfterTheRun()
    {
        var runs = _main.Simulation!.State.Runs;
        var progression = _main.Simulation.State.Progression;
        var everyone = Everyone();
        var ended = await WaitUntil(() => runs.Of(everyone[2].CharacterId) is null, 15);
        await Delay(0.5);
        CheckPaid(everyone[2], ended);
        var saved = everyone.Select(character => _main.Campaign!.Characters.First(each => each.CharacterId == character.CharacterId)).ToList();
        Check(saved.All(character => character.Run is null && character.Classes?.FirstOrDefault(entry => entry.Class == character.CharacterClass)?.Points == progression.ProgressOf(character.CharacterId).Book.Of(character.CharacterClass).Points),
            $"nella partita salvata dall'ospite nessuno è in una run e i punti ci sono: {string.Join(", ", saved.Select(character => $"{character.Name} run {character.Run?.ToString() ?? "nessuna"}"))}");
        Step("punti", Paid.ToString(CultureInfo.InvariantCulture));
    }

    // I punti di una run coi nemici di un punto, uscendo vivi.
    private int Paid => 1 + _main.Simulation!.Content.Parameters.ClassPoints.ExitBonus;

    // Il personaggio ha i punti della run nella sua classe, una volta e solo lì: rispetto a prima della run, quando ne aveva quelli dell'albero.
    private void CheckPaid(CampaignCharacter character, bool ended)
    {
        var book = _main.Simulation!.State.Progression.ProgressOf(character.CharacterId).Book;
        var gained = _main.Simulation.Content.Classes.All.Select(each => (each.Id, Gained: book.Of(each.Id).Points - _pointsBefore[character.CharacterId].Of(each.Id).Points)).Where(each => each.Gained != 0).ToList();
        Check(ended && gained.Count == 1 && gained[0].Id == character.CharacterClass && gained[0].Gained == Paid,
            $"fuori dal dungeon {character.Name} ha {Paid} punti di {character.CharacterClass.Value}, una volta e solo lì: {string.Join(", ", gained.Select(each => $"{each.Id.Value} +{each.Gained}"))}");
    }

    // Il personaggio dell'ospite, poi quelli di primo e di secondo.
    private List<CampaignCharacter> Everyone() =>
        [_main.Campaign!.Characters.First(each => each.CharacterId == Play!.Play!.CharacterId), .. new[] { First, Second }.Select(name => _main.Campaign!.Characters.First(each => each.Name == name))];

    private static string ClassName(ClassId characterClass) =>
        TranslationServer.Translate(ContentTextKeys.NameKey(ContentTextKeys.ClassType, characterClass.Value)).ToString();

    // Dalla scena di gioco appena aggiunta, prima che dica all'ospite di essere pronta: chi rientra fuori dal dungeon chiude la run subito.
    private void ListenToRunEnds() => _main.World.ChildEnteredTree += node =>
    {
        if (node is TestPlay play && play.GetNodeOrNull<MatchSync>("Match")?.Classes is { } classes)
        {
            classes.RunEnded += notice => _runNotices.Add((notice, play.LevelNotice.Label.Text));
        }
    };

    // SNZ-347: il client riceve una volta sola i punti della sua classe, li legge nel banner e li ha dall'ospite.
    private async Task CheckRunPoints()
    {
        var expected = int.Parse(await WaitStep("punti"), CultureInfo.InvariantCulture);
        var character = _main.Campaign!.Characters.First(each => each.Name == (_role == Back ? Second : _role));
        var characterClass = character.CharacterClass;
        var told = await WaitUntil(() => _runNotices.Count > 0 && _main.Simulation!.State.Progression.ProgressOf(character.CharacterId).Book.Of(characterClass).Points >= expected, 10);
        await Delay(0.5);
        Check(told && _runNotices.Count == 1 && _runNotices[0].Notice is { Points: var points, Died: false } notice && points == expected && notice.Class == characterClass.Value,
            $"riceve una volta sola i punti della sua classe {characterClass.Value}: {string.Join(", ", _runNotices.Select(each => $"{each.Notice.Class} +{each.Notice.Points}"))}");
        Check(_runNotices.Count > 0 && _runNotices[0].Banner == $"{ClassName(characterClass)}: +{expected} punti", $"legge «{(_runNotices.Count > 0 ? _runNotices[0].Banner : string.Empty)}»");
    }

    // SNZ-345: l'ospite dà a primo i punti del primo nodo dell'albero della sua classe, e solo di quella.
    private async Task GivePoints(string asked)
    {
        var (characterId, characterClass, root, _) = TreeOf(First);
        var progression = _main.Simulation!.State.Progression;
        Check(asked == root.Id.Value && progression.Characters.Contains(characterId), $"primo chiede i punti per {asked}, l'ospite ha il suo personaggio in partita");
        progression.AddClassPoints(characterId, characterClass.Id, root.Cost);
        Step("punti-dati", root.Cost.ToString(CultureInfo.InvariantCulture));
        await Delay(0.1);
    }

    // SNZ-345: l'ospite ha nella partita salvata ciò che ha deciso per primo: il primo nodo sbloccato, i punti spesi, le altre classi intatte.
    private void CheckClassTree(string told)
    {
        var (characterId, characterClass, root, child) = TreeOf(First);
        var book = _main.Simulation!.State.Progression.ProgressOf(characterId).Book;
        var saved = _main.Campaign!.Characters.First(character => character.CharacterId == characterId).Classes ?? [];
        var standing = saved.FirstOrDefault(entry => entry.Class == characterClass.Id);
        Check(book.Of(characterClass.Id).Has(root.Id) && !book.Of(characterClass.Id).Has(child.Id) && book.Of(characterClass.Id).Points == 0,
            $"l'ospite ha sbloccato a primo {root.Id.Value} e non {child.Id.Value}, con {book.Of(characterClass.Id).Points} punti ({told})");
        Check(standing is { Points: 0 } && standing.Unlocked.Select(node => node.Node).SequenceEqual([root.Id]) && saved.Count == 1,
            $"nella partita salvata dall'ospite primo ha {string.Join("; ", saved.Select(entry => $"{entry.Class.Value}: {entry.Points} punti, {string.Join("+", entry.Unlocked.Select(node => $"{node.Node.Value}({node.Cost})"))}"))}");
    }

    // Il personaggio di chi si chiama così, la sua classe e i due nodi dell'albero che la prova usa: uno che richiede solo un nodo senza
    // prerequisiti, e quel nodo. Dai dati della SNZ-346 il primo nodo dell'albero non è più il prerequisito unico di un altro (la sottoclasse ne
    // vuole due): si cerca la coppia.
    private (Guid CharacterId, ClassDef Class, ClassNodeDef Root, ClassNodeDef Child) TreeOf(string name)
    {
        var character = _main.Campaign!.Characters.First(each => each.Name == name);
        var characterClass = _main.Simulation!.Content.Classes.Get(character.CharacterClass);
        var child = characterClass.Tree.First(node => node.Requires.Count == 1 && characterClass.Tree.Any(other => other.Id == node.Requires.First() && other.Requires.Count == 0));
        var root = characterClass.Tree.First(node => node.Id == child.Requires.First());
        return (character.CharacterId, characterClass, root, child);
    }

    // ---------------------------------------------------------------- client

    // SNZ-342 (§12.2): una copia di un'altra versione del gioco (--game-version, solo nell'identità della sessione) resta nel menu con
    // «Versione diversa» e la versione dell'ospite, che arriva nel rifiuto (serverGameVersion).
    private async Task RunOtherVersion()
    {
        var session = _main.Session;
        var own = _options.Require("game-version");
        session.Identity = session.Identity! with { GameVersion = own };
        var menu = _main.Menu!;
        menu.JoinButton.EmitSignal(BaseButton.SignalName.Pressed);
        menu.JoinScreen.Address.Text = $"127.0.0.1:{_options.RequireInt("port")}";
        menu.JoinScreen.JoinButton.EmitSignal(BaseButton.SignalName.Pressed);
        var answered = await WaitUntil(() => Play is not null || (session.State == SessionState.Idle && menu.JoinScreen.Status.Text.Length > 0
            && !menu.JoinScreen.Status.Text.Contains("…", StringComparison.Ordinal)), 60);
        var text = menu.JoinScreen.Status.Text;
        Check(answered && Play is null && session.State == SessionState.Idle && text.Contains("Versione diversa", StringComparison.Ordinal)
              && text.Contains(GameVersion.Current, StringComparison.Ordinal) && text.Contains(own, StringComparison.Ordinal),
            $"con la versione {own} non entra e legge «{text}», con la versione dell'ospite {GameVersion.Current}");
    }

    // SNZ-345: primo chiede lo sblocco all'ospite; i no hanno il motivo, il sì arriva con i punti e i nodi nuovi.
    private async Task AskTheClassTree()
    {
        var (characterId, characterClass, root, child) = TreeOf(First);
        var classes = Match.Classes!;
        var answers = new List<ClassNodeAnswer>();
        classes.Answered += answers.Add;
        var progression = _main.Simulation!.State.Progression;
        ClassStanding Standing() => progression.ProgressOf(characterId).Book.Of(characterClass.Id);

        async Task<ClassNodeAnswer?> Ask(ClassNodeDef node)
        {
            var before = answers.Count;
            classes.RequestUnlock(characterClass.Id, node.Id);
            return await WaitUntil(() => answers.Count > before, 10) ? answers[before] : null;
        }

        var needsFirst = await Ask(child);
        var reason = needsFirst?.Code is { } code ? Reason(code, characterClass.Id, needsFirst.Detail) : "nessuna risposta";
        Check(needsFirst is { Code: ClassTreeErrorCodes.Requires } && needsFirst.Detail == root.Id.Value && Standing().Unlocked.Count == 0,
            $"senza {root.Id.Value} l'ospite non sblocca {child.Id.Value}: «{reason}»");
        var noPoints = await Ask(root);
        Check(noPoints is { Code: ClassTreeErrorCodes.NotEnoughPoints } && Standing().Points == 0,
            $"senza punti l'ospite non sblocca {root.Id.Value}: «{(noPoints?.Code is { } refused ? Reason(refused, characterClass.Id, noPoints.Detail) : "nessuna risposta")}»");

        Step($"{First}-punti", root.Id.Value);
        await WaitStep("punti-dati");
        var points = await WaitUntil(() => Standing().Points == root.Cost, 10);
        Check(points, $"l'ospite dice a primo i suoi {Standing().Points} punti di {characterClass.Id.Value}");
        var yes = await Ask(root);
        var unlocked = await WaitUntil(() => Standing().Has(root.Id) && Standing().Points == 0, 10);
        Check(yes is { Code: null } && unlocked, $"coi punti l'ospite sblocca {root.Id.Value}: risposta {yes?.Code ?? "sì"}, {Standing().Points} punti, nodi {string.Join("+", Standing().Unlocked)}");
        var again = await Ask(child);
        Check(again is { Code: ClassTreeErrorCodes.NotEnoughPoints } && !Standing().Has(child.Id),
            $"poi {child.Id.Value} costa {child.Cost} e i punti non bastano: «{(again?.Code is { } last ? Reason(last, characterClass.Id, again.Detail) : "nessuna risposta")}»");
        classes.Answered -= answers.Add;
        Step($"{First}-albero", string.Join("+", Standing().Unlocked));
    }

    // Il motivo di un no a schermo: il testo del codice, col nome del nodo di cui parla.
    private static string Reason(string code, ClassId characterClass, string? node) =>
        TextTemplate.Fill(TranslationServer.Translate($"error.{code}").ToString(), new Dictionary<string, string>
        {
            ["node"] = node is null ? string.Empty : TranslationServer.Translate(ContentTextKeys.ClassNodeNameKey(characterClass.Value, node)).ToString(),
        });

    private async Task RunClient()
    {
        ListenToRunEnds();
        var menu = _main.Menu!;
        menu.JoinButton.EmitSignal(BaseButton.SignalName.Pressed);
        menu.JoinScreen.Address.Text = $"127.0.0.1:{_options.RequireInt("port")}";
        menu.JoinScreen.JoinButton.EmitSignal(BaseButton.SignalName.Pressed);
        if (!await WaitUntil(() => Play is not null && Match.HostInWorld, 60))
        {
            throw new InvalidOperationException("non è entrato nella partita");
        }

        Match.OwnStateCorrected += () => _corrections++;
        if (_role != Back)
        {
            await WaitUntil(() => _main.JoinCreation is not null, 60);
            var screen = _main.JoinCreation ?? throw new InvalidOperationException("l'ospite non chiede di creare il personaggio");
            screen.CharacterNameEdit.Text = _role;
            screen.CharacterNameEdit.EmitSignal(LineEdit.SignalName.TextChanged, _role);
            if (_role == Second)
            {
                // SNZ-347: due classi nello stesso gruppo; secondo gioca con l'altra.
                // SNZ-352: la classe non si sceglie più a schermo; finché non c'è l'altare (SNZ-350) la prova la dà alla schermata.
                screen.StartingClass = screen.Choices.Classes[1].Id;
            }

            screen.CreateButton.EmitSignal(BaseButton.SignalName.Pressed);
        }

        if (!await WaitUntil(() => Play?.Play is not null, 60))
        {
            throw new InvalidOperationException("non gioca col suo personaggio");
        }

        switch (_role)
        {
            case First:
                await TakeTheLoot();
                await AskTheClassTree();
                Step($"{First}-dentro");
                await WaitStep("campo");
                await CheckArrival(StyleSamples.CampLevel, 1);
                await LeavesTheCommonThings();
                await PressAndRead();
                await Wander();
                await Gather();
                Step($"{First}-campo-fatto", Format(Here));
                await WaitStep("dungeon");
                await CheckArrival(StyleSamples.DungeonLevel, 2);
                await ThroughTheDoor();
                Step($"{First}-porta", Format(Here));
                await AtTheAltar(await WaitStep("altare"));
                await CheckRunPoints();
                await WaitStep("fine");
                break;
            case Second:
                // Entra a partita iniziata: arriva dove sta il gruppo.
                await CheckArrival(StyleSamples.CampLevel, 2);
                await WaitUntil(() => Spots().Count == CampSpots && Spots().All(look => look.IsWhole == (look.Key is not (Herb or Crate))), 10);
                CheckGathering("chi entra dopo");
                var known = await WaitUntil(() => GroupChestOre() == ArrivingOre, 10);
                Check(known && Held("iron_ore") == 0, $"chi entra dopo vede nella grande cassa il minerale di primo ({GroupChestOre()}), e non ha lasciato niente ({Held("iron_ore")})");
                CheckShatter("chi entra dopo", false);
                await EmptyTheChest(int.Parse(await WaitStep($"{Second}-vieni"), CultureInfo.InvariantCulture));
                Step($"{Second}-campo-fatto", Format(Here));
                await WaitStep("dungeon");
                await CheckArrival(StyleSamples.DungeonLevel, 2);
                await WaitStep($"{First}-porta");
                await ThroughTheDoor();
                Step($"{Second}-porta", Format(Here));
                await WaitStep($"{Second}-esci");
                Check(_runNotices.Count == 0, $"esce a metà run, senza punti: {_runNotices.Count} avvisi");
                break;
            default:
                // Rientra: arriva dove sta il gruppo, non dove era uscito; dalla SNZ-347 fuori dal dungeon, dove la sua run finisce.
                await CheckArrival(StyleSamples.DungeonLevel, 2);
                Step($"{Back}-dentro", Format(Here));
                await CheckRunPoints();
                await WaitStep("fine");
                break;
        }

        Check(_corrections == 0, $"l'ospite non l'ha mai riportato indietro: {_corrections} correzioni");
    }

    // ND-01: l'ospite ha riportato il gruppo dal dungeon all'altare: questo client è nella città vera, costruita, col piano andato via, accanto
    // all'ospite e mai riportato indietro.
    private async Task AtTheAltar(string city)
    {
        var trial = Play!.GetNode<LevelTrial>("LevelTrial");
        var places = Play.Places!;
        var there = await WaitUntil(() => places.Current?.Name == city && places.Level is { Visible: true } && trial.Shown is null && !Play.Player.IsAirborne
            && Match.Avatars.Values.All(pawn => pawn.GlobalPosition.DistanceTo(Here) < SameRoom), 20);
        Check(there && _corrections == 0, $"è all'altare di {city} col gruppo: in {places.Current?.Name} a {Format(Here)}, piano aperto {trial.Shown is not null}, {_corrections} correzioni");
        Step($"{First}-altare", Format(Here));
    }

    // Nel luogo, costruito, al suo posto, e vede gli altri lì.
    private async Task CheckArrival(string level, int others)
    {
        var arrived = await WaitUntil(() => Samples.Level?.Name == level && !Play!.Player.IsAirborne && Samples.Level.GlobalPosition.DistanceTo(Here) < 40f, 30);
        Check(arrived && Samples.Blocks().Any(), $"è in {level}, costruito ({Samples.Blocks().Count()} blocchi di pezzi): in {Format(Here)}");
        var seen = await WaitUntil(() => Match.Avatars.Count == others && Match.Avatars.Values.All(pawn => pawn.GlobalPosition.DistanceTo(Here) < SameRoom), 20);
        await Delay(0.5);
        var pawns = string.Join(", ", Match.Avatars.Select(pawn => $"{pawn.Key} in {Format(pawn.Value.GlobalPosition)}"));
        Check(seen && Match.Avatars.Values.All(pawn => pawn.IsVisibleInTree()), $"vede gli altri {others} nello stesso luogo: {pawns}");
        Check(Match.Avatars.Values.All(pawn => Flat(pawn.GlobalPosition).DistanceTo(Flat(Here)) >= OwnSpot), $"ha il suo posto, lontano dagli altri: lui in {Format(Here)}, gli altri {pawns}");
    }

    // SNZ-34: tutto intero all'arrivo; il ciuffo raccolto con l'invito va nello zaino, la cassa colpita si rompe, per tutti.
    private async Task Gather()
    {
        // La cassa (SNZ-241) non ha segno: non si rompe.
        var whole = await WaitUntil(() => Spots().Count == CampSpots && Spots().All(look => look.IsWhole && (_main.Gathering.MarkOf(look.Key) is null) == (look.Key is Chest or GroupChest)), 10);
        Check(whole, $"vede interi i {CampSpots} posti della raccolta, coi segni dell'ospite e la cassa senza: {Describe()}");
        if (!_main.Gathering.Looks.TryGetValue(Herb, out var herb) || !_main.Gathering.Looks.TryGetValue(Crate, out var crate))
        {
            Check(false, $"il campo campione ha {Herb} e {Crate}: {Describe()}");
            return;
        }

        await WalkTo(herb.GlobalPosition, 1.8f);
        // Il luogo campione ha più inviti (la piazza ha quello della Fucina, SNZ-27): sceglie quello che ha un posto da offrire.
        var invites = Samples.Shown?.GetChildren().OfType<InteractionInvite>().ToList() ?? [];
        invites.ForEach(each => each.Refresh());
        var invite = invites.FirstOrDefault(each => each.Chosen is not null);
        Check(invite?.Chosen == herb.GetParent(), $"davanti al ciuffo l'invito è «{invite?.Label.Text}» per {invite?.Chosen?.Name}");
        invite?.Chosen?.Use();
        var gathered = await WaitUntil(() => !herb.IsWhole && Herbs() > 0, 5);
        Check(gathered && Herbs() == herb.Definition!.Loot[0].Count[0], $"raccoglie il ciuffo: intero {herb.IsWhole}, {Herbs()} erbe nello zaino");

        await WalkTo(crate.GlobalPosition, 1.3f);
        var toward = crate.GlobalPosition - Here;
        Play!.Camera.SetLook(Mathf.Atan2(-toward.X, -toward.Z), 0f);
        await Delay(0.2);
        Check(Play.PlayerCombat.Attack() is { IsSuccess: true }, "davanti alla cassa l'attacco parte");
        var broken = await WaitUntil(() => !crate.IsWhole, 5);
        Check(broken, "colpita, la cassa si rompe");
        await Delay(0.5);
        CheckGathering("chi raccoglie");
        CheckShatter("chi raccoglie", true);
        await FillTheChest(invites);
    }

    // SNZ-241: davanti alla cassa l'invito è «Apri la cassa»; E la apre accanto allo zaino, vuota, e le erbe messe dentro le sa l'ospite.
    private async Task FillTheChest(List<InteractionInvite> invites)
    {
        if (!_main.Gathering.Looks.TryGetValue(Chest, out var chest) || _main.Inventory is not { ChestExchange: { } chests } screen)
        {
            Check(false, $"il campo campione ha la cassa {Chest} e lo zaino le casse: {Describe()}");
            return;
        }

        await WalkTo(chest.GlobalPosition, 1.6f);
        invites.ForEach(each => each.Refresh());
        var invite = invites.FirstOrDefault(each => each.Chosen is not null);
        Check(invite?.Chosen == chest.GetParent() && invite.Label.Text == TranslationServer.Translate("interaction.open_trunk").ToString(),
            $"davanti al baule l'invito è «{invite?.Label.Text}» per {invite?.Chosen?.Name}");
        invite?.Chosen?.Use();
        var opened = await WaitUntil(() => screen.Visible && screen.OpenedChest == Chest && screen.Loot.Visible && chests.ChestOf(Chest) is not null, 5);
        Check(opened && chests.ChestOf(Chest)!.Placed.Count == 0, $"E apre la cassa accanto allo zaino, vuota fuori dal dungeon: aperta {screen.OpenedChest}, {chests.ChestOf(Chest)?.Placed.Count} pile");
        var herbs = Herbs();
        var slot = _main.Inventory.Carried!.Inventory.Slots.ToList().FindIndex(pile => pile?.ItemId.Value == "healing_herb");
        chests.PutInChest(Chest, slot);
        var put = await WaitUntil(() => Herbs() == 0 && ChestHerbs() == herbs, 5);
        Check(put && herbs > 0, $"le {herbs} erbe vanno nella cassa: {Herbs()} nello zaino, {ChestHerbs()} nella cassa");
        screen.Toggle();
    }

    // SNZ-254: primo prende minerale e spada coi comandi di prova, al campo base vero: lì non lascia niente, perché non vi arriva. SNZ-272: la
    // spada la chiede Fine, e Fine gliela dà l'ospite, che decide il grado e lo manda con la pila.
    private async Task TakeTheLoot()
    {
        Match.RequestDebugCommand(new DebugCommandRequest($"dai iron_ore {ArrivingOre}"));
        Match.RequestDebugCommand(new DebugCommandRequest("dai iron_sword 1 fine"));
        var given = await WaitUntil(() => Held("iron_ore") == ArrivingOre && Held("iron_sword") == 1, 15);
        await Delay(1.0);
        Check(given && Held("iron_ore") == ArrivingOre, $"coi comandi di prova ha {Held("iron_ore")} minerali e {Held("iron_sword")} spade, e li tiene al campo base vero");
        Check(SwordGrade() == ItemGrade.Fine, $"la spada chiesta Fine all'ospite arriva {SwordGrade()}");
    }

    private ItemGrade? SwordGrade() => Play?.Play?.Carried?.Inventory.Slots.FirstOrDefault(pile => pile?.ItemId.Value == "iron_sword")?.Grade;

    // SNZ-254: arrivato col gruppo nel campo campione, il minerale va da solo nella grande cassa, la spada resta; un avviso lo dice, e la
    // cassa com'è la sa anche lui.
    private async Task LeavesTheCommonThings()
    {
        var left = await WaitUntil(() => Held("iron_ore") == 0 && GroupChestOre() == ArrivingOre, 10);
        Check(left && Held("iron_sword") == 1 && SwordGrade() == ItemGrade.Fine,
            $"arrivato, il minerale va nella grande cassa e la spada resta, Fine: {Held("iron_ore")} minerali e {Held("iron_sword")} spade addosso ({SwordGrade()}), {GroupChestOre()} nella cassa");
        // SNZ-269: un avviso piccolo per oggetto, non la scritta grande.
        var lines = Play!.GetTree().GetNodesInGroup(ToastStack.ToastGroup).Select(toast => toast.FindChildren("*", "Label", true, false).OfType<Label>().Select(label => label.Text).FirstOrDefault()).ToList();
        Check(!Play!.LevelNotice.Label.Visible && lines.Count == 1 && lines[0] == $"Minerale di ferro ×{ArrivingOre} → grande cassa", $"l'avviso dice «{string.Join("», «", lines)}» (la scritta grande: {Play.LevelNotice.Label.Visible})");
    }

    private int GroupChestOre() => (Play is null ? null : Match.Items?.ChestOf(GroupChest))?.Slots.OfType<ItemPile>()
        .Where(pile => pile.ItemId.Value == "iron_ore").Sum(pile => pile.Quantity) ?? 0;

    private int Held(string item) => Play?.Play?.Carried?.Inventory.Slots.Where(pile => pile?.ItemId.Value == item).Sum(pile => pile!.Quantity) ?? 0;

    // SNZ-241: chi entra dopo vede nella cassa ciò che vi ha messo primo, e lo prende.
    private async Task EmptyTheChest(int herbs)
    {
        if (!_main.Gathering.Looks.TryGetValue(Chest, out var chest) || _main.Inventory is not { ChestExchange: { } chests })
        {
            Check(false, $"chi entra dopo ha la cassa {Chest} e lo zaino le casse");
            return;
        }

        await WalkTo(chest.GlobalPosition, 1.6f);
        _main.Gathering.Open(Chest);
        var seen = await WaitUntil(() => ChestHerbs() == herbs, 5);
        Check(seen && herbs > 0, $"chi entra dopo vede nella cassa le {herbs} erbe di primo: {ChestHerbs()}");
        chests.TakeFromChest(Chest, null);
        var taken = await WaitUntil(() => ChestHerbs() == 0 && Herbs() == herbs, 5);
        Check(taken, $"chi entra dopo prende tutto dalla cassa: {ChestHerbs()} nella cassa, {Herbs()} nello zaino");
    }

    private int ChestHerbs() => (Play is null ? null : Match.Items?.ChestOf(Chest))?.Slots.OfType<ItemPile>()
        .Where(pile => pile.ItemId.Value == "healing_herb").Sum(pile => pile.Quantity) ?? 0;

    // Consumati il ciuffo e la cassa, interi gli altri: su questo PC.
    private void CheckGathering(string who) =>
        Check(Spots().Count == CampSpots && Spots().All(look => look.IsWhole == (look.Key is not (Herb or Crate))), $"{who} vede consumati il ciuffo e la cassa, e interi gli altri: {Describe()}");

    // SNZ-244: chi era nel campo quando la cassa si è rotta l'ha vista schizzare; chi entra dopo no.
    private void CheckShatter(string who, bool sawItBreak)
    {
        var bursts = Play?.GetNodeOrNull<ShatterBursts>(ShatterBursts.NodeName);
        Check(bursts is not null && (sawItBreak ? bursts.Bursts > 0 && bursts.LastKey == Crate : bursts.Bursts == 0),
            $"{who} {(sawItBreak ? "vede" : "non vede")} schizzare la cassa rotta: {bursts?.Bursts} rotture, l'ultima {bursts?.LastKey}");
    }

    private List<GatheringLook> Spots() => [.. _main.Gathering.Looks.Values.Where(look => look.Place == StyleSamples.CampLevel)];

    private string Describe() => string.Join(", ", Spots().OrderBy(look => look.Key, StringComparer.Ordinal).Select(look => $"{look.Key} {(look.IsWhole ? "intero" : "consumato")}"));

    private int Herbs() => _main.Inventory?.Carried?.Inventory.Slots.OfType<ItemPile>().Where(pile => pile.ItemId.Value == "healing_herb").Sum(pile => pile.Quantity) ?? 0;

    // Cammina verso un punto finché non ci è vicino, girando la camera verso di lui.
    private async Task WalkTo(Vector3 target, float near)
    {
        var deadline = Time.GetTicksMsec() + 8000;
        Input.ActionPress(MoveUp);
        while (Time.GetTicksMsec() < deadline)
        {
            var toward = target - Here;
            toward.Y = 0f;
            if (toward.Length() < near)
            {
                break;
            }

            Play!.Camera.SetLook(Mathf.Atan2(-toward.X, -toward.Z), Mathf.DegToRad(-8f));
            await NextFrame();
        }

        Input.ActionRelease(MoveUp);
        await Delay(0.5);
        Check(Flat(Here).DistanceTo(Flat(target)) < near + 0.5f, $"arriva a {Format(target)}: è in {Format(Here)}");
    }

    // F7 su chi si è unito: un avviso dice che decide chi ospita, e non si va da nessuna parte.
    private async Task PressAndRead()
    {
        var before = Here;
        Push(StyleSamples.CampKey);
        await Delay(0.3);
        var label = Play!.LevelNotice.Label;
        Check(label.Visible && label.Text == Tr(HostDecidesKey) && label.Text != HostDecidesKey, $"F7 sul client mostra l'avviso «{label.Text}» (visibile {label.Visible})");
        Check(Here.DistanceTo(before) < 0.2f && Samples.Level?.Name == StyleSamples.CampLevel, $"e resta dov'era: da {Format(before)} a {Format(Here)}");
    }

    // Nel campo: cammina, corre e salta, avanti e indietro.
    private async Task Wander()
    {
        Play!.Camera.SetLook(0f, Mathf.DegToRad(-8f));
        var from = Here;
        Input.ActionPress(MoveUp);
        await Delay(0.8);
        Input.ActionPress(Run);
        await Delay(0.4);
        Jump();
        await Delay(0.8);
        Input.ActionRelease(Run);
        Input.ActionRelease(MoveUp);
        var far = Here.DistanceTo(from);
        Input.ActionPress(MoveDown);
        Jump();
        await Delay(1.0);
        Input.ActionRelease(MoveDown);
        await Delay(1.0);
        Check(far > 3f && Samples.Level?.Name == StyleSamples.CampLevel && _corrections == 0,
            $"nel campo cammina, corre e salta: {far:0.0} m in avanti, ora in {Format(Here)}, {_corrections} correzioni");
    }

    // Nel dungeon: dal corridoio verso nord, oltre la porta, nella stanza.
    private async Task ThroughTheDoor()
    {
        Play!.Camera.SetLook(0f, Mathf.DegToRad(-8f));
        var corner = Samples.Level?.GlobalPosition ?? Vector3.Inf;
        Input.ActionPress(MoveUp);
        var inside = await WaitUntil(() => Here.Z - corner.Z < RoomSide, 6);
        Input.ActionRelease(MoveUp);
        await Delay(1.0);
        Check(inside && Here.Z - corner.Z < RoomSide && _corrections == 0, $"passa dalla porta della stanza: è in {Format(Here - corner)} dall'angolo del dungeon, {_corrections} correzioni");
    }

    // ---------------------------------------------------------------- comuni

    /// <summary>La partita salvata dell'ospite, col suo personaggio al campo base.</summary>
    private static void CreateCampaign()
    {
        var content = GameComposition.Compose(new GodotContentSource("res://dati")).Value.Content;
        var storage = SaveLocation.OpenStorage();
        var member = new CampaignMember(new SettingsStore(storage).LoadOrCreate(Guid.NewGuid).Value.MemberId, "Ospite");
        var request = new NewGameRequest("Prova gruppo", "Ospite", new("human"), new("warrior"), new("blacksmith"));
        var store = new CampaignStore(storage, content);
        var created = NewGame.Create(store, content, Guid.NewGuid(), "Prova gruppo", request.ToCharacter(Guid.NewGuid(), member, HostStart), "test", DateTimeOffset.Now);
        if (!created.IsSuccess)
        {
            throw new InvalidOperationException($"partita di prova non creata: {string.Join("; ", created.Errors)}");
        }
    }

    private static Vector2 Flat(Vector3 at) => new(at.X, at.Z);

    private static string Format(Vector3 at) => string.Create(CultureInfo.InvariantCulture, $"({at.X:0.00}, {at.Y:0.00}, {at.Z:0.00})");

    private void Push(Key key)
    {
        GetViewport().PushInput(new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = true });
        GetViewport().PushInput(new InputEventKey { PhysicalKeycode = key, Keycode = key, Pressed = false });
    }

    private void Jump()
    {
        GetViewport().PushInput(new InputEventAction { Action = "jump", Pressed = true });
        GetViewport().PushInput(new InputEventAction { Action = "jump", Pressed = false });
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
