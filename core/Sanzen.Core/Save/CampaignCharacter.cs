using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Save;

/// <summary>
/// Un personaggio salvato (ARCHITETTURA §8.2): legato al membro, con razza, classe e job come ID,
/// l'inventario a griglia (dalla versione 8, SNZ-198: le pile coi loro posti, <see cref="PlacedStack"/>), l'equipaggiamento (dalla versione 3, T-015), la
/// posizione (il livello e l'esperienza di T-014, dalla versione 2, non ci sono più dalla 22: SNZ-348, ND-05), e l'aspetto (SNZ-121, dalla versione 4; in una partita letta c'è sempre), e l'esperienza del job (SNZ-273, dalla versione 17: si conta e basta; 0 per chi c'era prima), e le classi (SNZ-345, dalla versione 19: per classe i punti non spesi e i nodi sbloccati; nessuna per chi c'era prima; in una partita letta la lista c'è sempre), e le quest della bacheca personale (SNZ-366, dalla versione 20: <see cref="CampaignQuests"/>; <see cref="CampaignQuests.None"/> per chi c'era prima; in una partita letta ci sono sempre), e la run aperta nel dungeon (SNZ-347, dalla versione 21: <see cref="CampaignClassRun"/>; <c>null</c> per chi non è in una run e per chi c'era prima). Gli altri campi della scheda li aggiungono le loro card, con la migrazione.
/// </summary>
public sealed record CampaignCharacter(
    Guid CharacterId,
    Guid MemberId,
    string Name,
    RaceId Race,
    ClassId CharacterClass,
    JobId Job,
    IReadOnlyList<PlacedStack> Inventory,
    CampaignEquipment Equipment,
    CharacterLocation Location,
    CharacterAppearance? Appearance = null,
    int JobExperience = 0,
    IReadOnlyList<CampaignClassStanding>? Classes = null,
    CampaignQuests? Quests = null,
    CampaignClassRun? Run = null);
