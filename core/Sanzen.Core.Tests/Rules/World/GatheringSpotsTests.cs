using System.Numerics;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Levels;
using Sanzen.Core.Rules.World;

namespace Sanzen.Core.Tests.Rules.World;

/// <summary>
/// La raccolta delle risorse e gli oggetti distruttibili (SNZ-34, T-034): un nodo usato dà la sua risorsa nella quantità dei dati e
/// resta consumato finché non passano i giorni di gioco dei dati, anche dopo un salvataggio; un distruttibile rotto lascia il suo
/// piccolo bottino, col suo caso, e si ripristina allo stesso modo. Ogni marcatore ha la sua chiave e la sua voce, uguali su ogni PC.
/// </summary>
public class GatheringSpotsTests
{
    private static readonly ItemId IronOre = new("iron_ore");
    private static readonly ItemId Herb = new("healing_herb");
    private static readonly ItemId Coin = new("coin");

    private static readonly GatheringDef Ore = new(new GatheringId("ore"), GatheringKind.OreNode, new PieceId("nodo_minerale"), 3, [new LootDef(IronOre, [2], 1)]);
    private static readonly GatheringDef Grass = new(new GatheringId("herb"), GatheringKind.HerbNode, new PieceId("nodo_erba"), 2, [new LootDef(Herb, [3], 1)]);
    private static readonly GatheringDef Crate = new(new GatheringId("crate"), GatheringKind.Breakable, new PieceId("cassa"), 1, [new LootDef(Coin, [1, 3], 0.5)]) { SpentPiece = new PieceId("cassa_rotto"), Health = 1 };
    private static readonly GatheringDef Barrel = new(new GatheringId("barrel"), GatheringKind.Breakable, new PieceId("barile"), 1, []) { SpentPiece = new PieceId("barile_rotto"), Health = 1 };

    private static readonly LevelMarker OreMarker = new(LevelMarkerKind.OreNode, 4, 1, 9, null, 1, null, 12);

    private static GatheringSpots Spots(IEnumerable<SpentSpot>? spent = null) => new([Ore, Grass, Crate, Barrel], spent);

    private static string OreKey => GatheringMarkers.KeyOf("campo_base", OreMarker);

    [Fact]
    public void UsingANode_GivesItsResource_InTheQuantityOfTheData()
    {
        var taken = Spots().Take(OreKey, GatheringKind.OreNode, 5, () => 0.99);

        Assert.True(taken.IsSuccess, string.Join("; ", taken.Errors));
        Assert.Equal([(IronOre, 2)], taken.Value);
    }

    [Fact]
    public void AnHerbNode_GivesHerbs()
    {
        var key = GatheringMarkers.KeyOf("campo_base", OreMarker with { Kind = LevelMarkerKind.HerbNode });

        Assert.Equal([(Herb, 3)], Spots().Take(key, GatheringKind.HerbNode, 1, () => 0).Value);
    }

    [Fact]
    public void ASpentNode_GivesNothing_UntilItRegrows()
    {
        var spots = Spots();
        spots.Take(OreKey, GatheringKind.OreNode, 5, () => 0);

        var again = spots.Take(OreKey, GatheringKind.OreNode, 5, () => 0);

        Assert.True(spots.IsSpent(OreKey));
        Assert.False(again.IsSuccess);
        Assert.Equal(GatheringErrorCodes.Spent, again.Errors[0].Code);
    }

    [Fact]
    public void ASpentNode_RegrowsAfterTheDaysOfTheData()
    {
        var spots = Spots();
        spots.Take(OreKey, GatheringKind.OreNode, 5, () => 0);

        Assert.Empty(spots.Regrow(7));
        Assert.True(spots.IsSpent(OreKey));
        Assert.Equal([OreKey], spots.Regrow(8));
        Assert.False(spots.IsSpent(OreKey));
        Assert.True(spots.Take(OreKey, GatheringKind.OreNode, 8, () => 0).IsSuccess);
    }

    [Fact]
    public void TheSpentNodes_SurviveASave_AndRegrowOnTheSameDay()
    {
        var before = Spots();
        before.Take(OreKey, GatheringKind.OreNode, 5, () => 0);

        var saved = Assert.Single(before.Spent);
        var after = Spots(before.Spent);

        Assert.Equal(new SpentSpot(OreKey, 8), saved);
        Assert.True(after.IsSpent(OreKey));
        Assert.Empty(after.Regrow(7));
        Assert.Equal([OreKey], after.Regrow(8));
        Assert.Empty(after.Spent);
    }

    [Fact]
    public void ABrokenBreakable_LeavesItsLootByChance_AndIsRestoredAfterItsDays()
    {
        var key = KeyOfBreakable("crate");
        var spots = Spots();

        var broken = spots.Take(key, GatheringKind.Breakable, 2, () => 0.2);

        var (item, quantity) = Assert.Single(broken.Value);
        Assert.Equal(Coin, item);
        Assert.InRange(quantity, 1, 3);
        Assert.True(spots.IsSpent(key));
        Assert.Equal([key], spots.Regrow(3));
    }

    [Fact]
    public void ABreakable_MayLeaveNothing()
    {
        var key = KeyOfBreakable("crate");

        var broken = Spots().Take(key, GatheringKind.Breakable, 2, () => 0.9);

        Assert.True(broken.IsSuccess);
        Assert.Empty(broken.Value);
    }

    [Fact]
    public void EachMarker_TakesOneEntryOfItsKind_AlwaysTheSame()
    {
        var spots = Spots();
        var chosen = Enumerable.Range(0, 40)
            .Select(x => GatheringMarkers.KeyOf("prova", new LevelMarker(LevelMarkerKind.Breakable, x, 1, 3, null, 1, null, 1)))
            .Select(key => (First: spots.DefinitionOf(key, GatheringKind.Breakable), Again: Spots().DefinitionOf(key, GatheringKind.Breakable)))
            .ToList();

        Assert.All(chosen, pair => Assert.Same(pair.First, pair.Again));
        Assert.All(chosen, pair => Assert.Equal(GatheringKind.Breakable, pair.First!.Kind));
        Assert.Equal(2, chosen.Select(pair => pair.First!.Id).Distinct().Count());
        Assert.Same(Ore, spots.DefinitionOf(OreKey, GatheringKind.OreNode));
    }

    [Fact]
    public void AKindWithoutEntries_GivesNothing()
    {
        var spots = new GatheringSpots([Crate], null);

        var taken = spots.Take(OreKey, GatheringKind.OreNode, 1, () => 0);

        Assert.Null(spots.DefinitionOf(OreKey, GatheringKind.OreNode));
        Assert.False(taken.IsSuccess);
        Assert.Equal(GatheringErrorCodes.Unknown, taken.Errors[0].Code);
        Assert.False(spots.IsSpent(OreKey));
    }

    [Fact]
    public void TheKey_SaysThePlaceTheMarkerAndItsCell()
    {
        Assert.Equal("campo_base/OreNode/4/1/9", OreKey);
        Assert.NotEqual(OreKey, GatheringMarkers.KeyOf("prova", OreMarker));
        Assert.NotEqual(OreKey, GatheringMarkers.KeyOf("campo_base", OreMarker with { Z = 10 }));
    }

    [Fact]
    public void TheMarkers_OfNodesAndBreakables_HaveTheirKind()
    {
        Assert.Equal(GatheringKind.OreNode, GatheringMarkers.KindOf(LevelMarkerKind.OreNode));
        Assert.Equal(GatheringKind.HerbNode, GatheringMarkers.KindOf(LevelMarkerKind.HerbNode));
        Assert.Equal(GatheringKind.Breakable, GatheringMarkers.KindOf(LevelMarkerKind.Breakable));
        Assert.Equal(GatheringKind.Chest, GatheringMarkers.KindOf(LevelMarkerKind.Chest));
        Assert.Null(GatheringMarkers.KindOf(LevelMarkerKind.Merchant));
    }

    [Fact]
    public void TheFighterOfABreakable_IsTheSameOnEveryPc_AndItsOwn()
    {
        var key = KeyOfBreakable("crate");

        Assert.Equal(GatheringSpots.CombatantIdOf(key), GatheringSpots.CombatantIdOf(key));
        Assert.NotEqual(Guid.Empty, GatheringSpots.CombatantIdOf(key));
        Assert.NotEqual(GatheringSpots.CombatantIdOf(key), GatheringSpots.CombatantIdOf(OreKey));
    }

    [Fact]
    public void ANode_IsWithinReach_OnlyCloseEnough()
    {
        Assert.True(GatheringSpots.CanReach(new Vector3(0, 1, 0), new Vector3(0, 1, 2.9f), 3f));
        Assert.False(GatheringSpots.CanReach(new Vector3(0, 1, 0), new Vector3(0, 1, 3.1f), 3f));
        Assert.False(GatheringSpots.CanReach(new Vector3(0, 1, 0), new Vector3(float.NaN, 1, 0), 3f));
    }

    // La chiave di un distruttibile a cui tocca la voce col nome dato.
    private static string KeyOfBreakable(string id)
    {
        var spots = Spots();
        return Enumerable.Range(0, 100)
            .Select(x => GatheringMarkers.KeyOf("prova", new LevelMarker(LevelMarkerKind.Breakable, x, 1, 1, null, 1, null, 1)))
            .First(key => spots.DefinitionOf(key, GatheringKind.Breakable)?.Id.Value == id);
    }
}
