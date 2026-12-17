using System.Text.Json.Serialization;
using Sanzen.Core.Data.Definitions;

namespace Sanzen.Core.Save;

/// <summary>
/// Ciò che un personaggio salvato indossa (ARCHITETTURA §8.2): per ognuno degli otto posti (<see cref="EquipmentSlot"/>) una pila da un
/// oggetto o <c>null</c>. Dalla versione 3 dello schema (T-015) coi due posti <c>weapon</c> e <c>armor</c>; dalla 12 (SNZ-209) con tutti e
/// otto, e l'armatura di prima nel busto (<c>chest</c>).
/// </summary>
public sealed record CampaignEquipment(
    ItemStack? Head = null,
    ItemStack? Neck = null,
    ItemStack? Chest = null,
    ItemStack? Legs = null,
    ItemStack? Hands = null,
    ItemStack? Feet = null,
    ItemStack? Weapon = null,
    ItemStack? Offhand = null)
{
    /// <summary>Niente indossato: il personaggio nuovo, e quelli dei salvataggi delle versioni 1 e 2.</summary>
    public static CampaignEquipment Empty { get; } = new();

    /// <summary>La pila del posto <paramref name="slot"/>, o <c>null</c>.</summary>
    public ItemStack? this[EquipmentSlot slot] => slot switch
    {
        EquipmentSlot.Head => Head,
        EquipmentSlot.Neck => Neck,
        EquipmentSlot.Chest => Chest,
        EquipmentSlot.Legs => Legs,
        EquipmentSlot.Hands => Hands,
        EquipmentSlot.Feet => Feet,
        EquipmentSlot.Weapon => Weapon,
        EquipmentSlot.Offhand => Offhand,
        _ => throw new ArgumentOutOfRangeException(nameof(slot), slot, null),
    };

    /// <summary>Ciò che è indossato, posto per posto nell'ordine di <see cref="EquipmentSlot"/>; i posti vuoti non ci sono.</summary>
    [JsonIgnore]
    public IEnumerable<(EquipmentSlot Slot, ItemStack Stack)> Worn =>
        Enum.GetValues<EquipmentSlot>().Where(slot => this[slot] is not null).Select(slot => (slot, this[slot]!));

    /// <summary>L'equipaggiamento con <paramref name="stack"/> nel posto <paramref name="slot"/>, il resto com'è.</summary>
    public CampaignEquipment With(EquipmentSlot slot, ItemStack? stack) => slot switch
    {
        EquipmentSlot.Head => this with { Head = stack },
        EquipmentSlot.Neck => this with { Neck = stack },
        EquipmentSlot.Chest => this with { Chest = stack },
        EquipmentSlot.Legs => this with { Legs = stack },
        EquipmentSlot.Hands => this with { Hands = stack },
        EquipmentSlot.Feet => this with { Feet = stack },
        EquipmentSlot.Weapon => this with { Weapon = stack },
        EquipmentSlot.Offhand => this with { Offhand = stack },
        _ => throw new ArgumentOutOfRangeException(nameof(slot), slot, null),
    };

    /// <summary>L'equipaggiamento coi posti <paramref name="worn"/>; gli altri vuoti.</summary>
    public static CampaignEquipment Of(IEnumerable<(EquipmentSlot Slot, ItemStack Stack)> worn)
    {
        ArgumentNullException.ThrowIfNull(worn);
        return worn.Aggregate(Empty, (equipment, entry) => equipment.With(entry.Slot, entry.Stack));
    }
}
