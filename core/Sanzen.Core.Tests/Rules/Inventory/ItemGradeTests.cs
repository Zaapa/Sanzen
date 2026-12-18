using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Rules.Inventory;
using static Sanzen.Core.Tests.Rules.Inventory.InventoryTestContent;

namespace Sanzen.Core.Tests.Rules.Inventory;

// SNZ-272 (MINIGIOCO_FABBRO §4.1): ogni pila ha un grado, che tiene dovunque vada; gradi diversi non si impilano, e il grado indossato dà il
// suo bonus: alle armi +0/+1/+2/+4 di danno, alle armature +0/+1/+2/+3 di riduzione (i numeri dei parametri di prova, come quelli del gioco).
public class ItemGradeTests
{
    private static string Describe(ItemPile? pile) => pile is null ? "-" : $"{pile.ItemId.Value}×{pile.Quantity} {ItemGrades.Name(pile.Grade)}";

    private static string[] Describe(IItemContainer container) => [.. container.Slots.Select(Describe)];

    [Fact]
    public void ANewPileIsCommonUnlessItSaysOtherwise()
    {
        var rules = NewRules();
        var inventory = NewInventory();

        rules.Add(inventory, Ore, 2);
        rules.Add(inventory, Sword, 1, ItemGrade.Fine);

        Assert.Equal(["test_ore×2 common", "test_sword×1 fine", "-", "-"], Describe(inventory));
    }

    [Fact]
    public void PilesOfDifferentGradesDoNotStackTogether()
    {
        var rules = NewRules();
        var inventory = NewInventory();

        rules.Add(inventory, Ore, 3);
        rules.Add(inventory, Ore, 3, ItemGrade.Good);
        rules.Add(inventory, Ore, 2, ItemGrade.Good);

        Assert.Equal(["test_ore×3 common", "test_ore×5 good", "-", "-"], Describe(inventory));
    }

    [Fact]
    public void ArrangingOntoAPileOfAnotherGradeDoesNotJoinThem()
    {
        var rules = NewRules();
        var inventory = WithCells([new ItemPile(Id(1), Ore, 3), new ItemPile(Id(2), Ore, 2, ItemGrade.Masterwork)]);

        var refused = rules.Arrange(inventory, 1, 2, 0);

        Assert.Equal(InventoryErrorCodes.DoesNotFit, Assert.Single(refused.Errors).Code);
        Assert.Equal(["test_ore×3 common", "test_ore×2 masterwork", "-", "-"], Describe(inventory));
        Assert.False(GridAim.Of(inventory, 1, 1, 0).Joins);
    }

    [Fact]
    public void ArrangingOntoAPileOfTheSameGradeJoinsThem()
    {
        var rules = NewRules();
        var inventory = WithCells([new ItemPile(Id(1), Ore, 3, ItemGrade.Fine), new ItemPile(Id(2), Ore, 2, ItemGrade.Fine)]);

        Assert.True(GridAim.Of(inventory, 1, 1, 0).Joins);
        Assert.Equal(2, rules.Arrange(inventory, 1, 2, 0).Value);
        Assert.Equal(["test_ore×5 fine", "-", "-", "-"], Describe(inventory));
    }

    [Fact]
    public void ASplitPileKeepsItsGrade()
    {
        var rules = NewRules();
        var inventory = WithCells([new ItemPile(Id(9), Ore, 6, ItemGrade.Good)]);

        var taken = rules.Remove(inventory, 0, 2);
        rules.Arrange(inventory, 0, 1, 2);

        Assert.Equal("test_ore×2 good", Describe(taken.Value));
        Assert.Equal(["test_ore×3 good", "-", "test_ore×1 good", "-"], Describe(inventory));
    }

    [Fact]
    public void APileMovedToAnotherContainerKeepsItsGradeAndStacksOnlyWithItsOwn()
    {
        var rules = NewRules();
        var inventory = WithCells([new ItemPile(Id(1), Ore, 4, ItemGrade.Fine), new ItemPile(Id(2), Sword, 1, ItemGrade.Masterwork)]);
        var chest = new TestChest(3);
        chest.Set(0, new ItemPile(Id(3), Ore, 1));
        chest.Set(1, new ItemPile(Id(4), Ore, 1, ItemGrade.Fine));

        rules.Move(inventory, 0, 4, chest);
        rules.Move(inventory, 1, 1, chest);

        Assert.Equal(["test_ore×1 common", "test_ore×5 fine", "test_sword×1 masterwork"], Describe(chest));
    }

    [Fact]
    public void AChangeDecidedByTheHostPlacesThePileWithItsGrade()
    {
        var rules = NewRules();
        var inventory = WithCells([new ItemPile(Id(1), Ore, 2)]);

        rules.Apply(new InventoryChange(1, null, new ItemPile(Id(7), Ore, 2, ItemGrade.Good)), inventory);

        Assert.Equal(["test_ore×2 common", "test_ore×2 good", "-", "-"], Describe(inventory));
        Assert.Equal(Id(7), inventory.Slots[1]!.ItemInstanceId);
    }

    [Theory]
    [InlineData(ItemGrade.Common, 16)]
    [InlineData(ItemGrade.Good, 17)]
    [InlineData(ItemGrade.Fine, 18)]
    [InlineData(ItemGrade.Masterwork, 20)]
    public void AWornWeaponAddsTheDamageOfItsGrade(ItemGrade grade, int dealt)
    {
        var rules = NewRules();
        var inventory = WithCells([new ItemPile(Id(1), Sword, 1, grade)]);
        var equipment = new CharacterEquipment();

        rules.Equip(inventory, 0, equipment, Warrior);

        Assert.Equal(dealt, rules.BonusOf(equipment).DamageDealt(10));
        Assert.Equal(0, rules.BonusOf(equipment).DamageReduction);
    }

    [Theory]
    [InlineData(ItemGrade.Common, 2)]
    [InlineData(ItemGrade.Good, 3)]
    [InlineData(ItemGrade.Fine, 4)]
    [InlineData(ItemGrade.Masterwork, 5)]
    public void AWornArmorAddsTheReductionOfItsGrade(ItemGrade grade, int reduction)
    {
        var rules = NewRules();
        var inventory = WithCells([new ItemPile(Id(1), Armor, 1, grade)]);
        var equipment = new CharacterEquipment();

        rules.Equip(inventory, 0, equipment, Warrior);

        Assert.Equal(reduction, rules.BonusOf(equipment).DamageReduction);
        Assert.Equal(10, rules.BonusOf(equipment).DamageDealt(10));
    }

    [Fact]
    public void WearingAndTakingOffKeepTheGrade()
    {
        var rules = NewRules();
        var inventory = WithCells([new ItemPile(Id(1), Sword, 1, ItemGrade.Masterwork), new ItemPile(Id(2), Sword, 1, ItemGrade.Good)]);
        var equipment = new CharacterEquipment();

        rules.Equip(inventory, 0, equipment, Warrior);
        rules.Equip(inventory, 1, equipment, Warrior);
        Assert.Equal(ItemGrade.Good, equipment.Weapon!.Grade);
        Assert.Equal("test_sword×1 masterwork", Describe(inventory.Slots[1]));

        rules.Unequip(equipment, EquipmentSlot.Weapon, inventory);

        Assert.Equal(["test_sword×1 good", "test_sword×1 masterwork", "-", "-"], Describe(inventory));
    }

    [Fact]
    public void TheComparisonCountsTheGradesOfTheItemAndOfWhatIsWorn()
    {
        var equipment = new CharacterEquipment(new ItemPile(Id(1), Bow, 1, ItemGrade.Fine), new ItemPile(Id(2), Plate, 1, ItemGrade.Masterwork));

        Assert.Equal([new StatComparison(ComparedStat.Damage, 6, 7)], ItemComparison.Against(Content.Items.Get(Sword), equipment, Content.Items, Parameters.Grades));
        Assert.Equal([new StatComparison(ComparedStat.Damage, 10, 7)],
            ItemComparison.Against(Content.Items.Get(Sword), equipment, Content.Items, Parameters.Grades, ItemGrade.Masterwork));
        Assert.Equal([new StatComparison(ComparedStat.Defense, 3, 7)],
            ItemComparison.Against(Content.Items.Get(Armor), equipment, Content.Items, Parameters.Grades, ItemGrade.Good));
    }

    [Fact]
    public void TheGradesAreNamedAsInTheSaveAndOnTheWire()
    {
        Assert.Equal(["common", "good", "fine", "masterwork"], ItemGrades.All.Select(ItemGrades.Name));
        Assert.Equal(ItemGrade.Masterwork, ItemGrades.Parse("masterwork"));
        Assert.Null(ItemGrades.Parse("Fine"));
        Assert.Null(ItemGrades.Parse("2"));
    }
}
