namespace Sanzen.Core.Data.Graphics;

/// <summary>Le tre distanze visibili (<c>viewDistances</c> in <c>grafica.json</c>).</summary>
public sealed record ViewRanges(ViewRange Short, ViewRange Medium, ViewRange Long);
