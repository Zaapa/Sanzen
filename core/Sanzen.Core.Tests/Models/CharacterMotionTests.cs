using System.Globalization;
using System.Numerics;
using System.Text.RegularExpressions;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Models;
using Sanzen.Core.Rules.Combat;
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

    // Correndo il piede arriva e parte in fretta, e fra due campioni dell'animazione la punta sale di qualche millimetro.
    private const float RunContactHeight = 0.012f;

    // In fotogrammi, all'inizio e alla fine di un appoggio.
    private const int Landing = 3;

    // La velocità del giocatore (parametri_provvisori.json, player.moveSpeed), e quella di corsa (player.runSpeed).
    private const float Speed = 5f;
    private const float DrawSeconds = 0.65f;

    // I due istanti del gesto (parametri.json, combat.drawGripShare e drawClearShare), e quello a metà, da cui l'arma è contata in mano.
    private const float Grip = 0.3f;
    private const float Clear = 0.55f;
    private const float Half = (Grip + Clear) / 2f;
    private const float RunSpeed = 8f;

    // E quanto dura una scivolata (player.slideSeconds).
    private const float SlideSeconds = 0.8f;

    // E un dash (player.dashSeconds), e da che velocità parte (player.dashStartShare della corsa).
    private const float DashSeconds = 0.3f;
    private const float DashSpeed = 24.4f;

    private static readonly BlockModel Body = BlockModelReaderTests.ReadBase();
    private static readonly PoseRig Rig = PoseRig.Of(Body);
    private static readonly IReadOnlyList<CarriedWeapon> Weapons = ClassWeapons.Read("warrior");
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
        Assert.Equal(4.22f, strides[3].X, 0.08f);
    }

    // SNZ-111: la corsa è un'altra animazione, non la camminata più in fretta: fra un passo e l'altro non tocca terra, il
    // busto è avanti, i gomiti piegati, la falcata più lunga. Anche su una scala, dove in orizzontale si va più piano.
    [Theory]
    [InlineData(RunSpeed)]
    [InlineData(6.24f)]
    [InlineData(5.66f)]
    public void Step_Running_IsARunAndNotAFastWalk(float speed)
    {
        CharacterMotion walking = Create(), running = Create();
        Run(walking, 1f, 0f, Speed, () => { });
        Run(running, 1f, 0f, speed, () => { });
        Assert.Equal(0f, walking.RunWeight, 0.001f);
        Assert.Equal(1f, running.RunWeight, 0.001f);

        var (walkAloft, runAloft, frames, walkLean, runLean, elbow) = (0, 0, 0, 0f, 0f, 180f);
        Run(walking, 2f, 0f, Speed, () => (walkAloft, walkLean) = (walkAloft + (Aloft(walking) ? 1 : 0), walkLean + Lean(walking)));
        Run(running, 2f, 0f, speed, () =>
        {
            frames++;
            (runAloft, runLean) = (runAloft + (Aloft(running) ? 1 : 0), runLean + Lean(running));
            elbow = Math.Min(elbow, BendLimits.Angle(running.Rotations[Rig.Find("forearm_l")]));
        });
        output.WriteLine($"a {speed} m/s in volo {100f * runAloft / frames:0} %, busto {runLean / frames:0}° (camminando {walkLean / frames:0}°), gomito almeno {elbow:0}°");
        Assert.Equal(0, walkAloft);
        Assert.InRange(runAloft / (float)frames, 0.25f, 0.6f);
        Assert.True(runLean / frames > (walkLean / frames) + 12f, $"il busto sta a {runLean / frames}°, camminando a {walkLean / frames}°");
        Assert.True(elbow > 60f, $"il gomito si apre fino a {elbow}°");

        static bool Aloft(CharacterMotion motion) => Lowest(Posed(motion)) * Scale > 0.03f;
        static float Lean(CharacterMotion motion)
        {
            var up = Vector3.Transform(Vector3.UnitY, Posed(motion)[Rig.Find("torso")].Rotation);
            return float.RadiansToDegrees(MathF.Atan2(-up.Z, up.Y));
        }
    }

    // L'appoggio dura un decimo di secondo: si guarda quattro volte più fitto, e ogni appoggio deve esserci.
    [Theory]
    [InlineData(0f, RunSpeed)]
    [InlineData(45f, RunSpeed)]
    [InlineData(90f, RunSpeed)]
    [InlineData(-90f, RunSpeed)]
    [InlineData(-45f, RunSpeed)]
    [InlineData(100f, RunSpeed)]
    [InlineData(0f, 6.24f)]
    public void Step_Running_TheFeetOnTheGroundDoNotSlide(float degrees, float speed)
    {
        const float fine = Frame / 4f;
        var motion = Create();
        Run(motion, 2f, degrees, speed, () => { }, fine);
        var way = float.DegreesToRadians(degrees);
        var velocity = new Vector3(-MathF.Sin(way), 0f, -MathF.Cos(way)) * speed;
        var (place, low, contacts, worst) = (Vector3.Zero, float.MaxValue, 0, 0f);
        var before = new Vector3[Soles.Length][];
        List<float>[] slides = [[], []];
        Run(motion, 4f, degrees, speed, () =>
        {
            place += velocity * fine;
            var posed = Posed(motion);
            low = Math.Min(low, Lowest(posed) * Scale);
            for (var foot = 0; foot < Soles.Length; foot++)
            {
                var now = Soles[foot].Points.Select(point => place + (posed[Soles[foot].Bone].Apply(point) * Scale)).ToArray();
                var moved = (before[foot] ?? now).Zip(now).Where(pair => pair.First.Y < RunContactHeight && pair.Second.Y < RunContactHeight)
                    .Select(pair => new Vector2(pair.Second.X - pair.First.X, pair.Second.Z - pair.First.Z).Length()).DefaultIfEmpty(-1f).Min();
                before[foot] = now;
                if (moved >= 0f)
                {
                    slides[foot].Add(moved);
                }
                else if (slides[foot].Count > 0)
                {
                    contacts += slides[foot].Count > 15 ? 1 : 0;
                    worst = Math.Max(worst, slides[foot].Skip(Landing).SkipLast(Landing).Sum());
                    slides[foot].Clear();
                }
            }
        }, fine);

        var expected = 4f * speed / motion.Strides[3].X * 2f;
        output.WriteLine($"{degrees}° a {speed} m/s: {contacts} appoggi su {expected:0.0}, al più {worst * 1000:0} mm, suola più bassa {low * 1000:0} mm, {4f * speed / motion.Strides[3].X / 4f:0.00} cicli al secondo");
        Assert.InRange(contacts, expected - 2f, expected + 1f);
        Assert.True(worst < 0.02f, $"{degrees}° a {speed} m/s: il piede a terra scivola di {worst * 1000:0} mm per passo");
        Assert.True(low > -0.001f, $"{degrees}°: la suola scende a {low * 1000:0} mm");
    }

    // Da 5 a 8 m/s e ritorno come fa Pace, anche a metà passo: niente salta, e alla velocità di chi cammina si cammina.
    [Fact]
    public void Step_FromWalkToRunAndBack_NothingJumps()
    {
        var most = 0f;
        for (var start = 0; start < 12; start++)
        {
            var motion = Create();
            Run(motion, 1f + (start * 0.05f), 0f, Speed, () => { });
            var before = motion.Rotations.ToArray();
            var speed = Speed;
            for (var frame = 0; frame < 90; frame++)
            {
                speed = Math.Clamp(speed + ((frame < 45 ? 15f : -15f) * Frame), Speed, RunSpeed);
                motion.Step(Frame, speed, 0f);
                for (var bone = 0; bone < before.Length; bone++)
                {
                    var step = ModelAnimationTests.Degrees(before[bone], motion.Rotations[bone]);
                    most = Math.Max(most, step);
                    Assert.True(step < 40f, $"{Rig.Names[bone]} salta di {step}° in un fotogramma");
                    before[bone] = motion.Rotations[bone];
                }

                Assert.True(frame != 44 || motion.RunWeight > 0.99f, $"dopo 0,75 s la corsa conta {motion.RunWeight}");
            }

            Assert.True(motion.RunWeight < 0.01f, $"tornati a camminare la corsa conta {motion.RunWeight}");
        }

        output.WriteLine($"al più {most:0}° in un fotogramma");
    }

    // Ognuno ha le sue velocità: si vede la corsa di chi va verso la sua, non sopra una soglia uguale per tutti.
    [Theory]
    [InlineData(4f, 6f, 6f, 1f)]
    [InlineData(4f, 6f, 4f, 0f)]
    [InlineData(7f, 11f, 11f, 1f)]
    [InlineData(7f, 11f, 7f, 0f)]
    [InlineData(5f, 5f, 8f, 0f)]
    public void Step_WithItsOwnSpeeds_RunsAtItsOwnRun(float walk, float run, float speed, float weight)
    {
        var motion = Create();
        (motion.WalkSpeed, motion.RunSpeed) = (walk, run);
        Run(motion, 1f, 0f, speed, () => { });
        Assert.Equal(weight, motion.RunWeight, 0.001f);
    }

    // SNZ-111: ogni appoggio si vede una volta sola, un piede alla volta: è lì che esce la polvere.
    [Theory]
    [InlineData(0f, RunSpeed, Frame)]
    [InlineData(45f, RunSpeed, Frame / 3f)]
    [InlineData(-90f, RunSpeed, Frame * 2f)]
    [InlineData(0f, Speed, Frame)]
    [InlineData(0f, 0f, Frame)]
    public void Landed_IsOncePerStep_OnTheGround(float degrees, float speed, float frame)
    {
        var motion = Create();
        Run(motion, 1f, degrees, speed, () => { }, frame);
        var landed = new List<Vector3>();
        Run(motion, 4f, degrees, speed, () => landed.AddRange(motion.Landed is { } point ? [point] : []), frame);

        var expected = speed / motion.Strides[speed > Speed ? 3 : 0].X * 2f * 4f;
        Assert.InRange(landed.Count, MathF.Floor(expected) - 1, MathF.Ceiling(expected) + 1);
        Assert.All(landed, point => Assert.InRange(point.Y, -0.001f, Sanzen.Core.Models.Soles.ContactHeight));

        // Un piede e poi l'altro: di lato rispetto al cammino stanno da parti opposte.
        var (sin, cos) = MathF.SinCos(float.DegreesToRadians(degrees));
        var sides = landed.Select(point => MathF.Sign((point.X * cos) - (point.Z * sin))).ToList();
        Assert.All(sides.Zip(sides.Skip(1)), pair => Assert.NotEqual(pair.First, pair.Second));
    }

    // SNZ-111: entrando in una diagonale, uscendone o correggendola il corpo non saltella: il bacino resta nell'altezza che
    // ha andando dritto, senza scatti più grandi, e il ritmo dei passi non cambia. A 60 e a 180 fotogrammi al secondo.
    [Theory]
    [InlineData("da avanti a sinistra in avanti e ritorno", 0f, 45f, 0f)]
    [InlineData("da avanti a destra in avanti e ritorno", 0f, -45f, 0f)]
    [InlineData("dalla diagonale al lato", 45f, 90f, 0f)]
    [InlineData("da una diagonale all'altra", 45f, -45f, 0f)]
    [InlineData("da indietro alla diagonale", 180f, 135f, 0f)]
    [InlineData("la levetta in diagonale che trema", 45f, 45f, 5f)]
    [InlineData("la levetta fra avanti e la diagonale che trema", 20f, 20f, 5f)]
    [InlineData("la levetta che trema di lato", -70f, -70f, 5f)]
    [InlineData("la levetta in diagonale ferma", -45f, -45f, 0f)]
    public void Step_InADiagonal_TheBodyGoesUpAndDownAsStraightAhead(string what, float first, float second, float tremble)
    {
        foreach (var speed in new[] { Speed, RunSpeed })
        {
            foreach (var frame in new[] { Frame, Frame / 3f })
            {
                var straight = Bounce(MathF.Abs(first) > 90f ? 180f : 0f, MathF.Abs(first) > 90f ? 180f : 0f, 0f);
                var now = Bounce(first, second, tremble);
                output.WriteLine($"{what}, {speed} m/s a {1f / frame:0}: bacino su e giù di {now.Range:0} mm (dritto {straight.Range:0}), al più {now.Step:0.0} a fotogramma (dritto {straight.Step:0.0}), da {now.Slow:0.00} a {now.Fast:0.00} cicli al secondo (dritto {straight.Fast:0.00})");
                Assert.True(now.Range < straight.Range + 4f, $"{what}, {speed} m/s: il bacino va su e giù di {now.Range} mm, dritto di {straight.Range}");
                Assert.True(now.Step < (straight.Step * 1.1f) + 0.5f, $"{what}, {speed} m/s: il bacino scatta di {now.Step} mm, dritto di {straight.Step}");
                Assert.InRange(now.Slow, straight.Fast * 0.97f, straight.Fast * 1.03f);
                Assert.InRange(now.Fast, straight.Fast * 0.97f, straight.Fast * 1.03f);

                (float Range, float Step, float Slow, float Fast) Bounce(float one, float other, float noise)
                {
                    var motion = Create();
                    var heights = new List<float>();
                    var paces = new List<float>();
                    var pelvis = Rig.Find("pelvis");
                    for (var time = 0f; time < 7f; time += frame)
                    {
                        // Mezzo secondo per direzione, e un tremito nuovo a ogni passo della fisica.
                        var way = float.DegreesToRadians(((int)(time / 0.5f) % 2 == 0 ? one : other) + (noise * MathF.Sin(MathF.Floor((time * 60f) + 0.01f) * 2.4f)));
                        var phase = motion.Phase;
                        motion.Step(frame, MathF.Cos(way) * speed, MathF.Sin(way) * speed);
                        if (time > 1f)
                        {
                            heights.Add(Posed(motion)[pelvis].Position.Y * Scale * 1000f);
                            paces.Add(MathF.Abs(motion.Phase - phase - MathF.Round(motion.Phase - phase)) / frame);
                        }
                    }

                    return (heights.Max() - heights.Min(), heights.Zip(heights.Skip(1)).Max(pair => MathF.Abs(pair.Second - pair.First)), paces.Min(), paces.Max());
                }
            }
        }
    }

    // SNZ-112: da accovacciati il piede a terra resta fermo, da ogni parte, e il ritmo è quello di chi cammina piano.
    [Theory]
    [InlineData(0f, 2.5f)]
    [InlineData(45f, 2.5f)]
    [InlineData(-45f, 2.5f)]
    [InlineData(90f, 2.5f)]
    [InlineData(-90f, 2.5f)]
    [InlineData(135f, 2.5f)]
    [InlineData(180f, 2.5f)]
    [InlineData(0f, 1.5f)]
    [InlineData(90f, 1.5f)]
    public void Step_Crouched_TheFeetOnTheGroundDoNotSlide(float degrees, float speed)
    {
        var slide = Slide(degrees, speed, out var lowest, out var pace, isLow: true);
        output.WriteLine($"{degrees}° a {speed} m/s: {slide * 1000:0} mm, suola più bassa {lowest * 1000:0} mm, {pace:0.00} cicli al secondo");
        Assert.True(slide < 0.02f, $"{degrees}°: il piede a terra scivola di {slide * 1000:0} mm per passo");
        Assert.True(lowest > -0.001f, $"{degrees}°: la suola scende a {lowest * 1000:0} mm");
        Assert.InRange(MathF.Abs(pace), 0.8f, 1.8f);
    }

    // Il corpo che si vede sta dentro quello che urta, 1,45 m (colpendo la testa sale di 6 cm in più), e la testa è ben più bassa di quella di chi sta in piedi.
    [Theory]
    [InlineData(0f, false)]
    [InlineData(2.5f, false)]
    [InlineData(0f, true)]
    [InlineData(2.5f, true)]
    public void Step_Crouched_TheWholeBodyIsLow(float speed, bool strikes)
    {
        var surface = Assert.Single(ModelMeshBuilder.Build(Body));
        var head = Rig.PointsOf(Rig.Find("head"), surface.Positions, surface.Bones, surface.Weights);
        var motion = Create();
        var (standing, low) = (Top(), 0f);
        motion.IsLow = true;
        Run(motion, 1f, 0f, speed, () => { });
        low = Top();
        output.WriteLine($"la testa arriva a {standing:0.00} m in piedi e a {low:0.00} accovacciati");
        Assert.InRange(low, 1.2f, strikes ? 1.52f : 1.48f);
        Assert.True(low < standing - 0.18f, $"la testa passa da {standing} a {low}");

        float Top()
        {
            var top = 0f;
            for (var blow = 0; blow < 4; blow++)
            {
                if (strikes)
                {
                    motion.PlayAttack();
                }

                Run(motion, 0.6f, 0f, speed, () => top = Math.Max(top, head.Max(point => Posed(motion)[Rig.Find("head")].Apply(point).Y) * Scale));
            }

            return top;
        }
    }

    // SNZ-112: giù e su, fermi e camminando, anche a metà: niente salta, e il bacino scende senza tornare indietro.
    [Theory]
    [InlineData(0f, 0f)]
    [InlineData(2.5f, 0f)]
    [InlineData(5f, 45f)]
    [InlineData(8f, 0f)]
    [InlineData(5f, 180f)]
    [InlineData(2.5f, 90f)]
    public void Step_GoingDownAndUp_NothingJumps(float speed, float degrees)
    {
        var (most, drop, pelvis) = (0f, 0f, Rig.Find("pelvis"));
        for (var start = 0; start < 12; start++)
        {
            var motion = Create();
            Run(motion, 1f + (start * 0.05f), degrees, speed, () => { });
            var before = motion.Rotations.ToArray();
            var height = Posed(motion)[pelvis].Position.Y;
            for (var change = 0; change < 6; change++)
            {
                motion.IsLow = change % 2 == 0;
                Run(motion, change < 2 ? 0.6f : 0.15f, degrees, speed, () =>
                {
                    for (var bone = 0; bone < before.Length; bone++)
                    {
                        most = Math.Max(most, ModelAnimationTests.Degrees(before[bone], motion.Rotations[bone]));
                        before[bone] = motion.Rotations[bone];
                    }

                    var now = Posed(motion)[pelvis].Position.Y;
                    (drop, height) = (Math.Max(drop, MathF.Abs(now - height) * Scale), now);
                });
            }
        }

        output.WriteLine($"{degrees}° a {speed} m/s: al più {most:0}° e {drop * 1000:0} mm in un fotogramma");
        Assert.True(most < 40f, $"un osso salta di {most}° in un fotogramma");
        Assert.True(drop < 0.045f, $"il bacino salta di {drop * 1000} mm in un fotogramma");
    }

    // Un salto come lo vede chi anima: la velocità verticale cala, e toccata terra non c'è più.
    private const float TakeOff = 5.745f;

    private static void Fly(CharacterMotion motion, float degrees, float speed, Action<float> afterEach, float from = 0f, float frame = Frame, float takeOff = TakeOff)
    {
        motion.IsAirborne = true;
        if (takeOff > 0f)
        {
            motion.PlayJump();
        }

        for (var time = frame; (takeOff * time) - (7.5f * time * time) > -from; time += frame)
        {
            var height = from + (takeOff * time) - (7.5f * time * time);
            motion.VerticalSpeed = takeOff - (15f * time);
            Run(motion, frame * 0.5f, degrees, speed, () => afterEach(height), frame);
        }

        (motion.IsAirborne, motion.VerticalSpeed) = (false, 0f);
    }

    // SNZ-118: da fermi si raccolgono tutte e due le gambe e si aprono le braccia; di corsa è una falcata, con davanti la gamba che c'era
    // già. Le suole non entrano mai nel pavimento, e a terra ci si piega: di corsa meno.
    [Fact]
    public void Step_Jumping_IsATuckStandingAndALeapRunning()
    {
        var (bent, apart) = (new float[2], new float[2]);
        var sides = new HashSet<int>();
        for (var start = 0; start < 20; start++)
        {
            for (var runs = 0; runs < 2; runs++)
            {
                var motion = Create();
                var speed = runs * RunSpeed;
                Run(motion, 1f + (start * 0.04f), 0f, speed, () => { });
                var before = Thigh(motion, "thigh_l") - Thigh(motion, "thigh_r");
                var (knees, split, last) = (float.MaxValue, 0f, -1f);
                Fly(motion, 0f, speed, height =>
                {
                    Assert.True(motion.AirPhase >= last, "il volo torna indietro");
                    last = motion.AirPhase;
                    Assert.True(Lowest(Posed(motion)) * Scale > -0.001f, "una suola è nel pavimento");
                    if (motion.AirPhase is > 0.4f and < 0.6f)
                    {
                        Assert.Equal(1f, motion.AirWeight);
                        Assert.InRange(height, 0.95f, 1.12f);
                        knees = Math.Min(knees, Math.Min(Knee(motion, "shin_l"), Knee(motion, "shin_r")));
                        split = Thigh(motion, "thigh_l") - Thigh(motion, "thigh_r");
                    }
                });
                Assert.InRange(last, 0.9f, 1f);
                if (runs == 0)
                {
                    Assert.InRange(knees, 55f, 90f);
                    Assert.InRange(MathF.Abs(split), 5f, 30f);
                }
                else
                {
                    Assert.InRange(MathF.Abs(split), 70f, 120f);
                    Assert.True(MathF.Sign(split) == MathF.Sign(before) || MathF.Abs(before) < 2f, $"davanti c'era {before}, e in volo {split}");
                    sides.Add(MathF.Sign(split));
                }

                var (strongest, touched) = (0f, 0);
                Run(motion, 0.6f, 0f, speed, () =>
                {
                    touched += motion.Touchdown > 0.8f ? 1 : 0;
                    strongest = Math.Max(strongest, motion.LandWeight);
                    bent[runs] = Math.Max(bent[runs], runs == 0 ? Math.Min(Knee(motion, "shin_l"), Knee(motion, "shin_r")) : 0f);
                    Assert.True(Lowest(Posed(motion)) * Scale > -0.001f, "una suola è nel pavimento");
                });
                Assert.Equal(1, touched);
                apart[runs] = strongest;
                Assert.Equal((0f, 0f), (motion.AirWeight, motion.LandWeight));
            }
        }

        output.WriteLine($"atterrando da fermi le ginocchia a {bent[0]:0}°, peso {apart[0]:0.00} da fermi e {apart[1]:0.00} di corsa");
        Assert.InRange(bent[0], 45f, 90f);
        Assert.True(apart[1] < apart[0] * 0.6f);
        Assert.Equal(2, sides.Count);

        static float Knee(CharacterMotion motion, string bone) => BendLimits.Angle(motion.Rotations[Rig.Find(bone)]);

        static float Thigh(CharacterMotion motion, string bone) => float.RadiansToDegrees(2f * MathF.Asin(motion.Rotations[Rig.Find(bone)].X));
    }

    // Gli altri lo vedono fra uno stato e il seguente: se l'ultimo per aria era quasi a terra, in quel tratto va piano. Ci si piega lo stesso.
    [Theory]
    [InlineData(0f)]
    [InlineData(0.03f)]
    [InlineData(0.05f)]
    public void Step_LandingSeenLate_StillBends(float slowSeconds)
    {
        var motion = Create();
        Run(motion, 0.5f, 0f, 0f, () => { });
        Fly(motion, 0f, 0f, _ => { });
        motion.IsAirborne = true;
        for (var time = 0f; time < slowSeconds; time += Frame)
        {
            motion.VerticalSpeed = -5.7f * MathF.Exp(-time / 0.04f);
            Run(motion, Frame * 0.5f, 0f, 0f, () => { });
        }

        (motion.IsAirborne, motion.VerticalSpeed) = (false, 0f);
        var touched = 0f;
        Run(motion, 0.1f, 0f, 0f, () => touched = Math.Max(touched, motion.Touchdown));
        Assert.InRange(touched, 0.7f, 1.05f);
    }

    // Stacco, volo, arrivo, da ogni parte e a ogni velocità, anche di fila, cadendo da un bordo, colpendo o dalla scivolata: niente salta.
    [Theory]
    [InlineData(0f, 60f)]
    [InlineData(0f, 144f)]
    [InlineData(90f, 60f)]
    [InlineData(180f, 60f)]
    public void Step_JumpingAndLanding_NothingSnaps(float degrees, float rate)
    {
        var (most, drop, who, pelvis, frame) = (0f, 0f, string.Empty, Rig.Find("pelvis"), 1f / rate);
        for (var start = 0; start < 60; start++)
        {
            var speed = (start % 3) switch { 0 => 0f, 1 => Speed, _ => RunSpeed };
            var motion = Create();
            (motion.IsLow, motion.IsSliding) = (start % 10 == 9, start % 10 == 9);
            Run(motion, 1f + (start * 0.03f), degrees, speed, () => { });
            (motion.IsLow, motion.IsSliding) = (false, false);
            var before = motion.Rotations.ToArray();
            var height = Posed(motion)[pelvis].Position.Y;
            if (start % 4 == 0)
            {
                motion.PlayAttack();
            }

            Fly(motion, degrees, speed, _ => Look(), start % 5 == 0 ? 1.5f : 0f, frame, start % 5 == 0 ? 0f : TakeOff);
            Run(motion, start % 2 == 0 ? frame * 0.5f : 0.5f, degrees, speed, Look, frame);
            Fly(motion, degrees, speed, _ => Look(), 0f, frame);
            Run(motion, 0.6f, degrees, speed, Look, frame);

            void Look()
            {
                for (var bone = 0; bone < before.Length; bone++)
                {
                    var step = ModelAnimationTests.Degrees(before[bone], motion.Rotations[bone]);
                    (most, who) = step > most ? (step, $"{Rig.Names[bone]}, partita {start}") : (most, who);
                    before[bone] = motion.Rotations[bone];
                }

                var now = Posed(motion)[pelvis].Position.Y;
                (drop, height) = (Math.Max(drop, MathF.Abs(now - height) * Scale), now);
            }
        }

        output.WriteLine($"{degrees}° a {rate}: al più {most:0}° ({who}) e {drop * 1000:0} mm in un fotogramma");
        Assert.True(most < 40f * 60f / rate, $"{who} salta di {most}° in un fotogramma");
        Assert.True(drop < 0.13f * 60f / rate, $"il bacino salta di {drop * 1000} mm in un fotogramma");
    }

    // In volo un colpo, con l'arma o a mani nude, lo fa il busto: le gambe restano quelle del salto.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Step_StrikingInTheAir_OnlyTheUpperBodyStrikes(bool isArmed)
    {
        CharacterMotion plain = Create(), strikes = Create();
        strikes.IsArmed = isArmed;
        var arm = 0f;
        var (a, b) = (new List<Quaternion[]>(), new List<Quaternion[]>());
        Fly(plain, 0f, 0f, _ => a.Add([.. plain.Rotations]));
        var frames = 0;
        Fly(strikes, 0f, 0f, _ =>
        {
            b.Add([.. strikes.Rotations]);
            if (++frames == 12)
            {
                strikes.PlayAttack();
            }
        });
        for (var at = 0; at < a.Count; at++)
        {
            foreach (var bone in new[] { "thigh_l", "shin_l", "foot_l", "thigh_r", "shin_r", "foot_r" }.Select(Rig.Find))
            {
                Assert.InRange(ModelAnimationTests.Degrees(a[at][bone], b[at][bone]), 0f, 1f);
            }

            arm = Math.Max(arm, ModelAnimationTests.Degrees(a[at][Rig.Find("upper_arm_r")], b[at][Rig.Find("upper_arm_r")]));
        }

        Assert.True(arm > 20f, $"il braccio si discosta solo di {arm}°");
    }

    // Chi compare mentre un altro è per aria lo vede in volo da subito; un morto cade e basta; e chi non ha le animazioni resta in piedi.
    [Fact]
    public void IsAirborne_AtTheFirstStep_IsFlyingAtOnce_AndTheDeadDoNotFly()
    {
        var motion = Create();
        (motion.IsAirborne, motion.VerticalSpeed) = (true, -2f);
        Run(motion, Frame * 0.5f, 0f, 0f, () => { });
        Assert.Equal(1f, motion.AirWeight);
        Assert.InRange(motion.AirPhase, 0.5f, 0.7f);
        motion.IsDead = true;
        Run(motion, 0.3f, 0f, 0f, () => { });
        Assert.Equal(0f, motion.AirWeight);

        var old = Create(Clips().Where(clip => clip.Name is not ("jump" or "leap" or "land")));
        Assert.True(old.IsSuccess);
        old.Value.IsAirborne = true;
        Run(old.Value, 0.3f, 0f, 0f, () => { });
        Assert.Equal(0f, old.Value.AirWeight);
    }

    // SNZ-119: scivolando una gamba è tesa avanti, l'altra piegata, il busto è indietro e una mano è vicino a terra; tutto il corpo
    // resta basso e sopra il pavimento, e davanti sporge poco.
    [Fact]
    public void Step_Sliding_IsASlideAndNothingIsUnderTheFloor()
    {
        var surface = Assert.Single(ModelMeshBuilder.Build(Body));
        var motion = Create();
        Run(motion, 1f, 0f, RunSpeed, () => { });
        (motion.IsLow, motion.IsSliding) = (true, true);
        Run(motion, 0.25f, 0f, RunSpeed, () => { });
        Assert.Equal(1f, motion.SlideWeight);
        var (top, bottom, ahead, hand) = (0f, float.MaxValue, 0f, float.MaxValue);
        var least = float.MaxValue;
        Run(motion, 0.3f, 0f, 6f, () =>
        {
            var posed = Posed(motion);
            for (var bone = 0; bone < Rig.Names.Count; bone++)
            {
                foreach (var point in Rig.PointsOf(bone, surface.Positions, surface.Bones, surface.Weights).Select(point => posed[bone].Apply(point) * Scale))
                {
                    (top, bottom, ahead) = (Math.Max(top, point.Y), Math.Min(bottom, point.Y), Math.Max(ahead, -point.Z));
                    hand = Rig.Names[bone] == "hand_l" ? Math.Min(hand, point.Y) : hand;
                }
            }

            var lean = float.RadiansToDegrees(MathF.Asin(Vector3.Transform(Vector3.UnitY, posed[Rig.Find("torso")].Rotation).Z));
            least = Math.Min(least, lean);
            Assert.True(Knee("shin_l") < 15f && Knee("shin_r") > 70f, $"ginocchia a {Knee("shin_l")}° e {Knee("shin_r")}°");
        });
        output.WriteLine($"da {bottom:0.000} a {top:0.00} m, avanti {ahead:0.00}, la mano a {hand:0.000}, il busto indietro di almeno {least:0}°");
        Assert.InRange(bottom, -0.005f, 0.02f);
        Assert.InRange(top, 0.8f, 1.2f);
        Assert.InRange(hand, 0f, 0.06f);
        Assert.InRange(ahead, 0.4f, 0.7f);
        Assert.InRange(least, 20f, 60f);

        float Knee(string bone) => BendLimits.Angle(motion.Rotations[Rig.Find(bone)]);
    }

    // SNZ-119: dentro e fuori dalla posa, in piedi o accovacciati, da ogni parte, anche finendo a metà: niente salta, e il corpo
    // resta sopra il pavimento. A 60 e a 144 fotogrammi.
    [Theory]
    [InlineData(0f, 60f)]
    [InlineData(0f, 144f)]
    [InlineData(45f, 60f)]
    [InlineData(-90f, 60f)]
    public void Step_SlidingInAndOut_NothingJumps(float degrees, float rate)
    {
        var (most, drop, low, pelvis, who) = (0f, 0f, 0f, Rig.Find("pelvis"), string.Empty);
        var limit = 40f * 60f / rate;
        for (var start = 0; start < 40; start++)
        {
            var motion = Create();
            Run(motion, 1f + (start * 0.02f), degrees, RunSpeed, () => { });
            var before = motion.Rotations.ToArray();
            var height = Posed(motion)[pelvis].Position.Y;
            (motion.IsLow, motion.IsSliding) = (true, true);
            foreach (var (seconds, speed) in new[] { (0.3f, RunSpeed), (start % 4 == 0 ? 0.05f : 0.5f, 5f), (0.6f, start % 3 == 0 ? 0f : start % 3 == 1 ? 2.5f : Speed) })
            {
                Run(motion, seconds, degrees, speed, Look, 1f / rate);
                if (speed == 5f)
                {
                    (motion.IsLow, motion.IsSliding) = (start % 2 == 0, false);
                }
            }

            Assert.Equal(0f, motion.SlideWeight);

            void Look()
            {
                for (var bone = 0; bone < before.Length; bone++)
                {
                    var step = ModelAnimationTests.Degrees(before[bone], motion.Rotations[bone]);
                    (most, who) = step > most ? (step, Rig.Names[bone]) : (most, who);
                    before[bone] = motion.Rotations[bone];
                }

                var now = Posed(motion)[pelvis].Position.Y;
                (drop, height) = (Math.Max(drop, MathF.Abs(now - height) * Scale), now);
                low = Math.Min(low, Lowest(Posed(motion)) * Scale);
            }
        }

        output.WriteLine($"{degrees}° a {rate}: al più {most:0}° ({who}) e {drop * 1000:0} mm in un fotogramma, suole a {low * 1000:0} mm");
        Assert.True(most < limit, $"{who} salta di {most}° in un fotogramma");
        Assert.True(drop < 0.13f * 60f / rate, $"il bacino salta di {drop * 1000} mm in un fotogramma");
        Assert.True(low > -0.001f);
    }

    // Girando lo sguardo mentre si scivola, anche di spalle, le gambe restano avanti dove si va e il corpo non fa il giro lungo.
    [Fact]
    public void Step_SlidingAndLookingAround_TheFeetGoFirst()
    {
        var motion = Create();
        Run(motion, 1f, 0f, RunSpeed, () => { });
        (motion.IsLow, motion.IsSliding) = (true, true);
        Run(motion, 0.2f, 0f, RunSpeed, () => { });
        for (var degrees = 0f; degrees < 400f; degrees += 6f)
        {
            Run(motion, Frame, degrees, RunSpeed, () => { });
            var way = float.DegreesToRadians(degrees);
            var off = MathF.IEEERemainder(Turns(motion).LeftThigh - degrees, 360f);
            Assert.InRange(off, -45f, 20f);
        }
    }

    // Su e giù per una scala il corpo è disteso lungo la pendenza, coi piedi dove sono.
    [Theory]
    [InlineData(0.6f)]
    [InlineData(-0.6f)]
    public void Step_SlidingOnASlope_TheBodyLiesOnIt(float incline)
    {
        CharacterMotion flat = Create(), sloped = Create();
        sloped.Incline = incline;
        foreach (var motion in new[] { flat, sloped })
        {
            Run(motion, 1f, 0f, RunSpeed, () => { });
            (motion.IsLow, motion.IsSliding) = (true, true);
            Run(motion, 0.5f, 0f, 6f, () => { });
        }

        var tilt = Quaternion.CreateFromAxisAngle(Vector3.UnitX, incline);
        var (one, other) = (Posed(flat), Posed(sloped));
        for (var bone = 0; bone < one.Length; bone++)
        {
            Assert.True(Vector3.Distance(Vector3.Transform(one[bone].Position, tilt), other[bone].Position) < 0.01f, Rig.Names[bone]);
        }

        (sloped.IsLow, sloped.IsSliding) = (false, false);
        Run(sloped, 1f, 0f, Speed, () => { });
        Assert.Equal(0f, sloped.SlideWeight);
    }

    // Chi entra dopo e ne vede uno a metà lo vede già disteso; e chi muore scivolando cade.
    [Fact]
    public void IsSliding_AtTheFirstStep_IsAlreadyDown_AndTheDeadDoNotSlide()
    {
        var motion = Create();
        (motion.IsLow, motion.IsSliding) = (true, true);
        motion.Step(Frame, RunSpeed, 0f);
        Assert.Equal(1f, motion.SlideWeight);
        motion.IsDead = true;
        Run(motion, 0.5f, 0f, 0f, () => { });
        Assert.Equal(0f, motion.SlideWeight);
    }

    // SNZ-113: un affondo. Il corpo pende verso dove va, da ogni parte, il busto resta verso la mira quanto può, le gambe sono larghe, e niente
    // va sotto il pavimento.
    [Theory]
    [InlineData(0f, false)]
    [InlineData(90f, false)]
    [InlineData(-90f, false)]
    [InlineData(180f, true)]
    public void Step_Dashing_IsALungeTowardsTheWay(float degrees, bool isBack)
    {
        var motion = Create();
        Run(motion, 1f, 0f, 0f, () => { });
        motion.IsDashing = true;
        Run(motion, 0.12f, degrees, DashSpeed, () => { });
        Assert.Equal(1f, motion.DashWeight, 0.001f);
        var way = float.DegreesToRadians(degrees);
        var (most, wide, low) = (float.MinValue, 0f, float.MaxValue);
        Run(motion, 0.1f, degrees, DashSpeed * 0.6f, () =>
        {
            var posed = Posed(motion);
            var up = Vector3.Transform(Vector3.UnitY, posed[Rig.Find("pelvis")].Rotation);
            most = Math.Max(most, float.RadiansToDegrees(MathF.Asin((up.X * -MathF.Sin(way)) + (up.Z * -MathF.Cos(way)))));
            var apart = posed[Rig.Find("foot_l")].Position - posed[Rig.Find("foot_r")].Position;
            wide = Math.Max(wide, MathF.Abs((apart.X * -MathF.Sin(way)) + (apart.Z * -MathF.Cos(way))) * Scale);
            low = Math.Min(low, Lowest(posed) * Scale);
        });
        var (_, _, _, torso, head) = Turns(motion);
        output.WriteLine($"{degrees}°: il bacino pende di {most:0}°, piedi larghi {wide:0.00} m, suole a {low * 1000:0} mm, busto a {torso:0}°, testa a {head:0}°");
        Assert.True(most > (isBack ? 4f : 20f), $"il corpo pende di {most}°");
        Assert.True(wide > (isBack ? 0.35f : 0.7f), $"i piedi sono larghi {wide} m");
        Assert.True(low > -0.001f);
        Assert.True(MathF.Abs(head) < 50f, $"la testa guarda a {head}°");
    }

    // Dentro e fuori, da fermi, al passo, di corsa, da una scivolata e cambiando direzione: in un fotogramma non salta niente. È uno scatto: il
    // limite è il doppio di quello della scivolata, che ci mette cinque volte tanto, e nella spinta il corpo scende di dieci centimetri d'un colpo.
    [Theory]
    [InlineData(0f, 60f)]
    [InlineData(0f, 144f)]
    [InlineData(90f, 60f)]
    [InlineData(180f, 60f)]
    [InlineData(-135f, 60f)]
    public void Step_DashingInAndOut_NothingSnaps(float degrees, float rate)
    {
        var (most, drop, rise, low, pelvis, who) = (0f, 0f, 0f, 0f, Rig.Find("pelvis"), string.Empty);
        for (var start = 0; start < 36; start++)
        {
            var isLying = start % 4 == 3;
            var motion = Create();
            var before = motion.Rotations.ToArray();
            (motion.IsLow, motion.IsSliding) = (isLying, isLying);
            Run(motion, 1f + (start * 0.03f), start % 3 == 0 ? degrees : 0f, (start % 4) switch { 0 => 0f, 1 => Speed, _ => RunSpeed }, () => { });
            before = [.. motion.Rotations];
            var height = Posed(motion)[pelvis].Position.Y;
            (motion.IsLow, motion.IsSliding, motion.IsDashing) = (false, false, true);
            for (var time = 0f; time < DashSeconds; time += 1f / rate)
            {
                Run(motion, 1f / rate, degrees, float.Lerp(DashSpeed, 2.4f, time / DashSeconds), Look, 1f / rate);
            }

            motion.IsDashing = false;
            Run(motion, 0.5f, degrees, start % 2 == 0 ? 0f : Speed, Look, 1f / rate);
            Assert.Equal(0f, motion.DashWeight);

            void Look()
            {
                for (var bone = 0; bone < before.Length; bone++)
                {
                    var step = ModelAnimationTests.Degrees(before[bone], motion.Rotations[bone]);
                    (most, who) = step > most ? (step, Rig.Names[bone]) : (most, who);
                    before[bone] = motion.Rotations[bone];
                }

                var now = Posed(motion)[pelvis].Position.Y;
                (drop, rise) = (Math.Max(drop, isLying ? 0f : MathF.Abs(now - height) * Scale), Math.Max(rise, isLying ? MathF.Abs(now - height) * Scale : 0f));
                height = now;
                low = Math.Min(low, Lowest(Posed(motion)) * Scale);
            }
        }

        output.WriteLine($"{degrees}° a {rate}: al più {most:0}° ({who}) e {drop * 1000:0} mm in un fotogramma ({rise * 1000:0} da sdraiati), suole a {low * 1000:0} mm");
        Assert.True(rise < 0.22f * 60f / rate, $"da sdraiati il bacino salta di {rise * 1000} mm in un fotogramma"); // mezzo metro in un decimo di secondo
        Assert.True(most < 80f * 60f / rate, $"{who} salta di {most}° in un fotogramma");
        Assert.True(drop < Math.Max(0.1f, 0.13f * 60f / rate), $"il bacino salta di {drop * 1000} mm in un fotogramma");
        Assert.True(low > -0.001f);
    }

    [Fact]
    public void IsDashing_AtTheFirstStep_IsAlreadyLunging_AndTheDeadDoNotDash()
    {
        var motion = Create();
        motion.IsDashing = true;
        motion.Step(Frame, DashSpeed, 0f);
        Assert.Equal(1f, motion.DashWeight);
        motion.IsDead = true;
        Run(motion, 0.5f, 0f, 0f, () => { });
        Assert.Equal(0f, motion.DashWeight);
    }

    // Chi entra dopo in una partita vede subito basso chi lo è già; chi si abbassa davanti a lui lo fa in un attimo.
    [Fact]
    public void IsLow_AtTheFirstStep_IsAlreadyDown()
    {
        var motion = Create();
        motion.IsLow = true;
        motion.Step(Frame, 0f, 0f);
        Assert.Equal(1f, motion.LowWeight);
        motion.IsLow = false;
        motion.Step(Frame, 0f, 0f);
        Assert.InRange(motion.LowWeight, 0.9f, 0.999f);
        Run(motion, 0.4f, 0f, 0f, () => { });
        Assert.Equal(0f, motion.LowWeight);
    }

    // SNZ-111 anche da accovacciati: cambiando direzione il corpo non saltella.
    [Theory]
    [InlineData(0f, 45f)]
    [InlineData(45f, -45f)]
    [InlineData(45f, 90f)]
    [InlineData(180f, 135f)]
    public void Step_CrouchedInADiagonal_TheBodyDoesNotHop(float first, float second)
    {
        var straight = Bounce(0f, 0f);
        var now = Bounce(first, second);
        output.WriteLine($"da {first}° a {second}°: {now:0} mm, dritto {straight:0}");
        Assert.True(now < straight + 4f, $"il bacino va su e giù di {now} mm, dritto di {straight}");

        static float Bounce(float one, float other)
        {
            var motion = Create();
            motion.IsLow = true;
            var (least, most, pelvis) = (float.MaxValue, 0f, Rig.Find("pelvis"));
            for (var turn = 0; turn < 12; turn++)
            {
                Run(motion, 0.5f, turn % 2 == 0 ? one : other, 2.5f, () =>
                {
                    var height = Posed(motion)[pelvis].Position.Y * Scale * 1000f;
                    (least, most) = turn < 2 ? (least, most) : (Math.Min(least, height), Math.Max(most, height));
                });
            }

            return most - least;
        }
    }

    // Un corpo senza la sua corsa corre coi passi della camminata, e il piede a terra resta fermo lo stesso.
    [Fact]
    public void Create_WithoutARun_RunsWithTheStepsOfTheWalk()
    {
        var created = Create(Clips().Where(clip => clip.Name != "run"));
        Assert.True(created.IsSuccess, string.Join('\n', created.Errors));
        CharacterMotion running = created.Value, walking = Create();

        Assert.Equal(walking.Strides[0], running.Strides[3]);
        Run(running, 1f, 0f, RunSpeed, () => { });
        var phase = running.Phase;
        running.Step(Frame, RunSpeed, 0f);
        var moved = running.Phase - phase;
        Assert.Equal(RunSpeed / walking.Strides[0].X * Frame, moved - MathF.Floor(moved), 0.001f);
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

    // In gradi, positivi a sinistra: all'indietro le gambe si girano dalla parte opposta a dove si va. Il bacino fa tutto
    // il loro giro; il busto ne disfa 15° e la testa altri 30°, quindi di lato nessuno dei due torna sulla mira.
    [Theory]
    [InlineData(0f, 0f, 0f, 0f)]
    [InlineData(45f, 45f, 30f, 0f)]
    [InlineData(90f, 90f, 75f, 45f)]
    [InlineData(105f, 105f, 90f, 60f)]
    [InlineData(135f, -45f, -30f, 0f)]
    [InlineData(180f, 0f, 0f, 0f)]
    [InlineData(-135f, 45f, 30f, 0f)]
    [InlineData(-105f, -105f, -90f, -60f)]
    [InlineData(-90f, -90f, -75f, -45f)]
    [InlineData(-45f, -45f, -30f, 0f)]
    public void Step_InEveryDirection_ThePelvisFollowsTheLegsAndTheHeadTheAim(float degrees, float legs, float torso, float head)
    {
        var motion = Create();
        Run(motion, 1f, degrees, Speed, () => { });

        var turns = Turns(motion);
        Assert.Equal(legs, turns.LeftThigh, 2f);
        Assert.Equal(legs, turns.RightThigh, 2f);
        Assert.Equal(legs, turns.Pelvis, 2f);

        // Camminando dritto il busto oscilla di 6° per parte.
        Assert.Equal(torso, turns.Torso, legs == 0f ? 7f : 3f);
        Assert.Equal(head, turns.Head, 3f);
    }

    // Anche mentre si cambia direzione: bacino e cosce girano insieme, e all'anca non c'è torsione.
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
                Assert.True(MathF.Abs(twist) < 4f, $"verso {degrees}° fra bacino ({turns.Pelvis}°) e cosce ({turns.LeftThigh}°) ci sono {twist}°");
                Assert.True(turns.LeftThigh * turns.Pelvis > -4f, $"verso {degrees}° il bacino ({turns.Pelvis}°) gira al contrario delle cosce ({turns.LeftThigh}°)");
            });
        }
    }

    // Ogni cambio di direzione, partenza, fermata, colpo e morte, a ogni fotogramma.
    [Fact]
    public void Step_WhateverHappens_EveryBoneStaysWithinItsLimit()
    {
        var motion = Create();
        motion.CarryWeapon("draw_hip_back", DrawSeconds, Grip, Clear, strikesWithIt: true, Weapons);
        var most = new float[Rig.Names.Count];
        var random = new Random(88);
        for (var change = 0; change < 400; change++)
        {
            if (change % 3 == 0)
            {
                motion.PlayAttack();
            }

            motion.IsArmed = change % 5 == 0;
            motion.IsWeaponDrawn = change % 2 == 0;
            motion.IsDead = change % 10 == 9;
            motion.IsLow = change % 9 is 2 or 3 or 5 or 8;
            motion.IsSliding = motion.IsLow && change % 4 == 1;
            var speed = (change % 7) switch { 0 or 4 => 0f, 1 => 2f, 2 or 6 => RunSpeed, _ => Speed };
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

        hitting.IsArmed = true;
        hitting.PlayAttack();
        Run(walking, 1f / 6f, 0f, Speed, () => { });
        Run(hitting, 1f / 6f, 0f, Speed, () => { });

        Assert.True(hitting.IsAttacking);
        Assert.True(ModelAnimationTests.Degrees(hitting.Rotations[Rig.Find("upper_arm_r")], walking.Rotations[Rig.Find("upper_arm_r")]) > 30f);
        Assert.Equal(Turns(walking).LeftThigh, Turns(hitting).LeftThigh, 2f);
        Assert.True(ModelAnimationTests.Degrees(walking.Rotations[Rig.Find("shin_l")], hitting.Rotations[Rig.Find("shin_l")]) < 0.1f);
        Run(hitting, 1f, 0f, Speed, () => { });
        Assert.False(hitting.IsAttacking);
    }

    // Le armi riposte: il gesto è di busto e braccia, le gambe non se ne accorgono, la testa resta alla mira, e a metà l'arma passa di mano.
    [Theory]
    [InlineData("draw_hip_back", 0f, false)]
    [InlineData("draw_hip_back", Speed, false)]
    [InlineData("draw_hip_back", RunSpeed, false)]
    [InlineData("draw_hip_back", Speed, true)]
    [InlineData("draw_back", 0f, false)]
    [InlineData("draw_back", RunSpeed, false)]
    public void IsWeaponDrawn_TheUpperBodyDrawsIt_AndTheLegsGoOn(string gesture, float speed, bool isLow)
    {
        CharacterMotion plain = Create(), draws = Create();
        foreach (var motion in new[] { plain, draws })
        {
            motion.CarryWeapon(gesture, DrawSeconds, Grip, Clear, strikesWithIt: gesture == "draw_hip_back", gesture == "draw_hip_back" ? Weapons : ClassWeapons.Read("archer"));
            motion.IsLow = isLow;
            Run(motion, 1f, 0f, speed, () => { });
        }

        foreach (var isDrawn in new[] { true, false })
        {
            draws.IsWeaponDrawn = isDrawn;
            var (arm, head, swaps, time) = (0f, 0f, new List<float>(), 0f);
            var before = draws.Rotations.ToArray();
            var wasInHand = draws.IsWeaponInHand;
            Assert.Equal(!isDrawn, wasInHand);
            for (var frame = 0; frame < 46; frame++)
            {
                plain.Step(Frame, speed, 0f);
                draws.Step(Frame, speed, 0f);
                time += Frame;
                foreach (var bone in new[] { "pelvis", "thigh_l", "shin_l", "foot_l", "thigh_r", "shin_r", "foot_r" }.Select(Rig.Find))
                {
                    Assert.Equal(plain.Rotations[bone], draws.Rotations[bone]);
                }

                Assert.Equal(plain.Positions[Rig.Find("pelvis")], draws.Positions[Rig.Find("pelvis")]);
                arm = Math.Max(arm, ModelAnimationTests.Degrees(plain.Rotations[Rig.Find("upper_arm_l")], draws.Rotations[Rig.Find("upper_arm_l")]));
                head = Math.Max(head, MathF.Abs(Turns(plain).Head - Turns(draws).Head));
                for (var bone = 0; bone < before.Length; bone++)
                {
                    // Il gomito della destra si apre mentre la spada esce: passa vicino alla spalla, ed è il momento più svelto.
                    Assert.InRange(ModelAnimationTests.Degrees(before[bone], draws.Rotations[bone]), 0f, Rig.Names[bone] == "forearm_r" ? 80f : 50f);
                    before[bone] = draws.Rotations[bone];
                }

                if (draws.IsWeaponInHand != wasInHand)
                {
                    wasInHand = !wasInHand;
                    swaps.Add(time);
                }
            }

            var middle = DrawSeconds * (isDrawn ? Half : 1f - Half);
            Assert.InRange(Assert.Single(swaps), middle - Frame, middle + (2f * Frame));
            Assert.True(arm > 20f, $"il braccio si muove solo di {arm}°");
            Assert.True(head < 3f, $"la testa si gira di {head}°");
            Assert.Equal(0f, draws.DrawWeight);
            Assert.Equal(plain.Rotations[Rig.Find("upper_arm_l")], draws.Rotations[Rig.Find("upper_arm_l")]);
        }
    }

    // Il colpo non aspetta il gesto: i pugni sono quelli di sempre e l'arma torna al suo posto in fretta; con l'arma già fuori il colpo è il primo,
    // con l'arma nel fodero è quello che la estrae.
    [Theory]
    [InlineData(true, 0f, "attack_draw")]
    [InlineData(true, 0.15f, "attack_draw")]
    [InlineData(true, 0.45f, "attack")]
    [InlineData(false, 0f, "jab_right")]
    [InlineData(false, 0.45f, "jab_right")]
    public void PlayAttack_WithTheWeaponOnTheWrongSide_StrikesAtOnce(bool strikesWithIt, float after, string expected)
    {
        CharacterMotion ready = Create(), away = Create();
        foreach (var motion in new[] { ready, away })
        {
            motion.IsArmed = strikesWithIt;
            motion.CarryWeapon("draw_hip_back", DrawSeconds, Grip, Clear, strikesWithIt, Weapons);
            motion.IsWeaponDrawn = strikesWithIt == (motion == ready);
            Run(motion, 1f, 0f, 0f, () => { });
        }

        away.IsWeaponDrawn = strikesWithIt;
        Run(away, after, 0f, 0f, () => { });
        Run(ready, after, 0f, 0f, () => { });
        away.IsWeaponDrawn = strikesWithIt;
        ready.PlayAttack();
        away.PlayAttack();
        Assert.Equal(expected, away.Hit);
        for (var frame = 1; frame <= 20; frame++)
        {
            ready.Step(Frame, 0f, 0f);
            away.Step(Frame, 0f, 0f);
            if (!strikesWithIt && frame > 3)
            {
                Assert.True(ModelAnimationTests.Degrees(ready.Rotations[Rig.Find("upper_arm_r")], away.Rotations[Rig.Find("upper_arm_r")]) < 0.1f, $"al fotogramma {frame} il pugno non è quello di sempre");
            }

            if (frame > 9)
            {
                Assert.Equal(strikesWithIt, away.IsWeaponInHand);
            }
        }
    }

    // SNZ-358: la pedina di chi tira mostra il tiro come un colpo; chi non colpisce con la sua arma, se la tiene in mano, non la ripone per questo.
    [Fact]
    public void PlayAttack_WithTheBowInHand_KeepsItInHand()
    {
        var motion = Create();
        motion.CarryWeapon("draw_back", DrawSeconds, Grip, Clear, strikesWithIt: false, ClassWeapons.Read("archer"));
        motion.IsWeaponDrawn = true;
        Run(motion, 1f, 0f, 0f, () => { });
        Assert.True(motion.IsWeaponInHand);
        motion.PlayAttack();
        for (var frame = 1; frame <= 60; frame++)
        {
            motion.Step(Frame, 0f, 0f);
            Assert.True(motion.IsWeaponInHand, $"al fotogramma {frame} dopo il tiro l'arco non è in mano");
        }
    }

    // Muore per il colpo che gliela farebbe estrarre, o `after` secondi dentro il gesto: ciò che viaggia è ciò che si vede sul suo corpo, e lo
    // vedono uguale il compagno che c'era, indietro di quanto ci mette la rete, e chi entra dopo.
    [Theory]
    [InlineData(0f, false)]
    [InlineData(0.1f, false)]
    [InlineData(0.35f, true)]
    public void Dead_TheWeaponIsOnTheSameSide_ForEveryone(float after, bool isInHand)
    {
        const int Late = 9;
        var rule = new WeaponDraw(new CombatParameters(0.5, SheatheAfterSeconds: 8, DrawSeconds, Grip, Clear, HitStopSeconds: 0, HeavyHitStopSeconds: 0, HitCameraDegrees: 0, AimingPace: 0.6, ChargeSeconds: 0.8, LeastCharge: 0.2, HeldAttackSeconds: 0.6, HeldAttackWindowSeconds: 0.25, SpentSlowdown: 2, StrikeTurnRange: 3, StrikeTurnArcDegrees: 140, StrikeTurnDegreesPerSecond: 720, StrikeTurnHoldSeconds: 0.7, AbilitySlots: 4, DrinkSeconds: 1, DrinkPace: 0.5, PotionHealSeconds: 4, PotionHealTickSeconds: 0.5), strikesWithIt: true);
        CharacterMotion own = Create(), companion = Create(), newcomer = Create();
        foreach (var one in new[] { own, companion, newcomer })
        {
            one.CarryWeapon("draw_hip_back", DrawSeconds, Grip, Clear, strikesWithIt: true, Weapons);
        }

        Queue<bool> onTheWay = new(Enumerable.Repeat(false, Late));
        void Pass(float seconds, bool isDead)
        {
            for (var time = 0f; time < seconds - 0.001f; time += Frame)
            {
                rule.Step(Frame, isDead, own.IsWeaponInHand);
                (own.IsWeaponDrawn, own.IsDead) = (rule.IsDrawn, isDead);
                own.Step(Frame, 0f, 0f);
                onTheWay.Enqueue(own.IsWeaponDrawn);
                (companion.IsWeaponDrawn, companion.IsDead) = (onTheWay.Dequeue(), isDead); // la morte non aspetta l'interpolazione degli stati
                companion.Step(Frame, 0f, 0f);
            }
        }

        Pass(0.5f, isDead: false);
        rule.Hurt();
        Pass(after, isDead: false);
        rule.Hurt();
        Pass(1.5f, isDead: true);
        (newcomer.IsWeaponDrawn, newcomer.IsDead) = (rule.IsDrawn, true);
        newcomer.Step(Frame, 0f, 0f);
        Assert.Equal((isInHand, isInHand, isInHand, isInHand), (own.IsWeaponInHand, rule.IsDrawn, companion.IsWeaponInHand, newcomer.IsWeaponInHand));
    }

    // Mai a metà: chi compare, chi muore e chi torna in vita ha l'arma da una parte o dall'altra, senza gesto; e chi cambia idea torna indietro.
    [Fact]
    public void IsWeaponInHand_IsNeverHalfway()
    {
        var motion = Create();
        motion.CarryWeapon("draw_hip_back", DrawSeconds, Grip, Clear, strikesWithIt: true, Weapons);
        motion.IsWeaponDrawn = true;
        motion.Step(Frame, 0f, 0f);
        Assert.Equal((true, 0f), (motion.IsWeaponInHand, motion.DrawWeight));

        motion.IsWeaponDrawn = false;
        Run(motion, 0.1f, 0f, 0f, () => { });
        Assert.True(motion.DrawWeight > 0f);
        motion.IsWeaponDrawn = true;
        Run(motion, 0.15f, 0f, 0f, () => Assert.True(motion.IsWeaponInHand));
        Assert.Equal(0f, motion.DrawWeight);

        motion.IsWeaponDrawn = false;
        Run(motion, 0.1f, 0f, 0f, () => { });
        motion.IsDead = true;
        motion.IsWeaponDrawn = motion.IsWeaponInHand; // come fa WeaponDraw
        Run(motion, 2f, 0f, 0f, () => Assert.True(motion.IsWeaponInHand));
        Assert.Equal(0f, motion.DrawWeight);
        (motion.IsDead, motion.IsWeaponDrawn) = (false, false);
        motion.Step(Frame, 0f, 0f);
        Assert.Equal((false, 0f), (motion.IsWeaponInHand, motion.DrawWeight));

        // Un gesto che non c'è: l'arma passa di mano lo stesso, e la posa non cambia.
        motion.CarryWeapon("draw_tail", DrawSeconds, Grip, Clear, strikesWithIt: true, Weapons);
        motion.Step(Frame, 0f, 0f);
        motion.IsWeaponDrawn = true;
        Run(motion, DrawSeconds, 0f, 0f, () => Assert.Equal(0f, motion.DrawWeight));
        Assert.True(motion.IsWeaponInHand);
    }

    // A mani nude: destro, sinistro e via così, anche cliccando prima della fine; dopo una pausa di nuovo il destro.
    [Fact]
    public void PlayAttack_WithoutAWeapon_AlternatesTheFistsAndStartsAgainFromTheRight()
    {
        var motion = Create();
        foreach (var (after, expected) in new[] { (0f, "jab_right"), (0.5f, "jab_left"), (0.2f, "jab_right"), (0.8f, "jab_left"), (1.2f, "jab_right") })
        {
            Run(motion, after, 0f, 0f, () => { });
            motion.PlayAttack();
            Assert.Equal(expected, motion.Hit);
        }

        // Con l'arma il colpo è il suo, e toglierla fa ripartire dal destro.
        motion.IsArmed = true;
        motion.PlayAttack();
        Assert.Equal("attack", motion.Hit);
        motion.IsArmed = false;
        motion.PlayAttack();
        Assert.Equal("jab_right", motion.Hit);
        Run(motion, 2f, 0f, 0f, () => { });
        Assert.False(motion.IsAttacking);
    }

    [Theory]
    [InlineData("hand_r", "hand_l")]
    [InlineData("hand_l", "hand_r")]
    public void PlayAttack_AFist_HitsWithItsHand_AndStandingItMovesTheWholeBody(string fist, string other)
    {
        var motion = Create();
        Run(motion, 1f, 0f, 0f, () => { });
        if (fist == "hand_l")
        {
            motion.PlayAttack();
            Run(motion, 0.45f, 0f, 0f, () => { });
        }

        var thigh = motion.Rotations[Rig.Find("thigh_l")];
        motion.PlayAttack();
        Run(motion, 0.13f, 0f, 0f, () => { });

        var posed = Posed(motion);
        var ahead = (posed[Rig.Find(other)].Position.Z - posed[Rig.Find(fist)].Position.Z) * Scale;
        Assert.True(ahead > 0.25f, $"{fist} è avanti all'altra di {ahead} m");
        Assert.Equal(fist == "hand_r" ? 20f : -20f, Turns(motion).Pelvis, 2f);
        Assert.Equal(0f, Turns(motion).Head, 3f);
        Assert.True(ModelAnimationTests.Degrees(thigh, motion.Rotations[Rig.Find("thigh_l")]) > 3f, "da fermi le gambe non seguono il pugno");
    }

    // Camminando il bacino aggiunge metà del suo giro, e le gambe restano dove le porta la camminata.
    [Theory]
    [InlineData(0f)]
    [InlineData(45f)]
    [InlineData(180f)]
    [InlineData(-90f)]
    public void PlayAttack_AFistWhileWalking_LeavesTheLegsToTheWalk(float degrees)
    {
        CharacterMotion walking = Create(), hitting = Create();
        foreach (var motion in new[] { walking, hitting })
        {
            Run(motion, 1f, degrees, Speed, () => { });
        }

        hitting.PlayAttack();
        Run(walking, 0.15f, degrees, Speed, () => { });
        Run(hitting, 0.15f, degrees, Speed, () => { });

        var (walk, hit) = (Turns(walking), Turns(hitting));
        Assert.Equal(10f, hit.Pelvis - walk.Pelvis, 2f);
        Assert.Equal(walk.LeftThigh, hit.LeftThigh, 2f);
        Assert.Equal(walk.RightThigh, hit.RightThigh, 2f);
        Assert.True(ModelAnimationTests.Degrees(walking.Rotations[Rig.Find("shin_l")], hitting.Rotations[Rig.Find("shin_l")]) < 0.1f);
        Assert.True(MathF.Abs(hit.Head) < MathF.Abs(walk.Head) + 12f, $"la testa va a {hit.Head}°, senza pugno {walk.Head}°");
    }

    // Cliccando a ripetizione, a qualunque ritmo, con e senza arma, fermi o camminando: nessun osso fa più strada in un
    // fotogramma di quanta ne fa il pugno da solo, se non di poco.
    [Theory]
    [InlineData(0f, false)]
    [InlineData(Speed, false)]
    [InlineData(0f, true)]
    [InlineData(Speed, true)]
    public void PlayAttack_AgainAndAgain_NothingJumps(float speed, bool armed)
    {
        var most = 0f;
        foreach (var every in new[] { 0.07f, 0.1f, 0.15f, 0.2f, 0.3f, 0.45f, 0.6f, 1f, 1.1f })
        {
            var motion = Create();
            motion.IsArmed = armed;
            Run(motion, 1f, 0f, speed, () => { });
            var before = motion.Rotations.ToArray();
            for (var hit = 0; hit < 8; hit++)
            {
                motion.PlayAttack();
                Run(motion, every, 0f, speed, () =>
                {
                    for (var bone = 0; bone < before.Length; bone++)
                    {
                        var step = ModelAnimationTests.Degrees(before[bone], motion.Rotations[bone]);
                        most = Math.Max(most, step);
                        Assert.True(step < 45f, $"ogni {every} s {Rig.Names[bone]} salta di {step}° in un fotogramma");
                        before[bone] = motion.Rotations[bone];
                    }
                });
            }
        }

        output.WriteLine($"al più {most:0}° in un fotogramma");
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

    // SNZ-203 con le clip di SNZ-205: da KO cade con ko_fall e resta a terra con ko_idle, non come da morto; muovendosi striscia con
    // ko_crawl, al passo della clip; rialzato si alza con ko_rise, e alla fine è in piedi.
    [Fact]
    public void IsDown_FallsWithTheKnockoutClips_CrawlsAtTheClipPace_AndRisesWhenRescued()
    {
        var (dead, down) = (Create(), Create());
        dead.IsDead = true;
        down.IsDown = true;
        var head = Rig.Find("head");
        var fall = ClipOf(CharacterMotion.KoFall);
        Run(down, fall.Length / 2f, 0f, 0f, () => { });
        Assert.True(Near(down, fall, fall.Length / 2f), "a metà caduta non è nella posa di ko_fall");
        Run(dead, 3f, 0f, 0f, () => { });
        Run(down, 3f - (fall.Length / 2f), 0f, 0f, () => { });
        Assert.True(Posed(down)[head].Position.Y * Scale < 0.6f, $"da KO la testa è a {Posed(down)[head].Position.Y * Scale} m");
        Assert.True(Vector3.Distance(Posed(dead)[head].Position, Posed(down)[head].Position) > 0.01f, "da KO sta come da morto");

        var crawl = ClipOf(CharacterMotion.KoCrawl);
        Assert.InRange(down.CrawlSpeed, 0.18f, 0.22f);
        var hand = Rig.Find("forearm_l");
        var (most, least) = (float.MinValue, float.MaxValue);
        Run(down, crawl.Length, 0f, down.CrawlSpeed, () =>
        {
            var z = Posed(down)[hand].Position.Z;
            (most, least) = (Math.Max(most, z), Math.Min(least, z));
        });
        Assert.True(most - least > 0.05f, $"strisciando il braccio non va avanti e indietro ({least}…{most})");
        Assert.True(Posed(down)[head].Position.Y * Scale < 0.6f, "strisciando si alza");

        down.IsDown = false;
        var rise = ClipOf(CharacterMotion.KoRise);
        Run(down, rise.Length / 2f, 0f, 0f, () => { });
        Assert.True(Near(down, rise, rise.Length / 2f), "a metà del rialzarsi non è nella posa di ko_rise");
        Run(down, rise.Length, 0f, 0f, () => { });
        Assert.True(Posed(down)[head].Position.Y * Scale > 1.2f);
    }

    // SNZ-203: chi rianima s'inginocchia con revive, e smesso torna in piedi.
    [Fact]
    public void IsReviving_KneelsWithTheReviveClip_AndStandsUpAfter()
    {
        var motion = Create();
        var head = Rig.Find("head");
        Run(motion, 0.5f, 0f, 0f, () => { });
        var standing = Posed(motion)[head].Position.Y;
        motion.IsReviving = true;
        Run(motion, 1f, 0f, 0f, () => { });
        Assert.True(Posed(motion)[head].Position.Y < standing - 0.3f / Scale, $"rianimando la testa è a {Posed(motion)[head].Position.Y * Scale} m");
        motion.IsReviving = false;
        Run(motion, 1f, 0f, 0f, () => { });
        Assert.True(Math.Abs(Posed(motion)[head].Position.Y - standing) < 0.05f / Scale);
    }

    // SNZ-92: chi entra in una partita non vede cadere chi era già morto.
    [Fact]
    public void LieDown_IsOnTheGroundAtTheFirstStep_AsAfterTheFall()
    {
        var (fallen, lying) = (Create(), Create());
        fallen.IsDead = true;
        Run(fallen, 5f, 0f, 0f, () => { });

        lying.LieDown();
        lying.Step(Frame, 0f, 0f);

        for (var bone = 0; bone < Rig.Names.Count; bone++)
        {
            Assert.True(Vector3.Distance(Posed(fallen)[bone].Position, Posed(lying)[bone].Position) < 0.001f, Rig.Names[bone]);
        }

        lying.IsDead = false;
        Run(lying, 1f, 0f, 0f, () => { });
        Assert.True(Posed(lying)[Rig.Find("head")].Position.Y * Scale > 1.2f);
    }

    [Fact]
    public void Create_WithoutAnAnimation_NamesIt()
    {
        var result = Create(Clips().Where(clip => clip.Name != "walk_left"));

        Assert.Contains("walk_left", Assert.Single(result.Errors).Detail, StringComparison.Ordinal);
    }

    // Se nessun punto della suola tocca terra il passo è lungo zero, e la posa non sarebbe più un numero.
    [Theory]
    [InlineData("walk", true)]
    [InlineData("run", false)]
    [InlineData("crouch_walk", true)]
    [InlineData("walk_left", true)]
    [InlineData("walk_right", false)]
    public void Create_WithAWalkThatGoesNowhere_NamesIt(string name, bool isLifted)
    {
        var pelvis = Rig.Find("pelvis");
        var result = Create(Clips().Select(clip => clip.Name != name ? clip : isLifted ? Lifted(clip) : Empty(clip)));

        Assert.False(result.IsSuccess);
        Assert.StartsWith(name + ":", Assert.Single(result.Errors).Detail, StringComparison.Ordinal);

        PoseClip Lifted(PoseClip clip) => clip with
        {
            Positions = [.. clip.Positions.Select((positions, bone) => bone != pelvis ? positions
                : [.. Enumerable.Range(0, PoseClip.FrameCount(clip.Length)).Select(frame => (positions?[frame] ?? Vector3.Zero) + (Vector3.UnitY * 0.3f / 16f))])],
        };

        static PoseClip Empty(PoseClip clip) => clip with
        {
            Rotations = new Quaternion[clip.Rotations.Count][],
            Positions = new Vector3[clip.Positions.Count][],
        };
    }

    // SNZ-243: con la pergamena in mano busto e braccia la estraggono (map_draw) e la tengono (map_hold), e le gambe camminano come prima;
    // ripostala (map_stow), la posa torna quella di prima. Chi non ha le clip della mappa non cambia posa.
    [Fact]
    public void IsHoldingMap_DrawsHoldsAndStowsTheMapOverTheStep_AndWithoutTheClipsNothingChanges()
    {
        var withoutClips = Create(Clips().Where(clip => !clip.Name.StartsWith("map_", StringComparison.Ordinal)));
        Assert.True(withoutClips.IsSuccess, string.Join('\n', withoutClips.Errors));
        var (motion, plain, without) = (Create(), Create(), withoutClips.Value);
        (without.WalkSpeed, without.RunSpeed, without.SlideSeconds, without.DashSeconds) = (Speed, RunSpeed, SlideSeconds, DashSeconds);
        (without.TakeOffSpeed, without.FlightSeconds) = (TakeOff, 2f * TakeOff / 15f);
        var (arm, thigh) = (Rig.Find("upper_arm_r"), Rig.Find("thigh_l"));
        var (draw, stow) = (ClipOf(CharacterMotion.MapDraw), ClipOf(CharacterMotion.MapStow));
        void All(float seconds)
        {
            Run(motion, seconds, 0f, 2f, () => { });
            Run(plain, seconds, 0f, 2f, () => { });
            Run(without, seconds, 0f, 2f, () => { });
        }

        Assert.Null(motion.MapGesture);
        motion.IsHoldingMap = true;
        without.IsHoldingMap = true;
        All(0.2f);
        Assert.Equal(CharacterMotion.MapDraw, motion.MapGesture);
        Assert.InRange(motion.MapTime, 0.15f, 0.25f);
        All(draw.Length + 0.3f);
        Assert.Equal(CharacterMotion.MapHold, motion.MapGesture);
        Assert.Equal(1f, motion.MapWeight);
        Assert.True(Between(motion.Rotations[arm], plain.Rotations[arm]) > 5f, "le braccia non tengono la pergamena");
        Assert.True(Between(motion.Rotations[thigh], plain.Rotations[thigh]) < 0.5f, "le gambe non camminano come prima");
        Assert.Null(without.MapGesture);
        Assert.Equal(0f, without.MapWeight);
        Assert.True(Between(without.Rotations[arm], plain.Rotations[arm]) < 0.01f, "senza le clip della mappa la posa è cambiata");

        // Riponendola la posa resta finché map_stow non finisce, poi torna quella di prima.
        motion.IsHoldingMap = false;
        All(0.2f);
        Assert.Equal(CharacterMotion.MapStow, motion.MapGesture);
        Assert.Equal(1f, motion.MapWeight);
        All(stow.Length + 0.5f);
        Assert.Null(motion.MapGesture);
        Assert.Equal(0f, motion.MapWeight);
        Assert.True(Between(motion.Rotations[arm], plain.Rotations[arm]) < 0.5f, "ripostala, le braccia non tornano");
    }

    // SNZ-276: al lavoro a mano busto e braccia fanno le pose della Fucina (base_fucina, SNZ-277): la clip riparte a ogni gesto e si ferma
    // sull'ultima posa, entrando e uscendo sfumata; le gambe restano quelle del passo. Smesso il lavoro, la posa torna quella di prima; chi non
    // ha le clip della Fucina, o una clip che non c'è, non cambia posa.
    [Fact]
    public void PlayForge_PosesTheArmsWithTheForgeClips_AndStopForgeGivesThemBack()
    {
        var withForge = Create(Clips().Concat(ForgeClips()));
        Assert.True(withForge.IsSuccess, string.Join('\n', withForge.Errors));
        var (motion, plain, without) = (withForge.Value, Create(), Create());
        foreach (var one in new[] { motion })
        {
            (one.WalkSpeed, one.RunSpeed, one.SlideSeconds, one.DashSeconds) = (Speed, RunSpeed, SlideSeconds, DashSeconds);
            (one.TakeOffSpeed, one.FlightSeconds) = (TakeOff, 2f * TakeOff / 15f);
        }

        var (arm, thigh) = (Rig.Find("upper_arm_r"), Rig.Find("thigh_l"));
        var hammer = ForgeClips().Single(clip => clip.Name == CharacterMotion.ForgeHammer);
        void All(float seconds)
        {
            Run(motion, seconds, 0f, 0f, () => { });
            Run(plain, seconds, 0f, 0f, () => { });
            Run(without, seconds, 0f, 0f, () => { });
        }

        Assert.Null(motion.ForgeGesture);
        motion.PlayForge(CharacterMotion.ForgeHammer);
        without.PlayForge(CharacterMotion.ForgeHammer);
        All(0.05f);
        Assert.Equal(CharacterMotion.ForgeHammer, motion.ForgeGesture);
        Assert.InRange(motion.ForgeTime, 0.03f, 0.07f);
        All(hammer.Length + 0.5f);
        Assert.Equal(1f, motion.ForgeWeight);
        Assert.Equal(hammer.Length, motion.ForgeTime, 3);
        var wanted = hammer.Rotation(arm, hammer.Length) ?? Quaternion.Identity;
        Assert.True(Between(motion.Rotations[arm], wanted) < 1f, "il braccio non è nell'ultima posa della martellata");
        Assert.True(Between(motion.Rotations[arm], plain.Rotations[arm]) > 5f, "il braccio non lavora");
        Assert.True(Between(motion.Rotations[thigh], plain.Rotations[thigh]) < 0.5f, "le gambe non stanno come prima");
        Assert.Null(without.ForgeGesture);
        Assert.True(Between(without.Rotations[arm], plain.Rotations[arm]) < 0.01f, "senza le clip della Fucina la posa è cambiata");

        // Un gesto nuovo riparte dall'inizio; una clip che non c'è non cambia niente.
        motion.PlayForge(CharacterMotion.ForgeHammer);
        All(0.05f);
        Assert.InRange(motion.ForgeTime, 0.03f, 0.07f);
        motion.PlayForge("forge_nothing");
        Assert.Equal(CharacterMotion.ForgeHammer, motion.ForgeGesture);

        motion.StopForge();
        All(0.5f);
        Assert.Null(motion.ForgeGesture);
        Assert.Equal(0f, motion.ForgeWeight);
        Assert.True(Between(motion.Rotations[arm], plain.Rotations[arm]) < 0.5f, "smesso il lavoro, il braccio non torna");
    }

    // SNZ-377 (nota del revisore): chi cammina fra le postazioni ha le braccia del passo, anche visto da un altro PC, dove la velocità viene
    // dalle posizioni e il minigioco non c'è: camminando la posa del lavoro esce sfumando; fermi alla postazione un gesto la riporta.
    [Fact]
    public void Walking_TakesTheArmsOutOfTheWorkPose_AndAGestureAtTheStationBringsItBack()
    {
        var withForge = Create(Clips().Concat(ForgeClips()));
        Assert.True(withForge.IsSuccess, string.Join('\n', withForge.Errors));
        var (motion, plain) = (withForge.Value, Create());
        foreach (var one in new[] { motion, plain })
        {
            (one.WalkSpeed, one.RunSpeed, one.SlideSeconds, one.DashSeconds) = (Speed, RunSpeed, SlideSeconds, DashSeconds);
            (one.TakeOffSpeed, one.FlightSeconds) = (TakeOff, 2f * TakeOff / 15f);
        }

        var arm = Rig.Find("upper_arm_r");
        motion.PlayForge(CharacterMotion.ForgeHammer);
        Run(motion, 1f, 0f, 0f, () => { });
        Assert.Equal(1f, motion.ForgeWeight);

        Run(motion, 1f, 0f, Speed / 2, () => { });
        Run(plain, 1f, 0f, 0f, () => { });
        Run(plain, 1f, 0f, Speed / 2, () => { });
        Assert.Null(motion.ForgeGesture);
        Assert.Equal(0f, motion.ForgeWeight);
        Assert.True(Between(motion.Rotations[arm], plain.Rotations[arm]) < 0.5f, "camminando il braccio resta nella posa del lavoro");

        // Arrivando, mentre il passo rallenta, la posa della postazione resta; un passo piccolo, come quelli di chi lavora fermo visto da
        // fuori, non la toglie.
        motion.HoldForge(CharacterMotion.ForgeHammer);
        Run(motion, 0.2f, 0f, Speed / 2, () => { });
        Run(motion, 1f, 0f, 0.1f, () => { });
        Assert.Equal((CharacterMotion.ForgeHammer, 1f), (motion.ForgeGesture, motion.ForgeWeight));
    }

    // SNZ-243: ripensandoci a metà, il gesto contrario riparte dalla stessa posa (map_stow è map_draw al contrario), non dall'inizio.
    [Fact]
    public void IsHoldingMap_ChangedHalfway_TurnsBackFromTheSamePose()
    {
        var motion = Create();
        var draw = ClipOf(CharacterMotion.MapDraw);
        motion.IsHoldingMap = true;
        Run(motion, draw.Length + 0.5f, 0f, 0f, () => { });
        motion.IsHoldingMap = false;
        Run(motion, 0.2f, 0f, 0f, () => { });
        var stowed = motion.MapTime;
        motion.IsHoldingMap = true;
        Run(motion, Frame, 0f, 0f, () => { });

        Assert.Equal(CharacterMotion.MapDraw, motion.MapGesture);
        Assert.Equal(draw.Length - stowed + Frame, motion.MapTime, 0.02f);
    }

    // Cammina per due secondi e guarda i quattro dopo. Il piede a terra ruota sul punto che appoggia, e il punto
    // cambia quando si alza il tallone: di ogni fotogramma conta quello che tocca terra e si sposta di meno. Dà la
    // somma più grande in un appoggio solo, tolto il ventesimo di secondo in cui il piede arriva o parte.
    // SNZ-190: lo scudo alzato mette busto e braccia in guardia e le gambe continuano a camminare; il colpo parato e la parata perfetta tornano
    // in guardia; giù, la posa è quella di prima, e a scudo giù parare non fa niente.
    [Fact]
    public void IsGuarding_RaisesTheShieldOverTheStep_AndBlockAndParryGoBackToTheGuard()
    {
        var (motion, plain) = (Create(), Create());
        var (arm, thigh) = (Rig.Find("upper_arm_l"), Rig.Find("thigh_l"));
        motion.IsGuarding = true;
        Run(motion, 0.5f, 0f, 2f, () => { });
        Run(plain, 0.5f, 0f, 2f, () => { });

        Assert.Equal((1f, "shield_hold"), (motion.ShieldWeight, motion.Shield));
        Assert.True(Between(motion.Rotations[arm], plain.Rotations[arm]) > 10f, "il braccio dello scudo non è in guardia");
        Assert.True(Between(motion.Rotations[thigh], plain.Rotations[thigh]) < 0.5f, "le gambe non camminano come prima");

        motion.PlayParry();
        Assert.Equal("shield_parry", motion.Shield);
        Run(motion, 0.35f, 0f, 0f, () => { });
        Assert.Equal("shield_hold", motion.Shield);
        motion.PlayBlock();
        Assert.Equal("shield_block", motion.Shield);

        motion.IsGuarding = false;
        Run(motion, 0.3f, 0f, 0f, () => { });
        Assert.Equal((0f, (string?)null), (motion.ShieldWeight, motion.Shield));
        motion.PlayParry();
        Assert.Null(motion.Shield);
    }

    private static float Between(Quaternion a, Quaternion b) => BendLimits.Angle(Quaternion.Conjugate(a) * b);

    private static float Slide(float degrees, float speed, out float lowest, out float pace, bool isLow = false)
    {
        var motion = Create();
        motion.IsLow = isLow;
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

    private static void Run(CharacterMotion motion, float seconds, float degrees, float speed, Action afterEach, float frame = Frame)
    {
        var way = float.DegreesToRadians(degrees);
        for (var time = 0f; time < seconds; time += frame)
        {
            motion.Step(frame, MathF.Cos(way) * speed, MathF.Sin(way) * speed);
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

    private static PoseClip ClipOf(string name) => Clips().Single(clip => clip.Name == name);

    // Il busto girato come lo gira la clip all'istante dato, a pochi gradi.
    // SNZ-284: nel Laboratorio (base_laboratorio, SNZ-285) il pestello e il mestolo girano in ciclo, e il soffietto della sinistra va una volta
    // sopra il mestolo: la destra resta dov'è, la sinistra si muove, poi torna quella del mestolo.
    [Fact]
    public void TheLaboratoryClips_GoOncePerGesture_AndTheBellowsGoOverTheLadleWithTheLeftArmOnly()
    {
        var created = Create(Clips().Concat(LaboratoryClips()));
        Assert.True(created.IsSuccess, string.Join('\n', created.Errors));
        var motion = created.Value;
        (motion.WalkSpeed, motion.RunSpeed, motion.SlideSeconds, motion.DashSeconds) = (Speed, RunSpeed, SlideSeconds, DashSeconds);
        (motion.TakeOffSpeed, motion.FlightSeconds) = (TakeOff, 2f * TakeOff / 15f);
        var grind = LaboratoryClips().Single(clip => clip.Name == CharacterMotion.AlchGrind);
        Assert.True(grind.Loops);

        // SNZ-377: anche una clip in ciclo fa un giro solo per gesto, e si ferma lì finché il giocatore non dà un altro colpo.
        motion.PlayForge(CharacterMotion.AlchGrind);
        Assert.False(motion.IsForgeDone);
        Run(motion, grind.Length + 0.2f, 0f, 0f, () => { });
        Assert.Equal(CharacterMotion.AlchGrind, motion.ForgeGesture);
        Assert.Equal(grind.Length, motion.ForgeTime, 3);
        Assert.True(motion.IsForgeDone);

        var (left, right) = (Rig.Find("upper_arm_l"), Rig.Find("upper_arm_r"));
        var stir = LaboratoryClips().Single(clip => clip.Name == CharacterMotion.AlchStir);
        motion.PlayForge(CharacterMotion.AlchStir);
        Run(motion, 0.2f, 0f, 0f, () => { });
        motion.PlayForgeOver(CharacterMotion.AlchBlow);
        Run(motion, 0.1f, 0f, 0f, () => { });
        Assert.Equal((CharacterMotion.AlchStir, CharacterMotion.AlchBlow), (motion.ForgeGesture, motion.ForgeOver));
        var blow = LaboratoryClips().Single(clip => clip.Name == CharacterMotion.AlchBlow);
        Assert.True(Between(motion.Rotations[left], blow.Rotation(left, 0.1f) ?? Quaternion.Identity) < 1f, "il soffietto non muove la sinistra");
        Run(motion, 0.4f, 0f, 0f, () => { });
        Assert.Null(motion.ForgeOver);
        Assert.True(Between(motion.Rotations[right], stir.Rotation(right, motion.ForgeTime) ?? Quaternion.Identity) < 2f, "finito il soffietto la destra non mescola più");
        Assert.True(Between(motion.Rotations[left], stir.Rotation(left, motion.ForgeTime) ?? Quaternion.Identity) < 2f, "finito il soffietto la sinistra non torna al mestolo");
    }

    // SNZ-377: arrivati alla postazione lo strumento è in mano nella prima posa del gesto, fermo: si muove solo col comando del giocatore.
    [Fact]
    public void HoldForge_ShowsTheFirstPoseOfTheGesture_AndStaysStillUntilAGesture()
    {
        var created = Create(Clips().Concat(ForgeClips()).Concat(LaboratoryClips().Where(clip => clip.Name.StartsWith("alch_", StringComparison.Ordinal))));
        Assert.True(created.IsSuccess, string.Join('\n', created.Errors));
        var motion = created.Value;
        (motion.WalkSpeed, motion.RunSpeed, motion.SlideSeconds, motion.DashSeconds) = (Speed, RunSpeed, SlideSeconds, DashSeconds);
        (motion.TakeOffSpeed, motion.FlightSeconds) = (TakeOff, 2f * TakeOff / 15f);
        foreach (var clip in new[] { CharacterMotion.ForgeHammer, CharacterMotion.ForgeBellows, CharacterMotion.AlchGrind, CharacterMotion.AlchStir })
        {
            motion.HoldForge(clip);
            Run(motion, 1.5f, 0f, 0f, () => { });
            Assert.Equal((clip, 0f, 1f), (motion.ForgeGesture, motion.ForgeTime, motion.ForgeWeight));
            Assert.True(motion.IsForgeDone, $"{clip} tenuta conta come un gesto in corso");

            motion.PlayForge(clip);
            Run(motion, 0.1f, 0f, 0f, () => { });
            Assert.InRange(motion.ForgeTime, 0.05f, 0.15f);
            Assert.False(motion.IsForgeDone);
        }

        motion.HoldForge("forge_nothing");
        Assert.Equal(CharacterMotion.AlchStir, motion.ForgeGesture);
    }

    // Le pose del lavoro a mano nel Laboratorio (SNZ-285), con lo stesso scheletro.
    private static IEnumerable<PoseClip> LaboratoryClips()
    {
        var read = BlockModelReader.Read("base_laboratorio.bbmodel", File.ReadAllText(Path.Combine(RepositoryPaths.Models, "base_laboratorio.bbmodel")));
        Assert.True(read.IsSuccess, string.Join('\n', read.Errors));
        Assert.Equal(Rig.Names, read.Value.Bones.Select(bone => bone.Name));
        return read.Value.Animations.Select(animation => PoseClips.Sample(read.Value, animation));
    }

    private static bool Near(CharacterMotion motion, PoseClip clip, float time)
    {
        var bone = Rig.Find("torso");
        var wanted = clip.Rotation(bone, time) ?? Quaternion.Identity;
        return MathF.Abs(Quaternion.Dot(wanted, motion.Rotations[bone])) > 0.99f;
    }

    // Le pose del lavoro a mano (SNZ-277), con lo stesso scheletro.
    private static IEnumerable<PoseClip> ForgeClips()
    {
        var read = BlockModelReader.Read("base_fucina.bbmodel", File.ReadAllText(Path.Combine(RepositoryPaths.Models, "base_fucina.bbmodel")));
        Assert.True(read.IsSuccess, string.Join('\n', read.Errors));
        Assert.Equal(Rig.Names, read.Value.Bones.Select(bone => bone.Name));
        return read.Value.Animations.Select(animation => PoseClips.Sample(read.Value, animation));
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
        (created.Value.WalkSpeed, created.Value.RunSpeed, created.Value.SlideSeconds) = (Speed, RunSpeed, SlideSeconds);
        created.Value.DashSeconds = DashSeconds;
        (created.Value.TakeOffSpeed, created.Value.FlightSeconds) = (TakeOff, 2f * TakeOff / 15f);
        return created.Value;
    }

    private static Sanzen.Core.Common.Result<CharacterMotion> Create(IEnumerable<PoseClip> clips)
    {
        var surface = Assert.Single(ModelMeshBuilder.Build(Body));
        return CharacterMotion.Create(Rig, clips, surface.Positions, surface.Bones, surface.Weights, Scale, SceneSettings());
    }

    // Le stesse regolazioni del gioco, lette dalla scena.
    internal static MotionSettings SceneSettings()
    {
        var scene = File.ReadAllText(Path.Combine(RepositoryPaths.Root, "gioco", "scenes", "gameplay", "character_animator.tscn"));
        var values = Setting().Matches(scene).ToDictionary(
            match => match.Groups[1].Value, match => float.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture));
        return new MotionSettings(
            values["TurnFromSpeed"], values["TurnFullSpeed"], values["TurnSeconds"], values["PelvisShare"], values["PelvisMaxDegrees"],
            values["BlendSeconds"], values["CrouchSeconds"], values["SlideInSeconds"], values["SlideOutSeconds"], values["DashInSeconds"], values["DashOutSeconds"], values["AirInSeconds"], values["AirOutSeconds"], values["RunAboveShare"], values["WalkBelowShare"], values["MinPace"], values["MaxPace"], values["AttackFadeInSeconds"], values["AttackFadeOutSeconds"],
            values["ComboSeconds"], values["GuardSeconds"], values["GuardFadeOutSeconds"], values["JabPelvisShare"]);
    }

    [GeneratedRegex(@"(?m)^(\w+) = ([\d.]+)\r?$")]
    private static partial Regex Setting();
}
