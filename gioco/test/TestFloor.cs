using Godot;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>Un pavimento per le prove che portano il personaggio lontano dalla scena: senza, da SNZ-110, cadrebbe.</summary>
public static class TestFloor
{
    /// <summary>40 × 40 m a quota zero attorno a <paramref name="center"/>, figlio di <paramref name="scene"/>; ferma solo la camera e i piedi, come in ogni luogo.</summary>
    public static void Add(Node scene, Vector3 center)
    {
        var floor = new StaticBody3D { CollisionLayer = ThirdPersonCamera.CameraLayer, Position = center + (Vector3.Down * 0.5f) };
        floor.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(40f, 1f, 40f) } });
        scene.AddChild(floor);
    }
}
