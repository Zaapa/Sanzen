namespace Sanzen.Core.Levels;

/// <summary>Forza, portata in metri e ombra di una luce, scritte nel luogo.</summary>
public readonly record struct LevelLightSpec(float Energy, float Range, bool Shadow);
