using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Save;

/// <summary>
/// Le scelte della creazione del personaggio (T-013): il membro che lo crea, il nome, razza, classe e job
/// come ID, e il luogo dove comincia (lo dà chi crea: per ora la scena di prova, poi il campo base).
/// </summary>
public sealed record NewCharacter(
    Guid CharacterId,
    CampaignMember Member,
    string Name,
    RaceId Race,
    ClassId CharacterClass,
    JobId Job,
    CharacterLocation Start);
