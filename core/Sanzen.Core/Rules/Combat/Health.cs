using Sanzen.Core.Data.Definitions;

namespace Sanzen.Core.Rules.Combat;

/// <summary>
/// La vita di chi combatte (ARCHITETTURA §11.1 E-2): la massima è la statistica <see cref="StatId.MaxHealth"/>
/// (almeno 1), quella di adesso parte piena, scende coi colpi e risale con le cure senza superare la
/// massima. A zero si è morti, e una cura non riporta in vita (la rinascita è di T-042).
/// <para>A zero si può anche essere KO (SNZ-203, <see cref="IsDown"/>): a terra, né vivi né morti. Da KO una cura non fa niente; un
/// compagno rialza (<see cref="Rescue"/>), e se no si muore (<see cref="Finish"/>).</para>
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

    /// <summary>A vita zero e non KO: morto.</summary>
    public bool IsDead => Current <= 0 && !IsDown;

    /// <summary>KO (SNZ-203): a vita zero, a terra, e un compagno lo può ancora rialzare.</summary>
    public bool IsDown { get; private set; }

    /// <summary>Sul client: la vita è <paramref name="current"/>, ed è KO se <paramref name="isDown"/>, come l'ha detto l'ospite.</summary>
    public void Show(int current, bool isDown = false)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(current);
        _current = current;
        IsDown = isDown && current == 0;
    }

    /// <summary>Toglie fino a <paramref name="amount"/> punti (0 o più); l'esito dice quanti.</summary>
    public int Lose(int amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        var lost = Math.Min(amount, Current);
        _current = Current - lost;
        return lost;
    }

    /// <summary>A vita zero non muore ma va KO (SNZ-203). Su chi ha ancora vita non cambia niente.</summary>
    public void Down()
    {
        if (Current <= 0)
        {
            IsDown = true;
        }
    }

    /// <summary>Chi è KO si rialza con <paramref name="amount"/> punti (almeno 1, non più della massima). Su chi non è KO non cambia niente.</summary>
    public void Rescue(int amount)
    {
        if (IsDown)
        {
            IsDown = false;
            _current = Math.Clamp(amount, 1, Max);
        }
    }

    /// <summary>Chi è KO muore: il tempo è finito, o l'hanno colpito ancora. Su chi non è KO non cambia niente.</summary>
    public void Finish() => IsDown = false;

    /// <summary>Chi è morto rinasce (SNZ-42): torna a vita piena. Su chi è vivo o KO non cambia niente.</summary>
    public void Revive()
    {
        if (IsDead)
        {
            _current = Max;
        }
    }

    /// <summary>Rende fino a <paramref name="amount"/> punti (0 o più), senza superare la massima; l'esito dice quanti. A chi è morto o KO niente.</summary>
    public int Restore(int amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        if (Current <= 0)
        {
            return 0;
        }

        var restored = Math.Min(amount, Max - Current);
        _current = Current + restored;
        return restored;
    }
}
