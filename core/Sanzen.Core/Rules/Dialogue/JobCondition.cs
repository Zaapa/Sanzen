using Sanzen.Core.Data.Definitions.Dialogue;

namespace Sanzen.Core.Rules.Dialogue;

/// <summary><c>job</c>: chi parla ha quel job.</summary>
public sealed class JobCondition : DialogueCondition<JobConditionDef>
{
    public override string TypeName => JobConditionDef.Name;

    protected override bool Holds(JobConditionDef condition, DialogueFacts facts) => condition.Job == facts.Job;
}
