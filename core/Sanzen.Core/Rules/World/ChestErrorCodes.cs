namespace Sanzen.Core.Rules.World;

/// <summary>I codici degli esiti attesi delle casse (SNZ-241): stabili, e a schermo con <c>error.&lt;codice&gt;</c>.</summary>
public static class ChestErrorCodes
{
    /// <summary>La pila chiesta non è più com'era (l'ha presa o spostata un altro): niente cambia.</summary>
    public const string Changed = "chest_changed";

    /// <summary>Nella cassa non entra niente di ciò che si vuole mettere.</summary>
    public const string Full = "chest_full";

    /// <summary>Lì non c'è una cassa da aprire, o è troppo lontana.</summary>
    public const string Unreachable = "chest_unreachable";
}
