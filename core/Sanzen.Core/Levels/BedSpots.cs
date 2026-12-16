using System.Numerics;

namespace Sanzen.Core.Levels;

/// <summary>
/// Dove si rinasce (SNZ-42): accanto a ogni <c>letto</c> del luogo, compresi quelli dei suoi edifici (<see cref="LevelPlan.Markers"/>),
/// in piedi su un pavimento e dove il corpo ci sta. Il marcatore sta sul letto, che ferma chi cammina: si prova la sua cella, poi le
/// quattro accanto, poi le quattro in diagonale, e vale la prima libera. Un letto senza posto libero attorno non conta.
/// </summary>
public static class BedSpots
{
    // Le celle da provare attorno al marcatore, nell'ordine: la sua, i lati, le diagonali.
    private static readonly (int X, int Z)[] Around = [(0, 0), (0, -1), (1, 0), (0, 1), (-1, 0), (1, -1), (1, 1), (-1, 1), (-1, -1)];

    // Quanto sopra il pavimento comincia ciò che il corpo urta, e quanto può scostarsi la cima del pavimento dalla quota.
    private const float Lift = 0.05f;
    private const float FloorSlack = 0.05f;

    /// <summary>
    /// Un punto per ogni letto che ne ha uno, nell'ordine dei marcatori, in metri dall'angolo del luogo: il mezzo della cella, alla quota
    /// del pavimento. Il corpo ci sta se in un quadrato di <paramref name="clearance"/> metri attorno, alto <paramref name="height"/>,
    /// niente ferma chi cammina.
    /// </summary>
    public static IReadOnlyList<Vector3> Of(LevelPlan plan, float clearance, float height)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var spots = new List<Vector3>();
        foreach (var bed in plan.Markers.Where(marker => marker.Kind == LevelMarkerKind.Bed))
        {
            var floor = bed.Layer - 1f;
            foreach (var (dx, dz) in Around)
            {
                var spot = new Vector3(bed.X + dx + 0.5f, floor, bed.Z + dz + 0.5f);
                if (HasFloor(plan, spot) && IsFree(plan, spot, clearance, height))
                {
                    spots.Add(spot);
                    break;
                }
            }
        }

        return spots;
    }

    private static bool HasFloor(LevelPlan plan, Vector3 at) =>
        plan.Boxes.Any(box => MathF.Abs(box.Y1 - at.Y) <= FloorSlack && at.X > box.X0 && at.X < box.X1 && at.Z > box.Z0 && at.Z < box.Z1);

    private static bool IsFree(LevelPlan plan, Vector3 at, float clearance, float height) =>
        !plan.Boxes.Any(box => box.Walk
            && box.X0 < at.X + clearance && box.X1 > at.X - clearance
            && box.Z0 < at.Z + clearance && box.Z1 > at.Z - clearance
            && box.Y0 < at.Y + height && box.Y1 > at.Y + Lift);
}
