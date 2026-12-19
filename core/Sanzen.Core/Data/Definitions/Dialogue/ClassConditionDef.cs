using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions.Dialogue;

/// <summary>La condizione <c>class</c>: vale se chi parla è della classe <see cref="Class"/>, da <c>classi.json</c>.</summary>
public sealed record ClassConditionDef(ClassId Class) : DialogueConditionDef
{
    public const string Name = "class";

    public override string TypeName => Name;

    public override void Validate(ValidationScope scope, string field)
    {
        ArgumentNullException.ThrowIfNull(scope);
        scope.RequireReference(Class, $"{field}.class");
    }
}
