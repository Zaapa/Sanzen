using System.Globalization;
using System.Numerics;
using System.Text.Json;

namespace Sanzen.Core.Models;

/// <summary>
/// Legge le animazioni di un <c>.bbmodel</c> (ARCHITETTURA §7.4): rotazione e posizione delle ossa, a chiavi lineari o
/// a gradino. Ciò che non sapremmo mostrare (scala, curve, espressioni) è un errore che nomina animazione e osso.
/// </summary>
internal sealed class ModelAnimationReader
{
    // I caratteri che una AnimationLibrary di Godot non vuole nei nomi.
    private const string ForbiddenNameCharacters = "/:,[";

    // Più lunga è un errore di battitura, e campionarla riempirebbe la memoria.
    private const int MaxSeconds = 60;

    private readonly IReadOnlyDictionary<string, string> _groupNames;
    private readonly IReadOnlyDictionary<string, int> _bones;
    private readonly Action<string, string> _fail;

    /// <param name="groupNames">Il nome di ogni gruppo del file, per uuid.</param>
    /// <param name="bones">L'osso di ogni gruppo che entra nella scena, per uuid.</param>
    /// <param name="fail">Riceve elemento e motivo di ogni problema.</param>
    public ModelAnimationReader(IReadOnlyDictionary<string, string> groupNames, IReadOnlyDictionary<string, int> bones, Action<string, string> fail)
    {
        _groupNames = groupNames;
        _bones = bones;
        _fail = fail;
    }

    public List<ModelAnimation> Read(IEnumerable<JsonElement> animations)
    {
        var read = new List<ModelAnimation>();
        var names = new HashSet<string>(StringComparer.Ordinal);
        foreach (var animation in animations)
        {
            var name = Text(animation, "name") ?? string.Empty;
            var label = name.Length > 0 ? name : $"animations[{read.Count}]";
            if (name.Length == 0 || name.AsSpan().ContainsAny(ForbiddenNameCharacters))
            {
                _fail(label, $"un'animazione ha un nome, senza {ForbiddenNameCharacters}");
            }
            else if (!names.Add(name))
            {
                _fail(label, "nome ripetuto: le animazioni di un modello hanno nomi tutti diversi");
            }

            var length = Number(Property(animation, "length")) ?? 0;
            if (length is <= 0 or > MaxSeconds)
            {
                _fail(label, $"length non è una durata maggiore di 0 e fino a {MaxSeconds} secondi");
            }

            read.Add(new ModelAnimation(name, length, ReadLoop(animation, label), ReadTracks(animation, label)));
        }

        return read;
    }

    private ModelLoop ReadLoop(JsonElement animation, string label)
    {
        switch (Text(animation, "loop"))
        {
            case "once":
                return ModelLoop.Once;
            case "hold":
                return ModelLoop.Hold;
            case "loop":
                return ModelLoop.Loop;
            case var other:
                _fail(label, $"loop vale «{other ?? "niente"}»: solo once, hold o loop");
                return ModelLoop.Once;
        }
    }

    private List<ModelTrack> ReadTracks(JsonElement animation, string label)
    {
        var tracks = new List<ModelTrack>();
        var animators = Property(animation, "animators");
        if (animators.ValueKind != JsonValueKind.Object)
        {
            return tracks;
        }

        foreach (var animator in animators.EnumerateObject())
        {
            var keyframes = Property(animator.Value, "keyframes");
            if (keyframes.ValueKind != JsonValueKind.Array || keyframes.GetArrayLength() == 0)
            {
                continue;
            }

            if (!_groupNames.TryGetValue(animator.Name, out var bone))
            {
                _fail($"{label}, {Text(animator.Value, "name") ?? animator.Name}", "la traccia non è di un gruppo del modello");
                continue;
            }

            var read = ReadBone(animator.Value, keyframes, $"{label}, {bone}");
            if (_bones.TryGetValue(animator.Name, out var index))
            {
                tracks.AddRange(read.Select(channel => new ModelTrack(index, channel.Key, [.. channel.OrderBy(key => key.Time)])));
            }
        }

        return tracks;
    }

    // Di ogni osso e motivo una riga sola: una curva si sbaglia su tutte le chiavi insieme.
    private ILookup<ModelChannel, ModelKey> ReadBone(JsonElement animator, JsonElement keyframes, string label)
    {
        var keys = new List<(ModelChannel Channel, ModelKey Key)>();
        var problems = new List<string>();
        foreach (var flag in new[] { "rotation_global", "quaternion_interpolation" })
        {
            if (Property(animator, flag).ValueKind == JsonValueKind.True)
            {
                problems.Add($"{flag} non ammesso");
            }
        }

        foreach (var keyframe in keyframes.EnumerateArray())
        {
            var channel = Text(keyframe, "channel");
            var interpolation = Text(keyframe, "interpolation") ?? "linear";
            var points = Property(keyframe, "data_points");
            if (channel is not ("rotation" or "position"))
            {
                problems.Add($"traccia «{channel}» non ammessa: solo rotation e position");
            }
            else if (interpolation is not ("linear" or "step"))
            {
                problems.Add($"interpolazione «{interpolation}» non ammessa: solo linear e step");
            }
            else if (Number(Property(keyframe, "time")) is not { } time || points.ValueKind != JsonValueKind.Array
                || points.GetArrayLength() != 1 || Point(points[0]) is not { } value)
            {
                problems.Add($"una chiave di {channel} non ha il tempo e un punto solo con 3 numeri");
            }
            else
            {
                keys.Add((channel == "rotation" ? ModelChannel.Rotation : ModelChannel.Position, new ModelKey(time, value, interpolation == "step")));
            }
        }

        foreach (var problem in problems.Distinct(StringComparer.Ordinal))
        {
            _fail(label, problem);
        }

        return keys.ToLookup(key => key.Channel, key => key.Key);
    }

    private static Vector3? Point(JsonElement point) =>
        Number(Property(point, "x")) is { } x && Number(Property(point, "y")) is { } y && Number(Property(point, "z")) is { } z
            ? new Vector3(x, y, z)
            : null;

    private static JsonElement Property(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) ? value : default;

    private static string? Text(JsonElement element, string name) =>
        Property(element, name) is { ValueKind: JsonValueKind.String } value ? value.GetString() : null;

    // Blockbench scrive i valori delle chiavi come testi.
    private static float? Number(JsonElement value)
    {
        float number;
        var isNumber = value.ValueKind switch
        {
            JsonValueKind.Number => value.TryGetSingle(out number),
            JsonValueKind.String => float.TryParse(value.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out number),
            _ => (number = 0) > 0,
        };
        return isNumber && float.IsFinite(number) ? number : null;
    }
}
