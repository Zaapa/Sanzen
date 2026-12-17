using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Levels;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Save;
using Sanzen.Gameplay.Interactions;
using Sanzen.UI;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Costruire sui lotti, da soli (SNZ-26, livello 2), dalla scena principale coi dati veri: accanto a un lotto libero l'invito dice «Lotto
/// libero: costruisci» e apre la scelta, con le strutture di <c>strutture.json</c> nel loro ordine e il loro costo; senza abbastanza si
/// legge «Ti mancano: …» e non si costruisce niente; con abbastanza la Fucina è sul lotto (il suo invito «Lavora: Fucina», il lotto
/// sparito), il costo è tolto e la partita salvata la porta; su un altro lotto la Fucina non c'è più fra le scelte; chi sta sul lotto
/// quando nasce l'edificio va sul bordo. Con una struttura di prova aggiunta al file, coi suoi testi e la casa come edificio, la scelta la
/// mostra fra le altre, nell'ordine del file, e si costruisce: senza codice.
/// </summary>
public sealed class BuildCheck
{
    private const string Camp = "campo_base";
    private const string DataDirectory = "res://dati";
    private static readonly StructureId Forge = new("forge");
    private static readonly StructureId Laboratory = new("laboratory");
    private static readonly StructureId Kiln = new("test_kiln");
    private static readonly ItemId Coin = new("coin");
    private static readonly ItemId Ore = new("iron_ore");
    private static readonly ItemId Potion = new("healing_potion");

    private readonly Node _host;
    private readonly PackedScene _mainScene;
    private readonly List<string> _failures = [];
    private Main _main = null!;

    private BuildCheck(Node host, PackedScene mainScene) => (_host, _mainScene) = (host, mainScene);

    private TestPlay Play => (TestPlay)_main.World.GetChild(0);

    private GamePlaces Places => Play.Places!;

    private CharacterInventory Mine => Play.Play!.Carried!.Inventory;

    private BuildScreen Screen => _main.Building ?? throw new InvalidOperationException("la scena non ha la schermata della costruzione");

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var check = new BuildCheck(host, mainScene);
        var campaigns = Path.Combine(SaveLocation.FromCommandLine() ?? throw new InvalidOperationException("la prova vuole la cartella dei salvataggi"), CampaignStore.CampaignsDirectory);
        Delete(campaigns);
        Localization.SetLanguage("it", persist: false);
        try
        {
            await check.Open(null);
            await check.TheForgeIsBuiltOnceWithEnough();
            check.Close();
            await check.ATestStructureInTheFileIsAChoice();
            check.Close();
        }
        finally
        {
            Delete(campaigns);
        }

        return check._failures;
    }

    private async Task TheForgeIsBuiltOnceWithEnough()
    {
        var campaign = await StartNewGame();
        var plot = Plot("18_38");
        await Stand(new Vector3(plot.X, 0f, plot.Z + 8.5f));
        var invite = Places.Invite!;
        Expect(invite.Chosen?.Marker?.Kind == LevelMarkerKind.Plot && invite.Label.Text == "Lotto libero: costruisci", $"accanto al lotto si legge «{invite.Label.Text}»");
        invite.Chosen?.Use();
        await Frames(1);
        Expect(Screen.Visible && Screen.PlotId == "18_38" && Screen.Choices.SequenceEqual([Forge, Laboratory]), $"la scelta sul lotto {Screen.PlotId}: {string.Join(", ", Screen.Choices)}");
        Expect(Screen.CostTexts.FirstOrDefault()?.SequenceEqual(["Moneta 0/60", "Minerale di ferro 0/8"]) == true, $"il costo della Fucina si legge «{string.Join(" · ", Screen.CostTexts.FirstOrDefault() ?? [])}»");

        // Senza abbastanza: si dice che cosa manca, e niente si costruisce.
        Give(Coin, 50);
        await Press(Forge);
        Expect(Screen.MessageLabel.Text == "Ti mancano: Moneta ×10, Minerale di ferro ×8", $"senza abbastanza si legge «{Screen.MessageLabel.Text}»");
        Expect(_main.Building is not null && Count(Coin) == 50 && Plots.Of(Places.Level!.Plan.Markers).Count == 4, $"senza abbastanza si è costruito: {Count(Coin)} monete, {Plots.Of(Places.Level!.Plan.Markers).Count} lotti");

        // Con abbastanza: la Fucina è sul lotto, il costo è tolto e la partita salvata la porta.
        Give(Coin, 20);
        Give(Ore, 10);
        await Press(Forge);
        await Physics(5);
        Expect(Screen.MessageLabel.Text == "Costruito: Fucina" && Screen.Choices.Count == 0, $"costruita la Fucina si legge «{Screen.MessageLabel.Text}», scelte {Screen.Choices.Count}");
        Expect(Count(Coin) == 10 && Count(Ore) == 2, $"dopo la Fucina restano {Count(Coin)} monete e {Count(Ore)} minerali");
        var markers = Places.Level!.Plan.Markers;
        Expect(!Plots.Of(markers).Any(one => Plots.IdOf(one) == "18_38") && markers.Any(one => one is { Kind: LevelMarkerKind.Structure, Id: "forge" } && Plots.Covers(plot, one.X, one.Z)),
            "sul lotto non c'è l'incudine della Fucina, o c'è ancora il lotto");
        var saved = new CampaignStore(SaveLocation.OpenStorage(), _main.Simulation!.Content).Load(campaign).Value;
        Expect(saved.BaseCamp!.Plots.SequenceEqual([new CampaignPlot("18_38", Forge)]), $"la partita salvata ha {string.Join(", ", saved.BaseCamp.Plots)}");
        Screen.Close();

        // SNZ-238: «vai campo_base» (e ogni apertura del luogo dalla console) mostra il campo coi suoi edifici, non nudo.
        var trial = Play.GetNode<LevelTrial>("LevelTrial");
        Expect(trial.Go(Camp) is null, "«vai campo_base» non apre il luogo");
        for (var frame = 0; frame < 120 && trial.Level?.Plan.Level.Name != Camp; frame++)
        {
            await Frames(1);
        }

        var shown = trial.Level?.Plan.Markers ?? [];
        Expect(shown.Any(one => one is { Kind: LevelMarkerKind.Structure, Id: "forge" }) && !Plots.Of(shown).Any(one => Plots.IdOf(one) == "18_38"),
            "dopo «vai campo_base» la Fucina costruita non c'è, o c'è ancora il lotto libero");

        // L'incudine invita a lavorare.
        var anvil = markers.First(one => one is { Kind: LevelMarkerKind.Structure, Id: "forge" });
        await Stand(new Vector3(anvil.X + 0.5f, 0f, anvil.Z + 0.5f));
        Expect(Places.Invite!.Chosen?.Marker?.Kind == LevelMarkerKind.Structure && Places.Invite.Label.Text == "Lavora: Fucina", $"all'incudine si legge «{Places.Invite.Label.Text}»");

        // SNZ-216: la Fucina costruita ha il suo deposito, che si salva col suo lotto. L'elmo costa 3 minerali: ne restano 2.
        Give(Ore, 3);
        Places.Invite.Chosen?.Use();
        await Frames(1);
        var crafting = _main.Crafting!;
        crafting.Select(new RecipeId("iron_helmet"));
        crafting.CraftButton.EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(2);
        var helmets = crafting.Work?.Stores?.Of(Forge)?.Slots.Sum(pile => pile?.ItemId == new ItemId("iron_helmet") ? pile.Quantity : 0) ?? -1;
        var file = SaveLocation.OpenStorage().ReadAllText(CampaignStore.PathOf(campaign));
        var onPlot = JsonNode.Parse(file)?["baseCamp"]?["plots"]?[0]?["store"]?.AsArray().Count ?? 0;
        Expect(crafting.Visible && crafting.MessageLabel.Text == "Pronto: Elmo di ferro è nel deposito" && helmets == 1 && onPlot == 1,
            $"alla Fucina costruita «{crafting.MessageLabel.Text}», nel deposito {helmets} elmi, {onPlot} pile nel deposito del lotto salvato");
        crafting.Close();
        await Frames(1);

        // Su un altro lotto la Fucina non c'è più; chi ci sta sopra quando nasce il Laboratorio va sul bordo.
        var other = Plot("58_58");
        await Stand(new Vector3(other.X, 0f, other.Z));
        Screen.Open("58_58");
        await Frames(1);
        Expect(Screen.Choices.SequenceEqual([Laboratory]), $"dopo la Fucina la scelta è {string.Join(", ", Screen.Choices)}");
        Give(Coin, 40);
        Give(Ore, 2);
        Give(Potion, 2);
        await Press(Laboratory);
        await Physics(10);
        var at = Places.Level!.ToLocal(Play.Player.GlobalPosition);
        Expect(Screen.MessageLabel.Text == "Costruito: Laboratorio" && !Plots.Covers(other, at.X, at.Z), $"costruito il Laboratorio si legge «{Screen.MessageLabel.Text}», e il personaggio è in {at}");
        Screen.Close();

        // Costruito tutto, i lotti liberi che restano non invitano più a costruire, e non si legge «Lotto libero».
        var free = Plots.Of(Places.Level!.Plan.Markers).First();
        await Stand(new Vector3(free.X, 0f, free.Z));
        await Frames(2);
        var hint = Places.Level!.GetChildren().OfType<PlotHint>().Single();
        Expect(Places.Invite!.Chosen?.Marker?.Kind != LevelMarkerKind.Plot && !hint.Label.Visible,
            $"costruito tutto, sul lotto libero si legge ancora un invito ({Places.Invite.Chosen?.Marker?.Kind}), «Lotto libero» visibile {hint.Label.Visible}");
    }

    private async Task ATestStructureInTheFileIsAChoice()
    {
        var structures = JsonNode.Parse(Godot.FileAccess.GetFileAsString($"{DataDirectory}/strutture.json"))!.AsObject();
        structures["entries"]!.AsArray().Insert(1, JsonNode.Parse("""
            { "id": "test_kiln", "job": "blacksmith", "visual": "casa", "cost": [ { "itemId": "coin", "quantity": 5 } ] }
            """));
        var texts = new Translation { Locale = "it" };
        texts.AddMessage("structure.test_kiln.name", "Fornace di prova");
        TranslationServer.AddTranslation(texts);
        try
        {
            await Open(MemoryContentSource.FromDirectory(DataDirectory, new Dictionary<string, string> { ["strutture.json"] = structures.ToJsonString() }));
            await StartNewGame();
            Screen.Open("18_58");
            await Frames(1);
            Expect(Screen.Choices.SequenceEqual([Forge, Kiln, Laboratory]), $"con la struttura di prova nel file la scelta è {string.Join(", ", Screen.Choices)}");
            var name = Screen.ChoiceList.GetNodeOrNull<Label>("test_kiln/Text/Name")?.Text;
            Expect(name == "Fornace di prova", $"la struttura di prova si chiama «{name}»");
            Give(Coin, 5);
            await Press(Kiln);
            await Physics(5);
            Expect(Screen.MessageLabel.Text == "Costruito: Fornace di prova" && !Plots.Of(Places.Level!.Plan.Markers).Any(one => Plots.IdOf(one) == "18_58"),
                $"la struttura di prova si costruisce: «{Screen.MessageLabel.Text}»");
            Screen.Close();
        }
        finally
        {
            TranslationServer.RemoveTranslation(texts);
        }
    }

    private async Task<Guid> StartNewGame()
    {
        var content = _main.Simulation!.Content;
        var character = new NewCharacter(Guid.NewGuid(), new CampaignMember(_main.Session.MemberId, "Prova"), "Prova",
            content.Races.All[0].Id, content.Classes.All[0].Id, content.Jobs.All[0].Id, _main.Places.BaseCamp);
        var created = Sanzen.Core.Save.NewGame.Create(new CampaignStore(SaveLocation.OpenStorage(), content), content, Guid.NewGuid(), "Prova lotti", character, "test", DateTimeOffset.Now).Value;
        _main.EnterCampaign(created, character.CharacterId);
        await Physics(30);
        Expect(Places.Current?.Name == Camp, $"la partita nuova è in {Places.Current?.Name}");
        return created.CampaignId;
    }

    private LevelMarker Plot(string id) => Plots.Of(Places.Level!.Plan.Markers).Single(one => Plots.IdOf(one) == id);

    private void Give(ItemId item, int quantity)
    {
        var content = _main.Simulation!.Content;
        new ItemRules(content.Items, content.Parameters.Inventory, Guid.NewGuid).Add(Mine, item, quantity);
    }

    private int Count(ItemId item) => Mine.Slots.Sum(pile => pile?.ItemId == item ? pile.Quantity : 0);

    private async Task Press(StructureId structure)
    {
        await Frames(1);
        if (Screen.BuildButtonOf(structure) is not { } button)
        {
            Expect(false, $"nella scelta non c'è «Costruisci» per {structure.Value}");
            return;
        }

        button.EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(2);
    }

    private async Task Stand(Vector3 at)
    {
        Play.Player.PutBack(Places.Level!.ToGlobal(at));
        await Physics(5);
        await Frames(1);
        Places.Invite!.Refresh();
    }

    private async Task Open(Sanzen.Core.Data.Loading.IContentSource? source)
    {
        _main = _mainScene.Instantiate<Main>();
        _main.DebugCommandsOverride = true;
        _main.ContentSource = source;
        _host.AddChild(_main);
        await Frames(1);
    }

    private void Close()
    {
        _host.RemoveChild(_main);
        _main.Free();
    }

    private async Task Frames(int count)
    {
        for (var frame = 0; frame < count; frame++)
        {
            await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    private async Task Physics(int count)
    {
        for (var step = 0; step < count; step++)
        {
            await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }

    private void Expect(bool condition, string failure)
    {
        if (!condition)
        {
            _failures.Add($"costruire: {failure}");
        }
    }

    private static void Delete(string path)
    {
        if (Directory.Exists(path))
        {
            Directory.Delete(path, recursive: true);
        }
    }
}
