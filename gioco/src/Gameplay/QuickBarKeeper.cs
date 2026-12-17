using System;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Inventory;

namespace Sanzen.Gameplay;

/// <summary>
/// Il rombo delle scorciatoie del personaggio di questo PC (SNZ-220): le regole sono quelle di <see cref="QuickSlots"/>, il rombo
/// sistemato lo legge e lo scrive chi lo crea (le impostazioni locali, <c>QuickBarSettings</c>). È di chi gioca su questo PC: non
/// passa per la rete; usarlo chiede a chi decide di bere, come il tasto della pozione di prima.
/// </summary>
public sealed class QuickBarKeeper(QuickSlots rules, IItemContainer inventory, QuickBar bar, Action<QuickBar> save)
{
    private readonly QuickSlots _rules = rules ?? throw new ArgumentNullException(nameof(rules));
    private readonly IItemContainer _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
    private readonly Action<QuickBar> _save = save ?? throw new ArgumentNullException(nameof(save));

    /// <summary>Il rombo sistemato, o quello da sistemare.</summary>
    public QuickBar Bar { get; private set; } = bar ?? throw new ArgumentNullException(nameof(bar));

    /// <summary>Il rombo com'è a schermo adesso.</summary>
    public QuickBar Shown => _rules.Shown(Bar, _inventory);

    /// <summary>L'oggetto del posto <paramref name="slot"/>, o <c>null</c>.</summary>
    public ItemId? ItemAt(QuickSlot slot) => _rules.ItemAt(Bar, slot, _inventory);

    /// <summary>Quanti oggetti del posto <paramref name="slot"/> ha addosso il personaggio.</summary>
    public int CountAt(QuickSlot slot) => _rules.Count(Bar, slot, _inventory);

    /// <summary>Se <paramref name="user"/> può usare adesso il posto <paramref name="slot"/>, per le regole.</summary>
    public bool CanUse(QuickSlot slot, Combatant user) => _rules.CanUse(Bar, slot, user, _inventory);

    /// <summary>Se <paramref name="item"/> può stare nel rombo.</summary>
    public bool CanHold(ItemId item) => _rules.CanHold(item);

    /// <summary><paramref name="item"/> nel posto <paramref name="slot"/>; riuscito, il rombo si scrive.</summary>
    public Result<QuickBar> Assign(QuickSlot slot, ItemId item)
    {
        var assigned = _rules.Assign(Bar, slot, item, _inventory);
        if (assigned.IsSuccess)
        {
            Keep(assigned.Value);
        }

        return assigned;
    }

    /// <summary>Il posto <paramref name="slot"/> si svuota, e il rombo si scrive.</summary>
    public void Clear(QuickSlot slot) => Keep(_rules.Clear(Bar, slot, _inventory));

    private void Keep(QuickBar bar)
    {
        if (bar.Equals(Bar))
        {
            return;
        }

        Bar = bar;
        _save(bar);
    }
}
