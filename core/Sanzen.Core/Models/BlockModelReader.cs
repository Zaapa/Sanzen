using System.Globalization;
using System.Numerics;
using System.Text.Json;
using Sanzen.Core.Common;

namespace Sanzen.Core.Models;

/// <summary>
/// Legge un <c>.bbmodel</c> (ARCHITETTURA §7.4, «Il sottoinsieme ammesso»): dà il modello, o tutti i
/// problemi insieme (<see cref="ModelError"/>). Rifiuta ciò che l'importatore non saprebbe mostrare
/// giusto e ignora i campi che non conosce. Non legge file: se un PNG c'è lo chiede a chi chiama.
/// </summary>
public sealed class BlockModelReader
{
    private const string FormatVersion = "5.0";
    private const string ModelFormat = "free";

    // I caratteri che Godot toglierebbe dal nome di un nodo: il socket non si troverebbe più.
    private const string ForbiddenNameCharacters = ".:@/\"%";

    private static readonly (string Key, CubeSide Side)[] Sides =
    [
        ("north", CubeSide.North), ("east", CubeSide.East), ("south", CubeSide.South),
        ("west", CubeSide.West), ("up", CubeSide.Up), ("down", CubeSide.Down),
    ];

    private readonly string _fileName;
    private readonly JsonElement _root;
    private readonly List<ModelError> _errors = [];
    private readonly HashSet<string> _names = new(StringComparer.Ordinal);
    private readonly List<ModelBone> _bones = [];
    private readonly List<ModelCube> _cubes = [];
    private readonly List<ModelLocator> _locators = [];

    // L'osso di ogni elemento citato dall'outliner, per uuid; null se il suo gruppo non si esporta.
    private readonly Dictionary<string, int?> _boneOfElement = new(StringComparer.Ordinal);

    // I gruppi del file e le ossa che ne escono, per uuid: li citano le animazioni.
    private readonly Dictionary<string, string> _groupNames = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _boneOfGroup = new(StringComparer.Ordinal);

    // Le ossa con un cubo sbagliato: lì un giunto non si giudica, l'errore vero è già nell'elenco.
    private readonly HashSet<int> _doubtfulBones = [];

    private BlockModelReader(string fileName, JsonElement root)
    {
        _fileName = fileName;
        _root = root;
    }

    /// <param name="fileName">Il nome del file, per gli errori.</param>
    /// <param name="json">Il testo del file.</param>
    /// <param name="textureExists">Dice se accanto al modello c'è il PNG con quel nome; senza, non si controlla.</param>
    public static Result<BlockModel> Read(string fileName, string json, Func<string, bool>? textureExists = null)
    {
        ArgumentNullException.ThrowIfNull(fileName);
        ArgumentNullException.ThrowIfNull(json);
        try
        {
            using var document = ModelJson.Parse(json);
            return document.RootElement.ValueKind == JsonValueKind.Object
                ? new BlockModelReader(fileName, document.RootElement).ReadModel(textureExists)
                : Result<BlockModel>.Failure([new ModelError(fileName, "JSON", "il file non contiene un oggetto")]);
        }
        catch (JsonException exception)
        {
            return Result<BlockModel>.Failure([new ModelError(fileName, "JSON", $"non si legge: {exception.Message}")]);
        }
    }

    private Result<BlockModel> ReadModel(Func<string, bool>? textureExists)
    {
        CheckMeta("format_version", FormatVersion);
        CheckMeta("model_format", ModelFormat);
        var textures = ReadTextures(textureExists);
        ReadOutliner();
        ReadElements(textures.Count);
        CheckJoints();
        var animations = ReadAnimations();
        return _errors.Count > 0
            ? Result<BlockModel>.Failure(_errors)
            : Result<BlockModel>.Success(new BlockModel(_fileName, _bones, _cubes, _locators, textures, animations));
    }

    private void CheckMeta(string field, string expected)
    {
        var value = Text(Property(_root, "meta"), field);
        if (value != expected)
        {
            Fail($"meta.{field}", $"vale «{value ?? "niente"}», l'importatore accetta solo «{expected}»");
        }
    }

    private List<ModelTexture> ReadTextures(Func<string, bool>? textureExists)
    {
        var resolution = Property(_root, "resolution");
        var textures = new List<ModelTexture>();
        foreach (var texture in Items(_root, "textures"))
        {
            var label = Label(texture, $"textures[{textures.Count}]");
            var path = Text(texture, "relative_path") ?? string.Empty;
            if (path.AsSpan().ContainsAny("/\\:") || !path.EndsWith(".png", StringComparison.Ordinal))
            {
                Fail(label, $"relative_path «{path}»: serve solo il nome di un file .png accanto al modello");
            }
            else if (textureExists is not null && !textureExists(path))
            {
                Fail(path, "il file della texture non c'è accanto al modello");
            }

            var size = new Vector2(
                Number(texture, "uv_width") ?? Number(resolution, "width") ?? 0,
                Number(texture, "uv_height") ?? Number(resolution, "height") ?? 0);
            if (size.X <= 0 || size.Y <= 0)
            {
                Fail(label, "manca la misura delle UV (uv_width e uv_height)");
            }

            textures.Add(new ModelTexture(path, size));
        }

        return textures;
    }

    private void ReadOutliner()
    {
        var groups = new Dictionary<string, JsonElement>(StringComparer.Ordinal);
        foreach (var group in Items(_root, "groups"))
        {
            groups.TryAdd(Text(group, "uuid") ?? string.Empty, group);
        }

        var hasGroups = false;
        foreach (var node in Items(_root, "outliner"))
        {
            // Un elemento alla radice resta senza osso: lo dice ReadElements, che ne conosce il nome.
            if (node.ValueKind == JsonValueKind.Object)
            {
                hasGroups = true;
                ReadGroup(node, groups, -1, exported: true);
            }
        }

        if (!hasGroups && !Items(_root, "elements").Any())
        {
            Fail("outliner", "il modello non ha nessun gruppo");
        }
    }

    private void ReadGroup(JsonElement node, Dictionary<string, JsonElement> groups, int parent, bool exported)
    {
        var uuid = Text(node, "uuid") ?? string.Empty;
        var isKnown = groups.TryGetValue(uuid, out var group);
        if (!isKnown)
        {
            Fail(uuid, "l'outliner cita un gruppo che non è in «groups»");
        }

        _groupNames[uuid] = Label(group, uuid);
        exported = exported && IsExported(group);
        int? bone = null;
        if (exported)
        {
            bone = _bones.Count;
            _boneOfGroup[uuid] = _bones.Count;
            var label = Label(group, uuid);
            if (isKnown)
            {
                CheckName(group, label, becomesNode: true);
            }

            _bones.Add(new ModelBone(label, parent, Vector(group, "origin", label, Vector3.Zero), Vector(group, "rotation", label, Vector3.Zero)));
        }

        foreach (var child in Items(node, "children"))
        {
            if (child.ValueKind == JsonValueKind.Object)
            {
                ReadGroup(child, groups, bone ?? -1, exported);
            }
            else if (child.ValueKind == JsonValueKind.String)
            {
                _boneOfElement[child.GetString()!] = bone;
            }
        }
    }

    private void ReadElements(int textureCount)
    {
        var index = 0;
        foreach (var element in Items(_root, "elements"))
        {
            var label = Label(element, $"elements[{index++}]");
            var isPlaced = _boneOfElement.TryGetValue(Text(element, "uuid") ?? string.Empty, out var bone);
            if (!IsExported(element) || (isPlaced && bone is null))
            {
                continue;
            }

            if (!isPlaced)
            {
                Fail(label, "è fuori da ogni gruppo: ogni cubo e ogni locator sta in un gruppo");
                _doubtfulBones.Add(0);
            }

            var type = Text(element, "type");
            CheckName(element, label, becomesNode: type == "locator");
            switch (type)
            {
                case "cube":
                    ReadCube(element, label, bone ?? 0, textureCount);
                    break;
                case "locator":
                    _locators.Add(new ModelLocator(label, bone ?? 0, Vector(element, "position", label), Vector(element, "rotation", label, Vector3.Zero)));
                    break;
                default:
                    Fail(label, $"tipo «{type}» non ammesso: solo cubi e locator");
                    break;
            }
        }
    }

    private void ReadCube(JsonElement element, string label, int bone, int textureCount)
    {
        var before = _errors.Count;
        var from = Vector(element, "from", label);
        var to = Vector(element, "to", label);
        if (before == _errors.Count && !(from.X < to.X && from.Y < to.Y && from.Z < to.Z))
        {
            Fail(label, string.Create(CultureInfo.InvariantCulture, $"from {from} deve essere minore di to {to} su ogni asse"));
        }

        if (!IsZeroOrMissing(element, "inflate"))
        {
            Fail(label, "inflate non ammesso: il cubo deve avere la sua misura vera");
        }

        foreach (var flag in new[] { "rescale", "mirror_uv" })
        {
            if (Property(element, flag).ValueKind == JsonValueKind.True)
            {
                Fail(label, $"{flag} non ammesso");
            }
        }

        _cubes.Add(new ModelCube(
            label,
            bone,
            from,
            to,
            Vector(element, "origin", label, Vector3.Zero),
            Vector(element, "rotation", label, Vector3.Zero),
            ReadFaces(Property(element, "faces"), label, textureCount)));
        if (_errors.Count > before)
        {
            _doubtfulBones.Add(bone);
        }
    }

    private void CheckJoints()
    {
        foreach (var joint in _cubes.Where(cube => ModelJoints.IsJoint(cube) && !_doubtfulBones.Contains(cube.Bone)))
        {
            if (ModelJoints.Problem(_bones, _cubes, joint) is { } problem)
            {
                Fail(joint.Name, problem);
            }
        }
    }

    private List<ModelAnimation> ReadAnimations()
    {
        var animations = new ModelAnimationReader(_groupNames, _boneOfGroup, Fail).Read(Items(_root, "animations"));
        if (animations.Count > 0 && _bones.Count == 1)
        {
            Fail("animations", "un modello con un gruppo solo non ha uno scheletro da muovere");
        }

        return animations;
    }

    private List<ModelFace> ReadFaces(JsonElement faces, string label, int textureCount)
    {
        var drawn = new List<ModelFace>();
        foreach (var (key, side) in Sides)
        {
            var face = Property(faces, key);
            if (face.ValueKind != JsonValueKind.Object)
            {
                Fail(label, $"manca la faccia {key}");
                continue;
            }

            if (!IsZeroOrMissing(face, "rotation"))
            {
                Fail(label, $"faccia {key}: rotation non ammessa");
            }

            var texture = Property(face, "texture");
            if (texture.ValueKind == JsonValueKind.Null)
            {
                continue;
            }

            if (texture.ValueKind != JsonValueKind.Number || !texture.TryGetInt32(out var textureIndex))
            {
                Fail(label, $"faccia {key}: nessuna texture assegnata");
            }
            else if (textureIndex < 0 || textureIndex >= textureCount)
            {
                Fail(label, $"faccia {key}: la texture {textureIndex} non c'è nel file");
            }
            else if (Numbers(Property(face, "uv"), 4) is not { } uv)
            {
                Fail(label, $"faccia {key}: uv non ha 4 numeri");
            }
            else
            {
                drawn.Add(new ModelFace(side, new Vector2(uv[0], uv[1]), new Vector2(uv[2], uv[3]), textureIndex));
            }
        }

        return drawn;
    }

    private void CheckName(JsonElement element, string label, bool becomesNode)
    {
        if (string.IsNullOrEmpty(Text(element, "name")))
        {
            Fail(label, "non ha un nome");
        }
        else if (!_names.Add(label))
        {
            Fail(label, "nome ripetuto: ossa, cubi e locator hanno nomi tutti diversi");
        }
        else if (becomesNode && label.AsSpan().ContainsAny(ForbiddenNameCharacters))
        {
            Fail(label, $"il nome ha caratteri che Godot non ammette ({ForbiddenNameCharacters})");
        }
    }

    private Vector3 Vector(JsonElement element, string field, string label, Vector3? whenMissing = null)
    {
        var value = Property(element, field);
        if (value.ValueKind == JsonValueKind.Undefined && whenMissing is { } missing)
        {
            return missing;
        }

        if (Numbers(value, 3) is { } numbers)
        {
            return new Vector3(numbers[0], numbers[1], numbers[2]);
        }

        Fail(label, $"{field} non ha 3 numeri");
        return Vector3.Zero;
    }

    private void Fail(string element, string reason) => _errors.Add(new ModelError(_fileName, element, reason));

    private static bool IsExported(JsonElement element) => Property(element, "export").ValueKind != JsonValueKind.False;

    private static bool IsZeroOrMissing(JsonElement element, string name) =>
        Property(element, name).ValueKind is JsonValueKind.Undefined or JsonValueKind.Null || Number(element, name) == 0;

    private static string Label(JsonElement element, string fallback) =>
        Text(element, "name") is { Length: > 0 } name ? name
        : Text(element, "uuid") is { Length: > 0 } uuid ? uuid
        : fallback;

    private static JsonElement Property(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) ? value : default;

    private static IEnumerable<JsonElement> Items(JsonElement element, string name)
    {
        var value = Property(element, name);
        return value.ValueKind == JsonValueKind.Array ? value.EnumerateArray() : [];
    }

    private static string? Text(JsonElement element, string name)
    {
        var value = Property(element, name);
        return value.ValueKind == JsonValueKind.String ? value.GetString() : null;
    }

    private static float? Number(JsonElement element, string name) => Finite(Property(element, name));

    private static float[]? Numbers(JsonElement value, int count)
    {
        if (value.ValueKind != JsonValueKind.Array || value.GetArrayLength() != count)
        {
            return null;
        }

        var numbers = value.EnumerateArray().Select(Finite).OfType<float>().ToArray();
        return numbers.Length == count ? numbers : null;
    }

    private static float? Finite(JsonElement value) =>
        value.ValueKind == JsonValueKind.Number && value.TryGetSingle(out var number) && float.IsFinite(number) ? number : null;
}
