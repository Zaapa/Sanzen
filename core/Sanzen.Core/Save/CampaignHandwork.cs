using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Save;

/// <summary>
/// Un lavoro a mano rimasto aperto dopo la colata (ARCHITETTURA §8.2, SNZ-275, dalla versione 18 dello schema; MINIGIOCO_FABBRO §6): la
/// struttura, la ricetta e il personaggio che ci lavorava. I materiali sono già stati tolti; chi decide, alla lettura, lo chiude come un
/// Comune nel deposito della struttura, con l'esperienza del clic per il personaggio. Un lavoro prima della colata non si salva: non ha tolto
/// niente.
/// </summary>
/// <param name="StructureId">La struttura, da <c>strutture.json</c>.</param>
/// <param name="RecipeId">La ricetta, da <c>ricette.json</c>.</param>
/// <param name="CharacterId">Il personaggio che ci lavorava.</param>
public sealed record CampaignHandwork(StructureId StructureId, RecipeId RecipeId, Guid CharacterId);
