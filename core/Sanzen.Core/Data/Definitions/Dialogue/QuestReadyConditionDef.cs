using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions.Dialogue;

/// <summary>La condizione <c>quest_ready</c> (SNZ-368): vale se chi parla ha almeno un incarico della gilda pronto da consegnare.</summary>
public sealed record QuestReadyConditionDef : DialogueConditionDef
{
    public const string Name = "quest_ready";

    public override string TypeName => Name;

    public override void Validate(ValidationScope scope, string field) => ArgumentNullException.ThrowIfNull(scope);
}
