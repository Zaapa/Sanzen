using System.Text.Json.Nodes;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Save;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Save;

/// <summary>
/// SNZ-26: dalla versione 9 la partita salva le strutture costruite sui lotti del campo base (<c>baseCamp.plots</c>), che sono del
/// gruppo: restano dopo il salvataggio. Un salvataggio della versione 8 si legge senza strutture; una struttura che i dati non hanno, o
/// un lotto o una struttura ripetuti, lo rendono illeggibile.
/// </summary>
public sealed class BaseCampSaveTests
{
    private static string SamplesDirectory => Path.Combine(RepositoryPaths.Root, "core", "Sanzen.Core.Tests", "Save", "Campioni");

    private static readonly StructureId Forge = new("test_forge");

    [Fact]
    public void TheSchemaHasTheBaseCampSinceVersion9_AndTheVersion8SampleHasNoStructures()
    {
        Assert.True(CampaignSchema.CurrentVersion >= 9, $"versione {CampaignSchema.CurrentVersion}");

        var read = CampaignCodec.Read(File.ReadAllText(Path.Combine(SamplesDirectory, "campaign.v8.json")), SaveTestContent.Load());

        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        Assert.Empty(read.Value.BaseCamp!.Plots);
    }

    [Fact]
    public void TheBuiltStructures_StayAfterTheSave()
    {
        var campaign = Sample() with { BaseCamp = new CampaignBaseCamp([new CampaignPlot("18_38", Forge)]) };

        var text = CampaignCodec.Write(campaign);
        var read = CampaignCodec.Read(text, SaveTestContent.Load());

        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        Assert.Equal([new CampaignPlot("18_38", Forge)], read.Value.BaseCamp!.Plots);
        Assert.Equal("18_38", JsonNode.Parse(text)!["baseCamp"]!["plots"]![0]!["plotId"]!.GetValue<string>());
        Assert.Equal("test_forge", JsonNode.Parse(text)!["baseCamp"]!["plots"]![0]!["structureId"]!.GetValue<string>());
    }

    [Fact]
    public void ACampaignMadeHere_IsWrittenWithAnEmptyBaseCamp()
    {
        var text = CampaignCodec.Write(Sample() with { BaseCamp = null });

        Assert.Empty(JsonNode.Parse(text)!["baseCamp"]!["plots"]!.AsArray());
    }

    [Theory]
    [InlineData("""[ { "plotId": "18_38", "structureId": "test_tower" } ]""", "baseCamp.plots[0].structureId")]
    [InlineData("""[ { "plotId": "18_38", "structureId": "test_forge" }, { "plotId": "18_38", "structureId": "test_lab" } ]""", "baseCamp.plots[1].plotId")]
    [InlineData("""[ { "plotId": "18_38", "structureId": "test_forge" }, { "plotId": "18_58", "structureId": "test_forge" } ]""", "baseCamp.plots[1].structureId")]
    [InlineData("""[ { "plotId": "", "structureId": "test_forge" } ]""", "baseCamp.plots[0].plotId")]
    [InlineData("""[ null ]""", "baseCamp.plots[0]")]
    public void AStructureThatIsNotThere_OrARepeatedOne_MakesTheSaveUnreadable(string plots, string field)
    {
        var root = JsonNode.Parse(CampaignCodec.Write(Sample()))!.AsObject();
        root["baseCamp"]!["plots"] = JsonNode.Parse(plots);

        var read = CampaignCodec.Read(root.ToJsonString(), SaveTestContent.Load());

        var error = Assert.Single(read.Errors);
        Assert.Equal(SaveErrorCodes.SaveUnreadable, error.Code);
        Assert.StartsWith(field, error.Detail, StringComparison.Ordinal);
    }

    private static Campaign Sample() =>
        SampleCampaigns.WithCharacter(new Campaign(
            CampaignSchema.CurrentVersion, Guid.Parse("3d0f5b8e-7c4a-4e21-9b6d-5a1f2e3c4d70"), "Campo", 1, SampleCampaigns.Morning, "0.1.0",
            CampaignTime.Start, [], []));
}
