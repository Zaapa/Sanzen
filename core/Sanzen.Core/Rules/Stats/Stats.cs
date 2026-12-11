using Sanzen.Core.Data.Definitions;

namespace Sanzen.Core.Rules.Stats;

/// <summary>
/// Le statistiche di chi combatte (ARCHITETTURA §11.1 E-2), uguali per personaggi, nemici e NPC: i valori
/// di base e i modificatori di tutte le fonti. Una statistica finale è
/// <c>(base + Σ Add) × (1 + Σ Multiply)</c> (<see cref="Compute"/>); una statistica senza base vale 0 di base.
/// </summary>
public sealed class Stats
{
    private readonly Dictionary<StatId, double> _base;
    private readonly List<StatModifier> _modifiers = [];

    public Stats(IReadOnlyDictionary<StatId, double> baseValues)
    {
        ArgumentNullException.ThrowIfNull(baseValues);
        _base = new Dictionary<StatId, double>(baseValues);
    }

    /// <summary>I modificatori di adesso, nell'ordine in cui sono entrati.</summary>
    public IReadOnlyList<StatModifier> Modifiers => _modifiers;

    /// <summary>Il valore di base di <paramref name="stat"/>, senza modificatori.</summary>
    public double BaseOf(StatId stat) => _base.GetValueOrDefault(stat);

    /// <summary>Il valore finale di <paramref name="stat"/>, coi modificatori di tutte le fonti.</summary>
    public double Value(StatId stat) => Compute(BaseOf(stat), _modifiers.Where(modifier => modifier.Stat == stat));

    /// <summary>Il valore finale arrotondato all'intero più vicino (le metà in su): la vita e il danno sono interi.</summary>
    public int Rounded(StatId stat) => (int)Math.Round(Value(stat), MidpointRounding.AwayFromZero);

    /// <summary>I modificatori della fonte <paramref name="source"/> diventano <paramref name="modifiers"/>; gli altri restano.</summary>
    public void SetSource(string source, IEnumerable<StatModifier> modifiers)
    {
        ArgumentException.ThrowIfNullOrEmpty(source);
        ArgumentNullException.ThrowIfNull(modifiers);
        var replacement = modifiers.ToList();
        if (replacement.Any(modifier => modifier.Source != source))
        {
            throw new ArgumentException($"Tutti i modificatori sostituiti sono della fonte '{source}'.", nameof(modifiers));
        }

        _modifiers.RemoveAll(modifier => modifier.Source == source);
        _modifiers.AddRange(replacement);
    }

    /// <summary>Un modificatore in più (un effetto a tempo, per esempio).</summary>
    public void Add(StatModifier modifier)
    {
        ArgumentNullException.ThrowIfNull(modifier);
        _modifiers.Add(modifier);
    }

    /// <summary>Toglie <paramref name="modifier"/> (proprio quello, non uno uguale); falso se non c'era.</summary>
    public bool Remove(StatModifier modifier)
    {
        var index = _modifiers.FindIndex(candidate => ReferenceEquals(candidate, modifier));
        if (index < 0)
        {
            return false;
        }

        _modifiers.RemoveAt(index);
        return true;
    }

    /// <summary>La formula di E-2: <c>(base + Σ Add) × (1 + Σ Multiply)</c>.</summary>
    public static double Compute(double baseValue, IEnumerable<StatModifier> modifiers)
    {
        ArgumentNullException.ThrowIfNull(modifiers);
        var add = 0.0;
        var multiply = 0.0;
        foreach (var modifier in modifiers)
        {
            switch (modifier.Kind)
            {
                case ModifierKind.Add:
                    add += modifier.Value;
                    break;
                case ModifierKind.Multiply:
                    multiply += modifier.Value;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(modifiers), modifier.Kind, "Tipo di modificatore sconosciuto.");
            }
        }

        return (baseValue + add) * (1 + multiply);
    }
}
