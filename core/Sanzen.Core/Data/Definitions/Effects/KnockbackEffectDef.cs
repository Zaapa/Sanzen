using System.Globalization;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions.Effects;

/// <summary>
/// L'effetto <c>knockback</c> (SNZ-299): il colpo spinge via chi lo prende, di <see cref="Metres"/> metri in <see cref="Seconds"/> secondi, dritto
/// lontano da dove è partito. Come il danno, non spinge i compagni né chi schiva.
/// </summary>
/// <param name="Metres">Di quanto lo spinge, in metri: maggiore di 0 e al più <see cref="MostMetres"/>.</param>
/// <param name="Seconds">In quanto tempo, in secondi: maggiore di 0 e al più <see cref="MostSeconds"/>.</param>
/// <param name="LastPulse">In un'abilità a colpi, se spinge solo all'ultimo; se no a ognuno.</param>
public sealed record KnockbackEffectDef(double Metres, double Seconds, bool LastPulse = false) : EffectDef
{
    public const string Name = "knockback";

    /// <summary>Oltre, non è una spinta ma un volo.</summary>
    public const double MostMetres = 10;

    /// <summary>Oltre, non è una spinta ma una camminata.</summary>
    public const double MostSeconds = 2;

    public override string TypeName => Name;

    public override bool AppliesOn(int pulse, int pulses) => !LastPulse || pulse == pulses - 1;

    public override void Validate(ValidationScope scope, string field)
    {
        ArgumentNullException.ThrowIfNull(scope);
        if (!(Metres is > 0 and <= MostMetres))
        {
            scope.Report($"{field}.metres", ContentErrorCodes.OutOfRange, $"{Format(Metres)} ∉ (0, {Format(MostMetres)}]");
        }

        if (!(Seconds is > 0 and <= MostSeconds))
        {
            scope.Report($"{field}.seconds", ContentErrorCodes.OutOfRange, $"{Format(Seconds)} ∉ (0, {Format(MostSeconds)}]");
        }
    }

    private static string Format(double value) => value.ToString(CultureInfo.InvariantCulture);
}
