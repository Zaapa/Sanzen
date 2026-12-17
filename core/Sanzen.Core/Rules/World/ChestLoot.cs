using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Rules.World;

/// <summary>
/// Che cosa c'è in una cassa quando si riempie (SNZ-241): tante voci quante dice <see cref="GatheringDef.Draws"/> della cassa, ognuna
/// scelta col suo peso dalla tabella del bottino del luogo (nel dungeon quella del piano, <c>Sim/ChestFill</c>). Una tabella vuota, o una
/// cassa senza <c>draws</c>, dà una cassa vuota. Il caso arriva da fuori: <c>below(n)</c> è un intero fra 0 (compreso) e <c>n</c>.
/// </summary>
public static class ChestLoot
{
    /// <summary>Le voci tirate, nell'ordine; due volte lo stesso oggetto restano due voci.</summary>
    public static IReadOnlyList<(ItemId Item, int Quantity)> Roll(GatheringDef chest, IReadOnlyList<BiomeLootDef> table, Func<int, int> below)
    {
        ArgumentNullException.ThrowIfNull(chest);
        ArgumentNullException.ThrowIfNull(table);
        ArgumentNullException.ThrowIfNull(below);
        var total = table.Sum(entry => Math.Max(0, entry.Weight));
        if (chest.Draws is not { Count: > 0 } draws || total <= 0)
        {
            return [];
        }

        var count = draws[0] + below(draws[^1] - draws[0] + 1);
        var rolled = new List<(ItemId, int)>();
        for (var draw = 0; draw < count; draw++)
        {
            var left = below(total);
            foreach (var entry in table)
            {
                left -= Math.Max(0, entry.Weight);
                if (left < 0)
                {
                    rolled.Add((entry.ItemId, entry.Count));
                    break;
                }
            }
        }

        return rolled;
    }
}
