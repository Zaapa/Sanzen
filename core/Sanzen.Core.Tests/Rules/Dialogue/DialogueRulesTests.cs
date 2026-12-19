using System.Text.Json.Serialization;
using Sanzen.Core.Data.Definitions.Dialogue;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Rules.Dialogue;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.Dialogue;

// SNZ-308: un solo sistema di dialoghi per ogni NPC. L'apertura che vale dipende dall'ora, le scelte che si vedono dal job (e dalla
// classe, dalla razza); una scelta dice i suoi effetti e il nodo che segue, e chi decide rigiudica le condizioni.
public class DialogueRulesTests
{
    private static readonly DialogueId Smith = new("test_smith");
    private static readonly DialogueFacts Noon = new(12, new JobId("test_job"), new ClassId("test_class"), new RaceId("test_race"));

    [Fact]
    public void Open_TakesTheFirstOpeningThatHolds_AtNightAndByDay()
    {
        var rules = Rules();

        Assert.Equal("hello", rules.Open(Smith, Noon).Value.Node);
        Assert.Equal("night", rules.Open(Smith, Noon with { Hour = 23 }).Value.Node);
        Assert.Equal("night", rules.Open(Smith, Noon with { Hour = 5 }).Value.Node);
        Assert.Equal("hello", rules.Open(Smith, Noon with { Hour = 6 }).Value.Node);
        Assert.Equal("night", rules.Open(Smith, Noon with { Hour = 20 }).Value.Node);
    }

    [Fact]
    public void Open_ShowsTheLineKeyAndOnlyTheChoicesWhoseConditionsHold()
    {
        var rules = Rules();

        var withJob = rules.Open(Smith, Noon).Value;
        var withoutJob = rules.Open(Smith, Noon with { Job = new JobId("test_other") }).Value;

        Assert.Equal("dialogue.test_smith.hello", withJob.LineKey);
        Assert.Equal(Smith, withJob.Npc);
        Assert.Equal(["shop", "trade", "bye"], withJob.Choices.Select(choice => choice.Id));
        Assert.Equal("dialogue.test_smith.hello.trade", withJob.Choices[1].TextKey);
        Assert.Equal(["shop", "bye"], withoutJob.Choices.Select(choice => choice.Id));
        Assert.Equal(["shop", "bye"], rules.Open(Smith, Noon with { CharacterClass = new ClassId("test_other") }).Value.Choices.Select(choice => choice.Id));
        Assert.Equal(["shop", "bye"], rules.Open(Smith, Noon with { Race = new RaceId("test_other") }).Value.Choices.Select(choice => choice.Id));
    }

    [Fact]
    public void Choose_GivesTheEffectsAndTheNextNode_OrTheEnd()
    {
        var rules = Rules();

        var shop = rules.Choose(Smith, "hello", "shop", Noon).Value;
        var trade = rules.Choose(Smith, "hello", "trade", Noon).Value;
        var bye = rules.Choose(Smith, "hello", "bye", Noon).Value;

        Assert.IsType<OpenShopEffectDef>(Assert.Single(shop.Effects));
        Assert.Null(shop.Next);
        Assert.Empty(trade.Effects);
        Assert.Equal("trade", trade.Next!.Node);
        Assert.Equal(["back", "bye"], trade.Next.Choices.Select(choice => choice.Id));
        Assert.Null(bye.Next);
        Assert.Equal("hello", rules.Choose(Smith, "trade", "back", Noon).Value.Next!.Node);
    }

    [Fact]
    public void Choose_AChoiceThatDoesNotHoldForTheSpeaker_OrDoesNotExist_IsAnExpectedError()
    {
        var rules = Rules();

        Assert.Equal(DialogueErrorCodes.ChoiceUnavailable, rules.Choose(Smith, "hello", "trade", Noon with { Job = new JobId("test_other") }).Errors[0].Code);
        Assert.Equal(DialogueErrorCodes.ChoiceUnavailable, rules.Choose(Smith, "hello", "dance", Noon).Errors[0].Code);
        Assert.Equal(DialogueErrorCodes.UnknownNode, rules.Choose(Smith, "nowhere", "bye", Noon).Errors[0].Code);
        Assert.Equal(DialogueErrorCodes.NoDialogue, rules.Choose(new DialogueId("test_mute"), "hello", "bye", Noon).Errors[0].Code);
        Assert.Equal(DialogueErrorCodes.NoDialogue, rules.Open(new DialogueId("test_mute"), Noon).Errors[0].Code);
        Assert.Equal(DialogueErrorCodes.UnknownNode, rules.Show(Smith, "nowhere", Noon).Errors[0].Code);
    }

    [Fact]
    public void Has_SaysWhichNpcSpeaks()
    {
        var rules = Rules();

        Assert.True(rules.Has("test_smith"));
        Assert.False(rules.Has("test_mute"));
    }

    [Fact]
    public void Standard_JudgesEveryConditionTypeOfTheData()
    {
        var types = typeof(DialogueConditionDef).GetCustomAttributes(typeof(JsonDerivedTypeAttribute), false)
            .Cast<JsonDerivedTypeAttribute>().Select(attribute => (string)attribute.TypeDiscriminator!).Order(StringComparer.Ordinal);

        Assert.Equal(types, DialogueConditions.Standard().Types.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Register_ATypeTwice_IsADefect_AndAnUnjudgedType_TooAtEvaluation()
    {
        var conditions = new DialogueConditions().Register(new JobCondition());

        Assert.Throws<InvalidOperationException>(() => conditions.Register(new JobCondition()));
        Assert.Throws<InvalidOperationException>(() => conditions.AllHold([new TimeOfDayConditionDef(1, 2)], Noon));
        Assert.True(conditions.AllHold([], Noon));
        Assert.True(conditions.AllHold([new JobConditionDef(new JobId("test_job"))], Noon));
    }

    private static DialogueRules Rules()
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard)
            .Write("mercanti.json", """{ "entries": [ { "id": "test_smith" } ] }""")
            .Write("job.json", """{ "entries": [ { "id": "test_job" } ] }""")
            .Write("classi.json", """{ "entries": [ { "id": "test_class" } ] }""")
            .Write("razze.json", """{ "entries": [ { "id": "test_race" } ] }""")
            .Write("dialoghi.json", """
                { "entries": [
                  { "id": "test_smith",
                    "openings": [ { "node": "night", "when": [ { "type": "time_of_day", "from": 20, "to": 6 } ] }, { "node": "hello" } ],
                    "nodes": [
                      { "id": "hello", "choices": [
                        { "id": "shop", "effects": [ { "type": "open_shop" } ] },
                        { "id": "trade", "next": "trade", "when": [ { "type": "job", "job": "test_job" }, { "type": "class", "class": "test_class" }, { "type": "race", "race": "test_race" } ] },
                        { "id": "bye" } ] },
                      { "id": "trade", "choices": [ { "id": "back", "next": "hello" }, { "id": "bye" } ] },
                      { "id": "night", "choices": [ { "id": "bye" } ] } ] }
                ] }
                """);
        var loaded = ContentLoader.Load(data.Source);
        Assert.True(loaded.IsSuccess, string.Join("\n", loaded.Errors));
        return new DialogueRules(loaded.Value.Dialogues, DialogueConditions.Standard());
    }
}
