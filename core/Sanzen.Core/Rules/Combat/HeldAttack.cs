using Sanzen.Core.Data.Parameters;

namespace Sanzen.Core.Rules.Combat;

/// <summary>
/// L'attacco tenuto premuto (SNZ-221). Premendo parte un colpo, come col clic; tenendo premuto, a ogni <see cref="CombatParameters.HeldAttackSeconds"/>
/// dall'ultimo colpo ne è dovuto un altro, e la combo prosegue da sé. Rilasciando la sequenza finisce: il colpo in corso resta com'è, e il prossimo non
/// parte. La interrompono anche lo scudo alzato, lo scatto e tutto ciò che toglie il comando (KO, morte, una schermata aperta): per riprendere si ripreme.
/// <para>Il colpo dovuto lo decidono le regole di sempre, come un clic: se non parte (la ricarica non è finita, chi colpisce barcolla) lo si richiede
/// a ogni passo per <see cref="CombatParameters.HeldAttackWindowSeconds"/>, poi la sequenza si ferma. Qui solo il quando: il colpo lo chiede chi la usa.</para>
/// </summary>
public sealed class HeldAttack(CombatParameters parameters)
{
    // Gli arrotondamenti dei passi: un colpo dovuto fra un milionesimo di secondo è dovuto adesso.
    private const double Slack = 1e-6;

    private readonly CombatParameters _parameters = parameters ?? throw new ArgumentNullException(nameof(parameters));

    // Fra quanto è dovuto il prossimo colpo: sotto zero, da quanto lo si aspetta.
    private double _untilDue;

    /// <summary>Vero finché la sequenza va avanti.</summary>
    public bool IsOn { get; private set; }

    /// <summary>Il tasto è stato premuto: la sequenza comincia, e il primo colpo è dovuto subito (lo chiede il clic).</summary>
    public void Press() => (IsOn, _untilDue) = (true, 0);

    /// <summary>
    /// Un colpo della sequenza è partito: il prossimo è dovuto fra <see cref="CombatParameters.HeldAttackSeconds"/>, per <paramref name="slowdown"/> se
    /// è partito con la stamina finita (SNZ-246, <see cref="StaminaPool.Slowdown"/>, come la sua ricarica).
    /// </summary>
    public void Struck(double slowdown = 1)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(slowdown, 1);
        _untilDue = _parameters.HeldAttackSeconds * slowdown;
    }

    /// <summary>
    /// Passano <paramref name="seconds"/> secondi, col tasto tenuto (<paramref name="isHeld"/>) o no, e con chi colpisce libero di farlo
    /// (<paramref name="isFree"/>: né scudo alzato, né scatto, né altro che toglie il comando). Vero se adesso va chiesto un colpo.
    /// </summary>
    public bool Step(double seconds, bool isHeld, bool isFree)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(seconds);
        if (!IsOn)
        {
            return false;
        }

        if (!isHeld || !isFree)
        {
            Stop();
            return false;
        }

        _untilDue -= seconds;
        if (_untilDue > Slack)
        {
            return false;
        }

        if (-_untilDue > _parameters.HeldAttackWindowSeconds + Slack)
        {
            Stop();
            return false;
        }

        return true;
    }

    /// <summary>La sequenza finisce: per riprenderla si ripreme.</summary>
    public void Stop() => IsOn = false;
}
