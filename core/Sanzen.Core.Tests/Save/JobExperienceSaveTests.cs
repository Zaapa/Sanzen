using System.Text.Json.Nodes;
using Sanzen.Core.Save;
using Sanzen.Core.Save.Migrations;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Save;

/// <summary>
/// L'esperienza del job nel salvataggio (SNZ-273, versione 17): ogni personaggio la scrive e la rilegge; quelli di una partita della versione 16
/// partono da 0; un numero negativo non si legge.
/// </summary>
public class JobExperienceSaveTests
{
    private static string SampleText(int version) =>
        File.ReadAllText(Path.Combine(RepositoryPaths.Root, "core", "Sanzen.Core.Tests", "Save", "Campioni", $"campaign.v{version}.json"));

    private static Campaign Read(string text)
    {
        var read = CampaignCodec.Read(text, SaveTestContent.Load());
        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        return read.Value;
    }

    [Fact]
    public void TheSchemaIsVersion17OrLater()
    {
        Assert.True(CampaignSchema.CurrentVersion >= 17, $"versione {CampaignSchema.CurrentVersion}");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(15)]
    [InlineData(16)]
    public void EveryCharacterOfAnOlderSave_StartsWithoutJobExperience(int version)
    {
        var campaign = Read(SampleText(version));

        Assert.Equal(CampaignSchema.CurrentVersion, campaign.SchemaVersion);
        Assert.All(campaign.Characters, character => Assert.Equal(0, character.JobExperience));
        Assert.NotEmpty(campaign.Characters);
    }

    [Fact]
    public void TheMigration_GivesEveryCharacterZero_AndTouchesNothingElse()
    {
        var root = JsonNode.Parse(SampleText(16))!.AsObject();
        var before = root["characters"]![0]!["experience"]!.GetValue<int>();

        new CampaignV16ToV17().Apply(root);

        var character = root["characters"]![0]!.AsObject();
        Assert.Equal(0, character["jobExperience"]!.GetValue<int>());
        Assert.Equal(before, character["experience"]!.GetValue<int>());
        Assert.Equal(1, root.ToJsonString().Split("\"jobExperience\"").Length - 1);
    }

    [Fact]
    public void TheJobExperienceOfAVersion17Save_IsRead()
    {
        Assert.Equal(45, Assert.Single(Read(SampleText(17)).Characters).JobExperience);
    }

    [Fact]
    public void TheJobExperience_IsWrittenAndReadBack()
    {
        var sample = Read(SampleText(17));
        var campaign = sample with { Characters = [sample.Characters[0] with { JobExperience = 130 }] };

        var text = CampaignCodec.Write(campaign);

        Assert.Contains("\"jobExperience\": 130", text, StringComparison.Ordinal);
        Assert.Equal(130, Assert.Single(Read(text).Characters).JobExperience);
    }

    [Fact]
    public void ANegativeJobExperience_IsUnreadable()
    {
        var text = SampleText(17).Replace("\"jobExperience\": 45", "\"jobExperience\": -1", StringComparison.Ordinal);

        Assert.False(CampaignCodec.Read(text, SaveTestContent.Load()).IsSuccess);
    }
}
