using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions.Dialogue;

/// <summary>La condizione <c>job</c>: vale se chi parla ha il job <see cref="Job"/>, da <c>job.json</c>.</summary>
public sealed record JobConditionDef(JobId Job) : DialogueConditionDef
{
    public const string Name = "job";

    public override string TypeName => Name;

    public override void Validate(ValidationScope scope, string field)
    {
        ArgumentNullException.ThrowIfNull(scope);
        scope.RequireReference(Job, $"{field}.job");
    }
}
