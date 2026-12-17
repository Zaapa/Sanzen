namespace Sanzen.Core.Rules.Crafting;

/// <summary>I codici degli esiti attesi della lavorazione (SNZ-27): stabili, e a schermo con <c>error.&lt;codice&gt;</c>.</summary>
public static class CraftingErrorCodes
{
    /// <summary>La ricetta non c'è in <c>ricette.json</c>.</summary>
    public const string UnknownRecipe = "crafting_unknown_recipe";

    /// <summary>Chi la chiede non ha il job scritto nella ricetta.</summary>
    public const string WrongJob = "crafting_wrong_job";

    /// <summary>Nel contenitore non ci sono tutti i materiali, quanti ne servono.</summary>
    public const string MissingMaterials = "crafting_missing_materials";

    /// <summary>Il prodotto non entra tutto nel deposito della struttura (SNZ-216): la lavorazione non parte.</summary>
    public const string StoreFull = "crafting_store_full";

    /// <summary>La pila chiesta dal deposito non c'è più com'era (l'ha presa un altro): niente cambia.</summary>
    public const string StoreChanged = "crafting_store_changed";
}
