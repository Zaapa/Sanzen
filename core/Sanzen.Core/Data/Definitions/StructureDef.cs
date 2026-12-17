using Sanzen.Core.Common;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Una struttura che il gruppo costruisce su un lotto del campo base, da <c>gioco/dati/strutture.json</c> (ARCHITETTURA §8.1, SNZ-26):
/// chi ci lavora (<c>job</c>), quanto costa (<c>cost</c>, oggetti dell'inventario di chi costruisce: le monete sono l'oggetto
/// <c>coin</c> come gli altri) e com'è (<c>visual</c>, l'edificio di <c>gioco/livelli/edifici/</c> che si mette sul lotto). Si
/// scelgono nell'ordine del file, e ognuna si costruisce una volta sola: nessun codice le elenca né decide in base a quale sia (E-1).
/// </summary>
/// <param name="Job">Il job di chi ci lavora, da <c>job.json</c>; lo mostra la scelta.</param>
/// <param name="Cost">Che cosa si paga: almeno un oggetto, ognuno una volta sola.</param>
/// <param name="Visual">
/// Il nome dell'edificio, un <c>.livello</c> di <c>tipo edificio</c>: che ci sia e che stia in ogni lotto lo controlla
/// <c>Levels/LevelLibrary</c>, che legge i luoghi.
/// </param>
public sealed record StructureDef(StructureId Id, JobId Job, IReadOnlyList<RecipeItem> Cost, string Visual) : IContentDef<StructureId>
{
    /// <summary>
    /// Il deposito dove finisce il prodotto delle sue ricette (SNZ-216), una griglia di questa misura che vive con la struttura costruita;
    /// <c>null</c> per una struttura che non lavora.
    /// </summary>
    public StoreSize? Store { get; init; }

    /// <summary>
    /// Le schede della schermata della lavorazione (SNZ-253), nell'ordine in cui si vedono dopo «Tutto»: identificatori, ognuno una volta
    /// sola, col nome nel testo <c>recipe_category.&lt;id&gt;.name</c>. Ogni ricetta della struttura ne nomina una; vuoto per una struttura
    /// che non lavora.
    /// </summary>
    public IReadOnlyList<string> Categories { get; init; } = [];

    public void Validate(ValidationScope scope)
    {
        ArgumentNullException.ThrowIfNull(scope);
        Store?.Validate(scope, "store");
        for (var index = 0; index < Categories.Count; index++)
        {
            if (!ContentIdFormat.IsValid(Categories[index]))
            {
                scope.Report($"categories[{index}]", ContentErrorCodes.InvalidValue, $"«{Categories[index]}» non è un identificatore");
            }
            else if (Categories.Take(index).Contains(Categories[index], StringComparer.Ordinal))
            {
                scope.Report($"categories[{index}]", ContentErrorCodes.InvalidValue, $"{Categories[index]} è già fra le categorie");
            }
        }

        scope.RequireReference(Job, "job");
        if (Cost.Count == 0)
        {
            scope.Report("cost", ContentErrorCodes.InvalidValue, "almeno un oggetto");
        }

        for (var index = 0; index < Cost.Count; index++)
        {
            Cost[index].Validate(scope, $"cost[{index}]");
            if (Cost.Take(index).Any(earlier => earlier.ItemId == Cost[index].ItemId))
            {
                scope.Report($"cost[{index}].itemId", ContentErrorCodes.InvalidValue, $"{Cost[index].ItemId.Value} è già nel costo");
            }
        }

        if (!ContentIdFormat.IsValid(Visual))
        {
            scope.Report("visual", ContentErrorCodes.InvalidValue, $"«{Visual}» non è il nome di un edificio");
        }
    }
}
