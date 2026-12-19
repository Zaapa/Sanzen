using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Levels;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Save;
using Sanzen.Net;
using Sanzen.UI;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// La grande cassa del gruppo, da soli (SNZ-254, livello 2), dalla scena principale coi dati veri: nel campo base c'è, più grande di una
/// cassa, e invita ad aprirla. Chi torna dalla città vi lascia da solo minerali, erbe e le pozioni oltre quelle della cintura, e tiene arma,
/// gioiello e monete; un avviso dice che cosa, e la partita salvata ha la cassa piena. Alla Fucina l'elmo si fa coi minerali della cassa: gli
/// ingredienti li contano, e lavorare li toglie da lì.
/// </summary>
public sealed class GroupChestCheck
{
    private const string Camp = "campo_base";
    private const string Town = "citta";
    private const string Key = "campo_base/GroupChest/37/1/33";
    private static readonly StructureId Forge = new("forge");
    private static readonly ItemId Coin = new("coin");
    private static readonly ItemId Ore = new("iron_ore");
    private static readonly ItemId Herb = new("healing_herb");
    private static readonly ItemId Potion = new("healing_potion");
    private static readonly ItemId Sword = new("iron_sword");
    private static readonly ItemId Amulet = new("copper_amulet");
    private static readonly PieceId BigChest = new("grande_cassa");
    private static readonly PieceId Crate = new("cassa");
    private static readonly ItemId Helmet = new("iron_helmet");

    private readonly Node _host;
    private readonly PackedScene _mainScene;
    private readonly List<string> _failures = [];
    private Main _main = null!;

    private GroupChestCheck(Node host, PackedScene mainScene) => (_host, _mainScene) = (host, mainScene);

    private TestPlay Play => (TestPlay)_main.World.GetChild(0);

    private GamePlaces Places => Play.Places!;

    private MatchItems Items => Play.GetNode<MatchSync>("Match").Items!;

    private CharacterInventory Mine => Play.Play!.Carried!.Inventory;

    public static async Task<List<string>> Run(Node host, PackedScene mainScene)
    {
        var check = new GroupChestCheck(host, mainScene);
        var campaigns = Path.Combine(SaveLocation.FromCommandLine() ?? throw new InvalidOperationException("la prova vuole la cartella dei salvataggi"), CampaignStore.CampaignsDirectory);
        Delete(campaigns);
        Localization.SetLanguage("it", persist: false);
        try
        {
            check._main = mainScene.Instantiate<Main>();
            check._main.DebugCommandsOverride = true;
            host.AddChild(check._main);
            await check.Frames(1);
            await check.TheCommonThingsGoInTheChest_AndTheForgeTakesFromIt();
            host.RemoveChild(check._main);
            check._main.Free();
        }
        finally
        {
            Delete(campaigns);
        }

        return check._failures;
    }

    private async Task TheCommonThingsGoInTheChest_AndTheForgeTakesFromIt()
    {
        var campaign = await StartNewGame();
        var look = _main.Gathering.Looks.GetValueOrDefault(Key);
        // Dalla SNZ-258 la grande cassa ha il pezzo suo, grande_cassa, non la cassa ingrandita: più grande vuol dire scatole più grandi.
        var big = look?.Definition;
        Expect(look is { Definition: { IsChest: true, Deposit: not null } } && big!.Piece == BigChest && look.GetNodeOrNull<Node3D>(BigChest.Value) is not null
            && Volume(BigChest) * Math.Pow(big.Scale, 3) > Volume(Crate),
            $"nel campo base c'è la grande cassa {Key}, più grande di una cassa: {big?.Id.Value}, pezzo {big?.Piece.Value}, scala {big?.Scale}");

        // La Fucina, prima: il suo costo non va nella cassa.
        var plot = Plots.Of(Places.Level!.Plan.Markers).Single(one => Plots.IdOf(one) == "18_38");
        await Stand(new Vector3(plot.X, 0f, plot.Z + 8.5f));
        Give(Coin, 60);
        Give(Ore, 8);
        Items.Build("18_38", Forge);
        await Physics(10);
        Expect(Count(Coin) == 0 && Count(Ore) == 0, $"la Fucina non si è costruita: {Count(Coin)} monete, {Count(Ore)} minerali");

        // Il bottino del giro: per la cintura restano le prime pozioni, e arma, gioiello e monete.
        var kept = _main.Simulation!.Content.Gatherings.All.Single(entry => entry.Deposit is not null).Deposit!.KeptOf(Sanzen.Core.Data.Definitions.ItemKind.Potion);
        Give(Sword, 1);
        Give(Ore, 12);
        Give(Herb, 3);
        Give(Potion, kept + 3);
        Give(Amulet, 1);
        Give(Coin, 30);
        Expect(Items.ChestOf(Key) is null, "la grande cassa c'è già prima che qualcuno arrivi");

        // Da dentro il campo non si deposita niente: si arriva da un altro luogo.
        await Travel(Town);
        // Chi decide guarda dove sono i giocatori ogni 15 passi della fisica (MatchItems.ArrivalTicks): se non vede mai il personaggio in città,
        // al ritorno per lui non è un arrivo. Si resta in città più di un giro, così la prova non dipende dal passo a cui cade il viaggio.
        await Physics(2 * MatchItems.ArrivalTicks);
        Expect(Count(Ore) == 12 && Count(Herb) == 3, $"in città si sono depositati i minerali o le erbe: {Count(Ore)}, {Count(Herb)}");
        await Travel(Camp);
        await Physics(20);

        var chest = Items.ChestOf(Key);
        Expect(Count(Ore) == 0 && Count(Herb) == 0 && Count(Potion) == kept && Count(Sword) == 1 && Count(Amulet) == 1 && Count(Coin) == 30,
            $"tornato al campo ha addosso {Describe(Mine)}");
        Expect(chest is not null && Describe(chest) == $"iron_ore×12, healing_herb×3, healing_potion×3", $"la grande cassa ha {(chest is null ? "niente" : Describe(chest))}");
        // SNZ-269: niente scritta grande; un avviso piccolo per oggetto, con la sua icona.
        var toasts = Play.GetTree().GetNodesInGroup(ToastStack.ToastGroup);
        var lines = toasts.Select(toast => toast.FindChildren("*", "Label", true, false).OfType<Label>().Select(label => label.Text).FirstOrDefault() ?? string.Empty).ToList();
        var icons = toasts.Count(toast => toast.FindChildren("*", "TextureRect", true, false).OfType<TextureRect>().Any(icon => icon.Texture is not null));
        Expect(!Play.LevelNotice.Label.Visible, $"la scritta grande del deposito c'è ancora: «{Play.LevelNotice.Label.Text}»");
        Expect(lines.Count == 3 && icons == 3 && lines.Order().SequenceEqual(new[] { "Erba medicinale ×3 → grande cassa", "Minerale di ferro ×12 → grande cassa", "Pozione di cura ×3 → grande cassa" }),
            $"gli avvisi piccoli sono {lines.Count} con {icons} icone: «{string.Join("», «", lines)}»");
        // Più oggetti che righe: la pila si ferma al massimo e l'ultima riga dice quanti altri sono.
        var most = _main.Simulation!.Content.Parameters.Toasts.MaxLines;
        Play.Toasts.Show([.. Enumerable.Range(1, most + 4).Select(number => new ToastLine(null, $"avviso {number}"))]);
        var stacked = Play.GetTree().GetNodesInGroup(ToastStack.ToastGroup).Select(toast => toast.FindChildren("*", "Label", true, false).OfType<Label>().Select(label => label.Text).FirstOrDefault()).ToList();
        Expect(stacked.Count <= most && stacked[^1] == "e altri 5 oggetti", $"con {most + 4} avvisi la pila ha {stacked.Count} righe e finisce con «{stacked.LastOrDefault()}»");
        var saved = new CampaignStore(SaveLocation.OpenStorage(), _main.Simulation!.Content).Load(campaign).Value;
        var savedOre = saved.Chests?.FirstOrDefault(one => one.Key == Key)?.Items.Where(placed => placed.Item.ItemId == Ore).Sum(placed => placed.Item.Quantity) ?? 0;
        Expect(savedOre == 12, $"la partita salvata ha nella grande cassa {savedOre} minerali");

        // Alla Fucina l'elmo (3 minerali) si fa coi minerali della cassa.
        var anvil = Places.Level!.Plan.Markers.First(one => one is { Kind: LevelMarkerKind.Structure, Id: "forge" });
        await Stand(new Vector3(anvil.X + 0.5f, 0f, anvil.Z + 0.5f));
        Places.Invite!.Chosen?.Use();
        await Frames(1);
        var crafting = _main.Crafting!;
        crafting.Select(new RecipeId("iron_helmet"));
        await Frames(1);
        var ingredients = string.Join(" · ", crafting.IngredientLabels.Select(label => label.Text));
        Expect(ingredients == "Minerale di ferro 12/3" && !crafting.CraftButton.Disabled, $"alla Fucina gli ingredienti dell'elmo si leggono «{ingredients}», lavora spento {crafting.CraftButton.Disabled}");
        crafting.CraftButton.EmitSignal(BaseButton.SignalName.Pressed);
        await Frames(2);
        var helmets = crafting.Work?.Stores?.Of(Forge)?.Slots.Sum(pile => pile?.ItemId == Helmet ? pile.Quantity : 0) ?? -1;
        var left = chest?.Slots.Sum(pile => pile?.ItemId == Ore ? pile.Quantity : 0) ?? -1;
        Expect(helmets == 1 && left == 9 && Count(Ore) == 0, $"fatto l'elmo: {helmets} nel deposito, {left} minerali nella cassa, {Count(Ore)} nello zaino («{crafting.MessageLabel.Text}»)");
        crafting.Close();
        await Frames(1);
    }

    private async Task<Guid> StartNewGame()
    {
        var content = _main.Simulation!.Content;
        var character = new NewCharacter(Guid.NewGuid(), new CampaignMember(_main.Session.MemberId, "Prova"), "Prova",
            content.Races.All[0].Id, content.Classes.All[0].Id, content.Jobs.All[0].Id, _main.Places.BaseCamp);
        var created = Sanzen.Core.Save.NewGame.Create(new CampaignStore(SaveLocation.OpenStorage(), content), content, Guid.NewGuid(), "Prova cassa", character, "test", DateTimeOffset.Now).Value;
        _main.EnterCampaign(created, character.CharacterId);
        await Physics(30);
        Expect(Places.Current?.Name == Camp, $"la partita nuova è in {Places.Current?.Name}");
        return created.CampaignId;
    }

    // Dall'uscita del luogo in cui si è all'altro, come chi usa l'invito; da soli decide questo PC.
    private async Task Travel(string to)
    {
        Places.Travel(Places.Current!.Exits.Single());
        for (var frame = 0; frame < 300 && Places.Current?.Name != to; frame++)
        {
            await Frames(1);
        }

        await Physics(5);
        Expect(Places.Current?.Name == to, $"il viaggio verso {to} arriva in {Places.Current?.Name}");
    }

    private void Give(ItemId item, int quantity)
    {
        var content = _main.Simulation!.Content;
        new ItemRules(content.Items, content.Parameters.Inventory, Guid.NewGuid).Add(Mine, item, quantity);
    }

    private int Count(ItemId item) => Mine.Slots.Sum(pile => pile?.ItemId == item ? pile.Quantity : 0);

    // Il volume delle scatole che fermano chi cammina, in m³.
    private double Volume(PieceId piece) =>
        _main.Simulation!.Content.Pieces.Get(piece).Boxes!.Sum(box => (box[3] - box[0]) * (box[4] - box[1]) * (box[5] - box[2]));

    private static string Describe(IItemContainer container) => string.Join(", ", container.Slots.OfType<ItemPile>().Select(pile => $"{pile.ItemId.Value}×{pile.Quantity}"));

    private async Task Stand(Vector3 at)
    {
        Play.Player.PutBack(Places.Level!.ToGlobal(at));
        await Physics(5);
        await Frames(1);
        Places.Invite!.Refresh();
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
            _failures.Add($"grande cassa: {failure}");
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
