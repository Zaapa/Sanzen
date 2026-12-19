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

    /// <summary>
    /// Il bottino di uno stadio ucciso (SNZ-392): le voci di <c>loot</c>, ognuna per conto suo come in <see cref="Roll(IReadOnlyList{LootDef}, Func{double})"/>,
    /// e poi una sola delle voci di <c>lootPick</c>, scelta col suo peso; <paramref name="roll"/> dà il caso.
    /// </summary>
    public static IReadOnlyList<(ItemId Item, int Quantity)> Roll(StageDef stage, Func<double> roll)
    {
        ArgumentNullException.ThrowIfNull(stage);
        var dropped = Roll(stage.Loot, roll);
        if (stage.LootPick.Count == 0)
        {
            return dropped;
        }

        var total = 0;
        foreach (var entry in stage.LootPick)
        {
            total += entry.Weight;
        }

        // Un numero solo sceglie la voce: ogni voce ha la sua fetta, grande quanto il suo peso.
        var at = Math.Min(total - 1, (int)(roll() * total));
        foreach (var entry in stage.LootPick)
        {
            at -= entry.Weight;
            if (at < 0)
            {
                return [.. dropped, (entry.ItemId, entry.Count)];
            }
        }

        return dropped;
    }

    /// <summary>
    /// Il bottino tirato come pile (SNZ-214, il corpo del nemico): ognuna con un'identità nuova da <paramref name="newId"/> e mai oltre la pila
    /// più grande del suo oggetto, che dice <paramref name="largestOf"/>; nell'ordine del bottino.
    /// </summary>
    public static IReadOnlyList<ItemPile> Piles(IReadOnlyList<(ItemId Item, int Quantity)> rolled, Func<ItemId, int> largestOf, Func<Guid> newId)
    {
        ArgumentNullException.ThrowIfNull(rolled);
        ArgumentNullException.ThrowIfNull(largestOf);
        ArgumentNullException.ThrowIfNull(newId);
        var piles = new List<ItemPile>();
        foreach (var (item, quantity) in rolled)
        {
            var largest = Math.Max(1, largestOf(item));
            for (var left = quantity; left > 0; left -= largest)
            {
                piles.Add(new ItemPile(newId(), item, Math.Min(left, largest)));
            }
        }

        return piles;
    }
}
