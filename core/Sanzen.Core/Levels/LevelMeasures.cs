namespace Sanzen.Core.Levels;

/// <summary>
/// Le misure che <see cref="LevelCheck"/> pretende, in metri (ARCHITETTURA §7.5). Valgono a ogni quota in cui si cammina, e
/// si cambiano qui: il controllo non ne ha altre. In una stanza del dungeon il lato, i corridoi, il soffitto e le porte li dice la sua
/// tipologia, da <c>tipologie_stanze.json</c> (SNZ-168).
/// </summary>
public sealed record LevelMeasures
{
    /// <summary>Quanto è alto chi cammina in piedi: i dati del personaggio (<c>player.standHeight</c>, SNZ-249); un test lo tiene uguale al file dei dati.</summary>
    public float StandHeight { get; init; } = 1.8f;

    /// <summary>Quanto è alto da accovacciato (<c>player.crouchHeight</c>): più basso di così non si passa.</summary>
    public float CrouchHeight { get; init; } = 1.45f;

    public int Corridor { get; init; } = 4;

    public int DoorWidth { get; init; } = 2;

    public int DoorHeight { get; init; } = 3;

    /// <summary>Quanto può essere lungo un passaggio stretto.</summary>
    public int DoorDepth { get; init; } = 2;

    /// <summary>
    /// In un edificio, quanto può essere profonda una nicchia: l'angolo di una stanza accanto a un camino o a una scala. E
    /// dappertutto, per quanto basta la larghezza della scala davanti ai suoi due capi.
    /// </summary>
    public int NicheDepth { get; init; } = 3;

    public int RoomSide { get; init; } = 8;

    public float Ceiling { get; init; } = 4f;

    /// <summary>Il soffitto sopra un soppalco: lì non si corre e non si combatte.</summary>
    public float UpperCeiling { get; init; } = 3f;

    /// <summary>Quanto è alto, all'aperto, ciò che nasconde il bordo.</summary>
    public int EdgeHeight { get; init; } = 4;

    public float StairWidth { get; init; } = 2f;

    /// <summary>Quanto sale al più una scala per ogni metro in pianta: 0,84 sono 40°.</summary>
    public float StairSlope { get; init; } = 0.84f;

    /// <summary>Quanto è piano, e largo come la scala, ai suoi due capi.</summary>
    public int StairLanding { get; init; } = 2;

    /// <summary>Lo spazio libero sopra ogni punto di una scala.</summary>
    public float StairHeadroom { get; init; } = 3f;

    /// <summary>Da quale salto in su, sul fianco di una scala, ci vuole un parapetto.</summary>
    public float Drop { get; init; } = 1f;

    /// <summary>Su ciò che è alto fin qui, dal pavimento, si può saltare (SNZ-118); più in alto no, anche se il salto ci arriva.</summary>
    public float Climb { get; init; } = 1.05f;
}
