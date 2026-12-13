using System.Numerics;
using System.Text;
using System.Text.Json.Nodes;
using Sanzen.Core.Models;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Models;

/// <summary>
/// SNZ-121: i controlli di <c>strumenti/verifica_modelli</c> sui vestiti (<c>abito_*</c>), che si muovono con le ossa del
/// corpo base e si disegnano uno sull'altro (ARCHITETTURA §7.4). Un vestito giusto è il corpo stesso, con un cubo più largo.
/// </summary>
public sealed class WearableRulesTests
{
    private const string Shirt = "abito_sopra_prova.bbmodel";
    private const string Trousers = "abito_sotto_prova.bbmodel";

    // Il petto del corpo base va da (-4,5 22 -3) a (4,5 27 2).
    private static readonly float[] From = [-5.5f, 21.5f, -3.5f];
    private static readonly float[] To = [5.5f, 27.5f, 2.5f];

    public static TheoryData<string, Action<JsonObject>, string, string> Faults => new()
    {
        { "osso spostato", root => Bone(root, "head")["origin"]![1] = 27, "head", "origin" },
        { "osso ruotato", root => Bone(root, "head")["rotation"]![0] = 5, "head", "rotation" },
        { "osso in più", root => Bone(root, "foot_l")["name"] = "tail", "tail", "non è un osso" },
        { "faccia sul piano del corpo", root => Set(Chest(root), [-5.5f, 21.5f, -3], [5.5f, 27.5f, 3]), "guscio", "sfarfalla con petto" },
    };

    [Fact]
    public void AGoodWearable_HasNoErrors() => Assert.Empty(Verify(Folder((Shirt, _ => { }))));

    [Theory]
    [MemberData(nameof(Faults), DisableDiscoveryEnumeration = true)]
    public void AFault_IsNamed(string what, Action<JsonObject> change, string element, string reason)
    {
        var errors = Verify(Folder((Shirt, change)));

        Assert.True(
            errors.Any(error => error.File == Shirt && error.Element == element && error.Reason.Contains(reason, StringComparison.Ordinal)),
            $"{what}: {string.Join('\n', errors)}");
    }

    // SNZ-145: i capelli lunghi hanno le ossa loro, in fila sotto la testa; un altro vestito no.
    [Theory]
    [InlineData("abito_capelli_prova.bbmodel", "head", "hair_back_1", 0f, null)]
    [InlineData("abito_sopra_prova.bbmodel", "head", "hair_back_1", 0f, "non è un osso")]
    [InlineData("abito_capelli_prova.bbmodel", "head", "tail", 0f, "non è un osso")]
    [InlineData("abito_capelli_prova.bbmodel", "torso", "hair_back_1", 0f, "in fila sotto head")]
    [InlineData("abito_capelli_prova.bbmodel", "head", "hair_back_2", 0f, "in fila sotto head")]
    [InlineData("abito_capelli_prova.bbmodel", "head", "hair_back_1", 10f, "senza rotazione")]
    public void HairBones_HangInARowFromTheHead(string file, string parent, string bone, float degrees, string? reason)
    {
        var errors = Verify(Folder((file, root =>
        {
            var added = Bone(root, "head").DeepClone().AsObject();
            (added["name"], added["uuid"], added["rotation"]![0]) = (bone, "ciocca", degrees);
            root["groups"]!.AsArray().Add(added);
            Node(root["outliner"]!.AsArray(), Bone(root, parent)["uuid"]!.GetValue<string>())!["children"]!.AsArray()
                .Add(new JsonObject { ["uuid"] = "ciocca", ["children"] = new JsonArray() });
        }
        )));

        if (reason is null)
        {
            Assert.Empty(errors);
        }
        else
        {
            Assert.Contains(errors, error => error.Element == bone && error.Reason.Contains(reason, StringComparison.Ordinal));
        }

        static JsonObject? Node(JsonArray nodes, string uuid) => nodes.OfType<JsonObject>()
            .Select(node => node["uuid"]!.GetValue<string>() == uuid ? node : Node(node["children"]!.AsArray(), uuid)).FirstOrDefault(node => node is not null);
    }

    [Theory]
    [InlineData("abito_prova.bbmodel")]
    [InlineData("abito_cappello_prova.bbmodel")]
    public void AWearable_SaysItsPartInTheName(string name) =>
        Assert.Contains("abito_<parte>_<nome>", Assert.Single(Verify(Folder((name, _ => { }
    )))).Reason, StringComparison.Ordinal);

    // Sopra e sotto si portano insieme; due cose sopra no.
    [Theory]
    [InlineData(Trousers, 1)]
    [InlineData("abito_sopra_altra.bbmodel", 0)]
    public void TwoWearables_WornTogether_DoNotFlicker(string other, int expected)
    {
        var folder = Folder((Shirt, _ => { }), (other, root => Set(Chest(root), [-5.5f, 20.5f, -4.5f], [5.5f, 26.5f, 3.5f])));

        var errors = Verify(folder);

        Assert.Equal(expected, errors.Count);
        Assert.All(errors, error => Assert.Contains("sfarfalla con guscio", error.Reason, StringComparison.Ordinal));
        Assert.Equal(expected, ModelFolderVerifier.Verify(folder, only: [other]).Count);
    }

    [Fact]
    public void TheWearablesOfTheGame_CoverThePartsOfTheBodyTheyDress()
    {
        var body = Read(ModelFolderVerifier.BaseModel);
        foreach (var path in Directory.GetFiles(RepositoryPaths.Models, "abito_*.bbmodel"))
        {
            Assert.Empty(Uncovered(Read(Path.GetFileName(path)), body));
        }
    }

    // SNZ-120: il guscio di un pezzo può essere in più blocchi, petto_dietro e petto_davanti: conta ciò che coprono insieme.
    [Theory]
    [InlineData(0f, 0f, 0)]
    [InlineData(0f, 1f, 1)]
    [InlineData(1f, 0f, 1)]
    public void AShellInTwoBlocks_CoversWithBoth(float missingBehind, float missingInFront, int expected)
    {
        var body = Read(ModelFolderVerifier.BaseModel);
        var chest = body.Cubes.Single(cube => cube.Name == "petto");
        var (low, high) = (chest.From - Vector3.One / 2, chest.To + Vector3.One / 2);
        var shirt = body with
        {
            Cubes =
            [
                chest with { Name = "petto_davanti", From = low + new Vector3(0, 0, missingInFront), To = high with { Z = 0 } },
                chest with { Name = "petto_dietro", From = low with { Z = 0 }, To = high - new Vector3(0, 0, missingBehind) },
            ],
        };

        Assert.Equal(expected, Uncovered(shirt, body).Count);
    }

    // SNZ-147: insieme arrivano ai bordi, ma in mezzo si vede la pelle.
    [Fact]
    public void AGapBetweenTwoBlocks_IsUncovered()
    {
        var body = Read(ModelFolderVerifier.BaseModel);
        var chest = body.Cubes.Single(cube => cube.Name == "petto");
        var (low, high) = (chest.From - Vector3.One / 2, chest.To + Vector3.One / 2);
        var shirt = body with
        {
            Cubes =
            [
                chest with { Name = "petto_davanti", From = low, To = high with { Z = -0.5f } },
                chest with { Name = "petto_dietro", From = low with { Z = 0.5f }, To = high },
            ],
        };

        Assert.Single(Uncovered(shirt, body));
    }

    // SNZ-147: i lati del gilet stanno sopra il suo petto e non ne prendono il posto.
    [Fact]
    public void AnOrnament_DoesNotCoverForItsShell()
    {
        var body = Read(ModelFolderVerifier.BaseModel);
        var vest = Read("abito_sopra_gilet.bbmodel");
        Assert.Empty(Uncovered(vest, body));
        var narrow = vest with
        {
            Cubes = [.. vest.Cubes.Select(cube => cube.Name == "petto" ? cube with { From = cube.From with { X = -3.5f }, To = cube.To with { X = 3.5f } } : cube)],
        };

        Assert.Single(Uncovered(narrow, body));
    }

    // Un guscio col nome del pezzo lo copre da solo: i blocchi nome_* sono allora ornamenti. Senza, lo coprono insieme.
    private static List<string> Uncovered(BlockModel model, BlockModel body)
    {
        var problems = new List<string>();
        foreach (var skin in body.Cubes)
        {
            var whole = model.Cubes.Where(shell => shell.Name == skin.Name).ToList();
            var blocks = model.Cubes.Where(shell => PartOf(shell.Name) == skin.Name).ToList();
            foreach (var shells in whole.Count > 0 ? whole.Select(shell => new List<ModelCube> { shell }) : blocks.Count > 0 ? [blocks] : [])
            {
                var least = shells.Select(shell => shell.From).Aggregate(Vector3.Min);
                var most = shells.Select(shell => shell.To).Aggregate(Vector3.Max);

                // Lungo l'arto un giunto può essere più basso: lo prolungano i pezzi vicini, come una manica.
                int[] axes = IsWhole(skin) ? [0, 1, 2] : [0, 2];
                var names = $"{model.FileName}: {string.Join(" e ", shells.Select(shell => shell.Name))}";
                var outside = axes.Where(axis => least[axis] >= skin.From[axis] || most[axis] <= skin.To[axis]).ToList();
                problems.AddRange(outside.Select(axis => $"{names} non contiene {skin.Name} (asse {axis})"));
                if (outside.Count == 0 && Cells(skin).Any(cell => !shells.Exists(shell => axes.All(axis => shell.From[axis] <= cell[axis] && shell.To[axis] >= cell[axis]))))
                {
                    problems.Add($"{names} lasciano un buco su {skin.Name}");
                }
            }
        }

        return problems;

        // I centri dei quadretti di mezza unità, il passo dei modelli, sulla pelle del pezzo.
        static IEnumerable<Vector3> Cells(ModelCube skin)
        {
            var size = skin.To - skin.From;
            return from x in Enumerable.Range(0, (int)(size.X * 2))
                   from y in Enumerable.Range(0, (int)(size.Y * 2))
                   from z in Enumerable.Range(0, (int)(size.Z * 2))
                   where x == 0 || y == 0 || z == 0 || x + 1 == (int)(size.X * 2) || y + 1 == (int)(size.Y * 2) || z + 1 == (int)(size.Z * 2)
                   select skin.From + (new Vector3(x + 0.5f, y + 0.5f, z + 0.5f) / 2);
        }

        // Il pezzo del corpo con lo stesso nome, o quello di cui il guscio è un blocco: nome_qualcosa, col nome più lungo.
        string? PartOf(string shell) => body.Cubes.Select(cube => cube.Name)
            .Where(name => shell == name || shell.StartsWith($"{name}_", StringComparison.Ordinal)).MaxBy(name => name.Length);

        // Scarpe, mutande di un bacino, petto: i pezzi che un vestito copre interi. Braccia e gambe hanno le cuciture.
        static bool IsWhole(ModelCube cube) => cube.Name is "petto" or "bacino" or "testa" || cube.Name.StartsWith("piede", StringComparison.Ordinal);
    }

    private static BlockModel Read(string name) => BlockModelReader.Read(name, File.ReadAllText(Path.Combine(RepositoryPaths.Models, name))).Value;

    private static IReadOnlyList<ModelError> Verify(Dictionary<string, byte[]> folder) => ModelFolderVerifier.Verify(folder);

    private static Dictionary<string, byte[]> Folder(params (string Name, Action<JsonObject> Change)[] wearables)
    {
        var folder = new Dictionary<string, byte[]>();
        foreach (var name in new[] { ModelFolderVerifier.BaseModel, "base.png", ModelFolderVerifier.Palette })
        {
            folder[name] = File.ReadAllBytes(Path.Combine(RepositoryPaths.Models, name));
        }

        foreach (var (name, change) in wearables)
        {
            var root = JsonNode.Parse(folder[ModelFolderVerifier.BaseModel])!.AsObject();
            var chest = Chest(root, "petto");
            var kept = chest["uuid"]!.GetValue<string>();
            root["elements"] = new JsonArray(chest.DeepClone());
            Prune(root["outliner"]!.AsArray(), kept);
            chest = Chest(root, "petto");
            chest["name"] = "guscio";
            foreach (var face in chest["faces"]!.AsObject())
            {
                // Un solo colore dappertutto: basta che il ritaglio misuri quanto la faccia.
                face.Value!["uv"] = new JsonArray(0, 0, 0, 0);
            }

            Set(chest, From, To);
            change(root);
            folder[name] = Encoding.UTF8.GetBytes(BbmodelText.Format(root.ToJsonString()));
        }

        return folder;
    }

    private static void Set(JsonObject cube, float[] from, float[] to)
    {
        cube["from"] = new JsonArray([.. from.Select(value => (JsonNode)value)]);
        cube["to"] = new JsonArray([.. to.Select(value => (JsonNode)value)]);
        float w = to[0] - from[0], h = to[1] - from[1], d = to[2] - from[2];
        foreach (var (side, face) in cube["faces"]!.AsObject())
        {
            var (u, v) = side switch { "north" or "south" => (w, h), "east" or "west" => (d, h), _ => (w, d) };
            face!["uv"] = new JsonArray(0, 0, u, v);
        }
    }

    private static void Prune(JsonArray children, string kept)
    {
        for (var index = children.Count - 1; index >= 0; index--)
        {
            if (children[index] is JsonObject group)
            {
                Prune(group["children"]!.AsArray(), kept);
            }
            else if (children[index]!.GetValue<string>() != kept)
            {
                children.RemoveAt(index);
            }
        }
    }

    private static JsonObject Chest(JsonObject root, string name = "guscio") =>
        root["elements"]!.AsArray().Single(element => (string)element!["name"]! == name)!.AsObject();

    private static JsonObject Bone(JsonObject root, string name) =>
        root["groups"]!.AsArray().Single(group => (string)group!["name"]! == name)!.AsObject();
}
