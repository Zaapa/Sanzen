namespace Sanzen.Core.Events;

/// <summary>
/// Qualcuno ha subito un colpo (T-018): il gioco lo mostra sul colpito (il segnale del colpo) e, con la rete,
/// lo manderà ai client. Arriva anche quando l'armatura toglie tutto il danno: il colpo c'è stato.
/// </summary>
/// <param name="TargetId">Chi è stato colpito.</param>
/// <param name="SourceId">Chi ha colpito.</param>
/// <param name="Amount">I punti vita persi; 0 o più. Per chi non si rompe (il manichino, SNZ-252) è il danno del colpo, anche se la vita non scende.</param>
/// <param name="HealthLeft">La vita che resta al colpito; 0 se è morto.</param>
public sealed record CombatantDamaged(Guid TargetId, Guid SourceId, int Amount, int HealthLeft) : IDomainEvent
{
    /// <summary>
    /// Che cosa ha fatto lo scudo del colpito (SNZ-190): <see cref="Common.GuardOutcome.Blocked"/> se l'ha parato, e i punti sono quelli rimasti;
    /// <see cref="Common.GuardOutcome.Parried"/> se è stata una parata perfetta, senza danno.
    /// </summary>
    public Common.GuardOutcome Guard { get; init; }

    /// <summary>
    /// Se è un colpo della bruciatura (SNZ-298, <see cref="Rules.Combat.CombatStatuses"/>): danno e basta, che non si para, non si schiva e non ferma
    /// nessuno; il suo numero è quello della bruciatura.
    /// </summary>
    public bool Burn { get; init; }
}
