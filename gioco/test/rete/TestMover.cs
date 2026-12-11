using Godot;
using Sanzen.Net;

namespace Sanzen.Tests.Net;

/// <summary>
/// L'entità di prova che si muove (T-010, solo nelle prove): il segnaposto di un nemico. Sull'ospite gira
/// in tondo intorno al punto dove è nata; sul client la muove solo ciò che arriva dall'ospite.
/// </summary>
public partial class TestMover : Node3D
{
    public const string Kind = "test_mover";
    public const string PickupKind = "test_pickup";
    private const float Radius = 2f;
    private const float AngularSpeed = 1.2f;

    private Vector3 _center;
    private float _angle;
    private bool _started;

    public static Node3D Create()
    {
        var mover = new TestMover();
        mover.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.4f, Height = 0.8f }, Position = new Vector3(0, 0.4f, 0) });
        return mover;
    }

    public override void _PhysicsProcess(double delta)
    {
        if (GetNodeOrNull<ReplicatedBody>(ReplicatedBody.NodeName) is not { Mode: BodyMode.Source })
        {
            return;
        }

        if (!_started)
        {
            _started = true;
            _center = Position - new Vector3(Radius, 0, 0);
        }

        _angle += AngularSpeed * (float)delta;
        Position = _center + new Vector3(Mathf.Cos(_angle) * Radius, 0, Mathf.Sin(_angle) * Radius);
        Rotation = new Vector3(0, -_angle, 0);
    }

    /// <summary>L'oggetto di prova a terra (solo nelle prove): fermo, si raccoglie.</summary>
    public static Node3D CreatePickup()
    {
        var pickup = new Node3D();
        pickup.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.3f, 0.3f, 0.3f) }, Position = new Vector3(0, 0.15f, 0) });
        return pickup;
    }
}
