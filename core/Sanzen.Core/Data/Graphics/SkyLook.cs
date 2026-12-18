using System.Numerics;

namespace Sanzen.Core.Data.Graphics;

/// <summary>Il cielo a un'ora precisa (SNZ-271), coi campi di <see cref="DaylightMoment"/>; i colori sono rosso, verde e blu da 0 a 1, come nel file.</summary>
public readonly record struct SkyLook(
    Vector3 Top,
    Vector3 Horizon,
    Vector3 Ground,
    Vector3 CloudLight,
    Vector3 CloudShade,
    float Stars);
