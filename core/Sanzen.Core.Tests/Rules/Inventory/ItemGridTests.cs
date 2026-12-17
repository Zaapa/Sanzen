using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Rules.Inventory;
using static Sanzen.Core.Tests.Rules.Inventory.InventoryTestContent;

namespace Sanzen.Core.Tests.Rules.Inventory;

// SNZ-198: l'inventario è una griglia; ogni oggetto occupa le celle della sua misura, a forma fissa, e la sua pila sta nella cella in
// alto a sinistra. Qui una griglia di 4 colonne e 3 righe: le celle sono 0-3 nella prima riga, 4-7 nella seconda, 8-11 nella terza.
public class ItemGridTests
{
    [Fact]
    public void AnObjectCoversTheCellsOfItsSize_AndNothingElseFitsThere()
    {
        var inventory = Grid(4, 3);

        Assert.Equal(1, NewRules().Add(inventory, Plate, 1).Value);

        Assert.NotNull(inventory.Slots[0]);
        Assert.Equal([0, 0, null, null, 0, 0, null, null, null, null, null, null], Enumerable.Range(0, 12).Select(inventory.CoveredBy));
        Assert.False(inventory.Fits(5, Ore));
        Assert.True(inventory.Fits(2, Ore));
    }

    [Fact]
    public void AnObjectGoesInTheFirstPositionWhereAllItsCellsAreFree()
    {
        var rules = NewRules();
        var inventory = Grid(4, 3);

        rules.Add(inventory, Ore, 1);
        rules.Add(inventory, Plate, 1);
        rules.Add(inventory, Spear, 1);
        rules.Add(inventory, Axe, 1);

        Assert.Equal(
            [(0, 0, "test_ore"), (1, 0, "test_plate"), (3, 0, "test_spear"), (0, 2, "test_axe")],
            inventory.Placed.Select(placed => (placed.X, placed.Y, placed.Pile.ItemId.Value)));
    }

    [Fact]
    public void AnObjectThatFitsNowhereIsNotTaken_AndTheCodeIsInventoryFull()
    {
        var rules = NewRules();
        var inventory = Grid(4, 3);
        rules.Add(inventory, Plate, 2);
        var ground = new LooseItems();
        rules.Add(ground, Plate, 1);

        var picked = rules.PickUp(ground, 0, 1, inventory);

        Assert.Equal(InventoryErrorCodes.InventoryFull, picked.Errors[0].Code);
        Assert.Single(ground.Piles);
        Assert.Equal(2, inventory.Placed.Count);
        Assert.Equal(1, rules.Add(inventory, Ore, 1).Value);
    }

    [Fact]
    public void EachObjectStacksUpToItsOwnMaximum_TheRestGoesToAnotherFreeCell()
    {
        var inventory = Grid(2, 1);

        var added = NewRules().Add(inventory, Ore, 14);

        Assert.Equal(14, added.Value);
        Assert.Equal([10, 4], inventory.Placed.Select(placed => placed.Pile.Quantity));
        Assert.Equal((10, 1), (NewRules().MaxStackOf(Ore), NewRules().MaxStackOf(Plate)));
    }

    [Fact]
    public void Arrange_MovesTheWholePileToFreeCells_WithItsIdentity_EvenOverlappingWhereItWas()
    {
        var rules = NewRules();
        var inventory = Grid(4, 3);
        inventory.Set(0, new ItemPile(Id(100), Plate, 1));

        var moved = rules.Arrange(inventory, 0, 1, 1);

        Assert.Equal(1, moved.Value);
        Assert.Null(inventory.Slots[0]);
        Assert.Equal(Id(100), inventory.Slots[1]!.ItemInstanceId);
        Assert.Equal([null, 1, 1, null, null, 1, 1, null], Enumerable.Range(0, 8).Select(inventory.CoveredBy));
    }

    [Theory]
    [InlineData(1, "sopra la lancia")]
    [InlineData(3, "fuori dalla griglia a destra")]
    [InlineData(10, "fuori dalla griglia in basso")]
    [InlineData(0, "dove già sta")]
    [InlineData(12, "oltre l'ultima cella")]
    public void Arrange_OntoOccupiedCellsOrOutOfTheGrid_IsRefused_AndNothingChanges(int to, string why)
    {
        var rules = NewRules();
        var inventory = Grid(4, 3);
        inventory.Set(0, new ItemPile(Id(100), Plate, 1));
        inventory.Set(6, new ItemPile(Id(200), Spear, 1));
        var before = inventory.Placed;

        var moved = rules.Arrange(inventory, 0, 1, to);

        Assert.False(moved.IsSuccess, why);
        Assert.Equal(InventoryErrorCodes.DoesNotFit, moved.Errors[0].Code);
        Assert.Equal(before, inventory.Placed);
    }

    [Fact]
    public void Arrange_OntoAPileOfTheSameObject_FillsItUpToTheMaximum_AndTheRestStaysWhereItWas()
    {
        var rules = NewRules();
        var inventory = Grid(4, 1);
        inventory.Set(0, new ItemPile(Id(100), Ore, 7));
        inventory.Set(3, new ItemPile(Id(200), Ore, 6));

        var moved = rules.Arrange(inventory, 0, 7, 3);
        var full = rules.Arrange(inventory, 0, 3, 3);

        Assert.Equal(4, moved.Value);
        Assert.Equal((3, 10), (inventory.Slots[0]!.Quantity, inventory.Slots[3]!.Quantity));
        Assert.Equal(InventoryErrorCodes.DoesNotFit, full.Errors[0].Code);
    }

    [Fact]
    public void Arrange_PartOfAPile_MakesANewPileInTheFreeCell()
    {
        var rules = NewRules();
        var inventory = Grid(4, 1);
        inventory.Set(0, new ItemPile(Id(100), Ore, 7));

        var moved = rules.Arrange(inventory, 0, 2, 2);

        Assert.Equal(2, moved.Value);
        Assert.Equal((Id(100), 5), (inventory.Slots[0]!.ItemInstanceId, inventory.Slots[0]!.Quantity));
        Assert.Equal((Id(1), 2), (inventory.Slots[2]!.ItemInstanceId, inventory.Slots[2]!.Quantity));
    }

    [Fact]
    public void Equip_PutsWhatWasWornInTheFreedCells_OrInTheFirstPlaceWhereItFits()
    {
        var rules = NewRules();
        var inventory = Grid(4, 3);
        inventory.Set(0, new ItemPile(Id(100), Spear, 1));
        inventory.Set(1, new ItemPile(Id(200), Ore, 3));
        var equipment = new CharacterEquipment(weapon: new ItemPile(Id(300), Axe, 1));

        var equipped = rules.Equip(inventory, 0, equipment, Warrior);

        Assert.True(equipped.IsSuccess, string.Join("; ", equipped.Errors));
        Assert.Equal(Id(100), equipment.Weapon!.ItemInstanceId);
        Assert.Equal([(1, 0, "test_ore"), (2, 0, "test_axe")], inventory.Placed.Select(placed => (placed.X, placed.Y, placed.Pile.ItemId.Value)));
    }

    [Fact]
    public void Equip_WhenWhatWasWornFitsNowhere_IsRefused_AndNothingChanges()
    {
        var rules = NewRules();
        var inventory = Grid(2, 2);
        inventory.Set(0, new ItemPile(Id(100), Spear, 1));
        inventory.Set(1, new ItemPile(Id(200), Ore, 3));
        inventory.Set(3, new ItemPile(Id(201), Ore, 3));
        var equipment = new CharacterEquipment(null, new ItemPile(Id(300), Plate, 1));
        var otherSword = new CharacterEquipment(weapon: new ItemPile(Id(301), Axe, 1));
        var before = inventory.Placed;

        var refused = rules.Equip(inventory, 0, otherSword, Warrior);
        var unequip = rules.Unequip(equipment, EquipmentSlot.Chest, inventory);

        Assert.Equal(InventoryErrorCodes.InventoryFull, refused.Errors[0].Code);
        Assert.Equal(Id(301), otherSword.Weapon!.ItemInstanceId);
        Assert.Equal(InventoryErrorCodes.InventoryFull, unequip.Errors[0].Code);
        Assert.Equal(Id(300), equipment[EquipmentSlot.Chest]!.ItemInstanceId);
        Assert.Equal(before, inventory.Placed);
    }

    [Fact]
    public void AnInventoryFromOutside_WithOverlappingPilesOrOutOfTheGrid_IsNotRead()
    {
        PlacedPile At(int x, int y, ItemId item) => new(x, y, new ItemPile(Guid.NewGuid(), item, 1));

        Assert.NotNull(CharacterInventory.Read(4, 3, SizeOf, [At(0, 0, Plate), At(2, 0, Plate), At(0, 2, Axe)]));
        Assert.Null(CharacterInventory.Read(4, 3, SizeOf, [At(0, 0, Plate), At(1, 1, Ore)]));
        Assert.Null(CharacterInventory.Read(4, 3, SizeOf, [At(3, 0, Axe)]));
        Assert.Null(CharacterInventory.Read(4, 3, SizeOf, [At(0, 2, Spear)]));
        Assert.Null(CharacterInventory.Read(4, 3, SizeOf, [At(4, 0, Ore)]));
        Assert.Throws<ArgumentException>(() => Grid(4, 3).Set(3, new ItemPile(Id(1), Axe, 1)));
    }

    [Fact]
    public void AMoveDecidedByTheHost_IsAppliedTheSameByTheClient_AndReplayedOnAnOlderReport()
    {
        var host = Grid(4, 3);
        host.Set(0, new ItemPile(Id(100), Plate, 1));
        var client = host.Copy();
        var report = host.Copy();
        var ledger = new InventoryLedger(NewRules());
        Assert.Equal(1, NewRules().Arrange(host, 0, 1, 2).Value);

        var change = ledger.Moved(0, 2, host.Slots[2]!);
        var applied = new InventoryInbox(NewRules()).Apply(change, client);
        var reading = ledger.Read(report, 0, []);

        Assert.True(applied.IsSuccess, string.Join("; ", applied.Errors));
        Assert.Equal(host.Placed, client.Placed);
        Assert.Equal(host.Placed, reading.Value.Inventory.Placed);
    }
}
