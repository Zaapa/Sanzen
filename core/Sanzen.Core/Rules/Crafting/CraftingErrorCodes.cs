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

    /// <summary>La ricetta non si lavora a mano (non ha <c>handwork</c>, SNZ-274): c'è solo «Forgia».</summary>
    public const string NoHandwork = "crafting_no_handwork";

    /// <summary>
    /// Qualcuno ci sta lavorando a mano (SNZ-275): la struttura e il suo deposito sono suoi finché il lavoro non finisce, e chi lavora ha un
    /// lavoro alla volta.
    /// </summary>
    public const string StructureBusy = "crafting_structure_busy";

    /// <summary>
    /// I numeri di una fase del lavoro a mano non sono possibili (SNZ-275): i gesti non sono quanti ne ha la fase, o la fase è durata meno
    /// del suo minimo. Il lavoro resta com'era.
    /// </summary>
    public const string HandworkRejected = "crafting_handwork_rejected";

    /// <summary>Non c'è un lavoro a mano aperto a quel punto (SNZ-275): la colata senza un lavoro cominciato, o la fine prima della colata.</summary>
    public const string HandworkNotOpen = "crafting_handwork_not_open";
}
