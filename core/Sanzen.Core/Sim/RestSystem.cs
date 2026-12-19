using Sanzen.Core.Rules.Combat;

namespace Sanzen.Core.Sim;

/// <summary>
/// La stanza di riposo (SNZ-171, DG-13), a ogni passo dopo le ricariche: chi combatte è al riparo se sta nel riparo del suo luogo
/// (<see cref="Shelters"/>), e chi è al riparo recupera (<see cref="RestRecovery"/>). Su ogni PC; la vita la decide chi decide.
/// </summary>
public sealed class RestSystem(CombatState combat, Shelters shelters, RestRecovery recovery) : ISimSystem
{
    private readonly CombatState _combat = combat ?? throw new ArgumentNullException(nameof(combat));
    private readonly Shelters _shelters = shelters ?? throw new ArgumentNullException(nameof(shelters));
    private readonly RestRecovery _recovery = recovery ?? throw new ArgumentNullException(nameof(recovery));

    public void Tick(SimTick tick)
    {
        var all = _combat.All;
        for (var index = 0; index < all.Count; index++)
        {
            var combatant = all[index];
            combatant.IsSheltered = _shelters.Contains(combatant.LocationId, combatant.Position);
            _recovery.Tick(combatant, tick.DeltaSeconds);
        }
    }
}
