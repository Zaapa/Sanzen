using Sanzen.Core.Data.Parameters;

namespace Sanzen.Core.Rules.Combat;

/// <summary>
/// La carica di un tiro (SNZ-20): sale mentre si tende, in <see cref="CombatParameters.ChargeSeconds"/> fino a 1, e resta lì; rilasciando, il tiro
/// parte solo da <see cref="CombatParameters.LeastCharge"/> in su, se no non succede niente. In ogni caso dopo si ricomincia da 0.
/// </summary>
public sealed class ShotCharge(CombatParameters parameters)
{
    private readonly CombatParameters _parameters = parameters ?? throw new ArgumentNullException(nameof(parameters));

    /// <summary>Quanto è carico, da 0 a 1.</summary>
    public double Value { get; private set; }

    /// <summary>Se rilasciando adesso il tiro partirebbe.</summary>
    public bool IsReady => Value >= _parameters.LeastCharge && Value > 0;

    /// <summary>Un passo: tendendo (<paramref name="drawing"/>) la carica sale, se no resta com'è.</summary>
    public void Step(bool drawing, double seconds)
    {
        if (drawing && seconds > 0)
        {
            Value = Math.Min(1, Value + (seconds / _parameters.ChargeSeconds));
        }
    }

    /// <summary>Si rilascia: la carica con cui parte il tiro, o <c>null</c> se era troppo poca. Dopo è 0.</summary>
    public double? Release()
    {
        var charge = IsReady ? Value : (double?)null;
        Value = 0;
        return charge;
    }

    /// <summary>Si smette senza tirare.</summary>
    public void Cancel() => Value = 0;

    /// <summary>
    /// La carica che un client dice d'aver tirato, come la usa l'ospite (SNZ-20): fra 0 e 1, così chi la scrive a mano non tira più forte di un
    /// tiro carico del tutto. Che sia un numero finito lo guarda chi legge il messaggio.
    /// </summary>
    public static double Bound(double claimed) => Math.Clamp(claimed, 0, 1);

    /// <summary>
    /// La carica che un client dice d'aver tirato, come la accetta l'ospite (SNZ-20): fra 0 e 1, e non più di quanta se ne carica nel tempo passato
    /// dal suo tiro di prima (<paramref name="sinceLastUse"/>, in secondi, diviso <paramref name="chargeSeconds"/>). Così chi la scrive a mano non
    /// tira più forte di un tiro carico del tutto, né carico del tutto a ogni ricarica.
    /// </summary>
    public static double Bound(double claimed, double sinceLastUse, double chargeSeconds) =>
        Math.Min(Bound(claimed), chargeSeconds > 0 ? sinceLastUse / chargeSeconds : 1);
}
