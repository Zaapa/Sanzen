using Sanzen.Core.Data.Definitions.Dialogue;

namespace Sanzen.Core.Rules.Dialogue;

/// <summary><c>quest_ready</c> (SNZ-368): chi parla ha almeno un incarico della gilda pronto da consegnare.</summary>
public sealed class QuestReadyCondition : DialogueCondition<QuestReadyConditionDef>
{
    public override string TypeName => QuestReadyConditionDef.Name;

    protected override bool Holds(QuestReadyConditionDef condition, DialogueFacts facts) => facts.ReadyQuests > 0;
}
