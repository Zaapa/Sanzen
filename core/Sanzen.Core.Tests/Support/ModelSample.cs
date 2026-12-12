using System.Text.Json.Nodes;

namespace Sanzen.Core.Tests.Support;

/// <summary>
/// Un <c>.bbmodel</c> campione costruito a pezzi, con la stessa forma dei file salvati da Blockbench
/// (formato 5.0): una texture <c>campione.png</c> 64 × 64 e i gruppi e gli elementi che il test aggiunge.
/// </summary>
public sealed class ModelSample
{
    public const string FileName = "campione.bbmodel";

    private int _nextId;

    public JsonObject Root { get; } = JsonNode.Parse("""
        {
          "meta": { "format_version": "5.0", "model_format": "free", "box_uv": true },
          "name": "campione",
          "resolution": { "width": 64, "height": 64 },
          "elements": [], "groups": [], "outliner": [],
          "textures": [ { "uuid": "t0", "name": "campione.png", "uv_width": 64, "uv_height": 64, "relative_path": "campione.png", "path": "" } ]
        }
        """)!.AsObject();

    public JsonArray Elements => Root["elements"]!.AsArray();

    public JsonArray Outliner => Root["outliner"]!.AsArray();

    public JsonObject Texture => Root["textures"]![0]!.AsObject();

    /// <summary>Un modello giusto: un gruppo <c>corpo</c> con un cubo <c>blocco</c> e un locator.</summary>
    public static ModelSample Valid()
    {
        var sample = new ModelSample();
        var body = sample.Group("corpo");
        sample.Cube("blocco", [-2, 0, -2], [2, 4, 2], body);
        sample.Locator("socket_cima", [0, 4, 0], body);
        return sample;
    }

    /// <summary>Aggiunge un gruppo e restituisce i suoi figli, dove si mettono altri gruppi ed elementi.</summary>
    public JsonArray Group(string name, float[]? origin = null, float[]? rotation = null, JsonArray? parent = null)
    {
        var uuid = $"u{_nextId++}";
        Root["groups"]!.AsArray().Add(new JsonObject
        {
            ["uuid"] = uuid,
            ["name"] = name,
            ["origin"] = Numbers(origin ?? [0, 0, 0]),
            ["rotation"] = Numbers(rotation ?? [0, 0, 0]),
            ["export"] = true,
        });
        var children = new JsonArray();
        (parent ?? Outliner).Add(new JsonObject { ["uuid"] = uuid, ["children"] = children });
        return children;
    }

    /// <summary>
    /// Aggiunge un'animazione di 1 s che muove l'osso <paramref name="bone"/> (il numero del gruppo) da zero a
    /// <paramref name="end"/>, coi valori scritti come testi, come fa Blockbench. Restituisce le due chiavi.
    /// </summary>
    public JsonArray Animation(string name, int bone, float[] end, string channel = "rotation", string interpolation = "linear")
    {
        var keyframes = new JsonArray(Key(0, [0, 0, 0]), Key(1, end));
        var group = Root["groups"]![bone]!;
        var animations = Root["animations"]?.AsArray() ?? [];
        Root["animations"] = animations;
        animations.Add(new JsonObject
        {
            ["name"] = name,
            ["length"] = 1,
            ["loop"] = "once",
            ["animators"] = new JsonObject
            {
                [(string)group["uuid"]!] = new JsonObject { ["name"] = (string)group["name"]!, ["type"] = "bone", ["keyframes"] = keyframes },
            },
        });
        return keyframes;

        JsonObject Key(float time, float[] value) => new()
        {
            ["channel"] = channel,
            ["interpolation"] = interpolation,
            ["time"] = time,
            ["data_points"] = new JsonArray(new JsonObject { ["x"] = Text(value[0]), ["y"] = Text(value[1]), ["z"] = Text(value[2]) }),
        };

        static string Text(float value) => value.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    /// <summary>Aggiunge un cubo in <c>box_uv</c> con l'isola che comincia in (0, 0), come fa Blockbench.</summary>
    public JsonObject Cube(string name, float[] from, float[] to, JsonArray? parent, float[]? origin = null, float[]? rotation = null)
    {
        float w = to[0] - from[0], h = to[1] - from[1], d = to[2] - from[2];
        var cube = new JsonObject
        {
            ["uuid"] = $"u{_nextId++}",
            ["name"] = name,
            ["type"] = "cube",
            ["from"] = Numbers(from),
            ["to"] = Numbers(to),
            ["origin"] = Numbers(origin ?? [0, 0, 0]),
            ["box_uv"] = true,
            ["faces"] = new JsonObject
            {
                ["north"] = Face(d, d, d + w, d + h),
                ["east"] = Face(0, d, d, d + h),
                ["south"] = Face(d + w + d, d, d + w + d + w, d + h),
                ["west"] = Face(d + w, d, d + w + d, d + h),
                ["up"] = Face(d + w, d, d, 0),
                ["down"] = Face(d + w + w, 0, d + w, d),
            },
        };
        if (rotation is not null)
        {
            cube["rotation"] = Numbers(rotation);
        }

        return Place(cube, parent);
    }

    public JsonObject Locator(string name, float[] position, JsonArray? parent, float[]? rotation = null) =>
        Place(
            new JsonObject
            {
                ["uuid"] = $"u{_nextId++}",
                ["name"] = name,
                ["type"] = "locator",
                ["position"] = Numbers(position),
                ["rotation"] = Numbers(rotation ?? [0, 0, 0]),
            },
            parent);

    public override string ToString() => Root.ToJsonString();

    private JsonObject Place(JsonObject element, JsonArray? parent)
    {
        Elements.Add(element);
        (parent ?? Outliner).Add(element["uuid"]!.GetValue<string>());
        return element;
    }

    private static JsonObject Face(params float[] uv) => new() { ["uv"] = Numbers(uv), ["texture"] = 0 };

    private static JsonArray Numbers(float[] values) => new([.. values.Select(value => (JsonNode)JsonValue.Create(value))]);
}
