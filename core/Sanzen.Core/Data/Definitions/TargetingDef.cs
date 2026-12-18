using System.Globalization;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Il bersaglio di un'abilità (<c>targeting</c> in <c>abilita.json</c>): la forma e la sua misura.
/// <c>self</c> non ne ha; <c>melee_arc</c> ha la portata in metri e l'ampiezza dell'arco in gradi; <c>projectile</c> (SNZ-20) il tipo di
/// proiettile e l'altezza da cui parte; <c>circle</c> (SNZ-299) il raggio e l'altezza; <c>ally</c> (SNZ-300) la portata del balzo, quanto più in alto
/// può stare il compagno, a che distanza da lui si atterra, quanto si va avanti senza compagni e quanto si sale nel volo.
/// </summary>
/// <param name="Shape">La forma.</param>
/// <param name="Range">La portata, in metri: maggiore di 0 per <c>melee_arc</c> e per <c>ally</c> (fin dove si cerca il compagno, dai piedi ai piedi), assente per <c>self</c>.</param>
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

    /// <summary>Il raggio del cerchio, in metri: solo, e sempre, con <c>circle</c> (SNZ-299), maggiore di 0 e al più <see cref="MostCircle"/>.</summary>
    public double Radius { get; init; }

    /// <summary>
    /// Quanto il cerchio arriva sopra e sotto il petto di chi la usa, in metri: solo, e sempre, con <c>circle</c> (SNZ-299), maggiore di 0 e al più
    /// <see cref="MostCircle"/>.
    /// </summary>
    public double Height { get; init; }

    /// <summary>Oltre, il cerchio prenderebbe una stanza intera.</summary>
    public const double MostCircle = 20;

    /// <summary>Con <c>ally</c> (SNZ-300): quanto più in alto dei piedi di chi balza possono stare quelli del compagno, in metri; da 0 a <see cref="MostLeap"/>.</summary>
    public double MaxRise { get; init; }

    /// <summary>Con <c>ally</c> (SNZ-300): a quanti metri dal compagno si atterra; maggiore di 0 e al più <see cref="MostLeap"/>.</summary>
    public double LandGap { get; init; }

    /// <summary>Con <c>ally</c> (SNZ-300, D2): senza compagni a portata, di quanti metri si balza in avanti, verso la mira; maggiore di 0 e al più la portata.</summary>
    public double SoloMetres { get; init; }

    /// <summary>Con <c>ally</c> (SNZ-300): quanto sale l'arco del volo sopra la linea fra la partenza e l'arrivo, in metri; da 0 a <see cref="MostLeap"/>.</summary>
    public double ArcHeight { get; init; }

    /// <summary>Oltre, il balzo sarebbe un volo: la portata, la salita, la distanza dal compagno e l'arco.</summary>
    public const double MostLeap = 30;

    /// <summary>Vero se è la forma del balzo verso un compagno (SNZ-300).</summary>
    public bool IsLeap => Shape == TargetShape.Ally;

    /// <summary>
    /// La stessa forma con la portata più lunga di <paramref name="metres"/>, solo in mischia (l'arco, e il cerchio attorno, SNZ-299): è la tolleranza
    /// per chi vede i nemici in ritardo (ARCHITETTURA §6.1). Le altre forme non cambiano.
    /// </summary>
    public TargetingDef WithMeleeReach(double metres) => Shape switch
    {
        TargetShape.MeleeArc => this with { Range = Range + metres },
        TargetShape.Circle => this with { Radius = Radius + metres },
        _ => this,
    };

    public void Validate(ValidationScope scope, string field)
    {
        ArgumentNullException.ThrowIfNull(scope);
        if (Shape != TargetShape.Projectile && (Projectile is not null || LaunchHeight != 0))
        {
            scope.Report(field, ContentErrorCodes.InvalidValue, "projectile e launchHeight valgono solo con la forma projectile");
        }

        if (Shape != TargetShape.Circle && (Radius != 0 || Height != 0))
        {
            scope.Report(field, ContentErrorCodes.InvalidValue, "radius e height valgono solo con la forma circle");
        }

        if (Shape != TargetShape.Ally && (MaxRise != 0 || LandGap != 0 || SoloMetres != 0 || ArcHeight != 0))
        {
            scope.Report(field, ContentErrorCodes.InvalidValue, "maxRise, landGap, soloMetres e arcHeight valgono solo con la forma ally");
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
            case TargetShape.Circle:
                if (Range != 0 || ArcDegrees != 0)
                {
                    scope.Report(field, ContentErrorCodes.InvalidValue, "circle non ha range né arcDegrees: ha radius e height");
                }

                if (!(Radius is > 0 and <= MostCircle))
                {
                    scope.Report($"{field}.radius", ContentErrorCodes.OutOfRange, $"{Format(Radius)} ∉ (0, {Format(MostCircle)}]");
                }

                if (!(Height is > 0 and <= MostCircle))
                {
                    scope.Report($"{field}.height", ContentErrorCodes.OutOfRange, $"{Format(Height)} ∉ (0, {Format(MostCircle)}]");
                }

                break;
            case TargetShape.Ally:
                ValidateLeap(scope, field);
                break;
            default:
                scope.Report($"{field}.shape", ContentErrorCodes.InvalidValue, Shape.ToString());
                break;
        }
    }

    private void ValidateLeap(ValidationScope scope, string field)
    {
        if (ArcDegrees != 0)
        {
            scope.Report(field, ContentErrorCodes.InvalidValue, "ally non ha arcDegrees: il compagno si sceglie dal mirino");
        }

        if (!(Range is > 0 and <= MostLeap))
        {
            scope.Report($"{field}.range", ContentErrorCodes.OutOfRange, $"{Format(Range)} ∉ (0, {Format(MostLeap)}]");
        }

        if (!(MaxRise is >= 0 and <= MostLeap))
        {
            scope.Report($"{field}.maxRise", ContentErrorCodes.OutOfRange, $"{Format(MaxRise)} ∉ [0, {Format(MostLeap)}]");
        }

        if (!(LandGap is > 0 and <= MostLeap))
        {
            scope.Report($"{field}.landGap", ContentErrorCodes.OutOfRange, $"{Format(LandGap)} ∉ (0, {Format(MostLeap)}]");
        }

        if (!(SoloMetres > 0 && SoloMetres <= Math.Max(Range, 0)))
        {
            scope.Report($"{field}.soloMetres", ContentErrorCodes.OutOfRange, $"{Format(SoloMetres)} ∉ (0, range]");
        }

        if (!(ArcHeight is >= 0 and <= MostLeap))
        {
            scope.Report($"{field}.arcHeight", ContentErrorCodes.OutOfRange, $"{Format(ArcHeight)} ∉ [0, {Format(MostLeap)}]");
        }
    }

    private static string Format(double value) => value.ToString(CultureInfo.InvariantCulture);
}
