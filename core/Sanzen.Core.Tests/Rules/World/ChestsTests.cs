using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Rules.World;
using Sanzen.Core.Sim;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.World;

/// <summary>
/// Le casse che si aprono (SNZ-241): una cassa nasce piena di ciò che dà il suo luogo e resta com'è; nel dungeon si riempie di nuovo a una
/// settimana nuova (il reset), al campo base mai. Si prende una pila o tutto, e si mette dentro una pila dello zaino; una pila che non è più
/// quella vista, uno zaino o una cassa pieni non cambiano niente.
/// </summary>
public class ChestsTests
{
    private const string Key = "primo_dungeon/piano_1/Breakable/4/1/7";

    private static readonly ContentDb Content = LevelSample.Content;
    private static readonly ItemId Coin = new("coin");
    private static readonly ItemId Potion = new("healing_potion");
    private static readonly ItemId Armor = new("leather_armor");

    private static GatheringDef Crate => Content.Gatherings.All.Single(entry => entry.Kind == GatheringKind.Chest);

    [Fact]
    public void TheGameData_HaveATrunkThatOpens_AndCratesBarrelsAndVasesThatBreak()
    {
        var breakables = Content.Gatherings.All.Where(entry => entry.Kind == GatheringKind.Breakable).ToList();

        Assert.Equal("chest", Crate.Id.Value);
        Assert.Equal(0, Crate.Health);
        Assert.True(Crate.IsChest);
        Assert.Contains(breakables, entry => entry.Id.Value == "crate" && entry.Health > 0 && !entry.IsChest);
        Assert.Contains(breakables, entry => entry.Id.Value == "barrel" && entry.Health > 0 && !entry.IsChest);
        Assert.Contains(breakables, entry => entry.Id.Value == "vase" && entry.Health > 0 && !entry.IsChest);
        Assert.DoesNotContain(breakables, entry => entry.IsChest);
    }

    [Fact]
    public void ACrate_FillsOnce_AndKeepsWhatIsLeft_InTheSameWeek()
    {
        var chests = NewChests();
        var fills = 0;

        var chest = chests.Open(Key, Crate, 1, () => { fills++; return [Pile(Coin, 5), Pile(Potion, 2)]; });
        var taken = chests.Take(chest, 0, Coin, 5, NewBag());
        var again = chests.Open(Key, Crate, 1, () => { fills++; return [Pile(Coin, 9)]; });

        Assert.True(taken.IsSuccess);
        Assert.Same(chest, again);
        Assert.Equal(1, fills);
        Assert.Equal(["healing_potion×2"], Describe(again.Items));
    }

    [Fact]
    public void InTheDungeon_ANewWeekFillsItAgain_AtTheBaseCampNever()
    {
        var chests = NewChests();
        chests.Open(Key, Crate, 1, () => [Pile(Coin, 5)]);
        chests.Open("campo_base/Breakable/19/1/72", Crate, null, () => []);

        var reset = chests.Open(Key, Crate, 2, () => [Pile(Potion, 1)]);
        var camp = chests.Open("campo_base/Breakable/19/1/72", Crate, null, () => [Pile(Coin, 1)]);

        Assert.Equal(["healing_potion×1"], Describe(reset.Items));
        Assert.Equal(2, reset.Week);
        Assert.Empty(Describe(camp.Items));
    }

    [Fact]
    public void TakingAPile_PutsItInTheBag_UnlessItChangedOrTheBagIsFull()
    {
        var chests = NewChests();
        var chest = chests.Open(Key, Crate, 1, () => [Pile(Coin, 5), Pile(Armor, 1)]);
        var bag = NewBag();
        var armorSlot = chest.Items.Slots.ToList().FindIndex(pile => pile?.ItemId == Armor);

        Assert.Equal(ChestErrorCodes.Changed, Assert.Single(chests.Take(chest, 0, Coin, 4, bag).Errors).Code);
        Assert.Equal(ChestErrorCodes.Changed, Assert.Single(chests.Take(chest, 0, Potion, 5, bag).Errors).Code);
        var taken = chests.Take(chest, armorSlot, Armor, 1, bag);

        Assert.True(taken.IsSuccess);
        Assert.Equal(["coin×5"], Describe(chest.Items));
        Assert.Equal(["leather_armor×1"], Describe(bag));

        var full = Full();
        Assert.Equal(InventoryErrorCodes.InventoryFull, Assert.Single(chests.Take(chest, 0, Coin, 5, full).Errors).Code);
        Assert.Equal(["coin×5"], Describe(chest.Items));
    }

    [Fact]
    public void TakingEverything_TakesWhatFits()
    {
        var chests = NewChests();
        var chest = chests.Open(Key, Crate, 1, () => [Pile(Coin, 5), Pile(Potion, 2)]);
        var bag = NewBag();

        var taken = chests.TakeAll(chest, bag);

        Assert.True(taken.IsSuccess);
        Assert.Equal(["coin×5", "healing_potion×2"], [.. taken.Value.Select(Text)]);
        Assert.Empty(Describe(chest.Items));
        Assert.Equal(InventoryErrorCodes.InventoryFull, Assert.Single(chests.TakeAll(chests.Open("x", Crate, 1, () => [Pile(Coin, 1)]), Full()).Errors).Code);
    }

    [Fact]
    public void PuttingAPile_MovesItIntoTheCrate_UnlessItChangedOrTheCrateIsFull()
    {
        var chests = NewChests();
        var chest = chests.Open(Key, Crate, null, () => []);
        var bag = NewBag();
        new ItemRules(Content.Items, Content.Parameters.Inventory, Guid.NewGuid).Add(bag, Potion, 3);

        Assert.Equal(ChestErrorCodes.Changed, Assert.Single(chests.Put(bag, 0, Potion, 2, chest).Errors).Code);
        var put = chests.Put(bag, 0, Potion, 3, chest);

        Assert.True(put.IsSuccess);
        Assert.Equal(3, put.Value.Quantity);
        Assert.Empty(Describe(bag));
        Assert.Equal(["healing_potion×3"], Describe(chest.Items));

        var size = Crate.Store!;
        var packed = chests.Open("piena", Crate, null, () => [.. Enumerable.Range(0, size.Width * size.Height).Select(_ => Pile(Potion, 10))]);
        var other = NewBag();
        new ItemRules(Content.Items, Content.Parameters.Inventory, Guid.NewGuid).Add(other, Coin, 7);

        Assert.Equal(ChestErrorCodes.Full, Assert.Single(chests.Put(other, 0, Coin, 7, packed).Errors).Code);
        Assert.Equal(["coin×7"], Describe(other));
    }

    [Fact]
    public void ACrateFromTheSave_LoadsOnlyIfEveryPileFits()
    {
        var chests = NewChests();

        Assert.True(chests.Load(Key, Crate.Id, 1, 3, 2, [new PlacedPile(0, 0, Pile(Coin, 3)), new PlacedPile(1, 0, Pile(Armor, 1))]));
        Assert.Equal(["coin×3", "leather_armor×1"], Describe(chests.Of(Key)!.Items));
        Assert.False(chests.Load(Key, Crate.Id, 1, 3, 2, [new PlacedPile(2, 0, Pile(Armor, 1))]));
        Assert.Equal(["coin×3", "leather_armor×1"], Describe(chests.Of(Key)!.Items));
    }

    [Fact]
    public void TheLoot_DrawsFromTheTableOfThePlace_AndNothingOutsideTheDungeon()
    {
        var biome = Content.Biomes.All.First();
        var floor = new Sanzen.Core.Rules.Dungeon.DungeonFloors(biome).PlaceOf(1);
        var table = ChestFill.TableOf(Content, biome, floor);

        var fewest = ChestLoot.Roll(Crate, table, _ => 0);
        var most = ChestLoot.Roll(Crate, table, below => below - 1);

        Assert.Equal(Content.FloorLoot.All.First(one => one.IsOn(1)).Room, table);
        Assert.Empty(ChestFill.TableOf(Content, biome, "campo_base"));
        Assert.Equal(Enumerable.Repeat((table[0].ItemId, table[0].Count), Crate.Draws![0]), fewest);
        Assert.Equal(Enumerable.Repeat((table[^1].ItemId, table[^1].Count), Crate.Draws![^1]), most);
        Assert.Empty(ChestLoot.Roll(Crate, [], _ => 0));
        Assert.True(ChestFill.IsDungeon(biome, floor));
        Assert.False(ChestFill.IsDungeon(biome, "campo_base"));
    }

    private static Chests NewChests() => new(new ItemRules(Content.Items, Content.Parameters.Inventory, Guid.NewGuid), id => Content.Items.Get(id).Size);

    private static CharacterInventory NewBag() => new ItemRules(Content.Items, Content.Parameters.Inventory, Guid.NewGuid).NewInventory();

    private static CharacterInventory Full()
    {
        var bag = NewBag();
        for (var slot = 0; slot < bag.Slots.Count; slot++)
        {
            bag.Set(slot, Pile(new ItemId("iron_ore"), 20));
        }

        return bag;
    }

    private static ItemPile Pile(ItemId item, int quantity) => new(Guid.NewGuid(), item, quantity);

    private static string Text(ItemPile pile) => $"{pile.ItemId.Value}×{pile.Quantity}";

    private static List<string> Describe(IItemContainer container) => [.. container.Slots.OfType<ItemPile>().Select(Text)];
}
