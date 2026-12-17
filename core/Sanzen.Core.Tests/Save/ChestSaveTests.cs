using Sanzen.Core.Data.Ids;
using Sanzen.Core.Save;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Save;

/// <summary>
/// Le casse nel salvataggio (SNZ-241, versione 15): si scrivono e si rileggono con la voce, la settimana e le pile ai loro posti; una partita
/// della versione 14 non ne ha; una pila senza un posto giusto va nel primo libero, e quelle di una voce che non è più una cassa aspettano al
/// campo base; una voce che i dati non hanno non si legge.
/// </summary>
public class ChestSaveTests
{
    private static string SamplesDirectory => Path.Combine(RepositoryPaths.Root, "core", "Sanzen.Core.Tests", "Save", "Campioni");

    private static Campaign Sample => CampaignCodec.Read(File.ReadAllText(Path.Combine(SamplesDirectory, "campaign.v14.json")), SaveTestContent.Load()).Value;

    [Fact]
    public void TheChests_AreWrittenAndReadBack()
    {
        var camp = new CampaignChest("campo_base/Breakable/19/1/72", new GatheringId("test_crate"), null, [new PlacedStack(1, 0, Stack("healing_herb", 4))]);
        var floor = new CampaignChest("primo_dungeon/piano_1/Breakable/3/1/4", new GatheringId("test_crate"), 1, [new PlacedStack(0, 0, Stack("iron_sword", 1))]);

        var read = CampaignCodec.Read(CampaignCodec.Write(Sample with { Chests = [camp, floor] }), SaveTestContent.Load());

        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        Assert.Equal(CampaignSchema.CurrentVersion, read.Value.SchemaVersion);
        Assert.Equal([camp.Key, floor.Key], read.Value.Chests!.Select(chest => chest.Key));
        Assert.Equal([null, 1L], read.Value.Chests!.Select(chest => chest.Week));
        Assert.Equal(camp.Items, read.Value.Chests![0].Items);
        Assert.Equal(floor.Items, read.Value.Chests![1].Items);
    }

    [Fact]
    public void ASaveOfVersion14_HasNoChests()
    {
        Assert.Empty(Sample.Chests!);
    }

    [Fact]
    public void APileOutOfItsPlace_GoesToTheFirstFree_AndAChestThatIsNoMore_WaitsAtTheBaseCamp()
    {
        var astray = new CampaignChest("a", new GatheringId("test_crate"), null, [new PlacedStack(0, 0, Stack("iron_sword", 1)), new PlacedStack(0, 1, Stack("healing_herb", 2))]);
        var gone = new CampaignChest("b", new GatheringId("test_barrel"), null, [new PlacedStack(0, 0, Stack("healing_herb", 3))]);

        var read = CampaignCodec.Read(CampaignCodec.Write(Sample with { Chests = [astray, gone] }), SaveTestContent.Load());

        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        var chest = Assert.Single(read.Value.Chests!);
        Assert.Equal([(0, 0, "iron_sword"), (1, 0, "healing_herb")], chest.Items.Select(entry => (entry.X ?? -1, entry.Y ?? -1, entry.Item.ItemId.Value)));
        Assert.Contains(read.Value.BaseCampGround!, stack => stack.ItemId.Value == "healing_herb" && stack.Quantity == 3);
    }

    [Fact]
    public void AChestOfAnUnknownEntry_IsUnreadable()
    {
        var unknown = new CampaignChest("a", new GatheringId("no_such_crate"), null, []);

        Assert.False(CampaignCodec.Read(CampaignCodec.Write(Sample with { Chests = [unknown] }), SaveTestContent.Load()).IsSuccess);
    }

    private static ItemStack Stack(string item, int quantity) => new(Guid.NewGuid(), new ItemId(item), quantity);
}
