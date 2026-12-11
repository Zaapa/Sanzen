using Sanzen.Core.Rules.Inventory;

namespace Sanzen.Core.Tests.Rules.Inventory;

/// <summary>
/// Un contenitore di prova che non è l'inventario: tiene le pile in un dizionario per posto, con un numero
/// di posti suo. Le regole lo trattano come ogni <see cref="IItemContainer"/>.
/// </summary>
internal sealed class TestChest(int slotCount) : IItemContainer
{
    private readonly Dictionary<int, ItemPile> _byPlace = [];

    public IReadOnlyList<ItemPile?> Slots => [.. Enumerable.Range(0, slotCount).Select(place => _byPlace.GetValueOrDefault(place))];

    public void Set(int slot, ItemPile? pile)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(slot, slotCount);
        if (pile is null)
        {
            _byPlace.Remove(slot);
        }
        else
        {
            _byPlace[slot] = pile;
        }
    }
}
