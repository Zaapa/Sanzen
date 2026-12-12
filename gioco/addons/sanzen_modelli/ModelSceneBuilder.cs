#if TOOLS
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Core.Models;

namespace Sanzen.Addons.Modelli;

/// <summary>
/// Traduce un modello letto da Core nella scena di ARCHITETTURA §7.4 («La scena prodotta»): con lo
/// scheletro se ha più di un osso, statica se ne ha uno. Nessuna regola di geometria qui.
/// </summary>
public static class ModelSceneBuilder
{
    /// <param name="model">Il modello.</param>
    /// <param name="textures">Le texture, nell'ordine di <see cref="BlockModel.Textures"/>.</param>
    public static Node3D Build(BlockModel model, IReadOnlyList<Texture2D> textures)
    {
        var root = new Node3D { Name = model.FileName.GetBaseName() };
        var mesh = new MeshInstance3D { Name = "Mesh", Mesh = BuildMesh(model, textures) };
        if (model.HasSkeleton)
        {
            var skeleton = BuildSkeleton(model);
            AddOwned(root, root, skeleton);
            AddOwned(root, skeleton, mesh);
            mesh.Skin = skeleton.CreateSkinFromRestTransforms();
            mesh.Skeleton = new NodePath("..");
            AddSocketsOnBones(root, skeleton, model);
            if (model.Animations.Count > 0)
            {
                AddAnimations(root, model);
            }
        }
        else
        {
            AddOwned(root, root, mesh);
            foreach (var locator in model.Locators)
            {
                AddSocket(root, root, locator, ModelPoses.BoneInModel(model, locator.Bone).Compose(ModelPoses.LocatorInBone(model, locator)));
            }
        }

        return root;
    }

    private static Skeleton3D BuildSkeleton(BlockModel model)
    {
        var skeleton = new Skeleton3D { Name = "Skeleton3D" };
        for (var index = 0; index < model.Bones.Count; index++)
        {
            skeleton.AddBone(model.Bones[index].Name);
            if (model.Bones[index].Parent >= 0)
            {
                skeleton.SetBoneParent(index, model.Bones[index].Parent);
            }

            skeleton.SetBoneRest(index, ToTransform(ModelPoses.BoneRest(model, index)));
        }

        skeleton.ResetBonePoses();
        return skeleton;
    }

    private static void AddSocketsOnBones(Node3D root, Skeleton3D skeleton, BlockModel model)
    {
        foreach (var sockets in model.Locators.GroupBy(locator => locator.Bone))
        {
            var bone = model.Bones[sockets.Key].Name;
            var attachment = new BoneAttachment3D { Name = $"Attach_{bone}" };
            AddOwned(root, skeleton, attachment);
            attachment.BoneName = bone;
            attachment.Transform = ToTransform(ModelPoses.BoneInModel(model, sockets.Key));
            foreach (var locator in sockets)
            {
                AddSocket(root, attachment, locator, ModelPoses.LocatorInBone(model, locator));
            }
        }
    }

    private static void AddSocket(Node3D root, Node3D parent, ModelLocator locator, ModelPose pose)
    {
        var marker = new Marker3D { Name = locator.Name, Transform = ToTransform(pose) };
        AddOwned(root, parent, marker);
        marker.UniqueNameInOwner = true;
    }

    // Un AnimationPlayer con la libreria senza nome: ogni animazione si chiama come nel file. Le tracce portano la posa
    // intera dell'osso, riposo compreso, come le vuole Skeleton3D.
    private static void AddAnimations(Node3D root, BlockModel model)
    {
        var library = new AnimationLibrary();
        foreach (var source in model.Animations)
        {
            var clip = PoseClips.Sample(model, source);
            var animation = new Animation
            {
                Length = clip.Length,
                LoopMode = clip.Loops ? Animation.LoopModeEnum.Linear : Animation.LoopModeEnum.None,
                Step = 1f / PoseClip.FramesPerSecond,
            };
            for (var bone = 0; bone < model.Bones.Count; bone++)
            {
                var rest = ModelPoses.BoneRest(model, bone);
                if (clip.Rotations[bone] is { } rotations)
                {
                    var track = AddTrack(animation, Animation.TrackType.Rotation3D, model.Bones[bone].Name);
                    for (var frame = 0; frame < rotations.Length; frame++)
                    {
                        animation.RotationTrackInsertKey(track, PoseClip.TimeOf(frame, clip.Length), ToGodot(rest.Rotation * rotations[frame]));
                    }
                }

                if (clip.Positions[bone] is { } positions)
                {
                    var track = AddTrack(animation, Animation.TrackType.Position3D, model.Bones[bone].Name);
                    for (var frame = 0; frame < positions.Length; frame++)
                    {
                        animation.PositionTrackInsertKey(track, PoseClip.TimeOf(frame, clip.Length), ToGodot(rest.Position + positions[frame]));
                    }
                }
            }

            library.AddAnimation(clip.Name, animation);
        }

        var player = new AnimationPlayer { Name = "AnimationPlayer" };
        AddOwned(root, root, player);
        player.AddAnimationLibrary("", library);
    }

    private static int AddTrack(Animation animation, Animation.TrackType type, string bone)
    {
        var track = animation.AddTrack(type);
        animation.TrackSetPath(track, $"Skeleton3D:{bone}");
        return track;
    }

    private static ArrayMesh BuildMesh(BlockModel model, IReadOnlyList<Texture2D> textures)
    {
        var mesh = new ArrayMesh();
        foreach (var surface in ModelMeshBuilder.Build(model))
        {
            var arrays = new Godot.Collections.Array();
            arrays.Resize((int)Mesh.ArrayType.Max);
            arrays[(int)Mesh.ArrayType.Vertex] = surface.Positions.Select(ToGodot).ToArray();
            arrays[(int)Mesh.ArrayType.Normal] = surface.Normals.Select(ToGodot).ToArray();
            arrays[(int)Mesh.ArrayType.TexUV] = surface.Uvs.Select(uv => new Vector2(uv.X, uv.Y)).ToArray();
            arrays[(int)Mesh.ArrayType.Index] = surface.Indices.ToArray();
            if (model.HasSkeleton)
            {
                arrays[(int)Mesh.ArrayType.Bones] = surface.Bones.ToArray();
                arrays[(int)Mesh.ArrayType.Weights] = surface.Weights.ToArray();
            }

            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
            var index = mesh.GetSurfaceCount() - 1;
            mesh.SurfaceSetName(index, model.Textures[surface.Texture].FileName.GetBaseName());
            mesh.SurfaceSetMaterial(index, BuildMaterial(model, model.Textures[surface.Texture], textures[surface.Texture]));
        }

        return mesh;
    }

    private static StandardMaterial3D BuildMaterial(BlockModel model, ModelTexture texture, Texture2D image)
    {
        var material = new StandardMaterial3D
        {
            AlbedoTexture = image,
            TextureFilter = model.IsEnvironment
                ? BaseMaterial3D.TextureFilterEnum.NearestWithMipmaps
                : BaseMaterial3D.TextureFilterEnum.Nearest,
            Transparency = BaseMaterial3D.TransparencyEnum.AlphaScissor,
        };
        if (texture.IsEmissive)
        {
            // Nero sotto la luce del luogo: si vedono i colori della texture, né più chiari al sole né più scuri al buio.
            material.AlbedoColor = Colors.Black;
            material.MetallicSpecular = 0f;
            material.EmissionEnabled = true;
            material.EmissionTexture = image;
        }

        return material;
    }

    private static void AddOwned(Node3D root, Node parent, Node child)
    {
        parent.AddChild(child);
        child.Owner = root;
    }

    private static Transform3D ToTransform(ModelPose pose) =>
        new(new Basis(ToGodot(pose.Rotation)), ToGodot(pose.Position));

    private static Quaternion ToGodot(System.Numerics.Quaternion value) => new(value.X, value.Y, value.Z, value.W);

    private static Vector3 ToGodot(System.Numerics.Vector3 value) => new(value.X, value.Y, value.Z);
}
#endif
