using System.Numerics;
using Sanzen.Core.Data.Definitions;

namespace Sanzen.Core.Rules.Ai;

/// <summary>
/// Lo sguardo di un nemico (SNZ-21): che cosa gli sta davanti, entro <c>senses.sightDistance</c> e dentro <c>senses.sightDegrees</c>, senza
/// guardare i muri. Lo usa il cervello per accorgersi di qualcuno, e chi raccoglie i sensi per non cercare un muro davanti a chi non potrebbe
/// vedere comunque.
/// </summary>
public static class Sight
{
    /// <summary>Se <paramref name="target"/> sta nello sguardo di chi è in <paramref name="from"/> girato verso <paramref name="yaw"/> (0 è −Z).</summary>
    public static bool Covers(EnemySenses senses, Vector3 from, float yaw, Vector3 target)
    {
        ArgumentNullException.ThrowIfNull(senses);
        var flat = new Vector2(target.X - from.X, target.Z - from.Z);
        var distance = flat.Length();
        if (distance > senses.SightDistance)
        {
            return false;
        }

        if (distance < 1e-3)
        {
            return true;
        }

        var forward = new Vector2(-MathF.Sin(yaw), -MathF.Cos(yaw));
        var degrees = Math.Acos(Math.Clamp(Vector2.Dot(flat / distance, forward), -1f, 1f)) * 180 / Math.PI;
        return degrees <= (senses.SightDegrees / 2) + 1e-6;
    }
}
