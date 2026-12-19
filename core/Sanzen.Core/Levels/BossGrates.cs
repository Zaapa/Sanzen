namespace Sanzen.Core.Levels;

/// <summary>
/// La grata della sala del boss (SNZ-399): la copia, posata dal livello nel vano della chiusura (<see cref="BossPoints.Closure"/>, o della soglia), di
/// un pezzo che ha la sua chiusa (<see cref="Data.Definitions.PieceDef.Closed"/>). La sceglie il dato del pezzo, non il suo nome.
/// </summary>
public static class BossGrates
{
    // Quanto la copia può stare fuori dalle celle del vano, in metri: l'arco e la grata si posano sul bordo, al mezzo del vano.
    private const float Margin = 0.5f;

    /// <summary>La copia della grata nel vano <paramref name="door"/> del luogo <paramref name="plan"/>, o <c>null</c> se il vano non ne ha una.</summary>
    public static PlacedPiece? Find(LevelPlan plan, LevelMarker door)
    {
        ArgumentNullException.ThrowIfNull(plan);
        ArgumentNullException.ThrowIfNull(door);
        var cells = door.Cells.ToList();
        var (x0, x1) = (cells.Min(cell => cell.X) - Margin, cells.Max(cell => cell.X) + 1 + Margin);
        var (z0, z1) = (cells.Min(cell => cell.Z) - Margin, cells.Max(cell => cell.Z) + 1 + Margin);
        var floor = door.Layer - 1;
        foreach (var placed in plan.Pieces)
        {
            if (placed.Piece.Closed is not null && placed.X >= x0 && placed.X <= x1 && placed.Z >= z0 && placed.Z <= z1 && Math.Abs(placed.Y - floor) <= Margin)
            {
                return placed;
            }
        }

        return null;
    }
}
