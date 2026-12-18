using System.Globalization;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Un tipo di proiettile, da <c>gioco/dati/proiettili.json</c> (SNZ-20, ARCHITETTURA §11.2): com'è fatto e come vola. Un'abilità con la forma
/// <c>projectile</c> lo nomina; una freccia, un kunai o uno shuriken sono voci di questo file, col loro aspetto, senza codice. Come vola lo
/// calcola <see cref="Rules.Combat.ProjectileFlight"/>. Le misure sono in metri e secondi.
/// </summary>
/// <param name="Id">L'ID.</param>
/// <param name="Visual">L'aspetto, <c>res://scenes/visual/&lt;visual&gt;.tscn</c>: l'origine in coda, la punta verso −Z.</param>
/// <param name="MinSpeed">La velocità alla partenza col tiro meno carico, in m/s; maggiore di 0.</param>
/// <param name="MaxSpeed">E col tiro carico del tutto; almeno <paramref name="MinSpeed"/>.</param>
/// <param name="Gravity">Quanto lo tira giù il peso, in m/s²; 0 vola dritto.</param>
/// <param name="Length">Quanto è lungo, dalla coda alla punta: è il tratto che tocca le cose; maggiore di 0.</param>
/// <param name="Impact">Che cosa fa quando tocca qualcosa.</param>
/// <param name="FlightSeconds">Dopo quanti secondi di volo sparisce se non ha toccato niente; maggiore di 0.</param>
public sealed record ProjectileDef(ProjectileId Id, string Visual, double MinSpeed, double MaxSpeed, double Gravity, double Length, ProjectileImpact Impact, double FlightSeconds)
    : IContentDef<ProjectileId>
{
    /// <summary>Oltre, attraverserebbe un muro sottile fra un passo di fisica e l'altro senza vederlo.</summary>
    public const double MostSpeed = 200;

    /// <summary>Quanto è grosso, in metri dall'asse: 0 è una linea, come una freccia; uno shuriken è un disco. Fra 0 e 1.</summary>
    public double Radius { get; init; }

    /// <summary>Per quanti secondi resta dove si è piantato o fermato; con <see cref="ProjectileImpact.Vanish"/> deve essere 0.</summary>
    public double StuckSeconds { get; init; }

    /// <summary>La parte della velocità che tiene rimbalzando, fra 0 e 1: solo con <see cref="ProjectileImpact.Bounce"/>.</summary>
    public double Bounciness { get; init; }

    /// <summary>
    /// Sotto quale velocità, in m/s, un rimbalzo non riparte e il proiettile si ferma lì: solo con <see cref="ProjectileImpact.Bounce"/>, fra 0
    /// (rimbalza finché vola) e <see cref="MostSpeed"/>.
    /// </summary>
    public double RestSpeed { get; init; }

    /// <summary>
    /// Quanta parte della lunghezza entra in ciò che tocca piantandosi, fra 0 (resta appoggiato con la punta) e meno di 1: solo con
    /// <see cref="ProjectileImpact.Stick"/>.
    /// </summary>
    public double Bite { get; init; }

    /// <summary>Quanto gira in volo, in gradi al secondo; 0 non gira.</summary>
    public double SpinDegreesPerSecond { get; init; }

    /// <summary>Attorno a quale asse del suo aspetto gira.</summary>
    public ProjectileSpinAxis SpinAxis { get; init; } = ProjectileSpinAxis.Forward;

    /// <summary>
    /// L'aspetto che si mostra finché la scena di <see cref="Visual"/> non c'è (SNZ-301: le frecce speciali, prima dei loro modelli), con lo stesso
    /// percorso; <c>null</c> se non ne ha uno, e allora senza la scena non si vede.
    /// </summary>
    public string? StandIn { get; init; }

    public void Validate(ValidationScope scope)
    {
        ArgumentNullException.ThrowIfNull(scope);
        if (string.IsNullOrEmpty(Visual))
        {
            scope.Report("visual", ContentErrorCodes.InvalidValue, "\"\"");
        }

        if (StandIn is { } standIn && string.IsNullOrWhiteSpace(standIn))
        {
            scope.Report("standIn", ContentErrorCodes.InvalidValue, "l'aspetto di ripiego vuoto: manca il nome della scena");
        }

        Require(scope, "minSpeed", MinSpeed, MinSpeed is > 0 and <= MostSpeed, $"(0, {Format(MostSpeed)}]");
        Require(scope, "maxSpeed", MaxSpeed, MaxSpeed >= MinSpeed && MaxSpeed <= MostSpeed, $"[minSpeed, {Format(MostSpeed)}]");
        Require(scope, "gravity", Gravity, Gravity is >= 0 and < double.PositiveInfinity, "[0, ∞)");
        Require(scope, "length", Length, Length is > 0 and <= 4, "(0, 4]");
        Require(scope, "radius", Radius, Radius is >= 0 and <= 1, "[0, 1]");
        Require(scope, "flightSeconds", FlightSeconds, FlightSeconds is > 0 and < double.PositiveInfinity, "(0, ∞)");
        Require(scope, "stuckSeconds", StuckSeconds, Impact == ProjectileImpact.Vanish ? StuckSeconds == 0 : StuckSeconds is >= 0 and < double.PositiveInfinity, Impact == ProjectileImpact.Vanish ? "0 con vanish" : "[0, ∞)");
        Require(scope, "bounciness", Bounciness, Impact == ProjectileImpact.Bounce ? Bounciness is >= 0 and <= 1 : Bounciness == 0, Impact == ProjectileImpact.Bounce ? "[0, 1]" : "0 senza bounce");
        Require(scope, "restSpeed", RestSpeed, Impact == ProjectileImpact.Bounce ? RestSpeed is >= 0 and <= MostSpeed : RestSpeed == 0, Impact == ProjectileImpact.Bounce ? $"[0, {Format(MostSpeed)}]" : "0 senza bounce");
        Require(scope, "bite", Bite, Impact == ProjectileImpact.Stick ? Bite is >= 0 and < 1 : Bite == 0, Impact == ProjectileImpact.Stick ? "[0, 1)" : "0 senza stick");
        Require(scope, "spinDegreesPerSecond", SpinDegreesPerSecond, double.IsFinite(SpinDegreesPerSecond), "un numero");
    }

    private static void Require(ValidationScope scope, string field, double value, bool isValid, string range)
    {
        if (!isValid)
        {
            scope.Report(field, ContentErrorCodes.OutOfRange, $"{Format(value)} ∉ {range}");
        }
    }

    private static string Format(double value) => value.ToString(CultureInfo.InvariantCulture);
}
