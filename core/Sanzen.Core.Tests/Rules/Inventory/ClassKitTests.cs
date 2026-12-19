using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Rules.Inventory;
using static Sanzen.Core.Tests.Rules.Inventory.InventoryTestContent;

namespace Sanzen.Core.Tests.Rules.Inventory;

// SNZ-350 (ND-08, D-97, la persona il 18/12/2026: «arma e armatura di base»): chi entra nel dungeon senza un'arma adatta alla classe della run
// riceve gratis l'arma e l'armatura di base della classe (baseWeapon e baseArmor di classi.json); chi ha di meglio lo tiene. Ciò che la classe
// non porta torna nell'inventario: se non c'entra, niente cambia.
public class ClassKitTests
{
    [Fact]
    public void WithoutAWeapon_TheBaseWeaponAndArmorOfTheClassAreWorn_AsNewCommonPieces()
    {
        var rules = NewRules();
        var inventory = NewInventory();
        var equipment = new CharacterEquipment();

        var given = rules.GiveClassKit(inventory, equipment, Archer);

        Assert.Equal(2, given.Value);
        Assert.Equal(Bow, equipment.Weapon!.ItemId);
        Assert.Equal(Armor, equipment[EquipmentSlot.Chest]!.ItemId);
        Assert.Equal((1, ItemGrade.Common), (equipment.Weapon.Quantity, equipment.Weapon.Grade));
        Assert.NotEqual(equipment.Weapon.ItemInstanceId, equipment[EquipmentSlot.Chest]!.ItemInstanceId);
        Assert.All(inventory.Slots, Assert.Null);
    }

    [Fact]
    public void ASuitableWeapon_IsKept_AndNothingIsGiven()
    {
        var rules = NewRules();
        var inventory = NewInventory();
        rules.Add(inventory, Sword, 1);
        var equipment = new CharacterEquipment();
        rules.Equip(inventory, 0, equipment, Warrior);
        var changes = equipment.Changes;

        var given = rules.GiveClassKit(inventory, equipment, Warrior);

        Assert.Equal(0, given.Value);
        Assert.Equal(Sword, equipment.Weapon!.ItemId);
        Assert.Null(equipment[EquipmentSlot.Chest]);
        Assert.Equal(changes, equipment.Changes);
    }

    [Fact]
    public void ABetterArmor_IsKept_WhileTheWeaponIsGiven()
    {
        var rules = NewRules();
        var inventory = Grid(4, 2);
        rules.Add(inventory, Plate, 1);
        var equipment = new CharacterEquipment();
        rules.Equip(inventory, 0, equipment, Archer);

        var given = rules.GiveClassKit(inventory, equipment, Archer);

        Assert.Equal(1, given.Value);
        Assert.Equal(Bow, equipment.Weapon!.ItemId);
        Assert.Equal(Plate, equipment[EquipmentSlot.Chest]!.ItemId);
    }

    [Fact]
    public void WhatTheClassDoesNotCarry_GoesBackToTheInventory_WithItsIdentity()
    {
        var rules = NewRules();
        var inventory = NewInventory();
        rules.Add(inventory, Sword, 1);
        rules.Add(inventory, Shield, 1);
        var equipment = new CharacterEquipment();
        rules.Equip(inventory, 0, equipment, Warrior);
        rules.Equip(inventory, 1, equipment, Warrior);
        var (sword, shield) = (equipment.Weapon!.ItemInstanceId, equipment[EquipmentSlot.Offhand]!.ItemInstanceId);

        var given = rules.GiveClassKit(inventory, equipment, Archer);

        Assert.Equal(2, given.Value);
        Assert.Equal(Bow, equipment.Weapon!.ItemId);
        Assert.Equal(Armor, equipment[EquipmentSlot.Chest]!.ItemId);
        Assert.Null(equipment[EquipmentSlot.Offhand]);
        Assert.Equal([sword, shield], inventory.Slots.OfType<ItemPile>().Select(pile => pile.ItemInstanceId).Order());
    }

    [Fact]
    public void WithoutRoomForWhatTheClassDoesNotCarry_NothingChanges_AndTheCodeIsInventoryFull()
    {
        var rules = NewRules();
        var inventory = WithCells([null, null, null, null]);
        rules.Add(inventory, Sword, 1);
        rules.Add(inventory, Shield, 1);
        var equipment = new CharacterEquipment();
        rules.Equip(inventory, 0, equipment, Warrior);
        rules.Equip(inventory, 1, equipment, Warrior);
        rules.Add(inventory, Ore, 10);
        rules.Add(inventory, Potion, 10);
        rules.Add(inventory, Helmet, 1); // resta un posto: la spada c'entra, lo scudo no
        var before = inventory.Slots.ToList();

        var refused = rules.GiveClassKit(inventory, equipment, Archer);

        Assert.Equal(InventoryErrorCodes.InventoryFull, Assert.Single(refused.Errors).Code);
        Assert.Equal((Sword, Shield), (equipment.Weapon!.ItemId, equipment[EquipmentSlot.Offhand]!.ItemId));
        Assert.Null(equipment[EquipmentSlot.Chest]);
        Assert.Equal(before, inventory.Slots);
    }

    [Fact]
    public void AClassWithoutABaseKit_GivesNothing()
    {
        var rules = NewRules();
        var equipment = new CharacterEquipment();

        var given = rules.GiveClassKit(NewInventory(), equipment, new ClassDef(new ClassId("test_bare")) { Tags = ["melee"] });

        Assert.Equal(0, given.Value);
        Assert.Empty(equipment.Worn);
    }

    // SNZ-412: il kit gratuito non crea pezzi senza limite. Chi ha già il pezzo di base nello zaino lo indossa; uno nuovo nasce solo se non lo possiede.
    [Fact]
    public void TheBaseKitInTheBag_IsWorn_InsteadOfNewPieces()
    {
        var rules = NewRules();
        var inventory = NewInventory();
        var equipment = new CharacterEquipment();
        rules.GiveClassKit(inventory, equipment, Warrior);
        var (sword, armor) = (equipment.Weapon!.ItemInstanceId, equipment[EquipmentSlot.Chest]!.ItemInstanceId);
        rules.Unequip(equipment, EquipmentSlot.Weapon, inventory);
        rules.Unequip(equipment, EquipmentSlot.Chest, inventory);

        var given = rules.GiveClassKit(inventory, equipment, Warrior);

        Assert.Equal(2, given.Value);
        Assert.Equal((sword, armor), (equipment.Weapon!.ItemInstanceId, equipment[EquipmentSlot.Chest]!.ItemInstanceId));
        Assert.All(inventory.Slots, Assert.Null);
    }

    [Fact]
    public void LeavingAndEnteringAgain_OrChangingClassBackAndForth_DoesNotMultiplyTheBasePieces()
    {
        var rules = NewRules();
        var inventory = NewInventory();
        var equipment = new CharacterEquipment();

        foreach (var characterClass in new[] { Warrior, Archer, Warrior, Archer, Warrior })
        {
            Assert.True(rules.GiveClassKit(inventory, equipment, characterClass).IsSuccess);
            rules.Unequip(equipment, EquipmentSlot.Weapon, inventory);
            Assert.True(rules.GiveClassKit(inventory, equipment, characterClass).IsSuccess);
        }

        var owned = inventory.Slots.OfType<ItemPile>().Concat(equipment.Worn.Select(worn => worn.Pile)).Select(pile => pile.ItemId).ToList();
        Assert.Equal((1, 1, 1), (owned.Count(id => id == Sword), owned.Count(id => id == Bow), owned.Count(id => id == Armor)));
        Assert.Equal(Sword, equipment.Weapon!.ItemId);
    }
}
