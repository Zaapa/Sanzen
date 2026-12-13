using System.Numerics;

namespace Sanzen.Core.Data.Graphics;

/// <summary>La luce a un'ora precisa, coi campi di <see cref="DaylightMoment"/>; i colori sono rosso, verde e blu da 0 a 1, come nel file.</summary>
public readonly record struct DaylightLook(
    float SunTurn,
    float SunHeight,
    float SunEnergy,
    Vector3 SunColor,
    float PlaceColor,
    float SunGlow,
    Vector3 Sky,
    float AmbientEnergy);
