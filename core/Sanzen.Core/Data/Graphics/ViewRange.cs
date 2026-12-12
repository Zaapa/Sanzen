namespace Sanzen.Core.Data.Graphics;

/// <summary>
/// Una distanza visibile, in metri dalla camera: fino a <paramref name="FogBegin"/> niente nebbia, da
/// <paramref name="FogEnd"/> solo nebbia, e oltre <paramref name="CameraFar"/> non si disegna.
/// </summary>
public sealed record ViewRange(double FogBegin, double FogEnd, double CameraFar);
