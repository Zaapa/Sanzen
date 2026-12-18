using System.Globalization;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions.Effects;

/// <summary>
/// L'effetto <c>guard_ally</c> (SNZ-300, il balzo del protettore, docs/ABILITA_CLASSE.md §2.3): per <see cref="Seconds"/> secondi chi l'ha usato tiene
/// lo scudo alzato da solo, e il compagno più vicino al punto (l'atterraggio), entro <see cref="KeepMetres"/> metri, è protetto: i colpi diretti a lui
/// li prende chi protegge, parati, finché i due restano entro <see cref="KeepMetres"/> metri (<see cref="Rules.Combat.Damage"/>). Senza un compagno
/// vicino (D2) protegge solo sé.
/// </summary>
/// <param name="Seconds">Quanto dura, in secondi: maggiore di 0 e al più <see cref="MostSeconds"/>.</param>
/// <param name="KeepMetres">Fin dove arriva, in metri: il compagno da proteggere e quanto può allontanarsi; maggiore di 0 e al più <see cref="MostKeepMetres"/>.</param>
public sealed record GuardAllyEffectDef(double Seconds, double KeepMetres) : EffectDef
{
    public const string Name = "guard_ally";

    /// <summary>Oltre, non è più una protezione ma uno stato.</summary>
    public const double MostSeconds = 60;

    /// <summary>Oltre, lo scudo non arriverebbe.</summary>
    public const double MostKeepMetres = 20;

    public override string TypeName => Name;

    public override double Reach => KeepMetres;

    public override void Validate(ValidationScope scope, string field)
    {
        ArgumentNullException.ThrowIfNull(scope);
        if (!(Seconds is > 0 and <= MostSeconds))
        {
            scope.Report($"{field}.seconds", ContentErrorCodes.OutOfRange, $"{Format(Seconds)} ∉ (0, {Format(MostSeconds)}]");
        }

        if (!(KeepMetres is > 0 and <= MostKeepMetres))
        {
            scope.Report($"{field}.keepMetres", ContentErrorCodes.OutOfRange, $"{Format(KeepMetres)} ∉ (0, {Format(MostKeepMetres)}]");
        }
    }

    private static string Format(double value) => value.ToString(CultureInfo.InvariantCulture);
}
