using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;

namespace Sanzen.Core.Rules.Inventory;

/// <summary>Il valore confrontato di un oggetto (SNZ-216).</summary>
public enum ComparedStat
{
    /// <summary>Il danno di un'arma.</summary>
    Damage,

    /// <summary>La difesa (la riduzione del danno subito) di un'armatura.</summary>
    Defense,

    /// <summary>La cura di una pozione.</summary>
    Heal,
}

/// <summary>Un valore di un oggetto (<paramref name="Value"/>) e quello di ciò che si indossa nello stesso posto (<paramref name="Worn"/>, <c>null</c> se niente).</summary>
public sealed record StatComparison(ComparedStat Stat, int Value, int? Worn)
{
    /// <summary>Quanto è meglio (o peggio, sotto 0) di ciò che si indossa; <c>null</c> senza niente da confrontare.</summary>
    public int? Difference => Worn is { } worn ? Value - worn : null;
}

/// <summary>
/// I valori di un oggetto confrontati con ciò che si indossa (SNZ-216), per la schermata della lavorazione: un'arma col danno del pezzo
/// indossato nel suo posto, un'armatura con la difesa del pezzo nel suo posto (SNZ-209: l'elmo con l'elmo); una pozione dice la sua cura,
/// che non si indossa. Un materiale niente.
/// </summary>
public static class ItemComparison
{
    public static IReadOnlyList<StatComparison> Against(ItemDef item, CharacterEquipment equipment, Registry<ItemId, ItemDef> items)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(equipment);
        ArgumentNullException.ThrowIfNull(items);
        int? Worn(EquipmentSlot slot, Func<ItemDef, int> value) => equipment[slot] is { } pile && items.TryGet(pile.ItemId, out var worn) ? value(worn) : null;
        return item.Kind switch
        {
            ItemKind.Weapon => [new StatComparison(ComparedStat.Damage, item.Damage, Worn(item.Slot ?? EquipmentSlot.Weapon, worn => worn.Damage))],
            ItemKind.Armor => [new StatComparison(ComparedStat.Defense, item.DamageReduction, Worn(item.Slot ?? EquipmentSlot.Chest, worn => worn.DamageReduction))],
            ItemKind.Potion when item.Heal > 0 => [new StatComparison(ComparedStat.Heal, item.Heal, null)],
            _ => [],
        };
    }
}
