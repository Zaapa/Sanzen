using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Rules.Inventory;
using static Sanzen.Core.Tests.Rules.Inventory.InventoryTestContent;
using static Sanzen.Core.Tests.Rules.Inventory.ItemRulesTests;

namespace Sanzen.Core.Tests.Rules.Inventory;

// SNZ-209: gli otto posti dell'equipaggiamento. Ogni oggetto che si indossa dice nei dati il suo posto, e va solo lì: chiesto in un
// altro posto (trascinato sullo slot sbagliato) è respinto e niente cambia; la mano secondaria accoglie lo scudo solo per la classe
// che lo porta; le statistiche sommano tutti i pezzi indossati.
public class EquipmentSlotsTests
{
    public static TheoryData<string, EquipmentSlot> OnePiecePerSlot() => new()
    {
        { "test_helmet", EquipmentSlot.Head },
        { "test_amulet", EquipmentSlot.Neck },
        { "test_armor", EquipmentSlot.Chest },
        { "test_greaves", EquipmentSlot.Legs },
        { "test_gloves", EquipmentSlot.Hands },
        { "test_boots", EquipmentSlot.Feet },
        { "test_sword", EquipmentSlot.Weapon },
        { "test_shield", EquipmentSlot.Offhand },
    };

    [Theory]
    [MemberData(nameof(OnePiecePerSlot))]
    public void EachPieceGoesIntoTheSlotItsDataNames(string item, EquipmentSlot slot)
    {
        var rules = NewRules();
        var inventory = NewInventory();
        rules.Add(inventory, new(item), 1);
        var equipment = new CharacterEquipment();

        var worn = rules.Equip(inventory, 0, equipment, Warrior);

        Assert.True(worn.IsSuccess, string.Join("; ", worn.Errors));
        Assert.Equal(slot, worn.Value);
        Assert.Equal(item, equipment[slot]!.ItemId.Value);
        Assert.Single(equipment.Worn);
        Assert.Null(inventory.Slots[0]);
    }

    [Theory]
    [MemberData(nameof(OnePiecePerSlot))]
    public void APieceAskedIntoItsOwnSlotIsWorn(string item, EquipmentSlot slot)
    {
        var rules = NewRules();
        var inventory = NewInventory();
        rules.Add(inventory, new(item), 1);
        var equipment = new CharacterEquipment();

        Assert.Equal(slot, rules.Equip(inventory, 0, equipment, Warrior, into: slot).Value);
    }

    [Fact]
    public void APieceAskedIntoAnotherSlotIsWrongSlotAndNothingChanges()
    {
        var rules = NewRules();
        var inventory = NewInventory();
        rules.Add(inventory, Helmet, 1);
        var equipment = new CharacterEquipment();

        foreach (var other in Enum.GetValues<EquipmentSlot>().Where(slot => slot != EquipmentSlot.Head))
        {
            var refused = rules.Equip(inventory, 0, equipment, Warrior, into: other);

            Assert.Equal(InventoryErrorCodes.WrongSlot, Assert.Single(refused.Errors).Code);
            Assert.Empty(equipment.Worn);
            Assert.Equal("test_helmet×1", Describe(inventory.Slots[0]));
        }
    }

    [Fact]
    public void TheOffhandTakesTheShieldOnlyForTheClassThatCarriesIt()
    {
        var rules = NewRules();
        var forWarrior = NewInventory();
        var forArcher = NewInventory();
        rules.Add(forWarrior, Shield, 1);
        rules.Add(forArcher, Shield, 1);
        var warrior = new CharacterEquipment();
        var archer = new CharacterEquipment();

        Assert.Equal(EquipmentSlot.Offhand, rules.Equip(forWarrior, 0, warrior, Warrior, into: EquipmentSlot.Offhand).Value);
        Assert.Equal(InventoryErrorCodes.WrongClass, rules.Equip(forArcher, 0, archer, Archer, into: EquipmentSlot.Offhand).Errors[0].Code);
        Assert.Null(archer[EquipmentSlot.Offhand]);
    }

    [Fact]
    public void TheStatsAddUpEveryPieceWorn()
    {
        var rules = NewRules();
        var equipment = new CharacterEquipment([
            (EquipmentSlot.Head, new ItemPile(Id(1), Helmet, 1)),
            (EquipmentSlot.Neck, new ItemPile(Id(2), Amulet, 1)),
            (EquipmentSlot.Chest, new ItemPile(Id(3), Armor, 1)),
            (EquipmentSlot.Legs, new ItemPile(Id(4), Greaves, 1)),
            (EquipmentSlot.Hands, new ItemPile(Id(5), Gloves, 1)),
            (EquipmentSlot.Feet, new ItemPile(Id(6), Boots, 1)),
            (EquipmentSlot.Weapon, new ItemPile(Id(7), Sword, 1)),
            (EquipmentSlot.Offhand, new ItemPile(Id(8), Shield, 1)),
        ]);

        // Riduzione: 1 + 1 + 2 + 1 + 1 + 1 + 3 = 10; danno: la spada, 6.
        Assert.Equal(new EquipmentBonus(6, 10), rules.BonusOf(equipment));
    }

    [Fact]
    public void WearingIntoAFullSlotPutsTheOldPieceBackInTheGrid()
    {
        var rules = NewRules();
        var inventory = WithCells([new ItemPile(Id(100), Helmet, 1)]);
        var equipment = new CharacterEquipment([(EquipmentSlot.Head, new ItemPile(Id(200), Helmet, 1))]);

        Assert.True(rules.Equip(inventory, 0, equipment, Archer, into: EquipmentSlot.Head).IsSuccess);

        Assert.Equal(Id(100), equipment[EquipmentSlot.Head]!.ItemInstanceId);
        Assert.Equal(Id(200), inventory.Slots[0]!.ItemInstanceId);
    }

    [Fact]
    public void EveryPieceIsTakenOffAtDeath()
    {
        var equipment = new CharacterEquipment([
            (EquipmentSlot.Head, new ItemPile(Id(1), Helmet, 1)),
            (EquipmentSlot.Feet, new ItemPile(Id(6), Boots, 1)),
            (EquipmentSlot.Offhand, new ItemPile(Id(8), Shield, 1)),
        ]);

        var taken = Sanzen.Core.Rules.Death.Belongings.Strip(NewInventory(), equipment);

        Assert.Equal([Id(1), Id(6), Id(8)], taken.Select(pile => pile.ItemInstanceId).Order());
        Assert.Empty(equipment.Worn);
    }
}
