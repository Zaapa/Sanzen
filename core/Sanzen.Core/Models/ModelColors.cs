using System.Numerics;

namespace Sanzen.Core.Models;

/// <summary>
/// I colori che si vedono di un modello (SNZ-244): per ogni colore della texture, quanta superficie delle facce lo mostra. Danno il colore ai
/// pezzi di ciò che si rompe: le schegge di un barile sono del legno e del ferro del barile, i cocci di un vaso della sua terracotta. Una
/// faccia pesa con la sua superficie, divisa in parti uguali fra i texel che prende; i texel trasparenti (alfa sotto la metà, come il
/// ritaglio dei materiali) non contano. Chi chiama dà le superfici così come le disegna il motore: triangoli, coi loro angoli e le UV.
/// </summary>
public sealed class ModelColors
{
    private const byte Opaque = 128;

    private ModelColors(IReadOnlyList<ModelColor> main, ModelColor mean) => (Main, Mean) = (main, mean);

    /// <summary>I colori più usati, dal più usato; <see cref="ModelColor.Share"/> è la parte di ognuno fra questi, e insieme fanno 1.</summary>
    public IReadOnlyList<ModelColor> Main { get; }

    /// <summary>Il colore medio di tutto ciò che si vede, pesato con la superficie: la polvere; la parte vale 1.</summary>
    public ModelColor Mean { get; }

    /// <summary>
    /// I colori di <paramref name="surfaces"/>, al più <paramref name="most"/>; <c>null</c> se niente si vede (nessuna faccia, o tutte
    /// trasparenti).
    /// </summary>
    public static ModelColors? Measure(IReadOnlyList<PaintedSurface> surfaces, int most)
    {
        ArgumentNullException.ThrowIfNull(surfaces);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(most);
        var weights = new Dictionary<int, double>();
        foreach (var surface in surfaces)
        {
            Weigh(surface, weights);
        }

        var total = weights.Values.Sum();
        if (!(total > 0))
        {
            return null;
        }

        var (red, green, blue) = (0.0, 0.0, 0.0);
        foreach (var (rgb, weight) in weights)
        {
            red += (rgb >> 16) * weight;
            green += ((rgb >> 8) & 0xff) * weight;
            blue += (rgb & 0xff) * weight;
        }

        // A parità di superficie decide il colore, così due PC li mettono nello stesso ordine.
        var kept = weights.OrderByDescending(entry => entry.Value).ThenBy(entry => entry.Key).Take(most).ToList();
        var keptTotal = kept.Sum(entry => entry.Value);
        var main = kept.Select(entry => Of(entry.Key, entry.Value / keptTotal)).ToList();
        var mean = new ModelColor(Channel(red / total), Channel(green / total), Channel(blue / total), 1);
        return new ModelColors(main, mean);
    }

    private static void Weigh(PaintedSurface surface, Dictionary<int, double> weights)
    {
        var texture = surface.Texture;
        var count = surface.Triangles.Count > 0 ? surface.Triangles.Count : surface.Corners.Count;
        for (var first = 0; first + 2 < count; first += 3)
        {
            var (a, b, c) = (Corner(surface, first), Corner(surface, first + 1), Corner(surface, first + 2));
            var area = Vector3.Cross(surface.Corners[b] - surface.Corners[a], surface.Corners[c] - surface.Corners[a]).Length() / 2f;
            if (!(area > 0))
            {
                continue;
            }

            var (uvA, uvB, uvC) = (surface.Uvs[a], surface.Uvs[b], surface.Uvs[c]);
            var low = Vector2.Min(uvA, Vector2.Min(uvB, uvC)) * new Vector2(texture.Width, texture.Height);
            var high = Vector2.Max(uvA, Vector2.Max(uvB, uvC)) * new Vector2(texture.Width, texture.Height);
            var (x0, x1) = Span(low.X, high.X, texture.Width);
            var (y0, y1) = Span(low.Y, high.Y, texture.Height);
            var share = area / ((x1 - x0) * (y1 - y0));
            for (var y = y0; y < y1; y++)
            {
                for (var x = x0; x < x1; x++)
                {
                    var texel = texture.At(x, y);
                    if (texel[3] >= Opaque)
                    {
                        var rgb = (texel[0] << 16) | (texel[1] << 8) | texel[2];
                        weights[rgb] = weights.GetValueOrDefault(rgb) + share;
                    }
                }
            }
        }
    }

    private static int Corner(PaintedSurface surface, int index) => surface.Triangles.Count > 0 ? surface.Triangles[index] : index;

    // I texel che il tratto [low, high] prende, almeno uno: i bordi esatti fra due texel non prendono il vicino.
    private static (int From, int To) Span(float low, float high, int size)
    {
        const float Edge = 1e-3f;
        var from = Math.Clamp((int)MathF.Floor(low + Edge), 0, size - 1);
        var to = Math.Clamp((int)MathF.Ceiling(high - Edge), from + 1, size);
        return (from, to);
    }

    private static ModelColor Of(int rgb, double share) => new((byte)(rgb >> 16), (byte)((rgb >> 8) & 0xff), (byte)(rgb & 0xff), share);

    private static byte Channel(double value) => (byte)Math.Clamp((int)value, 0, 255);
}

/// <summary>Un colore di un modello, in 8 bit per canale, con la parte di superficie che ha.</summary>
public readonly record struct ModelColor(byte R, byte G, byte B, double Share);

/// <summary>
/// Una superficie di un modello come la disegna il motore: la texture, gli angoli e le UV (da 0 a 1, dall'alto a sinistra) dei vertici,
/// e i triangoli, tre indici l'uno; senza indici, i vertici a tre a tre.
/// </summary>
public sealed record PaintedSurface(RgbaImage Texture, IReadOnlyList<Vector3> Corners, IReadOnlyList<Vector2> Uvs, IReadOnlyList<int> Triangles);
