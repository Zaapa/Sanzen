using Sanzen.Core.Data.Ids;
using Sanzen.Core.Save;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Save;

/// <summary>T-008: gli ID di contenuto del salvataggio, verificati contro i registri e mai copiati.</summary>
public sealed class CampaignCodecTests
{
    private static Campaign NewCampaign() => new(
        CampaignSchema.CurrentVersion,
        Guid.Parse("11111111-2222-4333-8444-555555555555"),
        "Valle",
        1,
        SampleCampaigns.Morning,
        "0.1.0",
        CampaignTime.Start,
        [],
        []);

    [Fact]
    public void AnUnknownContentIdIsUnreadableAndNamesTheId()
    {
        var text = CampaignCodec.Write(SampleCampaigns.WithCharacter(NewCampaign(), raceId: "dragonkin"));

        var read = CampaignCodec.Read(text, SaveTestContent.Load());

        Assert.False(read.IsSuccess);
        var error = Assert.Single(read.Errors);
        Assert.Equal(SaveErrorCodes.SaveUnreadable, error.Code);
        Assert.Contains("dragonkin", error.Detail, StringComparison.Ordinal);
        Assert.Contains("characters[0].race", error.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void EveryUnknownIdIsNamed()
    {
        var campaign = SampleCampaigns.WithCharacter(NewCampaign(), raceId: "dragonkin", itemId: "moon_blade");

        var read = CampaignCodec.Read(CampaignCodec.Write(campaign), SaveTestContent.Load());

        Assert.Contains(read.Errors, error => error.Detail.Contains("dragonkin", StringComparison.Ordinal));
        Assert.Contains(read.Errors, error => error.Detail.Contains("moon_blade", StringComparison.Ordinal)
            && error.Detail.Contains("characters[0].inventory[0].item.itemId", StringComparison.Ordinal));
    }

    [Fact]
    public void TheSaveHoldsOnlyIdsSoANewValueOfADefinitionApplies()
    {
        var text = CampaignCodec.Write(SampleCampaigns.WithCharacter(NewCampaign()));
        Assert.DoesNotContain("maxHealth", text, StringComparison.Ordinal);

        var before = SaveTestContent.Load(humanMaxHealth: 100);
        var after = SaveTestContent.Load(humanMaxHealth: 140);
        var race = CampaignCodec.Read(text, after).Value.Characters[0].Race;

        Assert.Equal(100, before.Registry<RaceId, TestRaceDef>().Get(race).MaxHealth);
        Assert.Equal(140, after.Registry<RaceId, TestRaceDef>().Get(race).MaxHealth);
    }

    [Fact]
    public void AnUnknownFieldIsUnreadable()
    {
        var text = CampaignCodec.Write(NewCampaign()).Replace("\"name\":", "\"hitPoints\": 3,\n  \"name\":", StringComparison.Ordinal);

        var read = CampaignCodec.Read(text, SaveTestContent.Load());

        Assert.Equal(SaveErrorCodes.SaveUnreadable, Assert.Single(read.Errors).Code);
    }

    [Fact]
    public void TheWrittenTextUsesLfAndTheCurrentVersion()
    {
        var text = CampaignCodec.Write(NewCampaign() with { SchemaVersion = 0 });

        Assert.DoesNotContain("\r", text, StringComparison.Ordinal);
        Assert.Contains($"\"schemaVersion\": {CampaignSchema.CurrentVersion}", text, StringComparison.Ordinal);
    }
}
