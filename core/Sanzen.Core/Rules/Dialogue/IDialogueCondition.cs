using Sanzen.Core.Data.Definitions.Dialogue;

namespace Sanzen.Core.Rules.Dialogue;

/// <summary>Chi giudica un tipo di condizione dei dialoghi (SNZ-308), registrato col suo nome in <see cref="DialogueConditions"/>.</summary>
public interface IDialogueCondition
{
    /// <summary>Il tipo che giudica: il <c>type</c> della condizione nei dati.</summary>
    string TypeName { get; }

    /// <summary>Se <paramref name="condition"/>, che è del suo tipo, vale per <paramref name="facts"/>.</summary>
    bool Holds(DialogueConditionDef condition, DialogueFacts facts);
}
