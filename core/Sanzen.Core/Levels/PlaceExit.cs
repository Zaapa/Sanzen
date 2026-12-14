using System.Numerics;

namespace Sanzen.Core.Levels;

/// <summary>
/// Un'uscita di un luogo del gioco (SNZ-24): porta a un altro luogo, e ci si arriva da quello. È del luogo, mai di un suo
/// edificio: la porta sul retro della casa comune non porta fuori dal campo.
/// </summary>
/// <param name="From">Il luogo di cui è l'uscita.</param>
/// <param name="To">Il nome del luogo in cui porta.</param>
/// <param name="Marker">Il suo marcatore.</param>
public sealed record PlaceExit(string From, string To, LevelMarker Marker)
{
    /// <summary>A quanti metri dall'uscita, verso l'interno, si arriva: fuori dalla portata dell'invito a tornare.</summary>
    public const float ArrivalDistance = 4f;

    /// <summary>Il mezzo dell'uscita, coi piedi, in metri dall'angolo del luogo.</summary>
    public Vector3 Middle => Marker.Side is LevelSide.East or LevelSide.West
        ? new Vector3(Marker.X + 0.5f, Marker.Layer - 1f, Marker.Z + (Marker.Width / 2f))
        : new Vector3(Marker.X + (Marker.Width / 2f), Marker.Layer - 1f, Marker.Z + 0.5f);

    /// <summary>Dove arriva chi entra da qui, in metri dall'angolo del luogo.</summary>
    public Vector3 Arrival => Middle + (ArrivalDistance * Inwards);

    /// <summary>Di quanti radianti è girato chi entra, che guarda verso l'interno: a 0 si guarda verso −Z.</summary>
    public float ArrivalYaw => MathF.Atan2(-Inwards.X, -Inwards.Z);

    private Vector3 Inwards => Marker.Side switch
    {
        LevelSide.North => Vector3.UnitZ,
        LevelSide.East => -Vector3.UnitX,
        LevelSide.West => Vector3.UnitX,
        _ => -Vector3.UnitZ,
    };
}
