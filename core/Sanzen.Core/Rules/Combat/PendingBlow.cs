using Sanzen.Core.Events;

namespace Sanzen.Core.Rules.Combat;

/// <summary>Un colpo già partito e già contato, che aspetta di arrivare (SNZ-113, <see cref="Combatant.BlowDelaySeconds"/>).</summary>
/// <param name="Attacker">Chi ha colpito.</param>
/// <param name="Amount">I punti.</param>
/// <param name="Publish">Dove dire com'è andata.</param>
/// <param name="SecondsLeft">Quanto manca.</param>
internal readonly record struct PendingBlow(Combatant Attacker, int Amount, Action<IDomainEvent> Publish, double SecondsLeft);
