using System.Numerics;
using System.Text;
using System.Text.Json;
using Sanzen.Core.Common;

namespace Sanzen.Core.Models;

/// <summary>
/// Le icone degli oggetti (SNZ-199, ARCHITETTURA §7.4, «Le icone degli oggetti»): per ogni voce di
/// <c>oggetti.json</c> l'immagine del suo modello (<c>model</c>), della misura delle sue celle, in
/// <c>gioco/asset/icone/&lt;id&gt;.png</c>. Un oggetto senza modello ha l'icona di ripiego, una cassa grigia.
/// Le scrive <c>strumenti/icone</c>; le controlla la prova di livello 1.
/// </summary>
public static class ItemIcons
{
    /// <summary>La cartella delle icone, da <c>gioco/</c> (in Godot <c>res://asset/icone/</c>).</summary>
    public const string Folder = "asset/icone";

    /// <summary>
    /// Il campo di una voce di <c>oggetti.json</c> con la misura in celle, <c>[larghezza, altezza]</c>; senza, 1 × 1.
    /// Lo porta la misura degli oggetti nell'inventario (SNZ-198).
    /// </summary>
    public const string SizeField = "size";

    private const string ModelExtension = ".bbmodel";

    /// <summary>Il nome del file dell'icona di un oggetto.</summary>
    public static string FileName(string itemId) => itemId + ".png";

    /// <summary>Gli oggetti di <c>oggetti.json</c>, con modello e misura, nell'ordine del file.</summary>
    public static IReadOnlyList<ItemIconSource> ReadItems(string itemsJson)
    {
        ArgumentNullException.ThrowIfNull(itemsJson);
        using var document = JsonDocument.Parse(itemsJson);
        var items = new List<ItemIconSource>();
        foreach (var entry in document.RootElement.GetProperty("entries").EnumerateArray())
        {
            var id = entry.GetProperty("id").GetString() ?? throw new FormatException("oggetti.json: una voce senza id");
            var model = entry.TryGetProperty("model", out var named) ? named.GetString() : null;
            var (wide, high) = (1, 1);
            if (entry.TryGetProperty(SizeField, out var size))
            {
                if (size.ValueKind != JsonValueKind.Array || size.GetArrayLength() != 2
                    || !size[0].TryGetInt32(out wide) || !size[1].TryGetInt32(out high) || wide < 1 || high < 1)
                {
                    throw new FormatException($"oggetti.json · {id} · {SizeField}: serve [larghezza, altezza], interi ≥ 1");
                }
            }

            items.Add(new ItemIconSource(id, model, wide, high));
        }

        return items;
    }

    /// <summary>
    /// L'icona di un oggetto. <paramref name="modelFile"/> dà i byte di un file della cartella dei modelli dal suo nome
    /// (il <c>.bbmodel</c> e i suoi PNG), <c>null</c> se non c'è. Fallisce se il modello o una texture mancano o non si leggono.
    /// </summary>
    public static Result<RgbaImage> Render(ItemIconSource item, Func<string, byte[]?> modelFile)
    {
        ArgumentNullException.ThrowIfNull(item);
        ArgumentNullException.ThrowIfNull(modelFile);
        if (item.Model is null)
        {
            return Result<RgbaImage>.Success(IconRenderer.Render(Fallback.Model, [Fallback.Texture], item.CellsWide, item.CellsHigh));
        }

        var fileName = item.Model + ModelExtension;
        if (modelFile(fileName) is not { } bytes)
        {
            return Failure(fileName, "file", "non c'è");
        }

        var read = BlockModelReader.Read(fileName, Encoding.UTF8.GetString(bytes), name => modelFile(name) is not null);
        if (!read.IsSuccess)
        {
            return Result<RgbaImage>.Failure(read.Errors);
        }

        var textures = new List<RgbaImage>();
        foreach (var texture in read.Value.Textures)
        {
            if (modelFile(texture.FileName) is not { } png || RgbaImage.FromPng(png) is not { } image)
            {
                return Failure(fileName, texture.FileName, "la texture non c'è o non si legge");
            }

            textures.Add(image);
        }

        return Result<RgbaImage>.Success(IconRenderer.Render(read.Value, textures, item.CellsWide, item.CellsHigh));
    }

    private static Result<RgbaImage> Failure(string file, string element, string reason) =>
        Result<RgbaImage>.Failure([new ModelError(file, element, reason)]);

    // L'icona di chi non ha un modello: una cassa grigia col bordo più scuro, che si riconosce come «manca».
    private static class Fallback
    {
        private const int Side = 8;
        private static readonly byte[] Wood = [0x8a, 0x80, 0x74, 0xff];
        private static readonly byte[] Edge = [0x5a, 0x52, 0x4a, 0xff];

        public static RgbaImage Texture { get; } = Paint();

        public static BlockModel Model { get; } = new(
            "ripiego",
            [new ModelBone("ripiego", -1, Vector3.Zero, Vector3.Zero)],
            [new ModelCube("cassa", 0, new Vector3(-5, 0, -5), new Vector3(5, 10, 5), Vector3.Zero, Vector3.Zero, [.. Enum.GetValues<CubeSide>().Select(side => new ModelFace(side, Vector2.Zero, new Vector2(Side), 0))])],
            [],
            [new ModelTexture("ripiego.png", new Vector2(Side))],
            []);

        private static RgbaImage Paint()
        {
            var image = new RgbaImage(Side, Side);
            for (var y = 0; y < Side; y++)
            {
                for (var x = 0; x < Side; x++)
                {
                    var border = x is 0 or Side - 1 || y is 0 or Side - 1;
                    (border ? Edge : Wood).CopyTo(image.Pixels, ((y * Side) + x) * 4);
                }
            }

            return image;
        }
    }
}

/// <summary>Un oggetto visto dalle icone: l'ID, il modello (senza <c>.bbmodel</c>, <c>null</c> se non ne ha) e la misura in celle.</summary>
public sealed record ItemIconSource(string Id, string? Model, int CellsWide, int CellsHigh);
