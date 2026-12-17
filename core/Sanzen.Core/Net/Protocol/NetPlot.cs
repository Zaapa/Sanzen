namespace Sanzen.Core.Net.Protocol;

/// <summary>Un lotto del campo base con la sua struttura, in rete (SNZ-26): il nome del lotto e l'id di <c>strutture.json</c>, come testo.</summary>
public sealed record NetPlot(string PlotId, string StructureId);
