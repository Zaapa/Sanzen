using Godot;

namespace Sanzen.Gameplay;

/// <summary>
/// Una capsula in piedi che si può abbassare (SNZ-112), coi piedi dove sono: quella che urta e quella che si colpisce. La
/// misura di chi sta in piedi è quella della scena, dove la forma è di ogni copia (<c>resource_local_to_scene</c>).
/// </summary>
public sealed class LowerableCapsule
{
    private readonly CollisionShape3D _node;
    private readonly CapsuleShape3D _capsule;
    private readonly float _height;
    private readonly Vector3 _position;
    private float _by;

    public LowerableCapsule(CollisionShape3D node)
    {
        _node = node;
        _capsule = (CapsuleShape3D)node.Shape;
        (_height, _position) = (_capsule.Height, node.Position);
    }

    public float Radius => _capsule.Radius;

    public float Height => _height - _by;

    /// <summary>La capsula è più bassa di <paramref name="by"/> metri di com'è nella scena.</summary>
    public void Lower(float by)
    {
        if (by == _by)
        {
            return;
        }

        _by = by;
        _capsule.Height = _height - by;
        _node.Position = _position + (Vector3.Down * (by / 2f));
    }
}
