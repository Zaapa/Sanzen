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

    /// <summary>La struttura non è costruita su nessun lotto (SNZ-230): non ci si lavora e non si prende dal suo deposito.</summary>
    public const string StructureNotBuilt = "building_structure_not_built";

    /// <summary>Chi chiede è oltre <c>interaction.workReach</c> dal lotto della struttura costruita (SNZ-230).</summary>
    public const string StructureTooFar = "building_structure_too_far";

    /// <summary>Chi costruisce non ha tutto ciò che la struttura costa.</summary>
    public const string MissingCost = "building_missing_cost";
}
