using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Save;

/// <summary>
/// Un personaggio salvato (ARCHITETTURA §8.2): legato al membro, con razza, classe e job come ID,
/// l'inventario a posti fissi (un posto vuoto è <c>null</c>) e la posizione. Gli altri campi della
/// scheda li aggiungono le loro card, con la migrazione.
/// </summary>
public sealed record CampaignCharacter(
    Guid CharacterId,
    Guid MemberId,
    string Name,
    RaceId Race,
    ClassId CharacterClass,
    JobId Job,
    IReadOnlyList<ItemStack?> Inventory,
    CharacterLocation Location);
