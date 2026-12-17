using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Save;

/// <summary>
/// Un lotto del campo base con la struttura che il gruppo ci ha costruito (ARCHITETTURA §8.2, SNZ-26, dalla versione 9): il nome del
/// lotto (<c>&lt;x&gt;_&lt;z&gt;</c> del suo marcatore, <c>Levels/Plots.IdOf</c>) e la struttura, da <c>strutture.json</c>. I lotti
/// liberi non si scrivono.
/// </summary>
public sealed record CampaignPlot(string PlotId, StructureId StructureId);
