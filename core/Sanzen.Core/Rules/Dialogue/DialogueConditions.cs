using Sanzen.Core.Data.Definitions.Dialogue;

namespace Sanzen.Core.Rules.Dialogue;

/// <summary>
/// Il registro di chi giudica le condizioni dei dialoghi (SNZ-308), uno per tipo. <see cref="Standard"/> ha quelle che il gioco sa
/// giudicare oggi; una condizione nuova (la reputazione, i punti di classe, una missione della gilda) si registra lì.
/// </summary>
public sealed class DialogueConditions
{
    private readonly Dictionary<string, IDialogueCondition> _byType = new(StringComparer.Ordinal);

    /// <summary>I tipi registrati.</summary>
    public IReadOnlyCollection<string> Types => _byType.Keys;

    /// <summary>Un registro con chi giudica ogni condizione di oggi: ora del giorno, job, classe, razza, incarichi pronti (SNZ-368).</summary>
    public static DialogueConditions Standard() => new DialogueConditions()
        .Register(new TimeOfDayCondition())
        .Register(new JobCondition())
        .Register(new ClassCondition())
        .Register(new RaceCondition())
        .Register(new QuestReadyCondition());

    /// <summary>Aggiunge chi giudica un tipo: uno solo per tipo.</summary>
    public DialogueConditions Register(IDialogueCondition condition)
    {
        ArgumentNullException.ThrowIfNull(condition);
        if (!_byType.TryAdd(condition.TypeName, condition))
        {
            throw new InvalidOperationException($"La condizione {condition.TypeName} ha già chi la giudica.");
        }

        return this;
    }

    /// <summary>Se valgono tutte <paramref name="conditions"/>; un tipo senza chi lo giudica è un difetto.</summary>
    public bool AllHold(IReadOnlyList<DialogueConditionDef> conditions, DialogueFacts facts)
    {
        ArgumentNullException.ThrowIfNull(conditions);
        ArgumentNullException.ThrowIfNull(facts);
        foreach (var condition in conditions)
        {
            if (!_byType.TryGetValue(condition.TypeName, out var judge))
            {
                throw new InvalidOperationException($"Nessuno giudica la condizione {condition.TypeName}: va registrata in DialogueConditions.Standard.");
            }

            if (!judge.Holds(condition, facts))
            {
                return false;
            }
        }

        return true;
    }
}
