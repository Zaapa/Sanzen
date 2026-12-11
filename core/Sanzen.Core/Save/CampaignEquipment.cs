namespace Sanzen.Core.Save;

/// <summary>
/// Ciò che un personaggio salvato indossa (ARCHITETTURA §8.2, T-015): un'arma e un'armatura, ognuna una
/// pila da un oggetto o <c>null</c>. Dalla versione 3 dello schema.
/// </summary>
public sealed record CampaignEquipment(ItemStack? Weapon, ItemStack? Armor)
{
    /// <summary>Niente indossato: il personaggio nuovo, e quelli dei salvataggi delle versioni 1 e 2.</summary>
    public static CampaignEquipment Empty { get; } = new(null, null);
}
