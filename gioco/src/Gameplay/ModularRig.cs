using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Core.Models;

namespace Sanzen.Gameplay;

/// <summary>
/// Un personaggio fatto del corpo base e dei suoi moduli (ARCHITETTURA §7.4, T-065): monta ogni modulo sul
/// socket del figlio <c>Model</c> e dà la tinta della specie al corpo e ai moduli. È la radice delle scene
/// <c>visual</c>: lì <see cref="Modules"/> e <see cref="Tint"/> si scrivono nella scena, mentre si gioca i
/// moduli si cambiano con <see cref="Mount"/>.
/// </summary>
public partial class ModularRig : Node3D
{
    // Ciò che Mount ha messo su ogni socket; null se ha tolto il modulo: anche quello vince su Modules.
    private readonly Dictionary<string, Node3D?> _mounted = [];

    // Il materiale importato è di tutti quelli che usano il modello: qui la sua copia tinta, una per personaggio.
    private readonly Dictionary<StandardMaterial3D, StandardMaterial3D> _tinted = [];
    private ModelTint? _tint;

    /// <summary>I moduli di partenza: il nome intero del socket (<c>socket_naso</c>) e il modello da montarci.</summary>
    [Export]
    public Godot.Collections.Dictionary<string, PackedScene> Modules { get; set; } = [];

    /// <summary>
    /// La tinta, vuota se non c'è: un colore della texture e quello che prende il suo posto, <c>#rrggbb</c> in
    /// minuscolo. Si dà prima che il nodo entri nella scena; cambiata dopo, vale richiamando <see cref="Assemble"/>.
    /// </summary>
    [Export]
    public Godot.Collections.Dictionary<string, string> Tint { get; set; } = [];

    private Node3D Model => GetNode<Node3D>("Model");

    private string SceneFile => string.IsNullOrEmpty(SceneFilePath) ? Name : SceneFilePath.GetFile();

    public override void _Ready()
    {
        foreach (var error in Assemble())
        {
            GD.PushError($"[modelli] {error}");
        }
    }

    /// <summary>
    /// Tinge il corpo e i moduli già montati, e monta <see cref="Modules"/> sui socket dove <see cref="Mount"/> non
    /// è ancora passato; la chiama <see cref="_Ready"/>. Dà i problemi: un socket sbagliato non ferma gli altri, una
    /// tinta sbagliata non si applica affatto.
    /// </summary>
    public IReadOnlyList<Core.Common.Error> Assemble()
    {
        // I moduli montati si passano uno per uno: cercando dal corpo non si trovano, perché non hanno Owner.
        Node[] models = [Model, .. _mounted.Values.OfType<Node3D>()];
        foreach (var model in models)
        {
            Unpaint(model);
        }

        _tinted.Clear();
        var errors = ReadTint();
        foreach (var model in models)
        {
            Paint(model);
        }

        errors.AddRange(Modules.Where(module => !_mounted.ContainsKey(module.Key))
            .Select(module => Mount(module.Key, module.Value)).OfType<Core.Common.Error>());
        return errors;
    }

    /// <summary>
    /// Monta <paramref name="module"/> su <paramref name="socket"/> al posto del modulo che c'era; <c>null</c> lo
    /// toglie soltanto. Gli altri nodi sul socket non si toccano. Se il socket non esiste dà l'errore che lo nomina.
    /// Vale anche prima che il nodo entri nella scena: su quel socket <see cref="Modules"/> non conta più.
    /// </summary>
    public Core.Common.Error? Mount(string socket, PackedScene? module)
    {
        if (Model.GetNodeOrNull<Marker3D>($"%{socket}") is not { } marker)
        {
            return new ModelError(SceneFile, socket, $"il modello {Model.SceneFilePath.GetFile()} non ha questo socket");
        }

        if (_mounted.Remove(socket, out var previous) && previous is not null)
        {
            marker.RemoveChild(previous);
            previous.QueueFree();
        }

        var mounted = module?.Instantiate<Node3D>();
        _mounted.Add(socket, mounted);
        if (mounted is not null)
        {
            Paint(mounted);
            marker.AddChild(mounted);
        }

        return null;
    }

    // I colori si cercano nelle texture del corpo, coi toni che i moduli di pelle ripetono: un modulo che non ne
    // ha (un elmo, un occhio) non è un errore.
    private List<Core.Common.Error> ReadTint()
    {
        _tint = null;
        if (Tint.Count == 0)
        {
            return [];
        }

        var read = ModelTint.Read(SceneFile, Tint);
        if (!read.IsSuccess)
        {
            return [.. read.Errors];
        }

        var textures = Surfaces(Model).Select(surface => Pixels(surface.Material.AlbedoTexture).GetData());
        var missing = read.Value.Missing(textures);
        if (missing.Count == 0)
        {
            _tint = read.Value;
        }

        return [.. missing.Select(color => new ModelError(SceneFile, "tinta", $"{color} non c'è nella texture di {Model.SceneFilePath.GetFile()}"))];
    }

    private void Unpaint(Node model)
    {
        foreach (var (mesh, index, _) in Surfaces(model).Where(surface => _tinted.ContainsKey(surface.Material)))
        {
            mesh.SetSurfaceOverrideMaterial(index, null);
        }
    }

    private void Paint(Node model)
    {
        if (_tint is null)
        {
            return;
        }

        foreach (var (mesh, index, material) in Surfaces(model))
        {
            if (!_tinted.TryGetValue(material, out var tinted))
            {
                tinted = Tinted(material, _tint);
                _tinted.Add(material, tinted);
            }

            mesh.SetSurfaceOverrideMaterial(index, tinted);
        }
    }

    private static StandardMaterial3D Tinted(StandardMaterial3D material, ModelTint tint)
    {
        var image = Pixels(material.AlbedoTexture);
        var pixels = image.GetData();
        if (!tint.Apply(pixels))
        {
            return material;
        }

        var texture = ImageTexture.CreateFromImage(Image.CreateFromData(image.GetWidth(), image.GetHeight(), false, Image.Format.Rgba8, pixels));
        var tinted = (StandardMaterial3D)material.Duplicate();
        tinted.AlbedoTexture = texture;
        tinted.EmissionTexture = material.EmissionTexture is null ? null : texture;
        return tinted;
    }

    private static Image Pixels(Texture2D texture)
    {
        var image = texture.GetImage();
        image.ClearMipmaps();
        image.Convert(Image.Format.Rgba8);
        return image;
    }

    private static IEnumerable<(MeshInstance3D Mesh, int Index, StandardMaterial3D Material)> Surfaces(Node model) =>
        from mesh in model.FindChildren("*", nameof(MeshInstance3D)).Cast<MeshInstance3D>()
        from index in Enumerable.Range(0, mesh.Mesh.GetSurfaceCount())
        let material = mesh.Mesh.SurfaceGetMaterial(index) as StandardMaterial3D
        where material?.AlbedoTexture is not null
        select (mesh, index, material);
}
