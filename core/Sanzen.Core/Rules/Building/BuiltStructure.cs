using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Rules.Building;

/// <summary>Una struttura costruita (SNZ-26): su quale lotto del campo base (il suo nome, <c>Levels/Plots.IdOf</c>) e quale.</summary>
public sealed record BuiltStructure(string PlotId, StructureId StructureId);
