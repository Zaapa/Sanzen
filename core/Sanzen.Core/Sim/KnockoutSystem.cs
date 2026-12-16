using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Combat;

namespace Sanzen.Core.Sim;

/// <summary>Il sistema del KO (SNZ-203): a ogni passo le rianimazioni e il tempo di chi è KO vanno avanti, e si rifà chi può andare KO (<see cref="Knockouts.Step"/>).</summary>
public sealed class KnockoutSystem(Knockouts knockouts, CombatState combat, KnockoutParameters parameters, Action<IDomainEvent> publish) : ISimSystem
{
    private readonly Knockouts _knockouts = knockouts ?? throw new ArgumentNullException(nameof(knockouts));
    private readonly CombatState _combat = combat ?? throw new ArgumentNullException(nameof(combat));
    private readonly KnockoutParameters _parameters = parameters ?? throw new ArgumentNullException(nameof(parameters));
    private readonly Action<IDomainEvent> _publish = publish ?? throw new ArgumentNullException(nameof(publish));

    public void Tick(SimTick tick) => _knockouts.Step(tick.DeltaSeconds, _combat, _parameters, _publish);
}
