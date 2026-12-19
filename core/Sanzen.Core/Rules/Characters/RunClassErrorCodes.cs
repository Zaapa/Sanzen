namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// I codici dei no alla classe della run scelta all'altare (SNZ-350, <see cref="RunClassChoice.WhyNot"/>): stabili, e a schermo con
/// <c>error.&lt;codice&gt;</c>.
/// </summary>
public static class RunClassErrorCodes
{
    /// <summary>La classe non c'è nei dati.</summary>
    public const string UnknownClass = "run_class_unknown";

    /// <summary>La classe c'è, ma il personaggio non l'ha sbloccata (una sottoclasse il cui nodo non è sbloccato).</summary>
    public const string Locked = "run_class_locked";

    /// <summary>Il personaggio è nel dungeon: durante la run la classe non cambia.</summary>
    public const string InRun = "run_class_in_run";
}
