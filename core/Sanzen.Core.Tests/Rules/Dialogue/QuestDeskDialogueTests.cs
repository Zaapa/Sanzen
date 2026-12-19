using Sanzen.Core.Data.Definitions.Dialogue;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Rules.Dialogue;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.Dialogue;

// SNZ-368 (la persona, 19/12/2026: «per consegnare la quest dobbiamo parlare con l'npc al bancone della gilda»): la consegna è un dialogo con
// la segretaria. La condizione quest_ready vale con almeno un incarico pronto; un nodo con turnInNext elenca gli incarichi pronti come scelte, e
// chi ne sceglie uno va al nodo che ringrazia. Un dialogo detto da un marcatore (atMarker) non è di un mercante.
public class QuestDeskDialogueTests
{
    private static readonly DialogueId Clerk = new("test_clerk");
    private static readonly DialogueFacts Noon = new(12, new JobId("test_job"), new ClassId("test_class"), new RaceId("test_race"));

    private const string ClerkDialogue = """
        { "entries": [
          { "id": "test_clerk", "atMarker": true,
            "openings": [ { "node": "ready", "when": [ { "type": "quest_ready" } ] }, { "node": "greeting" } ],
            "nodes": [
              { "id": "ready", "turnInNext": "thanks", "choices": [ { "id": "bye" } ] },
              { "id": "greeting", "choices": [ { "id": "bye" } ] },
              { "id": "thanks", "choices": [ { "id": "more", "next": "ready", "when": [ { "type": "quest_ready" } ] }, { "id": "bye" } ] } ] }
        ] }
        """;

    [Fact]
    public void WithAQuestReady_TheClerkOpensOnTheTurnIns_ElseShortly()
    {
        var rules = Rules(ClerkDialogue);

        var ready = rules.Open(Clerk, Noon with { ReadyQuests = 1 }).Value;
        var nothing = rules.Open(Clerk, Noon).Value;

        Assert.Equal(("ready", "thanks"), (ready.Node, ready.TurnInNext));
        Assert.Equal(("greeting", (string?)null), (nothing.Node, nothing.TurnInNext));
    }

    [Fact]
    public void AfterTheThanks_AnotherTurnIn_OnlyIfOneIsStillReady()
    {
        var rules = Rules(ClerkDialogue);

        Assert.Equal(["more", "bye"], rules.Show(Clerk, "thanks", Noon with { ReadyQuests = 2 }).Value.Choices.Select(choice => choice.Id));
        Assert.Equal(["bye"], rules.Show(Clerk, "thanks", Noon).Value.Choices.Select(choice => choice.Id));
    }

    [Fact]
    public void ATurnInNextThatIsNotANode_IsAnError()
    {
        using var data = Data(ClerkDialogue.Replace("\"turnInNext\": \"thanks\"", "\"turnInNext\": \"nowhere\"", StringComparison.Ordinal));
        var result = ContentLoader.Load(data.Source);

        Assert.Contains(result.Errors.OfType<Sanzen.Core.Data.Validation.ContentError>(), error => error.Field.Contains("turnInNext", StringComparison.Ordinal));
    }

    [Fact]
    public void RealData_TheGuildClerk_TalksFromTheDesk()
    {
        var content = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData)).Value;
        var rules = new DialogueRules(content.Dialogues, DialogueConditions.Standard());

        var clerk = content.Dialogues.All.Single(dialogue => dialogue.AtMarker);
        Assert.NotNull(rules.Open(clerk.Id, Noon with { ReadyQuests = 1 }).Value.TurnInNext);
        Assert.Null(rules.Open(clerk.Id, Noon).Value.TurnInNext);
    }

    private static DialogueRules Rules(string dialogues)
    {
        using var data = Data(dialogues);
        var result = ContentLoader.Load(data.Source);
        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
        return new DialogueRules(result.Value.Dialogues, DialogueConditions.Standard());
    }

    private static TestDataDirectory Data(string dialogues) =>
        new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard)
            .Write("job.json", """{ "entries": [ { "id": "test_job" } ] }""")
            .Write("classi.json", """{ "entries": [ { "id": "test_class" } ] }""")
            .Write("razze.json", """{ "entries": [ { "id": "test_race" } ] }""")
            .Write("dialoghi.json", dialogues);
}
