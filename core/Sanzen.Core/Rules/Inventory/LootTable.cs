using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Rules.Inventory;

/// <summary>
/// Che cosa lascia a terra un nemico ucciso (SNZ-21): ogni voce del bottino del suo stadio cade per conto suo, con la sua probabilità, e
/// in una quantità fra i suoi estremi. Il caso arriva da fuori, un numero fra 0 (compreso) e 1 alla volta: le prove lo scelgono.
/// </summary>
public static class LootTable
{
    /// <summary>Le pile che cadono da <paramref name="loot"/>, nell'ordine delle voci; <paramref name="roll"/> dà il caso.</summary>
    public static IReadOnlyList<(ItemId Item, int Quantity)> Roll(IReadOnlyList<LootDef> loot, Func<double> roll)
    {
        ArgumentNullException.ThrowIfNull(loot);
        ArgumentNullException.ThrowIfNull(roll);
        var dropped = new List<(ItemId, int)>();
        for (var index = 0; index < loot.Count; index++)
        {
            var entry = loot[index];
            if (roll() >= entry.Chance)
            {
                continue;
            }

            var span = entry.Most - entry.Least + 1;
            var quantity = entry.Least + Math.Min(span - 1, (int)(roll() * span));
            dropped.Add((entry.ItemId, quantity));
        }

        return dropped;
    }
}
