using System.Collections.Generic;
using System.Linq;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Rules.Crafting;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Rules.World;
using Sanzen.Core.Save;

namespace Sanzen.Gameplay;

/// <summary>
/// I depositi delle strutture (SNZ-216) e le casse (SNZ-241) fra il salvataggio e le regole: solo un passaggio di forma fra
/// <see cref="StructureStore"/> e <see cref="StructureStores"/>, e fra <see cref="CampaignChest"/> e <see cref="Chests"/>, come <see cref="CarriedItems"/> per l'inventario, perché in Sanzen.Core il salvataggio non può usare le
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

    /// <summary>Le casse come si salvano, nell'ordine delle chiavi (SNZ-241).</summary>
    public static CampaignChest[] ToSave(Chests chests)
    {
        System.ArgumentNullException.ThrowIfNull(chests);
        return [.. chests.All.Select(chest => new CampaignChest(chest.Key, chest.Definition, chest.Week, CarriedItems.ToStacks(chest.Items)))];
    }

    /// <summary>
    /// Le casse salvate in <paramref name="chests"/>, ognuna nella griglia della sua voce (<paramref name="content"/>); quante non si sono potute
    /// mettere. Una partita letta ha ogni pila al suo posto e solo voci che sono casse (<see cref="CampaignCodec.Read"/>).
    /// </summary>
    public static int Load(Chests chests, IEnumerable<CampaignChest> saved, ContentDb content)
    {
        System.ArgumentNullException.ThrowIfNull(chests);
        System.ArgumentNullException.ThrowIfNull(saved);
        System.ArgumentNullException.ThrowIfNull(content);
        var refused = 0;
        foreach (var chest in saved)
        {
            var piles = chest.Items.Select(placed => placed is { X: { } x, Y: { } y } ? new PlacedPile(x, y, CarriedItems.ToPile(placed.Item)!) : null).ToList();
            if (!content.Gatherings.TryGet(chest.GatheringId, out var definition) || definition.Store is not { } size || piles.Any(pile => pile is null)
                || !chests.Load(chest.Key, chest.GatheringId, chest.Week, size.Width, size.Height, piles.OfType<PlacedPile>()))
            {
                refused++;
            }
        }

        return refused;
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
