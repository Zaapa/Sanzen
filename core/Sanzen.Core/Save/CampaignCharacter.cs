using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Save;

/// <summary>
/// Un personaggio salvato (ARCHITETTURA §8.2): legato al membro, con razza, classe e job come ID,
/// l'inventario a posti fissi (un posto vuoto è <c>null</c>), l'equipaggiamento (dalla versione 3, T-015), la
/// posizione, e il livello con l'esperienza totale (T-014, dalla versione 2 dello schema: restano anche dopo
/// la morte, T-042), e l'aspetto (SNZ-121, dalla versione 4; in una partita letta c'è sempre). Gli altri campi della scheda li aggiungono le loro card, con la migrazione.
/// </summary>
public sealed record CampaignCharacter(
    Guid CharacterId,
    Guid MemberId,
    string Name,
    RaceId Race,
    ClassId CharacterClass,
    JobId Job,
    IReadOnlyList<ItemStack?> Inventory,
    CampaignEquipment Equipment,
    CharacterLocation Location,
    int Level,
    int Experience,
    CharacterAppearance? Appearance = null);
