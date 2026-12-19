namespace Sanzen.Core.Events;

/// <summary>
/// Un personaggio si è estratto dalla stanza di riposo di un piano (SNZ-171, DG-13): torna in città con ciò che ha addosso. È il punto di rientro
/// del giocatore (DG-19): chi lo tiene ascolta questo fatto. Lo pubblica <c>Sim/DungeonDeeds</c>, solo da chi decide.
/// </summary>
/// <param name="CharacterId">Chi si estrae.</param>
/// <param name="LocationId">Il piano da cui si estrae, <c>&lt;bioma&gt;/piano_&lt;n&gt;</c>.</param>
/// <param name="Floor">Il numero del piano.</param>
public sealed record FloorExtracted(Guid CharacterId, string LocationId, int Floor) : IDomainEvent;
