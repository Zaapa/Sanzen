using System.Text.Json.Nodes;
using Sanzen.Core.Save;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Save;

/// <summary>
/// T-014, ARCHITETTURA §8.2 e §11.5: livello ed esperienza stanno nel personaggio salvato dalla versione 2
/// dello schema; i salvataggi della versione 1 si migrano a livello 1 senza esperienza.
/// </summary>
public sealed class CharacterProgressSaveTests
{
    private static string SamplesDirectory => Path.Combine(RepositoryPaths.Root, "core", "Sanzen.Core.Tests", "Save", "Campioni");

    private static Campaign PlayedCampaign() => SampleCampaigns.WithCharacter(new Campaign(
        CampaignSchema.CurrentVersion,
        Guid.Parse("11111111-2222-4333-8444-555555555555"),
        "Valle",
        1,
        SampleCampaigns.Morning,
        "0.1.0",
        CampaignTime.Start,
        [],
        []));

    [Fact]
    public void TheSchemaWithLevelAndExperienceIsVersion2()
    {
        Assert.True(CampaignSchema.CurrentVersion >= 2);
    }

    [Fact]
    public void AVersion1Save_MigratesToLevel1WithoutExperience()
    {
        var text = File.ReadAllText(Path.Combine(SamplesDirectory, "campaign.v1.json"));

        var read = CampaignCodec.Read(text, SaveTestContent.Load());

        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        var character = Assert.Single(read.Value.Characters);
        Assert.Equal((1, 0), (character.Level, character.Experience));
        Assert.Equal("Aiko", character.Name);
    }

    [Fact]
    public void LevelAndExperience_SurviveWritingAndReading()
    {
        var campaign = PlayedCampaign();

        var read = CampaignCodec.Read(CampaignCodec.Write(campaign), SaveTestContent.Load());

        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        Assert.Equal((3, 260), (read.Value.Characters[0].Level, read.Value.Characters[0].Experience));
    }

    [Fact]
    public void ACurrentSaveWithoutTheLevel_IsUnreadable()
    {
        var root = JsonNode.Parse(CampaignCodec.Write(PlayedCampaign()))!.AsObject();
        root["characters"]![0]!.AsObject().Remove("level");

        var read = CampaignCodec.Read(root.ToJsonString(), SaveTestContent.Load());

        Assert.Equal(SaveErrorCodes.SaveUnreadable, Assert.Single(read.Errors).Code);
    }

    [Theory]
    [InlineData(0, 0, "characters[0].level")]
    [InlineData(1, -5, "characters[0].experience")]
    public void ALevelBelow1OrANegativeExperience_IsUnreadableAndNamesTheField(int level, int experience, string field)
    {
        var campaign = PlayedCampaign();
        campaign = campaign with { Characters = [campaign.Characters[0] with { Level = level, Experience = experience }] };

        var read = CampaignCodec.Read(CampaignCodec.Write(campaign), SaveTestContent.Load());

        var error = Assert.Single(read.Errors);
        Assert.Equal(SaveErrorCodes.SaveUnreadable, error.Code);
        Assert.Contains(field, error.Detail, StringComparison.Ordinal);
    }
}
