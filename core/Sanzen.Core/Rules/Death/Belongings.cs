using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Rules.Inventory;

namespace Sanzen.Core.Rules.Death;

/// <summary>
/// Ciò che un personaggio ha addosso, alla morte (SNZ-42, D-22): tutto passa al corpo, l'inventario e l'equipaggiamento restano
/// vuoti. Il livello e l'esperienza non sono qui, e non cambiano.
/// </summary>
public static class Belongings
{
    /// <summary>
    /// Toglie tutto: l'inventario resta coi suoi posti, vuoti, e niente è indossato. L'esito è ciò che c'era, nell'ordine dei posti,
    /// poi ciò che era indossato, nell'ordine dei posti dell'equipaggiamento (<see cref="EquipmentSlot"/>).
    /// </summary>
    public static IReadOnlyList<ItemPile> Strip(CharacterInventory inventory, CharacterEquipment equipment)
    {
        ArgumentNullException.ThrowIfNull(inventory);
        ArgumentNullException.ThrowIfNull(equipment);
        var taken = new List<ItemPile>();
        for (var slot = 0; slot < inventory.Slots.Count; slot++)
        {
            if (inventory.Slots[slot] is { } pile)
            {
                taken.Add(pile);
                inventory.Set(slot, null);
            }
        }

        foreach (var (slot, worn) in equipment.Worn.ToList())
        {
            taken.Add(worn);
            equipment.Set(slot, null);
        }

        return taken;
    }
}
