using Sanzen.Core.Data.Definitions.Dialogue;

namespace Sanzen.Core.Rules.Dialogue;

/// <summary><c>class</c>: chi parla è di quella classe.</summary>
public sealed class ClassCondition : DialogueCondition<ClassConditionDef>
{
    public override string TypeName => ClassConditionDef.Name;

    protected override bool Holds(ClassConditionDef condition, DialogueFacts facts) => condition.Class == facts.CharacterClass;
}
