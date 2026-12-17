using Sanzen.Core.Common;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Rules.Inventory;

namespace Sanzen.Core.Rules.Combat;

/// <summary>
/// Le regole del rombo delle scorciatoie (SNZ-220), che prende il posto della cintura delle pozioni: in un posto va un
/// consumabile (oggi le pozioni da bere di <see cref="Potions"/>; gli oggetti da lancio arriveranno coi loro dati), col numero
/// di quanti se ne hanno addosso; usarlo lo consuma con le regole del suo tipo. Finché il giocatore non sistema il rombo, i posti
/// mostrano i consumabili che ha, nell'ordine dell'inventario; sistemato, un posto tiene il suo oggetto anche quando finisce.
/// </summary>
public sealed class QuickSlots(Potions potions)
{
    private readonly Potions _potions = potions ?? throw new ArgumentNullException(nameof(potions));

    /// <summary>Se <paramref name="item"/> può stare nel rombo.</summary>
    public bool CanHold(ItemId item) => _potions.IsDrinkable(item);

    /// <summary>Il rombo com'è a schermo: quello sistemato, o i consumabili di <paramref name="container"/> nell'ordine dei posti.</summary>
    public QuickBar Shown(QuickBar bar, IItemContainer container)
    {
        ArgumentNullException.ThrowIfNull(bar);
        ArgumentNullException.ThrowIfNull(container);
        if (bar.Arranged)
        {
            return bar;
        }

        // Mostrato, non sistemato: il giocatore non ha ancora scelto.
        var shown = new ItemId?[QuickBar.Size];
        var count = 0;
        foreach (var pile in container.Slots)
        {
            if (count < QuickBar.Size && pile is not null && CanHold(pile.ItemId) && Array.IndexOf(shown, pile.ItemId, 0, count) < 0)
            {
                shown[count++] = pile.ItemId;
            }
        }

        return QuickBar.Showing(shown);
    }

    /// <summary>
    /// <paramref name="item"/> nel posto <paramref name="slot"/> del rombo com'è a schermo: se era già in un altro posto, i due si
    /// scambiano. Un oggetto che non è un consumabile non entra (<see cref="InventoryErrorCodes.NotQuickItem"/>).
    /// </summary>
    public Result<QuickBar> Assign(QuickBar bar, QuickSlot slot, ItemId item, IItemContainer container)
    {
        if (!CanHold(item))
        {
            return Result<QuickBar>.Failure([new Error(InventoryErrorCodes.NotQuickItem, $"{item.Value} non è un consumabile")]);
        }

        var shown = Arrange(bar, container);
        var previous = shown[slot];
        for (var other = 0; other < QuickBar.Size; other++)
        {
            if ((QuickSlot)other != slot && shown[(QuickSlot)other] == item)
            {
                shown = shown.With((QuickSlot)other, previous);
            }
        }

        return Result<QuickBar>.Success(shown.With(slot, item));
    }

    /// <summary>Il rombo com'è a schermo, sistemato, col posto <paramref name="slot"/> vuoto.</summary>
    public QuickBar Clear(QuickBar bar, QuickSlot slot, IItemContainer container) => Arrange(bar, container).With(slot, null);

    /// <summary>
    /// L'oggetto del posto <paramref name="slot"/> del rombo com'è a schermo, come <see cref="Shown"/> ma senza crearne uno: l'HUD lo
    /// chiede a ogni fotogramma.
    /// </summary>
    public ItemId? ItemAt(QuickBar bar, QuickSlot slot, IItemContainer container)
    {
        ArgumentNullException.ThrowIfNull(bar);
        ArgumentNullException.ThrowIfNull(container);
        if (bar.Arranged)
        {
            return bar[slot];
        }

        // Il consumabile numero «slot», contando una volta sola ogni oggetto, nell'ordine dell'inventario.
        var seen = 0;
        for (var i = 0; i < container.Slots.Count; i++)
        {
            if (container.Slots[i] is not { } pile || !CanHold(pile.ItemId) || SeenBefore(container, i, pile.ItemId))
            {
                continue;
            }

            if (seen++ == (int)slot)
            {
                return pile.ItemId;
            }
        }

        return null;
    }

    /// <summary>Quanti oggetti del posto <paramref name="slot"/> ci sono in <paramref name="container"/>.</summary>
    public int Count(QuickBar bar, QuickSlot slot, IItemContainer container) =>
        ItemAt(bar, slot, container) is { } item ? _potions.Count(container, item) : 0;

    /// <summary>Se <paramref name="user"/> può usare adesso il posto <paramref name="slot"/>.</summary>
    public bool CanUse(QuickBar bar, QuickSlot slot, Combatant user, IItemContainer container) =>
        ItemAt(bar, slot, container) is { } item && _potions.CanDrink(user, container, item);

    /// <summary><paramref name="user"/> usa il posto <paramref name="slot"/>: consuma uno dei suoi oggetti; l'esito dice quale.</summary>
    public Result<ItemId> Use(QuickBar bar, QuickSlot slot, Combatant user, IItemContainer container)
    {
        ArgumentNullException.ThrowIfNull(user);
        return ItemAt(bar, slot, container) is { } item
            ? _potions.Drink(user, container, item)
            : Result<ItemId>.Failure([new Error(CombatErrorCodes.QuickSlotEmpty, $"il posto {slot} del rombo è vuoto")]);
    }

    private static bool SeenBefore(IItemContainer container, int index, ItemId item)
    {
        for (var i = 0; i < index; i++)
        {
            if (container.Slots[i]?.ItemId == item)
            {
                return true;
            }
        }

        return false;
    }

    // Il rombo a schermo, che il giocatore comincia a sistemare.
    private QuickBar Arrange(QuickBar bar, IItemContainer container) => QuickBar.Of(Shown(bar, container).Items);
}
