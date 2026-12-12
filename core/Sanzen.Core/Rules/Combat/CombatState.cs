namespace Sanzen.Core.Rules.Combat;

/// <summary>
/// Chi combatte in partita (T-018), uno stato per simulazione dentro <c>GameState</c>: il gioco aggiunge
/// i personaggi e i nemici quando compaiono e li toglie quando spariscono.
/// </summary>
public sealed class CombatState
{
    private readonly Dictionary<Guid, Combatant> _combatants = [];
    private readonly List<Combatant> _order = [];

    /// <summary>Chi combatte, nell'ordine in cui è entrato.</summary>
    public IReadOnlyList<Combatant> All => _order;

    /// <summary>Entra <paramref name="combatant"/>; due con la stessa identità sono un difetto.</summary>
    public void Add(Combatant combatant)
    {
        ArgumentNullException.ThrowIfNull(combatant);
        if (!_combatants.TryAdd(combatant.Id, combatant))
        {
            throw new InvalidOperationException($"{combatant.Id:D} combatte già.");
        }

        _order.Add(combatant);
    }

    /// <summary>Esce chi ha l'identità <paramref name="id"/>; falso se non c'era.</summary>
    public bool Remove(Guid id)
    {
        if (!_combatants.Remove(id, out var combatant))
        {
            return false;
        }

        _order.Remove(combatant);
        return true;
    }

    public bool TryGet(Guid id, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out Combatant? combatant) =>
        _combatants.TryGetValue(id, out combatant);

    /// <summary>Passano <paramref name="deltaSeconds"/> secondi per tutti: ricariche ed effetti a tempo.</summary>
    public void Tick(double deltaSeconds)
    {
        foreach (var combatant in _order)
        {
            combatant.Tick(deltaSeconds);
        }
    }
}
