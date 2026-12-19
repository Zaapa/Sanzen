using Sanzen.Core.Data.Definitions.Dialogue;

namespace Sanzen.Core.Rules.Dialogue;

/// <summary><c>race</c>: chi parla è di quella razza.</summary>
public sealed class RaceCondition : DialogueCondition<RaceConditionDef>
{
    public override string TypeName => RaceConditionDef.Name;

    protected override bool Holds(RaceConditionDef condition, DialogueFacts facts) => condition.Race == facts.Race;
}
