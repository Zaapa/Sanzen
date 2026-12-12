using System.Numerics;

namespace Sanzen.Core.Models;

/// <summary>
/// Campiona le animazioni di un modello (ARCHITETTURA §7.4, «Le animazioni»). Fra due chiavi si interpolano i gradi,
/// come Blockbench, e solo dopo si fa la rotazione: per questo si campiona qui e non lo fa il motore.
/// </summary>
public static class PoseClips
{
    public static PoseClip Sample(BlockModel model, ModelAnimation animation)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(animation);
        var rotations = new Quaternion[]?[model.Bones.Count];
        var positions = new Vector3[]?[model.Bones.Count];
        var times = Enumerable.Range(0, PoseClip.FrameCount(animation.Length)).Select(frame => PoseClip.TimeOf(frame, animation.Length)).ToArray();
        foreach (var track in animation.Tracks)
        {
            if (track.Channel == ModelChannel.Position)
            {
                positions[track.Bone] = [.. times.Select(time => track.At(time) * ModelPoses.MetersPerUnit)];
                continue;
            }

            // I gradi della chiave si sommano a quelli del gruppo, come fa Blockbench.
            var rest = model.Bones[track.Bone].Rotation;
            var fromRest = Quaternion.Conjugate(ModelPoses.RotationOf(rest));
            rotations[track.Bone] = [.. times.Select(time => Quaternion.Normalize(fromRest * ModelPoses.RotationOf(rest + track.At(time))))];
        }

        return new PoseClip(animation.Name, animation.Length, animation.Loop == ModelLoop.Loop, rotations, positions);
    }
}
