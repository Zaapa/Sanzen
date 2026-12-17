using Godot;
using Sanzen.Boot;

namespace Sanzen.World;

/// <summary>
/// La parte della grafica (<see cref="GraphicsOptions"/>, SNZ-96) che sta in un luogo: fin dove disegna la camera, la
/// nebbia che copre il taglio e le ombre del sole. La scena del luogo ha i valori di Alta (ARCHITETTURA §7.6); questo
/// nodo li cambia subito a ogni scelta, anche col gioco in pausa.
/// </summary>
public partial class LocationGraphics : Node
{
    [Export]
    public NodePath CameraPath { get; set; } = new();

    [Export]
    public NodePath EnvironmentPath { get; set; } = new();

    [Export]
    public NodePath SunPath { get; set; } = new();

    public Camera3D Camera => GetNode<Camera3D>(CameraPath);

    public Environment Environment => GetNode<WorldEnvironment>(EnvironmentPath).Environment;

    public DirectionalLight3D Sun => GetNode<DirectionalLight3D>(SunPath);

    /// <summary>Se il luogo è del dungeon: lì la distanza è la più corta fra quella scelta e quella del dungeon (SNZ-266). Lo dice chi cambia luogo, prima di <see cref="Apply"/>.</summary>
    public bool InDungeon { get; set; }

    public override void _Ready()
    {
        GraphicsOptions.Changed += Apply;
        Apply();
    }

    public override void _ExitTree() => GraphicsOptions.Changed -= Apply;

    /// <summary>Rimette in uso la grafica scelta; serve a chi cambia l'ambiente del luogo.</summary>
    public void Apply()
    {
        if (GraphicsOptions.Data is not { } data || GraphicsOptions.Values is not { } values)
        {
            return;
        }

        var range = data.RangeOf(values.ViewDistance, InDungeon);
        Camera.Far = (float)range.CameraFar;
        Environment.FogDepthBegin = (float)range.FogBegin;
        Environment.FogDepthEnd = (float)range.FogEnd;

        var shadows = data.DetailOf(values.Shadows);
        Sun.ShadowEnabled = shadows is not null;
        if (shadows is not null)
        {
            Sun.DirectionalShadowMaxDistance = (float)shadows.SunDistance;
        }
    }
}
