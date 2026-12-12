using System.Numerics;

namespace Sanzen.Core.Models;

/// <summary>
/// Le pose a riposo di ossa, cubi e locator (ARCHITETTURA §7.4, «Scala e assi»): 1 unità = 1/16 m,
/// nessun asse cambiato, rotazioni attorno al pivot nell'ordine x, y, z. Nel file i punti sono assoluti,
/// prima delle rotazioni degli antenati: la posizione locale è la differenza dal pivot del padre.
/// </summary>
public static class ModelPoses
{
    public const float MetersPerUnit = 1f / 16f;

    /// <summary>La posa di un osso rispetto al padre.</summary>
    public static ModelPose BoneRest(BlockModel model, int bone)
    {
        ArgumentNullException.ThrowIfNull(model);
        var current = model.Bones[bone];
        var parentOrigin = current.Parent < 0 ? Vector3.Zero : model.Bones[current.Parent].Origin;
        return Around(current.Origin, current.Rotation, parentOrigin);
    }

    /// <summary>La posa di un osso nello spazio del modello.</summary>
    public static ModelPose BoneInModel(BlockModel model, int bone)
    {
        var rest = BoneRest(model, bone);
        var parent = model.Bones[bone].Parent;
        return parent < 0 ? rest : BoneInModel(model, parent).Compose(rest);
    }

    /// <summary>La posa del pivot di un cubo nello spazio del modello.</summary>
    public static ModelPose CubeInModel(BlockModel model, ModelCube cube)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(cube);
        return BoneInModel(model, cube.Bone).Compose(Around(cube.Origin, cube.Rotation, model.Bones[cube.Bone].Origin));
    }

    /// <summary>La posa di un locator rispetto al suo osso.</summary>
    public static ModelPose LocatorInBone(BlockModel model, ModelLocator locator)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(locator);
        return Around(locator.Position, locator.Rotation, model.Bones[locator.Bone].Origin);
    }

    /// <summary>Gradi <c>[x, y, z]</c> applicati nell'ordine x, poi y, poi z (matrice Rz·Ry·Rx).</summary>
    public static Quaternion RotationOf(Vector3 degrees) =>
        Quaternion.CreateFromAxisAngle(Vector3.UnitZ, float.DegreesToRadians(degrees.Z))
        * Quaternion.CreateFromAxisAngle(Vector3.UnitY, float.DegreesToRadians(degrees.Y))
        * Quaternion.CreateFromAxisAngle(Vector3.UnitX, float.DegreesToRadians(degrees.X));

    private static ModelPose Around(Vector3 point, Vector3 rotation, Vector3 parentOrigin) =>
        new(RotationOf(rotation), (point - parentOrigin) * MetersPerUnit);
}
