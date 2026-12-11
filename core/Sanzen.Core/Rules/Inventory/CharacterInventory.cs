namespace Sanzen.Core.Rules.Inventory;

/// <summary>
/// L'inventario di un personaggio (T-015, D-25, RF-13): un numero fisso di posti, quello del parametro
/// <c>inventory.slots</c>. Un inventario salvato con più posti di quanti ne dica il parametro di oggi li tiene
/// tutti, perché nessun oggetto si perda se il parametro scende.
/// </summary>
public sealed class CharacterInventory : IItemContainer
{
    private readonly ItemPile?[] _slots;

    /// <summary>Un inventario di <paramref name="slotCount"/> posti, coi posti salvati in testa (se ci sono).</summary>
    public CharacterInventory(int slotCount, IEnumerable<ItemPile?>? saved = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(slotCount, 1);
        var piles = saved?.ToList() ?? [];
        _slots = new ItemPile?[Math.Max(slotCount, piles.Count)];
        piles.CopyTo(_slots);
    }

    public IReadOnlyList<ItemPile?> Slots => _slots;

    public void Set(int slot, ItemPile? pile) => _slots[slot] = pile;
}
