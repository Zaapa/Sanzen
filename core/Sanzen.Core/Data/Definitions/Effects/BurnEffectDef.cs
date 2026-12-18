using System.Globalization;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions.Effects;

/// <summary>
/// L'effetto <c>burn</c> (SNZ-301, la freccia di fuoco, docs/ABILITA_CLASSE.md §4): chi lo prende è in fiamme per <see cref="Seconds"/> secondi (lo stato
/// di <see cref="Rules.Combat.CombatStatuses.Burn"/>, con la resistenza dello stadio), e ogni <see cref="TickSeconds"/> perde <see cref="ScalePerTick"/>
/// volte il danno di chi l'ha messo. Non i compagni, non gli oggetti, non i morti né chi schiva il colpo.
/// </summary>
/// <param name="Seconds">Quanto dura, in secondi: maggiore di 0 e al più <see cref="MostSeconds"/>.</param>
/// <param name="ScalePerTick">Il moltiplicatore del danno di chi l'ha messo, per ogni colpo della bruciatura: maggiore di 0 e al più <see cref="MostScale"/>.</param>
/// <param name="TickSeconds">Ogni quanto arriva un colpo, in secondi: maggiore di 0 e al più <paramref name="Seconds"/>; 1 se manca.</param>
public sealed record BurnEffectDef(double Seconds, double ScalePerTick, double TickSeconds = 1) : EffectDef
{
    public const string Name = "burn";

    /// <summary>Oltre, non è una bruciatura ma una maledizione.</summary>
    public const double MostSeconds = 60;

    /// <summary>Oltre, un colpo della bruciatura varrebbe più di un colpo intero di molte volte.</summary>
    public const double MostScale = 10;

    public override string TypeName => Name;

    public override void Validate(ValidationScope scope, string field)
    {
        ArgumentNullException.ThrowIfNull(scope);
        if (!(Seconds is > 0 and <= MostSeconds))
        {
            scope.Report($"{field}.seconds", ContentErrorCodes.OutOfRange, $"{Format(Seconds)} ∉ (0, {Format(MostSeconds)}]");
        }

        if (!(TickSeconds > 0 && TickSeconds <= Math.Max(Seconds, 0)))
        {
            scope.Report($"{field}.tickSeconds", ContentErrorCodes.OutOfRange, $"{Format(TickSeconds)} ∉ (0, {Format(Seconds)}]");
        }

        if (!(ScalePerTick is > 0 and <= MostScale))
        {
            scope.Report($"{field}.scalePerTick", ContentErrorCodes.OutOfRange, $"{Format(ScalePerTick)} ∉ (0, {Format(MostScale)}]");
        }
    }

    private static string Format(double value) => value.ToString(CultureInfo.InvariantCulture);
}
