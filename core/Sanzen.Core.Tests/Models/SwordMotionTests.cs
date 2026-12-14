using System.Numerics;
using Sanzen.Core.Models;
using Sanzen.Core.Tests.Support;
using Xunit;
using Xunit.Abstractions;

namespace Sanzen.Core.Tests.Models;

/// <summary>
/// I colpi con la spada, e l'estrarre e il riporre (ARCHITETTURA §7.4), guardati sulla lama: dov'è, dove va e che cosa incontra. Le armi e i loro
/// posti sono quelli delle scene delle classi, i tempi quelli di <c>parametri.json</c>.
/// </summary>
public class SwordMotionTests(ITestOutputHelper output)
{
    private const float Scale = 0.75f;
    private const float Frame = 1f / 60f;
    private const float DrawSeconds = 0.65f;
    private const float Grip = 0.3f;
    private const float Clear = 0.55f;

    // La lama, dall'elsa alla punta, in metri del modello lungo il suo verso.
    private const float BladeFrom = 3.5f / 16f;
    private const float BladeTo = 18f / 16f;

    private static readonly BlockModel Body = BlockModelReaderTests.ReadBase();
    private static readonly PoseRig Rig = PoseRig.Of(Body);
    private static readonly IReadOnlyList<CarriedWeapon> Warrior = ClassWeapons.Read("warrior");
    private static readonly IReadOnlyList<CarriedWeapon> Archer = ClassWeapons.Read("archer");

    // Il corpo che la lama non attraversa: non il braccio che la porta.
    private static readonly string[] Trunk = ["pelvis", "torso", "head", "thigh_l", "shin_l", "foot_l", "thigh_r", "shin_r", "foot_r", "upper_arm_l"];

    private static readonly string[] Cuts = ["attack", "attack_2", "attack_3", "attack_draw"];

    public static TheoryData<string> AllCuts => [.. Cuts];

    // In due o tre fotogrammi a 24 al secondo, dopo una caricata breve; e poi la lama si ferma di netto.
    [Theory]
    [MemberData(nameof(AllCuts))]
    public void ACut_IsQuickAfterAShortWindUp_AndStopsDead(string cut)
    {
        var motion = Strike(cut);
        var tips = new List<(float Time, float Speed)>();
        var (before, time, cutting) = (Tip(motion), 0f, new List<float>());
        for (var step = 0; step < 120; step++)
        {
            motion.Step(1f / 240f, 0f, 0f);
            time += 1f / 240f;
            var tip = Tip(motion);
            tips.Add((time, (tip - before).Length() * 240f));
            before = tip;
            if (motion.IsCutting)
            {
                cutting.Add(time);
            }
        }

        var most = tips.Max(tip => tip.Speed);
        output.WriteLine($"{cut}: la punta a {most:0} m/s, taglio da {cutting[0]:0.000} a {cutting[^1]:0.000} s");
        Assert.True(most > 24f, $"la punta va al più a {most:0.0} m/s");
        Assert.InRange(cutting[0], 0.06f, 0.18f);
        Assert.InRange(cutting[^1] - cutting[0], 0.06f, 0.14f);
        var after = tips.Where(tip => tip.Time > cutting[^1] + 0.05f && tip.Time < cutting[^1] + 0.15f).Max(tip => tip.Speed);
        Assert.True(after < most * 0.15f, $"dopo il taglio la punta va ancora a {after:0.0} m/s");
    }

    // La lama è un piano: la punta va dove guarda il filo, non di piatto, e dentro il taglio non si rivolta.
    [Theory]
    [MemberData(nameof(AllCuts))]
    public void ACut_IsLedByTheEdge(string cut)
    {
        var motion = Strike(cut);
        var before = Blade(motion);
        var (edges, side) = (new List<float>(), 0f);
        for (var step = 0; step < 90; step++)
        {
            motion.Step(1f / 240f, 0f, 0f);
            var blade = Blade(motion);
            var travel = At(blade, BladeTo) - At(before, BladeTo);
            var along = Vector3.Transform(Vector3.UnitZ, blade.Rotation);
            travel -= along * Vector3.Dot(travel, along);
            if (motion.IsCutting && travel.Length() * 240f * Scale > 10f)
            {
                var edge = Vector3.Dot(Vector3.Normalize(travel), Vector3.Transform(Vector3.UnitY, blade.Rotation));
                side = side == 0f ? MathF.Sign(edge) : side;
                edges.Add(edge * side);
            }

            before = blade;
        }

        output.WriteLine($"{cut}: {edges.Count} passi, il filo fra {edges.Min():0.00} e {edges.Max():0.00}, in media {edges.Average():0.00}");
        Assert.True(edges.Count > 8);
        Assert.True(edges.Average() > 0.85f, $"il filo è di taglio solo per {edges.Average():0.00}");
        Assert.True(edges.Min() > 0.4f, $"a un certo punto la lama va di piatto: {edges.Min():0.00}");
    }

    // Da destra in alto a sinistra in basso; da sinistra a destra alla stessa altezza; e il terzo dall'alto in basso. La lama fa archi larghi.
    [Fact]
    public void TheThreeBlows_GoDifferentWays()
    {
        Vector3 Travel(string cut)
        {
            var motion = Strike(cut);
            Vector3? from = null;
            var to = Vector3.Zero;
            for (var step = 0; step < 90; step++)
            {
                motion.Step(1f / 240f, 0f, 0f);
                if (motion.IsCutting)
                {
                    from ??= Tip(motion);
                    to = Tip(motion);
                }
            }

            output.WriteLine($"{cut}: {to - from!.Value}");
            return to - from!.Value;
        }

        var (first, second, third, drawing) = (Travel("attack"), Travel("attack_2"), Travel("attack_3"), Travel("attack_draw"));
        Assert.True(first.X < -0.9f && first.Y < -0.6f, $"il fendente va {first}");
        Assert.True(second.X > 1.1f && MathF.Abs(second.Y) < 0.4f, $"il rovescio va {second}");
        Assert.True(third.Y < -1f && MathF.Abs(third.X) < 0.5f, $"il terzo va {third}");
        Assert.True(drawing.X > 0.9f && drawing.Y > 0f, $"il fendente d'estrazione va {drawing}");
    }

    // Uno per clic, e dopo un secondo senza colpire si riparte; chi ha la spada nel fodero la estrae col colpo, e poi la fila comincia.
    [Fact]
    public void PlayAttack_ThreeInARow_ThenTheFirstAgain()
    {
        var motion = Create(Warrior, isDrawn: true);
        foreach (var (after, expected) in new[] { (0f, "attack"), (0.5f, "attack_2"), (0.5f, "attack_3"), (0.55f, "attack"), (0.9f, "attack_2"), (1.1f, "attack"), (0.5f, "attack_2"), (2f, "attack") })
        {
            Run(motion, after);
            motion.PlayAttack();
            Assert.Equal(expected, motion.Hit);
            Assert.Equal(expected == "attack_3", motion.IsHeavyHit);
        }

        motion = Create(Warrior, isDrawn: false);
        motion.PlayAttack();
        Assert.Equal("attack_draw", motion.Hit);
        motion.IsWeaponDrawn = true;
        Run(motion, 0.5f);
        motion.PlayAttack();
        Assert.Equal("attack", motion.Hit);
    }

    // Il secondo e il terzo, e il primo dopo quello d'estrazione, cominciano da dove finisce quello prima: la mano non torna in guardia fra l'uno e l'altro.
    [Fact]
    public void EachBlow_StartsWhereTheOneBeforeEnds()
    {
        var motion = Create(Warrior, isDrawn: true);
        foreach (var (first, next) in new[] { ("attack", "attack_2"), ("attack_2", "attack_3"), ("attack_draw", "attack") })
        {
            motion = Strike(first);
            Run(motion, 0.5f);
            var end = Tip(motion);
            motion.PlayAttack();
            Assert.Equal(next, motion.Hit);
            Run(motion, 0.05f);
            var away = (Tip(motion) - end).Length();
            output.WriteLine($"da {first} a {next}: {away:0.00} m");
            Assert.True(away < 1f, $"fra {first} e {next} la punta fa {away:0.00} m");
        }
    }

    // La risposta al clic: entro tre fotogrammi il corpo si muove già, e il bacino e il busto partono prima del braccio.
    [Theory]
    [InlineData(0f, true)]
    [InlineData(5f, true)]
    [InlineData(8f, true)]
    [InlineData(0f, false)]
    [InlineData(8f, false)]
    public void PlayAttack_TheBodyMovesAtOnce(float speed, bool isDrawn)
    {
        CharacterMotion still = Create(Warrior, isDrawn, speed), hits = Create(Warrior, isDrawn, speed);
        hits.PlayAttack();
        Run(still, 0.05f, speed);
        Run(hits, 0.05f, speed);
        var arm = ModelAnimationTests.Degrees(still.Rotations[Rig.Find("upper_arm_r")], hits.Rotations[Rig.Find("upper_arm_r")]);
        var chest = ModelAnimationTests.Degrees(still.Rotations[Rig.Find("torso")], hits.Rotations[Rig.Find("torso")]);
        Assert.True(arm > 10f && chest > 4f, $"dopo 0,05 s il braccio si è mosso di {arm:0}° e il busto di {chest:0}°");
    }

    // Estraendo, riponendo e colpendo, fermi, camminando e correndo.
    [Theory]
    [InlineData("draw", 0f)]
    [InlineData("draw", 5f)]
    [InlineData("draw", 8f)]
    [InlineData("blows", 0f)]
    [InlineData("blows", 5f)]
    [InlineData("blows", 8f)]
    [InlineData("strike", 0f)]
    [InlineData("strike", 8f)]
    public void TheBlade_NeverCrossesTheBody(string what, float speed)
    {
        var deepest = (Depth: 0f, Where: "", Time: 0f);
        for (var phase = 0; phase < 4; phase++)
        {
            var motion = Create(Warrior, isDrawn: what == "blows", speed);
            Run(motion, phase * 0.1f, speed);
            var time = 0f;
            for (var frame = 0; frame < 110; frame++, time += Frame)
            {
                if (what == "draw")
                {
                    motion.IsWeaponDrawn = frame < 50;
                }
                else if (frame % 31 == 0 && frame < 90)
                {
                    motion.PlayAttack();
                    motion.IsWeaponDrawn = true;
                }

                motion.Step(Frame, speed, 0f);
                var (depth, where) = Depth(motion);
                deepest = depth > deepest.Depth ? (depth, $"{where} ({motion.Hit})", time) : deepest;
            }
        }

        output.WriteLine($"{what} a {speed} m/s: {deepest.Depth * 16f:0.00} unità in {deepest.Where} a {deepest.Time:0.00} s");
        Assert.True(deepest.Depth * 16f < 0.75f, $"la lama entra di {deepest.Depth * 16f:0.00} unità in {deepest.Where} a {deepest.Time:0.00} s");
    }

    // Finché la punta non è fuori, la lama sta sull'asse del fodero; e quando è fuori non ci rientra di traverso.
    [Theory]
    [InlineData(false, 0f)]
    [InlineData(false, 8f)]
    [InlineData(true, 0f)]
    [InlineData(true, 8f)]
    public void TheBlade_SlidesAlongTheScabbard(bool striking, float speed)
    {
        var motion = Create(Warrior, isDrawn: false, speed);
        motion.IsWeaponDrawn = true;
        if (striking)
        {
            motion.PlayAttack();
        }

        var (slid, inside) = (0f, 0);
        for (var frame = 0; frame < 160; frame++)
        {
            motion.IsWeaponDrawn = frame < 80;
            motion.Step(1f / 120f, speed, 0f);
            var blade = Scabbard(motion).Inverse().Compose(Blade(motion));
            var (tip, hilt) = (At(blade, BladeTo), At(blade, 0f));
            if (tip.Z < -0.5f / 16f)
            {
                inside++;
                Assert.True(new Vector2(tip.X, tip.Y).Length() < 0.1f / 16f && new Vector2(hilt.X, hilt.Y).Length() < 0.1f / 16f, $"al fotogramma {frame} la lama è di traverso nel fodero: {tip * 16f}");
                slid = Math.Max(slid, hilt.Z);
            }
            else
            {
                for (var along = BladeFrom; along <= BladeTo; along += 0.5f / 16f)
                {
                    var point = At(blade, along) * 16f;
                    Assert.False(MathF.Abs(point.X) < 0.6f && MathF.Abs(point.Y) < 1.2f && point.Z is < -0.5f and > -17f, $"al fotogramma {frame} la lama attraversa il fodero: {point}");
                }
            }
        }

        Assert.True(inside > 20 && slid * 16f > 14f, $"la lama è scorsa di {slid * 16f:0} unità in {inside} fotogrammi");
    }

    // La mano è sull'elsa finché la spada scorre, comunque il corpo si muova. Il braccio è corto, e in fondo alla corsa gli mancano fino a
    // quattro unità, 19 cm: il pugno ne è largo tre.
    [Theory]
    [InlineData(0f, false)]
    [InlineData(5f, false)]
    [InlineData(8f, false)]
    [InlineData(5f, true)]
    public void TheHand_HoldsTheHilt_WhileItSlides(float speed, bool isLow)
    {
        var most = 0f;
        for (var phase = 0; phase < 4; phase++)
        {
            var motion = Create(Warrior, isDrawn: false, speed);
            motion.IsLow = isLow;
            Run(motion, 0.5f + (phase * 0.1f), speed);
            motion.IsWeaponDrawn = true;
            for (var frame = 0; frame < 45; frame++)
            {
                motion.Step(Frame, speed, 0f);
                var progress = (frame + 1) * Frame / DrawSeconds;
                if (progress is > Grip and < 0.95f)
                {
                    var away = (Blade(motion).Position - Fist(motion)).Length() * 16f;
                    most = Math.Max(most, away);
                    Assert.True(away < 4f, $"al punto {progress:0.00} del gesto l'elsa è a {away:0.0} unità dal pugno");
                }
            }
        }

        output.WriteLine($"a {speed} m/s l'elsa è al più a {most:0.0} unità dal pugno");
    }

    // Nessuno scatto (un dash, che è il più svelto, sposta già il corpo di 0,4 m a fotogramma, e il braccio va dove va lui): né quando la mano la prende, né quando il gesto è interrotto, dovunque lo sia e da qualunque cosa.
    [Theory]
    [InlineData("again")]
    [InlineData("blow")]
    [InlineData("dash")]
    [InlineData("slide")]
    [InlineData("jump")]
    [InlineData("death")]
    public void AGesture_InterruptedAnywhere_NeverJumps(string by)
    {
        var most = 0f;
        foreach (var (weapons, armed) in new[] { (Warrior, true), (Archer, false) })
        {
            foreach (var drawing in new[] { true, false })
            {
                for (var at = 0; at < 40; at += 2)
                {
                    var motion = Create(weapons, !drawing, armed: armed);
                    motion.IsWeaponDrawn = drawing;
                    var before = Enumerable.Range(0, motion.WeaponCount).Select(motion.WeaponInModel).ToArray();
                    for (var frame = 0; frame < 100; frame++)
                    {
                        if (frame == at)
                        {
                            switch (by)
                            {
                                case "again": motion.IsWeaponDrawn = !drawing; break;
                                case "blow": motion.PlayAttack(); motion.IsWeaponDrawn = armed; break;
                                case "jump": motion.PlayJump(); motion.IsAirborne = true; break;
                                default: break;
                            }
                        }

                        motion.IsDashing = by == "dash" && frame >= at && frame < at + 18;
                        motion.IsSliding = motion.IsLow = by == "slide" && frame >= at && frame < at + 40;
                        motion.IsAirborne = by == "jump" && frame >= at && frame < at + 35;
                        if (by == "death" && frame >= at)
                        {
                            motion.IsWeaponDrawn = motion.IsDead ? motion.IsWeaponDrawn : motion.IsWeaponInHand; // come fa WeaponDraw
                            motion.IsDead = true;
                        }

                        motion.Step(Frame, 0f, 0f);
                        for (var index = 0; index < before.Length; index++)
                        {
                            // Il punto dell'elsa, o dell'impugnatura: quello che la mano tiene.
                            var now = motion.WeaponInModel(index);
                            var step = (now.Position - before[index].Position).Length() * Scale;
                            most = Math.Max(most, step);
                            Assert.True(step < (by == "dash" ? 0.6f : 0.45f), $"{by} al fotogramma {at} {(drawing ? "estraendo" : "riponendo")}: al {frame} l'arma {index} salta di {step:0.00} m");
                            before[index] = now;
                        }
                    }

                    // E nessuna arma resta a metà.
                    for (var index = 0; index < motion.WeaponCount; index++)
                    {
                        var (isOnHand, local, lean) = motion.WeaponAt(index);
                        var place = isOnHand ? weapons[index].InHand : weapons[index].Stowed;
                        Assert.Equal(motion.IsWeaponDrawn, isOnHand);
                        Assert.True((local.Position - place.Position).Length() < 1e-3f && BendLimits.Angle(lean) < 0.1f, $"{by} al fotogramma {at}: l'arma {index} è rimasta a metà");
                    }
                }
            }
        }

        output.WriteLine($"{by}: al più {most:0.00} m in un fotogramma");
    }

    // Colpendo con la spada nel fodero, i tempi sono quelli del colpo normale e lo scudo arriva subito dopo.
    [Fact]
    public void TheDrawingBlow_CutsOnTime_AndTheShieldFollows()
    {
        CharacterMotion ready = Create(Warrior, isDrawn: true), away = Create(Warrior, isDrawn: false);
        ready.PlayAttack();
        away.PlayAttack();
        away.IsWeaponDrawn = true;
        Assert.Equal(ready.SecondsToContact!.Value, away.SecondsToContact!.Value, 0.034f);
        var (contact, shield) = (away.SecondsToContact.Value, 0f);
        for (var time = Frame; time < 1.2f; time += Frame)
        {
            away.Step(Frame, 0f, 0f);
            if (time >= contact)
            {
                Assert.True(away.WeaponAt(0).IsOnHand, $"a {time:0.00} s la spada è ancora nel fodero");
            }

            shield = shield == 0f && away.WeaponAt(1).IsOnHand ? time : shield;
        }

        Assert.InRange(shield, contact + 0.1f, 0.8f);
    }

    // La fermata: solo la posa di chi colpisce, per il tempo detto, e il colpo poi riprende da lì. Senza colpo non fa niente.
    [Fact]
    public void HoldHit_StopsTheBlowForAMoment_AndTheLegsGoOn()
    {
        const float Pause = 0.05f;
        var motion = Create(Warrior, isDrawn: true, speed: 5f);
        motion.HoldHit(Pause);
        motion.PlayAttack();
        while (motion.SecondsToContact > 0f)
        {
            motion.Step(1f / 240f, 5f, 0f);
        }

        motion.HoldHit(Pause);
        var (blade, thigh, contact) = (motion.Rotations[Rig.Find("hand_r")], motion.Rotations[Rig.Find("thigh_l")], motion.SecondsToContact);
        for (var step = 0; step < 12; step++)
        {
            Assert.False(step > 0 && motion.IsCutting);
            motion.Step(1f / 240f, 5f, 0f);
            Assert.True(ModelAnimationTests.Degrees(blade, motion.Rotations[Rig.Find("hand_r")]) < 0.5f, "nella fermata la mano si muove");
        }

        Assert.Equal(contact!.Value, motion.SecondsToContact!.Value, 1e-4f);
        Assert.True(ModelAnimationTests.Degrees(thigh, motion.Rotations[Rig.Find("thigh_l")]) > 2f, "nella fermata le gambe si fermano");
        Run(motion, 0.02f, 5f);
        Assert.True(motion.SecondsToContact < contact - 0.015f);
    }

    // Un compagno ricava lo stesso colpo dagli stessi messaggi, anche se il suo schermo va a un'altra velocità e il messaggio arriva dopo.
    [Theory]
    [InlineData(1f / 144f)]
    [InlineData(1f / 30f)]
    public void ACompanion_SeesTheSameBlows(float frame)
    {
        float[] clicks = [0.5f, 1.05f, 1.6f, 2.1f, 3.4f, 3.9f, 6f, 6.5f, 7f, 7.5f];
        List<string?> Seen(float step, float delay)
        {
            var motion = Create(Warrior, isDrawn: false);
            var (hits, next) = (new List<string?>(), 0);
            for (var time = 0f; next < clicks.Length; time += step)
            {
                if (time >= clicks[next] + delay)
                {
                    motion.PlayAttack();
                    motion.IsWeaponDrawn = true;
                    hits.Add(motion.Hit);
                    next++;
                }

                motion.Step(step, 0f, 0f);
            }

            return hits;
        }

        var own = Seen(Frame, 0f);
        Assert.Equal(["attack_draw", "attack", "attack_2", "attack_3", "attack", "attack_2", "attack", "attack_2", "attack_3", "attack"], own);
        Assert.Equal(own, Seen(frame, 0.12f));
    }

    private static CharacterMotion Strike(string cut)
    {
        var motion = Create(Warrior, isDrawn: cut != "attack_draw");
        for (var blow = 0; blow < Math.Max(0, Array.IndexOf(Cuts[..3], cut)); blow++)
        {
            motion.PlayAttack();
            Run(motion, 0.5f);
        }

        motion.PlayAttack();
        motion.IsWeaponDrawn = true;
        Assert.Equal(cut, motion.Hit);
        return motion;
    }

    private static void Run(CharacterMotion motion, float seconds, float speed = 0f)
    {
        for (var time = 0f; time < seconds - 0.001f; time += Frame)
        {
            motion.Step(Math.Min(Frame, seconds - time), speed, 0f);
        }
    }

    private static CharacterMotion Create(IReadOnlyList<CarriedWeapon> weapons, bool isDrawn, float speed = 0f, bool armed = true)
    {
        var animations = ModelAnimationTests.ReadAnimations();
        var surface = Assert.Single(ModelMeshBuilder.Build(Body));
        var created = CharacterMotion.Create(Rig, animations.Animations.Select(animation => PoseClips.Sample(animations, animation)), surface.Positions, surface.Bones, surface.Weights, Scale, CharacterMotionTests.SceneSettings());
        Assert.True(created.IsSuccess, string.Join('\n', created.Errors));
        var motion = created.Value;
        (motion.WalkSpeed, motion.RunSpeed, motion.SlideSeconds, motion.DashSeconds, motion.TakeOffSpeed, motion.FlightSeconds) = (5f, 8f, 0.8f, 0.3f, 5f, 0.67f);
        motion.CarryWeapon(armed ? "draw_hip_back" : "draw_back", DrawSeconds, Grip, Clear, armed, weapons);
        (motion.IsArmed, motion.IsWeaponDrawn) = (armed, isDrawn);
        Run(motion, 1f, speed);
        return motion;
    }

    private static ModelPose Blade(CharacterMotion motion) => motion.WeaponInModel(0);

    private static Vector3 At(ModelPose blade, float along) => blade.Apply(new Vector3(0f, 0f, -along));

    // La punta, in metri del gioco.
    private static Vector3 Tip(CharacterMotion motion) => At(Blade(motion), BladeTo) * Scale;

    private static ModelPose[] Posed(CharacterMotion motion)
    {
        var posed = new ModelPose[Rig.Names.Count];
        Rig.Pose(motion.Rotations, motion.Positions, posed);
        return posed;
    }

    private static Vector3 Fist(CharacterMotion motion) => Posed(motion)[Rig.Find("hand_r")].Compose(Warrior[0].InHand).Position;

    // La bocca del fodero, con la Z verso fuori.
    private static ModelPose Scabbard(CharacterMotion motion) =>
        Posed(motion)[Rig.Find(Warrior[0].StowBone)].Compose(Warrior[0].Hanger with { Rotation = Warrior[0].Hanger.Rotation * motion.WeaponAt(0).Lean });

    // Di quanto la lama entra nel corpo, in metri del modello, e dove.
    private static (float Depth, string Where) Depth(CharacterMotion motion)
    {
        var (posed, blade) = (Posed(motion), Blade(motion));
        var deepest = (Depth: 0f, Where: "");
        foreach (var cube in Body.Cubes.Where(cube => Trunk.Contains(Rig.Names[cube.Bone])))
        {
            var into = posed[cube.Bone].Inverse();
            for (var along = BladeFrom; along <= BladeTo; along += 0.5f / 16f)
            {
                var point = (into.Apply(At(blade, along)) * 16f) + Body.Bones[cube.Bone].Origin;
                var inside = Vector3.Min(point - Vector3.Min(cube.From, cube.To), Vector3.Max(cube.From, cube.To) - point);
                var depth = Math.Min(inside.X, Math.Min(inside.Y, inside.Z)) / 16f;
                deepest = depth > deepest.Depth ? (depth, Rig.Names[cube.Bone]) : deepest;
            }
        }

        return deepest;
    }
}
