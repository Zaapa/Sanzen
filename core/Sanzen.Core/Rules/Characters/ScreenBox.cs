using System.Numerics;

namespace Sanzen.Core.Rules.Characters;

/// <summary>Un riquadro sullo schermo, in pixel, con l'origine in alto a sinistra e la y verso il basso (SNZ-94).</summary>
/// <param name="Left">Il bordo sinistro.</param>
/// <param name="Top">Il bordo in alto.</param>
/// <param name="Width">La larghezza.</param>
/// <param name="Height">L'altezza.</param>
public readonly record struct ScreenBox(float Left, float Top, float Width, float Height)
{
    // Meno di così, in pixel, è l'arrotondamento dei conti: un riquadro appoggiato a un bordo non lo passa.
    private const float Rounding = 0.01f;

    public float Right => Left + Width;

    public float Bottom => Top + Height;

    public Vector2 Center => new(Left + (Width / 2f), Top + (Height / 2f));

    /// <summary>Il riquadro largo <paramref name="size"/> attorno a <paramref name="center"/>.</summary>
    public static ScreenBox Around(Vector2 center, Vector2 size) => new(center.X - (size.X / 2f), center.Y - (size.Y / 2f), size.X, size.Y);

    /// <summary>Se i due si coprono; toccarsi non è coprirsi.</summary>
    public bool Overlaps(ScreenBox other) =>
        Left < other.Right - Rounding && other.Left < Right - Rounding && Top < other.Bottom - Rounding && other.Top < Bottom - Rounding;

    /// <summary>Se sta tutto dentro <paramref name="area"/>.</summary>
    public bool IsInside(ScreenBox area) =>
        Left >= area.Left - Rounding && Top >= area.Top - Rounding && Right <= area.Right + Rounding && Bottom <= area.Bottom + Rounding;

    /// <summary>Lo stesso riquadro portato dentro <paramref name="area"/>, spostandolo il meno possibile.</summary>
    public ScreenBox Within(ScreenBox area) => this with
    {
        Left = Math.Max(area.Left, Math.Min(Left, area.Right - Width)),
        Top = Math.Max(area.Top, Math.Min(Top, area.Bottom - Height)),
    };

    /// <summary>
    /// Il posto libero più vicino: dentro <paramref name="area"/> e sopra nessuno degli <paramref name="obstacles"/>. Se non
    /// ce n'è nessuno resta dov'è.
    /// </summary>
    public ScreenBox ClearOf(ReadOnlySpan<ScreenBox> obstacles, ScreenBox area)
    {
        if (IsFree(Left, Top, obstacles, area))
        {
            return this;
        }

        // Il posto più vicino tocca sempre qualcosa: il bordo di un ostacolo, o resta com'era da una delle due parti.
        var (best, nearest) = (this, float.PositiveInfinity);
        for (var column = 0; column <= obstacles.Length * 2; column++)
        {
            var left = column == 0 ? Left : (column & 1) == 1 ? obstacles[(column - 1) / 2].Left - Width : obstacles[(column - 1) / 2].Right;
            for (var row = 0; row <= obstacles.Length * 2; row++)
            {
                var top = row == 0 ? Top : (row & 1) == 1 ? obstacles[(row - 1) / 2].Top - Height : obstacles[(row - 1) / 2].Bottom;
                var distance = Vector2.DistanceSquared(new Vector2(left, top), new Vector2(Left, Top));
                if (distance < nearest && IsFree(left, top, obstacles, area))
                {
                    (best, nearest) = (this with { Left = left, Top = top }, distance);
                }
            }
        }

        return best;
    }

    private bool IsFree(float left, float top, ReadOnlySpan<ScreenBox> obstacles, ScreenBox area)
    {
        var moved = this with { Left = left, Top = top };
        if (!moved.IsInside(area))
        {
            return false;
        }

        foreach (var obstacle in obstacles)
        {
            if (moved.Overlaps(obstacle))
            {
                return false;
            }
        }

        return true;
    }
}
