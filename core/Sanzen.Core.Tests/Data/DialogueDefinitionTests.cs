using Sanzen.Core.Data.Definitions.Dialogue;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Data.Validation;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Data;

// SNZ-308: i dialoghi degli NPC sono voci di dialoghi.json, una per NPC, con aperture, nodi, scelte, condizioni ed effetti; la
// validazione all'avvio li controlla tutti insieme, e i testi si ricavano.
public class DialogueDefinitionTests
{
    private const string Dialogues = "dialoghi.json";

    [Fact]
    public void RealData_EveryMerchantSpeaks_AndTheDialoguesHaveNoErrors()
    {
        var result = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData));

        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
        var content = result.Value;
        Assert.Equal(
            content.Merchants.All.Select(merchant => merchant.Id.Value),
            content.Dialogues.All.Where(dialogue => !dialogue.AtMarker).Select(dialogue => dialogue.Id.Value));

        // Il negozio si apre da un dialogo vero, e almeno una scelta dipende dall'ora e una dal job.
        var choices = content.Dialogues.All.SelectMany(dialogue => dialogue.Nodes).SelectMany(node => node.Choices).ToList();
        Assert.Contains(choices, choice => choice.Outcomes.OfType<OpenShopEffectDef>().Any());
        Assert.Contains(choices, choice => choice.Conditions.OfType<JobConditionDef>().Any());
        Assert.Contains(content.Dialogues.All.SelectMany(dialogue => dialogue.Openings), opening => opening.Conditions.OfType<TimeOfDayConditionDef>().Any());
    }

    [Fact]
    public void ADialogueReadsOpeningsNodesChoicesConditionsAndEffects()
    {
        using var data = Data("""
            { "entries": [
              { "id": "test_smith",
                "openings": [ { "node": "night", "when": [ { "type": "time_of_day", "from": 20, "to": 6 } ] }, { "node": "hello" } ],
                "nodes": [
                  { "id": "hello", "choices": [
                    { "id": "shop", "effects": [ { "type": "open_shop" } ] },
                    { "id": "trade", "next": "night", "when": [ { "type": "job", "job": "test_job" }, { "type": "class", "class": "test_class" }, { "type": "race", "race": "test_race" } ] },
                    { "id": "bye" } ] },
                  { "id": "night", "choices": [ { "id": "bye" } ] } ] }
            ] }
            """);

        var result = ContentLoader.Load(data.Source);

        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
        var dialogue = result.Value.Dialogues.Get(new DialogueId("test_smith"));
        Assert.Equal(["night", "hello"], dialogue.Openings.Select(opening => opening.Node));
        Assert.Equal(new TimeOfDayConditionDef(20, 6), Assert.Single(dialogue.Openings[0].Conditions));
        Assert.Empty(dialogue.Openings[1].Conditions);
        var hello = dialogue.NodeOf("hello")!;
        Assert.IsType<OpenShopEffectDef>(Assert.Single(hello.Choices[0].Outcomes));
        Assert.Null(hello.Choices[0].Next);
        Assert.Equal("night", hello.Choices[1].Next);
        Assert.Equal(
            [new JobConditionDef(new JobId("test_job")), new ClassConditionDef(new ClassId("test_class")), new RaceConditionDef(new RaceId("test_race"))],
            hello.Choices[1].Conditions);
    }

    [Fact]
    public void AWrongDialogueIsAnErrorForEveryFault_WithFileEntryAndField()
    {
        using var data = Data("""
            { "entries": [
              { "id": "test_nobody", "openings": [ { "node": "hello" } ], "nodes": [ { "id": "hello", "choices": [ { "id": "bye" } ] } ] },
              { "id": "test_smith",
                "openings": [ { "node": "missing" }, { "node": "hello", "when": [ { "type": "time_of_day", "from": 24, "to": 24 } ] } ],
                "nodes": [
                  { "id": "hello", "choices": [
                    { "id": "Bad Id", "next": "nowhere" },
                    { "id": "trade", "when": [ { "type": "job", "job": "test_nojob" }, { "type": "class", "class": "test_noclass" }, { "type": "race", "race": "test_norace" } ] },
                    { "id": "trade" } ] },
                  { "id": "locked", "choices": [ { "id": "bye", "when": [ { "type": "job", "job": "test_job" } ] } ] },
                  { "id": "hello", "choices": [ { "id": "bye" } ] } ] }
            ] }
            """);

        var result = ContentLoader.Load(data.Source);

        var errors = result.Errors.OfType<ContentError>().Where(error => error.File == Dialogues).Select(error => $"{error.EntryId} {error.Field} {error.Code}").ToList();
        Assert.Equal(
            [
                "test_nobody id unknown_reference",
                "test_smith openings[0].node unknown_reference",
                "test_smith openings[1].when[0].from out_of_range",
                "test_smith openings[1].when[0].to out_of_range",
                "test_smith openings[1].when[0].to invalid_value",
                "test_smith openings[1].when invalid_value",
                "test_smith nodes[0].choices[0].id invalid_id",
                "test_smith nodes[0].choices[0].next unknown_reference",
                "test_smith nodes[0].choices[1].when[0].job unknown_reference",
                "test_smith nodes[0].choices[1].when[1].class unknown_reference",
                "test_smith nodes[0].choices[1].when[2].race unknown_reference",
                "test_smith nodes[0].choices[2].id duplicate_id",
                "test_smith nodes[1].choices invalid_value",
                "test_smith nodes[2].id duplicate_id",
                "test_smith nodes[1].id invalid_value",
            ],
            errors);
    }

    [Fact]
    public void AnUnknownConditionOrEffectType_OrAMissingField_IsNamed()
    {
        using var data = Data("""
            { "entries": [
              { "id": "test_smith", "openings": [ { "node": "hello", "when": [ { "type": "reputation", "min": 3 } ] } ],
                "nodes": [ { "id": "hello", "choices": [ { "id": "bye", "effects": [ { "type": "give_quest" } ] }, { "next": "hello" } ] } ] }
            ] }
            """);

        var result = ContentLoader.Load(data.Source);

        var errors = result.Errors.OfType<ContentError>().Where(error => error.File == Dialogues).Select(error => $"{error.Field} {error.Code}").ToList();
        Assert.Equal(
            [
                "openings[0].when[0].type invalid_value",
                "nodes[0].choices[0].effects[0].type invalid_value",
                "nodes[0].choices[1].id missing_field",
            ],
            errors);
    }

    [Fact]
    public void TheTextKeysOfADialogue_AreDerivedForEveryLineAndChoice()
    {
        using var data = Data("""
            { "entries": [
              { "id": "test_smith", "openings": [ { "node": "hello" } ],
                "nodes": [ { "id": "hello", "choices": [ { "id": "more", "next": "more" }, { "id": "bye" } ] }, { "id": "more", "choices": [ { "id": "bye" } ] } ] }
            ] }
            """);
        var content = ContentLoader.Load(data.Source).Value;

        var keys = ContentTextKeys.For(content).Where(key => key.Type == DialogueTextKeys.Type).Select(key => key.Key).ToList();

        Assert.Equal(
            ["dialogue.test_smith.hello", "dialogue.test_smith.hello.more", "dialogue.test_smith.hello.bye", "dialogue.test_smith.more", "dialogue.test_smith.more.bye"],
            keys);
    }

    private static TestDataDirectory Data(string dialogues) =>
        new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard)
            .Write("mercanti.json", """{ "entries": [ { "id": "test_smith" } ] }""")
            .Write("job.json", """{ "entries": [ { "id": "test_job" } ] }""")
            .Write("classi.json", """{ "entries": [ { "id": "test_class" } ] }""")
            .Write("razze.json", """{ "entries": [ { "id": "test_race" } ] }""")
            .Write(Dialogues, dialogues);
}
