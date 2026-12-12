using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Core.Rules.Characters;
using Sanzen.Gameplay;
using CoreVector2 = System.Numerics.Vector2;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 di T-060: la scena che l'importatore fa di <c>base.bbmodel</c> (scheletro, mesh, socket,
/// texture), un modello statico, e il corpo base nella scena del giocatore locale e in quella della
/// pedina degli altri: piedi a terra, altezza, dove guarda, disco ai piedi, lampo del colpo. La lettura
/// e la geometria si provano senza motore, nel livello 1.
/// </summary>
public static class ModelCheck
{
    private const string BaseModel = "res://asset/modelli/base.bbmodel";
    private const string BaseTexture = "res://asset/modelli/base.png";
    private const string EnvironmentPrefix = "amb_";
    private const float Tolerance = 0.001f;

    // I modelli del gioco e i campioni delle prove, che nel gioco esportato non entrano.
    private static readonly string[] Folders = ["res://asset/modelli/", "res://test/modelli/"];

    private static readonly Color LocalColor = new(0.25f, 0.5f, 0.85f);
    private static readonly Color OthersColor = new(0.85f, 0.45f, 0.3f);

    public static async Task<List<string>> Run(Node host)
    {
        var failures = new List<string>();
        var scene = ResourceLoader.Exists(BaseModel) ? GD.Load<PackedScene>(BaseModel) : null;
        if (scene is null)
        {
            failures.Add($"modelli: {BaseModel} non è una scena importata");
        }
        else
        {
            failures.AddRange(await TheBaseModelHasSkeletonMeshAndSockets(host, scene));
            failures.AddRange(TheTextureIsSharpAndUntouched(scene));
        }

        failures.AddRange(TheFilterFollowsTheNameOfTheModel());
        failures.AddRange(EnvironmentTexturesHaveMipmaps());
        failures.AddRange(AnEmissiveTextureGlows());
#if TOOLS
        failures.AddRange(AModelWithOneGroupIsStatic());
#endif
        failures.AddRange(await TheBodyStandsWhereTheCharacterLooks(host, "res://scenes/gameplay/player.tscn", LocalColor));
        failures.AddRange(await TheBodyStandsWhereTheCharacterLooks(host, "res://scenes/gameplay/player_avatar.tscn", OthersColor));
        failures.AddRange(TheHitFlashCoversTheBody(host));
        return failures;
    }

    private static async Task<List<string>> TheBaseModelHasSkeletonMeshAndSockets(Node host, PackedScene scene)
    {
        var failures = new List<string>();
        var model = scene.Instantiate<Node3D>();
        host.AddChild(model);
        var skeleton = model.GetNodeOrNull<Skeleton3D>("Skeleton3D");
        var mesh = model.GetNodeOrNull<MeshInstance3D>("Skeleton3D/Mesh");
        var nose = model.GetNodeOrNull<Marker3D>("%socket_naso");
        if (skeleton is null || mesh?.Mesh is null || nose is null)
        {
            failures.Add($"modelli: in {BaseModel} mancano Skeleton3D, Mesh o %socket_naso");
        }
        else
        {
            var box = mesh.Mesh.GetAabb();
            if (skeleton.GetBoneCount() != 15 || mesh.Skin?.GetBindCount() != 15)
            {
                failures.Add($"modelli: attese 15 ossa, trovate {skeleton.GetBoneCount()} (nella Skin {mesh.Skin?.GetBindCount()})");
            }

            if (!Near(box.Position, new Vector3(-0.5f, 0f, -0.3125f)) || !Near(box.End, new Vector3(0.5f, 2.25f, 0.25f)))
            {
                failures.Add($"modelli: riquadro a riposo {box.Position} … {box.End}");
            }

            await Frames(host);
            if (!Near(nose.GlobalPosition, new Vector3(0f, 1.875f, -0.25f)))
            {
                failures.Add($"modelli: %socket_naso è in {nose.GlobalPosition}");
            }

            // La testa gira di 90° a sinistra attorno al suo pivot (0, 1,75, 0): il naso, che sta 0,25 davanti, va a −X.
            skeleton.SetBonePoseRotation(skeleton.FindBone("head"), new Quaternion(Vector3.Up, Mathf.Pi / 2f));
            await Frames(host);
            if (!Near(nose.GlobalPosition, new Vector3(-0.25f, 1.875f, 0f)))
            {
                failures.Add($"modelli: girando head il socket non la segue, è in {nose.GlobalPosition}");
            }
        }

        host.RemoveChild(model);
        model.Free();
        return failures;
    }

    private static List<string> TheTextureIsSharpAndUntouched(PackedScene scene)
    {
        var failures = new List<string>();
        var model = scene.Instantiate<Node3D>();
        var material = model.GetNodeOrNull<MeshInstance3D>("Skeleton3D/Mesh")?.Mesh?.SurfaceGetMaterial(0) as StandardMaterial3D;
        if (material?.AlbedoTexture is not { } texture)
        {
            failures.Add("modelli: la mesh del corpo base non ha il materiale con la texture");
        }
        else
        {
            if (material.ShadingMode == BaseMaterial3D.ShadingModeEnum.Unshaded || material.TextureFilter != BaseMaterial3D.TextureFilterEnum.Nearest)
            {
                failures.Add($"modelli: materiale sbagliato, luce {material.ShadingMode}, filtro {material.TextureFilter}");
            }

            var expected = new Image();
            expected.LoadPngFromBuffer(FileAccess.GetFileAsBytes(BaseTexture));
            var actual = texture.GetImage();
            if (texture.ResourcePath != BaseTexture || actual.GetSize() != new Vector2I(64, 64) || actual.HasMipmaps() || actual.IsCompressed())
            {
                failures.Add($"modelli: texture {texture.ResourcePath} {actual.GetSize()}, mipmap {actual.HasMipmaps()}, formato {actual.GetFormat()}");
            }
            else
            {
                actual.Convert(Image.Format.Rgba8);
                expected.Convert(Image.Format.Rgba8);
                if (!actual.GetData().AsSpan().SequenceEqual(expected.GetData()))
                {
                    failures.Add("modelli: i pixel della texture importata non sono quelli di base.png");
                }
            }
        }

        model.Free();
        return failures;
    }

    // T-065, A-35: un pezzo d'ambiente si guarda di taglio e vuole le mipmap; su un personaggio mescolerebbero facce diverse.
    private static List<string> TheFilterFollowsTheNameOfTheModel()
    {
        var failures = new List<string>();
        var models = FilesIn(Folders, ".bbmodel");
        if (!models.Contains(BaseModel) || !models.Any(IsEnvironment))
        {
            failures.Add("modelli: mancano base.bbmodel o il campione amb_ da confrontare");
        }

        foreach (var path in models)
        {
            var expected = IsEnvironment(path) ? BaseMaterial3D.TextureFilterEnum.NearestWithMipmaps : BaseMaterial3D.TextureFilterEnum.Nearest;
            failures.AddRange(Materials(path).Where(material => material.TextureFilter != expected)
                .Select(material => $"modelli: {path.GetFile()} ha il filtro {material.TextureFilter}, atteso {expected}"));
        }

        return failures;
    }

    // Godot importa un PNG nuovo senza mipmap: quelli dell'ambiente vanno cambiati nel loro .import.
    private static List<string> EnvironmentTexturesHaveMipmaps()
    {
        var textures = FilesIn(Folders, ".png").Where(IsEnvironment)
            .Select(path => (path.GetFile(), GD.Load<Texture2D>(path)))
            .Concat(FilesIn(Folders, ".bbmodel").Where(IsEnvironment).SelectMany(Materials)
                .Select(material => (material.AlbedoTexture.ResourcePath.GetFile(), material.AlbedoTexture)))
            .Distinct();
        var failures = WithoutMipmaps(textures);

        // Il controllo stesso: base.png, che non le ha, va trovata e nominata.
        var probe = WithoutMipmaps([("amb_prova.png", GD.Load<Texture2D>(BaseTexture))]);
        if (probe.Count != 1 || !probe[0].Contains("amb_prova.png", StringComparison.Ordinal))
        {
            failures.Add("modelli: il controllo delle mipmap non trova una texture che non le ha");
        }

        return failures;
    }

    private static List<string> WithoutMipmaps(IEnumerable<(string File, Texture2D Texture)> textures) =>
        [.. textures.Where(item => !item.Texture.GetImage().HasMipmaps())
            .Select(item => $"modelli: {item.File} è importata senza mipmap: nel suo .import serve mipmaps/generate=true")];

    private static List<string> AnEmissiveTextureGlows()
    {
        var failures = new List<string>();
        var materials = Materials("res://test/modelli/mod_occhio_campione.bbmodel").ToDictionary(material => material.AlbedoTexture.ResourcePath.GetFile());
        var glowing = materials.GetValueOrDefault("mod_occhio_campione_emissivo.png");
        var plain = materials.GetValueOrDefault("mod_occhio_campione.png");
        if (glowing is not { EmissionEnabled: true } || glowing.EmissionTexture != glowing.AlbedoTexture || glowing.AlbedoColor != Colors.Black)
        {
            failures.Add("modelli: la texture _emissivo non dà un materiale che fa luce coi suoi colori");
        }

        if (glowing is not { MetallicSpecular: 0f })
        {
            failures.Add($"modelli: il materiale _emissivo riflette la luce del luogo (MetallicSpecular {glowing?.MetallicSpecular})");
        }

        if (plain is not { EmissionEnabled: false })
        {
            failures.Add("modelli: una texture senza _emissivo nello stesso modello non deve fare luce");
        }

        return failures;
    }

    private static List<string> FilesIn(IEnumerable<string> folders, string extension) =>
        [.. folders.SelectMany(folder => DirAccess.GetFilesAt(folder).Select(file => folder + file))
            .Where(path => path.EndsWith(extension, StringComparison.Ordinal))];

    private static bool IsEnvironment(string path) => path.GetFile().StartsWith(EnvironmentPrefix, StringComparison.Ordinal);

    private static List<StandardMaterial3D> Materials(string path)
    {
        var model = GD.Load<PackedScene>(path).Instantiate();
        var mesh = model.FindChildren("*", nameof(MeshInstance3D)).OfType<MeshInstance3D>().Single().Mesh;
        model.Free();
        return [.. Enumerable.Range(0, mesh.GetSurfaceCount()).Select(mesh.SurfaceGetMaterial).Cast<StandardMaterial3D>()];
    }

#if TOOLS
    // Un pezzo con un gruppo solo non ha scheletro: la scena si costruisce qui, senza file di prova nel progetto.
    private static List<string> AModelWithOneGroupIsStatic()
    {
        var failures = new List<string>();
        var faces = string.Join(", ", new[] { "north", "east", "south", "west", "up", "down" }
            .Select(side => $$"""  "{{side}}": { "uv": [0, 0, 4, 4], "texture": 0 }"""));
        var read = Sanzen.Core.Models.BlockModelReader.Read("campione.bbmodel", $$"""
            {
              "meta": { "format_version": "5.0", "model_format": "free" },
              "resolution": { "width": 16, "height": 16 },
              "elements": [
                { "uuid": "c", "name": "blocco", "type": "cube", "from": [-8, 0, -8], "to": [8, 16, 8], "faces": { {{faces}} } },
                { "uuid": "l", "name": "socket_cima", "type": "locator", "position": [0, 16, 0] }
              ],
              "groups": [ { "uuid": "g", "name": "pezzo", "origin": [0, 8, 0] } ],
              "outliner": [ { "uuid": "g", "children": ["c", "l"] } ],
              "textures": [ { "name": "campione.png", "relative_path": "campione.png" } ]
            }
            """);
        if (!read.IsSuccess)
        {
            failures.Add($"modelli: il campione statico non si legge, {read.Errors[0]}");
            return failures;
        }

        var root = Sanzen.Addons.Modelli.ModelSceneBuilder.Build(read.Value, [new PlaceholderTexture2D()]);
        var mesh = root.GetNodeOrNull<MeshInstance3D>("Mesh");
        var socket = root.GetNodeOrNull<Marker3D>("%socket_cima");
        if (root.FindChildren("*", nameof(Skeleton3D), owned: false).Count != 0 || mesh?.Mesh is null || mesh.Skin is not null
            || !Near(mesh.Mesh.GetAabb().Size, Vector3.One) || socket is null || !Near(socket.Position, Vector3.Up))
        {
            failures.Add("modelli: un modello con un gruppo solo deve avere la sua Mesh e i socket, senza Skeleton3D");
        }

        root.Free();
        return failures;
    }
#endif

    private static async Task<List<string>> TheBodyStandsWhereTheCharacterLooks(Node host, string path, Color discColor)
    {
        var failures = new List<string>();
        var character = GD.Load<PackedScene>(path).Instantiate<Node3D>();
        character.ProcessMode = Node.ProcessModeEnum.Disabled;
        host.AddChild(character);
        var position = new Vector3(2f, 0f, -1f);
        character.Position = position;

        // Il corpo è la scena montata, con dentro il modello: i socket si cercano da lì.
        var mesh = character.GetNodeOrNull<MeshInstance3D>("Body/Model/Skeleton3D/Mesh");
        var nose = character.GetNodeOrNull<Node3D>("Body/Model")?.GetNodeOrNull<Marker3D>("%socket_naso");
        var leftEar = character.GetNodeOrNull<Node3D>("Body/Model")?.GetNodeOrNull<Marker3D>("%socket_orecchio_l");
        if (mesh is null || nose is null || leftEar is null || character.HasNode("Nose"))
        {
            failures.Add($"modelli: {path} non mostra il corpo base al posto della capsula");
        }
        else
        {
            foreach (var target in new[] { new CoreVector2(7f, -1f), new CoreVector2(2f, 4f), new CoreVector2(-1f, -4f) })
            {
                character.Rotation = new Vector3(0f, Facing.TowardsPoint(new CoreVector2(position.X, position.Z), target, 0f), 0f);
                await Frames(host);
                var heights = Vertices(mesh).Select(vertex => (mesh.GlobalTransform * vertex).Y - character.GlobalPosition.Y).ToList();
                if (Math.Abs(heights.Min()) > Tolerance || Math.Abs(heights.Max() - 1.6875f) > Tolerance)
                {
                    failures.Add(string.Create(CultureInfo.InvariantCulture, $"modelli: in {path} il corpo va da {heights.Min():0.0000} a {heights.Max():0.0000} m"));
                }

                var forward = new Vector3(target.X - position.X, 0f, target.Y - position.Z).Normalized();
                var left = Vector3.Up.Cross(forward);
                if (!Near(Flat(nose.GlobalPosition - position), forward * 0.1875f) || !Near(Flat(leftEar.GlobalPosition - position), left * 0.1875f))
                {
                    failures.Add($"modelli: in {path}, guardando verso {target}, il naso è in {nose.GlobalPosition - position} e l'orecchio sinistro in {leftEar.GlobalPosition - position}");
                }
            }
        }

        var disc = character.GetNodeOrNull<MeshInstance3D>("GroundDisc");
        if (disc?.GetActiveMaterial(0) is not StandardMaterial3D material || !material.AlbedoColor.IsEqualApprox(discColor)
            || disc.Mesh.GetAabb().Size.Y > 0.05f || disc.FindChildren("*", nameof(CollisionObject3D), owned: false).Count != 0)
        {
            failures.Add($"modelli: {path} non ha ai piedi il disco piatto del suo colore, senza collisione");
        }

        host.RemoveChild(character);
        character.Free();
        return failures;
    }

    private static List<string> TheHitFlashCoversTheBody(Node host)
    {
        var failures = new List<string>();
        var player = GD.Load<PackedScene>("res://scenes/gameplay/player.tscn").Instantiate<Node3D>();
        player.ProcessMode = Node.ProcessModeEnum.Disabled;
        host.AddChild(player);
        var flash = player.GetNode<HitFlash>("HitFlash");
        flash.Flash();
        if (!flash.IsFlashing || player.GetNodeOrNull<MeshInstance3D>("Body/Model/Skeleton3D/Mesh")?.MaterialOverlay != flash.FlashMaterial)
        {
            failures.Add("modelli: il lampo del colpo non copre il corpo base");
        }

        host.RemoveChild(player);
        player.Free();
        return failures;
    }

    private static Vector3[] Vertices(MeshInstance3D mesh) =>
        mesh.Mesh.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex].AsVector3Array();

    private static Vector3 Flat(Vector3 value) => new(value.X, 0f, value.Z);

    private static bool Near(Vector3 a, Vector3 b) => a.DistanceTo(b) < Tolerance;

    private static async Task Frames(Node host)
    {
        for (var i = 0; i < 2; i++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }
}
