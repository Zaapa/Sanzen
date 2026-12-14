using System.Numerics;

namespace Sanzen.Core.Models;

/// <summary>Una rotazione seguita da uno spostamento, in metri.</summary>
public readonly record struct ModelPose(Quaternion Rotation, Vector3 Position)
{
    public static ModelPose Identity => new(Quaternion.Identity, Vector3.Zero);

    public Vector3 Apply(Vector3 point) => Vector3.Transform(point, Rotation) + Position;

    /// <summary>La posa di <paramref name="child"/>, data rispetto a questa, nello spazio di questa.</summary>
    public ModelPose Compose(ModelPose child) => new(Rotation * child.Rotation, Apply(child.Position));

    /// <summary>Quella che la disfa.</summary>
    public ModelPose Inverse()
    {
        var back = Quaternion.Conjugate(Rotation);
        return new(back, Vector3.Transform(-Position, back));
    }
}
