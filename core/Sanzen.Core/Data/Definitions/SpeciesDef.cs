using System.Globalization;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Una specie di nemici, da <c>gioco/dati/specie.json</c> (ARCHITETTURA §8.1, §11.2, SNZ-21): i suoi stadi, dal primo. Lo stadio
/// dice tutto ciò che il nemico è (vita, danno, abilità, bottino, aspetto, sensi e cervello): il codice non conosce le specie (E-1).
/// </summary>
/// <param name="Id">L'ID.</param>
/// <param name="Stages">Gli stadi, dal primo; almeno uno, con ID diversi e soglie che crescono.</param>
public sealed record SpeciesDef(SpeciesId Id, IReadOnlyList<StageDef> Stages) : IContentDef<SpeciesId>
{
    /// <summary>Lo stadio <paramref name="stage"/>; <c>null</c> se la specie non lo ha.</summary>
    public StageDef? StageOf(StageId stage) => Stages.FirstOrDefault(each => each.Id == stage);

    public void Validate(ValidationScope scope)
    {
        ArgumentNullException.ThrowIfNull(scope);
        if (Stages.Count == 0)
        {
            scope.Report("stages", ContentErrorCodes.InvalidValue, "[] : serve almeno uno stadio");
        }

        var previous = 0;
        for (var index = 0; index < Stages.Count; index++)
        {
            var field = $"stages[{index.ToString(CultureInfo.InvariantCulture)}]";
            var stage = Stages[index];
            if (Stages.Take(index).Any(each => each.Id == stage.Id))
            {
                scope.Report($"{field}.id", ContentErrorCodes.InvalidValue, $"{stage.Id.Value} ripetuto");
            }

            if (index == 0 && stage.EvolveAt is not null)
            {
                scope.Report($"{field}.evolveAt", ContentErrorCodes.OutOfRange, "il primo stadio non ha soglia (null)");
            }
            else if (index > 0 && !(stage.EvolveAt > previous))
            {
                scope.Report($"{field}.evolveAt", ContentErrorCodes.OutOfRange, $"serve una soglia maggiore di {previous.ToString(CultureInfo.InvariantCulture)}");
            }

            previous = Math.Max(previous, stage.EvolveAt ?? 0);
            stage.Validate(scope, field);
        }
    }
}
