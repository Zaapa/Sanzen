using System.Linq;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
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
        Inventory = InventoryOf(character, content);
        Equipment = new CharacterEquipment(character.Equipment.Worn.Select(worn => (worn.Slot, ToPile(worn.Stack))));
        CharacterClass = content.Classes.Get(character.CharacterClass);
        Job = character.Job;
        CharacterId = character.CharacterId;
    }

    /// <summary>Il personaggio salvato a cui appartengono queste cose: a lui va l'esperienza del job di ciò che lavora (SNZ-273).</summary>
    public System.Guid CharacterId { get; }

    public CharacterInventory Inventory { get; }

    public CharacterEquipment Equipment { get; }

    /// <summary>
    /// La classe del personaggio, coi tags che decidono chi indossa un'arma. Dalla SNZ-350 è la classe della run, scelta all'altare: la cambia
    /// <see cref="Reclass"/>, e si salva con lui.
    /// </summary>
    public ClassDef CharacterClass { get; private set; }

    /// <summary>
    /// Il personaggio gioca la prossima run con <paramref name="characterClass"/> (SNZ-350), come ha deciso chi decide; l'equipaggiamento resta, e
    /// quello di base lo dà <see cref="ItemRules.GiveClassKit"/>.
    /// </summary>
    public void Reclass(ClassDef characterClass) => CharacterClass = characterClass ?? throw new System.ArgumentNullException(nameof(characterClass));

    /// <summary>Il job del personaggio, che dice quali ricette lavora (SNZ-27).</summary>
    public JobId Job { get; }

    /// <summary>
    /// Vero mentre l'ospite decide una richiesta di questo PC (lasciare a terra, dare, raccogliere): fino alla
    /// risposta l'inventario lo cambia solo l'ospite, niente si indossa, si toglie o si beve (ARCHITETTURA §6.5).
    /// </summary>
    public bool Settling { get; set; }

    /// <summary>Vero da morto: ciò che ha addosso non si tocca (SNZ-88). Lo tiene aggiornato la scena, dal suo combattente.</summary>
    public bool OwnerIsDead { get; set; }

    /// <summary>Perché adesso non si tocca, o <c>null</c> se si può.</summary>
    public string? HeldBecause => OwnerIsDead ? InventoryErrorCodes.Dead : Settling ? InventoryErrorCodes.Busy : null;

    /// <summary>Il personaggio salvato con l'inventario, l'equipaggiamento e la classe (SNZ-350) di adesso.</summary>
    public CampaignCharacter WriteTo(CampaignCharacter character) => character with
    {
        CharacterClass = CharacterClass.Id,
        Inventory = ToStacks(Inventory),
        Equipment = CampaignEquipment.Of(Equipment.Worn.Select(worn => (worn.Slot, ToStack(worn.Pile)!))),
    };

    /// <summary>
    /// L'inventario a griglia del personaggio salvato (SNZ-198). Una partita letta ha ogni pila al suo posto (<see cref="CampaignCodec.Read"/>);
    /// una pila senza un posto giusto qui è un difetto.
    /// </summary>
    public static CharacterInventory InventoryOf(CampaignCharacter character, ContentDb content)
    {
        System.ArgumentNullException.ThrowIfNull(character);
        System.ArgumentNullException.ThrowIfNull(content);
        var parameters = content.Parameters.Inventory;
        return CharacterInventory.Read(parameters.Width, parameters.Height, id => content.Items.Get(id).Size, character.Inventory.Select(ToPlaced))
            ?? throw new System.ArgumentException($"L'inventario del personaggio {character.CharacterId:D} non sta nella griglia {parameters.Width}×{parameters.Height}.", nameof(character));
    }

    /// <summary>Le pile dell'inventario coi loro posti, come si salvano.</summary>
    public static PlacedStack[] ToStacks(CharacterInventory inventory)
    {
        System.ArgumentNullException.ThrowIfNull(inventory);
        return [.. inventory.Placed.Select(placed => new PlacedStack(placed.X, placed.Y, ToStack(placed.Pile)!))];
    }

    private static PlacedPile? ToPlaced(PlacedStack placed) =>
        placed is { X: { } x, Y: { } y } ? new PlacedPile(x, y, ToPile(placed.Item)!) : null;

    public static ItemPile? ToPile(ItemStack? stack) =>
        stack is null ? null : new ItemPile(stack.ItemInstanceId, stack.ItemId, stack.Quantity, stack.Grade);

    public static ItemStack? ToStack(ItemPile? pile) =>
        pile is null ? null : new ItemStack(pile.ItemInstanceId, pile.ItemId, pile.Quantity, pile.Grade);
}
