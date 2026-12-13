using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Rules.Characters;

namespace Sanzen.Gameplay;

/// <summary>
/// Le pose di un modulo della faccia (SNZ-147, ARCHITETTURA §7.4 «La faccia»), lette una volta dalle sue animazioni: per ogni
/// parte e per ogni nome, dove sta ogni osso. Si mettono sulle ossa senza passare dall'<c>AnimationPlayer</c>, così cambiare faccia
/// non alloca.
/// </summary>
public sealed class FacePoses
{
    private const string PupilPrefix = "pupil";

    private FacePoses(PackedScene module, IReadOnlyDictionary<string, BonePose[]> brows, IReadOnlyDictionary<string, BonePose[]> eyes, IReadOnlyDictionary<string, BonePose[]> mouths)
    {
        Module = module;
        Brows = brows;
        Eyes = eyes;
        Mouths = mouths;
    }

    /// <summary>Il modulo da montare.</summary>
    public PackedScene Module { get; }

    public IReadOnlyDictionary<string, BonePose[]> Brows { get; }

    public IReadOnlyDictionary<string, BonePose[]> Eyes { get; }

    public IReadOnlyDictionary<string, BonePose[]> Mouths { get; }

    /// <summary>Le pose di <paramref name="module"/>; <c>null</c> se non ha lo scheletro o le animazioni.</summary>
    public static FacePoses? Read(PackedScene module)
    {
        ArgumentNullException.ThrowIfNull(module);
        var scene = module.Instantiate<Node3D>();
        FacePoses? poses = null;
        if (scene.GetNodeOrNull<Skeleton3D>("Skeleton3D") is { } skeleton && scene.GetNodeOrNull<AnimationPlayer>("AnimationPlayer") is { } player)
        {
            poses = new FacePoses(module, Part("brows_"), Part("eyes_"), Part("mouth_"));

            Dictionary<string, BonePose[]> Part(string prefix) => player.GetAnimationList()
                .Where(name => name.StartsWith(prefix, StringComparison.Ordinal))
                .ToDictionary(name => name[prefix.Length..], name => ReadPose(player.GetAnimation(name), skeleton));
        }

        scene.Free();
        return poses;
    }

    /// <summary>Le pose che i dati chiedono e questo modulo non ha.</summary>
    public IEnumerable<string> Missing(ContentDb content)
    {
        ArgumentNullException.ThrowIfNull(content);
        var expressions = content.Expressions.All;
        return expressions.Where(expression => !Brows.ContainsKey(expression.Brows)).Select(expression => $"brows_{expression.Brows}")
            .Concat(expressions.Select(expression => expression.Eyes).Append(FaceMotion.ClosedEyes).Where(eyes => !Eyes.ContainsKey(eyes)).Select(eyes => $"eyes_{eyes}"))
            .Concat(expressions.Select(expression => expression.Mouth).Concat(content.Parameters.Face.TalkMouths).Where(mouth => !Mouths.ContainsKey(mouth)).Select(mouth => $"mouth_{mouth}"))
            .Distinct();
    }

    private static BonePose[] ReadPose(Animation animation, Skeleton3D skeleton)
    {
        var poses = new SortedDictionary<int, BonePose>();
        for (var track = 0; track < animation.GetTrackCount(); track++)
        {
            string name = animation.TrackGetPath(track).GetConcatenatedSubNames();
            var bone = skeleton.FindBone(name);
            if (bone < 0)
            {
                continue;
            }

            if (!poses.TryGetValue(bone, out var pose))
            {
                var rest = skeleton.GetBoneRest(bone);
                pose = new BonePose(bone, rest.Origin, rest.Basis.GetRotationQuaternion(), name.StartsWith(PupilPrefix, StringComparison.Ordinal));
            }

            poses[bone] = animation.TrackGetType(track) switch
            {
                Animation.TrackType.Position3D => pose with { Position = animation.PositionTrackInterpolate(track, 0) },
                Animation.TrackType.Rotation3D => pose with { Rotation = animation.RotationTrackInterpolate(track, 0) },
                _ => pose,
            };
        }

        return [.. poses.Values];
    }

    /// <summary>Dove sta un osso in una posa.</summary>
    /// <param name="Bone">L'osso.</param>
    /// <param name="Position">La posizione.</param>
    /// <param name="Rotation">La rotazione.</param>
    /// <param name="IsPupil">Se è una pupilla, che si sposta con lo sguardo.</param>
    public readonly record struct BonePose(int Bone, Vector3 Position, Quaternion Rotation, bool IsPupil);
}
