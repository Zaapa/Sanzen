using Sanzen.Core.Save;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Save;

/// <summary>
/// I nodi consumati e i distruttibili rotti nel salvataggio (SNZ-34, versione 9): si scrivono e si rileggono col giorno in cui tornano;
/// una partita della versione 8 non ne ha, e un campo vuoto nell'elenco non si legge.
/// </summary>
public class GatheringSaveTests
{
    private static string SamplesDirectory => Path.Combine(RepositoryPaths.Root, "core", "Sanzen.Core.Tests", "Save", "Campioni");

    [Fact]
    public void TheSpentSpots_AreWrittenAndReadBack()
    {
        var sample = CampaignCodec.Read(File.ReadAllText(Path.Combine(SamplesDirectory, "campaign.v9.json")), SaveTestContent.Load()).Value;
        var spent = new CampaignSpentSpot("prova/Breakable/3/1/4", 12);

        var read = CampaignCodec.Read(CampaignCodec.Write(sample with { SpentSpots = [spent] }), SaveTestContent.Load());

        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        Assert.Equal([spent], read.Value.SpentSpots);
    }

    [Fact]
    public void ASaveOfVersion8_HasNoSpentSpots()
    {
        var read = CampaignCodec.Read(File.ReadAllText(Path.Combine(SamplesDirectory, "campaign.v8.json")), SaveTestContent.Load());

        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        Assert.Empty(read.Value.SpentSpots!);
    }

    [Fact]
    public void ASpentSpotWithoutKey_IsUnreadable()
    {
        var text = File.ReadAllText(Path.Combine(SamplesDirectory, "campaign.v9.json")).Replace("\"key\": \"campo_base/OreNode/31/1/12\"", "\"key\": null", StringComparison.Ordinal);

        Assert.False(CampaignCodec.Read(text, SaveTestContent.Load()).IsSuccess);
    }
}
