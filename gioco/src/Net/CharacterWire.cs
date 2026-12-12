using System.Linq;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Net.Protocol;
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
        [.. character.Inventory.Select(ToNet)],
        ToNet(character.Equipment.Weapon),
        ToNet(character.Equipment.Armor));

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
        [.. character.Inventory.Select(FromNet)],
        new CampaignEquipment(FromNet(character.Weapon), FromNet(character.Armor)),
        location,
        character.Level,
        character.Experience);

    private static NetItem? ToNet(ItemStack? stack) =>
        stack is null ? null : new NetItem(stack.ItemInstanceId, stack.ItemId.Value, stack.Quantity);

    private static ItemStack? FromNet(NetItem? item) =>
        item is null ? null : new ItemStack(item.ItemInstanceId, new ItemId(item.ItemId), item.Quantity);
}
