namespace Sanzen.Core.Events;

/// <summary>
/// È passato il tempo della morte (SNZ-42, <c>death.respawnSeconds</c>): il personaggio rinasce al letto del campo base. Lo pubblica
/// solo chi decide (da soli questo PC, in rete l'ospite), che ha visto la morte; chi lo ascolta lo rimette in piedi e ce lo porta.
/// </summary>
/// <param name="CharacterId">Il personaggio che rinasce, come in <c>characters[].characterId</c> del salvataggio.</param>
public sealed record RespawnDue(Guid CharacterId) : IDomainEvent;
