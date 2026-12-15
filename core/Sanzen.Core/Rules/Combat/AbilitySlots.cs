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
