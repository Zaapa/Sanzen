namespace Sanzen.Core.Levels;

/// <summary>
/// Dove arriva chi apre un luogo per provarlo (SNZ-131, ARCHITETTURA §7.5): il marcatore <c>inizio</c> o, se il luogo
/// non l'ha (un edificio), un punto calpestabile: alla quota più bassa in cui ce n'è uno e, a quella quota, il più vicino al
/// mezzo del luogo. Così non si arriva sul tetto di una stanza.
/// </summary>
public static class LevelEntry
{
    private const float Tolerance = 0.01f;

    /// <summary>Il punto, in metri dall'angolo del luogo e alla quota dei piedi, o <c>null</c> se non ci si sta in piedi da nessuna parte.</summary>
    /// <param name="plan">Il luogo pronto da costruire.</param>
    /// <param name="measures">Le misure dei luoghi: sopra il punto resta libera l'altezza di una porta.</param>
    public static (float X, float Y, float Z)? Of(LevelPlan plan, LevelMeasures? measures = null)
    {
        ArgumentNullException.ThrowIfNull(plan);
        if (plan.Start is { } start)
        {
            return start;
        }

        var headroom = (measures ?? new LevelMeasures()).DoorHeight;
        var (width, depth) = (plan.Level.Width, plan.Level.Depth);
        var boxes = BoxesByCell(plan, width, depth);
        var (middleX, middleZ) = (width / 2f, depth / 2f);
        (float X, float Y, float Z)? best = null;
        var bestFar = float.MaxValue;
        for (var z = 0; z < depth; z++)
        {
            for (var x = 0; x < width; x++)
            {
                if (boxes[x, z] is not { } touching || FloorOf(plan, x, z, touching, headroom) is not { } y)
                {
                    continue;
                }

                var far = ((x + 0.5f - middleX) * (x + 0.5f - middleX)) + ((z + 0.5f - middleZ) * (z + 0.5f - middleZ));
                if (best is not { } found || y < found.Y - Tolerance || (y < found.Y + Tolerance && far < bestFar))
                {
                    (best, bestFar) = ((x + 0.5f, y, z + 0.5f), far);
                }
            }
        }

        return best;
    }

    // Le scatole che toccano ogni cella, e che fermano qualcosa.
    private static List<LevelBox>?[,] BoxesByCell(LevelPlan plan, int width, int depth)
    {
        var cells = new List<LevelBox>?[width, depth];
        foreach (var box in plan.Boxes.Where(box => box.Walk || box.Camera))
        {
            for (var x = Math.Max(0, (int)MathF.Floor(box.X0)); x < Math.Min(width, (int)MathF.Ceiling(box.X1)); x++)
            {
                for (var z = Math.Max(0, (int)MathF.Floor(box.Z0)); z < Math.Min(depth, (int)MathF.Ceiling(box.Z1)); z++)
                {
                    (cells[x, z] ??= []).Add(box);
                }
            }
        }

        return cells;
    }

    // La quota più bassa su cui, nel mezzo della cella, c'è un pavimento e sopra, in tutta la cella, niente che fermi per l'altezza
    // di una porta; fuori dalle scale.
    private static float? FloorOf(LevelPlan plan, int x, int z, List<LevelBox> touching, float headroom)
    {
        var (middleX, middleZ) = (x + 0.5f, z + 0.5f);
        if (plan.Ramps.Any(ramp => ramp.Covers(middleX, middleZ)))
        {
            return null;
        }

        var tops = touching.Where(box => box.X0 < middleX && box.X1 > middleX && box.Z0 < middleZ && box.Z1 > middleZ).Select(box => box.Y1).Distinct().Order();
        foreach (var top in tops)
        {
            if (!touching.Any(box => box.Y0 < top + headroom && box.Y1 > top + Tolerance))
            {
                return top;
            }
        }

        return null;
    }
}
