using System.Globalization;

namespace Sanzen.Core.Levels;

/// <summary>
/// I lotti di un luogo (SNZ-24, RF-50): il marcatore <c>lotto</c> è l'incrocio di celle nel mezzo, e attorno c'è il posto per un
/// edificio, <see cref="Width"/> × <see cref="Depth"/> celle. Ci si costruisce una struttura (SNZ-26): il suo edificio va girato come
/// dice il lotto (<see cref="LevelMarker.Quarter"/>), con la porta, che nel suo file sta a nord, sul lato del lotto verso cui guarda, e
/// in mezzo lungo l'altro lato.
/// </summary>
public static class Plots
{
    /// <summary>Quanto è largo un lotto lungo X, in metri.</summary>
    public const float Width = 18f;

    /// <summary>Quanto è profondo un lotto lungo Z, in metri.</summary>
    public const float Depth = 16f;

    private const int Cells = (int)Width;
    private const int Rows = (int)Depth;

    /// <summary>Il lotto su cui si è, o a cui si è a <paramref name="reach"/> metri dal bordo; <c>null</c> se nessuno. Il punto è in metri dall'angolo del luogo.</summary>
    public static LevelMarker? Near(IReadOnlyList<LevelMarker> markers, float x, float z, float reach)
    {
        ArgumentNullException.ThrowIfNull(markers);
        LevelMarker? nearest = null;
        var least = reach;
        for (var index = 0; index < markers.Count; index++)
        {
            if (markers[index] is not { Kind: LevelMarkerKind.Plot } plot)
            {
                continue;
            }

            var (aside, ahead) = (MathF.Max(0f, MathF.Abs(x - plot.X) - (Width / 2f)), MathF.Max(0f, MathF.Abs(z - plot.Z) - (Depth / 2f)));
            var far = MathF.Sqrt((aside * aside) + (ahead * ahead));
            if (far <= least)
            {
                (nearest, least) = (plot, far);
            }
        }

        return nearest;
    }

    /// <summary>Se si è su uno dei lotti coi nomi <paramref name="plotIds"/> (<see cref="IdOf"/>), o a <paramref name="reach"/> metri dal suo bordo (SNZ-230).</summary>
    public static bool IsNearAny(IReadOnlyList<LevelMarker> markers, IReadOnlyCollection<string> plotIds, float x, float z, float reach)
    {
        ArgumentNullException.ThrowIfNull(plotIds);
        return Near([.. Of(markers).Where(plot => plotIds.Contains(IdOf(plot)))], x, z, reach) is not null;
    }

    /// <summary>
    /// Il nome di un lotto, uguale su ogni PC e nel salvataggio: il suo posto nel luogo, <c>&lt;x&gt;_&lt;z&gt;</c>. Spostare un lotto nel
    /// <c>.livello</c> lo fa diventare un altro.
    /// </summary>
    public static string IdOf(LevelMarker plot)
    {
        ArgumentNullException.ThrowIfNull(plot);
        return string.Create(CultureInfo.InvariantCulture, $"{plot.X}_{plot.Z}");
    }

    /// <summary>I lotti fra i marcatori, nel loro ordine.</summary>
    public static IReadOnlyList<LevelMarker> Of(IEnumerable<LevelMarker> markers) => [.. markers.Where(marker => marker.Kind == LevelMarkerKind.Plot)];

    /// <summary>Il punto del lotto più vicino a (<paramref name="x"/>, <paramref name="z"/>): lui stesso, se è sul lotto. In metri dall'angolo del luogo.</summary>
    public static (float X, float Z) NearestPoint(LevelMarker plot, float x, float z)
    {
        ArgumentNullException.ThrowIfNull(plot);
        return (Math.Clamp(x, plot.X - (Width / 2f), plot.X + (Width / 2f)), Math.Clamp(z, plot.Z - (Depth / 2f), plot.Z + (Depth / 2f)));
    }

    /// <summary>Se il punto (<paramref name="x"/>, <paramref name="z"/>), in metri dall'angolo del luogo, è sul lotto, bordo a nord e a ovest compreso.</summary>
    public static bool Covers(LevelMarker plot, float x, float z)
    {
        ArgumentNullException.ThrowIfNull(plot);
        return x >= plot.X - (Width / 2f) && x < plot.X + (Width / 2f) && z >= plot.Z - (Depth / 2f) && z < plot.Z + (Depth / 2f);
    }

    /// <summary>
    /// Il punto fuori dal lotto più vicino a (<paramref name="x"/>, <paramref name="z"/>), a <paramref name="margin"/> metri dal bordo: dove va
    /// chi stava sul lotto quando ci è nato un edificio. Un punto già fuori resta com'è.
    /// </summary>
    public static (float X, float Z) Outside(LevelMarker plot, float x, float z, float margin)
    {
        ArgumentNullException.ThrowIfNull(plot);
        if (!Covers(plot, x, z))
        {
            return (x, z);
        }

        var (west, east) = (plot.X - (Width / 2f) - margin, plot.X + (Width / 2f) + margin);
        var (north, south) = (plot.Z - (Depth / 2f) - margin, plot.Z + (Depth / 2f) + margin);
        var (toWest, toEast, toNorth, toSouth) = (x - west, east - x, z - north, south - z);
        var least = MathF.Min(MathF.Min(toWest, toEast), MathF.Min(toNorth, toSouth));
        return least == toWest ? (west, z) : least == toEast ? (east, z) : least == toNorth ? (x, north) : (x, south);
    }

    /// <summary>
    /// Dove va l'edificio <paramref name="building"/> sul lotto: girato come dice il lotto, con la porta sul lato verso cui guarda e in
    /// mezzo lungo l'altro (verso nord o ovest, se avanza una cella). <c>null</c> se, girato, non ci sta.
    /// </summary>
    /// <param name="line">La riga da scrivere negli errori dell'edificio: quella del lotto.</param>
    public static LevelBuilding? Placement(LevelMarker plot, Level building, int line = 0)
    {
        ArgumentNullException.ThrowIfNull(plot);
        ArgumentNullException.ThrowIfNull(building);
        var quarter = plot.Quarter;
        var (width, depth) = quarter % 2 == 0 ? (building.Width, building.Depth) : (building.Depth, building.Width);
        if (width > Cells || depth > Rows)
        {
            return null;
        }

        var (west, north) = (plot.X - (Cells / 2), plot.Z - (Rows / 2));
        var (x, z) = QuarterTurn.Side(LevelSide.North, quarter) switch
        {
            LevelSide.North => (west + ((Cells - width) / 2), north),
            LevelSide.South => (west + ((Cells - width) / 2), north + Rows - depth),
            LevelSide.West => (west, north + ((Rows - depth) / 2)),
            _ => (west + Cells - width, north + ((Rows - depth) / 2)),
        };
        return new LevelBuilding(building.Name, x, z, quarter, line);
    }
}
