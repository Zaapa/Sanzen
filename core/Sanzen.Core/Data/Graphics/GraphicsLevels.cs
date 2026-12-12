namespace Sanzen.Core.Data.Graphics;

/// <summary>I valori di ciascun livello (<c>levels</c> in <c>grafica.json</c>).</summary>
public sealed record GraphicsLevels(GraphicsValues Low, GraphicsValues Medium, GraphicsValues High);
