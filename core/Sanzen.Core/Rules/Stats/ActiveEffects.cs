namespace Sanzen.Core.Rules.Stats;

/// <summary>
/// I modificatori a tempo di chi combatte (ARCHITETTURA §11.1 E-2): ognuno entra nelle sue
/// <see cref="Stats"/> con la fonte <see cref="ModifierSources.Effect"/> e se ne va da solo quando il
/// suo tempo scade (<see cref="Tick"/>, che chiama il sistema del combattimento a ogni passo).
/// </summary>
public sealed class ActiveEffects(Stats stats)
{
    private readonly Stats _stats = stats ?? throw new ArgumentNullException(nameof(stats));
    private readonly List<ActiveEffect> _effects = [];

    /// <summary>Gli effetti in corso, coi secondi che mancano.</summary>
    public IReadOnlyList<ActiveEffect> All => _effects;

    /// <summary><paramref name="modifier"/> per <paramref name="durationSeconds"/> secondi (più di 0).</summary>
    public void Apply(StatModifier modifier, double durationSeconds)
    {
        ArgumentNullException.ThrowIfNull(modifier);
        if (!(double.IsFinite(durationSeconds) && durationSeconds > 0))
        {
            throw new ArgumentOutOfRangeException(nameof(durationSeconds), durationSeconds, "Un effetto a tempo dura più di 0 secondi.");
        }

        var timed = modifier with { Source = ModifierSources.Effect };
        _stats.Add(timed);
        _effects.Add(new ActiveEffect(timed, durationSeconds));
    }

    /// <summary>Passano <paramref name="deltaSeconds"/> secondi: gli effetti scaduti si tolgono dalle statistiche.</summary>
    public void Tick(double deltaSeconds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(deltaSeconds);
        for (var index = _effects.Count - 1; index >= 0; index--)
        {
            var effect = _effects[index] with { RemainingSeconds = _effects[index].RemainingSeconds - deltaSeconds };
            if (effect.RemainingSeconds <= 0)
            {
                _stats.Remove(effect.Modifier);
                _effects.RemoveAt(index);
            }
            else
            {
                _effects[index] = effect;
            }
        }
    }
}

/// <summary>Un modificatore a tempo in corso e i secondi che gli mancano.</summary>
public sealed record ActiveEffect(StatModifier Modifier, double RemainingSeconds);
