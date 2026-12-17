using Sanzen.Core.Data.Ids;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Trade;
using Sanzen.Core.Sim;
using static Sanzen.Core.Tests.Rules.Trade.TradeTestContent;

namespace Sanzen.Core.Tests.Rules.Trade;

// SNZ-31: la reputazione è del gruppo con ogni mercante e reagisce a ItemsSold: ogni oggetto venduto aggiunge il reputationPerItem del
// mercante. Passata una soglia di ranks, si pubblica MerchantRankReached (l'avviso), una volta per soglia.
public class MerchantReputationTests
{
    [Fact]
    public void EverySale_AddsTheReputationOfThatMerchant_ForTheWholeGroup()
    {
        var reputation = new MerchantReputation();
        var published = new List<IDomainEvent>();

        reputation.OnItemsSold(new ItemsSold(Smith, Ore, 3, 6) { SellerId = Guid.NewGuid() }, Content.Merchants, published.Add);
        reputation.OnItemsSold(new ItemsSold(Smith, Ore, 1, 2) { SellerId = Guid.NewGuid() }, Content.Merchants, published.Add);
        reputation.OnItemsSold(new ItemsSold(Herbalist, Herb, 2, 2), Content.Merchants, published.Add);

        Assert.Equal(8, reputation.Of(Smith));
        Assert.Equal(2, reputation.Of(Herbalist));
        Assert.Empty(published);
    }

    [Fact]
    public void PassingAThreshold_PublishesTheNotice_OncePerThreshold()
    {
        var reputation = new MerchantReputation();
        var published = new List<IDomainEvent>();

        reputation.OnItemsSold(new ItemsSold(Smith, Ore, 4, 8), Content.Merchants, published.Add);
        reputation.OnItemsSold(new ItemsSold(Smith, Ore, 1, 2), Content.Merchants, published.Add);
        reputation.OnItemsSold(new ItemsSold(Smith, Ore, 1, 2), Content.Merchants, published.Add);
        reputation.OnItemsSold(new ItemsSold(Smith, Sword, 20, 400), Content.Merchants, published.Add);

        Assert.Equal([new MerchantRankReached(Smith, 1, 10), new MerchantRankReached(Smith, 2, 52)], published);
    }

    [Fact]
    public void TheSimulation_ReactsToItemsSold_WithTheReputationOfTheGroup()
    {
        var simulation = SimulationBuilder.CreateStandard(Content).Build();

        simulation.Events.Publish(new ItemsSold(Herbalist, Herb, 5, 5));

        Assert.Equal(5, simulation.State.Reputation.Of(Herbalist));
        Assert.Equal(0, simulation.State.Reputation.Of(Smith));
    }

    [Fact]
    public void TheReputation_IsReplacedAsTheSaveOrTheHostSays_InTheOrderOfTheIds()
    {
        var reputation = new MerchantReputation();

        reputation.Replace([new MerchantPoints(Smith, 12), new MerchantPoints(Herbalist, 3)]);

        Assert.Equal([new MerchantPoints(Herbalist, 3), new MerchantPoints(Smith, 12)], reputation.All);
        Assert.Equal(0, reputation.Of(new MerchantId("test_nobody")));
    }
}
