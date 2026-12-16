using System.Globalization;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Lo spostamento di chi attacca (SNZ-175, <c>lunge</c> in <c>abilita.json</c>): l'animazione resta sul posto e il corpo lo porta il
/// gioco, in avanti, con la strada che l'animazione presuppone (ARCHITETTURA §7.4 «Chi si sposta mentre attacca»). Ogni tratto
/// porta <see cref="LungeStep.Metres"/> metri, a velocità costante, fra due istanti contati dall'inizio del gesto. Se il bersaglio è
/// più vicino della strada intera, tutti i tratti si accorciano nella stessa misura, così il colpo cade
/// <see cref="StopShort"/> metri prima di lui.
/// </summary>
/// <param name="Steps">I tratti, in ordine di tempo e senza sovrapporsi; almeno uno.</param>
/// <param name="StopShort">A quanti metri dal bersaglio arriva al colpo, quando la strada basta; 0 o più.</param>
public sealed record LungeDef(IReadOnlyList<LungeStep> Steps, double StopShort)
{
    private const double MostMetres = 20;
    private const double MostSeconds = 10;

    /// <summary>Quando si stacca: l'inizio del primo tratto, in secondi dall'inizio del gesto. Da qui la direzione non cambia più.</summary>
    public double TakeoffSeconds => Steps.Count > 0 ? Steps[0].FromSeconds : 0;

    /// <summary>Quando si ferma: la fine dell'ultimo tratto.</summary>
    public double EndSeconds => Steps.Count > 0 ? Steps[^1].ToSeconds : 0;

    /// <summary>I metri fatti, alla strada intera, a <paramref name="seconds"/> secondi dall'inizio del gesto.</summary>
    public double MetresAt(double seconds)
    {
        var metres = 0.0;
        foreach (var step in Steps)
        {
            metres += step.Metres * Math.Clamp((seconds - step.FromSeconds) / (step.ToSeconds - step.FromSeconds), 0, 1);
        }

        return metres;
    }

    internal void Validate(ValidationScope scope, string field)
    {
        if (Steps.Count == 0)
        {
            scope.Report($"{field}.steps", ContentErrorCodes.OutOfRange, "[] : serve almeno un tratto");
        }

        var after = 0.0;
        for (var index = 0; index < Steps.Count; index++)
        {
            var name = $"{field}.steps[{index.ToString(CultureInfo.InvariantCulture)}]";
            var step = Steps[index];
            if (step is null)
            {
                scope.Report(name, ContentErrorCodes.InvalidValue, "null non è un tratto");
                continue;
            }

            if (!(step.FromSeconds >= after && step.ToSeconds > step.FromSeconds && step.ToSeconds <= MostSeconds))
            {
                scope.Report(name, ContentErrorCodes.OutOfRange, $"{Format(step.FromSeconds)}-{Format(step.ToSeconds)} s: in ordine, senza sovrapporsi, entro {Format(MostSeconds)} s");
            }

            if (!(step.Metres is > 0 and <= MostMetres))
            {
                scope.Report($"{name}.metres", ContentErrorCodes.OutOfRange, $"{Format(step.Metres)} ∉ (0, {Format(MostMetres)}]");
            }

            after = Math.Max(after, step.ToSeconds);
        }

        if (!(StopShort is >= 0 and <= MostMetres))
        {
            scope.Report($"{field}.stopShort", ContentErrorCodes.OutOfRange, $"{Format(StopShort)} ∉ [0, {Format(MostMetres)}]");
        }
    }

    private static string Format(double value) => value.ToString(CultureInfo.InvariantCulture);
}

/// <summary>Un tratto dello spostamento: da quando a quando, in secondi dall'inizio del gesto, e di quanti metri.</summary>
/// <param name="FromSeconds">Da quando; 0 o più, non prima della fine del tratto precedente.</param>
/// <param name="ToSeconds">A quando; dopo <paramref name="FromSeconds"/>.</param>
/// <param name="Metres">Di quanti metri, alla strada intera; maggiore di 0.</param>
public sealed record LungeStep(double FromSeconds, double ToSeconds, double Metres);
