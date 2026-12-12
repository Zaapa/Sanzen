using System.Linq;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Save;

namespace Sanzen.Gameplay;

/// <summary>
/// Ciò che il personaggio locale ha addosso (T-015): l'inventario e l'equipaggiamento come stato delle regole
/// (<see cref="CharacterInventory"/>, <see cref="CharacterEquipment"/>), letti dal personaggio salvato e
/// riscritti nel salvataggio. Solo un passaggio di forma fra <see cref="ItemStack"/> e <see cref="ItemPile"/>:
/// le regole stanno in <see cref="ItemRules"/>. Sta qui perché in Sanzen.Core il salvataggio non può usare
/// le regole (ARCHITETTURA §11.4).
/// </summary>
public sealed class CarriedItems
{
    public CarriedItems(CampaignCharacter character, ContentDb content)
    {
        Inventory = new CharacterInventory(content.Parameters.Inventory.Slots, character.Inventory.Select(ToPile));
        Equipment = new CharacterEquipment(ToPile(character.Equipment.Weapon), ToPile(character.Equipment.Armor));
        CharacterClass = content.Classes.Get(character.CharacterClass);
    }

    public CharacterInventory Inventory { get; }

    public CharacterEquipment Equipment { get; }

    /// <summary>La classe del personaggio, coi tags che decidono chi indossa un'arma.</summary>
    public ClassDef CharacterClass { get; }

    /// <summary>
    /// Vero mentre l'ospite decide una richiesta di questo PC (lasciare a terra, dare, raccogliere): fino alla
    /// risposta l'inventario lo cambia solo l'ospite, niente si indossa, si toglie o si beve (ARCHITETTURA §6.5).
    /// </summary>
    public bool Settling { get; set; }

    /// <summary>Vero da morto: ciò che ha addosso non si tocca (SNZ-88). Lo tiene aggiornato la scena, dal suo combattente.</summary>
    public bool OwnerIsDead { get; set; }

    /// <summary>Perché adesso non si tocca, o <c>null</c> se si può.</summary>
    public string? HeldBecause => OwnerIsDead ? InventoryErrorCodes.Dead : Settling ? InventoryErrorCodes.Busy : null;

    /// <summary>Il personaggio salvato con l'inventario e l'equipaggiamento di adesso.</summary>
    public CampaignCharacter WriteTo(CampaignCharacter character) => character with
    {
        Inventory = [.. Inventory.Slots.Select(ToStack)],
        Equipment = new CampaignEquipment(ToStack(Equipment.Weapon), ToStack(Equipment.Armor)),
    };

    public static ItemPile? ToPile(ItemStack? stack) =>
        stack is null ? null : new ItemPile(stack.ItemInstanceId, stack.ItemId, stack.Quantity);

    public static ItemStack? ToStack(ItemPile? pile) =>
        pile is null ? null : new ItemStack(pile.ItemInstanceId, pile.ItemId, pile.Quantity);
}
