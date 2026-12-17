using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Rules.Inventory;

namespace Sanzen.Core.Rules.World;

/// <summary>
/// Le casse dei luoghi (SNZ-241): una griglia per cassa, con le regole dell'inventario (<see cref="CharacterInventory"/>: ogni oggetto alla
/// sua misura, nessuna sovrapposizione), da cui si prende e in cui si mette. Una cassa nasce la prima volta che si apre (<see cref="Open"/>),
/// piena di ciò che dà il suo luogo; nel dungeon si riempie di nuovo quando cambia la settimana del piano (il reset), altrove resta
/// com'è. Chi decide (l'ospite, o da soli questo PC) tiene quelle vere e le rilegge dal salvataggio con <see cref="Load"/>; un client tiene
/// quelle che l'ospite gli dice, con lo stesso <see cref="Load"/>. Nessun ramo sulla cassa (E-1).
/// </summary>
/// <param name="rules">Le regole delle pile e dei posti.</param>
/// <param name="sizeOf">La misura di ogni oggetto nella griglia.</param>
public sealed class Chests(ItemRules rules, Func<ItemId, CellSize> sizeOf)
{
    private readonly ItemRules _rules = rules ?? throw new ArgumentNullException(nameof(rules));
    private readonly Func<ItemId, CellSize> _sizeOf = sizeOf ?? throw new ArgumentNullException(nameof(sizeOf));
    private readonly SortedDictionary<string, Chest> _chests = new(StringComparer.Ordinal);

    /// <summary>Le casse che ci sono, nell'ordine delle chiavi: si salvano così.</summary>
    public IReadOnlyList<Chest> All => [.. _chests.Values];

    /// <summary>La cassa <paramref name="key"/>, se c'è.</summary>
    public Chest? Of(string key) => _chests.GetValueOrDefault(key);

    /// <summary>
    /// La cassa <paramref name="key"/>, della voce <paramref name="definition"/> e della settimana <paramref name="week"/>: quella che c'è
    /// se è della stessa settimana, se no una nuova, piena delle pile di <paramref name="fill"/> nell'ordine (ciò che non entra non c'è).
    /// Una voce che non è una cassa è un difetto (<see cref="ArgumentException"/>).
    /// </summary>
    public Chest Open(string key, GatheringDef definition, long? week, Func<IReadOnlyList<ItemPile>> fill)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(fill);
        if (_chests.TryGetValue(key, out var known) && known.Week == week)
        {
            return known;
        }

        var size = definition.Store ?? throw new ArgumentException($"{definition.Id.Value} non è una cassa.", nameof(definition));
        var items = new CharacterInventory(size.Width, size.Height, _sizeOf);
        foreach (var pile in fill())
        {
            _rules.Apply(new InventoryChange(0, null, pile), items);
        }

        var chest = new Chest(key, definition.Id, week, items);
        _chests[key] = chest;
        return chest;
    }

    /// <summary>
    /// La cassa <paramref name="key"/> diventa una griglia di <paramref name="width"/> × <paramref name="height"/> con <paramref name="placed"/>,
    /// al posto di ciò che aveva: dal salvataggio, o sul client da ciò che dice l'ospite. Falso, e niente cambia, se una pila esce dalla
    /// griglia o ne copre un'altra.
    /// </summary>
    public bool Load(string key, GatheringId definition, long? week, int width, int height, IEnumerable<PlacedPile> placed)
    {
        ArgumentNullException.ThrowIfNull(key);
        ArgumentNullException.ThrowIfNull(placed);
        if (width < 1 || height < 1 || CharacterInventory.Read(width, height, _sizeOf, placed) is not { } read)
        {
            return false;
        }

        _chests[key] = new Chest(key, definition, week, read);
        return true;
    }

    /// <summary>
    /// Mette in <paramref name="to"/> la pila del posto <paramref name="slot"/> della cassa, vista come <paramref name="seenQuantity"/>
    /// <paramref name="seen"/>: tutta, o quanto entra (il resto resta nella cassa). Se la pila non è più quella vista l'esito è
    /// <see cref="ChestErrorCodes.Changed"/>, se non entra niente <see cref="InventoryErrorCodes.InventoryFull"/>, e niente cambia.
    /// </summary>
    public Result<ItemPile> Take(Chest chest, int slot, ItemId seen, int seenQuantity, IItemContainer to)
    {
        ArgumentNullException.ThrowIfNull(chest);
        ArgumentNullException.ThrowIfNull(to);
        var items = chest.Items;
        if (slot < 0 || slot >= items.Slots.Count || items.Slots[slot] is not { } pile || pile.ItemId != seen || pile.Quantity != seenQuantity)
        {
            return Result<ItemPile>.Failure([new Error(ChestErrorCodes.Changed, $"{chest.Key} posto {slot}: {seen.Value} ×{seenQuantity}")]);
        }

        return TakeFrom(items, slot, pile, to);
    }

    /// <summary>
    /// Mette in <paramref name="to"/> tutto ciò che entra della cassa, pila per pila in ordine di posto: le pile prese, nell'ordine. Se non
    /// entra niente l'esito è <see cref="InventoryErrorCodes.InventoryFull"/>; una cassa vuota dà una lista vuota.
    /// </summary>
    public Result<IReadOnlyList<ItemPile>> TakeAll(Chest chest, IItemContainer to)
    {
        ArgumentNullException.ThrowIfNull(chest);
        ArgumentNullException.ThrowIfNull(to);
        var taken = new List<ItemPile>();
        var any = false;
        for (var slot = 0; slot < chest.Items.Slots.Count; slot++)
        {
            if (chest.Items.Slots[slot] is not { } pile)
            {
                continue;
            }

            any = true;
            if (TakeFrom(chest.Items, slot, pile, to) is { IsSuccess: true } one)
            {
                taken.Add(one.Value);
            }
        }

        return any && taken.Count == 0
            ? Result<IReadOnlyList<ItemPile>>.Failure([new Error(InventoryErrorCodes.InventoryFull, $"{chest.Key}: non entra niente")])
            : Result<IReadOnlyList<ItemPile>>.Success(taken);
    }

    /// <summary>
    /// Mette nella cassa la pila del posto <paramref name="slot"/> di <paramref name="from"/>, vista come <paramref name="seenQuantity"/>
    /// <paramref name="seen"/>: tutta, o quanto entra (sopra le pile dello stesso oggetto, poi nel primo posto libero); il resto resta dov'era.
    /// L'esito è ciò che è entrato. Se la pila non è più quella vista l'esito è <see cref="ChestErrorCodes.Changed"/>, se non entra niente
    /// <see cref="ChestErrorCodes.Full"/>, e niente cambia.
    /// </summary>
    public Result<ItemPile> Put(IItemContainer from, int slot, ItemId seen, int seenQuantity, Chest chest)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(chest);
        if (slot < 0 || slot >= from.Slots.Count || from.Slots[slot] is not { } pile || pile.ItemId != seen || pile.Quantity != seenQuantity)
        {
            return Result<ItemPile>.Failure([new Error(ChestErrorCodes.Changed, $"zaino posto {slot}: {seen.Value} ×{seenQuantity}")]);
        }

        var moved = _rules.Move(from, slot, pile.Quantity, chest.Items);
        return moved.IsSuccess
            ? Result<ItemPile>.Success(pile with { Quantity = moved.Value })
            : Result<ItemPile>.Failure([new Error(ChestErrorCodes.Full, $"{chest.Key}: {seen.Value} non entra")]);
    }

    // La pila entra in «to» come un cambio deciso dall'ospite: il client la rimette nello stesso posto (InventoryLedger.Added).
    private Result<ItemPile> TakeFrom(CharacterInventory items, int slot, ItemPile pile, IItemContainer to)
    {
        var refused = _rules.Apply(new InventoryChange(0, null, pile), to);
        var placed = refused.IsSuccess ? pile.Quantity - refused.Value : 0;
        if (placed == 0)
        {
            return Result<ItemPile>.Failure([new Error(InventoryErrorCodes.InventoryFull, $"{pile.ItemId.Value} non entra")]);
        }

        items.Set(slot, placed == pile.Quantity ? null : pile with { Quantity = pile.Quantity - placed });
        return Result<ItemPile>.Success(pile with { Quantity = placed });
    }
}
