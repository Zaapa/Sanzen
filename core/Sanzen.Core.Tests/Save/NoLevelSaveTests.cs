using System.Text.Json.Nodes;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Save;
using Sanzen.Core.Save.Migrations;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Save;

/// <summary>
/// Livello ed esperienza escono dal salvataggio (SNZ-348, ND-05, versione 23; D-96, PA-37 b): in una partita di prima ogni livello oltre il
/// primo diventa 1 punto della classe che il personaggio aveva, accanto ai punti che quella classe aveva già; le abilità che aveva restano
/// sbloccate, cioè i nodi dell'albero della sua classe che sbloccano un'abilità dei suoi posti diventano sbloccati. Prova sui file campione.
/// </summary>
public class NoLevelSaveTests
{
    private static readonly ClassId Warrior = new("warrior");

    private static string SampleText(int version) =>
        File.ReadAllText(Path.Combine(RepositoryPaths.Root, "core", "Sanzen.Core.Tests", "Save", "Campioni", $"campaign.v{version}.json"));

    private static Campaign Read(string text)
    {
        var read = CampaignCodec.Read(text, SaveTestContent.Load());
        Assert.True(read.IsSuccess, string.Join("; ", read.Errors));
        return read.Value;
    }

    private static CampaignClassStanding WarriorOf(Campaign campaign) =>
        Assert.Single(Assert.Single(campaign.Characters).Classes!, standing => standing.Class == Warrior);

    [Fact]
    public void TheSchemaIsVersion23OrLater()
    {
        Assert.True(CampaignSchema.CurrentVersion >= 23, $"versione {CampaignSchema.CurrentVersion}");
    }

    // Il campione 21: livello 3, 2 punti del guerriero e il nodo tough_skin. Dopo: 2 + (3 - 1) = 4 punti, tough_skin e il nodo dell'abilità.
    [Fact]
    public void TheLevelsOfAVersion21Save_BecomePointsOfItsClass_AndItsAbilitiesStayUnlocked()
    {
        var warrior = WarriorOf(Read(SampleText(21)));

        Assert.Equal(4, warrior.Points);
        Assert.Equal(["tough_skin", "warrior_leap"], warrior.Unlocked.Select(node => node.Node.Value));
    }

    // Il campione 1 non aveva livello: la migrazione alla 2 gli dà il livello 1, che non vale punti; l'abilità resta comunque sbloccata.
    [Fact]
    public void ALevel1Character_GetsNoPoints_ButKeepsItsAbilities()
    {
        var warrior = WarriorOf(Read(SampleText(1)));

        Assert.Equal(0, warrior.Points);
        Assert.Equal(["warrior_leap"], warrior.Unlocked.Select(node => node.Node.Value));
    }

    // La migrazione da sola, senza i dati: la classe che non aveva punti né nodi ne riceve una, coi punti dei livelli; nessun nodo.
    [Fact]
    public void TheMigrationWithoutData_GivesTheLevelsToTheClass_EvenWithoutAStandingBefore()
    {
        var root = JsonNode.Parse(SampleText(22))!.AsObject();
        root["characters"]![0]!["classes"] = new JsonArray();

        new CampaignV22ToV23().Apply(root);

        var character = root["characters"]![0]!.AsObject();
        Assert.False(character.ContainsKey("level"));
        Assert.False(character.ContainsKey("experience"));
        var standing = Assert.Single(character["classes"]!.AsArray())!.AsObject();
        Assert.Equal(("warrior", 2, 0), (standing["class"]!.GetValue<string>(), standing["points"]!.GetValue<int>(), standing["unlocked"]!.AsArray().Count));
        Assert.True(standing.TryGetPropertyValue("slots", out var slots) && slots is null);
    }

    [Fact]
    public void AVersion21SaveWithALevelUnder1_IsUnreadable()
    {
        var text = SampleText(21).Replace("\"level\": 3,", "\"level\": 0,", StringComparison.Ordinal);
        Assert.NotEqual(SampleText(21), text);

        Assert.False(CampaignCodec.Read(text, SaveTestContent.Load()).IsSuccess);
    }

    [Fact]
    public void TheWrittenSave_HasNoLevelNorExperience()
    {
        var written = JsonNode.Parse(CampaignCodec.Write(Read(SampleText(21))))!["characters"]![0]!.AsObject();

        Assert.False(written.ContainsKey("level"));
        Assert.False(written.ContainsKey("experience"));
    }
}
