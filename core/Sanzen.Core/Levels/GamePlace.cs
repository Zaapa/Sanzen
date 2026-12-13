namespace Sanzen.Core.Levels;

/// <summary>Un luogo del gioco nel mondo (<see cref="PlaceMap"/>): com'è scritto, dov'è il suo angolo e dove portano le sue uscite.</summary>
public sealed record GamePlace(Level Level, float CornerX, IReadOnlyList<PlaceExit> Exits)
{
    public string Name => Level.Name;
}
