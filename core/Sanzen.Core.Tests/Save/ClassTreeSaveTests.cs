using System.Text.Json.Nodes;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Save;
using Sanzen.Core.Save.Migrations;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Save;

/// <summary>
/// Le classi nel salvataggio (SNZ-345, versione 19): ogni personaggio scrive e rilegge, per classe, i punti non spesi e i nodi sbloccati;
/// quelli di una partita di prima non ne hanno; punti negativi, una classe o un nodo che i dati non hanno, o ripetuti, non si leggono.
/// </summary>
public class ClassTreeSaveTests
{
    // Le classi del personaggio del campione v19, dopo «"class": "warrior", ».
    private const string Standing = "\"points\": 2, \"unlocked\": [ { \"node\": \"tough_skin\", \"cost\": 1 } ]";

    private static string SampleText(int version) =>
        File.ReadAllText(Path.Combine(RepositoryPaths.Root, "core", "Sanzen.Core.Tests", "Save", "Campioni", $"campaign.v{version}.json"));

    private static Campaign Read(string text)
    {
        var read = CampaignCodec.Read(text, SaveTestContent.Load());
        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        return read.Value;
    }

    [Fact]
    public void TheSchemaIsVersion19OrLater()
    {
        Assert.True(CampaignSchema.CurrentVersion >= 19, $"versione {CampaignSchema.CurrentVersion}");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(17)]
    [InlineData(18)]
    public void EveryCharacterOfAnOlderSave_StartsWithoutClasses(int version)
    {
        var campaign = Read(SampleText(version));

        Assert.Equal(CampaignSchema.CurrentVersion, campaign.SchemaVersion);
        Assert.NotEmpty(campaign.Characters);
        Assert.All(campaign.Characters, character => Assert.Empty(character.Classes!));
    }

    [Fact]
    public void TheMigration_GivesEveryCharacterAnEmptyList_AndTouchesNothingElse()
    {
        var root = JsonNode.Parse(SampleText(18))!.AsObject();
        var level = root["characters"]![0]!["level"]!.GetValue<int>();

        new CampaignV18ToV19().Apply(root);

        var character = root["characters"]![0]!.AsObject();
        Assert.Empty(character["classes"]!.AsArray());
        Assert.Equal(level, character["level"]!.GetValue<int>());
        Assert.Equal(1, root.ToJsonString().Split("\"classes\"").Length - 1);
    }

    [Fact]
    public void TheClassesOfAVersion19Save_AreRead()
    {
        var standing = Assert.Single(Assert.Single(Read(SampleText(19)).Characters).Classes!);

        Assert.Equal(new CampaignClassStanding(new ClassId("warrior"), 2, standing.Unlocked), standing);
        Assert.Equal([new CampaignUnlockedNode(new ClassNodeId("tough_skin"), 1)], standing.Unlocked);
    }

    [Fact]
    public void TheClasses_AreWrittenAndReadBack()
    {
        var sample = Read(SampleText(19));
        var classes = new[] { new CampaignClassStanding(new ClassId("warrior"), 0, [new CampaignUnlockedNode(new ClassNodeId("tough_skin"), 1), new CampaignUnlockedNode(new ClassNodeId("iron_will"), 2)]) };
        var campaign = sample with { Characters = [sample.Characters[0] with { Classes = classes }] };

        var text = CampaignCodec.Write(campaign);

        var read = Assert.Single(Assert.Single(Read(text).Characters).Classes!);
        Assert.Equal(0, read.Points);
        Assert.Equal(classes[0].Unlocked, read.Unlocked);
    }

    [Fact]
    public void ACharacterWithoutClassesInMemory_IsWrittenWithAnEmptyList()
    {
        var sample = Read(SampleText(19));
        var campaign = sample with { Characters = [sample.Characters[0] with { Classes = null }] };

        var text = CampaignCodec.Write(campaign);

        Assert.Contains("\"classes\": []", text, StringComparison.Ordinal);
        Assert.Empty(Assert.Single(Read(text).Characters).Classes!);
    }

    [Theory]
    [InlineData("\"points\": -1, \"unlocked\": [ { \"node\": \"tough_skin\", \"cost\": 1 } ]")]
    [InlineData("\"points\": 2, \"unlocked\": [ { \"node\": \"tough_skin\", \"cost\": 0 } ]")]
    [InlineData("\"points\": 2, \"unlocked\": [ { \"node\": \"tough_skin\", \"cost\": 1 }, { \"node\": \"tough_skin\", \"cost\": 1 } ]")]
    public void ABrokenStanding_IsUnreadable(string standing)
    {
        var text = SampleText(19).Replace(Standing, standing, StringComparison.Ordinal);

        Assert.False(CampaignCodec.Read(text, SaveTestContent.Load()).IsSuccess);
    }

    // Commento 2689: gli alberi cambiano con gli aggiornamenti. Un nodo salvato che l'albero non ha più si toglie all'apertura, e il suo costo
    // torna ai punti non spesi di quella classe, con una riga nel registro; la partita si legge.
    [Fact]
    public void ANodeTheTreeNoLongerHas_IsRemovedAndRefunded_WithALogLine()
    {
        var text = SampleText(19).Replace(Standing,
            "\"points\": 2, \"unlocked\": [ { \"node\": \"tough_skin\", \"cost\": 1 }, { \"node\": \"old_rage\", \"cost\": 3 } ]", StringComparison.Ordinal);
        var lines = new List<string>();

        var read = CampaignCodec.Read(text, SaveTestContent.Load(), lines.Add);

        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        var standing = Assert.Single(Assert.Single(read.Value.Characters).Classes!);
        Assert.Equal(5, standing.Points);
        Assert.Equal([new CampaignUnlockedNode(new ClassNodeId("tough_skin"), 1)], standing.Unlocked);
        var line = Assert.Single(lines);
        Assert.Contains("old_rage", line, StringComparison.Ordinal);
        Assert.Contains("warrior", line, StringComparison.Ordinal);
        Assert.Contains("3", line, StringComparison.Ordinal);
    }

    [Fact]
    public void ASaveWhoseNodesAreAllInTheTree_WritesNoLogLine()
    {
        var lines = new List<string>();

        Assert.True(CampaignCodec.Read(SampleText(19), SaveTestContent.Load(), lines.Add).IsSuccess);

        Assert.Empty(lines);
    }

    [Theory]
    [InlineData("{ \"class\": \"mage\", \"points\": 2, \"unlocked\": [] }")]
    [InlineData("{ \"class\": \"warrior\", \"points\": 2, \"unlocked\": [] }, { \"class\": \"warrior\", \"points\": 1, \"unlocked\": [] }")]
    public void AnUnknownOrRepeatedClass_IsUnreadable(string classes)
    {
        var text = SampleText(19).Replace("{ \"class\": \"warrior\", " + Standing + " }", classes, StringComparison.Ordinal);

        Assert.False(CampaignCodec.Read(text, SaveTestContent.Load()).IsSuccess);
    }
}
