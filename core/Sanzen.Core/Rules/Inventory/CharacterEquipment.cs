namespace Sanzen.Core.Rules.Inventory;

/// <summary>
/// Ciò che il personaggio indossa (T-015): un'arma e un'armatura, ognuna una pila da un oggetto o niente.
/// Si cambia solo con le regole di <see cref="ItemRules"/> (indossare, togliere).
/// </summary>
public sealed class CharacterEquipment
{
    private readonly Dictionary<EquipmentSlot, ItemPile> _worn = [];

    public CharacterEquipment(ItemPile? weapon = null, ItemPile? armor = null)
    {
        Set(EquipmentSlot.Weapon, weapon);
        Set(EquipmentSlot.Armor, armor);
    }

    public ItemPile? Weapon => this[EquipmentSlot.Weapon];

    public ItemPile? Armor => this[EquipmentSlot.Armor];

    public ItemPile? this[EquipmentSlot slot] => _worn.GetValueOrDefault(slot);

    internal void Set(EquipmentSlot slot, ItemPile? pile)
    {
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
