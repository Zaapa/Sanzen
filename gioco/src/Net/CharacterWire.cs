using System.Linq;
using System.Text.Json;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Save;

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
        ToNet(character.Equipment.Weapon),
        ToNet(character.Equipment.Armor),
        character.Appearance);

    public static NetPlace ToNet(CharacterLocation location) => new(location.LocationId, location.X, location.Y, location.Z);

    public static CharacterLocation FromNet(NetPlace place) => new(place.LocationId, place.X, place.Y, place.Z);

    /// <summary>Il personaggio arrivato, nel punto <paramref name="location"/> (da dove comincia).</summary>
    public static CampaignCharacter FromNet(NetCharacter character, CharacterLocation location) => new(
        character.CharacterId,
        character.MemberId,
        character.Name,
        new RaceId(character.Race),
        new ClassId(character.CharacterClass),
        new JobId(character.Job),
        [.. character.Inventory.Select(placed => new PlacedStack(placed.X, placed.Y, FromNet(placed.Item)!))],
        new CampaignEquipment(FromNet(character.Weapon), FromNet(character.Armor)),
        location,
        character.Level,
        character.Experience,
        character.Appearance);

    /// <summary>La pila come viaggia in un messaggio.</summary>
    public static NetItem ToNet(ItemPile pile) => new(pile.ItemInstanceId, pile.ItemId.Value, pile.Quantity);

    /// <summary>La pila arrivata, o <c>null</c> se non è una pila (una quantità sotto 1, un ID vuoto).</summary>
    public static ItemPile? ToPile(NetItem? item) =>
        item is not { Quantity: > 0 } || string.IsNullOrEmpty(item.ItemId) ? null : new ItemPile(item.ItemInstanceId, new ItemId(item.ItemId), item.Quantity);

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

    private static NetItem? ToNet(ItemStack? stack) =>
        stack is null ? null : new NetItem(stack.ItemInstanceId, stack.ItemId.Value, stack.Quantity);

    private static ItemStack? FromNet(NetItem? item) =>
        item is null ? null : new ItemStack(item.ItemInstanceId, new ItemId(item.ItemId), item.Quantity);
}
