namespace Sanzen.Core.Events;

/// <summary>
/// Qualcuno ha subito un colpo (T-018): il gioco lo mostra sul colpito (il segnale del colpo) e, con la rete,
/// lo manderà ai client. Arriva anche quando l'armatura toglie tutto il danno: il colpo c'è stato.
/// </summary>
/// <param name="TargetId">Chi è stato colpito.</param>
/// <param name="SourceId">Chi ha colpito.</param>
/// <param name="Amount">I punti vita persi; 0 o più.</param>
/// <param name="HealthLeft">La vita che resta al colpito; 0 se è morto.</param>
public sealed record CombatantDamaged(Guid TargetId, Guid SourceId, int Amount, int HealthLeft) : IDomainEvent;
