using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Save;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Save;

/// <summary>
/// La reputazione del gruppo coi mercanti nel salvataggio (SNZ-31): si scrive e si rilegge per mercante; una partita di prima non ne ha; un
/// mercante che i dati non hanno, o dei punti sotto zero, non si leggono. Il numero di versione si sceglie all'unione col ramo principale.
/// </summary>
public class ReputationSaveTests
{
    private static string SamplesDirectory => Path.Combine(RepositoryPaths.Root, "core", "Sanzen.Core.Tests", "Save", "Campioni");

    private static readonly ContentDb Content = Load();

    private static Campaign Sample => CampaignCodec.Read(File.ReadAllText(Path.Combine(SamplesDirectory, $"campaign.v{CampaignSchema.CurrentVersion}.json")), Content).Value;

    [Fact]
    public void TheReputation_IsWrittenAndReadBack()
    {
        CampaignReputation[] reputation = [new(new MerchantId("blacksmith"), 12), new(new MerchantId("herbalist"), 0)];

        var read = CampaignCodec.Read(CampaignCodec.Write(Sample with { Reputation = reputation }), Content);

        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        Assert.Equal(reputation, read.Value.Reputation);
    }

    [Fact]
    public void ASaveWithoutReputation_HasNone()
    {
        Assert.Empty(Sample.Reputation ?? []);
        Assert.Contains("\"reputation\": []", CampaignCodec.Write(Sample), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("no_such_merchant", 3)]
    [InlineData("blacksmith", -1)]
    public void AnUnknownMerchant_OrPointsBelowZero_AreUnreadable(string merchant, int points)
    {
        var text = CampaignCodec.Write(Sample with { Reputation = [new CampaignReputation(new MerchantId(merchant), points)] });

        var read = CampaignCodec.Read(text, Content);

        Assert.False(read.IsSuccess);
        Assert.Contains(read.Errors, error => error.Code == SaveErrorCodes.SaveUnreadable && error.Detail.Contains("reputation[0]", StringComparison.Ordinal));
    }

    [Fact]
    public void AMerchantWrittenTwice_IsUnreadable()
    {
        var text = CampaignCodec.Write(Sample with { Reputation = [new(new MerchantId("blacksmith"), 1), new(new MerchantId("blacksmith"), 2)] });

        Assert.False(CampaignCodec.Read(text, Content).IsSuccess);
    }

    private static ContentDb Load()
    {
        using var data = SaveTestContent.Data().Write("mercanti.json", """{ "entries": [ { "id": "blacksmith" }, { "id": "herbalist" } ] }""");
        var result = ContentLoader.Load(data.Source, new ContentCatalog([.. SaveTestContent.Catalog.Files, new ContentFile<MerchantId, MerchantDef>("mercanti.json")]));
        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
        return result.Value;
    }
}
