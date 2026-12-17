using Sanzen.Core.Data.Ids;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Rules.Trade;
using static Sanzen.Core.Tests.Rules.Trade.TradeTestContent;

namespace Sanzen.Core.Tests.Rules.Trade;

// SNZ-31 (T-031, D-08, RF-42): si compra e si vende coi mercanti di mercanti.json, con le monete che stanno nell'inventario come ogni
// altro oggetto (IItemContainer). I prezzi sono quelli di oggetti.json; il mercante paga la sua parte del prezzo, di più con la
// reputazione. Ogni vendita pubblica ItemsSold. Un no non cambia niente.
public class TradeTests
{
    [Fact]
    public void WhatAMerchantDoesNotBuy_IsNotInItsSellList()
    {
        var inventory = NewInventory();
        var rules = NewItemRules();
        rules.Add(inventory, Ore, 5);
        rules.Add(inventory, Herb, 5);
        rules.Add(inventory, Sword, 1);
        rules.Add(inventory, Coin, 7);
        var trade = NewTrade([]);
        var reputation = new MerchantReputation();

        var smith = trade.SellList(Smith, inventory, reputation);
        var herbalist = trade.SellList(Herbalist, inventory, reputation);

        Assert.Equal([(0, "test_ore×5", 2), (2, "test_sword×1", 20)], smith.Select(offer => (offer.Slot, Text(offer.Pile), offer.UnitPrice)));
        Assert.Equal([(1, "test_herb×5", 1)], herbalist.Select(offer => (offer.Slot, Text(offer.Pile), offer.UnitPrice)));
        Assert.False(trade.Buys(Smith, Coin));
        Assert.False(trade.Buys(Herbalist, Sword));
        Assert.True(trade.Buys(Herbalist, Potion));
    }

    [Fact]
    public void Selling_TakesThePile_GivesTheCoinsIntoTheInventory_AndPublishesItemsSold()
    {
        var inventory = NewInventory();
        NewItemRules().Add(inventory, Ore, 6);
        var published = new List<IDomainEvent>();
        var seller = Guid.Parse("5e11e700-0000-4000-8000-000000000001");

        var sold = NewTrade(published).Sell(Smith, inventory, 0, Ore, 4, new MerchantReputation(), seller);

        Assert.True(sold.IsSuccess, string.Join("; ", sold.Errors));
        Assert.Equal(["test_ore×2", "test_coin×8", "-", "-"], Describe(inventory));
        Assert.Equal([(0, "test_ore×4")], sold.Value.Taken.Select(taken => (taken.Slot, Text(taken.Pile))));
        Assert.Equal("test_coin×8", Text(sold.Value.Received));
        var soldEvent = Assert.IsType<ItemsSold>(Assert.Single(published));
        Assert.Equal(new ItemsSold(Smith, Ore, 4, 8) { SellerId = seller }, soldEvent);
    }

    [Fact]
    public void ANotBoughtOrChangedPile_IsRefused_AndNothingChanges()
    {
        var inventory = NewInventory();
        var rules = NewItemRules();
        rules.Add(inventory, Herb, 3);
        rules.Add(inventory, Coin, 5);
        var published = new List<IDomainEvent>();
        var trade = NewTrade(published);
        var before = Describe(inventory);

        Assert.Equal(TradeErrorCodes.NotBought, Assert.Single(trade.Sell(Smith, inventory, 0, Herb, 1, new MerchantReputation()).Errors).Code);
        Assert.Equal(TradeErrorCodes.NotBought, Assert.Single(trade.Sell(Smith, inventory, 1, Coin, 1, new MerchantReputation()).Errors).Code);
        Assert.Equal(TradeErrorCodes.Changed, Assert.Single(trade.Sell(Herbalist, inventory, 0, Potion, 1, new MerchantReputation()).Errors).Code);
        Assert.Equal(TradeErrorCodes.Changed, Assert.Single(trade.Sell(Herbalist, inventory, 0, Herb, 4, new MerchantReputation()).Errors).Code);
        Assert.Equal(TradeErrorCodes.Changed, Assert.Single(trade.Sell(Herbalist, inventory, 3, Herb, 1, new MerchantReputation()).Errors).Code);
        Assert.Equal(TradeErrorCodes.UnknownMerchant, Assert.Single(trade.Sell(new MerchantId("test_nobody"), inventory, 0, Herb, 1, new MerchantReputation()).Errors).Code);
        Assert.Equal(before, Describe(inventory));
        Assert.Empty(published);
    }

    [Fact]
    public void Buying_TakesTheCoins_AndPutsTheItemInTheInventory()
    {
        var inventory = NewInventory();
        NewItemRules().Add(inventory, Coin, 50);

        var bought = NewTrade([]).Buy(Herbalist, Potion, 3, inventory, new MerchantReputation());

        Assert.True(bought.IsSuccess, string.Join("; ", bought.Errors));
        Assert.Equal(["test_coin×14", "test_potion×3", "-", "-"], Describe(inventory));
        Assert.Equal([(0, "test_coin×36")], bought.Value.Taken.Select(taken => (taken.Slot, Text(taken.Pile))));
        Assert.Equal("test_potion×3", Text(bought.Value.Received));
    }

    [Fact]
    public void BuyingWithoutEnoughCoins_IsNotEnoughCoins_AndNothingChanges()
    {
        var inventory = NewInventory();
        NewItemRules().Add(inventory, Coin, 39);
        var before = Describe(inventory);

        var bought = NewTrade([]).Buy(Smith, Sword, 1, inventory, new MerchantReputation());

        Assert.Equal(TradeErrorCodes.NotEnoughCoins, Assert.Single(bought.Errors).Code);
        Assert.Equal("trade_not_enough_coins", TradeErrorCodes.NotEnoughCoins);
        Assert.Equal(before, Describe(inventory));
    }

    [Fact]
    public void BuyingWhatTheMerchantDoesNotSell_OrWithoutRoom_IsRefused_AndNothingChanges()
    {
        var full = NewInventory();
        var rules = NewItemRules();
        rules.Add(full, Coin, 100);
        rules.Add(full, Ore, 1);
        rules.Add(full, Herb, 1);
        rules.Add(full, Potion, 10);
        var before = Describe(full);
        var trade = NewTrade([]);

        Assert.Equal(TradeErrorCodes.NotInStock, Assert.Single(trade.Buy(Smith, Potion, 1, full, new MerchantReputation()).Errors).Code);
        Assert.Equal(TradeErrorCodes.NotInStock, Assert.Single(trade.Buy(Smith, Helmet, 1, full, new MerchantReputation()).Errors).Code);
        Assert.Equal(InventoryErrorCodes.InvalidQuantity, Assert.Single(trade.Buy(Smith, Sword, 0, full, new MerchantReputation()).Errors).Code);
        Assert.Equal(InventoryErrorCodes.InventoryFull, Assert.Single(trade.Buy(Smith, Sword, 1, full, new MerchantReputation()).Errors).Code);
        Assert.Equal(before, Describe(full));
    }

    [Fact]
    public void WithReputation_TheMerchantPaysMore_AndSellsMore()
    {
        var trade = NewTrade([]);
        var reputation = new MerchantReputation();

        Assert.Equal([Sword, Armor], trade.Stock(Smith, reputation));
        Assert.Equal(20, trade.SellPrice(Smith, Sword, reputation));

        reputation.Replace([new MerchantPoints(Smith, 10)]);
        Assert.Equal([Sword, Armor, Helmet], trade.Stock(Smith, reputation));
        Assert.Equal(24, trade.SellPrice(Smith, Sword, reputation));

        reputation.Replace([new MerchantPoints(Smith, 30)]);
        Assert.Equal(32, trade.SellPrice(Smith, Sword, reputation));
        Assert.Equal([Potion], trade.Stock(Herbalist, reputation));
    }

    [Fact]
    public void TheStanding_SaysTheRank_AndHowFarTheNextThresholdIs()
    {
        var trade = NewTrade([]);
        var reputation = new MerchantReputation();

        Assert.Equal(new MerchantStanding(0, 0, 10), trade.Standing(Smith, reputation));
        reputation.Replace([new MerchantPoints(Smith, 12)]);
        Assert.Equal(new MerchantStanding(12, 1, 30), trade.Standing(Smith, reputation));
        reputation.Replace([new MerchantPoints(Smith, 31)]);
        Assert.Equal(new MerchantStanding(31, 2, null), trade.Standing(Smith, reputation));
    }

    [Fact]
    public void TheCoinsArePiles_OfTheCurrencyOfTheMerchant()
    {
        var inventory = NewInventory();
        var rules = NewItemRules();
        rules.Add(inventory, Coin, 30);
        rules.Add(inventory, Ore, 1);

        Assert.Equal(30, NewTrade([]).Coins(Smith, inventory));
    }

    [Fact]
    public void TheCoinsOfASale_AreLostAtDeath_WithTheRest()
    {
        var inventory = NewInventory();
        NewItemRules().Add(inventory, Ore, 6);
        var trade = NewTrade([]);
        Assert.True(trade.Sell(Smith, inventory, 0, Ore, 6, new MerchantReputation()).IsSuccess);

        var taken = Sanzen.Core.Rules.Death.Belongings.Strip(inventory, new CharacterEquipment());

        Assert.Equal(["test_coin×12"], taken.Select(Text));
        Assert.Equal(0, trade.Coins(Smith, inventory));
    }
}
