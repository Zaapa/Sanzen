namespace Sanzen.Core.Data.Graphics;

/// <summary>Le misure di una qualità delle ombre.</summary>
/// <param name="AtlasSize">Il lato, in pixel, della texture in cui il motore disegna le ombre.</param>
/// <param name="SunDistance">Fin dove il sole fa ombra, in metri dalla camera.</param>
public sealed record ShadowDetail(int AtlasSize, double SunDistance);
