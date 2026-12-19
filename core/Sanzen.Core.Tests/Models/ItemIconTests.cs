using System.Numerics;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Models;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Models;

// SNZ-199, ARCHITETTURA §7.4 («Le icone degli oggetti»): ogni oggetto ha l'icona del suo modello, della misura
// delle sue celle, con la stessa inquadratura e la stessa luce, fondo trasparente e contorno scuro; la stessa
// entrata dà sempre la stessa immagine, e le icone del repository sono quelle che il comando scriverebbe adesso.
public class ItemIconTests
{
    private static readonly byte[] White = [0xff, 0xff, 0xff, 0xff];

    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 1)]
    [InlineData(1, 3)]
    public void Render_IsAsBigAsItsCells(int wide, int high)
    {
        var icon = Render(new ItemIconSource("x_item", null, wide, high));

        Assert.Equal((wide * 64, high * 64), (icon.Width, icon.Height));
    }

    [Fact]
    public void Render_TwiceGivesTheSameFile()
    {
        var model = WhiteCube(out var texture);

        var first = IconRenderer.Render(model, [texture], 2, 1).ToPng();
        var second = IconRenderer.Render(WhiteCube(out var again), [again], 2, 1).ToPng();

        Assert.Equal(first, second);
    }

    [Fact]
    public void Render_HasATransparentBackgroundAndADarkOutlineAroundTheModel()
    {
        var icon = IconRenderer.Render(WhiteCube(out var texture), [texture], 1, 1);

        Assert.Equal(0, icon.At(0, 0)[3]);
        Assert.Equal(0, icon.At(63, 63)[3]);
        var outline = OpaquePixels(icon).Where(point => Touches(icon, point.X, point.Y, alpha: 0)).ToList();
        Assert.NotEmpty(outline);
        Assert.All(outline, point => Assert.Equal(IconRenderer.OutlineColor, icon.At(point.X, point.Y).ToArray()));
    }

    [Fact]
    public void Render_FillsTheFrameUpToTheMargin()
    {
        var icon = IconRenderer.Render(WhiteCube(out var texture), [texture], 1, 1);

        var points = OpaquePixels(icon).ToList();
        var (left, right) = (points.Min(point => point.X), points.Max(point => point.X));
        var (top, bottom) = (points.Min(point => point.Y), points.Max(point => point.Y));
        Assert.True(Math.Min(left, top) <= IconRenderer.Margin && Math.Max(right, bottom) >= 63 - IconRenderer.Margin, $"{left}…{right} × {top}…{bottom}");
    }

    [Fact]
    public void Render_SeesTheModelFlatFromTheFront()
    {
        var icon = IconRenderer.Render(WhiteCube(out var texture), [texture], 1, 1);

        // SNZ-81: dritto di fronte, senza angolo: del cubo bianco si vede solo il davanti, un quadrato pieno d'un grigio solo dentro il
        // contorno, e ben illuminato.
        var points = OpaquePixels(icon).ToList();
        var (left, right) = (points.Min(point => point.X), points.Max(point => point.X));
        var (top, bottom) = (points.Min(point => point.Y), points.Max(point => point.Y));
        Assert.Equal((right - left + 1) * (bottom - top + 1), points.Count);
        Assert.Equal(right - left, bottom - top);
        var shades = points.Select(point => icon.At(point.X, point.Y)[0]).Where(red => red != IconRenderer.OutlineColor[0]).Distinct().ToList();
        Assert.Single(shades);
        Assert.True(shades[0] > 200, $"il davanti è grigio {shades[0]}");
    }

    [Fact]
    public void Render_SeesAFlatModelFromItsFace()
    {
        // Una moneta distesa (sottile in Y) di faccia, non di taglio: si guarda lungo l'asse più sottile del modello.
        var icon = IconRenderer.Render(WhiteBox(new Vector3(-8, 0, -8), new Vector3(8, 1, 8), out var texture), [texture], 1, 1);

        var (width, height) = Extent(icon);
        Assert.True(width > 50 && height > 50, $"{width} × {height}");
    }

    [Fact]
    public void Render_TurnsALongModelToTheShapeOfItsCells()
    {
        // Una lama lungo Z, sottile in X, in un'icona di 1 × 2 celle: di profilo e in piedi, lunga quanto l'icona.
        var icon = IconRenderer.Render(WhiteBox(new Vector3(0, 0, -16), new Vector3(1, 3, 0), out var texture), [texture], 1, 2);

        var (width, height) = Extent(icon);
        Assert.True(height > 110 && height > width * 3, $"{width} × {height}");
    }

    [Fact]
    public void Render_TransparentTexelsAreNotDrawn()
    {
        var model = WhiteCube(out _);
        var clear = new RgbaImage(1, 1);

        var icon = IconRenderer.Render(model, [clear], 1, 1);

        Assert.Empty(OpaquePixels(icon));
    }

    [Fact]
    public void Png_KeepsThePixels()
    {
        var icon = Render(new ItemIconSource("x_item", null, 2, 1));

        var read = RgbaImage.FromPng(icon.ToPng());

        Assert.NotNull(read);
        Assert.True(icon.SamePixels(read));
    }

    [Fact]
    public void TheIconsOfTheGame_TakeModelAndSizeFromTheItemDefinitions()
    {
        // SNZ-198: la misura dell'icona è quella dell'oggetto nella griglia, width × height della sua definizione.
        var items = GameItems().ToDictionary(item => item.Id);

        Assert.Equal(new ItemIconSource("iron_sword", "mod_spada_ferro", 1, 2), items["iron_sword"]);
        Assert.Equal(new ItemIconSource("short_bow", "mod_arco_corto", 2, 1), items["short_bow"]);
        Assert.Equal(new ItemIconSource("leather_armor", "amb_armatura_cuoio", 2, 2), items["leather_armor"]);
        Assert.Equal(new ItemIconSource("coin", "amb_moneta", 1, 1), items["coin"]);
    }

    [Fact]
    public void Render_ModelThatIsNotThere_IsAnErrorNamingIt()
    {
        var result = ItemIcons.Render(new ItemIconSource("x_item", "mod_che_non_c_e", 1, 1), _ => null);

        Assert.False(result.IsSuccess);
        Assert.Contains("mod_che_non_c_e.bbmodel", result.Errors[0].ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public void RealData_EveryItemHasItsIconOfTheRightSize_AsTheCommandWouldWriteItNow()
    {
        var items = GameItems();
        var icons = Path.Combine(RepositoryPaths.Root, "gioco", ItemIcons.Folder);

        Assert.NotEmpty(items);
        Assert.All(items, item =>
        {
            var path = Path.Combine(icons, ItemIcons.FileName(item.Id));
            Assert.True(File.Exists(path), $"{item.Id}: manca {path} (strumenti/icone)");
            var icon = RgbaImage.FromPng(File.ReadAllBytes(path));
            Assert.NotNull(icon);
            Assert.Equal((item.Id, item.CellsWide * 64, item.CellsHigh * 64), (item.Id, icon.Width, icon.Height));
            Assert.True(icon.SamePixels(Render(item)), $"{item.Id}: l'icona non è quella che scrive strumenti/icone adesso");
        });
    }

    [Theory]
    [InlineData("icona_whirlwind", "whirlwind.png")]
    [InlineData("icona_stato_burn", "stato_burn.png")]
    public void AbilityFileName_DropsThePrefix(string model, string expected)
    {
        Assert.Equal(expected, ItemIcons.AbilityFileName(model));
    }

    [Fact]
    public void RealData_EveryAbilityIconModelHasItsIcon_AsTheCommandWouldWriteItNow()
    {
        var models = Directory.EnumerateFiles(RepositoryPaths.Models, ItemIcons.AbilityPrefix + "*" + ItemIcons.ModelExtension)
            .Select(Path.GetFileNameWithoutExtension).OfType<string>().Order(StringComparer.Ordinal).ToList();
        var icons = Path.Combine(RepositoryPaths.Root, "gioco", ItemIcons.AbilityFolder);

        Assert.NotEmpty(models);
        Assert.All(models, model =>
        {
            var path = Path.Combine(icons, ItemIcons.AbilityFileName(model));
            Assert.True(File.Exists(path), $"{model}: manca {path} (strumenti/icone)");
            var icon = RgbaImage.FromPng(File.ReadAllBytes(path));
            Assert.NotNull(icon);
            Assert.Equal((model, 64, 64), (model, icon.Width, icon.Height));
            var result = ItemIcons.RenderModel(model, 1, 1, name =>
            {
                var file = Path.Combine(RepositoryPaths.Models, name);
                return File.Exists(file) ? File.ReadAllBytes(file) : null;
            });
            Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
            Assert.True(icon.SamePixels(result.Value), $"{model}: l'icona non è quella che scrive strumenti/icone adesso");
        });
        Assert.Equal(
            models.Select(ItemIcons.AbilityFileName).Order(StringComparer.Ordinal),
            Directory.EnumerateFiles(icons, "*.png").Select(Path.GetFileName).Order(StringComparer.Ordinal));
    }

    // Gli oggetti del gioco come li legge strumenti/icone: dalle definizioni, coi registri.
    private static IReadOnlyList<ItemIconSource> GameItems()
    {
        var content = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData));
        Assert.True(content.IsSuccess, string.Join("\n", content.Errors));
        return [.. content.Value.Items.All.Select(item => new ItemIconSource(item.Id.Value, item.Model, item.Width, item.Height))];
    }

    private static RgbaImage Render(ItemIconSource item)
    {
        var result = ItemIcons.Render(item, name =>
        {
            var path = Path.Combine(RepositoryPaths.Models, name);
            return File.Exists(path) ? File.ReadAllBytes(path) : null;
        });
        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
        return result.Value;
    }

    // Un cubo di 8 unità con una texture bianca di un texel su ogni faccia.
    private static BlockModel WhiteCube(out RgbaImage texture) => WhiteBox(new Vector3(-4, 0, -4), new Vector3(4, 8, 4), out texture);

    private static BlockModel WhiteBox(Vector3 from, Vector3 to, out RgbaImage texture)
    {
        texture = new RgbaImage(1, 1, [.. White]);
        var faces = Enum.GetValues<CubeSide>().Select(side => new ModelFace(side, Vector2.Zero, Vector2.One, 0)).ToList();
        return new BlockModel(
            "cubo",
            [new ModelBone("cubo", -1, Vector3.Zero, Vector3.Zero)],
            [new ModelCube("cubo", 0, from, to, Vector3.Zero, Vector3.Zero, faces)],
            [],
            [new ModelTexture("cubo.png", Vector2.One)],
            []);
    }

    private static (int Width, int Height) Extent(RgbaImage image)
    {
        var points = OpaquePixels(image).ToList();
        return (points.Max(point => point.X) - points.Min(point => point.X) + 1, points.Max(point => point.Y) - points.Min(point => point.Y) + 1);
    }

    private static IEnumerable<(int X, int Y)> OpaquePixels(RgbaImage image) =>
        from y in Enumerable.Range(0, image.Height)
        from x in Enumerable.Range(0, image.Width)
        where image.At(x, y)[3] != 0
        select (x, y);

    private static bool Touches(RgbaImage image, int x, int y, byte alpha) =>
        (from dy in new[] { -1, 0, 1 }
         from dx in new[] { -1, 0, 1 }
         let nx = x + dx
         let ny = y + dy
         select nx < 0 || ny < 0 || nx >= image.Width || ny >= image.Height ? alpha == 0 : image.At(nx, ny)[3] == alpha).Any(touch => touch);

    private static int Brightness(RgbaImage image, int x, int y)
    {
        var pixel = image.At(x, y);
        Assert.Equal(byte.MaxValue, pixel[3]);
        return pixel[0];
    }
}
