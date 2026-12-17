using Sanzen.Core.Save;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Save;

/// <summary>
/// SNZ-243: dalla versione 14 la partita salva la mappa del gruppo nei dungeon (<c>dungeonMaps</c>): per dungeon la settimana del seme e, per
/// piano, le zone scritte. Una partita di prima non ne ha, e la mappa comincia vuota.
/// </summary>
public sealed class DungeonMapsSaveTests
{
    private static string SamplesDirectory => Path.Combine(RepositoryPaths.Root, "core", "Sanzen.Core.Tests", "Save", "Campioni");

    [Theory]
    [InlineData(12)]
    [InlineData(13)]
    public void TheSamplesBeforeVersion14_HaveNoMap(int version)
    {
        var read = CampaignCodec.Read(File.ReadAllText(Path.Combine(SamplesDirectory, $"campaign.v{version}.json")), SaveTestContent.Load());

        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        Assert.True(CampaignSchema.CurrentVersion >= 14);
        Assert.Empty(read.Value.DungeonMaps!);
    }

    [Fact]
    public void TheSampleOfVersion14_HasItsMap()
    {
        var read = CampaignCodec.Read(File.ReadAllText(Path.Combine(SamplesDirectory, "campaign.v14.json")), SaveTestContent.Load());

        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        var map = Assert.Single(read.Value.DungeonMaps!);
        Assert.Equal(("primo_dungeon", 1L), (map.Dungeon, map.Week));
        Assert.Equal([0, 1, 4], map.Floors[0].Areas);
        Assert.Equal(2, map.Floors[1].Floor);
    }

    [Fact]
    public void TheMap_IsWrittenAndReadBack()
    {
        var campaign = SampleCampaigns.WithCharacter(Empty) with
        {
            DungeonMaps = [new CampaignDungeonMap("primo_dungeon", 7, [new CampaignFloorMap(3, [2, 5]), new CampaignFloorMap(4, [0])])],
        };

        var text = CampaignCodec.Write(campaign);
        var read = CampaignCodec.Read(text, SaveTestContent.Load());

        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        var map = Assert.Single(read.Value.DungeonMaps!);
        Assert.Equal(7, map.Week);
        Assert.Equal([2, 5], map.Floors[0].Areas);
        Assert.Equal([0], map.Floors[1].Areas);
    }

    [Fact]
    public void AMapWithoutItsDungeon_IsUnreadable()
    {
        var text = CampaignCodec.Write(SampleCampaigns.WithCharacter(Empty) with { DungeonMaps = [new CampaignDungeonMap(string.Empty, 7, [])] });

        var read = CampaignCodec.Read(text, SaveTestContent.Load());

        Assert.Equal(SaveErrorCodes.SaveUnreadable, Assert.Single(read.Errors).Code);
    }

    private static Campaign Empty => new(CampaignSchema.CurrentVersion, Guid.Parse("24324324-2222-4333-8444-555555555555"), "Prova SNZ-243", 1,
        SampleCampaigns.Morning, "0.1.0", CampaignTime.Start, [], []);
}
