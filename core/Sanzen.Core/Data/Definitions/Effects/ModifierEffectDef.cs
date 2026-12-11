using System.Globalization;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions.Effects;

/// <summary>
/// L'effetto <c>modifier</c>: un modificatore a tempo sulla statistica <see cref="Stat"/> del bersaglio,
/// che si toglie da solo dopo <see cref="DurationSeconds"/> (gli effetti attivi, E-2).
/// </summary>
/// <param name="Stat">La statistica che cambia.</param>
/// <param name="Kind">Se si somma alla base o al moltiplicatore.</param>
/// <param name="Value">Il valore, un numero finito.</param>
/// <param name="DurationSeconds">Quanto dura, in secondi; maggiore di 0.</param>
public sealed record ModifierEffectDef(StatId Stat, ModifierKind Kind, double Value, double DurationSeconds) : EffectDef
{
    public const string Name = "modifier";

    public override string TypeName => Name;

    public override void Validate(ValidationScope scope, string field)
    {
        ArgumentNullException.ThrowIfNull(scope);
        if (!double.IsFinite(Value))
        {
            scope.Report($"{field}.value", ContentErrorCodes.OutOfRange, $"{Value.ToString(CultureInfo.InvariantCulture)} non è un numero finito");
        }

        if (!(double.IsFinite(DurationSeconds) && DurationSeconds > 0))
        {
            scope.Report($"{field}.durationSeconds", ContentErrorCodes.OutOfRange, $"{DurationSeconds.ToString(CultureInfo.InvariantCulture)} ∉ (0, ∞)");
        }
    }
}
