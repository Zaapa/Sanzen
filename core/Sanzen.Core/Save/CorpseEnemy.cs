using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Save;

/// <summary>
/// Il nemico di un corpo (SNZ-214, dalla versione 12 dello schema): la specie e lo stadio, per mostrarlo a terra nella sua posa di morte e
/// dirne il nome. Un corpo senza è quello di un personaggio.
/// </summary>
/// <param name="Species">La specie, in <c>specie.json</c>.</param>
/// <param name="Stage">Lo stadio della specie.</param>
public sealed record CorpseEnemy(SpeciesId Species, StageId Stage);
