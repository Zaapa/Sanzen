using Sanzen.Core.Data.Parameters;

namespace Sanzen.Core.Rules.Combat;

/// <summary>
/// La carica di un tiro (SNZ-20): sale mentre si tende, in <see cref="CombatParameters.ChargeSeconds"/> fino a 1, e resta lì; rilasciando, il tiro
/// parte sempre, con la carica che c'è ma non meno di <see cref="CombatParameters.LeastCharge"/> (SNZ-224). Dopo si ricomincia da 0.
/// </summary>
public sealed class ShotCharge(CombatParameters parameters)
{
    private readonly CombatParameters _parameters = parameters ?? throw new ArgumentNullException(nameof(parameters));

    /// <summary>Quanto è carico, da 0 a 1.</summary>
    public double Value { get; private set; }

    /// <summary>
    /// Un passo: tendendo (<paramref name="drawing"/>) la carica sale, se no resta com'è. Con la stamina finita sale <paramref name="slowdown"/> volte
    /// più piano (SNZ-246, <see cref="StaminaPool.Slowdown"/>).
    /// </summary>
    public void Step(bool drawing, double seconds, double slowdown = 1)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(slowdown, 1);
        if (drawing && seconds > 0)
        {
            Value = Math.Min(1, Value + (seconds / (_parameters.ChargeSeconds * slowdown)));
        }
    }

    /// <summary>Si rilascia: la carica con cui parte il tiro, quella che c'è e non meno del minimo dei parametri. Dopo è 0.</summary>
    public double Release()
    {
        var charge = Math.Max(Value, _parameters.LeastCharge);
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

    /// <summary>
    /// Come sopra, ma mai sotto <paramref name="leastCharge"/> (SNZ-224): il tiro di chi ha rilasciato subito parte col minimo dei parametri anche se
    /// l'ospite ha visto il suo tiro di prima poco fa, e l'ospite rifiuta solo le cariche impossibili, cioè sopra il tempo passato.
    /// </summary>
    public static double Bound(double claimed, double sinceLastUse, double chargeSeconds, double leastCharge) =>
        Math.Max(Math.Min(Bound(claimed), leastCharge), Bound(claimed, sinceLastUse, chargeSeconds));
}
