using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Rules.Combat;

/// <summary>
/// Le abilità di chi combatte e le loro ricariche (ARCHITETTURA §11.1 E-2). Le abilità della classe (con lo
/// sblocco ai livelli, T-019) e dello stadio di una specie (T-021) stanno in <see cref="Abilities"/>; la
/// ricarica vale per ogni abilità usata, anche quella di un oggetto (la pozione).
/// </summary>
public sealed class AbilitySlots
{
    private readonly List<AbilityId> _abilities = [];
    private readonly List<AbilityId?> _slots = [];
    private readonly Dictionary<AbilityId, double> _cooldowns = [];
    private readonly Dictionary<AbilityId, double> _sinceUse = [];

    public AbilitySlots(IEnumerable<AbilityId>? abilities = null)
    {
        foreach (var ability in abilities ?? [])
        {
            Learn(ability);
        }
    }

    /// <summary>Le abilità, nell'ordine in cui sono entrate.</summary>
    public IReadOnlyList<AbilityId> Abilities => _abilities;

    /// <summary>
    /// Le abilità dei posti della classe (SNZ-297, <c>abilities</c> di <c>classi.json</c>), in ordine di posto: le usano i comandi <c>ability_1</c> e
    /// <c>ability_2</c>, e senza stamina sufficiente non partono (<see cref="AbilityService"/>). Vuoto per chi non ne ha.
    /// </summary>
    /// <remarks>Un posto vuoto (SNZ-351: la configurazione della classe può lasciarne; SNZ-348: un'abilità non ancora sbloccata) non c'è in questo elenco, e i posti dopo scalano: il posto vero lo dice <see cref="InSlot"/>.</remarks>
    public IReadOnlyList<AbilityId> Slotted => [.. _slots.OfType<AbilityId>()];

    /// <summary>L'abilità del posto <paramref name="index"/> (da 0), o <c>null</c> se il posto non c'è o è vuoto.</summary>
    public AbilityId? InSlot(int index) => index >= 0 && index < _slots.Count ? _slots[index] : null;

    /// <summary>Vero se <paramref name="ability"/> sta in un posto della classe.</summary>
    public bool IsSlotted(AbilityId ability) => _slots.Contains(ability);

    /// <summary>Mette <paramref name="ability"/> nel primo posto libero, e la impara; se c'è già non cambia niente.</summary>
    public void Slot(AbilityId ability)
    {
        if (!_slots.Contains(ability))
        {
            SlotAt(_slots.IndexOf(null) is var free and >= 0 ? free : _slots.Count, ability);
        }
    }

    /// <summary>
    /// Mette <paramref name="ability"/> nel posto <paramref name="index"/> (da 0), e la impara: i posti prima restano vuoti se non hanno già
    /// un'abilità (SNZ-351: la configurazione della classe può lasciare vuoto un posto prima di uno pieno; SNZ-348: la prima abilità della classe può non essere sbloccata quando la seconda lo è). Se è già lì non cambia niente.
    /// </summary>
    public void SlotAt(int index, AbilityId ability)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        Learn(ability);
        while (_slots.Count <= index)
        {
            _slots.Add(null);
        }

        _slots[index] = ability;
    }

    /// <summary>Svuota il posto <paramref name="index"/> (SNZ-351): l'abilità resta imparata, ma i comandi dei posti non la usano più.</summary>
    public void ClearSlot(int index)
    {
        if (index >= 0 && index < _slots.Count)
        {
            _slots[index] = null;
        }
    }

    public void Learn(AbilityId ability)
    {
        if (!_abilities.Contains(ability))
        {
            _abilities.Add(ability);
        }
    }

    /// <summary>I secondi che mancano perché <paramref name="ability"/> si possa riusare; 0 se è pronta.</summary>
    public double RemainingCooldown(AbilityId ability) => _cooldowns.GetValueOrDefault(ability);

    public bool IsReady(AbilityId ability) => RemainingCooldown(ability) <= 0;

    /// <summary>Da adesso <paramref name="ability"/> si ricarica per <paramref name="seconds"/> secondi.</summary>
    public void StartCooldown(AbilityId ability, double seconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(seconds);
        if (seconds > 0)
        {
            _cooldowns[ability] = seconds;
        }
    }

    /// <summary>
    /// I secondi passati dall'ultimo uso di <paramref name="ability"/> (SNZ-20: quanto un tiro ha potuto caricarsi);
    /// <see cref="double.PositiveInfinity"/> se non l'ha mai usata.
    /// </summary>
    public double SinceUse(AbilityId ability) => _sinceUse.GetValueOrDefault(ability, double.PositiveInfinity);

    /// <summary>Da adesso si contano i secondi dall'ultimo uso di <paramref name="ability"/>.</summary>
    public void MarkUsed(AbilityId ability) => _sinceUse[ability] = 0;

    /// <summary>
    /// La ricarica di <paramref name="ability"/> non c'è più: sul client, quando l'ospite non accetta la richiesta che
    /// l'aveva fatta partire.
    /// </summary>
    public void CancelCooldown(AbilityId ability) => _cooldowns.Remove(ability);

    /// <summary>Passano <paramref name="deltaSeconds"/> secondi per tutte le ricariche.</summary>
    public void Tick(double deltaSeconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(deltaSeconds);
        foreach (var (ability, seconds) in _sinceUse)
        {
            _sinceUse[ability] = seconds + deltaSeconds;
        }

        // Un valore cambiato o tolto mentre si scorre va bene, per Dictionary; uno aggiunto no.
        foreach (var (ability, seconds) in _cooldowns)
        {
            var remaining = seconds - deltaSeconds;
            if (remaining <= 0)
            {
                _cooldowns.Remove(ability);
            }
            else
            {
                _cooldowns[ability] = remaining;
            }
        }
    }
}
