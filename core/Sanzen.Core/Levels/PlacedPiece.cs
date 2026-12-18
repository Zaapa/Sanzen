using Sanzen.Core.Data.Definitions;

namespace Sanzen.Core.Levels;

/// <summary>Un pezzo al suo posto, in metri dall'angolo del luogo; il giro è attorno a y, in gradi.</summary>
/// <param name="Piece">Che cosa.</param>
/// <param name="X">Verso est.</param>
/// <param name="Y">L'altezza della base.</param>
/// <param name="Z">Verso sud.</param>
/// <param name="Degrees">Il giro.</param>
/// <param name="Scale">La scala.</param>
/// <param name="Light">La sua luce, se il pezzo ne ha una.</param>
/// <param name="InBuilding">Se è di un edificio.</param>
public readonly record struct PlacedPiece(PieceDef Piece, float X, float Y, float Z, float Degrees, float Scale, LevelLightSpec? Light, bool InBuilding)
{
    /// <summary>Il gruppo della sua copia (<see cref="LevelCopy.Group"/>, SNZ-40); <c>null</c> se non ne ha.</summary>
    public string? Group { get; init; }
}
