using System.Numerics;
using Sanzen.Core.Data.Parameters;

namespace Sanzen.Core.Rules.Combat;

/// <summary>
/// Chi colpisce da vicino si volta verso il nemico (SNZ-356, al posto dell'aggancio della camera di SNZ-267): a ogni colpo si cerca il nemico vivo più
/// vicino davanti, nell'arco di <see cref="CombatParameters.StrikeTurnArcDegrees"/> attorno allo sguardo (con la convenzione di
/// <see cref="MeleeArc.Forward"/>) ed entro <see cref="CombatParameters.StrikeTurnRange"/>, e il colpo va verso di lui; senza nemici va dove si guarda.
/// Chi sta quasi sopra a chi colpisce non dà una direzione: lo prende già qualunque colpo (<see cref="MeleeArc"/>).
/// <para>Solo la direzione: il corpo che si volta lo mostra il gioco. Niente si crea a ogni colpo.</para>
/// </summary>
public static class StrikeTurn
{
    // Più vicino di così, sul terreno, il nemico è sopra o sotto chi colpisce: la direzione non si sa.
    private const float OnTop = 0.05f;

    /// <summary>
    /// La direzione del colpo (radianti, come <see cref="MeleeArc.Forward"/>) da <paramref name="from"/>, guardando con l'angolo <paramref name="yaw"/>, fra i nemici
    /// <paramref name="candidates"/>: verso il più vicino davanti, o <c>null</c> se non ce n'è nessuno e si colpisce dove si guarda.
    /// </summary>
    public static float? Toward(CombatParameters parameters, Vector3 from, float yaw, IReadOnlyList<StrikeCandidate> candidates)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(candidates);
        float? toward = null;
        var best = double.MaxValue;
        var origin = new Vector2(from.X, from.Z);
        for (var index = 0; index < candidates.Count; index++)
        {
            var candidate = candidates[index];
            var flat = new Vector2(candidate.Position.X, candidate.Position.Z) - origin;
            var distance = Vector3.Distance(from, candidate.Position);
            if (candidate.IsAlive && flat.Length() >= OnTop && distance <= parameters.StrikeTurnRange && distance < best
                && MeleeArc.IsWithinArc(origin, yaw, origin + flat, parameters.StrikeTurnArcDegrees))
            {
                (toward, best) = (MathF.Atan2(-flat.X, -flat.Y), distance);
            }
        }

        return toward;
    }
}
