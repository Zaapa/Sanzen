namespace Sanzen.Core.Events;

/// <summary>Qualcuno ha schivato un colpo col dash (SNZ-113): non ha perso niente, e il gioco glielo mostra con un segno discreto.</summary>
/// <param name="TargetId">Chi l'ha schivato.</param>
/// <param name="SourceId">Chi colpiva.</param>
public sealed record CombatantDodged(Guid TargetId, Guid SourceId) : IDomainEvent;
