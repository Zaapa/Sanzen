using System.Text.Json.Nodes;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Save;
using Sanzen.Core.Save.Migrations;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Save;

/// <summary>
/// Le quest della bacheca personale nel salvataggio (SNZ-366, versione 20): ogni personaggio scrive e rilegge la settimana dei suoi annunci, gli
/// annunci, le quest prese col conto e quelle consegnate; quelli di una partita di prima non hanno ancora una bacheca; un conto negativo, una quest
/// presa due volte o una lista che manca non si leggono; un annuncio che i dati non hanno più si toglie, con una riga nel registro.
/// </summary>
public class QuestSaveTests
{
    // Le quest del personaggio del campione v20.
    private const string Quests = "\"active\": [ { \"quest\": \"test_hunt\", \"count\": 3 } ]";

    private static readonly QuestId Hunt = new("test_hunt");
    private static readonly QuestId Delivery = new("test_delivery");
    private static readonly QuestId Depth = new("test_depth");

    private static string SampleText(int version) =>
        File.ReadAllText(Path.Combine(RepositoryPaths.Root, "core", "Sanzen.Core.Tests", "Save", "Campioni", $"campaign.v{version}.json"));

    private static Campaign Read(string text, Action<string>? log = null)
    {
        var read = CampaignCodec.Read(text, SaveTestContent.Load(), log);
        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        return read.Value;
    }

    [Fact]
    public void TheSchemaIsVersion20OrLater()
    {
        Assert.True(CampaignSchema.CurrentVersion >= 20, $"versione {CampaignSchema.CurrentVersion}");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(18)]
    [InlineData(19)]
    public void EveryCharacterOfAnOlderSave_HasNoBoardYet(int version)
    {
        var campaign = Read(SampleText(version));

        Assert.Equal(CampaignSchema.CurrentVersion, campaign.SchemaVersion);
        Assert.NotEmpty(campaign.Characters);
        Assert.All(campaign.Characters, character =>
        {
            Assert.Null(character.Quests!.Week);
            Assert.Empty(character.Quests.Board);
            Assert.Empty(character.Quests.Active);
            Assert.Empty(character.Quests.Done);
        });
    }

    [Fact]
    public void TheMigration_GivesEveryCharacterAnEmptyBoard_AndTouchesNothingElse()
    {
        var root = JsonNode.Parse(SampleText(19))!.AsObject();
        var before = root["characters"]![0]!.AsObject().Select(pair => pair.Key).ToList();

        new CampaignV19ToV20().Apply(root);

        var character = root["characters"]![0]!.AsObject();
        var quests = character["quests"]!.AsObject();
        Assert.Null(quests["week"]);
        Assert.Empty(quests["board"]!.AsArray());
        Assert.Empty(quests["active"]!.AsArray());
        Assert.Empty(quests["done"]!.AsArray());
        Assert.Equal([.. before, "quests"], character.Select(pair => pair.Key));
    }

    [Fact]
    public void TheQuestsOfAVersion20Save_AreRead()
    {
        var quests = Assert.Single(Read(SampleText(20)).Characters).Quests!;

        Assert.Equal(2, quests.Week);
        Assert.Equal([Hunt, Delivery, Depth], quests.Board);
        Assert.Equal([new CampaignActiveQuest(Hunt, 3)], quests.Active);
        Assert.Equal([Delivery], quests.Done);
    }

    [Fact]
    public void TheQuests_AreWrittenAndReadBack()
    {
        var sample = Read(SampleText(20));
        var quests = new CampaignQuests(7, [Depth, Hunt], [new CampaignActiveQuest(Depth, 1), new CampaignActiveQuest(Hunt, 0)], []);
        var campaign = sample with { Characters = [sample.Characters[0] with { Quests = quests }] };

        var read = Assert.Single(Read(CampaignCodec.Write(campaign)).Characters).Quests!;

        Assert.Equal(quests.Week, read.Week);
        Assert.Equal(quests.Board, read.Board);
        Assert.Equal(quests.Active, read.Active);
        Assert.Empty(read.Done);
    }

    [Fact]
    public void ACharacterWithoutQuestsInMemory_IsWrittenWithNoBoard()
    {
        var sample = Read(SampleText(20));
        var campaign = sample with { Characters = [sample.Characters[0] with { Quests = null }] };

        var text = CampaignCodec.Write(campaign);

        var read = Assert.Single(Read(text).Characters).Quests!;
        Assert.Null(read.Week);
        Assert.Empty(read.Board);
        Assert.Empty(read.Active);
    }

    [Theory]
    [InlineData("\"active\": [ { \"quest\": \"test_hunt\", \"count\": -1 } ]")]
    [InlineData("\"active\": [ { \"quest\": \"test_hunt\", \"count\": 3 }, { \"quest\": \"test_hunt\", \"count\": 1 } ]")]
    [InlineData("\"active\": [ null ]")]
    [InlineData("\"active\": null")]
    public void BrokenQuests_AreUnreadable(string active)
    {
        var text = SampleText(20).Replace(Quests, active, StringComparison.Ordinal);

        Assert.False(CampaignCodec.Read(text, SaveTestContent.Load()).IsSuccess);
    }

    // Gli annunci cambiano con gli aggiornamenti (quest.json): uno che i dati non hanno più non costa la partita. Si toglie dalla bacheca, dalle
    // quest prese e da quelle consegnate, con una riga nel registro; il resto resta.
    [Fact]
    public void ANoticeTheDataNoLongerHave_IsRemoved_WithALogLine()
    {
        var text = SampleText(20)
            .Replace(Quests, "\"active\": [ { \"quest\": \"old_hunt\", \"count\": 2 }, { \"quest\": \"test_hunt\", \"count\": 3 } ]", StringComparison.Ordinal)
            .Replace("\"board\": [\"test_hunt\", \"test_delivery\", \"test_depth\"]", "\"board\": [\"test_hunt\", \"old_hunt\", \"test_delivery\", \"test_depth\"]", StringComparison.Ordinal)
            .Replace("\"done\": [\"test_delivery\"]", "\"done\": [\"test_delivery\", \"old_done\"]", StringComparison.Ordinal);
        var lines = new List<string>();

        var quests = Assert.Single(Read(text, lines.Add).Characters).Quests!;

        Assert.Equal([Hunt, Delivery, Depth], quests.Board);
        Assert.Equal([new CampaignActiveQuest(Hunt, 3)], quests.Active);
        Assert.Equal([Delivery], quests.Done);
        Assert.Contains(lines, line => line.Contains("old_hunt", StringComparison.Ordinal));
        Assert.Contains(lines, line => line.Contains("old_done", StringComparison.Ordinal));
    }
}
