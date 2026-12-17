using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Rules.Inventory;

namespace Sanzen.Core.Rules.Crafting;

/// <summary>
/// I depositi delle strutture di lavorazione (SNZ-216): per ogni struttura che in <c>strutture.json</c> ha <c>store</c>, una griglia di
/// quella misura, con le regole dell'inventario (<see cref="CharacterInventory"/>: ogni oggetto alla sua misura, nessuna sovrapposizione).
/// Lì finisce il prodotto delle ricette della struttura, e da lì lo prende chi lo vuole nello zaino. Un deposito nasce vuoto la prima
/// volta che si chiede; chi decide (l'ospite) lo rilegge dal salvataggio con <see cref="Load"/>. Nessun ramo sulla struttura (E-1).
/// </summary>
/// <param name="structures">Il registro delle strutture, con la misura dei depositi.</param>
/// <param name="sizeOf">La misura di ogni oggetto nella griglia.</param>
public sealed class StructureStores(Registry<StructureId, StructureDef> structures, Func<ItemId, CellSize> sizeOf)
{
    private readonly Registry<StructureId, StructureDef> _structures = structures ?? throw new ArgumentNullException(nameof(structures));
    private readonly Func<ItemId, CellSize> _sizeOf = sizeOf ?? throw new ArgumentNullException(nameof(sizeOf));
    private readonly SortedDictionary<string, (StructureId Structure, CharacterInventory Store)> _stores = new(StringComparer.Ordinal);

    /// <summary>I depositi che ci sono, nell'ordine degli ID delle strutture.</summary>
    public IReadOnlyList<(StructureId Structure, CharacterInventory Store)> All => [.. _stores.Values];

    /// <summary>Il deposito della struttura <paramref name="structure"/>; <c>null</c> se non c'è o non ha deposito.</summary>
    public CharacterInventory? Of(StructureId structure)
    {
        if (_stores.TryGetValue(structure.Value, out var known))
        {
            return known.Store;
        }

        if (!_structures.TryGet(structure, out var definition) || definition.Store is not { } size)
        {
            return null;
        }

        var store = new CharacterInventory(size.Width, size.Height, _sizeOf);
        _stores[structure.Value] = (structure, store);
        return store;
    }

    /// <summary>
    /// Il deposito della struttura <paramref name="structure"/> diventa <paramref name="placed"/>, al posto di ciò che aveva. Falso, e niente
    /// cambia, se la struttura non ha deposito o una pila esce dalla griglia o ne copre un'altra.
    /// </summary>
    public bool Load(StructureId structure, IEnumerable<PlacedPile> placed)
    {
        ArgumentNullException.ThrowIfNull(placed);
        if (Of(structure) is not { } store || CharacterInventory.Read(store.Width, store.Height, _sizeOf, placed) is not { } read)
        {
            return false;
        }

        for (var slot = 0; slot < store.Slots.Count; slot++)
        {
            store.Set(slot, null);
        }

        foreach (var pile in read.Placed)
        {
            store.Set(store.SlotAt(pile.X, pile.Y), pile.Pile);
        }

        return true;
    }
}
