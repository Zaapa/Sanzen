using System.Numerics;
using System.Text.Json.Nodes;
using Sanzen.Core.Models;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Models;

/// <summary>Le animazioni dei <c>.bbmodel</c>: lettura, rifiuti, campioni e limiti di piega (ARCHITETTURA §7.4, SNZ-88).</summary>
public sealed class ModelAnimationTests
{
    public static TheoryData<string, Action<ModelSample>, string, string> Refusals => new()
    {
        { "scala", s => s.Animation("prova", 1, [2, 2, 2], channel: "scale"), "prova, braccio", "scale" },
        { "curva", s => s.Animation("prova", 1, [9, 0, 0], interpolation: "catmullrom"), "prova, braccio", "catmullrom" },
        { "bezier", s => s.Animation("prova", 1, [9, 0, 0], interpolation: "bezier"), "prova, braccio", "bezier" },
        { "espressione", s => Point(s.Animation("prova", 1, [9, 0, 0]))["x"] = "math.sin(query.anim_time)", "prova, braccio", "3 numeri" },
        { "due punti nella stessa chiave", s => Points(s.Animation("prova", 1, [9, 0, 0])).Add(new JsonObject { ["x"] = 0, ["y"] = 0, ["z"] = 0 }), "prova, braccio", "un punto solo" },
        { "senza nome", s => { s.Animation("prova", 1, [9, 0, 0]); Animation(s).Remove("name"); }, "animations[0]", "nome" },
        { "nome che la libreria non ammette", s => s.Animation("corsa/veloce", 1, [9, 0, 0]), "corsa/veloce", "nome" },
        { "nome ripetuto", s => { s.Animation("prova", 1, [9, 0, 0]); s.Animation("prova", 1, [5, 0, 0]); }, "prova", "ripetuto" },
        { "durata zero", s => { s.Animation("prova", 1, [9, 0, 0]); Animation(s)["length"] = 0; }, "prova", "length" },
        { "durata senza senso", s => { s.Animation("prova", 1, [9, 0, 0]); Animation(s)["length"] = 1e30; }, "prova", "length" },
        { "fine sconosciuta", s => { s.Animation("prova", 1, [9, 0, 0]); Animation(s)["loop"] = "pingpong"; }, "prova", "pingpong" },
        { "rotazione globale", s => { s.Animation("prova", 1, [9, 0, 0]); Animation(s)["animators"]!["u1"]!["rotation_global"] = true; }, "prova, braccio", "rotation_global" },
        {
            "gruppo che non c'è",
            s =>
            {
                s.Animation("prova", 1, [9, 0, 0]);
                var animators = Animation(s)["animators"]!.AsObject();
                animators["u99"] = animators["u1"]!.DeepClone();
                animators.Remove("u1");
            },
            "prova, braccio", "gruppo"
        },
    };

    [Fact]
    public void Read_BaseAnimations_HaveTheirNamesLengthsAndEnds()
    {
        var animations = ReadAnimations().Animations;

        Assert.Equal(
            [("attack", 0.8f, ModelLoop.Once), ("attack_2", 0.8f, ModelLoop.Once), ("attack_3", 28f / 30f, ModelLoop.Once), ("attack_draw", 0.8f, ModelLoop.Once), ("bow_draw", 0.8f, ModelLoop.Hold), ("bow_hold", 2.4f, ModelLoop.Loop), ("bow_nock", 0.6f, ModelLoop.Hold), ("bow_ready", 0.8f, ModelLoop.Hold), ("bow_release", 0.7f, ModelLoop.Hold), ("crouch_idle", 2.4f, ModelLoop.Loop), ("crouch_walk", 0.8f, ModelLoop.Loop), ("dash", 0.4f, ModelLoop.Hold), ("dash_back", 0.4f, ModelLoop.Hold), ("death", 1.2f, ModelLoop.Hold), ("draw_back", 20f / 30f, ModelLoop.Hold), ("draw_hip_back", 20f / 30f, ModelLoop.Hold), ("guard", 1.2f, ModelLoop.Loop), ("idle", 2.4f, ModelLoop.Loop),
                ("jab_left", 13f / 30f, ModelLoop.Once), ("jab_right", 13f / 30f, ModelLoop.Once), ("jump", 0.8f, ModelLoop.Hold), ("ko_crawl", 1.6f, ModelLoop.Loop), ("ko_fall", 1.1f, ModelLoop.Hold), ("ko_idle", 1.2f, ModelLoop.Loop), ("ko_rise", 1.6f, ModelLoop.Hold),
                ("land", 0.4f, ModelLoop.Hold), ("leap", 0.8f, ModelLoop.Hold), ("leap_guard", 1.0f, ModelLoop.Hold), ("map_draw", 20f / 30f, ModelLoop.Hold), ("map_hold", 2.4f, ModelLoop.Loop), ("map_stow", 20f / 30f, ModelLoop.Hold), ("revive", 1.2f, ModelLoop.Loop), ("run", 0.8f, ModelLoop.Loop), ("shield_block", 0.4f, ModelLoop.Hold), ("shield_hold", 1.2f, ModelLoop.Loop), ("shield_lower", 8f / 30f, ModelLoop.Hold), ("shield_parry", 0.3f, ModelLoop.Hold), ("shield_raise", 4f / 30f, ModelLoop.Hold), ("slide", 0.8f, ModelLoop.Hold), ("walk", 0.8f, ModelLoop.Loop), ("walk_left", 0.8f, ModelLoop.Loop), ("walk_right", 0.8f, ModelLoop.Loop), ("whirlwind", 1.0f, ModelLoop.Hold)],
            animations.Select(animation => (animation.Name, MathF.Round(animation.Length * 30f) / 30f, animation.Loop)).OrderBy(animation => animation.Name, StringComparer.Ordinal));
        Assert.Empty(BlockModelReaderTests.ReadBase().Animations);
    }

    // I valori scritti nel file da Blockbench, letti a mano: a una chiave, fra due chiavi e all'ultimo istante.
    [Theory]
    [InlineData("upper_arm_r", 0f, 53.54f, 6.53f, 45.65f)]
    [InlineData("upper_arm_r", 0.1f, 46.25f, -1.34f, 46.89f)]
    [InlineData("forearm_r", 4f / 30f, 14.45f, 0f, 0f)]
    [InlineData("thigh_l", 1f / 30f, 23.475f, 2.25f, -0.065f)]
    public void Sample_JabRight_IsThePoseWrittenInTheFile(string bone, float time, float x, float y, float z)
    {
        var model = ReadAnimations();
        var clip = PoseClips.Sample(model, model.Animations.Single(animation => animation.Name == "jab_right"));

        var arm = clip.Rotation(Bone(model, bone), time);

        Assert.NotNull(arm);
        Assert.True(Degrees(arm.Value, ModelPoses.RotationOf(new Vector3(x, y, z))) < 0.05f, $"a {time} s {bone} è a {arm}");
    }

    [Fact]
    public void Sample_BetweenTwoKeys_InterpolatesTheDegreesAndAddsThemToTheRest()
    {
        var sample = Two([0, 30, 0]);
        sample.Animation("prova", 1, [90, 60, 0]);
        sample.Animation("scatto", 1, [90, 0, 0], interpolation: "step");
        sample.Animation("sposta", 1, [16, 0, -8], channel: "position");
        var model = Read(sample);
        var clips = model.Animations.Select(animation => PoseClips.Sample(model, animation)).ToList();

        Assert.Equal(31, clips[0].Rotations[1]!.Length);
        var half = ModelPoses.RotationOf(new Vector3(0, 30, 0)) * clips[0].Rotation(1, 0.5f)!.Value;
        Assert.True(Degrees(half, ModelPoses.RotationOf(new Vector3(45, 60, 0))) < 0.05f, $"a metà è {half}");
        Assert.True(Degrees(clips[1].Rotation(1, 0.9f)!.Value, Quaternion.Identity) < 0.05f);
        Assert.Equal(new Vector3(0.5f, 0, -0.25f), clips[2].Position(1, 0.5f));
        Assert.Null(clips[2].Rotation(1, 0.5f));
    }

    [Theory]
    [MemberData(nameof(Refusals), DisableDiscoveryEnumeration = true)]
    public void Read_WhatTheGameCannotPlay_IsAnErrorWithAnimationAndBone(string what, Action<ModelSample> spoil, string element, string reason)
    {
        var sample = Two();
        spoil(sample);

        var result = BlockModelReader.Read(ModelSample.FileName, sample.ToString());

        Assert.False(result.IsSuccess, what);
        var error = Assert.IsType<ModelError>(Assert.Single(result.Errors));
        Assert.Equal(element, error.Element);
        Assert.Contains(reason, error.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void Read_AnimationsWithoutASkeleton_AreAnError()
    {
        var sample = ModelSample.Valid();
        sample.Animation("prova", 0, [9, 0, 0]);

        var error = Assert.Single(BlockModelReader.Read(ModelSample.FileName, sample.ToString()).Errors);

        Assert.Equal("animations", Assert.IsType<ModelError>(error).Element);
    }

    // Di ogni modello del gioco, a ogni campione.
    [Fact]
    public void EveryAnimation_StaysWithinTheBendLimits()
    {
        var checkedSamples = 0;
        foreach (var path in Directory.GetFiles(RepositoryPaths.Models, "*.bbmodel"))
        {
            var model = BlockModelReader.Read(Path.GetFileName(path), File.ReadAllText(path)).Value;
            foreach (var clip in model.Animations.Select(animation => PoseClips.Sample(model, animation)))
            {
                foreach (var (bone, rotations) in model.Bones.Zip(clip.Rotations).Where(pair => pair.First.Parent >= 0 && pair.Second is not null))
                {
                    Assert.All(rotations!, rotation => Assert.True(
                        BendLimits.Angle(rotation) <= BendLimits.Of(bone.Name, clip.Name) + 0.01f,
                        $"{Path.GetFileName(path)}: {clip.Name}, {bone.Name}: {BendLimits.Angle(rotation)}°"));
                    checkedSamples += rotations!.Length;
                }
            }
        }

        Assert.True(checkedSamples > 1000, $"guardati solo {checkedSamples} campioni");
        Assert.Equal((90f, 60f, 60f, 30f, 15f), (BendLimits.Of("shin_l"), BendLimits.Of("hand_l"), BendLimits.Of("hand_r"), BendLimits.Of("head"), BendLimits.Of("torso")));
    }

    [Fact]
    public void Of_ABowClip_AllowsTheArmsTheHeadAndTheTorsoMore()
    {
        Assert.Equal((150f, 90f, 150f, 60f, 30f, 60f), (BendLimits.Of("forearm_l", "bow_hold"), BendLimits.Of("forearm_l", "walk"), BendLimits.Of("upper_arm_r", "bow_ready"), BendLimits.Of("head", "bow_ready"), BendLimits.Of("torso", "bow_ready"), BendLimits.Of("hand_l", "bow_ready")));
    }

    internal static BlockModel ReadAnimations()
    {
        var read = BlockModelReader.Read("base_animazioni.bbmodel", File.ReadAllText(Path.Combine(RepositoryPaths.Models, "base_animazioni.bbmodel")));
        Assert.True(read.IsSuccess, string.Join('\n', read.Errors));
        return read.Value;
    }

    internal static float Degrees(Quaternion a, Quaternion b) => BendLimits.Angle(Quaternion.Conjugate(a) * b);

    // Il modello campione con un secondo osso, «braccio» (il gruppo u1).
    private static ModelSample Two(float[]? rotation = null)
    {
        var sample = new ModelSample();
        sample.Group("braccio", [0, 4, 0], rotation, sample.Group("corpo"));
        return sample;
    }

    private static BlockModel Read(ModelSample sample)
    {
        var read = BlockModelReader.Read(ModelSample.FileName, sample.ToString());
        Assert.True(read.IsSuccess, string.Join('\n', read.Errors));
        return read.Value;
    }

    private static int Bone(BlockModel model, string name) => model.Bones.ToList().FindIndex(bone => bone.Name == name);

    private static JsonObject Animation(ModelSample sample) => sample.Root["animations"]![0]!.AsObject();

    private static JsonArray Points(JsonArray keyframes) => keyframes[1]!["data_points"]!.AsArray();

    private static JsonObject Point(JsonArray keyframes) => Points(keyframes)[0]!.AsObject();
}
