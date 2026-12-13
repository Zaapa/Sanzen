using Sanzen.Core.Common;

namespace Sanzen.Core.Models;

/// <summary>
/// La tinta della specie (ARCHITETTURA §7.4): una mappa di colori esatti, <c>#rrggbb</c> → <c>#rrggbb</c>, che si
/// applica ai pixel di una texture. I colori si cambiano tutti insieme: uno scambio fra due colori riesce.
/// </summary>
public sealed class ModelTint
{
    private const int BytesPerPixel = 4;

    private readonly Dictionary<int, int> _colors;

    private ModelTint(Dictionary<int, int> colors)
    {
        _colors = colors;
        Key = string.Join(',', colors.OrderBy(color => color.Key).Select(color => $"{color.Key:x6}>{color.Value:x6}"));
    }

    /// <summary>Uguale per due tinte che cambiano gli stessi colori negli stessi: chi ne tiene di già fatte le ritrova.</summary>
    public string Key { get; }

    /// <param name="owner">La scena o il file che dà la tinta, per i messaggi.</param>
    /// <param name="colors">Il colore della texture e quello che prende il suo posto.</param>
    public static Result<ModelTint> Read(string owner, IEnumerable<KeyValuePair<string, string>> colors)
    {
        ArgumentNullException.ThrowIfNull(colors);
        var map = new Dictionary<int, int>();
        var errors = new List<ModelError>();
        foreach (var (from, to) in colors)
        {
            int? source = ModelPalette.ParseColor(from), target = ModelPalette.ParseColor(to);
            if (source is { } key && target is { } value)
            {
                map[key] = value;
            }
            else
            {
                errors.Add(new ModelError(owner, "tinta", $"«{(source is null ? from : to)}» non è un colore #rrggbb in minuscolo"));
            }
        }

        return errors.Count == 0 ? Result<ModelTint>.Success(new ModelTint(map)) : Result<ModelTint>.Failure(errors);
    }

    /// <summary>I colori da cambiare che nessuna delle texture ha; un pixel trasparente non conta.</summary>
    /// <param name="textures">I pixel di ogni texture, 4 byte RGBA ciascuno.</param>
    public IReadOnlyList<string> Missing(IEnumerable<byte[]> textures)
    {
        ArgumentNullException.ThrowIfNull(textures);
        var missing = _colors.Keys.ToHashSet();
        foreach (var pixels in textures)
        {
            for (var start = 0; start < pixels.Length; start += BytesPerPixel)
            {
                if (IsVisible(pixels, start))
                {
                    missing.Remove(ColorAt(pixels, start));
                }
            }
        }

        return [.. missing.Order().Select(color => $"#{color:x6}")];
    }

    /// <summary>Cambia i colori in <paramref name="pixels"/> (4 byte RGBA ciascuno); falso se non ce n'era nessuno.</summary>
    public bool Apply(byte[] pixels)
    {
        ArgumentNullException.ThrowIfNull(pixels);
        var changed = false;
        for (var start = 0; start < pixels.Length; start += BytesPerPixel)
        {
            if (IsVisible(pixels, start) && _colors.TryGetValue(ColorAt(pixels, start), out var color))
            {
                pixels[start] = (byte)(color >> 16);
                pixels[start + 1] = (byte)(color >> 8);
                pixels[start + 2] = (byte)color;
                changed = true;
            }
        }

        return changed;
    }

    private static bool IsVisible(byte[] pixels, int start) => pixels[start + 3] != byte.MinValue;

    private static int ColorAt(byte[] pixels, int start) => (pixels[start] << 16) | (pixels[start + 1] << 8) | pixels[start + 2];
}
