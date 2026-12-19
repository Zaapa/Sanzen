using System.Diagnostics.CodeAnalysis;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Models;

namespace Sanzen.Icone;

/// <summary>
/// Il programma <c>strumenti/icone</c> (SNZ-199, ARCHITETTURA §7.4, «Le icone degli oggetti»): per ogni voce di
/// <c>gioco/dati/oggetti.json</c> scrive <c>gioco/asset/icone/&lt;id&gt;.png</c>, solo se i pixel cambiano, e toglie le
/// icone di oggetti che non ci sono più; poi mette tutte le icone su un foglio da guardare, su un fondo scuro e su
/// uno medio. Una riga per oggetto; un oggetto senza modello è un avviso, un modello che non si legge un errore. Lo stesso per
/// le icone delle abilità e degli stati (SNZ-303): ogni <c>icona_&lt;nome&gt;.bbmodel</c> dei modelli è
/// <c>gioco/asset/icone/abilita/&lt;nome&gt;.png</c>, di una cella, e anche quella cartella è tutta del comando.
/// </summary>
public static class IconsApp
{
    /// <summary>Un modello o una texture che non si leggono.</summary>
    public const int Problems = 1;

    /// <summary>Parametri sbagliati, o un file che non si legge o non si scrive.</summary>
    public const int BadUsage = 2;

    /// <summary>Il nome del foglio con tutte le icone.</summary>
    public const string SheetName = "foglio.png";

    private const int Gap = 16;

    // I fondi del foglio: lo scuro dei pannelli del gioco e uno più chiaro.
    private static readonly byte[][] Backgrounds = [[0x1d, 0x1f, 0x26, 0xff], [0x4a, 0x4f, 0x5c, 0xff]];

    public static int Run(string gameFolder, string sheetFolder, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(output);
        try
        {
            return Write(Path.GetFullPath(gameFolder), Path.GetFullPath(sheetFolder), output);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or FormatException)
        {
            output.WriteLine($"icone: {exception.Message}");
            return BadUsage;
        }
    }

    /// <summary>
    /// Gli oggetti dei dati del gioco, letti come li legge il gioco (<see cref="ContentLoader"/>), con modello e misura
    /// (<c>width</c> × <c>height</c>, SNZ-198) dalla loro definizione. Dati che non si leggono sono un <see cref="FormatException"/>.
    /// </summary>
    public static IReadOnlyList<ItemIconSource> ReadItems(string dataFolder)
    {
        var content = ContentLoader.Load(new FolderSource(dataFolder));
        if (!content.IsSuccess)
        {
            throw new FormatException($"i dati di {dataFolder} non si leggono: {string.Join("; ", content.Errors)}");
        }

        return [.. content.Value.Items.All.Select(item => new ItemIconSource(item.Id.Value, item.Model, item.Width, item.Height))];
    }

    private static int Write(string gameFolder, string sheetFolder, TextWriter output)
    {
        var items = ReadItems(Path.Combine(gameFolder, "dati"));
        var modelsFolder = Path.Combine(gameFolder, "asset", "modelli");
        var iconsFolder = Path.Combine(gameFolder, ItemIcons.Folder);
        Directory.CreateDirectory(iconsFolder);
        var problems = 0;
        var icons = new List<RgbaImage>();
        foreach (var item in items)
        {
            var result = ItemIcons.Render(item, name => ReadIfThere(Path.Combine(modelsFolder, name)));
            if (!result.IsSuccess)
            {
                output.WriteLine($"oggetti.json · {item.Id}: {string.Join("; ", result.Errors)}");
                problems++;
                continue;
            }

            icons.Add(result.Value);
            var same = !WriteIfChanged(Path.Combine(iconsFolder, ItemIcons.FileName(item.Id)), result.Value);

            var model = item.Model is null ? "avviso: senza modello, icona di ripiego" : $"da {item.Model}.bbmodel";
            output.WriteLine($"{item.Id}: {item.CellsWide} × {item.CellsHigh}, {model}{(same ? string.Empty : ", scritta")}");
        }

        RemoveOthers(iconsFolder, items.Select(item => ItemIcons.FileName(item.Id)), "l'oggetto non c'è più", output);
        var abilities = AbilityModels(modelsFolder);
        var abilityFolder = Path.Combine(gameFolder, ItemIcons.AbilityFolder);
        Directory.CreateDirectory(abilityFolder);
        foreach (var model in abilities)
        {
            var result = ItemIcons.RenderModel(model, 1, 1, name => ReadIfThere(Path.Combine(modelsFolder, name)));
            if (!result.IsSuccess)
            {
                output.WriteLine($"{model}{ItemIcons.ModelExtension}: {string.Join("; ", result.Errors)}");
                problems++;
                continue;
            }

            icons.Add(result.Value);
            var written = WriteIfChanged(Path.Combine(abilityFolder, ItemIcons.AbilityFileName(model)), result.Value);
            output.WriteLine($"abilita/{ItemIcons.AbilityFileName(model)}: da {model}{ItemIcons.ModelExtension}{(written ? ", scritta" : string.Empty)}");
        }

        RemoveOthers(abilityFolder, abilities.Select(ItemIcons.AbilityFileName), "il modello icona_ non c'è più", output);
        Directory.CreateDirectory(sheetFolder);
        if (icons.Count > 0)
        {
            File.WriteAllBytes(Path.Combine(sheetFolder, SheetName), Sheet(icons).ToPng());
            output.WriteLine($"foglio: {Path.Combine(sheetFolder, SheetName)}");
        }

        output.WriteLine($"icone: {items.Count} oggetti, {abilities.Count} abilità e stati, {(problems == 0 ? "nessun problema" : $"problemi: {problems}")}");
        return problems == 0 ? 0 : Problems;
    }

    /// <summary>I modelli delle icone delle abilità e degli stati: i <c>icona_*.bbmodel</c> della cartella, senza estensione, in ordine.</summary>
    public static IReadOnlyList<string> AbilityModels(string modelsFolder) =>
        [.. Directory.EnumerateFiles(modelsFolder, ItemIcons.AbilityPrefix + "*" + ItemIcons.ModelExtension)
            .Select(Path.GetFileNameWithoutExtension).OfType<string>().Order(StringComparer.Ordinal)];

    // Riscrive il PNG solo se i pixel cambiano; dice se l'ha scritto.
    private static bool WriteIfChanged(string path, RgbaImage icon)
    {
        if (ReadIfThere(path) is { } old && RgbaImage.FromPng(old) is { } before && before.SamePixels(icon))
        {
            return false;
        }

        File.WriteAllBytes(path, icon.ToPng());
        return true;
    }

    // La cartella è tutta del comando: un'icona che non si vuole più se ne va, col suo .import.
    private static void RemoveOthers(string folder, IEnumerable<string> wanted, string why, TextWriter output)
    {
        var keep = wanted.ToHashSet(StringComparer.Ordinal);
        foreach (var path in Directory.EnumerateFiles(folder, "*.png").Order(StringComparer.Ordinal))
        {
            if (!keep.Contains(Path.GetFileName(path)))
            {
                File.Delete(path);
                File.Delete(path + ".import");
                output.WriteLine($"{Path.GetFileName(path)}: tolta, {why}");
            }
        }
    }

    private static byte[]? ReadIfThere(string path) => File.Exists(path) ? File.ReadAllBytes(path) : null;

    // Le icone in fila, nell'ordine di oggetti.json, una riga per fondo.
    private static RgbaImage Sheet(List<RgbaImage> icons)
    {
        var rowHeight = icons.Max(icon => icon.Height) + Gap;
        var width = icons.Sum(icon => icon.Width + Gap) + Gap;
        var sheet = new RgbaImage(width, (rowHeight * Backgrounds.Length) + Gap);
        for (var row = 0; row < Backgrounds.Length; row++)
        {
            Fill(sheet, 0, row * rowHeight, width, rowHeight + (row == Backgrounds.Length - 1 ? Gap : 0), Backgrounds[row]);
            var x = Gap;
            foreach (var icon in icons)
            {
                Over(sheet, icon, x, (row * rowHeight) + Gap);
                x += icon.Width + Gap;
            }
        }

        return sheet;
    }

    private static void Fill(RgbaImage image, int left, int top, int width, int height, byte[] color)
    {
        for (var y = top; y < top + height; y++)
        {
            for (var x = left; x < left + width; x++)
            {
                color.CopyTo(image.Pixels, ((y * image.Width) + x) * 4);
            }
        }
    }

    private static void Over(RgbaImage sheet, RgbaImage icon, int left, int top)
    {
        for (var y = 0; y < icon.Height; y++)
        {
            for (var x = 0; x < icon.Width; x++)
            {
                var pixel = icon.At(x, y);
                var at = (((top + y) * sheet.Width) + left + x) * 4;
                for (var channel = 0; channel < 3; channel++)
                {
                    sheet.Pixels[at + channel] = (byte)(((pixel[channel] * pixel[3]) + (sheet.Pixels[at + channel] * (255 - pixel[3]))) / 255);
                }
            }
        }
    }

    private sealed class FolderSource(string folder) : IContentSource
    {
        public bool TryReadText(string fileName, [NotNullWhen(true)] out string? text)
        {
            var path = Path.Combine(folder, fileName);
            text = File.Exists(path) ? File.ReadAllText(path) : null;
            return text is not null;
        }
    }
}
