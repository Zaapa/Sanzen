namespace Sanzen.Core.Events;

/// <summary>
/// Il gruppo è sceso dalla scala in un piano del dungeon (SNZ-365, BACHECA_QUEST §3 tipo 8): conta solo la discesa dal passaggio al piano
/// dopo, non il rientro diretto (RF-123). Lo pubblica <c>Sim/DungeonDeeds</c> quando chi decide usa la discesa.
/// </summary>
/// <param name="LocationId">Il luogo del piano raggiunto, <c>&lt;bioma&gt;/piano_&lt;n&gt;</c>.</param>
/// <param name="Floor">Il numero del piano raggiunto, da 2.</param>
/// <param name="Present">I personaggi che erano nel piano lasciato e scendono insieme, nell'ordine in cui sono entrati in partita.</param>
public sealed record FloorReached(string LocationId, int Floor, IReadOnlyList<Guid> Present) : IDomainEvent;
