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
    public static int? Pick(Vector3 body, Vector3 eye, Vector3 look, IReadOnlyList<Vector3> spots, float reach) =>
        Pick(body, eye, look, spots, reach, null);

    /// <summary>
    /// Come l'altra, ma ogni posto ha la sua portata (SNZ-43 con SNZ-203): gli inviti che scelgono insieme hanno portate diverse, e un posto
    /// conta solo se è alla sua.
    /// </summary>
    /// <param name="body">Il centro del corpo del personaggio.</param>
    /// <param name="eye">Dove sta la camera.</param>
    /// <param name="look">Dove guarda la camera: una direzione, non nulla.</param>
    /// <param name="spots">I punti delle interazioni.</param>
    /// <param name="reaches">La portata di ogni punto, in metri, nello stesso ordine.</param>
    /// <returns>L'indice in <paramref name="spots"/> dell'interazione che invita, o <c>null</c> se nessuna è a portata.</returns>
    public static int? Pick(Vector3 body, Vector3 eye, Vector3 look, IReadOnlyList<Vector3> spots, IReadOnlyList<float> reaches)
    {
        ArgumentNullException.ThrowIfNull(spots);
        ArgumentNullException.ThrowIfNull(reaches);
        return reaches.Count == spots.Count
            ? Pick(body, eye, look, spots, 0f, reaches)
            : throw new ArgumentException("Una portata per ogni posto.", nameof(reaches));
    }

    // Una portata per tutti, o una per posto; senza delegati, perché l'invito sceglie a ogni fotogramma.
    private static int? Pick(Vector3 body, Vector3 eye, Vector3 look, IReadOnlyList<Vector3> spots, float reach, IReadOnlyList<float>? reaches)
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
            if (!(distance <= (reaches is null ? reach : reaches[index])))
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
