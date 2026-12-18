namespace Sanzen.Core.Levels;

/// <summary>Un pezzo messo al centimetro (la parte <c>copie</c>), in metri dall'angolo del luogo; y = 0 è dove si cammina.</summary>
public sealed record LevelCopy(string Piece, float X, float Y, float Z, float Degrees, float Scale, LevelLightSpec? Light, int Line)
{
    /// <summary>Il gruppo della copia (<c>gruppo &lt;nome&gt;</c> in coda, SNZ-40), che un sistema cerca per nome: le luci che il Buio spegne; <c>null</c> se non ne ha.</summary>
    public string? Group { get; init; }
}
