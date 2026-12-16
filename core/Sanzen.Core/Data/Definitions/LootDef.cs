using System.Globalization;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>Una voce del bottino (SNZ-21): l'oggetto, quanti (da, a) e con che probabilità cade.</summary>
/// <param name="ItemId">L'oggetto, da <c>oggetti.json</c>: anche le monete sono un oggetto.</param>
/// <param name="Count">Quanti, <c>[da, a]</c> estremi compresi, o <c>[n]</c>; da almeno 1.</param>
/// <param name="Chance">La probabilità che cada, fra 0 e 1.</param>
public sealed record LootDef(ItemId ItemId, IReadOnlyList<int> Count, double Chance)
{
    /// <summary>Il meno che cade.</summary>
    public int Least => Count.Count > 0 ? Count[0] : 0;

    /// <summary>Il più che cade.</summary>
    public int Most => Count.Count > 1 ? Count[1] : Least;

    internal void Validate(ValidationScope scope, string field)
    {
        scope.RequireReference(ItemId, $"{field}.itemId");
        scope.RequireProbability(Chance, $"{field}.chance");
        if (Count.Count is not (1 or 2) || Least < 1 || Most < Least)
        {
            scope.Report($"{field}.count", ContentErrorCodes.OutOfRange, "[da, a] con 1 ≤ da ≤ a");
        }
    }
}
