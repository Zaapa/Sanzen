using System.Globalization;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions.Effects;

/// <summary>
/// L'effetto <c>freeze</c> (SNZ-301, la freccia di ghiaccio, docs/ABILITA_CLASSE.md §5): chi lo prende si congela per <see cref="Seconds"/> secondi, e poi
/// è temprato; temprato è solo rallentato, e il boss prende una carica del gelo (D5). Le regole sono quelle di
/// <see cref="Rules.Combat.CombatStatuses.Freeze"/>, coi tempi di <c>status</c> in <c>parametri.json</c>. Non i compagni, non gli oggetti, non i morti
/// né chi schiva il colpo.
/// </summary>
/// <param name="Seconds">Quanto dura il congelamento, in secondi: maggiore di 0 e al più <see cref="MostSeconds"/>.</param>
public sealed record FreezeEffectDef(double Seconds) : EffectDef
{
    public const string Name = "freeze";

    /// <summary>Oltre, non è un congelamento ma una statua.</summary>
    public const double MostSeconds = 60;

    public override string TypeName => Name;

    public override void Validate(ValidationScope scope, string field)
    {
        ArgumentNullException.ThrowIfNull(scope);
        if (!(Seconds is > 0 and <= MostSeconds))
        {
            scope.Report($"{field}.seconds", ContentErrorCodes.OutOfRange, $"{Format(Seconds)} ∉ (0, {Format(MostSeconds)}]");
        }
    }

    private static string Format(double value) => value.ToString(CultureInfo.InvariantCulture);
}
