using Sanzen.Core.Data.Definitions.Handwork;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Una ricetta, da <c>gioco/dati/ricette.json</c> (ARCHITETTURA §8.1, §11.6, SNZ-27): dove si lavora (<c>structureId</c>), chi la
/// lavora (<c>job</c>), che cosa consuma (<c>ingredients</c>) e che cosa dà (<c>product</c>). Il job si legge da qui: nessun codice
/// decide in base al job o alla struttura (E-1). Una struttura nuova con le sue ricette è una voce di <c>strutture.json</c> e
/// le sue voci qui, senza codice.
/// </summary>
/// <param name="StructureId">La struttura in cui si lavora, da <c>strutture.json</c>.</param>
/// <param name="Job">Il job di chi la può lavorare, da <c>job.json</c>.</param>
/// <param name="Category">
/// La scheda in cui si vede nella schermata della lavorazione (SNZ-253): una delle <c>categories</c> della sua struttura.
/// </param>
/// <param name="Ingredients">I materiali che consuma: almeno uno, ognuno una volta sola.</param>
/// <param name="Product">L'oggetto che dà, e quanti.</param>
/// <param name="Handwork">
/// Il lavoro a mano (SNZ-274, MINIGIOCO_FABBRO §5.2): le sue fasi. Facoltativo: senza, la ricetta si lavora solo col clic.
/// </param>
public sealed record RecipeDef(RecipeId Id, StructureId StructureId, JobId Job, string Category, IReadOnlyList<RecipeItem> Ingredients, RecipeItem Product,
    HandworkDef? Handwork = null)
    : IContentDef<RecipeId>
{
    public void Validate(ValidationScope scope)
    {
        ArgumentNullException.ThrowIfNull(scope);
        scope.RequireReference(StructureId, "structureId");
        scope.RequireReference(Job, "job");
        if (scope.StructureOf(StructureId) is { } structure && !structure.Categories.Contains(Category, StringComparer.Ordinal))
        {
            scope.Report("category", ContentErrorCodes.InvalidValue, $"{Category} ∉ categories di {StructureId.Value}");
        }

        if (Ingredients.Count == 0)
        {
            scope.Report("ingredients", ContentErrorCodes.InvalidValue, "almeno un materiale");
        }

        for (var index = 0; index < Ingredients.Count; index++)
        {
            Ingredients[index].Validate(scope, $"ingredients[{index}]");
            if (Ingredients.Take(index).Any(earlier => earlier.ItemId == Ingredients[index].ItemId))
            {
                scope.Report($"ingredients[{index}].itemId", ContentErrorCodes.InvalidValue, $"{Ingredients[index].ItemId.Value} è già fra i materiali");
            }
        }

        Product.Validate(scope, "product");
        Handwork?.Validate(scope, "handwork");
    }
}
