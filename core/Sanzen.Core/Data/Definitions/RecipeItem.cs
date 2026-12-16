using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>Un oggetto di una ricetta (SNZ-27): quale, da <c>oggetti.json</c>, e quanti, da 1.</summary>
public sealed record RecipeItem(ItemId ItemId, int Quantity)
{
    internal void Validate(ValidationScope scope, string field)
    {
        scope.RequireReference(ItemId, $"{field}.itemId");
        if (Quantity < 1)
        {
            scope.Report($"{field}.quantity", ContentErrorCodes.OutOfRange, $"{Quantity} ∉ [1, ∞)");
        }
    }
}
