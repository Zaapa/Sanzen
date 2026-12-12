using System.Numerics;

namespace Sanzen.Core.Models;

/// <summary>
/// Le giunture pesate (ARCHITETTURA §7.4): un cubo <c>giunto_*</c> sta nell'osso figlio e si piega fra
/// questo e suo padre lungo la propria Y locale. L'estremità del figlio è quella dalla parte dei cubi
/// normali del suo osso.
/// </summary>
public static class ModelJoints
{
    /// <summary>Le fette uguali di un giunto lungo l'asse: un anello di vertici in più delle fette.</summary>
    public const int Slices = 4;

    private const string NamePrefix = "giunto_";

    // In unità: più vicino di così al centro del giunto, il lato del figlio non si capisce.
    private const float MinChildOffset = 0.5f;

    // Le rotazioni lasciano qualche milionesimo di unità.
    private const float Tolerance = 1e-4f;

    public static bool IsJoint(ModelCube cube)
    {
        ArgumentNullException.ThrowIfNull(cube);
        return cube.Name.StartsWith(NamePrefix, StringComparison.Ordinal);
    }

    /// <summary>Perché il giunto non si può piegare, o <c>null</c> se va bene.</summary>
    public static string? Problem(IReadOnlyList<ModelBone> bones, IReadOnlyList<ModelCube> cubes, ModelCube joint)
    {
        ArgumentNullException.ThrowIfNull(bones);
        ArgumentNullException.ThrowIfNull(joint);
        var bone = bones[joint.Bone];
        if (bone.Parent < 0)
        {
            return $"giunto nell'osso «{bone.Name}», che non ha un padre a cui legarlo";
        }

        return ChildOffset(cubes, joint) switch
        {
            null => $"giunto nell'osso «{bone.Name}», che non ha altri cubi: non si sa quale estremità lo segue",
            { } offset when Math.Abs(offset) < MinChildOffset - Tolerance =>
                $"il centro dei cubi dell'osso «{bone.Name}» sta a meno di mezza unità dal centro del giunto: non si sa quale estremità lo segue",
            _ => null,
        };
    }

    /// <summary>
    /// Dove sta, sull'asse del giunto e dal suo centro, il centro del riquadro dei cubi normali dello stesso
    /// osso: positivo verso l'alto del cubo, in unità; <c>null</c> se non ce ne sono.
    /// </summary>
    public static float? ChildOffset(IReadOnlyList<ModelCube> cubes, ModelCube joint)
    {
        ArgumentNullException.ThrowIfNull(cubes);
        ArgumentNullException.ThrowIfNull(joint);
        var corners = cubes.Where(cube => cube.Bone == joint.Bone && !IsJoint(cube)).SelectMany(Corners).ToList();
        if (corners.Count == 0)
        {
            return null;
        }

        var childCenter = (corners.Aggregate(Vector3.Min) + corners.Aggregate(Vector3.Max)) / 2;
        var axis = Vector3.Transform(Vector3.UnitY, ModelPoses.RotationOf(joint.Rotation));
        return Vector3.Dot(childCenter - InBone(joint, (joint.From + joint.To) / 2), axis);
    }

    private static IEnumerable<Vector3> Corners(ModelCube cube) =>
        from x in new[] { cube.From.X, cube.To.X }
        from y in new[] { cube.From.Y, cube.To.Y }
        from z in new[] { cube.From.Z, cube.To.Z }
        select InBone(cube, new Vector3(x, y, z));

    // Un punto del cubo dopo la rotazione del cubo e prima di quella dell'osso, nelle unità del file.
    private static Vector3 InBone(ModelCube cube, Vector3 point) =>
        cube.Origin + Vector3.Transform(point - cube.Origin, ModelPoses.RotationOf(cube.Rotation));
}
