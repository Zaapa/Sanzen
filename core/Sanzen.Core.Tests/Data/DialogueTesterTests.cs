using Sanzen.Core.Data.Definitions.Dialogue;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Validation;
using Sanzen.Core.Rules.Dialogue;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Data;

// SNZ-308, le prove del tester: dialoghi.json scritto male in modi che le prove del developer non toccano (campi che mancano, nodi
// che si raggiungono solo fra loro, riferimenti vuoti, voci doppie, il tipo non in testa) è un errore col suo percorso, mai
// un'eccezione all'avvio; e le regole con le condizioni false o ai bordi dell'ora rifiutano, senza effetti.
public class DialogueTesterTests
{
    private const string Dialogues = "dialoghi.json";
    private static readonly DialogueId Smith = new("test_smith");
    private static readonly DialogueFacts Noon = new(12, new JobId("test_job"), new ClassId("test_class"), new RaceId("test_race"));

    [Fact]
    public void ANodeWithoutChoices_OrADialogueWithoutOpeningsOrNodes_IsAMissingField_NotACrash()
    {
        var errors = ErrorsOf("""
            { "entries": [
              { "id": "test_smith", "openings": [ { "node": "hello" } ], "nodes": [ { "id": "hello" } ] },
              { "id": "test_baker", "nodes": [ { "id": "hello", "choices": [ { "id": "bye" } ] } ] },
              { "id": "test_miller", "openings": [ { "node": "hello" } ] }
            ] }
            """);

        Assert.Contains("test_smith nodes[0].choices missing_field", errors);
        Assert.Contains("test_baker openings missing_field", errors);
        Assert.Contains("test_miller nodes missing_field", errors);
    }

    [Fact]
    public void NodesThatReachOnlyEachOther_OrOnlyThemselves_AreUnreachable()
    {
        var errors = ErrorsOf("""
            { "entries": [
              { "id": "test_smith", "openings": [ { "node": "hello" } ],
                "nodes": [
                  { "id": "hello", "choices": [ { "id": "bye" } ] },
                  { "id": "ping", "choices": [ { "id": "go", "next": "pong" }, { "id": "bye" } ] },
                  { "id": "pong", "choices": [ { "id": "go", "next": "ping" }, { "id": "bye" } ] },
                  { "id": "echo", "choices": [ { "id": "again", "next": "echo" }, { "id": "bye" } ] } ] }
            ] }
            """);

        Assert.Equal(
            ["test_smith nodes[1].id invalid_value", "test_smith nodes[2].id invalid_value", "test_smith nodes[3].id invalid_value"],
            errors);
    }

    [Fact]
    public void AnEmptyNext_OrAnEmptyOpeningNode_IsAnError()
    {
        var errors = ErrorsOf("""
            { "entries": [
              { "id": "test_smith", "openings": [ { "node": "" }, { "node": "hello" } ],
                "nodes": [ { "id": "hello", "choices": [ { "id": "go", "next": "" }, { "id": "bye" } ] } ] }
            ] }
            """);

        Assert.Contains("test_smith openings[0].node unknown_reference", errors);
        Assert.Contains("test_smith nodes[0].choices[0].next unknown_reference", errors);
    }

    [Fact]
    public void TwoDialoguesForTheSameNpc_AreADuplicate()
    {
        var errors = ErrorsOf("""
            { "entries": [
              { "id": "test_smith", "openings": [ { "node": "hello" } ], "nodes": [ { "id": "hello", "choices": [ { "id": "bye" } ] } ] },
              { "id": "test_smith", "openings": [ { "node": "hello" } ], "nodes": [ { "id": "hello", "choices": [ { "id": "bye" } ] } ] }
            ] }
            """);

        Assert.Contains(errors, error => error.EndsWith("duplicate_id", StringComparison.Ordinal));
    }

    [Fact]
    public void AnEmptyWhen_CountsAsNoCondition_AndTheLastOpeningCanHaveIt()
    {
        using var data = Data("""
            { "entries": [
              { "id": "test_smith", "openings": [ { "node": "hello", "when": [] } ],
                "nodes": [ { "id": "hello", "choices": [ { "id": "bye", "when": [] } ] } ] }
            ] }
            """);

        var result = ContentLoader.Load(data.Source);

        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
    }

    [Fact]
    public void HoursOutOfTheDay_AreOutOfRange_AndTheNightAcrossMidnightIsValid()
    {
        var errors = ErrorsOf("""
            { "entries": [
              { "id": "test_smith",
                "openings": [ { "node": "hello", "when": [ { "type": "time_of_day", "from": -1, "to": 6 } ] },
                              { "node": "hello", "when": [ { "type": "time_of_day", "from": 23, "to": 0 } ] },
                              { "node": "hello" } ],
                "nodes": [ { "id": "hello", "choices": [ { "id": "bye" } ] } ] }
            ] }
            """);

        Assert.Equal(["test_smith openings[0].when[0].from out_of_range"], errors);
    }

    [Fact]
    public void TheTypeWrittenAfterTheOtherFields_IsNamedOrRead_NeverACrash()
    {
        using var data = Data("""
            { "entries": [
              { "id": "test_smith", "openings": [ { "node": "hello" } ],
                "nodes": [ { "id": "hello", "choices": [ { "id": "go", "when": [ { "job": "test_job", "type": "job" } ] }, { "id": "bye" } ] } ] }
            ] }
            """);

        var result = ContentLoader.Load(data.Source);

        if (!result.IsSuccess)
        {
            Assert.All(result.Errors, error => Assert.Equal(Dialogues, Assert.IsType<ContentError>(error).File));
        }
    }

    [Fact]
    public void AConditionTypeThatIsNotAString_IsNamed()
    {
        var errors = ErrorsOf("""
            { "entries": [
              { "id": "test_smith", "openings": [ { "node": "hello" } ],
                "nodes": [ { "id": "hello", "choices": [ { "id": "go", "when": [ { "type": 5 } ] }, { "id": "bye" } ] } ] }
            ] }
            """);

        Assert.NotEmpty(errors);
        Assert.All(errors, error => Assert.StartsWith("test_smith nodes[0].choices[0].when[0]", error, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(22, false)]
    [InlineData(23, true)]
    [InlineData(0, false)]
    public void TheHourFrom23To0_HoldsOnlyAt23(int hour, bool late)
    {
        var rules = Rules();

        Assert.Equal(late ? "late" : "hello", rules.Open(Smith, Noon with { Hour = hour }).Value.Node);
    }

    [Fact]
    public void AChoiceWhoseConditionIsFalse_IsHidden_AndChoosingItAnywayGivesNoEffectsAndNoNode()
    {
        var rules = Rules();
        var stranger = Noon with { Job = new JobId("test_other") };

        Assert.Equal(["bye"], rules.Open(Smith, stranger).Value.Choices.Select(choice => choice.Id));
        var refused = rules.Choose(Smith, "hello", "shop", stranger);
        Assert.False(refused.IsSuccess);
        Assert.Equal(DialogueErrorCodes.ChoiceUnavailable, Assert.Single(refused.Errors).Code);

        // Il nodo «late» si vede solo alle 23: sceglierci dentro a mezzogiorno vale ancora (il nodo esiste), con le sue scelte.
        Assert.Null(rules.Choose(Smith, "late", "bye", Noon).Value.Next);
        Assert.Equal(DialogueErrorCodes.ChoiceUnavailable, rules.Choose(Smith, "hello", null!, Noon).Errors[0].Code);
        Assert.Equal(DialogueErrorCodes.ChoiceUnavailable, rules.Choose(Smith, "hello", "SHOP", Noon).Errors[0].Code);
    }

    private static DialogueRules Rules()
    {
        using var data = Data("""
            { "entries": [
              { "id": "test_smith",
                "openings": [ { "node": "late", "when": [ { "type": "time_of_day", "from": 23, "to": 0 } ] }, { "node": "hello" } ],
                "nodes": [
                  { "id": "hello", "choices": [
                    { "id": "shop", "effects": [ { "type": "open_shop" } ], "when": [ { "type": "job", "job": "test_job" } ] },
                    { "id": "bye" } ] },
                  { "id": "late", "choices": [ { "id": "bye" } ] } ] }
            ] }
            """);
        var loaded = ContentLoader.Load(data.Source);
        Assert.True(loaded.IsSuccess, string.Join("\n", loaded.Errors));
        return new DialogueRules(loaded.Value.Dialogues, DialogueConditions.Standard());
    }

    private static List<string> ErrorsOf(string dialogues)
    {
        using var data = Data(dialogues);
        var result = ContentLoader.Load(data.Source);
        return [.. result.Errors.OfType<ContentError>().Where(error => error.File == Dialogues).Select(error => $"{error.EntryId} {error.Field} {error.Code}")];
    }

    private static TestDataDirectory Data(string dialogues) =>
        new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard)
            .Write("mercanti.json", """{ "entries": [ { "id": "test_smith" }, { "id": "test_baker" }, { "id": "test_miller" } ] }""")
            .Write("job.json", """{ "entries": [ { "id": "test_job" } ] }""")
            .Write("classi.json", """{ "entries": [ { "id": "test_class" } ] }""")
            .Write("razze.json", """{ "entries": [ { "id": "test_race" } ] }""")
            .Write(Dialogues, dialogues);
}
