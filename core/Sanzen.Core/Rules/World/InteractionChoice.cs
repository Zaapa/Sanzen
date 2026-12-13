using System.Numerics;

namespace Sanzen.Core.Rules.World;

/// <summary>
/// Quale interazione invita il personaggio (ARCHITETTURA §7.3, SNZ-30): solo quelle a portata del corpo, contata nello spazio,
/// così un soppalco sopra la testa non lo è; se ce n'è più d'una, la più vicina al centro dello schermo, cioè quella con l'angolo
/// più piccolo da dove guarda la camera; a pari angolo la più vicina al corpo, poi la prima. È la stessa che l'invito nomina.
/// </summary>
public static class InteractionChoice
{
    /// <param name="body">Il centro del corpo del personaggio.</param>
    /// <param name="eye">Dove sta la camera.</param>
    /// <param name="look">Dove guarda la camera: una direzione, non nulla.</param>
    /// <param name="spots">I punti delle interazioni del luogo, alla stessa altezza dal piede di <paramref name="body"/>.</param>
    /// <param name="reach">La portata, in metri.</param>
    /// <returns>L'indice in <paramref name="spots"/> dell'interazione che invita, o <c>null</c> se nessuna è a portata.</returns>
    public static int? Pick(Vector3 body, Vector3 eye, Vector3 look, IReadOnlyList<Vector3> spots, float reach)
    {
        ArgumentNullException.ThrowIfNull(spots);
        if (!(look.LengthSquared() > 0f) || !float.IsFinite(look.LengthSquared()))
        {
            throw new ArgumentException("La camera guarda in una direzione.", nameof(look));
        }

        var forward = Vector3.Normalize(look);
        int? best = null;
        var (bestCosine, bestDistance) = (float.NegativeInfinity, float.PositiveInfinity);
        for (var index = 0; index < spots.Count; index++)
        {
            var distance = Vector3.Distance(body, spots[index]);
            if (!(distance <= reach))
            {
                continue;
            }

            var towards = spots[index] - eye;
            var cosine = towards.LengthSquared() > 0f ? Vector3.Dot(forward, Vector3.Normalize(towards)) : 1f;
            if (cosine > bestCosine || (cosine == bestCosine && distance < bestDistance))
            {
                (best, bestCosine, bestDistance) = (index, cosine, distance);
            }
        }

        return best;
    }
}
