using System.Numerics;
using System.Text.Json.Nodes;
using Sanzen.Core.Models;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Models;

/// <summary>Le giunture pesate: fette, pesi, verso, casi ruotati, errori e piega (ARCHITETTURA §7.4, T-062).</summary>
public sealed class ModelJointTests
{
    private const float Tolerance = 1e-5f;
    private const int Rings = 5;

    public static TheoryData<string, Func<ModelSample>, string> Refusals => new()
    {
        { "osso senza padre", RootJoint, "padre" },
        { "osso senza cubi normali", () => Limb(withChildCube: false), "cubi" },
        { "cubi del figlio centrati sul giunto", CenteredChild, "centro" },
    };

    /// <summary>I casi del §9 della prova di Blockbench, coi giunti e il loro osso padre e figlio.</summary>
    public static TheoryData<string, Func<ModelSample>, string[]> RestShapes => new()
    {
        { "braccio dritto", () => Limb(), ["giunto_gomito:braccio:avambraccio"] },
        { "cubo ruotato a riposo", () => Limb(cubeRotation: [0, 0, 90], childFrom: [2, 15, -2], childTo: [10, 17, 2]), ["giunto_gomito:braccio:avambraccio"] },
        { "osso ruotato a riposo", () => Limb(boneRotation: [35, 20, 10]), ["giunto_gomito:braccio:avambraccio"] },
        { "un osso con due figli", TwoChildren, ["giunto_anca_l:bacino:coscia_l", "giunto_anca_r:bacino:coscia_r"] },
    };

    [Fact]
    public void Build_Joint_HasFiveRingsWithLinearWeightsAndProportionalUvs()
    {
        // Il giunto è 2 × 4 × 2 da y = 14 a 18, col figlio in basso: il peso cresce scendendo.
        var model = Read(Limb());
        var vertices = VerticesOf(model, "giunto_gomito");
        var (parent, child) = (BoneNamed(model, "braccio"), BoneNamed(model, "avambraccio"));

        Assert.Equal((4 * Rings * 2) + 8, vertices.Count);
        Assert.Equal([14f, 15f, 16f, 17f, 18f], vertices.Select(vertex => MathF.Round(vertex.Position.Y * 16, 3)).Distinct().Order());
        foreach (var vertex in vertices)
        {
            var down = (18 - (vertex.Position.Y * 16)) / 4;
            Assert.Equal(down, vertex.WeightOf(child), Tolerance);
            Assert.Equal(1 - down, vertex.WeightOf(parent), Tolerance);

            // I lati dell'isola in box_uv vanno da v = 2 (in alto) a v = 6 (in basso).
            if (Math.Abs(vertex.Normal.Y) < Tolerance)
            {
                Assert.Equal(2 + (4 * down), vertex.Uv.Y * 64, 1e-3f);
            }
        }
    }

    [Fact]
    public void Build_BaseModel_EveryVertexHasAtMostTwoBonesAndNormalCubesAreRigid()
    {
        var model = BlockModelReaderTests.ReadBase();

        foreach (var cube in model.Cubes)
        {
            var isJoint = cube.Name.StartsWith("giunto_", StringComparison.Ordinal);
            var vertices = VerticesOf(model, cube.Name);
            Assert.Equal(isJoint ? 48 : 24, vertices.Count);
            foreach (var vertex in vertices)
            {
                var used = vertex.Weights.Where(pair => pair.Weight > 0).ToList();
                Assert.Equal(1, used.Sum(pair => pair.Weight), Tolerance);
                Assert.InRange(used.Count, 1, isJoint ? 2 : 1);
                Assert.All(used, pair => Assert.Contains(pair.Bone, isJoint ? [cube.Bone, model.Bones[cube.Bone].Parent] : new[] { cube.Bone }));
            }
        }
    }

    [Theory]
    [InlineData("giunto_gomito_l", false)]
    [InlineData("giunto_ginocchio_l", false)]
    [InlineData("giunto_collo", true)]
    public void Build_TheChildEndIsOnTheSideOfTheChildCubes(string joint, bool childIsUp)
    {
        var model = joint == "giunto_collo" ? Read(Neck()) : BlockModelReaderTests.ReadBase();
        var child = model.Cubes.Single(cube => cube.Name == joint).Bone;
        var vertices = VerticesOf(model, joint);

        var ofChild = vertices.Where(vertex => vertex.WeightOf(child) == 1).Average(vertex => vertex.Position.Y);
        var ofParent = vertices.Where(vertex => vertex.WeightOf(child) == 0).Average(vertex => vertex.Position.Y);

        Assert.Equal(childIsUp, ofChild > ofParent);
    }

    [Theory]
    [MemberData(nameof(RestShapes), DisableDiscoveryEnumeration = true)]
    public void Build_AtRest_TheJointHasTheShapeOfTheRigidCubeAndTiesOnlyParentAndChild(
        string what, Func<ModelSample> build, string[] joints)
    {
        var sample = build();
        var model = Read(sample);
        foreach (var names in joints.Select(joint => joint.Split(':')))
        {
            // Lo stesso cubo con un altro nome è rigido: stessi angoli, stesse facce, stessa area.
            var rigid = Read(Renamed(sample, names[0], "rigido"));
            var bent = VerticesOf(model, names[0]);
            var still = VerticesOf(rigid, "rigido");

            Assert.True(bent.Count > still.Count, what);
            foreach (var corner in still)
            {
                Assert.Contains(bent, vertex => Same(corner, vertex));
            }

            var pose = ModelPoses.CubeInModel(model, model.Cubes.Single(cube => cube.Name == names[0]));
            var cubeVertices = still.Select(vertex => Local(pose, vertex.Position)).ToList();
            var (min, max) = (cubeVertices.Aggregate(Vector3.Min), cubeVertices.Aggregate(Vector3.Max));
            foreach (var local in bent.Select(vertex => Local(pose, vertex.Position)))
            {
                Near(Vector3.Clamp(local, min, max), local);
            }

            Assert.Equal(AreasByNormal(rigid, "rigido"), AreasByNormal(model, names[0]));
            var bones = bent.SelectMany(vertex => vertex.Weights).Where(pair => pair.Weight > 0).Select(pair => model.Bones[pair.Bone].Name).Distinct();
            Assert.Equal(new[] { names[1], names[2] }.Order(StringComparer.Ordinal), bones.Order(StringComparer.Ordinal));
        }
    }

    [Theory]
    [MemberData(nameof(Refusals), DisableDiscoveryEnumeration = true)]
    public void Read_AJointThatCannotBend_IsAnErrorThatNamesTheCube(string what, Func<ModelSample> build, string reason)
    {
        var result = BlockModelReader.Read(ModelSample.FileName, build().ToString());

        Assert.False(result.IsSuccess, what);
        var error = Assert.IsType<ModelError>(Assert.Single(result.Errors));
        Assert.Equal("giunto_gomito", error.Element);
        Assert.Contains(reason, error.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void Read_AJointWhoseBoneHasABrokenCube_ReportsOnlyTheBrokenCube()
    {
        var sample = Limb();
        sample.Elements.Single(element => element!["name"]!.GetValue<string>() == "manica")!["to"] = "grande";

        var result = BlockModelReader.Read(ModelSample.FileName, sample.ToString());

        Assert.Equal("manica", Assert.IsType<ModelError>(Assert.Single(result.Errors)).Element);
    }

    [Theory]
    [InlineData("giunto_gomito_l", 90)]
    [InlineData("giunto_gomito_r", 90)]
    [InlineData("giunto_ginocchio_l", -90)]
    [InlineData("giunto_ginocchio_r", -90)]
    public void Build_BaseModelBentAtNinetyDegrees_TheJointDoesNotBreak(string joint, float degrees)
    {
        var model = BlockModelReaderTests.ReadBase();
        var cube = model.Cubes.Single(candidate => candidate.Name == joint);
        var child = cube.Bone;
        var vertices = VerticesOf(model, joint);

        // L'osso del padre sta fermo; quello del figlio gira su X attorno al suo pivot.
        var pivot = ModelPoses.BoneInModel(model, child).Position;
        var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitX, float.DegreesToRadians(degrees));
        Vector3 Turned(Vector3 point) => pivot + Vector3.Transform(point - pivot, turn);
        var bent = vertices
            .Select(vertex => (vertex.Position * (1 - vertex.WeightOf(child))) + (Turned(vertex.Position) * vertex.WeightOf(child)))
            .ToList();

        for (var i = 0; i < vertices.Count; i++)
        {
            if (vertices[i].WeightOf(child) is 0 or 1)
            {
                Near(vertices[i].WeightOf(child) == 0 ? vertices[i].Position : Turned(vertices[i].Position), bent[i]);
            }
        }

        foreach (var (a, b, c) in TrianglesOf(model, joint))
        {
            // Unità quadre: il triangolo più piccolo a riposo ne ha 0,75.
            var area = Vector3.Cross(bent[b] - bent[a], bent[c] - bent[a]).Length() / 2 * 256;
            Assert.True(area > 0.05f, $"{joint}: triangolo {a} {b} {c} di area {area}");
        }

        // Una sezione è un anello: lo spessore è la distanza fra il suo bordo davanti e quello dietro.
        var sections = vertices.Select((vertex, i) => (vertex.Position, Bent: bent[i])).GroupBy(pair => MathF.Round(pair.Position.Y * 16, 3)).ToList();
        Assert.Equal(Rings, sections.Count);
        foreach (var section in sections)
        {
            var front = section.Where(pair => pair.Position.X < pivot.X).MinBy(pair => pair.Position.Z);
            var back = section.Where(pair => pair.Position.X < pivot.X).MaxBy(pair => pair.Position.Z);
            var ratio = Vector3.Distance(front.Bent, back.Bent) / Vector3.Distance(front.Position, back.Position);
            Assert.True(ratio >= 0.7f, $"{joint}: la sezione a y {section.Key} è al {ratio:P1}");
        }
    }

    // Un braccio di 4 di lato col gomito in (0, 16, 0); il giunto è 2 × 4 × 2.
    private static ModelSample Limb(
        float[]? cubeRotation = null, float[]? boneRotation = null, float[]? childFrom = null, float[]? childTo = null, bool withChildCube = true)
    {
        var sample = new ModelSample();
        var parent = sample.Group("braccio", [0, 24, 0]);
        sample.Cube("spalla", [-2, 16, -2], [2, 24, 2], parent);
        var child = sample.Group("avambraccio", [0, 16, 0], boneRotation, parent);
        sample.Cube("giunto_gomito", [-1, 14, -1], [1, 18, 1], child, [0, 16, 0], cubeRotation);
        if (withChildCube)
        {
            sample.Cube("manica", childFrom ?? [-2, 8, -2], childTo ?? [2, 15, 2], child);
        }

        return sample;
    }

    private static ModelSample RootJoint()
    {
        var sample = new ModelSample();
        var root = sample.Group("braccio", [0, 16, 0]);
        sample.Cube("spalla", [-2, 8, -2], [2, 15, 2], root);
        sample.Cube("giunto_gomito", [-1, 14, -1], [1, 18, 1], root, [0, 16, 0]);
        return sample;
    }

    private static ModelSample CenteredChild() => Limb(childFrom: [-2, 12, -2], childTo: [2, 20, 2]);

    private static ModelSample Neck()
    {
        var sample = new ModelSample();
        var torso = sample.Group("torso", [0, 10, 0]);
        sample.Cube("petto", [-4, 10, -2], [4, 20, 2], torso);
        var head = sample.Group("head", [0, 20, 0], parent: torso);
        sample.Cube("giunto_collo", [-1, 18, -1], [1, 22, 1], head, [0, 20, 0]);
        sample.Cube("testa", [-4, 21, -4], [4, 29, 4], head);
        return sample;
    }

    private static ModelSample TwoChildren()
    {
        var sample = new ModelSample();
        var pelvis = sample.Group("bacino", [0, 16, 0]);
        sample.Cube("vita", [-4, 16, -2], [4, 20, 2], pelvis);
        foreach (var (side, x) in new[] { ("l", -2f), ("r", 2f) })
        {
            var thigh = sample.Group($"coscia_{side}", [x, 16, 0], parent: pelvis);
            sample.Cube($"giunto_anca_{side}", [x - 1, 14, -1], [x + 1, 18, 1], thigh, [x, 16, 0]);
            sample.Cube($"gamba_{side}", [x - 2, 6, -2], [x + 2, 15, 2], thigh);
        }

        return sample;
    }

    private static BlockModel Read(ModelSample sample)
    {
        var result = BlockModelReader.Read(ModelSample.FileName, sample.ToString());
        Assert.True(result.IsSuccess, result.IsSuccess ? "" : string.Join('\n', result.Errors));
        return result.Value;
    }

    private static ModelSample Renamed(ModelSample sample, string from, string to)
    {
        var copy = new ModelSample();
        foreach (var (key, value) in JsonNode.Parse(sample.ToString())!.AsObject())
        {
            copy.Root[key] = value?.DeepClone();
        }

        copy.Elements.Single(element => element!["name"]!.GetValue<string>() == from)!["name"] = to;
        return copy;
    }

    private static int BoneNamed(BlockModel model, string name) => model.Bones.ToList().FindIndex(bone => bone.Name == name);

    // Un modello col solo cubo cercato dà la sua geometria senza contare i vertici degli altri: il verso
    // di un giunto dipende però dai cubi del suo osso, che restano senza facce.
    private static ModelSurface SurfaceOf(BlockModel model, string cube) =>
        Assert.Single(ModelMeshBuilder.Build(model with { Cubes = [.. model.Cubes.Select(candidate => candidate.Name == cube ? candidate : candidate with { Faces = [] })] }));

    private static List<Vertex> VerticesOf(BlockModel model, string cube)
    {
        var surface = SurfaceOf(model, cube);
        return [.. surface.Positions.Select((position, i) => new Vertex(
            position,
            surface.Normals[i],
            surface.Uvs[i],
            [.. Enumerable.Range(i * ModelSurface.BonesPerVertex, ModelSurface.BonesPerVertex).Select(slot => (surface.Bones[slot], surface.Weights[slot]))]))];
    }

    private static IEnumerable<(int A, int B, int C)> TrianglesOf(BlockModel model, string cube) =>
        SurfaceOf(model, cube).Indices.Chunk(3).Select(corners => (corners[0], corners[1], corners[2]));

    // L'area dei triangoli, col segno del verso, per ogni normale: uguale a quella del cubo rigido vuol dire
    // niente buchi, niente doppioni e nessun triangolo girato.
    private static List<string> AreasByNormal(BlockModel model, string cube)
    {
        var vertices = VerticesOf(model, cube);
        return [.. TrianglesOf(model, cube)
            .GroupBy(corners => Rounded(vertices[corners.A].Normal), corners => Vector3.Dot(
                vertices[corners.A].Normal,
                Vector3.Cross(vertices[corners.C].Position - vertices[corners.A].Position, vertices[corners.B].Position - vertices[corners.A].Position)))
            .Select(areas => $"{areas.Key}: {MathF.Round(areas.Sum() * 128, 2):0.00}")
            .Order(StringComparer.Ordinal)];
    }

    private static string Rounded(Vector3 value) => $"{Tidy(value.X)} {Tidy(value.Y)} {Tidy(value.Z)}";

    private static int Tidy(float value) => (int)MathF.Round(value * 100);

    private static Vector3 Local(ModelPose pose, Vector3 point) => Vector3.Transform(point - pose.Position, Quaternion.Inverse(pose.Rotation));

    private static bool Same(Vertex a, Vertex b) =>
        Vector3.Distance(a.Position, b.Position) < Tolerance && Vector3.Distance(a.Normal, b.Normal) < Tolerance && Vector2.Distance(a.Uv, b.Uv) < Tolerance;

    private static void Near(Vector3 expected, Vector3 actual) =>
        Assert.True(Vector3.Distance(expected, actual) < Tolerance, $"atteso {expected}, trovato {actual}");

    private sealed record Vertex(Vector3 Position, Vector3 Normal, Vector2 Uv, IReadOnlyList<(int Bone, float Weight)> Weights)
    {
        public float WeightOf(int bone) => Weights.Where(pair => pair.Bone == bone).Sum(pair => pair.Weight);
    }
}
