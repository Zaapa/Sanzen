using Sanzen.Core.Rules.Combat;

namespace Sanzen.Core.Sim;

/// <summary>Il sistema delle ricariche e degli effetti a tempo (ARCHITETTURA §11.3, T-018): a ogni passo, per chi combatte.</summary>
public sealed class CombatSystem(CombatState combat) : ISimSystem
{
    private readonly CombatState _combat = combat ?? throw new ArgumentNullException(nameof(combat));

    public void Tick(SimTick tick) => _combat.Tick(tick.DeltaSeconds);
}
