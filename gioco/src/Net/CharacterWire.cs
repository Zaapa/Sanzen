using System.Linq;
using System.Text.Json;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Save;
using Sanzen.Gameplay;

namespace Sanzen.Net;

/// <summary>
/// Il passaggio di forma fra il personaggio salvato (<see cref="CampaignCharacter"/>) e quello che viaggia
/// (<see cref="NetCharacter"/>, T-011): gli ID di contenuto viaggiano come testo (ARCHITETTURA §11.5). Sta qui
/// perché in Sanzen.Core i messaggi di rete e il salvataggio non si usano a vicenda (§11.4). Nessuna regola.
/// </summary>
public static class CharacterWire
{
    public static NetCharacter ToNet(CampaignCharacter character) => new(
        character.CharacterId,
        character.MemberId,
        character.Name,
        character.Race.Value,
        character.CharacterClass.Value,
        character.Job.Value,
        character.Level,
        character.Experience,
        [.. character.Inventory.Select(placed => new NetPlacedItem(placed.X ?? 0, placed.Y ?? 0, ToNet(placed.Item)!))],
        [.. character.Equipment.Worn.Select(worn => new NetWornItem(EquipmentSlots.Name(worn.Slot), ToNet(worn.Stack)!))],
        character.Appearance,
        character.JobExperience,
        ClassBooks.ToNet(character.Classes));

    public static NetPlace ToNet(CharacterLocation location) => new(location.LocationId, location.X, location.Y, location.Z);

    public static CharacterLocation FromNet(NetPlace place) => new(place.LocationId, place.X, place.Y, place.Z);

    /// <summary>
    /// Il personaggio arrivato, nel punto <paramref name="location"/> (da dove comincia). Un pezzo indossato in un posto che non esiste non
    /// si legge: l'ospite lo sa dal confronto coi pezzi arrivati (<see cref="UnknownSlots"/>).
    /// </summary>
    public static CampaignCharacter FromNet(NetCharacter character, CharacterLocation location) => new(
        character.CharacterId,
        character.MemberId,
        character.Name,
        new RaceId(character.Race),
        new ClassId(character.CharacterClass),
        new JobId(character.Job),
        [.. character.Inventory.Select(placed => new PlacedStack(placed.X, placed.Y, FromNet(placed.Item)!))],
        CampaignEquipment.Of(character.Equipment.Where(worn => EquipmentSlots.Parse(worn.Slot) is not null)
            .Select(worn => (EquipmentSlots.Parse(worn.Slot)!.Value, FromNet(worn.Item)!))),
        location,
        character.Level,
        character.Experience,
        character.Appearance,
        character.JobExperience,
        ClassBooks.ToSave(character.Classes) ?? []);

    /// <summary>Vero se il personaggio arrivato indossa qualcosa in un posto che non esiste, o due pezzi nello stesso posto (SNZ-209).</summary>
    public static bool UnknownSlots(NetCharacter character)
    {
        System.ArgumentNullException.ThrowIfNull(character);
        var slots = character.Equipment.Select(worn => EquipmentSlots.Parse(worn.Slot)).ToList();
        return slots.Any(slot => slot is null) || slots.Distinct().Count() != slots.Count;
    }

    /// <summary>Vero se il personaggio arrivato ha una pila, nello zaino o addosso, di un grado che non c'è (SNZ-272).</summary>
    public static bool UnknownGrades(NetCharacter character)
    {
        System.ArgumentNullException.ThrowIfNull(character);
        return character.Inventory.Select(placed => placed?.Item).Concat(character.Equipment.Select(worn => worn?.Item))
            .Any(item => item is null || ItemGrades.Parse(item.Grade) is null);
    }

    /// <summary>La pila come viaggia in un messaggio, col suo grado come testo (SNZ-272).</summary>
    public static NetItem ToNet(ItemPile pile) => new(pile.ItemInstanceId, pile.ItemId.Value, pile.Quantity, ItemGrades.Name(pile.Grade));

    /// <summary>La pila arrivata, o <c>null</c> se non è una pila (una quantità sotto 1, un ID vuoto, un grado che non c'è).</summary>
    public static ItemPile? ToPile(NetItem? item) =>
        item is not { Quantity: > 0 } || string.IsNullOrEmpty(item.ItemId) || ItemGrades.Parse(item.Grade) is not { } grade
            ? null
            : new ItemPile(item.ItemInstanceId, new ItemId(item.ItemId), item.Quantity, grade);

    /// <summary>La pila nella griglia come viaggia (SNZ-198).</summary>
    public static NetPlacedItem ToNet(PlacedPile placed) => new(placed.X, placed.Y, ToNet(placed.Pile));

    /// <summary>La pila arrivata nel suo posto della griglia, o <c>null</c> se non è una pila.</summary>
    public static PlacedPile? ToPlaced(NetPlacedItem? placed) =>
        placed is not null && ToPile(placed.Item) is { } pile ? new PlacedPile(placed.X, placed.Y, pile) : null;

    /// <summary>La pila a terra come testo, che nasce con la sua entità (<see cref="ReplicatedKinds"/>).</summary>
    public static string PileToText(ItemPile pile) => JsonSerializer.Serialize(ToNet(pile), JsonDefaults.Strict);

    /// <summary>La pila a terra dal testo, o <c>null</c> se non si legge.</summary>
    public static ItemPile? PileFromText(string text)
    {
        try
        {
            return ToPile(JsonSerializer.Deserialize<NetItem>(text, JsonDefaults.Strict));
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>La pila salvata come viaggia, col suo grado (SNZ-272).</summary>
    public static NetItem? ToNet(ItemStack? stack) =>
        stack is null ? null : new NetItem(stack.ItemInstanceId, stack.ItemId.Value, stack.Quantity, ItemGrades.Name(stack.Grade));

    // Un grado che non c'è l'ospite lo respinge prima (UnknownGrades); qui resta il Comune, il grado di base.
    private static ItemStack? FromNet(NetItem? item) =>
        item is null ? null : new ItemStack(item.ItemInstanceId, new ItemId(item.ItemId), item.Quantity, ItemGrades.Parse(item.Grade) ?? ItemGrade.Common);
}
