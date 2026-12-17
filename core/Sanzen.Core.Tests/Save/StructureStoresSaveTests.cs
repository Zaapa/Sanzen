using Sanzen.Core.Data.Ids;
using Sanzen.Core.Save;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Save;

/// <summary>
/// SNZ-216: dalla versione 9 la partita salva i depositi delle strutture di lavorazione (<c>structureStores</c>), ognuno con le sue pile
/// al loro posto nella griglia della misura scritta in <c>strutture.json</c>. Una partita della versione 8 non ne ha. Una pila senza un
/// posto giusto va nel primo libero del suo deposito, e se non entra aspetta a terra al campo base, come quelle dell'inventario: niente si
/// perde. Nei contenuti di prova il deposito della Fucina è 3 × 2, la spada 1×2, l'armatura 2×2 e l'erba 1×1; il pozzo non ha deposito.
/// </summary>
public sealed class StructureStoresSaveTests
{
    private static readonly StructureId Forge = new("forge");

    private static string SamplesDirectory => Path.Combine(RepositoryPaths.Root, "core", "Sanzen.Core.Tests", "Save", "Campioni");

    [Fact]
    public void TheVersion8Sample_HasNoStores()
    {
        var read = CampaignCodec.Read(File.ReadAllText(Path.Combine(SamplesDirectory, "campaign.v8.json")), SaveTestContent.Load());

        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        Assert.True(CampaignSchema.CurrentVersion >= 9);
        Assert.Empty(read.Value.StructureStores!);
    }

    [Fact]
    public void AStoreIsWrittenAndReadBack_WithItsPilesInTheirPlaces()
    {
        var sword = new PlacedStack(2, 0, new ItemStack(Guid.NewGuid(), new ItemId("iron_sword"), 1));
        var herb = new PlacedStack(0, 1, new ItemStack(Guid.NewGuid(), new ItemId("healing_herb"), 5));
        var campaign = SampleCampaigns.WithCharacter(Empty) with { StructureStores = [new StructureStore(Forge, [sword, herb])] };

        var read = CampaignCodec.Read(CampaignCodec.Write(campaign), SaveTestContent.Load());

        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        var store = Assert.Single(read.Value.StructureStores!);
        Assert.Equal(Forge, store.StructureId);
        Assert.Equal([sword, herb], store.Items);
        Assert.Empty(read.Value.BaseCampGround!);
    }

    [Fact]
    public void APileWithoutARightPlace_GoesToTheFirstFreePlaceOfItsStore_AndWhatDoesNotFitWaitsAtTheBaseCamp()
    {
        var armor = new PlacedStack(1, 0, new ItemStack(Guid.NewGuid(), new ItemId("leather_armor"), 1));
        var lost = new PlacedStack(7, 7, new ItemStack(Guid.NewGuid(), new ItemId("healing_herb"), 1));
        var noPlace = new PlacedStack(null, null, new ItemStack(Guid.NewGuid(), new ItemId("healing_herb"), 2));
        var tooMany = new PlacedStack(null, null, new ItemStack(Guid.NewGuid(), new ItemId("leather_armor"), 1));
        var campaign = SampleCampaigns.WithCharacter(Empty) with { StructureStores = [new StructureStore(Forge, [armor, lost, noPlace, tooMany])] };

        var read = CampaignCodec.Read(CampaignCodec.Write(campaign), SaveTestContent.Load());

        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        Assert.Equal(
            [(1, 0, "leather_armor"), (0, 0, "healing_herb"), (0, 1, "healing_herb")],
            Assert.Single(read.Value.StructureStores!).Items.Select(placed => (placed.X ?? -1, placed.Y ?? -1, placed.Item.ItemId.Value)));
        Assert.Equal([tooMany.Item], read.Value.BaseCampGround!);
    }

    [Fact]
    public void TheStoreOfAStructureThatNoLongerHasOne_WaitsAtTheBaseCamp()
    {
        var herb = new ItemStack(Guid.NewGuid(), new ItemId("healing_herb"), 3);
        var campaign = SampleCampaigns.WithCharacter(Empty) with { StructureStores = [new StructureStore(new StructureId("well"), [new PlacedStack(0, 0, herb)])] };

        var read = CampaignCodec.Read(CampaignCodec.Write(campaign), SaveTestContent.Load());

        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        Assert.Empty(read.Value.StructureStores!);
        Assert.Equal([herb], read.Value.BaseCampGround!);
    }

    [Fact]
    public void AStoreOfAnUnknownStructureOrWithAnUnknownObject_IsUnreadable()
    {
        var herb = new PlacedStack(0, 0, new ItemStack(Guid.NewGuid(), new ItemId("healing_herb"), 3));
        var odd = new PlacedStack(0, 0, new ItemStack(Guid.NewGuid(), new ItemId("spada_che_non_esiste"), 1));

        var unknownStructure = CampaignCodec.Read(CampaignCodec.Write(SampleCampaigns.WithCharacter(Empty) with { StructureStores = [new StructureStore(new StructureId("torre"), [herb])] }), SaveTestContent.Load());
        var unknownItem = CampaignCodec.Read(CampaignCodec.Write(SampleCampaigns.WithCharacter(Empty) with { StructureStores = [new StructureStore(Forge, [odd])] }), SaveTestContent.Load());

        Assert.Equal(SaveErrorCodes.SaveUnreadable, Assert.Single(unknownStructure.Errors).Code);
        Assert.Equal(SaveErrorCodes.SaveUnreadable, Assert.Single(unknownItem.Errors).Code);
    }

    private static Campaign Empty => new(CampaignSchema.CurrentVersion, Guid.Parse("21621621-2222-4333-8444-555555555555"), "Prova SNZ-216", 1,
        SampleCampaigns.Morning, "0.1.0", CampaignTime.Start, [], []);
}
