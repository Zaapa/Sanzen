using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Sanzen.Core.Models;

/// <summary>
/// Il controllo della cartella dei modelli prima del commit (ARCHITETTURA §7.4, A-31): ferma ciò che
/// l'importatore lascia passare ma nel repository non deve entrare. Lo usano <c>strumenti/verifica_modelli</c> e i
/// test di livello 1. Non legge file: il contenuto lo dà chi chiama.
/// </summary>
public static partial class ModelFolderVerifier
{
    public const string ModelExtension = ".bbmodel";
    public const string TextureExtension = ".png";
    public const string BaseModel = "base.bbmodel";
    public const string Palette = "tavolozza.json";

    private const int MaxTextureSide = 256;
    private const int MaxTextureBytes = 32 * 1024;
    private const int ColorsShown = 5;
    private const string NotUtf8 = "non è testo UTF-8: si salva in quella codifica";

    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    /// <summary>Tutti i problemi, file per file in ordine di nome; nessuno se la cartella è a posto.</summary>
    /// <param name="files">I file della cartella: nome (con <c>/</c> se sta in una sottocartella) e contenuto.</param>
    /// <param name="reference">Dove stanno il modello base e la tavolozza; di norma la cartella stessa.</param>
    /// <param name="only">I file da controllare; senza, tutti. Gli altri servono a sapere chi cita che cosa.</param>
    public static IReadOnlyList<ModelError> Verify(
        IReadOnlyDictionary<string, byte[]> files,
        IReadOnlyDictionary<string, byte[]>? reference = null,
        IReadOnlyCollection<string>? only = null)
    {
        ArgumentNullException.ThrowIfNull(files);
        reference ??= files;
        var names = (only ?? [.. files.Keys]).Order(StringComparer.Ordinal).ToList();
        var errors = new List<ModelError>();

        // Anche senza un modello o un PNG da controllare, tutta la cartella vuole il modello base e la tavolozza.
        var skeleton = only is null || names.Any(IsModel) ? ReadSkeleton(reference, alreadyChecked: names.Contains(BaseModel), errors) : null;
        var palette = only is null || names.Any(IsTexture) || names.Contains(Palette) ? ReadPalette(reference, errors) : null;
        var images = new Dictionary<string, PngImage>(StringComparer.Ordinal);
        foreach (var (name, content) in files)
        {
            if (IsTexture(name) && PngImage.Read(content) is { } image)
            {
                images.Add(name, image);
            }
        }

        var cited = files.Where(file => IsModel(file.Key)).SelectMany(file => CitedTextures(file.Value)).ToHashSet(StringComparer.Ordinal);
        foreach (var name in names)
        {
            CheckFileName(name, errors);
            if (IsModel(name))
            {
                CheckModel(name, files, skeleton, images, errors);
            }
            else if (IsTexture(name))
            {
                CheckTexture(files[name], images.GetValueOrDefault(name), palette, Fail);
                if (!cited.Contains(name))
                {
                    Fail("nessun modello lo cita");
                }
            }

            void Fail(string reason) => errors.Add(new ModelError(name, "file", reason));
        }

        CheckWornTogether(names, files, errors);
        return errors;
    }

    // Due vestiti di parti diverse si portano insieme: ogni coppia si guarda una volta.
    private static void CheckWornTogether(List<string> names, IReadOnlyDictionary<string, byte[]> files, List<ModelError> errors)
    {
        if (!names.Any(name => PartOf(name) is not null))
        {
            return;
        }

        var wearables = new Dictionary<string, BlockModel>(StringComparer.Ordinal);
        foreach (var (name, content) in files)
        {
            if (PartOf(name) is not null && Decode(content) is { } text && BlockModelReader.Read(name, WithoutMark(text), files.ContainsKey) is { IsSuccess: true } read)
            {
                wearables.Add(name, read.Value);
            }
        }

        foreach (var name in names.Where(wearables.ContainsKey))
        {
            foreach (var (other, worn) in wearables.OrderBy(wearable => wearable.Key, StringComparer.Ordinal))
            {
                if (PartOf(other) != PartOf(name) && (!names.Contains(other) || string.CompareOrdinal(name, other) < 0))
                {
                    errors.AddRange(ModelRules.FlickerBetween(wearables[name], worn));
                }
            }
        }
    }

    private static string? PartOf(string name) =>
        IsModel(name) && WearableName().Match(Path.GetFileNameWithoutExtension(name)) is { Success: true } match ? match.Groups["part"].Value : null;

    /// <summary>
    /// Il testo di un file, col segno d'ordine dei byte se c'è (la forma canonica non lo ammette); <c>null</c> se non è
    /// UTF-8: sostituire i byte sbagliati farebbe perdere del testo a chi poi riscrive il file.
    /// </summary>
    public static string? Decode(byte[] content)
    {
        try
        {
            return StrictUtf8.GetString(content);
        }
        catch (DecoderFallbackException)
        {
            return null;
        }
    }

    private static void CheckFileName(string name, List<ModelError> errors)
    {
        var stem = Path.GetFileNameWithoutExtension(name);
        var reason = name switch
        {
            _ when name.Contains('/', StringComparison.Ordinal) => "i modelli stanno in una cartella sola, senza sottocartelle",
            _ when !IsModel(name) && !IsTexture(name) => name == Palette || name.EndsWith(".import", StringComparison.Ordinal)
                ? null
                : "qui stanno solo .bbmodel, .png, i loro .import e tavolozza.json",
            _ when !ModelRules.IsName(stem) || Path.GetExtension(name) is not (ModelExtension or TextureExtension) =>
                "il nome non è della forma ^[a-z][a-z0-9_]*$, con l'estensione in minuscolo",
            _ when IsModel(name) && stem.StartsWith("mod_", StringComparison.Ordinal) && !ModuleName().IsMatch(stem) =>
                "un modulo si chiama mod_<parte>_<nome>",
            _ when IsModel(name) && stem.StartsWith("abito_", StringComparison.Ordinal) && !WearableName().IsMatch(stem) =>
                "un vestito si chiama abito_<parte>_<nome>, con la parte capelli, sopra, sotto o scarpe",
            _ => null,
        };
        if (reason is not null)
        {
            errors.Add(new ModelError(name, "file", reason));
        }
    }

    private static void CheckModel(
        string name,
        IReadOnlyDictionary<string, byte[]> files,
        BlockModel? skeleton,
        Dictionary<string, PngImage> images,
        List<ModelError> errors)
    {
        if (Decode(files[name]) is not { } text)
        {
            errors.Add(new ModelError(name, "file", NotUtf8));
            return;
        }

        var read = BlockModelReader.Read(name, WithoutMark(text), files.ContainsKey);
        errors.AddRange(read.Errors.Cast<ModelError>());
        errors.AddRange(BbmodelText.Check(name, text));
        if (read.IsSuccess)
        {
            errors.AddRange(ModelRules.Check(read.Value, skeleton, images));
        }
    }

    private static void CheckTexture(byte[] content, PngImage? image, HashSet<int>? palette, Action<string> fail)
    {
        if (content.Length > MaxTextureBytes)
        {
            fail($"pesa {content.Length} byte: al più {MaxTextureBytes} (32 KB)");
        }

        if (image is null)
        {
            fail("non è un PNG leggibile");
            return;
        }

        var isTooLarge = image.Width > MaxTextureSide || image.Height > MaxTextureSide;
        if (isTooLarge)
        {
            fail($"misura {image.Width} × {image.Height} px: i lati sono al più {MaxTextureSide}");
        }

        if (!image.IsEightBitColor)
        {
            fail("il formato non è 8 bit RGB o RGBA");
        }
        else if (image.IsInterlaced)
        {
            fail("è interlacciato: si salva senza");
        }
        else if (!isTooLarge)
        {
            if (image.ReadPixels() is { } pixels)
            {
                CheckPixels(pixels, image.Width, palette, fail);
            }
            else
            {
                fail("non è un PNG leggibile: i pixel sono rotti o troncati");
            }
        }
    }

    // Di un pixel trasparente il colore non conta: non si vede.
    private static void CheckPixels(byte[] pixels, int width, HashSet<int>? palette, Action<string> fail)
    {
        var translucent = new List<int>();
        var foreign = new Dictionary<int, (int Count, int First)>();
        for (var index = 0; index < pixels.Length / 4; index++)
        {
            var pixel = pixels.AsSpan(index * 4, 4);
            if (pixel[3] is not (byte.MinValue or byte.MaxValue))
            {
                translucent.Add(index);
            }

            var color = (pixel[0] << 16) | (pixel[1] << 8) | pixel[2];
            if (pixel[3] != byte.MinValue && palette is not null && !palette.Contains(color))
            {
                foreign[color] = foreign.TryGetValue(color, out var seen) ? (seen.Count + 1, seen.First) : (1, index);
            }
        }

        if (translucent.Count > 0)
        {
            fail($"pixel semitrasparenti: {translucent.Count}, il primo in {Position(translucent[0])}; l'alfa è 0 o 255");
        }

        if (foreign.Count > 0)
        {
            var shown = foreign.OrderByDescending(color => color.Value.Count).ThenBy(color => color.Key).Take(ColorsShown)
                .Select(color => $"#{color.Key:x6} ({color.Value.Count} px, il primo in {Position(color.Value.First)})");
            fail($"colori fuori da {Palette}: {foreign.Count}: {string.Join(", ", shown)}{(foreign.Count > ColorsShown ? "…" : "")}");
        }

        string Position(int index) => $"({index % width}, {index / width})";
    }

    // Se il modello base è fra i file da controllare, i suoi errori escono già da lì.
    private static BlockModel? ReadSkeleton(IReadOnlyDictionary<string, byte[]> reference, bool alreadyChecked, List<ModelError> errors)
    {
        if (!reference.TryGetValue(BaseModel, out var content))
        {
            errors.Add(new ModelError(BaseModel, "file", "manca: senza non si controllano le ossa comuni"));
            return null;
        }

        var read = Decode(content) is { } text ? BlockModelReader.Read(BaseModel, WithoutMark(text)) : null;
        if (read is { IsSuccess: true })
        {
            return read.Value;
        }

        if (!alreadyChecked)
        {
            errors.Add(new ModelError(BaseModel, "file", $"senza non si controllano le ossa comuni, e non si legge: {read?.Errors[0].Detail ?? NotUtf8}"));
        }

        return null;
    }

    // Con una tavolozza rotta i colori non si controllano: basta il suo errore, non uno per ogni PNG.
    private static HashSet<int>? ReadPalette(IReadOnlyDictionary<string, byte[]> reference, List<ModelError> errors)
    {
        if (!reference.TryGetValue(Palette, out var content))
        {
            errors.Add(new ModelError(Palette, "file", "manca: senza non si controllano i colori"));
            return null;
        }

        if (Decode(content) is not { } text)
        {
            errors.Add(new ModelError(Palette, "file", NotUtf8));
            return null;
        }

        var before = errors.Count;
        var colors = ModelPalette.Read(Palette, WithoutMark(text), errors);
        return errors.Count == before ? colors : null;
    }

    // Anche da un modello rifiutato, o che non è UTF-8: un suo errore non fa sembrare orfano il suo PNG.
    private static List<string> CitedTextures(byte[] content)
    {
        try
        {
            using var document = ModelJson.Parse(WithoutMark(Encoding.UTF8.GetString(content)));
            return document.RootElement.ValueKind == JsonValueKind.Object
                && document.RootElement.TryGetProperty("textures", out var textures) && textures.ValueKind == JsonValueKind.Array
                ? [.. textures.EnumerateArray().Select(RelativePath).OfType<string>().Select(BbmodelText.WithoutFolder)]
                : [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private static string? RelativePath(JsonElement texture) =>
        texture.ValueKind == JsonValueKind.Object && texture.TryGetProperty("relative_path", out var path) && path.ValueKind == JsonValueKind.String
            ? path.GetString()
            : null;

    private static string WithoutMark(string text) => text.TrimStart('﻿');

    private static bool IsModel(string name) => name.EndsWith(ModelExtension, StringComparison.OrdinalIgnoreCase);

    private static bool IsTexture(string name) => name.EndsWith(TextureExtension, StringComparison.OrdinalIgnoreCase);

    [GeneratedRegex(@"^mod_[a-z0-9]+_[a-z0-9_]+\z")]
    private static partial Regex ModuleName();

    [GeneratedRegex(@"^abito_(?<part>capelli|sopra|sotto|scarpe)_[a-z0-9_]+\z")]
    private static partial Regex WearableName();
}
