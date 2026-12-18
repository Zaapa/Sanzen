using System.Text.Json.Nodes;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Save;
using Sanzen.Core.Save.Migrations;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Save;

/// <summary>
/// I lavori a mano aperti dopo la colata nel salvataggio (SNZ-275, versione 18, MINIGIOCO_FABBRO §6): la partita li scrive e li rilegge
/// (struttura, ricetta e personaggio); quelle di prima non ne hanno; una ricetta o una struttura che i dati non hanno non si legge.
/// </summary>
public class HandworkSaveTests
{
    private static readonly Guid Smith = Guid.Parse("0c9a7b3e-5d21-4f68-8e4a-1b2c3d4e5f60");

    private static string SampleText(int version) =>
        File.ReadAllText(Path.Combine(RepositoryPaths.Root, "core", "Sanzen.Core.Tests", "Save", "Campioni", $"campaign.v{version}.json"));

    private static Campaign Read(string text)
    {
        var read = CampaignCodec.Read(text, SaveTestContent.Load());
        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        return read.Value;
    }

    [Fact]
    public void TheSchemaIsVersion18OrLater()
    {
        Assert.True(CampaignSchema.CurrentVersion >= 18, $"versione {CampaignSchema.CurrentVersion}");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(16)]
    [InlineData(17)]
    public void AnOlderSave_HasNoOpenWork(int version)
    {
        var campaign = Read(SampleText(version));

        Assert.Equal(CampaignSchema.CurrentVersion, campaign.SchemaVersion);
        Assert.NotNull(campaign.OpenHandwork);
        Assert.Empty(campaign.OpenHandwork);
    }

    [Fact]
    public void TheMigration_AddsNoOpenWork_AndTouchesNothingElse()
    {
        var root = JsonNode.Parse(SampleText(17))!.AsObject();
        var fields = root.Count;

        new CampaignV17ToV18().Apply(root);

        Assert.Empty(root["openHandwork"]!.AsArray());
        Assert.Equal(fields + 1, root.Count);
    }

    [Fact]
    public void TheOpenWorkOfAVersion18Save_IsRead()
    {
        var open = Assert.Single(Read(SampleText(18)).OpenHandwork!);

        Assert.Equal(new CampaignHandwork(new StructureId("test_forge"), new RecipeId("test_helmet"), Smith), open);
    }

    [Fact]
    public void TheOpenWork_IsWrittenAndReadBack_AndNoneIsAnEmptyList()
    {
        var sample = Read(SampleText(18));
        var none = CampaignCodec.Write(sample with { OpenHandwork = null });
        var two = sample with { OpenHandwork = [sample.OpenHandwork![0], sample.OpenHandwork[0] with { CharacterId = Guid.Empty }] };

        Assert.Contains("\"openHandwork\": []", none, StringComparison.Ordinal);
        Assert.Empty(Read(none).OpenHandwork!);
        Assert.Equal(two.OpenHandwork, Read(CampaignCodec.Write(two)).OpenHandwork);
    }

    [Theory]
    [InlineData("\"recipeId\": \"test_helmet\"", "\"recipeId\": \"no_such_recipe\"")]
    [InlineData("\"structureId\": \"test_forge\", \"recipeId\"", "\"structureId\": \"no_such_forge\", \"recipeId\"")]
    public void AnOpenWorkOfUnknownContent_IsUnreadable(string field, string unknown)
    {
        var text = SampleText(18).Replace(field, unknown, StringComparison.Ordinal);

        Assert.NotEqual(SampleText(18), text);
        Assert.False(CampaignCodec.Read(text, SaveTestContent.Load()).IsSuccess);
    }
}
