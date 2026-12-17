using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Rules.Inventory;

namespace Sanzen.Core.Rules.World;

/// <summary>
/// La grande cassa del gruppo raccoglie da sola le cose comuni di chi arriva nel suo luogo (SNZ-254): dallo zaino vanno nella cassa gli
/// oggetti che la regola della cassa prende (<see cref="ChestDepositDef"/>: per tipo, e ogni oggetto può dire altro col suo
/// <see cref="ItemDef.Deposit"/>), tranne i primi di ogni oggetto dei tipi che restano in parte (le pozioni della cintura). Ogni pila va
/// prima sopra le pile uguali della cassa, poi nel primo posto dove entra (<see cref="ItemRules.Move"/>); ciò che non entra resta nello
/// zaino, dov'era. Nessun ramo sull'oggetto (E-1): lo dicono i dati.
/// </summary>
/// <param name="rules">Le regole delle pile e dei posti.</param>
/// <param name="items">Gli oggetti, coi loro tipi e il loro <c>deposit</c>.</param>
public sealed class ChestDeposits(ItemRules rules, Registry<ItemId, ItemDef> items)
{
    private readonly ItemRules _rules = rules ?? throw new ArgumentNullException(nameof(rules));
    private readonly Registry<ItemId, ItemDef> _items = items ?? throw new ArgumentNullException(nameof(items));

    /// <summary>Se la regola <paramref name="rule"/> prende l'oggetto <paramref name="item"/>: lo dice l'oggetto, se no il suo tipo.</summary>
    public bool Takes(ChestDepositDef rule, ItemId item)
    {
        ArgumentNullException.ThrowIfNull(rule);
        return _items.TryGet(item, out var definition) && (definition.Deposit ?? rule.Kinds.Contains(definition.Kind));
    }

    /// <summary>
    /// Mette nella cassa <paramref name="chest"/> ciò che la regola <paramref name="rule"/> prende dallo zaino <paramref name="from"/>,
    /// pila per pila in ordine di posto: l'esito dice che cosa è uscito da ogni posto, che cosa è entrato e che cosa non è entrato.
    /// </summary>
    public ChestDeposit Put(IItemContainer from, Chest chest, ChestDepositDef rule)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(chest);
        ArgumentNullException.ThrowIfNull(rule);
        var kept = new Dictionary<ItemId, int>();
        var taken = new List<DepositedPile>();
        var deposited = new List<ItemCount>();
        var left = new List<ItemCount>();
        for (var slot = 0; slot < from.Slots.Count; slot++)
        {
            if (from.Slots[slot] is not { } pile || !Takes(rule, pile.ItemId))
            {
                continue;
            }

            // I primi di ogni oggetto, quanti ne dice il suo tipo, restano: le pozioni della cintura.
            var keep = Math.Min(pile.Quantity, Math.Max(0, rule.KeptOf(_items.Get(pile.ItemId).Kind) - kept.GetValueOrDefault(pile.ItemId)));
            kept[pile.ItemId] = kept.GetValueOrDefault(pile.ItemId) + keep;
            var wanted = pile.Quantity - keep;
            if (wanted == 0)
            {
                continue;
            }

            var moved = _rules.Move(from, slot, wanted, chest.Items);
            var count = moved.IsSuccess ? moved.Value : 0;
            if (count > 0)
            {
                taken.Add(new DepositedPile(slot, pile with { Quantity = count }));
                Add(deposited, pile.ItemId, count);
            }

            if (count < wanted)
            {
                Add(left, pile.ItemId, wanted - count);
            }
        }

        return new ChestDeposit(taken, deposited, left);
    }

    private static void Add(List<ItemCount> counts, ItemId item, int quantity)
    {
        var index = counts.FindIndex(count => count.ItemId == item);
        if (index < 0)
        {
            counts.Add(new ItemCount(item, quantity));
        }
        else
        {
            counts[index] = counts[index] with { Quantity = counts[index].Quantity + quantity };
        }
    }
}
