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
    public void Render_LightsTheTopMoreThanTheLeftFaceAndTheLeftFaceMoreThanTheRightOne()
    {
        var icon = IconRenderer.Render(WhiteCube(out var texture), [texture], 1, 1);

        // Il cubo bianco di tre quarti: tre facce, tre grigi, e il contorno.
        var shades = OpaquePixels(icon).Select(point => icon.At(point.X, point.Y)[0]).Where(red => red != IconRenderer.OutlineColor[0])
            .Distinct().Order().ToList();
        Assert.Equal(3, shades.Count);
        Assert.True(Brightness(icon, 32, 10) > Brightness(icon, 20, 40), "il sopra è più chiaro della faccia a sinistra");
        Assert.True(Brightness(icon, 20, 40) > Brightness(icon, 44, 40), "la faccia a sinistra è più chiara di quella a destra");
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
    private static BlockModel WhiteCube(out RgbaImage texture)
    {
        texture = new RgbaImage(1, 1, [.. White]);
        var faces = Enum.GetValues<CubeSide>().Select(side => new ModelFace(side, Vector2.Zero, Vector2.One, 0)).ToList();
        return new BlockModel(
            "cubo",
            [new ModelBone("cubo", -1, Vector3.Zero, Vector3.Zero)],
            [new ModelCube("cubo", 0, new Vector3(-4, 0, -4), new Vector3(4, 8, 4), Vector3.Zero, Vector3.Zero, faces)],
            [],
            [new ModelTexture("cubo.png", Vector2.One)],
            []);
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
