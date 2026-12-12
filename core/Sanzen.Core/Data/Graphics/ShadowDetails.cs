namespace Sanzen.Core.Data.Graphics;

/// <summary>Le misure delle ombre basse e alte (<c>shadows</c> in <c>grafica.json</c>); spente non ne hanno.</summary>
public sealed record ShadowDetails(ShadowDetail Low, ShadowDetail High);
