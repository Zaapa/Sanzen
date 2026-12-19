using System.Text.Json.Nodes;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Save;
using Sanzen.Core.Save.Migrations;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Save;

/// <summary>
/// La configurazione della classe nel salvataggio (SNZ-351, versione 22): per classe, le abilità scelte per i posti della run, coi posti vuoti;
/// una classe senza scelta non ne ha (<c>null</c>), come quelle di una partita di prima. Più posti di quelli dei comandi non si leggono.
/// </summary>
public class ClassLoadoutSaveTests
{
    private const string Standing = "{ \"class\": \"warrior\", \"points\": 2, \"unlocked\": [ { \"node\": \"tough_skin\", \"cost\": 1 } ] }";

    private static string SampleText(int version) =>
        File.ReadAllText(Path.Combine(RepositoryPaths.Root, "core", "Sanzen.Core.Tests", "Save", "Campioni", $"campaign.v{version}.json"));

    private static Campaign Read(string text)
    {
        var read = CampaignCodec.Read(text, SaveTestContent.Load());
        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        return read.Value;
    }

    [Fact]
    public void TheSchemaIsVersion22OrLater()
    {
        Assert.True(CampaignSchema.CurrentVersion >= 22, $"versione {CampaignSchema.CurrentVersion}");
    }

    [Fact]
    public void TheClassesOfAnOlderSave_HaveNoChoice()
    {
        var standing = Assert.Single(Assert.Single(Read(SampleText(21)).Characters).Classes!);

        Assert.Null(standing.Slots);
    }

    [Fact]
    public void TheMigration_GivesEveryClassNoChoice_AndTouchesNothingElse()
    {
        var root = JsonNode.Parse(SampleText(21))!.AsObject();
        var before = root["characters"]![0]!["classes"]![0]!.AsObject().Select(pair => pair.Key).ToList();

        new CampaignV21ToV22().Apply(root);

        var standing = root["characters"]![0]!["classes"]![0]!.AsObject();
        Assert.True(standing.ContainsKey("slots"));
        Assert.Null(standing["slots"]);
        Assert.Equal([.. before, "slots"], standing.Select(pair => pair.Key));
    }

    [Fact]
    public void TheChoiceOfAVersion22Save_IsRead()
    {
        var standing = Assert.Single(Assert.Single(Read(SampleText(22)).Characters).Classes!);

        Assert.Equal([null, new AbilityId("whirlwind"), null, null], standing.Slots!);
    }

    [Fact]
    public void TheChoice_IsWrittenAndReadBack_WithItsEmptySlots()
    {
        var sample = Read(SampleText(21));
        var character = sample.Characters[0];
        var slots = new AbilityId?[] { null, new AbilityId("whirlwind"), null, new AbilityId("guardian_leap") };
        var chosen = character with { Classes = [character.Classes![0] with { Slots = slots }] };

        var read = Assert.Single(Read(CampaignCodec.Write(sample with { Characters = [chosen] })).Characters).Classes![0].Slots;

        Assert.Equal(slots, read);
    }

    [Fact]
    public void MoreSlotsThanTheCommands_AreUnreadable()
    {
        const string TooMany = "{ \"class\": \"warrior\", \"points\": 2, \"unlocked\": [ { \"node\": \"tough_skin\", \"cost\": 1 } ], \"slots\": [null, null, null, null, \"whirlwind\"] }";
        var text = SampleText(21).Replace(Standing, TooMany, StringComparison.Ordinal)
            .Replace("\"schemaVersion\": 21", "\"schemaVersion\": 22", StringComparison.Ordinal);
        Assert.NotEqual(SampleText(21), text);

        Assert.False(CampaignCodec.Read(text, SaveTestContent.Load()).IsSuccess);
    }
}
