using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Save;

/// <summary>
/// Un lotto del campo base con la struttura che il gruppo ci ha costruito (ARCHITETTURA §8.2, SNZ-26, dalla versione 9): il nome del
/// lotto (<c>&lt;x&gt;_&lt;z&gt;</c> del suo marcatore, <c>Levels/Plots.IdOf</c>) e la struttura, da <c>strutture.json</c>. I lotti
/// liberi non si scrivono.
/// </summary>
/// <param name="Store">
/// Il deposito della struttura (SNZ-216, dalla versione 11), con le pile al loro posto; <c>null</c> se la struttura non ne ha uno o è
/// vuoto. Solo sul disco: in memoria i depositi stanno in <see cref="Campaign.StructureStores"/>, e li sposta <see cref="CampaignCodec"/>.
/// </param>
public sealed record CampaignPlot(string PlotId, StructureId StructureId, IReadOnlyList<PlacedStack>? Store = null);
