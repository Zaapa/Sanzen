namespace Sanzen.Core.Levels;

/// <summary>Una luce senza pezzo (il marcatore <c>luce</c>), nel mezzo della sua cella.</summary>
public readonly record struct PlacedLight(float X, float Y, float Z, LevelLightSpec Light, bool InBuilding);
