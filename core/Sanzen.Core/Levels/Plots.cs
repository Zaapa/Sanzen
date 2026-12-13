namespace Sanzen.Core.Levels;

/// <summary>
/// I lotti di un luogo (SNZ-24, RF-50): il marcatore <c>lotto</c> è l'incrocio di celle nel mezzo, e attorno c'è il posto per un
/// edificio. Oggi sono tutti liberi: chi ci costruisce è un'altra card.
/// </summary>
public static class Plots
{
    /// <summary>Quanto è largo un lotto lungo X, in metri.</summary>
    public const float Width = 18f;

    /// <summary>Quanto è profondo un lotto lungo Z, in metri.</summary>
    public const float Depth = 16f;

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
}
