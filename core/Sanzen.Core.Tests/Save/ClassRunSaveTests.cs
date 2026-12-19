using System.Text.Json.Nodes;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Save;
using Sanzen.Core.Save.Migrations;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Save;

/// <summary>
/// La run aperta nel dungeon nel salvataggio (SNZ-347, versione 21): chi esce dalla partita a metà run la ritrova. Ogni personaggio scrive e
/// rilegge la classe della run, i piani, i nemici e il boss; quelli di una partita di prima non sono in una run; una classe che i dati non hanno
/// o un numero negativo non si leggono.
/// </summary>
public class ClassRunSaveTests
{
    private const string Run = "\"run\": { \"class\": \"warrior\", \"floors\": 2, \"kills\": 17, \"boss\": false }";

    private static string SampleText(int version) =>
        File.ReadAllText(Path.Combine(RepositoryPaths.Root, "core", "Sanzen.Core.Tests", "Save", "Campioni", $"campaign.v{version}.json"));

    private static Campaign Read(string text)
    {
        var read = CampaignCodec.Read(text, SaveTestContent.Load());
        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        return read.Value;
    }

    [Fact]
    public void TheSchemaIsVersion21OrLater()
    {
        Assert.True(CampaignSchema.CurrentVersion >= 21, $"versione {CampaignSchema.CurrentVersion}");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(19)]
    [InlineData(20)]
    public void EveryCharacterOfAnOlderSave_IsInNoRun(int version)
    {
        var campaign = Read(SampleText(version));

        Assert.Equal(CampaignSchema.CurrentVersion, campaign.SchemaVersion);
        Assert.NotEmpty(campaign.Characters);
        Assert.All(campaign.Characters, character => Assert.Null(character.Run));
    }

    [Fact]
    public void TheMigration_GivesEveryCharacterNoRun_AndTouchesNothingElse()
    {
        var root = JsonNode.Parse(SampleText(20))!.AsObject();
        var before = root["characters"]![0]!.AsObject().Select(pair => pair.Key).ToList();

        new CampaignV20ToV21().Apply(root);

        var character = root["characters"]![0]!.AsObject();
        Assert.True(character.ContainsKey("run"));
        Assert.Null(character["run"]);
        Assert.Equal([.. before, "run"], character.Select(pair => pair.Key));
    }

    [Fact]
    public void TheRunOfAVersion21Save_IsRead()
    {
        var run = Assert.Single(Read(SampleText(21)).Characters).Run;

        Assert.Equal(new CampaignClassRun(new ClassId("warrior"), 2, 17, false), run);
    }

    [Fact]
    public void TheRun_IsWrittenAndReadBack_AndNoRunStaysNone()
    {
        var sample = Read(SampleText(21));
        var run = new CampaignClassRun(new ClassId("warrior"), 9, 90, true);

        var written = Assert.Single(Read(CampaignCodec.Write(sample with { Characters = [sample.Characters[0] with { Run = run }] })).Characters).Run;
        var none = Assert.Single(Read(CampaignCodec.Write(sample with { Characters = [sample.Characters[0] with { Run = null }] })).Characters).Run;

        Assert.Equal(run, written);
        Assert.Null(none);
    }

    [Theory]
    [InlineData("\"run\": { \"class\": \"necromancer\", \"floors\": 2, \"kills\": 17, \"boss\": false }")]
    [InlineData("\"run\": { \"class\": \"warrior\", \"floors\": -1, \"kills\": 17, \"boss\": false }")]
    [InlineData("\"run\": { \"class\": \"warrior\", \"floors\": 2, \"kills\": -3, \"boss\": false }")]
    [InlineData("\"run\": { \"class\": null, \"floors\": 2, \"kills\": 17, \"boss\": false }")]
    public void ABrokenRun_IsUnreadable(string run)
    {
        var text = SampleText(21).Replace(Run, run, StringComparison.Ordinal);
        Assert.NotEqual(SampleText(21), text);

        Assert.False(CampaignCodec.Read(text, SaveTestContent.Load()).IsSuccess);
    }
}
