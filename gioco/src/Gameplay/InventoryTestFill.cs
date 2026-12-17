using Sanzen.Core.Data.Registries;
using Sanzen.Core.Rules.Inventory;

namespace Sanzen.Gameplay;

/// <summary>
/// Il comando di prova dell'inventario (T-015), solo nelle build di debug (dall'editor e nelle prove
/// headless), mai nel gioco esportato: riempie i posti con pile piene di ogni oggetto dei registri, a giro,
/// finché non entra più niente. Serve a vedere «Lo zaino è pieno» e a provare armi di classi diverse senza
/// la raccolta, che arriverà col mondo (T-034).
/// </summary>
public static class InventoryTestFill
{
    public static void Fill(ItemRules rules, ContentDb content, IItemContainer container)
    {
        var added = true;
        while (added)
        {
            added = false;
            foreach (var item in content.Items.All)
            {
                added |= rules.Add(container, item.Id, rules.MaxStackOf(item.Id)).IsSuccess;
            }
        }
    }
}
