namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// I codici dei no allo sblocco di un nodo dell'albero di una classe (SNZ-345): stabili, e a schermo con <c>error.&lt;codice&gt;</c>. Il
/// dettaglio dell'errore è l'ID del nodo di cui si parla (per <see cref="Requires"/> quello che serve prima).
/// </summary>
public static class ClassTreeErrorCodes
{
    /// <summary>La classe non c'è nei dati, o il suo albero non ha quel nodo.</summary>
    public const string UnknownNode = "class_tree_unknown_node";

    /// <summary>Il nodo è già sbloccato.</summary>
    public const string AlreadyUnlocked = "class_tree_already_unlocked";

    /// <summary>Un nodo richiesto non è ancora sbloccato: «Serve prima: ‹nodo›».</summary>
    public const string Requires = "class_tree_requires";

    /// <summary>I punti non spesi della classe sono meno del costo: «Punti insufficienti».</summary>
    public const string NotEnoughPoints = "class_tree_not_enough_points";
}
