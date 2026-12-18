using System.Numerics;

namespace Sanzen.Core.Data.Graphics;

/// <summary>La luce e il cielo a un'ora precisa, coi campi di <see cref="DaylightMoment"/>; i colori sono rosso, verde e blu da 0 a 1, come nel file.</summary>
public readonly record struct DaylightLook(
    float SunTurn,
    float SunHeight,
    float SunEnergy,
    Vector3 SunColor,
    float PlaceColor,
    float SunGlow,
    float AmbientEnergy,
    SkyLook Sky)
{
    /// <summary>La forza del sole senza quella della luna: di notte, quando il sole non ha il colore del luogo, è 0.</summary>
    public float DayEnergy => IsMoon ? 0f : SunEnergy;

    /// <summary>Se il disco nel cielo è la luna (SNZ-271): quando il sole non ha il colore del luogo.</summary>
    public bool IsMoon => PlaceColor <= 0f;
}
