namespace Sanzen.Core.Rules.Building;

/// <summary>I codici degli esiti attesi della costruzione sui lotti (SNZ-26): stabili, e a schermo con <c>error.&lt;codice&gt;</c>.</summary>
public static class BuildingErrorCodes
{
    /// <summary>La struttura non c'è in <c>strutture.json</c>.</summary>
    public const string UnknownStructure = "building_unknown_structure";

    /// <summary>Il lotto non c'è nel campo base.</summary>
    public const string UnknownPlot = "building_unknown_plot";

    /// <summary>Sul lotto c'è già una struttura.</summary>
    public const string PlotTaken = "building_plot_taken";

    /// <summary>La struttura è già costruita: nella MVP ognuna una volta sola.</summary>
    public const string AlreadyBuilt = "building_already_built";

    /// <summary>Chi costruisce non ha tutto ciò che la struttura costa.</summary>
    public const string MissingCost = "building_missing_cost";
}
