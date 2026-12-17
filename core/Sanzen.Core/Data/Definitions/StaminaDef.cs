using System.Globalization;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// La stamina di una classe (SNZ-246, <c>stamina</c> in <c>classi.json</c>): la spendono gli attacchi, ognuno quanto dice il suo
/// <see cref="AbilityDef.StaminaCost"/>, e lo scudo, a ogni colpo parato (<see cref="GuardDef.StaminaPerBlock"/>). Le regole stanno in
/// <see cref="Rules.Combat.StaminaPool"/>. Una classe senza questa voce non ha stamina, e i suoi attacchi non costano niente (E-1).
/// </summary>
/// <param name="Max">La stamina piena; maggiore di 0.</param>
/// <param name="PerSecond">Quanta ne torna ogni secondo (non a scudo alzato); 0 o più.</param>
public sealed record StaminaDef(double Max, double PerSecond)
{
    /// <summary>Il tetto dei numeri della stamina, anche del costo di un'abilità.</summary>
    public const double Most = 10000;

    internal void Validate(ValidationScope scope, string field)
    {
        if (!(Max is > 0 and <= Most))
        {
            scope.Report($"{field}.max", ContentErrorCodes.OutOfRange, $"{Max.ToString(CultureInfo.InvariantCulture)} ∉ (0, 10000]");
        }

        if (!(PerSecond is >= 0 and <= Most))
        {
            scope.Report($"{field}.perSecond", ContentErrorCodes.OutOfRange, $"{PerSecond.ToString(CultureInfo.InvariantCulture)} ∉ [0, 10000]");
        }
    }
}
