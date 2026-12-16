namespace Sanzen.Core.Save;

/// <summary>
/// Una pila nella griglia dell'inventario di un personaggio salvato (ARCHITETTURA §8.2, SNZ-198, dalla versione 8 dello schema): la
/// colonna e la riga della sua cella in alto a sinistra, e la pila. Una posizione che manca (<c>null</c>, come dopo la migrazione dalla
/// versione 7), esce dalla griglia o copre un'altra pila la rimette a posto la lettura (<see cref="CampaignCodec.Read"/>): in una
/// partita letta c'è sempre, e giusta.
/// </summary>
public sealed record PlacedStack(int? X, int? Y, ItemStack Item);
