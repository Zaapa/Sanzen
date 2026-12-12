using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;
using Sanzen.Core.Models;
using Sanzen.Core.Tests.Support;
using Xunit.Abstractions;

namespace Sanzen.Core.Tests.Models;

/// <summary>
/// La posa in gioco (ARCHITETTURA §7.4, SNZ-88) con le animazioni e il corpo veri e le regolazioni della scena
/// <c>character_animator.tscn</c>: i piedi a terra non scivolano, niente va sotto il pavimento, nessun osso passa i
/// limiti, il busto resta verso la mira.
/// </summary>
public sealed partial class CharacterMotionTests(ITestOutputHelper output)
{
    private const float Scale = 0.75f;
    private const float Frame = 1f / 60f;

    // In metri del gioco: più vicino di così al pavimento un punto della suola appoggia.
    private const float ContactHeight = 0.006f;

    // In fotogrammi, all'inizio e alla fine di un appoggio.
    private const int Landing = 3;

    // La velocità del giocatore (GameParameters, player.moveSpeed).
    private const float Speed = 5f;

    private static readonly BlockModel Body = BlockModelReaderTests.ReadBase();
    private static readonly PoseRig Rig = PoseRig.Of(Body);
    private static readonly (int Bone, IReadOnlyList<Vector3> Points)[] Soles =
        [.. new[] { "foot_l", "foot_r" }.Select(foot => (Rig.Find(foot), SolePoints(Rig.Find(foot))))];

    // Gradi: 0 avanti, 90 a sinistra, 180 indietro. Le otto direzioni della tastiera, e due della levetta.
    public static TheoryData<float> Ways => [0f, 45f, 90f, 135f, 180f, -135f, -90f, -45f, 20f, -160f];

    [Fact]
    public void Create_MeasuresTheStridesOfTheAnimations()
    {
        var strides = Create().Strides;

        Assert.Equal(2.81f, strides[0].X, 0.05f);
        Assert.Equal(1.41f, strides[1].Y, 0.03f);
        Assert.Equal(-1.41f, strides[2].Y, 0.03f);
    }

    [Theory]
    [MemberData(nameof(Ways))]
    public void Step_InEveryDirection_TheFeetOnTheGroundDoNotSlide(float degrees)
    {
        var slide = Slide(degrees, Speed, out var lowest, out _);

        Assert.True(slide < 0.01f, $"{degrees}°: il piede a terra scivola di {slide * 1000:0} mm per passo");
        Assert.True(lowest > -0.001f, $"{degrees}°: la suola scende a {lowest * 1000:0} mm");
    }

    // Più piano del giocatore (oggi nessuno lo fa) si usano i passi di lato del file, senza girare le gambe.
    [Theory]
    [InlineData(0f)]
    [InlineData(90f)]
    [InlineData(180f)]
    [InlineData(-90f)]
    public void Step_Slowly_UsesTheSideStepsAndDoesNotSlideEither(float degrees)
    {
        var slide = Slide(degrees, 2f, out _, out _);
        var motion = Create();
        Run(motion, 1f, degrees, 2f, () => { });

        Assert.True(slide < 0.01f, $"{degrees}° a 2 m/s: il piede a terra scivola di {slide * 1000:0} mm per passo");
        Assert.Equal(0f, motion.LegTurn, 0.01f);
    }

    [Theory]
    [MemberData(nameof(Ways))]
    public void Step_AtThePlayerSpeed_TheStepsAreNotFrantic(float degrees)
    {
        Slide(degrees, Speed, out _, out var pace);

        // La camminata in avanti ne fa 1,78; di lato, senza girare le gambe, sarebbero 3,55.
        Assert.InRange(MathF.Abs(pace), 1.5f, 2f);
        Assert.Equal(MathF.Abs(degrees) > 110f, pace < 0f);
    }

    // In gradi, positivi a sinistra: all'indietro le gambe si girano dalla parte opposta a dove si va.
    [Theory]
    [InlineData(0f, 0f, 0f)]
    [InlineData(45f, 45f, 34f)]
    [InlineData(90f, 90f, 60f)]
    [InlineData(135f, -45f, -34f)]
    [InlineData(180f, 0f, 0f)]
    [InlineData(-135f, 45f, 34f)]
    [InlineData(-90f, -90f, -60f)]
    [InlineData(-45f, -45f, -34f)]
    public void Step_InEveryDirection_ThePelvisFollowsTheLegsAndTheHeadTheAim(float degrees, float legs, float pelvis)
    {
        var motion = Create();
        Run(motion, 1f, degrees, Speed, () => { });

        var turns = Turns(motion);
        Assert.Equal(legs, turns.LeftThigh, 2f);
        Assert.Equal(legs, turns.RightThigh, 2f);
        Assert.Equal(pelvis, turns.Pelvis, 2f);

        // Il busto disfa 15° del giro e la testa altri 30°: solo di lato la testa non torna del tutto sulla mira.
        Assert.True(MathF.Abs(turns.Torso) < MathF.Abs(pelvis) - 12f || pelvis == 0f, $"il busto è girato di {turns.Torso}°");
        Assert.True(MathF.Abs(turns.Head) < (MathF.Abs(degrees) == 90f ? 17f : 3f), $"la testa è girata di {turns.Head}°");
    }

    // Anche mentre si cambia direzione: bacino e cosce girano insieme, dalla stessa parte, e all'anca la torsione è poca.
    [Fact]
    public void Step_ChangingDirection_ThePelvisNeverLeavesTheLegs()
    {
        var motion = Create();
        foreach (var degrees in new[] { 0f, 90f, 135f, 90f, -90f, 180f, 45f, -135f, -90f, 0f })
        {
            Run(motion, 0.5f, degrees, Speed, () =>
            {
                var turns = Turns(motion);
                var twist = turns.LeftThigh - turns.Pelvis;
                Assert.True(MathF.Abs(twist) < 32f, $"verso {degrees}° fra bacino ({turns.Pelvis}°) e cosce ({turns.LeftThigh}°) ci sono {twist}°");
                Assert.True(turns.LeftThigh * turns.Pelvis > -4f, $"verso {degrees}° il bacino ({turns.Pelvis}°) gira al contrario delle cosce ({turns.LeftThigh}°)");
            });
        }
    }

    // Ogni cambio di direzione, partenza, fermata, colpo e morte, a ogni fotogramma.
    [Fact]
    public void Step_WhateverHappens_EveryBoneStaysWithinItsLimit()
    {
        var motion = Create();
        var most = new float[Rig.Names.Count];
        var random = new Random(88);
        for (var change = 0; change < 400; change++)
        {
            if (change % 3 == 0)
            {
                motion.PlayAttack();
            }

            motion.IsDead = change % 10 == 9;
            var speed = (change % 4) switch { 0 => 0f, 1 => 2f, _ => Speed };
            Run(motion, random.NextSingle() * 0.7f, (random.Next(8) * 45f) + (change % 2 * random.NextSingle() * 45f), speed, () =>
            {
                for (var bone = 0; bone < most.Length; bone++)
                {
                    most[bone] = Math.Max(most[bone], BendLimits.Angle(motion.Rotations[bone]));
                }

                Assert.True(Lowest(Posed(motion)) > -0.001f, "una suola è sotto il pavimento");
            });
        }

        output.WriteLine(string.Join(", ", Rig.Names.Zip(most, (name, angle) => $"{name} {angle:0}°")));
        for (var bone = 1; bone < most.Length; bone++)
        {
            Assert.True(most[bone] <= BendLimits.Of(Rig.Names[bone]) + 0.05f, $"{Rig.Names[bone]} arriva a {most[bone]}°");
            Assert.True(most[bone] > 0f || Rig.Names[bone].StartsWith("hand", StringComparison.Ordinal), $"{Rig.Names[bone]} non si muove mai");
        }
    }

    [Fact]
    public void Step_ChangingDirection_NothingJumps()
    {
        var motion = Create();
        var before = motion.Rotations.ToArray();
        foreach (var degrees in new[] { 0f, 90f, 135f, -90f, 180f, 45f, -135f, 90f, -90f })
        {
            Run(motion, 0.5f, degrees, Speed, () =>
            {
                for (var bone = 0; bone < before.Length; bone++)
                {
                    var step = ModelAnimationTests.Degrees(before[bone], motion.Rotations[bone]);
                    Assert.True(step < 40f, $"verso {degrees}° {Rig.Names[bone]} salta di {step}° in un fotogramma");
                    before[bone] = motion.Rotations[bone];
                }
            });
        }
    }

    [Fact]
    public void PlayAttack_MovesTheArmAndLeavesTheLegsWalking()
    {
        CharacterMotion walking = Create(), hitting = Create();
        foreach (var motion in new[] { walking, hitting })
        {
            Run(motion, 1f, 0f, Speed, () => { });
        }

        hitting.PlayAttack();
        Run(walking, 1f / 6f, 0f, Speed, () => { });
        Run(hitting, 1f / 6f, 0f, Speed, () => { });

        var arm = Rig.Find("upper_arm_r");
        Assert.True(hitting.IsAttacking);
        Assert.True(ModelAnimationTests.Degrees(hitting.Rotations[arm], ModelPoses.RotationOf(new Vector3(66, 0, -12))) < 3f);
        Assert.Equal(walking.Rotations[Rig.Find("thigh_l")], hitting.Rotations[Rig.Find("thigh_l")]);
        Run(hitting, 0.5f, 0f, Speed, () => { });
        Assert.False(hitting.IsAttacking);
    }

    [Fact]
    public void IsDead_FallsAndStaysDown_AndStandsUpWhenItIsOver()
    {
        var motion = Create();
        Run(motion, 1f, 90f, Speed, () => { });

        motion.IsDead = true;
        Run(motion, 3f, 90f, Speed, () => { });
        var head = Posed(motion)[Rig.Find("head")].Position.Y * Scale;
        Assert.True(head < 0.5f, $"da morto la testa è a {head} m");

        motion.IsDead = false;
        Run(motion, 1f, 0f, 0f, () => { });
        Assert.True(Posed(motion)[Rig.Find("head")].Position.Y * Scale > 1.2f);
    }

    [Fact]
    public void Create_WithoutAnAnimation_NamesIt()
    {
        var result = Create(Clips().Where(clip => clip.Name != "walk_left"));

        Assert.Contains("walk_left", Assert.Single(result.Errors).Detail, StringComparison.Ordinal);
    }

    // Cammina per due secondi e guarda i quattro dopo. Il piede a terra ruota sul punto che appoggia, e il punto
    // cambia quando si alza il tallone: di ogni fotogramma conta quello che tocca terra e si sposta di meno. Dà la
    // somma più grande in un appoggio solo, tolto il ventesimo di secondo in cui il piede arriva o parte.
    private static float Slide(float degrees, float speed, out float lowest, out float pace)
    {
        var motion = Create();
        Run(motion, 2f, degrees, speed, () => { });
        var way = float.DegreesToRadians(degrees);
        var velocity = new Vector3(-MathF.Sin(way), 0, -MathF.Cos(way)) * speed;
        var place = Vector3.Zero;
        var before = new Vector3[Soles.Length][];
        List<float>[] steps = [.. Soles.Select(_ => new List<float>())];
        var (worst, low, turns, phase) = (0f, float.MaxValue, 0f, motion.Phase);
        const float seconds = 4f;
        Run(motion, seconds, degrees, speed, () =>
        {
            place += velocity * Frame;
            turns += motion.Phase - phase - MathF.Round(motion.Phase - phase);
            phase = motion.Phase;
            var posed = Posed(motion);
            low = Math.Min(low, Lowest(posed) * Scale);
            for (var foot = 0; foot < Soles.Length; foot++)
            {
                var now = Soles[foot].Points.Select(point => place + (posed[Soles[foot].Bone].Apply(point) * Scale)).ToArray();
                var moved = (before[foot] ?? now).Zip(now).Where(pair => pair.First.Y < ContactHeight && pair.Second.Y < ContactHeight)
                    .Select(pair => new Vector2(pair.Second.X - pair.First.X, pair.Second.Z - pair.First.Z).Length()).DefaultIfEmpty(-1f).Min();
                if (moved >= 0f)
                {
                    steps[foot].Add(moved);
                }
                else
                {
                    worst = Math.Max(worst, steps[foot].Skip(Landing).SkipLast(Landing).Sum());
                    steps[foot].Clear();
                }

                before[foot] = now;
            }
        });
        lowest = low;
        pace = turns / seconds;
        return worst;
    }

    private static void Run(CharacterMotion motion, float seconds, float degrees, float speed, Action afterEach)
    {
        var way = float.DegreesToRadians(degrees);
        for (var time = 0f; time < seconds; time += Frame)
        {
            motion.Step(Frame, MathF.Cos(way) * speed, MathF.Sin(way) * speed);
            afterEach();
        }
    }

    private static ModelPose[] Posed(CharacterMotion motion)
    {
        var posed = new ModelPose[Rig.Names.Count];
        Rig.Pose(motion.Rotations, motion.Positions, posed);
        return posed;
    }

    private static float Lowest(ModelPose[] posed) => Soles.Min(sole => sole.Points.Min(point => posed[sole.Bone].Apply(point).Y));

    private static (float Pelvis, float LeftThigh, float RightThigh, float Torso, float Head) Turns(CharacterMotion motion)
    {
        var posed = Posed(motion);
        return (Yaw("pelvis"), Yaw("thigh_l"), Yaw("thigh_r"), Yaw("torso"), Yaw("head"));

        // Di quanto è girato un osso attorno alla verticale, in gradi. Si guarda il suo asse X: il passo fa oscillare la
        // coscia attorno a quello, e non lo sposta.
        float Yaw(string bone)
        {
            var side = Vector3.Transform(Vector3.UnitX, posed[Rig.Find(bone)].Rotation);
            return float.RadiansToDegrees(MathF.Atan2(-side.Z, side.X));
        }
    }

    private static IReadOnlyList<Vector3> SolePoints(int foot)
    {
        var surface = Assert.Single(ModelMeshBuilder.Build(Body));
        var points = Rig.PointsOf(foot, surface.Positions, surface.Bones, surface.Weights);
        Assert.True(points.Count >= 8, $"solo {points.Count} vertici per un piede");
        return points;
    }

    private static IEnumerable<PoseClip> Clips()
    {
        var animations = ModelAnimationTests.ReadAnimations();
        Assert.Equal(Rig.Names, animations.Bones.Select(bone => bone.Name));
        return animations.Animations.Select(animation => PoseClips.Sample(animations, animation));
    }

    private static CharacterMotion Create()
    {
        var created = Create(Clips());
        Assert.True(created.IsSuccess, string.Join('\n', created.Errors));
        return created.Value;
    }

    private static Sanzen.Core.Common.Result<CharacterMotion> Create(IEnumerable<PoseClip> clips)
    {
        var surface = Assert.Single(ModelMeshBuilder.Build(Body));
        return CharacterMotion.Create(Rig, clips, surface.Positions, surface.Bones, surface.Weights, Scale, SceneSettings());
    }

    // Le stesse regolazioni del gioco, lette dalla scena.
    private static MotionSettings SceneSettings()
    {
        var scene = File.ReadAllText(Path.Combine(RepositoryPaths.Root, "gioco", "scenes", "gameplay", "character_animator.tscn"));
        var values = Setting().Matches(scene).ToDictionary(
            match => match.Groups[1].Value, match => float.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture));
        return new MotionSettings(
            values["TurnFromSpeed"], values["TurnFullSpeed"], values["TurnSeconds"], values["PelvisShare"], values["PelvisMaxDegrees"],
            values["BlendSeconds"], values["MinPace"], values["MaxPace"], values["AttackFadeInSeconds"], values["AttackFadeOutSeconds"]);
    }

    [GeneratedRegex(@"(?m)^(\w+) = ([\d.]+)\r?$")]
    private static partial Regex Setting();
}
