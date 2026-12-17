using System.Numerics;
using Sanzen.Core.Models;

namespace Sanzen.Core.Tests.Models;

/// <summary>
/// I colori di un modello per i pezzi di ciò che si rompe (SNZ-244): quanto si vede di ogni colore della texture, pesato con la
/// superficie delle facce che lo usano; i più usati per primi, i trasparenti no.
/// </summary>
public sealed class ModelColorsTests
{
    private static readonly byte[] Wood = [0x8a, 0x5a, 0x32, 255];
    private static readonly byte[] Iron = [0x50, 0x50, 0x58, 255];
    private static readonly byte[] Hole = [0xff, 0x00, 0xff, 0];

    [Fact]
    public void EachColor_WeighsAsMuchAsTheSurfaceThatShowsIt()
    {
        // Legno su una faccia 2 × 1, ferro su una 1 × 1.
        var texture = Texture(Wood, Iron);
        var colors = ModelColors.Measure([Faces(texture, (2f, 0), (1f, 1))], 4)!;

        Assert.Equal(2, colors.Main.Count);
        Assert.Equal((0x8a, 0x5a, 0x32), (colors.Main[0].R, colors.Main[0].G, colors.Main[0].B));
        Assert.Equal(2.0 / 3, colors.Main[0].Share, 6);
        Assert.Equal((0x50, 0x50, 0x58), (colors.Main[1].R, colors.Main[1].G, colors.Main[1].B));
        Assert.Equal(1.0 / 3, colors.Main[1].Share, 6);
    }

    [Fact]
    public void OnlyTheMostUsed_AreKept_AndShareAllOfIt()
    {
        var texture = Texture(Wood, Iron);
        var colors = ModelColors.Measure([Faces(texture, (2f, 0), (1f, 1))], 1)!;

        var only = Assert.Single(colors.Main);
        Assert.Equal((0x8a, 0x5a, 0x32, 1.0), (only.R, only.G, only.B, only.Share));
    }

    [Fact]
    public void TheMean_IsOfEverythingThatShows()
    {
        var texture = Texture(Wood, Iron);
        var colors = ModelColors.Measure([Faces(texture, (2f, 0), (1f, 1))], 1)!;

        Assert.Equal(((2 * 0x8a) + 0x50) / 3, colors.Mean.R);
        Assert.Equal(((2 * 0x5a) + 0x50) / 3, colors.Mean.G);
        Assert.Equal(((2 * 0x32) + 0x58) / 3, colors.Mean.B);
    }

    [Fact]
    public void TransparentTexels_DoNotCount()
    {
        var texture = Texture(Wood, Hole);
        var colors = ModelColors.Measure([Faces(texture, (1f, 0), (5f, 1))], 4)!;

        var only = Assert.Single(colors.Main);
        Assert.Equal((0x8a, 0x5a, 0x32, 1.0), (only.R, only.G, only.B, only.Share));
    }

    [Fact]
    public void AFaceOverTwoTexels_SplitsItsSurface()
    {
        // Una faccia 1 × 1 che prende tutta la texture: metà legno, metà ferro.
        var texture = Texture(Wood, Iron);
        var surface = new PaintedSurface(texture, Quad(1f), [new(0, 0), new(1, 0), new(1, 1), new(0, 1)], [0, 1, 2, 0, 2, 3]);

        var colors = ModelColors.Measure([surface], 4)!;

        Assert.Equal(2, colors.Main.Count);
        Assert.All(colors.Main, color => Assert.Equal(0.5, color.Share, 6));
    }

    [Fact]
    public void NothingPainted_HasNoColors()
    {
        var texture = Texture(Hole, Hole);

        Assert.Null(ModelColors.Measure([Faces(texture, (1f, 0), (1f, 1))], 4));
        Assert.Null(ModelColors.Measure([], 4));
    }

    // Una texture di 2 × 1 texel.
    private static RgbaImage Texture(byte[] left, byte[] right) => new(2, 1, [.. left, .. right]);

    // Una superficie con una faccia quadrata per voce, larga Width e alta 1, che prende il texel Texel; senza indici.
    private static PaintedSurface Faces(RgbaImage texture, params (float Width, int Texel)[] faces)
    {
        var corners = new List<Vector3>();
        var uvs = new List<Vector2>();
        foreach (var (width, texel) in faces)
        {
            var quad = Quad(width);
            var (u0, u1) = (texel / 2f, (texel + 1) / 2f);
            Vector2[] at = [new(u0, 0), new(u1, 0), new(u1, 1), new(u0, 1)];
            foreach (var index in (int[])[0, 1, 2, 0, 2, 3])
            {
                corners.Add(quad[index]);
                uvs.Add(at[index]);
            }
        }

        return new PaintedSurface(texture, corners, uvs, []);
    }

    private static Vector3[] Quad(float width) => [new(0, 0, 0), new(width, 0, 0), new(width, 1, 0), new(0, 1, 0)];
}
