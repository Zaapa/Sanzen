namespace Sanzen.Core.Rules.Combat;

/// <summary>
/// Quanto resta di un tempo che scende, come parte del tempo intero (SNZ-302, docs/ABILITA_CLASSE.md §7): l'arco che si svuota sopra uno stato, l'ombra
/// che cala su un'abilità in ricarica. Il tempo intero è quello visto quando il tempo è partito o ripartito: chi guarda sa solo quanto resta (gli stati
/// li dice l'ospite), e la ricarica con la stamina finita è più lunga di quella dei dati. Niente si crea: una per tempo, riusata a ogni fotogramma.
/// </summary>
public sealed class Drain
{
    /// <summary>Di quanto deve risalire il tempo che resta per contare come ripartito: meno è un ritocco di chi decide, non un tempo nuovo.</summary>
    public const double RestartSeconds = 0.25;

    private double _last;

    /// <summary>Il tempo intero di adesso; 0 se il tempo non scende.</summary>
    public double Whole { get; private set; }

    /// <summary>Con <paramref name="remaining"/> secondi che restano: la parte che resta, da 1 (appena partito) a 0 (finito o fermo).</summary>
    public double Fill(double remaining)
    {
        if (!(remaining > 0))
        {
            (_last, Whole) = (0, 0);
            return 0;
        }

        if (remaining > _last + RestartSeconds || remaining > Whole)
        {
            Whole = remaining;
        }

        _last = remaining;
        return Math.Clamp(remaining / Whole, 0, 1);
    }
}
