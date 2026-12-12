using System.Numerics;

namespace Sanzen.Core.Models;

/// <summary>
/// Lo scheletro su cui si fa la posa: nomi, padri (−1 per una radice, e sempre prima dei figli) e pose di riposo
/// rispetto al padre, in metri.
/// </summary>
public sealed record PoseRig(IReadOnlyList<string> Names, IReadOnlyList<int> Parents, IReadOnlyList<ModelPose> Rests)
{
    public static PoseRig Of(BlockModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        return new PoseRig(
            [.. model.Bones.Select(bone => bone.Name)],
            [.. model.Bones.Select(bone => bone.Parent)],
            [.. Enumerable.Range(0, model.Bones.Count).Select(bone => ModelPoses.BoneRest(model, bone))]);
    }

    /// <summary>L'indice dell'osso, −1 se non c'è.</summary>
    public int Find(string name)
    {
        for (var bone = 0; bone < Names.Count; bone++)
        {
            if (Names[bone] == name)
            {
                return bone;
            }
        }

        return -1;
    }

    /// <summary>
    /// Le pose delle ossa nello spazio del modello, scritte in <paramref name="posed"/>, dagli scarti dal riposo.
    /// </summary>
    public void Pose(IReadOnlyList<Quaternion> rotations, IReadOnlyList<Vector3> positions, ModelPose[] posed)
    {
        ArgumentNullException.ThrowIfNull(rotations);
        ArgumentNullException.ThrowIfNull(positions);
        ArgumentNullException.ThrowIfNull(posed);
        for (var bone = 0; bone < Rests.Count; bone++)
        {
            var rest = Rests[bone];
            var local = new ModelPose(rest.Rotation * rotations[bone], rest.Position + positions[bone]);
            posed[bone] = Parents[bone] < 0 ? local : posed[Parents[bone]].Compose(local);
        }
    }

    /// <summary>
    /// I vertici diversi che seguono solo l'osso <paramref name="bone"/>, nel suo spazio. Vertici, ossa e pesi sono
    /// quelli della mesh a riposo, 4 ossa per vertice.
    /// </summary>
    public IReadOnlyList<Vector3> PointsOf(int bone, IReadOnlyList<Vector3> vertices, IReadOnlyList<int> bones, IReadOnlyList<float> weights)
    {
        ArgumentNullException.ThrowIfNull(vertices);
        ArgumentNullException.ThrowIfNull(bones);
        ArgumentNullException.ThrowIfNull(weights);
        var rest = ModelPose.Identity;
        for (var current = bone; current >= 0; current = Parents[current])
        {
            rest = Rests[current].Compose(rest);
        }

        var toBone = Quaternion.Conjugate(rest.Rotation);
        return [.. Enumerable.Range(0, vertices.Count)
            .Where(vertex => Enumerable.Range(vertex * 4, 4).Any(slot => bones[slot] == bone && weights[slot] > 0.99f))
            .Select(vertex => Vector3.Transform(vertices[vertex] - rest.Position, toBone)).Distinct()];
    }
}
