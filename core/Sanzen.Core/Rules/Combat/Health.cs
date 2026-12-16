using Sanzen.Core.Data.Definitions;

namespace Sanzen.Core.Rules.Combat;

/// <summary>
/// La vita di chi combatte (ARCHITETTURA §11.1 E-2): la massima è la statistica <see cref="StatId.MaxHealth"/>
/// (almeno 1), quella di adesso parte piena, scende coi colpi e risale con le cure senza superare la
/// massima. A zero si è morti, e una cura non riporta in vita (la rinascita è di T-042).
/// </summary>
public sealed class Health
{
    // Il tipo Stats si nomina col suo modulo: dentro Sanzen.Core.Rules il nome Stats è quello del modulo.
    private readonly Rules.Stats.Stats _stats;
    private int _current;

    public Health(Rules.Stats.Stats stats)
    {
        _stats = stats ?? throw new ArgumentNullException(nameof(stats));
        _current = Max;
    }

    public int Max => Math.Max(1, _stats.Rounded(StatId.MaxHealth));

    /// <summary>La vita di adesso: se la massima scende (un'arma tolta), la segue.</summary>
    public int Current => Math.Min(_current, Max);

    public bool IsDead => Current <= 0;

    /// <summary>Sul client: la vita è <paramref name="current"/>, come l'ha detta l'ospite.</summary>
    public void Show(int current)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(current);
        _current = current;
    }

    /// <summary>Toglie fino a <paramref name="amount"/> punti (0 o più); l'esito dice quanti.</summary>
    public int Lose(int amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        var lost = Math.Min(amount, Current);
        _current = Current - lost;
        return lost;
    }

    /// <summary>Chi è morto rinasce (SNZ-42): torna a vita piena. Su chi è vivo non cambia niente.</summary>
    public void Revive()
    {
        if (IsDead)
        {
            _current = Max;
        }
    }

    /// <summary>Rende fino a <paramref name="amount"/> punti (0 o più), senza superare la massima; l'esito dice quanti.</summary>
    public int Restore(int amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        if (IsDead)
        {
            return 0;
        }

        var restored = Math.Min(amount, Max - Current);
        _current = Current + restored;
        return restored;
    }
}
