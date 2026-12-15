using System.Globalization;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Il bersaglio di un'abilità (<c>targeting</c> in <c>abilita.json</c>): la forma e la sua misura.
/// <c>self</c> non ne ha; <c>melee_arc</c> ha la portata in metri e l'ampiezza dell'arco in gradi; <c>projectile</c> (SNZ-20) il tipo di
/// proiettile e l'altezza da cui parte.
/// </summary>
/// <param name="Shape">La forma.</param>
/// <param name="Range">La portata, in metri: maggiore di 0 per <c>melee_arc</c>, assente per <c>self</c>.</param>
/// <param name="ArcDegrees">L'ampiezza dell'arco, in gradi: in (0, 360] per <c>melee_arc</c>, assente per <c>self</c>.</param>
public sealed record TargetingDef(TargetShape Shape, double Range = 0, double ArcDegrees = 0)
{
    private const double FullTurn = 360;

    /// <summary>Oltre, partirebbe sopra la testa di chiunque.</summary>
    public const double MostLaunchHeight = 3;

    /// <summary>Il tipo di proiettile, da <c>proiettili.json</c>: solo, e sempre, con <c>projectile</c>.</summary>
    public ProjectileId? Projectile { get; init; }

    /// <summary>Da che altezza sopra i piedi parte il proiettile, in metri: solo con <c>projectile</c>, fra 0 e <see cref="MostLaunchHeight"/>.</summary>
    public double LaunchHeight { get; init; }

    /// <summary>
    /// La stessa forma con la portata più lunga di <paramref name="metres"/>, solo in mischia: è la tolleranza per
    /// chi vede i nemici in ritardo (ARCHITETTURA §6.1). Le altre forme non cambiano.
    /// </summary>
    public TargetingDef WithMeleeReach(double metres) => Shape == TargetShape.MeleeArc ? this with { Range = Range + metres } : this;

    public void Validate(ValidationScope scope, string field)
    {
        ArgumentNullException.ThrowIfNull(scope);
        if (Shape != TargetShape.Projectile && (Projectile is not null || LaunchHeight != 0))
        {
            scope.Report(field, ContentErrorCodes.InvalidValue, "projectile e launchHeight valgono solo con la forma projectile");
        }

        switch (Shape)
        {
            case TargetShape.Self:
                if (Range != 0 || ArcDegrees != 0)
                {
                    scope.Report(field, ContentErrorCodes.InvalidValue, "self non ha range né arcDegrees");
                }

                break;
            case TargetShape.Projectile:
                if (Range != 0 || ArcDegrees != 0)
                {
                    scope.Report(field, ContentErrorCodes.InvalidValue, "projectile non ha range né arcDegrees: la portata la dà il proiettile");
                }

                if (Projectile is { } projectile)
                {
                    scope.RequireReference(projectile, $"{field}.projectile");
                }
                else
                {
                    scope.Report($"{field}.projectile", ContentErrorCodes.MissingField, "projectile");
                }

                if (!(LaunchHeight is >= 0 and <= MostLaunchHeight))
                {
                    scope.Report($"{field}.launchHeight", ContentErrorCodes.OutOfRange, $"{Format(LaunchHeight)} ∉ [0, {Format(MostLaunchHeight)}]");
                }

                break;
            case TargetShape.MeleeArc:
                if (!(double.IsFinite(Range) && Range > 0))
                {
                    scope.Report($"{field}.range", ContentErrorCodes.OutOfRange, $"{Format(Range)} ∉ (0, ∞)");
                }

                if (!(ArcDegrees is > 0 and <= FullTurn))
                {
                    scope.Report($"{field}.arcDegrees", ContentErrorCodes.OutOfRange, $"{Format(ArcDegrees)} ∉ (0, 360]");
                }

                break;
            default:
                scope.Report($"{field}.shape", ContentErrorCodes.InvalidValue, Shape.ToString());
                break;
        }
    }

    private static string Format(double value) => value.ToString(CultureInfo.InvariantCulture);
}
