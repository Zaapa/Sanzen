using System.Collections.Generic;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;

namespace Sanzen.World;

/// <summary>
/// Come si disegna un pezzo d'ambiente (SNZ-108). Se il suo modello o la sua scena d'aspetto sono una mesh sola, le copie si
/// disegnano insieme (<see cref="PieceBlock"/>), coi materiali della scena; se c'è altro (le scintille di una torcia, il fuoco
/// della Fucina, il manichino che si muove), ogni copia è una scena sua.
/// </summary>
public sealed class PieceLook
{
    private const string MeshNode = "Mesh";

    // Come le scene di GameScenes: un pezzo si legge una volta.
    private static readonly Dictionary<string, PieceLook> Known = [];

    private PieceLook(string scene)
    {
        Scene = scene;
        var root = GameScenes.Instantiate<Node3D>(scene);
        var source = root.GetNodeOrNull<MeshInstance3D>(MeshNode);
        if (source is not null && root.FindChildren("*", nameof(Node3D), true, false).Count == 1 && source.Transform == Transform3D.Identity && root.Transform == Transform3D.Identity)
        {
            Mesh = WithMaterials(source);
            MaterialOverride = source.MaterialOverride;
            ExtraCullMargin = source.ExtraCullMargin;
        }

        root.Free();
    }

    /// <summary>La scena, del modello o dell'aspetto.</summary>
    public string Scene { get; }

    /// <summary>La mesh delle copie, o <c>null</c> se ogni copia è una scena sua.</summary>
    public Mesh? Mesh { get; }

    public Material? MaterialOverride { get; }

    /// <summary>Di quanto il movimento (il vento) esce dal riquadro della mesh, in metri.</summary>
    public float ExtraCullMargin { get; }

    /// <summary>Come si disegna il pezzo, o <c>null</c> se non si vede: un limite.</summary>
    public static PieceLook? Of(PieceDef piece) => piece switch
    {
        { Visual: { } visual } => OfScene($"res://scenes/visual/{visual}.tscn"),
        { Model: { } model } => OfScene($"res://asset/modelli/{model}.bbmodel"),
        _ => null,
    };

    public static PieceLook OfScene(string scene)
    {
        if (!Known.TryGetValue(scene, out var look))
        {
            Known[scene] = look = new PieceLook(scene);
        }

        return look;
    }

    // Una MultiMesh non ha i materiali per superficie della scena: si mettono sulla mesh, in una copia.
    private static Mesh WithMaterials(MeshInstance3D source)
    {
        var mesh = source.Mesh;
        for (var surface = 0; surface < source.GetSurfaceOverrideMaterialCount(); surface++)
        {
            if (source.GetSurfaceOverrideMaterial(surface) is { } material)
            {
                mesh = mesh == source.Mesh ? (Mesh)mesh.Duplicate() : mesh;
                mesh.SurfaceSetMaterial(surface, material);
            }
        }

        return mesh;
    }
}
