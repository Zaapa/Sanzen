using System.Numerics;

namespace Sanzen.Core.Net.Protocol;

/// <summary>
/// Dove mette l'ospite chi porta con sé in un luogo (SNZ-130): ognuno al suo posto libero, vicino all'inizio. I posti si provano in
/// cerchi sempre più larghi attorno all'inizio, a passi di <see cref="Spacing"/> metri, dal più vicino; un posto è buono se lì c'è
/// spazio per il corpo (lo dice chi chiama, che guarda il luogo) e se è ad almeno <see cref="Spacing"/> metri, in pianta, da ogni
/// posto già preso. Se nessuno va bene, resta l'inizio.
/// </summary>
public static class GroupSeats
{
    /// <summary>La distanza fra due posti, in metri: due corpi, larghi 0,8 m, con un poco d'aria fra loro.</summary>
    public const float Spacing = 1.2f;

    /// <summary>Fin quanti passi dall'inizio si cerca: un quadrato di 7 × 7 posti.</summary>
    public const int Rings = 3;

    /// <summary>
    /// Il primo posto libero attorno a <paramref name="start"/>: dove <paramref name="hasRoom"/> dice che c'è spazio e lontano da
    /// <paramref name="taken"/>; l'inizio stesso, se nessun altro va bene.
    /// </summary>
    public static Vector3 Pick(Vector3 start, IReadOnlyList<Vector3> taken, Func<Vector3, bool> hasRoom)
    {
        ArgumentNullException.ThrowIfNull(taken);
        ArgumentNullException.ThrowIfNull(hasRoom);
        foreach (var seat in Around(start))
        {
            if (IsAway(seat, taken) && hasRoom(seat))
            {
                return seat;
            }
        }

        return start;
    }

    /// <summary>I posti da provare, dal più vicino all'inizio: prima l'inizio, poi i quattro accanto, poi gli altri, a pari distanza in un ordine fisso.</summary>
    public static IEnumerable<Vector3> Around(Vector3 start)
    {
        var steps = new List<(int X, int Z)>();
        for (var x = -Rings; x <= Rings; x++)
        {
            for (var z = -Rings; z <= Rings; z++)
            {
                steps.Add((x, z));
            }
        }

        return steps.OrderBy(step => (step.X * step.X) + (step.Z * step.Z)).ThenBy(step => step.Z).ThenBy(step => step.X)
            .Select(step => start + new Vector3(step.X * Spacing, 0f, step.Z * Spacing));
    }

    private static bool IsAway(Vector3 seat, IReadOnlyList<Vector3> taken)
    {
        for (var index = 0; index < taken.Count; index++)
        {
            var (dx, dz) = (seat.X - taken[index].X, seat.Z - taken[index].Z);
            if ((dx * dx) + (dz * dz) < (Spacing * Spacing) - 0.0001f)
            {
                return false;
            }
        }

        return true;
    }
}
