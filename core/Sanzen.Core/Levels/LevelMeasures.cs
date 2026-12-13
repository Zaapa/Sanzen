namespace Sanzen.Core.Levels;

/// <summary>
/// Le misure che <see cref="LevelCheck"/> pretende, in metri (ARCHITETTURA §7.5). Valgono a ogni quota in cui si cammina, e
/// si cambiano qui: il controllo non ne ha altre.
/// </summary>
public sealed record LevelMeasures
{
    public int Corridor { get; init; } = 4;

    public int DoorWidth { get; init; } = 2;

    public int DoorHeight { get; init; } = 3;

    /// <summary>Quanto può essere lungo un passaggio stretto; è anche il pianerottolo di una scala.</summary>
    public int DoorDepth { get; init; } = 2;

    public int RoomSide { get; init; } = 8;

    public int BossRoomSide { get; init; } = 16;

    public float Ceiling { get; init; } = 4f;

    public float BossCeiling { get; init; } = 6f;

    /// <summary>Quanto è alto, all'aperto, ciò che nasconde il bordo.</summary>
    public int EdgeHeight { get; init; } = 4;

    public float StairWidth { get; init; } = 2f;

    /// <summary>Quanto sale al più una scala per ogni metro in pianta: 1 sono 45°.</summary>
    public float StairSlope { get; init; } = 1f;

    /// <summary>Lo spazio libero sopra ogni punto di una scala.</summary>
    public float StairHeadroom { get; init; } = 3f;

    /// <summary>Da quale salto in su, sul fianco di una scala, ci vuole un parapetto.</summary>
    public float Drop { get; init; } = 1f;
}
