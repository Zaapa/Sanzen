using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Save;

/// <summary>
/// Le scelte della creazione del personaggio (T-013): il membro che lo crea, il nome, razza, classe e job
/// come ID, il luogo dove comincia (lo dà chi crea: per ora la scena di prova, poi il campo base), e l'aspetto
/// (SNZ-121; senza, o se non vale, quello di partenza).
/// </summary>
public sealed record NewCharacter(
    Guid CharacterId,
    CampaignMember Member,
    string Name,
    RaceId Race,
    ClassId CharacterClass,
    JobId Job,
    CharacterLocation Start,
    CharacterAppearance? Appearance = null);
