using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Save;

/// <summary>
/// Il deposito di una struttura di lavorazione salvato (ARCHITETTURA §8.2, SNZ-216, dalla versione 11 dello schema): quale struttura, da
/// <c>strutture.json</c>, e le sue pile coi loro posti nella griglia del deposito (<c>store</c> della struttura), come quelle
/// dell'inventario. Una pila senza un posto giusto la rimette a posto la lettura (<see cref="CampaignCodec.Read"/>).
/// </summary>
/// <param name="StructureId">La struttura.</param>
/// <param name="Items">Le pile del deposito coi loro posti.</param>
public sealed record StructureStore(StructureId StructureId, IReadOnlyList<PlacedStack> Items);
