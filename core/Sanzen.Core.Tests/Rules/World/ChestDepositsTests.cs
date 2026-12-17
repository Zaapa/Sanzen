using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Levels;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Rules.World;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.World;

/// <summary>
/// La grande cassa del gruppo (SNZ-254): chi arriva nel suo luogo vi lascia da solo le cose comuni (materiali, pozioni oltre quelle della
/// cintura, ciò che i dati marcano), e tiene armi, armature, gioielli e ciò che i dati marcano come importante. Le pile uguali si uniscono;
/// ciò che non entra resta nello zaino, e l'esito lo dice. Si arriva cambiando luogo, non entrando in partita.
/// </summary>
public class ChestDepositsTests
{
    private const string Key = "campo_base/GroupChest/37/1/33";

    private static readonly ContentDb Content = LevelSample.Content;
    private static readonly ItemId Ore = new("iron_ore");
    private static readonly ItemId Herb = new("healing_herb");
    private static readonly ItemId Potion = new("healing_potion");
    private static readonly ItemId Coin = new("coin");
    private static readonly ItemId Sword = new("iron_sword");
    private static readonly ItemId Armor = new("leather_armor");
    private static readonly ItemId Amulet = new("copper_amulet");

    private static GatheringDef GroupChest => Content.Gatherings.All.Single(entry => entry.Kind == GatheringKind.GroupChest);

    private static ChestDepositDef Rule => GroupChest.Deposit!;

    [Fact]
    public void TheGameData_HaveAGroupChest_BiggerThanACrate_ThatTakesTheCommonThings()
    {
        var crate = Content.Gatherings.All.Single(entry => entry is { Kind: GatheringKind.Breakable, IsChest: true });
        var deposits = NewDeposits();

        Assert.True(GroupChest.IsChest);
        Assert.True(GroupChest.Store!.Width * GroupChest.Store.Height > crate.Store!.Width * crate.Store.Height);
        Assert.True(Volume(GroupChest) > Volume(crate));
        Assert.All(new[] { Ore, Herb, Potion }, item => Assert.True(deposits.Takes(Rule, item), item.Value));
        Assert.All(new[] { Sword, Armor, Amulet, Coin }, item => Assert.False(deposits.Takes(Rule, item), item.Value));
        Assert.True(Rule.KeptOf(ItemKind.Potion) > 0);
    }

    [Fact]
    public void TheBaseCamp_HasTheGroupChestMarker_ThatOpensLikeAChest()
    {
        var folder = Path.Combine(RepositoryPaths.Root, "gioco", "livelli");
        var library = LevelLibrary.Load(
            from path in Directory.EnumerateFiles(folder, "*" + LevelLibrary.Extension, SearchOption.AllDirectories)
            select (Path.GetRelativePath(folder, path).Replace('\\', '/'), File.ReadAllText(path)),
            Content);
        var camp = library.Value.PlanOf("campo_base");
        var marker = Assert.Single(camp.Markers, marker => marker.Kind == LevelMarkerKind.GroupChest);

        Assert.Empty(library.Errors);
        Assert.Equal(GatheringKind.GroupChest, GatheringMarkers.KindOf(marker.Kind));
        Assert.Equal(Key, GatheringMarkers.KeyOf(camp.Level.Name, marker));
        Assert.Equal(PlaceAct.OpenChest, PlaceUse.ActOf(LevelMarkerKind.GroupChest));
    }

    [Fact]
    public void Arriving_TheCommonThingsGo_AndWeaponsArmorJewelsAndCoinsStay()
    {
        var bag = NewBag();
        bag.Set(0, Pile(Sword, 1));
        bag.Set(1, Pile(Ore, 12));
        bag.Set(2, Pile(Herb, 3));
        bag.Set(3, Pile(Potion, 8));
        bag.Set(4, Pile(Coin, 30));
        bag.Set(5, Pile(Amulet, 1));
        bag.Set(6, Pile(Potion, 4));
        bag.Set(16, Pile(Armor, 1));
        var chest = NewChests().Open(Key, GroupChest, null, () => []);

        var done = NewDeposits().Put(bag, chest, Rule);

        var kept = Rule.KeptOf(ItemKind.Potion);
        Assert.Equal(["iron_sword×1", $"healing_potion×{kept}", "coin×30", "copper_amulet×1", "leather_armor×1"], Describe(bag));
        Assert.Equal([(Ore, 12), (Herb, 3), (Potion, 12 - kept)], done.Deposited.Select(count => (count.ItemId, count.Quantity)));
        Assert.Empty(done.Left);
        Assert.Equal([(1, 12), (2, 3), (3, 8 - kept), (6, 4)], done.Taken.Select(taken => (taken.Slot, taken.Pile.Quantity)));
        Assert.Equal(["iron_ore×12", "healing_herb×3", $"healing_potion×{12 - kept}"], Describe(chest.Items));
    }

    [Fact]
    public void ThePilesJoinThoseOfTheSameThing_InTheChest()
    {
        var bag = NewBag();
        bag.Set(0, Pile(Ore, 12));
        var chest = NewChests().Open(Key, GroupChest, null, () => [Pile(Ore, 15)]);

        var done = NewDeposits().Put(bag, chest, Rule);

        Assert.Empty(Describe(bag));
        Assert.Equal(["iron_ore×20", "iron_ore×7"], Describe(chest.Items));
        Assert.Equal([(Ore, 12)], done.Deposited.Select(count => (count.ItemId, count.Quantity)));
    }

    [Fact]
    public void AFullChest_LeavesInTheBagWhatDoesNotFit_AndSaysIt()
    {
        var size = GroupChest.Store!;
        var chest = NewChests().Open(Key, GroupChest, null, () => [.. Enumerable.Range(0, (size.Width * size.Height) - 1).Select(_ => Pile(Ore, 20)), Pile(Herb, 18)]);
        var bag = NewBag();
        bag.Set(0, Pile(Ore, 5));
        bag.Set(1, Pile(Herb, 4));

        var done = NewDeposits().Put(bag, chest, Rule);

        Assert.Equal(["iron_ore×5", "healing_herb×2"], Describe(bag));
        Assert.Equal([(Herb, 2)], done.Deposited.Select(count => (count.ItemId, count.Quantity)));
        Assert.Equal([(Ore, 5), (Herb, 2)], done.Left.Select(count => (count.ItemId, count.Quantity)));
        Assert.False(done.IsEmpty);
    }

    [Fact]
    public void NothingToDeposit_IsNothingToSay()
    {
        var bag = NewBag();
        bag.Set(0, Pile(Sword, 1));
        bag.Set(1, Pile(Potion, Rule.KeptOf(ItemKind.Potion)));

        var done = NewDeposits().Put(bag, NewChests().Open(Key, GroupChest, null, () => []), Rule);

        Assert.True(done.IsEmpty);
        Assert.Empty(done.Taken);
    }

    [Fact]
    public void OneArrives_ChangingPlace_NotEnteringTheGame_NorLeaving()
    {
        var arrivals = new ChestArrivals();

        Assert.False(arrivals.Arrives(2, Key));
        Assert.False(arrivals.Arrives(2, Key));
        Assert.False(arrivals.Arrives(2, null));
        Assert.True(arrivals.Arrives(2, Key));
        Assert.False(arrivals.Arrives(3, null));
        Assert.True(arrivals.Arrives(3, Key));
        Assert.True(arrivals.Arrives(3, "campo_campione/GroupChest/4/1/4"));
        arrivals.Forget(2);
        Assert.False(arrivals.Arrives(2, null));
    }

    private static ChestDeposits NewDeposits() => new(NewRules(), Content.Items);

    private static Chests NewChests() => new(NewRules(), id => Content.Items.Get(id).Size);

    private static ItemRules NewRules() => new(Content.Items, Content.Parameters.Inventory, Guid.NewGuid);

    private static CharacterInventory NewBag() => NewRules().NewInventory();

    private static ItemPile Pile(ItemId item, int quantity) => new(Guid.NewGuid(), item, quantity);

    private static List<string> Describe(IItemContainer container) => [.. container.Slots.OfType<ItemPile>().Select(pile => $"{pile.ItemId.Value}×{pile.Quantity}")];

    // Il volume delle scatole del pezzo, grande «scale» volte: dalla SNZ-258 la grande cassa ha il modello suo, non la cassa ingrandita.
    private static double Volume(GatheringDef entry) =>
        Content.Pieces.Get(entry.Piece).Boxes!.Sum(box => (box[3] - box[0]) * (box[4] - box[1]) * (box[5] - box[2])) * Math.Pow(entry.Scale, 3);
}
