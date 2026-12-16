using Sanzen.Core.Events;
using Sanzen.Core.Rules.Death;

namespace Sanzen.Core.Sim;

/// <summary>Il sistema della morte (SNZ-42): a ogni passo il tempo di chi aspetta di rinascere va avanti (<see cref="Deaths.Step"/>).</summary>
public sealed class DeathSystem(Deaths deaths, Action<IDomainEvent> publish) : ISimSystem
{
    private readonly Deaths _deaths = deaths ?? throw new ArgumentNullException(nameof(deaths));
    private readonly Action<IDomainEvent> _publish = publish ?? throw new ArgumentNullException(nameof(publish));

    public void Tick(SimTick tick) => _deaths.Step(tick.DeltaSeconds, _publish);
}
