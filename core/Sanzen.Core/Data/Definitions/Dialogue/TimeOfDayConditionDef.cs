using System.Globalization;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions.Dialogue;

/// <summary>
/// La condizione <c>time_of_day</c>: vale dall'ora <see cref="From"/> compresa all'ora <see cref="To"/> esclusa, anche a cavallo
/// della mezzanotte (<c>from</c> 20 e <c>to</c> 6 è la notte).
/// </summary>
/// <param name="From">L'ora in cui comincia, da 0 a 23.</param>
/// <param name="To">L'ora in cui finisce, da 0 a 23, diversa da <paramref name="From"/>.</param>
public sealed record TimeOfDayConditionDef(int From, int To) : DialogueConditionDef
{
    public const string Name = "time_of_day";

    private const int HoursPerDay = 24;

    public override string TypeName => Name;

    public override void Validate(ValidationScope scope, string field)
    {
        ArgumentNullException.ThrowIfNull(scope);
        CheckHour(scope, $"{field}.from", From);
        CheckHour(scope, $"{field}.to", To);
        if (From == To)
        {
            scope.Report($"{field}.to", ContentErrorCodes.InvalidValue, $"to = from = {To.ToString(CultureInfo.InvariantCulture)}");
        }
    }

    private static void CheckHour(ValidationScope scope, string field, int hour)
    {
        if (hour is < 0 or >= HoursPerDay)
        {
            scope.Report(field, ContentErrorCodes.OutOfRange, $"{hour.ToString(CultureInfo.InvariantCulture)} ∉ [0, 23]");
        }
    }
}
