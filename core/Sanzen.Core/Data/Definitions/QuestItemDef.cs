using System.Globalization;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>Un oggetto del premio di un annuncio (SNZ-364): quale, da <c>oggetti.json</c>, e quanti, da 1.</summary>
public sealed record QuestItemDef(ItemId ItemId, int Count)
{
    internal void Validate(ValidationScope scope, string field)
    {
        scope.RequireReference(ItemId, $"{field}.itemId");
        if (Count < 1)
        {
            scope.Report($"{field}.count", ContentErrorCodes.OutOfRange, $"{Count.ToString(CultureInfo.InvariantCulture)} ∉ [1, ∞)");
        }
    }
}
