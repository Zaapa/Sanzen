using Sanzen.Core.Data.Definitions.Dialogue;

namespace Sanzen.Core.Rules.Dialogue;

/// <summary>Chi giudica le condizioni del tipo <typeparamref name="TCondition"/>: la base comune, che controlla il tipo.</summary>
public abstract class DialogueCondition<TCondition> : IDialogueCondition
    where TCondition : DialogueConditionDef
{
    public abstract string TypeName { get; }

    public bool Holds(DialogueConditionDef condition, DialogueFacts facts)
    {
        ArgumentNullException.ThrowIfNull(facts);
        return condition is TCondition typed
            ? Holds(typed, facts)
            : throw new ArgumentException($"La condizione {condition?.TypeName} non è {TypeName}.", nameof(condition));
    }

    protected abstract bool Holds(TCondition condition, DialogueFacts facts);
}
