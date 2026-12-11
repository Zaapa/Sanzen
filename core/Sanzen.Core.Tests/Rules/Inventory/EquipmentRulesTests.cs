using Sanzen.Core.Rules.Inventory;
using static Sanzen.Core.Tests.Rules.Inventory.InventoryTestContent;
using static Sanzen.Core.Tests.Rules.Inventory.ItemRulesTests;

namespace Sanzen.Core.Tests.Rules.Inventory;

// T-015: un'arma e un'armatura; l'arma cambia il danno, l'armatura riduce il danno subito, coi valori della
// definizione; un'arma per altri tags di classe non si indossa («Non adatta alla tua classe»).
public class EquipmentRulesTests
{
    [Fact]
    public void AWeaponForTheTagsOfTheClassIsWornAndChangesTheDamage()
    {
        var rules = NewRules();
        var inventory = NewInventory();
        rules.Add(inventory, Sword, 1);
        var equipment = new CharacterEquipment();
        Assert.Equal(10, rules.BonusOf(equipment).DamageDealt(10));

        var worn = rules.Equip(inventory, 0, equipment, Warrior);

        Assert.Equal(EquipmentSlot.Weapon, worn.Value);
        Assert.Equal(Sword, equipment.Weapon!.ItemId);
        Assert.Null(inventory.Slots[0]);
        Assert.Equal(16, rules.BonusOf(equipment).DamageDealt(10));
    }

    [Fact]
    public void AWeaponOfAnotherClassIsNotWornAndTheCodeIsWrongClass()
    {
        var rules = NewRules();
        var inventory = NewInventory();
        rules.Add(inventory, Bow, 1);
        var equipment = new CharacterEquipment();

        var refused = rules.Equip(inventory, 0, equipment, Warrior);

        Assert.Equal(InventoryErrorCodes.WrongClass, Assert.Single(refused.Errors).Code);
        Assert.Null(equipment.Weapon);
        Assert.Equal("test_bow×1", Describe(inventory.Slots[0]));
    }

    [Fact]
    public void TheSameCodeLetsTheOtherClassWearItsWeapon()
    {
        var rules = NewRules();
        var inventory = NewInventory();
        rules.Add(inventory, Bow, 1);
        rules.Add(inventory, Sword, 1);
        var equipment = new CharacterEquipment();

        Assert.True(rules.Equip(inventory, 0, equipment, Archer).IsSuccess);
        Assert.Equal(InventoryErrorCodes.WrongClass, rules.Equip(inventory, 1, equipment, Archer).Errors[0].Code);
        Assert.Equal(15, rules.BonusOf(equipment).DamageDealt(10));
    }

    [Fact]
    public void ArmorWithoutClassTagsIsWornByEveryClassAndReducesTheDamageTaken()
    {
        var rules = NewRules();
        foreach (var characterClass in new[] { Warrior, Archer })
        {
            var inventory = NewInventory();
            rules.Add(inventory, Armor, 1);
            var equipment = new CharacterEquipment();

            Assert.Equal(EquipmentSlot.Armor, rules.Equip(inventory, 0, equipment, characterClass).Value);

            var bonus = rules.BonusOf(equipment);
            Assert.Equal((3, 0, 0), (bonus.DamageTaken(5), bonus.DamageTaken(2), bonus.DamageTaken(1)));
            Assert.Equal(10, bonus.DamageDealt(10));
        }
    }

    [Fact]
    public void AnItemThatIsNeitherWeaponNorArmorIsNotWorn()
    {
        var rules = NewRules();
        var inventory = NewInventory();
        rules.Add(inventory, Potion, 3);
        var equipment = new CharacterEquipment();

        Assert.Equal(InventoryErrorCodes.NotEquippable, rules.Equip(inventory, 0, equipment, Warrior).Errors[0].Code);
        Assert.Equal(InventoryErrorCodes.SlotEmpty, rules.Equip(inventory, 1, equipment, Warrior).Errors[0].Code);
        Assert.Equal("test_potion×3", Describe(inventory.Slots[0]));
    }

    [Fact]
    public void WearingAWeaponPutsTheOldOneInItsPlace()
    {
        var rules = NewRules();
        var inventory = new CharacterInventory(Parameters.Slots, [new ItemPile(Id(100), Sword, 1), new ItemPile(Id(200), Sword, 1)]);
        var equipment = new CharacterEquipment();
        rules.Equip(inventory, 0, equipment, Warrior);

        rules.Equip(inventory, 1, equipment, Warrior);

        Assert.Equal(Id(200), equipment.Weapon!.ItemInstanceId);
        Assert.Equal(Id(100), inventory.Slots[1]!.ItemInstanceId);
        Assert.Null(inventory.Slots[0]);
    }

    [Fact]
    public void TakingOffGoesBackToTheInventoryWithItsIdentity()
    {
        var rules = NewRules();
        var inventory = NewInventory();
        var equipment = new CharacterEquipment(weapon: new ItemPile(Id(100), Sword, 1), armor: new ItemPile(Id(200), Armor, 1));

        var off = rules.Unequip(equipment, EquipmentSlot.Armor, inventory);

        Assert.Equal(Id(200), off.Value.ItemInstanceId);
        Assert.Equal(Id(200), inventory.Slots[0]!.ItemInstanceId);
        Assert.Null(equipment.Armor);
        Assert.Equal(InventoryErrorCodes.NothingEquipped, rules.Unequip(equipment, EquipmentSlot.Armor, inventory).Errors[0].Code);
        Assert.Equal(EquipmentBonus.None with { Damage = 6 }, rules.BonusOf(equipment));
    }

    [Fact]
    public void TakingOffIntoAFullInventoryIsInventoryFullAndTheItemStaysWorn()
    {
        var rules = NewRules();
        var inventory = NewInventory();
        rules.Add(inventory, Sword, Parameters.Slots);
        var equipment = new CharacterEquipment(armor: new ItemPile(Id(200), Armor, 1));

        var off = rules.Unequip(equipment, EquipmentSlot.Armor, inventory);

        Assert.Equal(InventoryErrorCodes.InventoryFull, off.Errors[0].Code);
        Assert.Equal(Id(200), equipment.Armor!.ItemInstanceId);
    }

    // Nota della review (n. 1): una pila indossata è sempre di un oggetto solo, così togliere o cambiare
    // l'arma non può posarne una parte e perdere il resto.
    [Fact]
    public void AWornPileIsAlwaysOneItem()
    {
        Assert.Throws<ArgumentException>(() => new CharacterEquipment(weapon: new ItemPile(Id(100), Sword, 3)));
        Assert.Throws<ArgumentException>(() => new CharacterEquipment(armor: new ItemPile(Id(200), Armor, 2)));
    }

    [Fact]
    public void APileOfSeveralWeaponsIsNotWornAndNothingIsLost()
    {
        var rules = NewRules();
        var inventory = new CharacterInventory(Parameters.Slots, [new ItemPile(Id(100), Sword, 3)]);
        var equipment = new CharacterEquipment(weapon: new ItemPile(Id(200), Sword, 1));

        Assert.Throws<ArgumentException>(() => rules.Equip(inventory, 0, equipment, Warrior));

        Assert.Equal((Id(100), 3), (inventory.Slots[0]!.ItemInstanceId, inventory.Slots[0]!.Quantity));
        Assert.Equal(Id(200), equipment.Weapon!.ItemInstanceId);
    }

    [Fact]
    public void APileIsNeverEmpty()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ItemPile(Id(1), Ore, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ItemPile(Id(1), Ore, 2) with { Quantity = -1 });
    }
}
