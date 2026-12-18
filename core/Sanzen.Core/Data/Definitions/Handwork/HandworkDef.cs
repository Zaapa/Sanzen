using System.Globalization;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions.Handwork;

/// <summary>
/// Il lavoro a mano di una ricetta (<c>handwork</c> in <c>ricette.json</c>, SNZ-274, MINIGIOCO_FABBRO §5.2): le fasi, in fila. Il campo è
/// facoltativo: una ricetta senza si lavora solo col clic. La prima fase è quella in cui i materiali si consumano (la colata, o il versamento
/// del mortaio); il risparmio c'è solo se quella fase è una che lo dà, la fusione (<see cref="SmeltPhaseDef"/>) o il mortaio
/// (<see cref="GrindPhaseDef"/>, SNZ-281, MINIGIOCO_ALCHIMISTA §6.2), che quindi, se c'è, è la prima e una sola. Il codice non guarda mai
/// l'<c>id</c> della ricetta (E-1), né sceglie le fasi dalla struttura.
/// </summary>
/// <param name="Phases">Le fasi, da <see cref="LeastPhases"/> a <see cref="MostPhases"/>.</param>
public sealed record HandworkDef(IReadOnlyList<HandworkPhaseDef> Phases)
{
    /// <summary>Le fasi di un lavoro, almeno.</summary>
    public const int LeastPhases = 1;

    /// <summary>Le fasi di un lavoro, al più.</summary>
    public const int MostPhases = 6;

    /// <summary>Vero se la prima fase è una fusione, quindi se il lavoro può risparmiare minerale.</summary>
    public bool StartsWithSmelt => Phases.Count > 0 && Phases[0] is SmeltPhaseDef;

    /// <summary>Vero se la prima fase è una che dà il risparmio: la fusione o il mortaio (SNZ-281).</summary>
    public bool StartsWithSaving => Phases.Count > 0 && Phases[0] is SmeltPhaseDef or GrindPhaseDef;

    /// <summary>Vero se il lavoro imbottiglia (ha una distillazione): solo allora i gradi alti danno prodotti in più (SNZ-281, MINIGIOCO_ALCHIMISTA §5.1).</summary>
    public bool Bottles => Phases.Any(phase => phase is DistillPhaseDef);

    internal void Validate(ValidationScope scope, string field)
    {
        if (Phases.Count is < LeastPhases or > MostPhases)
        {
            scope.Report($"{field}.phases", ContentErrorCodes.OutOfRange,
                $"{Phases.Count.ToString(CultureInfo.InvariantCulture)} fasi ∉ [{LeastPhases.ToString(CultureInfo.InvariantCulture)}, {MostPhases.ToString(CultureInfo.InvariantCulture)}]");
        }

        for (var index = 0; index < Phases.Count; index++)
        {
            var phaseField = $"{field}.phases[{index.ToString(CultureInfo.InvariantCulture)}]";
            if (Phases[index] is not { } phase)
            {
                scope.Report(phaseField, ContentErrorCodes.InvalidValue, "una fase, non null");
                continue;
            }

            phase.Validate(scope, phaseField);
            if (phase is SmeltPhaseDef && index > 0)
            {
                scope.Report($"{phaseField}.type", ContentErrorCodes.InvalidValue, "la fusione è la prima fase, quella della colata, e una sola");
            }
            else if (phase is GrindPhaseDef && index > 0)
            {
                scope.Report($"{phaseField}.type", ContentErrorCodes.InvalidValue, "il mortaio è la prima fase, quella del versamento, e una sola");
            }
        }
    }
}
