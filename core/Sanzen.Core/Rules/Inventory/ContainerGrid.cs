using Sanzen.Core.Common;
using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Rules.Inventory;

/// <summary>
/// Un contenitore che si guarda a griglia e da cui si prende (SNZ-240): il corpo di un morto, e poi una cassa (SNZ-241). Ciò che porta
/// è una lista, nell'ordine che decide l'ospite; qui la si mette in una griglia larga quanto si chiede, pila per pila nell'ordine della
/// lista, ognuna nel primo posto in ordine di lettura dove entrano tutte le sue celle, con le righe che servono (almeno quelle chieste).
/// Dalla stessa lista viene sempre la stessa griglia: chi guarda lo stesso contenitore, su ogni PC, vede le stesse pile negli stessi
/// posti, e una presa chiede la pila per il suo numero nella lista (<see cref="SourceOf"/>), come prima.
/// </summary>
public sealed class ContainerGrid
{
    private readonly Dictionary<int, int> _sources;

    private ContainerGrid(CharacterInventory grid, Dictionary<int, int> sources)
    {
        Grid = grid;
        _sources = sources;
    }

    /// <summary>La griglia, con le pile nei loro posti: si guarda e non si cambia.</summary>
    public CharacterInventory Grid { get; }

    /// <summary>Il numero nella lista della pila che comincia nel posto <paramref name="slot"/>, o <c>null</c>.</summary>
    public int? SourceOf(int slot) => _sources.TryGetValue(slot, out var index) ? index : null;

    /// <summary>Il posto della griglia dove comincia la pila numero <paramref name="index"/> della lista, o <c>null</c>.</summary>
    public int? SlotOf(int index)
    {
        foreach (var (slot, source) in _sources)
        {
            if (source == index)
            {
                return slot;
            }
        }

        return null;
    }

    /// <summary>
    /// La griglia di un contenitore che ha già i suoi posti (SNZ-241, una cassa): una copia di <paramref name="grid"/>, e il numero di ogni pila
    /// è il suo posto, così una presa chiede la pila per il posto in cui sta.
    /// </summary>
    public static ContainerGrid Of(CharacterInventory grid)
    {
        ArgumentNullException.ThrowIfNull(grid);
        var sources = new Dictionary<int, int>();
        for (var slot = 0; slot < grid.Slots.Count; slot++)
        {
            if (grid.Slots[slot] is not null)
            {
                sources[slot] = slot;
            }
        }

        return new ContainerGrid(grid.Copy(), sources);
    }

    /// <summary>
    /// Mette <paramref name="items"/> in una griglia di <paramref name="width"/> colonne (di più, se un oggetto è più largo) e di almeno
    /// <paramref name="minHeight"/> righe, con le misure di <paramref name="sizeOf"/>.
    /// </summary>
    public static ContainerGrid Lay(IReadOnlyList<ItemPile> items, Func<ItemId, CellSize> sizeOf, int width, int minHeight)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(sizeOf);
        var columns = Math.Max(1, width);
        foreach (var pile in items)
        {
            columns = Math.Max(columns, sizeOf(pile.ItemId).Width);
        }

        // Con una riga in più per oggetto entra sempre tutto: si cerca la prima altezza che basta.
        for (var rows = Math.Max(1, minHeight); ; rows++)
        {
            if (TryLay(items, sizeOf, columns, rows) is { } laid)
            {
                return laid;
            }
        }
    }

    private static ContainerGrid? TryLay(IReadOnlyList<ItemPile> items, Func<ItemId, CellSize> sizeOf, int width, int height)
    {
        var grid = new CharacterInventory(width, height, sizeOf);
        var sources = new Dictionary<int, int>();
        for (var index = 0; index < items.Count; index++)
        {
            var pile = items[index];
            var slot = Enumerable.Range(0, width * height).Cast<int?>().FirstOrDefault(free => grid.Fits(free!.Value, pile.ItemId));
            if (slot is not { } found)
            {
                return null;
            }

            grid.Set(found, pile);
            sources[found] = index;
        }

        return new ContainerGrid(grid, sources);
    }
}
