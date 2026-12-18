using System.Numerics;
using Sanzen.Core.Data.Definitions;

namespace Sanzen.Core.Rules.Ai;

/// <summary>
/// L'anello di fuoco del Salto del lampione (SNZ-40, <see cref="BossRingDef"/>): parte dal piede del lampione e si allarga sul pavimento a velocità
/// costante. Brucia chi ha i piedi a terra quando il fronte gli passa sotto; chi è in aria lo salta. Chi decide lo chiede a ogni passo per ogni
/// giocatore, e lo fa bruciare una volta sola.
/// </summary>
public static class BossRing
{
    /// <summary>Il raggio del fronte, in metri, dopo <paramref name="seconds"/> secondi: mai oltre <see cref="BossRingDef.MostMetres"/>.</summary>
    public static double Radius(BossRingDef ring, double seconds)
    {
        ArgumentNullException.ThrowIfNull(ring);
        return Math.Clamp(ring.SpeedMetres * seconds, 0, ring.MostMetres);
    }

    /// <summary>Se l'anello è ancora vivo dopo <paramref name="seconds"/> secondi: finché il fronte non ha passato il raggio più grande.</summary>
    public static bool IsAlive(BossRingDef ring, double seconds)
    {
        ArgumentNullException.ThrowIfNull(ring);
        return seconds >= 0 && (ring.SpeedMetres * seconds) - (ring.WidthMetres / 2) <= ring.MostMetres;
    }

    /// <summary>
    /// Se il fronte, fra <paramref name="before"/> e <paramref name="now"/> secondi dalla partenza, passa sotto chi sta a <paramref name="distance"/>
    /// metri in piano dal centro con i piedi a <paramref name="aboveFloor"/> metri dal pavimento: lo brucia solo se è a terra (non oltre
    /// <see cref="BossRingDef.ClearMetres"/>) e dentro il raggio più grande.
    /// </summary>
    public static bool Crosses(BossRingDef ring, double before, double now, double distance, double aboveFloor)
    {
        ArgumentNullException.ThrowIfNull(ring);
        if (aboveFloor > ring.ClearMetres || now < 0 || distance > ring.MostMetres + (ring.WidthMetres / 2))
        {
            return false;
        }

        var half = ring.WidthMetres / 2;
        var from = (ring.SpeedMetres * Math.Max(0, before)) - half;
        var to = (ring.SpeedMetres * now) + half;
        return distance >= from && distance <= to;
    }

    /// <summary>Il centro dell'anello: il piede del lampione, a destra e davanti ai piedi di chi guarda verso <paramref name="yaw"/> (0 è −Z).</summary>
    public static Vector3 Centre(BossRingDef ring, Vector3 feet, float yaw)
    {
        ArgumentNullException.ThrowIfNull(ring);
        var ahead = new Vector3(-MathF.Sin(yaw), 0f, -MathF.Cos(yaw));
        var right = new Vector3(MathF.Cos(yaw), 0f, -MathF.Sin(yaw));
        return feet + (ahead * (float)ring.Ahead) + (right * (float)ring.Right);
    }
}
