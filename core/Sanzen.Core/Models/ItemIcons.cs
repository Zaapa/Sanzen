using System.Numerics;
using System.Text;
using Sanzen.Core.Common;

namespace Sanzen.Core.Models;

/// <summary>
/// Le icone degli oggetti (SNZ-199, ARCHITETTURA §7.4, «Le icone degli oggetti»): per ogni voce di
/// <c>oggetti.json</c> l'immagine del suo modello (<c>model</c>), della misura delle sue celle, in
/// <c>gioco/asset/icone/&lt;id&gt;.png</c>. Un oggetto senza modello ha l'icona di ripiego, una cassa grigia. Il modello e la
/// misura (<c>width</c> × <c>height</c>, SNZ-198) li dà chi chiama, da <c>ItemDef</c>: qui (<c>Models</c>) i dati non si usano.
/// Le scrive <c>strumenti/icone</c>; le controlla la prova di livello 1.
/// </summary>
public static class ItemIcons
{
    /// <summary>La cartella delle icone, da <c>gioco/</c> (in Godot <c>res://asset/icone/</c>).</summary>
    public const string Folder = "asset/icone";

    /// <summary>
    /// La cartella delle icone delle abilità e degli stati, da <c>gioco/</c> (SNZ-303): ogni <c>icona_&lt;nome&gt;.bbmodel</c> dei
    /// modelli è <c>asset/icone/abilita/&lt;nome&gt;.png</c>, di una cella.
    /// </summary>
    public const string AbilityFolder = "asset/icone/abilita";

    /// <summary>Come comincia il nome di un modello che è l'icona di un'abilità o di uno stato.</summary>
    public const string AbilityPrefix = "icona_";

    /// <summary>L'estensione dei modelli.</summary>
    public const string ModelExtension = ".bbmodel";

    /// <summary>Il nome del file dell'icona di un oggetto.</summary>
    public static string FileName(string itemId) => itemId + ".png";

    /// <summary>Il nome del file dell'icona di un'abilità o di uno stato dal suo modello: <c>icona_whirlwind</c> è <c>whirlwind.png</c>.</summary>
    public static string AbilityFileName(string model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return (model.StartsWith(AbilityPrefix, StringComparison.Ordinal) ? model[AbilityPrefix.Length..] : model) + ".png";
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

        return RenderModel(item.Model, item.CellsWide, item.CellsHigh, modelFile);
    }

    /// <summary>
    /// L'icona di un modello, di <paramref name="cellsWide"/> × <paramref name="cellsHigh"/> celle: per un oggetto e per
    /// un'abilità o uno stato (<c>icona_*</c>, di una cella). Fallisce come <see cref="Render"/>.
    /// </summary>
    public static Result<RgbaImage> RenderModel(string model, int cellsWide, int cellsHigh, Func<string, byte[]?> modelFile)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(modelFile);
        var fileName = model + ModelExtension;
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

        return Result<RgbaImage>.Success(IconRenderer.Render(read.Value, textures, cellsWide, cellsHigh));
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
