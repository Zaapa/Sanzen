using System.Diagnostics.CodeAnalysis;

namespace Sanzen.Core.Sim;

/// <summary>
/// Le strategie scelte per nome dai dati (ARCHITETTURA §11.3: effetti, cervelli, compositori…),
/// registrate in <see cref="SimulationBuilder"/>. Il nome è unico per tipo di strategia.
/// </summary>
public sealed class StrategyTable
{
    private readonly Dictionary<(Type Kind, string Name), object> _strategies = [];

    public TStrategy Get<TStrategy>(string name)
        where TStrategy : class =>
        TryGet<TStrategy>(name, out var strategy)
            ? strategy
            : throw new KeyNotFoundException($"Nessuna strategia {typeof(TStrategy).Name} di nome '{name}'.");

    public bool TryGet<TStrategy>(string name, [NotNullWhen(true)] out TStrategy? strategy)
        where TStrategy : class
    {
        strategy = _strategies.TryGetValue((typeof(TStrategy), name), out var found) ? (TStrategy)found : null;
        return strategy is not null;
    }

    internal void Add<TStrategy>(string name, TStrategy strategy)
        where TStrategy : class
    {
        ArgumentNullException.ThrowIfNull(strategy);
        if (!_strategies.TryAdd((typeof(TStrategy), name), strategy))
        {
            throw new InvalidOperationException($"La strategia {typeof(TStrategy).Name} '{name}' è già registrata.");
        }
    }
}
