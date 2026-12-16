namespace Sanzen.Core.Rules.Dungeon;

/// <summary>
/// Il lato di un'uscita di un pezzo, nell'ordine in cui un quarto di giro lo sposta (come i lati dei <c>.livello</c>: nord, ovest, sud,
/// est, il giro di Godot attorno a Y).
/// </summary>
public enum RoomSide
{
    North,
    West,
    South,
    East,
}

/// <summary>I giri dei lati.</summary>
public static class RoomSides
{
    /// <summary>Il lato <paramref name="side"/> di un pezzo girato di <paramref name="turns"/> quarti.</summary>
    public static RoomSide Turned(this RoomSide side, int turns) => (RoomSide)((((int)side + turns) % 4 + 4) % 4);
}
