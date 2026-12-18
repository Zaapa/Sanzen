using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions.Dialogue;

/// <summary>La condizione <c>race</c>: vale se chi parla è della razza <see cref="Race"/>, da <c>razze.json</c>.</summary>
public sealed record RaceConditionDef(RaceId Race) : DialogueConditionDef
{
    public const string Name = "race";

    public override string TypeName => Name;

    public override void Validate(ValidationScope scope, string field)
    {
        ArgumentNullException.ThrowIfNull(scope);
        scope.RequireReference(Race, $"{field}.race");
    }
}
