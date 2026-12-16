using System.Numerics;
using Sanzen.Core.Rules.Death;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Tests.Rules.Inventory;
using static Sanzen.Core.Tests.Rules.Inventory.InventoryTestContent;

namespace Sanzen.Core.Tests.Rules.Death;

/// <summary>
/// SNZ-43, D-10, RF-81: dal corpo di chi è morto si prende una pila alla volta o tutto, nei limiti dell'inventario, da dove si raccoglie
/// un oggetto a terra; ciò che si prende è di chi lo prende. La stessa cosa non si prende due volte: una richiesta che non trova ciò che ha
/// visto ha il suo no. Il proprio corpo si svuota solo se il suo luogo non è chiuso (T-044).
/// </summary>
public sealed class CorpseLootTests
{
    private static readonly Guid Elio = Guid.Parse("e1e1e1e1-5d21-4f68-8e4a-1b2c3d4e5f60");
    private static readonly Guid Fulvia = Guid.Parse("f0f0f0f0-5d21-4f68-8e4a-1b2c3d4e5f60");
    private static readonly Vector3 There = new(10f, 0f, 4f);
    private static readonly ItemPile Potions = new(Id(101), Potion, 2);
    private static readonly ItemPile Coins = new(Id(102), Ore, 8);
    private static readonly ItemPile Blade = new(Id(103), Sword, 1);

    private static LootableCorpse ElioCorpse => new(Elio, There, [Potions, Coins, Blade]);

    private static Looter Near(Guid who, bool barred = false) => new(who, There + new Vector3(1f, 0f, 0f), barred);

    [Fact]
    public void TakeOne_MovesThePile_WhichKeepsItsIdentityAndIsOfWhoTakesIt_AndTheRestStays()
    {
        var mine = NewInventory();

        var taken = new CorpseLoot(NewRules()).TakeOne(ElioCorpse, 1, Ore, 8, Near(Fulvia), mine);

        Assert.True(taken.IsSuccess, string.Join("; ", taken.Errors));
        Assert.Equal([Potions, Blade], taken.Value.Left);
        Assert.Equal([Coins], taken.Value.Taken);
        Assert.False(taken.Value.Partial);
        Assert.Equal(Coins, mine.Slots[0]);
    }

    [Theory]
    [InlineData(3, "test_ore", 8)]
    [InlineData(-1, "test_ore", 8)]
    [InlineData(1, "test_potion", 8)]
    [InlineData(1, "test_ore", 5)]
    public void TakeOne_WhatTheCorpseNoLongerCarries_IsRefused_AndNothingChanges(int slot, string item, int quantity)
    {
        var mine = NewInventory();

        var taken = new CorpseLoot(NewRules()).TakeOne(ElioCorpse, slot, new(item), quantity, Near(Fulvia), mine);

        Assert.Equal(CorpseErrorCodes.Changed, Assert.Single(taken.Errors).Code);
        Assert.All(mine.Slots, Assert.Null);
    }

    [Fact]
    public void TakingTheSamePileTwice_TheSecondFindsTheCorpseChanged()
    {
        var loot = new CorpseLoot(NewRules());
        var mine = NewInventory();
        var first = loot.TakeOne(ElioCorpse, 0, Potion, 2, Near(Fulvia), mine);

        var second = loot.TakeOne(ElioCorpse with { Items = first.Value.Left }, 0, Potion, 2, Near(Fulvia), mine);

        Assert.Equal(CorpseErrorCodes.Changed, Assert.Single(second.Errors).Code);
        Assert.Equal(["test_potion×2", "-", "-", "-"], ItemRulesTests.Describe(mine));
    }

    [Fact]
    public void FromFarAway_NothingIsTaken()
    {
        var mine = NewInventory();
        var far = Near(Fulvia) with { Position = There + new Vector3(0f, 0f, 1.6f) };
        var loot = new CorpseLoot(NewRules());

        Assert.Equal(InventoryErrorCodes.PickUpTooFar, Assert.Single(loot.TakeOne(ElioCorpse, 0, Potion, 2, far, mine).Errors).Code);
        Assert.Equal(InventoryErrorCodes.PickUpTooFar, Assert.Single(loot.TakeAll(ElioCorpse, far, mine).Errors).Code);
        Assert.All(mine.Slots, Assert.Null);
    }

    [Fact]
    public void TakeOne_TakesWhatFits_AndTheRestStaysOnTheCorpse()
    {
        var rules = NewRules();
        var mine = NewInventory();
        rules.Add(mine, Ore, 5);
        rules.Add(mine, Sword, 3);

        var taken = new CorpseLoot(rules).TakeOne(ElioCorpse, 1, Ore, 8, Near(Fulvia), mine);

        Assert.True(taken.Value.Partial);
        Assert.Equal(["test_ore×5"], taken.Value.Taken.Select(ItemRulesTests.Describe));
        Assert.Equal(["test_potion×2", "test_ore×3", "test_sword×1"], taken.Value.Left.Select(ItemRulesTests.Describe));
        Assert.Equal(Coins.ItemInstanceId, taken.Value.Left[1].ItemInstanceId);
        Assert.Equal(["test_ore×10", "test_sword×1", "test_sword×1", "test_sword×1"], ItemRulesTests.Describe(mine));
    }

    [Fact]
    public void WithAFullInventory_NothingIsTaken()
    {
        var rules = NewRules();
        var mine = NewInventory();
        rules.Add(mine, Sword, 4);
        var loot = new CorpseLoot(rules);

        Assert.Equal(InventoryErrorCodes.InventoryFull, Assert.Single(loot.TakeOne(ElioCorpse, 0, Potion, 2, Near(Fulvia), mine).Errors).Code);
        Assert.Equal(InventoryErrorCodes.InventoryFull, Assert.Single(loot.TakeAll(ElioCorpse, Near(Fulvia), mine).Errors).Code);
        Assert.Equal(["test_sword×1", "test_sword×1", "test_sword×1", "test_sword×1"], ItemRulesTests.Describe(mine));
    }

    [Fact]
    public void TakeAll_TakesEverything_InTheOrderOfTheCorpse()
    {
        var mine = NewInventory();

        var taken = new CorpseLoot(NewRules()).TakeAll(ElioCorpse, Near(Fulvia), mine);

        Assert.Empty(taken.Value.Left);
        Assert.Equal([Potions, Coins, Blade], taken.Value.Taken);
        Assert.False(taken.Value.Partial);
        Assert.Equal([Potions, Coins, Blade, null], mine.Slots);
    }

    [Fact]
    public void TakeAll_TakesWhatFits_AndLeavesTheRest()
    {
        var rules = NewRules();
        var mine = NewInventory();
        rules.Add(mine, Sword, 2);
        rules.Add(mine, Ore, 7);

        var taken = new CorpseLoot(rules).TakeAll(ElioCorpse, Near(Fulvia), mine);

        Assert.True(taken.Value.Partial);
        Assert.Equal(["test_potion×2", "test_ore×3"], taken.Value.Taken.Select(ItemRulesTests.Describe));
        Assert.Equal(["test_ore×5", "test_sword×1"], taken.Value.Left.Select(ItemRulesTests.Describe));
        Assert.Equal([Coins.ItemInstanceId, Blade.ItemInstanceId], taken.Value.Left.Select(pile => pile.ItemInstanceId));
        Assert.Equal(["test_sword×1", "test_sword×1", "test_ore×10", "test_potion×2"], ItemRulesTests.Describe(mine));
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void TheOwnCorpse_IsEmptiedOnlyIfItsPlaceIsOpen(bool barred, bool taken)
    {
        var loot = new CorpseLoot(NewRules());
        var mine = NewInventory();

        var one = loot.TakeOne(ElioCorpse, 0, Potion, 2, Near(Elio, barred), mine);
        var all = loot.TakeAll(ElioCorpse, Near(Elio, barred), NewInventory());

        Assert.Equal(taken, one.IsSuccess);
        Assert.Equal(taken, all.IsSuccess);
        if (!taken)
        {
            Assert.Equal(CorpseErrorCodes.Unreachable, Assert.Single(one.Errors).Code);
            Assert.Equal(CorpseErrorCodes.Unreachable, Assert.Single(all.Errors).Code);
            Assert.All(mine.Slots, Assert.Null);
        }
    }

    [Fact]
    public void ACompanionClosedOutOfHisOwnPlace_StillTakesFromAnotherCorpse()
    {
        var taken = new CorpseLoot(NewRules()).TakeAll(ElioCorpse, Near(Fulvia, barred: true), NewInventory());

        Assert.True(taken.IsSuccess, string.Join("; ", taken.Errors));
    }
}
