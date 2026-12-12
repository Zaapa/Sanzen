using System.Numerics;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Rules.Inventory;
using static Sanzen.Core.Tests.Rules.Inventory.InventoryTestContent;

namespace Sanzen.Core.Tests.Rules.Inventory;

// T-015, D-25, RF-13, ARCHITETTURA §11.3: i posti e le pile secondo i parametri, «Inventario pieno», dare e
// lasciare a terra, tutto su IItemContainer.
public class ItemRulesTests
{
    [Fact]
    public void TheInventoryHasTheSlotsOfTheParameter()
    {
        Assert.Equal(Parameters.Slots, NewInventory().Slots.Count);
        Assert.All(NewInventory().Slots, Assert.Null);
    }

    [Fact]
    public void AnInventorySavedWithMoreSlotsKeepsThemAll()
    {
        var saved = new ItemPile?[] { null, null, null, null, null, new(Id(9), Ore, 3) };

        var inventory = new CharacterInventory(Parameters.Slots, saved);

        Assert.Equal(["-", "-", "-", "-", "-", "test_ore×3"], Describe(inventory));
    }

    [Fact]
    public void EqualStackableItemsShareASlotUpToTheMaximumOfTheParameter()
    {
        var inventory = NewInventory();

        var added = NewRules().Add(inventory, Ore, 25);

        Assert.Equal(25, added.Value);
        Assert.Equal(["test_ore×10", "test_ore×10", "test_ore×5", "-"], Describe(inventory));
    }

    [Fact]
    public void StackableItemsTopUpTheirPilesBeforeTakingAnEmptySlot()
    {
        var inventory = NewInventory();
        var rules = NewRules();
        rules.Add(inventory, Ore, 4);
        rules.Add(inventory, Potion, 2);

        rules.Add(inventory, Ore, 8);

        Assert.Equal(["test_ore×10", "test_potion×2", "test_ore×2", "-"], Describe(inventory));
    }

    [Fact]
    public void ItemsThatDoNotStackTakeOneSlotEach()
    {
        var inventory = NewInventory();

        NewRules().Add(inventory, Sword, 2);

        Assert.Equal(["test_sword×1", "test_sword×1", "-", "-"], Describe(inventory));
        Assert.Equal((Parameters.MaxStack, 1), (NewRules().MaxStackOf(Ore), NewRules().MaxStackOf(Sword)));
    }

    [Fact]
    public void WithAFullInventoryAnItemIsNotPickedUpAndTheCodeIsInventoryFull()
    {
        var rules = NewRules();
        var inventory = NewInventory();
        rules.Add(inventory, Sword, Parameters.Slots);
        var ground = new LooseItems();
        rules.Add(ground, Ore, 3);

        var picked = rules.PickUp(ground, 0, 3, inventory);

        Assert.False(picked.IsSuccess);
        Assert.Equal(InventoryErrorCodes.InventoryFull, Assert.Single(picked.Errors).Code);
        Assert.Equal(["test_ore×3"], ground.Piles.Select(Describe));
        Assert.All(inventory.Slots, pile => Assert.Equal(Sword, pile!.ItemId));
    }

    [Fact]
    public void AStackableItemStillEntersAFullInventoryIfItsPileHasRoom()
    {
        var rules = NewRules();
        var inventory = NewInventory();
        rules.Add(inventory, Ore, 5);
        rules.Add(inventory, Sword, 3);

        Assert.Equal(5, rules.Add(inventory, Ore, 5).Value);
        Assert.Equal(InventoryErrorCodes.InventoryFull, rules.Add(inventory, Ore, 1).Errors[0].Code);
    }

    [Fact]
    public void WhatDoesNotFitStaysWhereItWas()
    {
        var rules = NewRules();
        var inventory = NewInventory();
        rules.Add(inventory, Sword, 3);
        var ground = new LooseItems();
        rules.Add(ground, Ore, 15);

        // 15 a terra stanno in due pile (10 e 5): dalla prima ne entrano 10, nel solo posto libero.
        var picked = rules.PickUp(ground, 0, 10, inventory);
        var second = rules.PickUp(ground, 1, 5, inventory);

        Assert.Equal(10, picked.Value);
        Assert.Equal(InventoryErrorCodes.InventoryFull, second.Errors[0].Code);
        Assert.Equal(["test_ore×5"], ground.Piles.Select(Describe));
    }

    [Fact]
    public void APartOfAPileThatFitsIsMovedAndTheRestStays()
    {
        var rules = NewRules();
        var inventory = NewInventory();
        rules.Add(inventory, Sword, 3);
        rules.Add(inventory, Ore, 8);
        var chest = new TestChest(4);
        rules.Add(chest, Ore, 9);

        var moved = rules.Move(chest, 0, 9, inventory);

        Assert.Equal(2, moved.Value);
        Assert.Equal(["test_ore×7", "-", "-", "-"], Describe(chest));
        Assert.Equal("test_ore×10", Describe(inventory.Slots[3]));
    }

    // Il criterio di T-015: due contenitori diversi, la stessa regola dei posti e delle pile.
    public static TheoryData<string> Destinations() => ["inventario", "baule di prova"];

    [Theory]
    [MemberData(nameof(Destinations))]
    public void TheSameRuleOfSlotsAndPilesHoldsForEveryContainer(string destination)
    {
        var rules = NewRules();
        var source = new LooseItems();
        rules.Add(source, Ore, 25);
        rules.Add(source, Sword, 2);
        IItemContainer target = destination == "inventario" ? NewInventory() : new TestChest(Parameters.Slots);

        var results = Enumerable.Range(0, source.Slots.Count - 1)
            .Select(slot => source.Slots[slot] is { } pile ? rules.Move(source, slot, pile.Quantity, target) : null)
            .ToList();

        Assert.Equal(["test_ore×10", "test_ore×10", "test_ore×5", "test_sword×1"], Describe(target));
        Assert.Equal(["test_sword×1"], source.Piles.Select(Describe));
        Assert.Equal(InventoryErrorCodes.InventoryFull, results[^1]!.Errors[0].Code);
    }

    [Fact]
    public void ItemsGoBackAndForthBetweenTheInventoryAndAnotherContainer()
    {
        var rules = NewRules();
        var inventory = NewInventory();
        var chest = new TestChest(2);
        rules.Add(inventory, Ore, 12);
        rules.Add(inventory, Sword, 1);

        Assert.Equal(10, rules.Move(inventory, 0, 10, chest).Value);
        Assert.Equal(1, rules.Move(inventory, 2, 1, chest).Value);
        Assert.Equal(InventoryErrorCodes.InventoryFull, rules.Move(inventory, 1, 2, chest).Errors[0].Code);
        Assert.Equal(["test_ore×10", "test_sword×1"], Describe(chest));
        Assert.Equal(["-", "test_ore×2", "-", "-"], Describe(inventory));

        Assert.Equal(10, rules.Move(chest, 0, 10, inventory).Value);
        Assert.Equal(["-", "test_sword×1"], Describe(chest));
        // Prima si riempie la pila da 2 (fino a 10), poi i 2 che restano vanno nel primo posto vuoto.
        Assert.Equal(["test_ore×2", "test_ore×10", "-", "-"], Describe(inventory));
    }

    [Fact]
    public void AWholePileKeepsItsIdentityAndASplitOneGetsANewIdentity()
    {
        var rules = NewRules();
        var inventory = new CharacterInventory(Parameters.Slots, [new ItemPile(Id(100), Ore, 6)]);
        var ground = new LooseItems();

        rules.Drop(inventory, 0, 2, ground);
        var split = Assert.Single(ground.Piles);
        Assert.Equal((Id(100), 4), (inventory.Slots[0]!.ItemInstanceId, inventory.Slots[0]!.Quantity));
        Assert.NotEqual(Id(100), split.ItemInstanceId);

        rules.Drop(inventory, 0, 4, new LooseItems());
        Assert.Null(inventory.Slots[0]);

        var whole = new CharacterInventory(Parameters.Slots, [new ItemPile(Id(200), Ore, 4)]);
        var other = new LooseItems();
        rules.Drop(whole, 0, 4, other);
        Assert.Equal(Id(200), Assert.Single(other.Piles).ItemInstanceId);
    }

    [Fact]
    public void RemoveTakesAPartOrTheWholePile()
    {
        var rules = NewRules();
        var inventory = new CharacterInventory(Parameters.Slots, [new ItemPile(Id(100), Potion, 5)]);

        var part = rules.Remove(inventory, 0, 2);
        var rest = rules.Remove(inventory, 0, 3);

        Assert.Equal((Potion, 2), (part.Value.ItemId, part.Value.Quantity));
        Assert.Equal((Id(100), 3), (rest.Value.ItemInstanceId, rest.Value.Quantity));
        Assert.All(inventory.Slots, Assert.Null);
    }

    [Theory]
    [InlineData(0, 0, InventoryErrorCodes.InvalidQuantity)]
    [InlineData(0, 6, InventoryErrorCodes.InvalidQuantity)]
    [InlineData(1, 1, InventoryErrorCodes.SlotEmpty)]
    public void AnEmptySlotOrAWrongQuantityIsRefusedAndNothingChanges(int slot, int quantity, string code)
    {
        var rules = NewRules();
        var inventory = new CharacterInventory(Parameters.Slots, [new ItemPile(Id(100), Potion, 5)]);
        var ground = new LooseItems();

        Assert.Equal(code, rules.Remove(inventory, slot, quantity).Errors[0].Code);
        Assert.Equal(code, rules.Drop(inventory, slot, quantity, ground).Errors[0].Code);
        Assert.Empty(ground.Piles);
        Assert.Equal(["test_potion×5", "-", "-", "-"], Describe(inventory));
    }

    [Fact]
    public void TheGroundTakesEverythingInPilesOfTheParameter()
    {
        var rules = NewRules();
        var inventory = NewInventory();
        rules.Add(inventory, Ore, 10);
        rules.Add(inventory, Ore, 10);
        rules.Add(inventory, Sword, 2);
        var ground = new LooseItems();

        foreach (var slot in Enumerable.Range(0, inventory.Slots.Count))
        {
            Assert.True(rules.Drop(inventory, slot, inventory.Slots[slot]!.Quantity, ground).IsSuccess);
        }

        Assert.Equal(["test_ore×10", "test_ore×10", "test_sword×1", "test_sword×1"], ground.Piles.Select(Describe));
        Assert.All(inventory.Slots, Assert.Null);
    }

    [Fact]
    public void AnItemIsGivenToACompanionWithinTheDistanceOfTheParameter()
    {
        var rules = NewRules();
        var mine = NewInventory();
        var theirs = new TestChest(2);
        rules.Add(mine, Potion, 3);
        var here = new Vector3(1f, 0f, 1f);
        var near = here + new Vector3(2.5f, 0f, 0f);
        var far = here + new Vector3(2.5f, 0f, 0.1f);

        Assert.True(rules.CanGive(here, near));
        Assert.False(rules.CanGive(here, far));

        // SNZ-110: sopra la testa o sotto i piedi c'è un altro piano, anche entro la distanza.
        var above = here + new Vector3(0, SameFloor.MaxHeight + 0.1f, 0);
        var onTheStairs = here + new Vector3(0.8f, 1.2f, 0);
        Assert.False(rules.CanGive(here, above));
        Assert.False(rules.CanPickUp(here, above));
        Assert.False(rules.CanPickUp(above, here));
        Assert.True(rules.CanGive(here, onTheStairs));
        Assert.True(rules.CanPickUp(here, onTheStairs));

        var refused = rules.Give(mine, 0, 3, theirs, here, far);
        Assert.Equal(InventoryErrorCodes.TooFar, refused.Errors[0].Code);
        Assert.Equal(["-", "-"], Describe(theirs));

        Assert.Equal(2, rules.Give(mine, 0, 2, theirs, here, near).Value);
        Assert.Equal(["test_potion×2", "-"], Describe(theirs));
        Assert.Equal("test_potion×1", Describe(mine.Slots[0]));
    }

    [Fact]
    public void GivingToAFullCompanionIsInventoryFull()
    {
        var rules = NewRules();
        var mine = NewInventory();
        var theirs = new TestChest(1);
        rules.Add(mine, Potion, 1);
        rules.Add(theirs, Sword, 1);

        var given = rules.Give(mine, 0, 1, theirs, Vector3.Zero, Vector3.UnitX);

        Assert.Equal(InventoryErrorCodes.InventoryFull, given.Errors[0].Code);
        Assert.Equal("test_potion×1", Describe(mine.Slots[0]));
    }

    internal static List<string> Describe(IItemContainer container) => [.. container.Slots.Select(Describe)];

    internal static string Describe(ItemPile? pile) => pile is null ? "-" : $"{pile.ItemId.Value}×{pile.Quantity}";
}
