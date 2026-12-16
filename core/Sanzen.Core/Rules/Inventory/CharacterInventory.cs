using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Data.Registries;

namespace Sanzen.Core.Rules.Inventory;

/// <summary>
/// L'inventario di un personaggio (T-015, D-25, RF-13), a griglia dalla SNZ-198: <c>inventory.width</c> × <c>inventory.height</c> celle.
/// Ogni oggetto occupa le celle della sua misura (<see cref="ItemDef.Size"/>), a forma fissa, e la sua pila sta nella cella in alto a
/// sinistra: i posti (<see cref="Slots"/>) sono le celle in ordine di lettura, e una cella coperta da una pila che comincia altrove è
/// vuota come posto ma non libera (<see cref="Fits"/>, <see cref="CoveredBy"/>). Due pile non si sovrappongono mai e nessuna esce
/// dalla griglia: <see cref="Set"/> lo rifiuta come difetto, <see cref="Read"/> come inventario che non torna.
/// </summary>
public sealed class CharacterInventory : IItemContainer
{
    private readonly CellGrid _shape;
    private readonly Func<ItemId, CellSize> _sizeOf;
    private readonly ItemPile?[] _anchors;

    /// <summary>
    /// Un inventario di <paramref name="width"/> × <paramref name="height"/> celle; <paramref name="cells"/>, se c'è, dice la pila di
    /// ogni cella in ordine di lettura (la cella in alto a sinistra della pila). Pile che si sovrappongono o escono dalla griglia sono un
    /// difetto (<see cref="ArgumentException"/>).
    /// </summary>
    public CharacterInventory(int width, int height, Func<ItemId, CellSize> sizeOf, IEnumerable<ItemPile?>? cells = null)
    {
        ArgumentNullException.ThrowIfNull(sizeOf);
        _shape = new CellGrid(width, height);
        _sizeOf = sizeOf;
        _anchors = new ItemPile?[_shape.Count];
        var index = 0;
        foreach (var pile in cells ?? [])
        {
            if (index >= _anchors.Length)
            {
                throw new ArgumentException($"Più di {_anchors.Length} celle per una griglia {width}×{height}.", nameof(cells));
            }

            if (pile is not null)
            {
                Set(index, pile);
            }

            index++;
        }
    }

    public int Width => _shape.Width;

    public int Height => _shape.Height;

    /// <summary>Le celle in ordine di lettura: in ognuna la pila che comincia lì, o <c>null</c>.</summary>
    public IReadOnlyList<ItemPile?> Slots => _anchors;

    /// <summary>Le pile coi loro posti, in ordine di lettura.</summary>
    public IReadOnlyList<PlacedPile> Placed => [.. _anchors
        .Select((pile, slot) => (pile, slot))
        .Where(pair => pair.pile is not null)
        .Select(pair => new PlacedPile(_shape.PositionOf(pair.slot).X, _shape.PositionOf(pair.slot).Y, pair.pile!))];

    /// <summary>L'inventario di un personaggio vuoto, con la griglia dei parametri e le misure degli oggetti dai loro dati.</summary>
    public static CharacterInventory Empty(Registry<ItemId, ItemDef> items, InventoryParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentNullException.ThrowIfNull(parameters);
        return new CharacterInventory(parameters.Width, parameters.Height, id => items.Get(id).Size);
    }

    /// <summary>
    /// L'inventario con le pile <paramref name="placed"/> nei loro posti, o <c>null</c> se una esce dalla griglia o copre un'altra:
    /// così l'ospite legge un inventario che arriva da fuori (un rapporto del client).
    /// </summary>
    public static CharacterInventory? Read(int width, int height, Func<ItemId, CellSize> sizeOf, IEnumerable<PlacedPile?> placed)
    {
        ArgumentNullException.ThrowIfNull(placed);
        var inventory = new CharacterInventory(width, height, sizeOf);
        foreach (var entry in placed)
        {
            if (entry is null || entry.X < 0 || entry.X >= width || entry.Y < 0 || entry.Y >= height)
            {
                return null;
            }

            var slot = inventory._shape.CellOf(entry.X, entry.Y);
            if (!inventory.Fits(slot, entry.Pile.ItemId))
            {
                return null;
            }

            inventory._anchors[slot] = entry.Pile;
        }

        return inventory;
    }

    /// <summary>La colonna e la riga del posto <paramref name="slot"/>.</summary>
    public (int X, int Y) PositionOf(int slot) => _shape.PositionOf(slot);

    /// <summary>Il posto della colonna <paramref name="x"/> e della riga <paramref name="y"/>.</summary>
    public int SlotAt(int x, int y) => _shape.CellOf(x, y);

    /// <summary>La misura di un oggetto nella griglia.</summary>
    public CellSize SizeOf(ItemId itemId) => _sizeOf(itemId);

    /// <summary>
    /// Vero se <paramref name="itemId"/> sta col suo angolo in <paramref name="slot"/> tutto nella griglia e su celle libere, senza
    /// contare la pila del posto <paramref name="except"/> (quella che si sposta).
    /// </summary>
    public bool Fits(int slot, ItemId itemId, int? except = null) => Occupied(except).IsFree(slot, _sizeOf(itemId));

    /// <summary>Il posto della pila che copre la cella <paramref name="cell"/>, o <c>null</c> se la cella è libera.</summary>
    public int? CoveredBy(int cell)
    {
        for (var slot = 0; slot < _anchors.Length; slot++)
        {
            if (_anchors[slot] is { } pile && _shape.Cells(slot, _sizeOf(pile.ItemId)).Contains(cell))
            {
                return slot;
            }
        }

        return null;
    }

    /// <summary>
    /// Mette <paramref name="pile"/> col suo angolo nel posto <paramref name="slot"/>, al posto di quella che c'era, o lo vuota con
    /// <c>null</c>. Una pila che lì non entra è un difetto (<see cref="ArgumentException"/>): le regole guardano prima <see cref="Fits"/>.
    /// </summary>
    public void Set(int slot, ItemPile? pile)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(slot);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(slot, _anchors.Length);
        if (pile is not null && !Fits(slot, pile.ItemId, except: slot))
        {
            var size = _sizeOf(pile.ItemId);
            throw new ArgumentException($"{pile.ItemId.Value} ({size.Width}×{size.Height}) non entra nel posto {slot} della griglia {Width}×{Height}.", nameof(pile));
        }

        _anchors[slot] = pile;
    }

    /// <summary>Una copia, con le stesse pile negli stessi posti.</summary>
    public CharacterInventory Copy() => new(Width, Height, _sizeOf, _anchors);

    private CellGrid Occupied(int? except)
    {
        var grid = new CellGrid(Width, Height);
        for (var slot = 0; slot < _anchors.Length; slot++)
        {
            if (slot != except && _anchors[slot] is { } pile)
            {
                grid.Mark(slot, _sizeOf(pile.ItemId));
            }
        }

        return grid;
    }
}
