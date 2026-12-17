using System.Globalization;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Definitions;

/// <summary>
/// Che cosa compra un mercante (SNZ-31, <c>buys</c> di <c>mercanti.json</c>): gli oggetti dei tipi <see cref="Kinds"/> che hanno un prezzo, e
/// gli oggetti <see cref="Items"/>. Le monete del mercante non le compra mai, neanche se sono di uno dei suoi tipi (<c>Rules/Trade</c>).
/// </summary>
public sealed record MerchantBuysDef
{
    /// <summary>I tipi di oggetto che compra (<c>weapon</c>, <c>armor</c>…), ognuno una volta sola.</summary>
    public IReadOnlyList<ItemKind> Kinds { get; init; } = [];

    /// <summary>Gli oggetti che compra oltre ai tipi, ognuno con un prezzo e una volta sola.</summary>
    public IReadOnlyList<ItemId> Items { get; init; } = [];

    /// <summary>Vero se compra <paramref name="item"/>: è uno dei suoi oggetti, o di uno dei suoi tipi; e ha un prezzo.</summary>
    public bool Includes(ItemDef item)
    {
        ArgumentNullException.ThrowIfNull(item);
        return item.Price > 0 && (Items.Contains(item.Id) || Kinds.Contains(item.Kind));
    }

    internal void Validate(ValidationScope scope, string field, ItemDef? currency)
    {
        if (Kinds.Distinct().Count() != Kinds.Count)
        {
            scope.Report($"{field}.kinds", ContentErrorCodes.InvalidValue, "un tipo è scritto due volte");
        }

        for (var index = 0; index < Items.Count; index++)
        {
            var at = $"{field}.items[{index.ToString(CultureInfo.InvariantCulture)}]";
            var item = Items[index];
            scope.RequireReference(item, at);
            if (item == currency?.Id)
            {
                scope.Report(at, ContentErrorCodes.InvalidValue, $"{item.Value} è la moneta del mercante");
            }
            else if (Items.Take(index).Contains(item))
            {
                scope.Report(at, ContentErrorCodes.InvalidValue, $"{item.Value} è già fra gli oggetti");
            }
            else if (scope.ItemOf(item) is { Price: < 1 })
            {
                scope.Report(at, ContentErrorCodes.InvalidValue, $"{item.Value} non ha un prezzo (price in oggetti.json)");
            }
        }
    }
}
