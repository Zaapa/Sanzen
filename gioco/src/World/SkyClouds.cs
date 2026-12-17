using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Graphics;

namespace Sanzen.World;

/// <summary>
/// Le nuvole a voxel dei luoghi all'aperto (SNZ-271): i cubi di <see cref="CloudField"/> in un <c>MultiMesh</c> solo, senza ombra, che lo
/// shader <c>materiali/nuvola_voxel.tres</c> muove col vento. Le forme si fanno una volta; i colori e di quanto il vento le ha portate li
/// dà <see cref="DayLight"/> dall'ora di gioco, che è di tutti; al chiuso, dove il sole non c'è, il nodo è spento e non costa niente.
/// </summary>
public partial class SkyClouds : MultiMeshInstance3D
{
    public const string ScenePath = "res://scenes/world/nuvole.tscn";

    private static readonly StringName LightName = "luce";
    private static readonly StringName ShadeName = "ombra";
    private static readonly StringName WindName = "vento";
    private static readonly StringName ShiftName = "spostamento";
    private static readonly StringName RadiusName = "raggio";
    private static readonly StringName FarName = "lontano";

    private CloudSettings? _shaped;
    private ShaderMaterial _material = null!;

    public override void _Ready()
    {
        // Le copie della scena non si dividono i cubi né i colori.
        _material = (ShaderMaterial)MaterialOverride.Duplicate();
        MaterialOverride = _material;
        Multimesh = new MultiMesh { Mesh = Multimesh.Mesh, TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseCustomData = true };
        GraphicsOptions.Changed += Reach;
        Reach();
    }

    public override void _ExitTree() => GraphicsOptions.Changed -= Reach;

    /// <summary>Fa le nuvole di <paramref name="settings"/>; con le stesse di prima non rifà niente.</summary>
    public void Shape(CloudSettings settings)
    {
        if (ReferenceEquals(settings, _shaped))
        {
            return;
        }

        _shaped = settings;
        var cubes = CloudField.Build(settings);
        var size = (float)settings.VoxelSize;
        Multimesh.InstanceCount = cubes.Count;
        for (var index = 0; index < cubes.Count; index++)
        {
            var cube = cubes[index];
            Multimesh.SetInstanceTransform(index, new Transform3D(Basis.Identity.Scaled(Vector3.One * size), new Vector3(cube.X, cube.Y, cube.Z)));
            Multimesh.SetInstanceCustomData(index, new Color(cube.CloudX, cube.CloudZ, 0f, 0f));
        }

        var (radius, wind) = ((float)settings.VoxelRadius, settings.Wind);
        _material.SetShaderParameter(WindName, new Vector2(wind.X, wind.Y));
        _material.SetShaderParameter(RadiusName, radius);

        // Lo shader le sposta per tutto il campo: il motore non deve scartarle guardando dov'erano all'inizio.
        var top = (float)settings.VoxelHeightMax + ((CloudField.MaxLayers + 1) * size);
        CustomAabb = new Aabb(new Vector3(-radius - (8 * size), 0f, -radius - (8 * size)), new Vector3((2 * radius) + (16 * size), top, (2 * radius) + (16 * size)));
    }

    /// <summary>I colori dell'ora: chiari dove le prende la luce, scuri in ombra. Non crea memoria.</summary>
    public void Paint(Color light, Color shade)
    {
        _material.SetShaderParameter(LightName, light);
        _material.SetShaderParameter(ShadeName, shade);
    }

    /// <summary>Di quanti metri il vento le ha portate, da <see cref="CloudSettings.VoxelShift"/>. Non crea memoria.</summary>
    public void Carry(float metres) => _material.SetShaderParameter(ShiftName, metres);

    // Le nuvole spariscono prima del taglio della camera della grafica scelta, invece di sparire a metà.
    private void Reach()
    {
        if (GraphicsOptions.Data is { } data && GraphicsOptions.Values is { } values)
        {
            _material.SetShaderParameter(FarName, (float)data.RangeOf(values.ViewDistance).CameraFar);
        }
    }
}
