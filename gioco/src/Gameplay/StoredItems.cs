using System.Collections.Generic;
using System.Linq;
using Sanzen.Core.Rules.Crafting;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Save;

namespace Sanzen.Gameplay;

/// <summary>
/// I depositi delle strutture (SNZ-216) fra il salvataggio e le regole: solo un passaggio di forma fra <see cref="StructureStore"/> e
/// <see cref="StructureStores"/>, come <see cref="CarriedItems"/> per l'inventario, perché in Sanzen.Core il salvataggio non può usare le
/// regole (ARCHITETTURA §11.4). Una partita letta ha ogni pila al suo posto (<see cref="CampaignCodec.Read"/>).
/// </summary>
public static class StoredItems
{
    /// <summary>I depositi come si salvano, nell'ordine delle strutture.</summary>
    public static StructureStore[] ToSave(StructureStores stores)
    {
        System.ArgumentNullException.ThrowIfNull(stores);
        return [.. stores.All.Select(entry => new StructureStore(entry.Structure, CarriedItems.ToStacks(entry.Store)))];
    }

    /// <summary>I depositi salvati in <paramref name="stores"/>; quanti non si sono potuti mettere (una pila senza un posto giusto).</summary>
    public static int Load(StructureStores stores, IEnumerable<StructureStore> saved)
    {
        System.ArgumentNullException.ThrowIfNull(stores);
        System.ArgumentNullException.ThrowIfNull(saved);
        var refused = 0;
        foreach (var store in saved)
        {
            var piles = store.Items.Select(placed => placed is { X: { } x, Y: { } y } ? new PlacedPile(x, y, CarriedItems.ToPile(placed.Item)!) : null).ToList();
            if (piles.Any(pile => pile is null) || !stores.Load(store.StructureId, piles.OfType<PlacedPile>()))
            {
                refused++;
            }
        }

        return refused;
    }
}
