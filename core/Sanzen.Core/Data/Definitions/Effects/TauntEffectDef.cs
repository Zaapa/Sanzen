using System.Globalization;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions.Effects;

/// <summary>
/// L'effetto <c>taunt</c> (SNZ-300, il balzo del protettore, docs/ABILITA_CLASSE.md §2.4): i nemici entro <see cref="Radius"/> metri dal punto
/// (l'atterraggio) sono provocati per <see cref="Seconds"/> secondi da chi l'ha usato: lo inseguono e attaccano solo lui (lo stato «provocato»,
/// <see cref="Rules.Combat.CombatStatuses.Taunt"/>, con la resistenza e il rango dello stadio). Non i compagni, non gli oggetti, non i morti.
/// </summary>
/// <param name="Radius">Fin dove arriva, in metri dal punto: maggiore di 0 e al più <see cref="MostRadius"/>.</param>
/// <param name="Seconds">Quanto dura, in secondi: maggiore di 0 e al più <see cref="MostSeconds"/>.</param>
public sealed record TauntEffectDef(double Radius, double Seconds) : EffectDef
{
    public const string Name = "taunt";

    /// <summary>Oltre, provocherebbe una stanza intera.</summary>
    public const double MostRadius = 30;

    /// <summary>Oltre, non è più una provocazione ma un altro cervello.</summary>
    public const double MostSeconds = 60;

    public override string TypeName => Name;

    public override double Reach => Radius;

    public override void Validate(ValidationScope scope, string field)
    {
        ArgumentNullException.ThrowIfNull(scope);
        if (!(Radius is > 0 and <= MostRadius))
        {
            scope.Report($"{field}.radius", ContentErrorCodes.OutOfRange, $"{Format(Radius)} ∉ (0, {Format(MostRadius)}]");
        }

        if (!(Seconds is > 0 and <= MostSeconds))
        {
            scope.Report($"{field}.seconds", ContentErrorCodes.OutOfRange, $"{Format(Seconds)} ∉ (0, {Format(MostSeconds)}]");
        }
    }

    private static string Format(double value) => value.ToString(CultureInfo.InvariantCulture);
}
