using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions.Dialogue;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Data.Registries;

namespace Sanzen.Core.Rules.Dialogue;

/// <summary>
/// Le regole dei dialoghi degli NPC (SNZ-308), le stesse per ogni NPC: da quale battuta si comincia, quali scelte si vedono, che cosa
/// fa una scelta e dove porta. Le condizioni le giudica <see cref="DialogueConditions"/> sui fatti di chi parla
/// (<see cref="DialogueFacts"/>). In gruppo la finestra la vede solo chi parla, e <see cref="Choose"/> lo chiama chi decide (l'ospite),
/// che rigiudica le condizioni coi fatti suoi: una scelta che non si vede più è un esito atteso, non un difetto.
/// </summary>
public sealed class DialogueRules
{
    private readonly Registry<DialogueId, DialogueDef> _dialogues;
    private readonly DialogueConditions _conditions;

    public DialogueRules(Registry<DialogueId, DialogueDef> dialogues, DialogueConditions conditions)
    {
        _dialogues = dialogues ?? throw new ArgumentNullException(nameof(dialogues));
        _conditions = conditions ?? throw new ArgumentNullException(nameof(conditions));
    }

    /// <summary>Se l'NPC <paramref name="npc"/> ha un dialogo.</summary>
    public bool Has(string npc) => npc is not null && _dialogues.TryGet(new DialogueId(npc), out _);

    /// <summary>L'inizio del dialogo dell'NPC <paramref name="npc"/>: la prima apertura che vale.</summary>
    public Result<DialogueView> Open(DialogueId npc, DialogueFacts facts)
    {
        if (!_dialogues.TryGet(npc, out var dialogue))
        {
            return Failure<DialogueView>(DialogueErrorCodes.NoDialogue, npc.Value);
        }

        // La validazione vuole l'ultima apertura senza condizioni: una vale sempre.
        var opening = dialogue!.Openings.First(candidate => _conditions.AllHold(candidate.Conditions, facts));
        return Show(dialogue, opening.Node, facts);
    }

    /// <summary>Il nodo <paramref name="node"/>, con le scelte che si vedono per <paramref name="facts"/>.</summary>
    public Result<DialogueView> Show(DialogueId npc, string node, DialogueFacts facts) =>
        _dialogues.TryGet(npc, out var dialogue)
            ? Show(dialogue!, node, facts)
            : Failure<DialogueView>(DialogueErrorCodes.NoDialogue, npc.Value);

    /// <summary>La scelta <paramref name="choice"/> nel nodo <paramref name="node"/>: i suoi effetti e il nodo che segue.</summary>
    public Result<DialogueStep> Choose(DialogueId npc, string node, string choice, DialogueFacts facts)
    {
        if (!_dialogues.TryGet(npc, out var dialogue))
        {
            return Failure<DialogueStep>(DialogueErrorCodes.NoDialogue, npc.Value);
        }

        if (dialogue!.NodeOf(node) is not { } at)
        {
            return Failure<DialogueStep>(DialogueErrorCodes.UnknownNode, $"{npc.Value}.{node}");
        }

        var chosen = at.Choices.FirstOrDefault(candidate => string.Equals(candidate.Id, choice, StringComparison.Ordinal));
        if (chosen is null || !_conditions.AllHold(chosen.Conditions, facts))
        {
            return Failure<DialogueStep>(DialogueErrorCodes.ChoiceUnavailable, $"{npc.Value}.{node}.{choice}");
        }

        if (chosen.Next is not { } next)
        {
            return Result<DialogueStep>.Success(new DialogueStep(chosen.Outcomes, null));
        }

        var shown = Show(dialogue, next, facts);
        return shown.IsSuccess
            ? Result<DialogueStep>.Success(new DialogueStep(chosen.Outcomes, shown.Value))
            : Result<DialogueStep>.Failure(shown.Errors);
    }

    private Result<DialogueView> Show(DialogueDef dialogue, string node, DialogueFacts facts)
    {
        var npc = dialogue.Id.Value;
        if (dialogue.NodeOf(node) is not { } at)
        {
            return Failure<DialogueView>(DialogueErrorCodes.UnknownNode, $"{npc}.{node}");
        }

        var choices = at.Choices
            .Where(choice => _conditions.AllHold(choice.Conditions, facts))
            .Select(choice => new DialogueOption(choice.Id, DialogueTextKeys.ChoiceKey(npc, at.Id, choice.Id)))
            .ToList();
        return Result<DialogueView>.Success(new DialogueView(dialogue.Id, at.Id, DialogueTextKeys.LineKey(npc, at.Id), choices, at.TurnInNext));
    }

    private static Result<T> Failure<T>(string code, string detail) => Result<T>.Failure([new Error(code, detail)]);
}
