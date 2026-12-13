using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Save;

/// <summary>
/// Le scelte della schermata di creazione (T-013) come le manda la UI: il nome della partita, quello del
/// personaggio razza, classe e job come ID, e l'aspetto (SNZ-121). Chi crea la partita ci aggiunge il membro, gli ID nuovi e il
/// luogo di partenza con <see cref="ToCharacter"/>.
/// </summary>
public sealed record NewGameRequest(
    string CampaignName,
    string CharacterName,
    RaceId Race,
    ClassId CharacterClass,
    JobId Job,
    CharacterAppearance? Appearance = null)
{
    public NewCharacter ToCharacter(Guid characterId, CampaignMember member, CharacterLocation start) =>
        new(characterId, member, CharacterName, Race, CharacterClass, Job, start, Appearance);
}
