using System.Globalization;
using System.Text;
using System.Text.Json.Nodes;
using Sanzen.Core.Models;
using Sanzen.Core.Tests.Support;
using Sanzen.VerificaModelli;

namespace Sanzen.Core.Tests.Models;

/// <summary>I controlli di <c>strumenti/verifica_modelli</c> (ARCHITETTURA §7.4, A-31; T-063).</summary>
public sealed class ModelFolderVerifierTests
{
    private const string PaletteJson = """{ "colors": [ { "color": "#cb9989", "name": "argilla" } ] }""";

    // Guasto, elemento e parte del motivo: su un modello giusto ognuno dà quel problema e nessun altro.
    public static TheoryData<string, Action<ModelSample>, string, string> ModelFaults => new()
    {
        { "rifiutato dall'importatore", s => Block(s)["inflate"] = 0.5, "blocco", "inflate" },
        { "source", s => s.Texture["source"] = "data:image/png;base64,AAAA", "campione.png", "source" },
        { "source fuori dalle texture", s => s.Root["reference_images"] = JsonNode.Parse("""[ { "source": "data:," } ]"""), "reference_images[0]", "source" },
        { "path", s => s.Texture["path"] = "E:\\altrove\\campione.png", "campione.png", "path" },
        { "selected nei gruppi", s => Group(s)["selected"] = false, "corpo", "selected" },
        { "isOpen nei gruppi", s => Group(s)["isOpen"] = true, "corpo", "isOpen" },
        { "_static nei gruppi", s => Group(s)["_static"] = new JsonObject(), "corpo", "_static" },
        { "children nell'elenco dei gruppi", s => Group(s)["children"] = new JsonArray(), "corpo", "children" },
        { "isOpen nell'outliner", s => s.Outliner[0]!["isOpen"] = false, "corpo", "isOpen" },
        { "nome di cubo maiuscolo", s => Block(s)["name"] = "Blocco", "Blocco", "^[a-z]" },
        { "nome con uno spazio", s => Block(s)["name"] = "blocco grande", "blocco grande", "^[a-z]" },
        { "nome di osso con un trattino", s => Group(s)["name"] = "cor-po", "cor-po", "^[a-z]" },
        { "lato _sx", s => Block(s)["name"] = "blocco_sx", "blocco_sx", "_l" },
        { "lato _dx di un locator", s => s.Elements[1]!["name"] = "socket_cima_dx", "socket_cima_dx", "_l" },
        { "cubo col nome di un osso comune", s => Block(s)["name"] = "torso", "torso", "osso" },
        { "cubo col nome di un osso senza il lato", s => Block(s)["name"] = "hand", "hand", "osso" },
        { "locator senza socket_", s => s.Elements[1]!["name"] = "cima", "cima", "socket_" },
        { "cubo chiamato socket_", s => Block(s)["name"] = "socket_blocco", "socket_blocco", "socket_" },
        { "osso chiamato giunto_", s => Group(s)["name"] = "giunto_corpo", "giunto_corpo", "giunto_" },
        { "dimensione non intera", s => s.Cube("mezzo", [4, 0, 0], [5.5f, 1, 1], Body(s)), "mezzo", "intero" },
        { "cubo fuori dai mezzi", s => s.Cube("storto", [4.25f, 0, 0], [5.25f, 1, 1], Body(s)), "storto", "0,5" },
        { "pivot di un cubo", s => Block(s)["origin"]![1] = 0.3, "blocco", "origin" },
        { "pivot di un osso", s => Group(s)["origin"]![1] = 0.3, "corpo", "origin" },
        { "posizione di un locator", s => s.Elements[1]!["position"]![1] = 4.1, "socket_cima", "position" },
        { "faccia stirata", s => Block(s)["faces"]!["north"]!["uv"] = new JsonArray(4, 4, 8, 6), "blocco", "north" },
        { "osso comune senza il suo padre", s => Group(s)["name"] = "torso", "torso", "pelvis" },
        { "osso comune col padre sbagliato", s => s.Group("pelvis", parent: Body(s)), "pelvis", "corpo" },
        { "giunto fuori dal pivot", s => s.Cube("giunto_prova", [7, 9, -1], [9, 11, 1], Limb(s)), "giunto_prova", "pivot" },
        {
            "giunto ruotato attorno a un altro punto",
            s => s.Cube("giunto_prova", [7, 7, -1], [9, 9, 1], Limb(s), origin: [8, 9, 0], rotation: [90, 0, 0]),
            "giunto_prova", "pivot"
        },
        { "giunto in un osso senza padre", s => s.Cube("giunto_prova", [-1, -1, -1], [1, 1, 1], Body(s)), "giunto_prova", "padre" },
        { "giuntura oltre i 90°", s => Bend(s, "forearm_l", 91), "prova, forearm_l", "90°" },
        { "gomito a 140° in una clip che non è bow_", s => Bend(s, "forearm_l", 140, "tira"), "tira, forearm_l", "90°" },
        { "gomito oltre i 150° in una clip bow_", s => Bend(s, "forearm_l", 151, "bow_draw"), "bow_draw, forearm_l", "150°" },
        { "polso oltre i 60°", s => Bend(s, "hand_r", 61), "prova, hand_r", "60°" },
        { "testa oltre i 30°", s => Bend(s, "head", 31), "prova, head", "30°" },
        { "busto oltre i 15°", s => Bend(s, "torso", 16), "prova, torso", "15°" },
        { "nome di animazione maiuscolo", s => Bend(s, "coda", 10, "Prova"), "Prova", "^[a-z]" },
        { "sfarfallio", s => s.Cube("toppa", [-1, 1, -2], [1, 3, 0], Body(s)), "toppa", "blocco" },
    };

    public static TheoryData<string, Action<ModelSample>> GoodModels => new()
    {
        { "com'è", _ => { } },
        { "path vuoto", s => s.Texture["path"] = "" },
        { "due cubi che si compenetrano", s => s.Cube("chiodo", [-1, 2, -1], [1, 6, 1], Body(s)) },
        { "facce opposte che si toccano", s => s.Cube("sopra", [-2, 4, -2], [2, 5, 2], Body(s)) },
        { "stesso piano, uno accanto all'altro", s => s.Cube("accanto", [2, 0, -2], [4, 4, 2], Body(s)) },
        { "stesso piano, ma uno è ruotato", s => s.Cube("toppa", [-1, 1, -2], [1, 3, 0], Body(s), rotation: [0, 0, 45]) },
        { "stesso piano, ma la faccia non è disegnata", s => s.Cube("toppa", [-1, 1, -2], [1, 3, 0], Body(s))["faces"]!["north"]!["texture"] = null },
        { "giunto centrato sul pivot", s => s.Cube("giunto_prova", [7, 7, -1], [9, 9, 1], Limb(s), origin: [8, 8, 0], rotation: [0, 0, 30]) },
        { "un osso in più sotto uno comune", s => { Group(s)["name"] = "pelvis"; s.Group("tail", parent: Body(s)); } },
        { "giuntura a 90°", s => Bend(s, "forearm_l", 90) },
        { "polso a 60°", s => Bend(s, "hand_r", 60) },
        { "testa a 30°", s => Bend(s, "head", 30) },
        { "busto a 15°", s => Bend(s, "torso", 15) },
        { "la radice può girare quanto vuole", s => { s.Group("coda", parent: Body(s)); s.Animation("caduta", 0, [170, 0, 0]); } },
        { "gomito a 140° in una clip bow_", s => Bend(s, "forearm_l", 140, "bow_draw") },
        { "mezze unità", s => s.Cube("mezzo", [4.5f, 0.5f, 0], [5.5f, 1.5f, 1], Body(s), origin: [4.5f, 0, 0]) },
    };

    public static TheoryData<string, byte[], string> PngFaults => new()
    {
        { "largo", PngSample.Create(257, 1), "256" },
        { "alto", PngSample.Create(1, 257), "256" },
        { "pesante", PngSample.Create(64, 64, ancillary: new byte[33 * 1024]), "KB" },
        { "16 bit", PngSample.Create(64, 64, bitDepth: 16), "8 bit" },
        { "a tavolozza", PngSample.Create(64, 64, colorType: 3), "8 bit" },
        { "interlacciato", PngSample.Create(64, 64, interlace: 1), "interlacciato" },
        { "semitrasparente", PngSample.Create(64, 64, (x, y) => x == 3 && y == 7 ? [0xcb, 0x99, 0x89, 0x80] : PngSample.Clay), "(3, 7)" },
        { "fuori tavolozza", PngSample.Create(64, 64, (x, y) => x == 5 && y == 9 ? [1, 2, 3, 255] : PngSample.Clay), "#010203" },
        { "non è un PNG", "ciao"u8.ToArray(), "PNG" },
        { "CRC sbagliato", BreakCrc(PngSample.Create(64, 64)), "PNG" },
        { "somma di zlib sbagliata", PngSample.Create(64, 64, breakChecksum: true), "PNG" },
        { "troncato", PngSample.Create(64, 64)[..60], "PNG" },
    };

    [Theory]
    [MemberData(nameof(ModelFaults), DisableDiscoveryEnumeration = true)]
    public void Verify_ModelFault_IsOneErrorWithFileElementAndReason(string what, Action<ModelSample> spoil, string element, string reason)
    {
        var sample = ModelSample.Valid();
        spoil(sample);

        var error = Assert.Single(Verify(Folder(sample)));

        Assert.True(error.Reason.Contains(reason, StringComparison.Ordinal), $"{what}: {error}");
        Assert.Equal((ModelSample.FileName, element), (error.File, error.Element));
    }

    [Theory]
    [MemberData(nameof(GoodModels), DisableDiscoveryEnumeration = true)]
    public void Verify_GoodModel_HasNoErrors(string what, Action<ModelSample> change)
    {
        var sample = ModelSample.Valid();
        change(sample);

        var errors = Verify(Folder(sample));

        Assert.True(errors.Count == 0, $"{what}: {string.Join('\n', errors)}");
    }

    [Theory]
    [MemberData(nameof(PngFaults), DisableDiscoveryEnumeration = true)]
    public void Verify_PngFault_IsOneErrorWithTheFile(string what, byte[] png, string reason)
    {
        var sample = ModelSample.Valid();
        sample.Root["textures"]!.AsArray().Add(JsonNode.Parse("""{ "uv_width": 64, "uv_height": 64, "relative_path": "campione_parte.png" }"""));
        var folder = Folder(sample);
        folder["campione_parte.png"] = png;

        var error = Assert.Single(Verify(folder));

        Assert.True(error.Reason.Contains(reason, StringComparison.Ordinal), $"{what}: {error}");
        Assert.Equal("campione_parte.png", error.File);
    }

    [Fact]
    public void Verify_ModelThatIsNotUtf8_IsOneErrorAndItsPngIsNotAnOrphan()
    {
        var sample = ModelSample.Valid();
        sample.Root["note"] = "perché";
        var folder = Folder(sample);
        folder[ModelSample.FileName] = Encoding.Latin1.GetBytes(BbmodelText.Format(sample.ToString()).Replace("\\u00E9", "é", StringComparison.Ordinal));

        var error = Assert.Single(Verify(folder));

        Assert.Equal(ModelSample.FileName, error.File);
        Assert.Contains("UTF-8", error.Reason, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(ModelFolderVerifier.Palette)]
    [InlineData(ModelFolderVerifier.BaseModel)]
    public void Verify_ReferenceThatIsNotUtf8_IsOneError(string name)
    {
        var folder = Folder(ModelSample.Valid());
        folder[name] = [.. "{ \""u8, 0xe9, .. "\": 1 }"u8];

        var error = Assert.Single(Verify(folder));

        Assert.Equal(name, error.File);
        Assert.Contains("UTF-8", error.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void Verify_UnpairedSurrogate_IsAnErrorAndTheOtherFilesAreChecked()
    {
        var folder = Folder(ModelSample.Valid());
        folder["orfano.png"] = PngSample.Create(2, 2);
        folder[ModelSample.FileName] = Encoding.UTF8.GetBytes(
            Encoding.UTF8.GetString(folder[ModelSample.FileName]).Replace("\"blocco\"", "\"\\ud800\"", StringComparison.Ordinal));
        folder[ModelFolderVerifier.Palette] = """{ "colors": [ { "color": "#cb9989", "name": "\ud800" } ] }"""u8.ToArray();

        Assert.Equal([ModelFolderVerifier.Palette, ModelSample.FileName, "orfano.png"], Verify(folder).Select(error => error.File));
    }

    [Fact]
    public void Verify_OpaqueAndTransparentPngs_AreBothGood()
    {
        var folder = Folder(ModelSample.Valid());
        folder["campione.png"] = PngSample.Create(64, 64, (x, _) => x < 32 ? [0, 0, 0, 0] : PngSample.Clay);
        Assert.Empty(Verify(folder));

        folder["campione.png"] = PngSample.Create(64, 64, colorType: 2);
        Assert.Empty(Verify(folder));
    }

    [Fact]
    public void Verify_PngNoModelCites_IsAnError()
    {
        var folder = Folder(ModelSample.Valid());
        folder["orfano.png"] = PngSample.Create(2, 2);

        Assert.Equal("orfano.png", Assert.Single(Verify(folder)).File);
    }

    [Fact]
    public void Verify_PngOfARefusedModel_IsNotAlsoAnOrphan()
    {
        var sample = ModelSample.Valid();
        sample.Texture["relative_path"] = "texture/campione.png";

        Assert.Equal(ModelSample.FileName, Assert.Single(Verify(Folder(sample))).File);
    }

    [Fact]
    public void Verify_TextureTwiceAsDenseAsItsUv_IsStretched()
    {
        var folder = Folder(ModelSample.Valid());
        folder["campione.png"] = PngSample.Create(128, 128);

        var errors = ModelFolderVerifier.Verify(folder, only: [ModelSample.FileName]);

        Assert.Equal(6, errors.Count);
        Assert.All(errors, error => Assert.Contains("8 × 8 texel", error.Reason, StringComparison.Ordinal));
    }

    // SNZ-147: i moduli della faccia hanno due texel per unità, gli altri modelli uno.
    [Theory]
    [InlineData("mod_faccia_prova.bbmodel", 128, false)]
    [InlineData("mod_faccia_prova.bbmodel", 64, true)]
    [InlineData("mod_naso_prova.bbmodel", 128, true)]
    [InlineData("mod_naso_prova.bbmodel", 64, false)]
    public void Verify_OnlyTheFaces_HaveTwoTexelsPerUnit(string name, int size, bool isStretched)
    {
        var folder = Folder(ModelSample.Valid());
        folder.Remove(ModelSample.FileName, out var model);
        folder[name] = model!;
        folder["campione.png"] = PngSample.Create(size, size);

        var stretched = Verify(folder).Where(error => error.File == name && error.Reason.Contains("copre", StringComparison.Ordinal)).ToList();
        Assert.True(isStretched == stretched.Count > 0, string.Join('\n', stretched));
    }

    [Theory]
    [InlineData("\r\n")]
    [InlineData("")]
    public void Verify_NotCanonicalText_IsAnError(string newLine)
    {
        var folder = Folder(ModelSample.Valid());
        folder[ModelSample.FileName] = Encoding.UTF8.GetBytes(
            Encoding.UTF8.GetString(folder[ModelSample.FileName]).Replace("\n", newLine, StringComparison.Ordinal));

        Assert.Contains("canonica", Assert.Single(Verify(folder)).Reason, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Campione.bbmodel")]
    [InlineData("mod_cresta.bbmodel")]
    [InlineData("parti/campione.bbmodel")]
    public void Verify_FileNameOutsideTheRules_IsAnError(string name)
    {
        var folder = Folder(ModelSample.Valid());
        folder.Remove(ModelSample.FileName, out var model);
        folder[name] = model!;

        Assert.Contains(Verify(folder), error => error.File == name && error.Element == "file");
    }

    [Fact]
    public void Verify_FileOfAnotherKind_IsAnError()
    {
        var folder = Folder(ModelSample.Valid());
        folder["campione.glb"] = [];

        Assert.Equal("campione.glb", Assert.Single(Verify(folder)).File);
    }

    [Theory]
    [InlineData("{", "JSON")]
    [InlineData("{ \"colors\": [ { \"color\": \"#CB9989\", \"name\": \"argilla\" } ] }", "#CB9989")]
    [InlineData("{ \"colors\": [ { \"color\": \"#cb9989\" } ] }", "nome")]
    [InlineData("{ \"colors\": [ { \"color\": \"#cb9989\", \"name\": \"a\" }, { \"color\": \"#cb9989\", \"name\": \"b\" } ] }", "ripetuto")]
    public void Verify_BrokenPalette_IsOneError(string palette, string reason)
    {
        var folder = Folder(ModelSample.Valid());
        folder[ModelFolderVerifier.Palette] = Encoding.UTF8.GetBytes(palette);

        var error = Assert.Single(Verify(folder));

        Assert.Equal(ModelFolderVerifier.Palette, error.File);
        Assert.Contains(reason, error.ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(ModelFolderVerifier.Palette)]
    [InlineData(ModelFolderVerifier.BaseModel)]
    public void Verify_MissingReference_IsAnErrorAndNotASilentPass(string name)
    {
        var folder = Folder(ModelSample.Valid());
        folder.Remove(name);
        folder.Remove("base.png");

        Assert.Contains(Verify(folder), error => error.File == name);
    }

    [Fact]
    public void Verify_OnlySomeFiles_ChecksThoseAndLooksAtTheOthers()
    {
        var folder = Folder(ModelSample.Valid());
        folder["orfano.png"] = PngSample.Create(2, 2);

        Assert.Empty(ModelFolderVerifier.Verify(folder, only: ["campione.bbmodel", "campione.png"]));
        Assert.Single(ModelFolderVerifier.Verify(folder, only: ["orfano.png"]));
    }

    [Fact]
    public void Verify_SamplesOfTheGameTests_HaveNoErrors()
    {
        var output = new StringWriter();
        string[] samples = [.. Directory.GetFiles(RepositoryPaths.ModelSamples).Where(path => Path.GetExtension(path) is ".bbmodel" or ".png")];

        Assert.True(VerifierApp.Run(samples, RepositoryPaths.Models, output) == 0, output.ToString());
    }

    // Il bacino di walk più su di 0,3 unità: nessuna suola tocca più terra, e il gioco non saprebbe quanto è lungo il passo.
    [Fact]
    public void Verify_AWalkThatNeverTouchesTheGround_NamesTheAnimation()
    {
        const string name = "base_animazioni.bbmodel";
        var folder = Directory.GetFiles(RepositoryPaths.Models).Where(path => Path.GetExtension(path) is ".bbmodel" or ".png" or ".json")
            .ToDictionary(path => Path.GetFileName(path), File.ReadAllBytes);
        var model = JsonNode.Parse(folder[name])!;
        var walk = model["animations"]!.AsArray().Single(animation => (string?)animation!["name"] == "walk")!;
        var pelvis = walk["animators"]!.AsObject().Single(animator => (string?)animator.Value!["name"] == "pelvis").Value!;
        foreach (var key in pelvis["keyframes"]!.AsArray().Where(key => (string?)key!["channel"] == "position"))
        {
            var point = key!["data_points"]![0]!;
            point["y"] = double.Parse(point["y"]!.ToString(), CultureInfo.InvariantCulture) + 0.3;
        }

        folder[name] = Encoding.UTF8.GetBytes(BbmodelText.Format(model.ToJsonString()));

        Assert.Equal("walk", Assert.Single(ModelFolderVerifier.Verify(folder, only: [name])).Element);
    }

    [Fact]
    public void Verify_RealRepositoryModels_HaveNoErrors()
    {
        var output = new StringWriter();

        Assert.True(VerifierApp.Run([], RepositoryPaths.Models, output) == 0, output.ToString());
    }

    [Fact]
    public void Palette_HasTheColorsOfTheBaseTexture()
    {
        var palette = File.ReadAllText(Path.Combine(RepositoryPaths.Models, ModelFolderVerifier.Palette));

        Assert.All(
            ["#cb9989", "#d29e8e", "#bf9081", "#b98b7d", "#9e776b", "#967165"],
            color => Assert.Contains(color, palette, StringComparison.Ordinal));
    }

    private static IReadOnlyList<ModelError> Verify(Dictionary<string, byte[]> folder) => ModelFolderVerifier.Verify(folder);

    // Il modello campione nella sua cartella, con la tavolozza e il corpo base vero (che dà lo scheletro comune).
    private static Dictionary<string, byte[]> Folder(ModelSample sample)
    {
        var baseTexture = JsonNode.Parse(File.ReadAllText(Path.Combine(RepositoryPaths.Models, "base.bbmodel")))!;
        baseTexture["textures"]![0]!["relative_path"] = "campione.png";
        return new(StringComparer.Ordinal)
        {
            [ModelSample.FileName] = Encoding.UTF8.GetBytes(BbmodelText.Format(sample.ToString())),
            ["campione.png"] = PngSample.Create(64, 64),
            [ModelFolderVerifier.Palette] = Encoding.UTF8.GetBytes(PaletteJson),
            [ModelFolderVerifier.BaseModel] = Encoding.UTF8.GetBytes(BbmodelText.Format(baseTexture.ToJsonString())),
        };
    }

    // L'ultimo byte del CRC di IHDR.
    private static byte[] BreakCrc(byte[] png)
    {
        png[8 + 8 + 13 + 3] ^= 1;
        return png;
    }

    // Un osso in più sotto il corpo, e un'animazione che lo piega.
    private static void Bend(ModelSample sample, string bone, float degrees, string animation = "prova")
    {
        // Un osso comune vuole il suo padre: nel campione lo si dà al corpo, o a un busto sotto di lui.
        var parent = Body(sample);
        Group(sample)["name"] = "pelvis";
        foreach (var between in bone switch
        {
            "forearm_l" => ["torso", "upper_arm_l"],
            "hand_r" => ["torso", "upper_arm_r", "forearm_r"],
            "head" => ["torso"],
            _ => Array.Empty<string>(),
        })
        {
            parent = sample.Group(between, parent: parent);
        }

        sample.Group(bone, parent: parent);
        sample.Animation(animation, sample.Root["groups"]!.AsArray().Count - 1, [0, degrees, 0]);
    }

    private static JsonObject Block(ModelSample sample) => sample.Elements[0]!.AsObject();

    private static JsonObject Group(ModelSample sample) => sample.Root["groups"]![0]!.AsObject();

    private static JsonArray Body(ModelSample sample) => sample.Outliner[0]!["children"]!.AsArray();

    // Un osso figlio col pivot in (8, 8, 0) e un suo cubo normale sotto: dove può stare un giunto.
    private static JsonArray Limb(ModelSample sample)
    {
        var limb = sample.Group("ramo", [8, 8, 0], parent: Body(sample));
        sample.Cube("manica", [7, 0, -1], [9, 7, 1], limb);
        return limb;
    }
}
