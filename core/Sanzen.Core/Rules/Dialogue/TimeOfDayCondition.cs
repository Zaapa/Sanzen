using Sanzen.Core.Data.Definitions.Dialogue;

namespace Sanzen.Core.Rules.Dialogue;

/// <summary><c>time_of_day</c>: dall'ora <c>from</c> compresa a <c>to</c> esclusa, anche a cavallo della mezzanotte.</summary>
public sealed class TimeOfDayCondition : DialogueCondition<TimeOfDayConditionDef>
{
    public override string TypeName => TimeOfDayConditionDef.Name;

    protected override bool Holds(TimeOfDayConditionDef condition, DialogueFacts facts) =>
        condition.From < condition.To
            ? facts.Hour >= condition.From && facts.Hour < condition.To
            : facts.Hour >= condition.From || facts.Hour < condition.To;
}
