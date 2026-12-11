using Sanzen.Core.Data.Registries;
using Sanzen.Core.Events;

namespace Sanzen.Core.Sim;

/// <summary>
/// Una simulazione composta da <see cref="SimulationBuilder"/>: i contenuti, il suo bus degli eventi,
/// i sistemi in ordine e le strategie per nome.
/// </summary>
public sealed class Simulation
{
    internal Simulation(ContentDb content, EventBus events, IReadOnlyList<ISimSystem> systems, StrategyTable strategies)
    {
        Content = content;
        Events = events;
        Systems = systems;
        Strategies = strategies;
    }

    public ContentDb Content { get; }

    public EventBus Events { get; }

    public IReadOnlyList<ISimSystem> Systems { get; }

    public StrategyTable Strategies { get; }

    /// <summary>Un passo: ogni sistema riceve <c>Tick</c>, nell'ordine dell'elenco.</summary>
    public void Tick(SimTick tick)
    {
        foreach (var system in Systems)
        {
            system.Tick(tick);
        }
    }
}
