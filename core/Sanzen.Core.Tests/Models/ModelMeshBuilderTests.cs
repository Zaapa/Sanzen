using System.Globalization;
using System.Numerics;
using Sanzen.Core.Models;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Models;

/// <summary>La geometria dei modelli: scala, assi, UV, verso dei triangoli, rotazioni (ARCHITETTURA §7.4, T-060).</summary>
public sealed class ModelMeshBuilderTests
{
    private const float Tolerance = 1e-5f;

    [Fact]
    public void Build_ASlab_IsOneMeterByOneSixteenth()
    {
        var sample = new ModelSample();
        sample.Cube("lastra", [-8, 0, -8], [8, 1, 8], sample.Group("pezzo"));

        var (min, max) = Bounds(Build(sample));

        Near(new Vector3(-0.5f, 0, -0.5f), min);
        Near(new Vector3(0.5f, 1f / 16f, 0.5f), max);
    }

    [Fact]
    public void BoneRest_PutsTheGroupPivotInTheBoneOrigin()
    {
        var sample = new ModelSample();
        var root = sample.Group("radice", [0, 16, 0]);
        sample.Group("ramo", [8, 24, -4], parent: root);
        var model = Read(sample);

        Near(new Vector3(0, 1, 0), ModelPoses.BoneRest(model, 0).Position);
        Near(new Vector3(0.5f, 0.5f, -0.25f), ModelPoses.BoneRest(model, 1).Position);
        Near(new Vector3(0.5f, 1.5f, -0.25f), ModelPoses.BoneInModel(model, 1).Position);
    }

    [Fact]
    public void Build_OneCube_HasSixFacesWhoseTrianglesTurnClockwiseSeenFromOutside()
    {
        var sample = new ModelSample();
        sample.Cube("cubo", [-2, 0, -2], [2, 4, 2], sample.Group("pezzo"));

        var surface = Assert.Single(Build(sample));

        Assert.Equal(24, surface.Positions.Count);
        Assert.Equal(24, surface.Normals.Count);
        Assert.Equal(24, surface.Uvs.Count);
        Assert.Equal(36, surface.Indices.Count);
        Assert.Equal(6, surface.Normals.Distinct().Count());
        var center = new Vector3(0, 0.125f, 0);
        for (var i = 0; i < surface.Indices.Count; i += 3)
        {
            var a = surface.Positions[surface.Indices[i]];
            var b = surface.Positions[surface.Indices[i + 1]];
            var c = surface.Positions[surface.Indices[i + 2]];
            var normal = surface.Normals[surface.Indices[i]];

            // In uno spazio destrorso il prodotto vettoriale esce verso chi vede il giro antiorario.
            Assert.True(Vector3.Dot(Vector3.Cross(b - a, c - a), normal) < 0, $"triangolo {i / 3}: antiorario");
            Assert.True(Vector3.Dot(a - center, normal) > 0, $"triangolo {i / 3}: la normale guarda dentro");
        }
    }

    // Il cubo 4 × 4 × 4 in box_uv, isola in (0, 0): per ogni lato i quattro angoli (i segni di x, y, z) coi
    // loro texel. I lati hanno in alto l'alto del cubo; la faccia sopra ha in basso il davanti (−Z).
    [Theory]
    [InlineData(0, 0, -1, "++-:4,4 -+-:8,4 +--:4,8 ---:8,8")]
    [InlineData(1, 0, 0, "+++:0,4 ++-:4,4 +-+:0,8 +--:4,8")]
    [InlineData(0, 0, 1, "-++:12,4 +++:16,4 --+:12,8 +-+:16,8")]
    [InlineData(-1, 0, 0, "-+-:8,4 -++:12,4 ---:8,8 --+:12,8")]
    [InlineData(0, 1, 0, "-+-:8,4 ++-:4,4 -++:8,0 +++:4,0")]
    [InlineData(0, -1, 0, "--+:12,0 +-+:8,0 ---:12,4 +--:8,4")]
    public void Build_BoxUv_GivesEachSideItsFourCorners(float nx, float ny, float nz, string corners)
    {
        var sample = new ModelSample();
        sample.Cube("cubo", [-2, -2, -2], [2, 2, 2], sample.Group("pezzo"));
        var surface = Assert.Single(Build(sample));
        var normal = new Vector3(nx, ny, nz);

        var actual = Enumerable.Range(0, surface.Positions.Count)
            .Where(i => Vector3.Distance(surface.Normals[i], normal) < Tolerance)
            .Select(i => Corner(surface.Positions[i], surface.Uvs[i] * 64))
            .Order(StringComparer.Ordinal);

        Assert.Equal(corners.Split(' ').Order(StringComparer.Ordinal), actual);
    }

    [Fact]
    public void Build_NoAxisIsFlipped()
    {
        var sample = new ModelSample();
        sample.Cube("sinistro", [-8, 2, -6], [-6, 3, -5], sample.Group("pezzo"));

        var (min, max) = Bounds(Build(sample));

        Near(new Vector3(-8, 2, -6) / 16, min);
        Near(new Vector3(-6, 3, -5) / 16, max);
    }

    [Fact]
    public void RotationOf_AppliesXThenYThenZ()
    {
        Near(Vector3.UnitX, Vector3.Transform(Vector3.UnitY, ModelPoses.RotationOf(new Vector3(90, 90, 0))));
        Near(Vector3.UnitZ, Vector3.Transform(Vector3.UnitY, ModelPoses.RotationOf(new Vector3(90, 0, 0))));
        Near(Vector3.UnitZ, Vector3.Transform(Vector3.UnitY, ModelPoses.RotationOf(new Vector3(90, 0, 90))));
    }

    [Fact]
    public void Build_RotatedCubeInARotatedBone_ComposesParentThenChild()
    {
        // L'osso sta in (0,16,0) e gira di 90° su z; il cubo gira di 90° su x attorno a (4,16,0). Il suo
        // centro (4,18,0) va col cubo in (4,16,2) e con l'osso in (0,20,2).
        var sample = new ModelSample();
        var bone = sample.Group("osso", [0, 16, 0], [0, 0, 90]);
        sample.Cube("cubo", [3, 17, -1], [5, 19, 1], bone, [4, 16, 0], [90, 0, 0]);
        sample.Locator("socket_punta", [4, 18, 0], bone);

        var model = Read(sample);
        var (min, max) = Bounds(ModelMeshBuilder.Build(model));

        Near(new Vector3(-1, 19, 1) / 16, min);
        Near(new Vector3(1, 21, 3) / 16, max);

        // Il locator non gira col cubo: l'osso porta (4,18,0) in (−2,20,0).
        var inBone = ModelPoses.LocatorInBone(model, model.Locators[0]);
        Near(new Vector3(4, 2, 0) / 16, inBone.Position);
        Near(new Vector3(-2, 20, 0) / 16, ModelPoses.BoneInModel(model, 0).Compose(inBone).Position);
    }

    [Fact]
    public void Build_RotatedChildOfARotatedBone_ComposesTheWholeChain()
    {
        // Padre in (0,16,0) girato di 90° su z, figlio in (8,16,0) girato di 90° su x: il centro (8,20,0)
        // va col figlio in (8,16,4) e col padre in (0,24,4).
        var sample = new ModelSample();
        var parent = sample.Group("padre", [0, 16, 0], [0, 0, 90]);
        var child = sample.Group("figlio", [8, 16, 0], [90, 0, 0], parent);
        sample.Cube("cubo", [7, 19, -1], [9, 21, 1], child);

        var (min, max) = Bounds(Build(sample));

        Near(new Vector3(0, 24, 4) / 16, (min + max) / 2);
    }

    [Fact]
    public void Build_BaseModel_IsRigidAndHasTheExpectedBounds()
    {
        var model = BlockModelReaderTests.ReadBase();

        var surface = Assert.Single(ModelMeshBuilder.Build(model));

        Assert.Equal(25 * 24, surface.Positions.Count);
        Assert.Equal(surface.Positions.Count * ModelSurface.BonesPerVertex, surface.Bones.Count);
        Assert.Equal(surface.Bones.Count, surface.Weights.Count);
        for (var vertex = 0; vertex < surface.Positions.Count; vertex++)
        {
            var first = vertex * ModelSurface.BonesPerVertex;
            Assert.Equal(model.Cubes[vertex / 24].Bone, surface.Bones[first]);
            Assert.Equal([1f, 0f, 0f, 0f], surface.Weights.Skip(first).Take(ModelSurface.BonesPerVertex));
        }

        var (min, max) = Bounds([surface]);
        Near(new Vector3(-0.5f, 0, -0.3125f), min);
        Near(new Vector3(0.5f, 2.25f, 0.25f), max);
    }

    [Fact]
    public void Build_TwoTextures_GiveOneSurfaceEachWithItsOwnUvSize()
    {
        var sample = new ModelSample();
        var second = sample.Texture.DeepClone().AsObject();
        second["relative_path"] = "altra.png";
        second["uv_width"] = 32;
        sample.Root["textures"]!.AsArray().Add(second);
        var cube = sample.Cube("cubo", [0, 0, 0], [4, 4, 4], sample.Group("pezzo"));
        cube["faces"]!["east"]!["texture"] = 1;

        var surfaces = Build(sample);

        Assert.Equal([(0, 20), (1, 4)], surfaces.Select(surface => (surface.Texture, surface.Positions.Count)));
        Assert.Equal(4f / 32f, surfaces[1].Uvs.Max(uv => uv.X), Tolerance);
    }

    private static BlockModel Read(ModelSample sample)
    {
        var result = BlockModelReader.Read(ModelSample.FileName, sample.ToString());
        Assert.True(result.IsSuccess, result.IsSuccess ? "" : string.Join('\n', result.Errors));
        return result.Value;
    }

    private static IReadOnlyList<ModelSurface> Build(ModelSample sample) => ModelMeshBuilder.Build(Read(sample));

    private static (Vector3 Min, Vector3 Max) Bounds(IReadOnlyList<ModelSurface> surfaces)
    {
        var positions = surfaces.SelectMany(surface => surface.Positions).ToList();
        Assert.NotEmpty(positions);
        return (positions.Aggregate(Vector3.Min), positions.Aggregate(Vector3.Max));
    }

    private static string Corner(Vector3 position, Vector2 texel) => string.Create(
        CultureInfo.InvariantCulture,
        $"{Sign(position.X)}{Sign(position.Y)}{Sign(position.Z)}:{texel.X:0.###},{texel.Y:0.###}");

    private static char Sign(float value) => value > 0 ? '+' : '-';

    private static void Near(Vector3 expected, Vector3 actual) =>
        Assert.True(Vector3.Distance(expected, actual) < Tolerance, $"atteso {expected}, trovato {actual}");
}
