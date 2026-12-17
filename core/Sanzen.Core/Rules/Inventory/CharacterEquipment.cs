using Sanzen.Core.Data.Definitions;

namespace Sanzen.Core.Rules.Inventory;

/// <summary>
/// Ciò che il personaggio indossa (T-015, SNZ-209): per ognuno degli otto posti (<see cref="EquipmentSlot"/>) una pila da <b>un</b>
/// oggetto o niente; una pila da più di uno è un difetto (<see cref="ArgumentException"/>), così togliere o cambiare non può posarne solo
/// una parte. Si cambia solo con le regole di <see cref="ItemRules"/> (indossare, togliere).
/// </summary>
public sealed class CharacterEquipment
{
    private readonly Dictionary<EquipmentSlot, ItemPile> _worn = [];

    /// <summary>Niente indossato.</summary>
    public CharacterEquipment()
    {
    }

    /// <summary>Con le pile <paramref name="worn"/> nei loro posti.</summary>
    public CharacterEquipment(IEnumerable<(EquipmentSlot Slot, ItemPile? Pile)> worn)
    {
        ArgumentNullException.ThrowIfNull(worn);
        foreach (var (slot, pile) in worn)
        {
            Set(slot, pile);
        }
    }

    /// <summary>Con un'arma e un pezzo sul busto, come prima di SNZ-209: lo usano le prove.</summary>
    public CharacterEquipment(ItemPile? weapon, ItemPile? chest = null)
        : this([(EquipmentSlot.Weapon, weapon), (EquipmentSlot.Chest, chest)])
    {
    }

    public ItemPile? Weapon => this[EquipmentSlot.Weapon];

    /// <summary>Quante volte è cambiato: chi lo mostra sa così, senza confrontare niente, se c'è da rifarlo (SNZ-209).</summary>
    public int Changes { get; private set; }

    public ItemPile? this[EquipmentSlot slot] => _worn.GetValueOrDefault(slot);

    /// <summary>Ciò che è indossato, posto per posto nell'ordine di <see cref="EquipmentSlot"/>; i posti vuoti non ci sono.</summary>
    public IEnumerable<(EquipmentSlot Slot, ItemPile Pile)> Worn =>
        Enum.GetValues<EquipmentSlot>().Where(_worn.ContainsKey).Select(slot => (slot, _worn[slot]));

    internal void Set(EquipmentSlot slot, ItemPile? pile)
    {
        if (pile is { Quantity: not 1 })
        {
            throw new ArgumentException($"Una pila indossata è di un oggetto solo, non {pile.Quantity} ({pile.ItemId.Value}).", nameof(pile));
        }

        Changes++;
        if (pile is null)
        {
            _worn.Remove(slot);
        }
        else
        {
            _worn[slot] = pile;
        }
    }
}
