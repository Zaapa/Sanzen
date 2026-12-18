using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Gameplay;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 di SNZ-88: il modello con le animazioni dà una <see cref="AnimationLibrary"/> con le tracce sulle ossa, e
/// uno senza resta com'era; nella scena di prova il personaggio cammina quando si muove, anche all'indietro, sta fermo
/// quando è fermo e si ferma col gioco; la pedina di un altro si anima da sola, dalla sua posizione. La posa (limiti,
/// piedi che non scivolano) si prova senza motore, nel livello 1; il colpo in <see cref="CombatCheck"/>.
/// </summary>
public static class AnimationCheck
{
    private const string AnimatedModel = "res://asset/modelli/base_animazioni.bbmodel";
    private const string BaseModel = "res://asset/modelli/base.bbmodel";
    private const string AvatarScene = "res://scenes/gameplay/player_avatar.tscn";

    public static async Task<List<string>> Run(Node host, PackedScene playScene)
    {
        var failures = new List<string>();
        failures.AddRange(TheImporterMakesALibrary());
        failures.AddRange(await ThePlayerWalksWhenItMoves(host, playScene));
        failures.AddRange(await TheOthersWalkWhenTheyMove(host));
        return failures;
    }

    private static List<string> TheImporterMakesALibrary()
    {
        var failures = new List<string>();
        var still = GD.Load<PackedScene>(BaseModel).Instantiate<Node3D>();
        if (still.FindChildren("*", nameof(AnimationPlayer)).Count > 0)
        {
            failures.Add($"animazioni: {BaseModel} non ne ha, ma la scena ha un AnimationPlayer");
        }

        still.Free();
        var model = GD.Load<PackedScene>(AnimatedModel).Instantiate<Node3D>();
        var player = model.GetNodeOrNull<AnimationPlayer>("AnimationPlayer");
        var names = player?.GetAnimationList().Order(StringComparer.Ordinal).ToArray() ?? [];
        if (!names.SequenceEqual(["attack", "attack_2", "attack_3", "attack_draw", "bow_draw", "bow_hold", "bow_nock", "bow_ready", "bow_release", "crouch_idle", "crouch_walk", "dash", "dash_back", "death", "draw_back", "draw_hip_back", "guard", "idle", "jab_left", "jab_right", "jump", "ko_crawl", "ko_fall", "ko_idle", "ko_rise", "land", "leap", "leap_guard", "map_draw", "map_hold", "map_stow", "revive", "run", "shield_block", "shield_hold", "shield_lower", "shield_parry", "shield_raise", "slide", "walk", "walk_left", "walk_right", "whirlwind"]))
        {
            failures.Add($"animazioni: da {AnimatedModel} vengono «{string.Join(", ", names)}»");
        }
        else
        {
            var walk = player!.GetAnimation("walk");
            var thigh = walk.FindTrack("Skeleton3D:thigh_l", Animation.TrackType.Rotation3D);
            var pelvis = walk.FindTrack("Skeleton3D:pelvis", Animation.TrackType.Position3D);
            if (walk.LoopMode != Animation.LoopModeEnum.Linear || player.GetAnimation("death").LoopMode != Animation.LoopModeEnum.None
                || !Mathf.IsEqualApprox((float)walk.Length, 0.8f) || thigh < 0 || pelvis < 0 || walk.TrackGetKeyCount(thigh) != 25)
            {
                failures.Add($"animazioni: walk dura {walk.Length} s, ciclo {walk.LoopMode}, tracce di thigh_l {thigh} e pelvis {pelvis}");
            }
            else
            {
                // La posizione è quella intera dell'osso: il bacino sta a 19 unità, meno quanto si abbassa camminando.
                var height = walk.PositionTrackInterpolate(pelvis, 0).Y * 16f;
                var rest = model.GetNode<Skeleton3D>("Skeleton3D").GetBoneRest(0).Origin.Y * 16f;
                if (height > rest - 0.5f || height < rest - 3f)
                {
                    failures.Add($"animazioni: camminando il bacino sta a {height} unità, a riposo a {rest}");
                }
            }
        }

        model.Free();
        return failures;
    }

    private static async Task<List<string>> ThePlayerWalksWhenItMoves(Node host, PackedScene playScene)
    {
        var failures = new List<string>();
        var scene = playScene.Instantiate<Node3D>();
        host.AddChild(scene);
        var player = scene.GetNode<PlayerController>("Player");
        if (player.GetNodeOrNull<CharacterAnimator>(CharacterAnimator.NodeName) is not { Motion: { } motion })
        {
            failures.Add("animazioni: il personaggio della scena di prova non ha chi lo anima");
        }
        else
        {
            TestFloor.Add(player.GetParent(), new Vector3(100f, 0f, 100f));
            player.GlobalPosition = new Vector3(100f, 0f, 100f);
            await Seconds(host, 0.5);
            if (motion.StepWeight > 0.05f)
            {
                failures.Add($"animazioni: da fermo la camminata conta {motion.StepWeight:0.00}");
            }

            var skeleton = player.GetNode<Skeleton3D>("Body/Model/Skeleton3D");
            foreach (var (action, sign, what) in new[] { ("move_up", 1, "in avanti"), ("move_down", -1, "all'indietro"), ("move_left", 1, "di lato") })
            {
                Input.ActionPress(action);
                await Seconds(host, 0.5);
                var (phase, knee) = (motion.Phase, Knees(skeleton));
                var steps = 0f;
                for (var frame = 0; frame < 5; frame++)
                {
                    await Frame(host);
                    steps += Mathf.Wrap(motion.Phase - phase, -0.5f, 0.5f);
                    phase = motion.Phase;
                }

                if (motion.StepWeight < 0.9f || steps * sign <= 0f || Knees(skeleton).IsEqualApprox(knee))
                {
                    failures.Add($"animazioni: camminando {what} la camminata conta {motion.StepWeight:0.00}, il passo va di {steps:0.000}, il ginocchio da {knee} a {Knees(skeleton)}");
                }

                if (action == "move_left")
                {
                    // Il gioco fermo da solo (A-36): nessuno lo dice all'animazione, che si ferma con lui.
                    host.GetTree().Paused = true;
                    await Frame(host);
                    (phase, knee) = (motion.Phase, Knees(skeleton));
                    await Seconds(host, 0.2);
                    if (motion.Phase != phase || Knees(skeleton) != knee)
                    {
                        failures.Add("animazioni: col gioco in pausa il corpo si muove ancora");
                    }

                    host.GetTree().Paused = false;
                }

                Input.ActionRelease(action);
            }

            // Sulle ossa vere: il bacino segue tutto il giro delle cosce; all'indietro da quella opposta al cammino.
            foreach (var (actions, side) in new[] { ("move_left", 1), ("move_right", -1), ("move_down,move_left", -1), ("move_down,move_right", 1) })
            {
                foreach (var action in actions.Split(','))
                {
                    Input.ActionPress(action);
                }

                await Seconds(host, 0.6);
                var (pelvis, thigh) = (Turn(skeleton, "pelvis"), Turn(skeleton, "thigh_l"));
                if (pelvis * side < 40f || Mathf.Abs(thigh - pelvis) > 4f)
                {
                    failures.Add($"animazioni: con {actions} il bacino è girato di {pelvis:0}° e le cosce di {thigh:0}°");
                }

                foreach (var action in actions.Split(','))
                {
                    Input.ActionRelease(action);
                }
            }

            await Seconds(host, 0.6);
            if (motion.StepWeight > 0.05f)
            {
                failures.Add($"animazioni: fermatosi, la camminata conta ancora {motion.StepWeight:0.00}");
            }
        }

        host.RemoveChild(scene);
        scene.Free();
        return failures;
    }

    // La pedina non riceve niente di nuovo: la posizione, come la rete la mette a ogni fotogramma.
    private static async Task<List<string>> TheOthersWalkWhenTheyMove(Node host)
    {
        var failures = new List<string>();
        var avatar = GD.Load<PackedScene>(AvatarScene).Instantiate<Node3D>();
        host.AddChild(avatar);
        if (avatar.GetNodeOrNull<CharacterAnimator>(CharacterAnimator.NodeName) is not { Motion: { } motion } animator)
        {
            failures.Add("animazioni: la pedina degli altri non ha chi la anima");
        }
        else
        {
            animator.SetSpeeds(ProvisionalParameters.LoadMovement().Value);
            for (var seconds = 0.0; seconds < 0.5; seconds += host.GetProcessDeltaTime())
            {
                await Frame(host);
                avatar.Position += Vector3.Right * 5f * (float)host.GetProcessDeltaTime();
            }

            // A destra, guardando −Z: le gambe si girano a destra.
            if (motion.StepWeight < 0.9f || motion.LegTurn > -1f)
            {
                failures.Add($"animazioni: la pedina che va a destra cammina per {motion.StepWeight:0.00}, con le gambe girate di {motion.LegTurn:0.00}");
            }

            // SNZ-111: nessuno le dice che corre, lo vede da quanto si sposta.
            var walking = motion.RunWeight;
            for (var seconds = 0.0; seconds < 0.5; seconds += host.GetProcessDeltaTime())
            {
                await Frame(host);
                avatar.Position += Vector3.Right * 8f * (float)host.GetProcessDeltaTime();
            }

            if (walking > 0.01f || motion.RunWeight < 0.9f)
            {
                failures.Add($"animazioni: nella pedina la corsa conta {walking:0.00} a 5 m/s e {motion.RunWeight:0.00} a 8");
            }

            // Gli effetti si fanno sul posto, anche per gli altri: polvere a ogni appoggio, se c'è un pavimento.
            var ground = new Node3D();
            host.AddChild(ground);
            TestFloor.Add(ground, avatar.Position);
            await Seconds(host, 0.1);
            var dust = 0;
            for (var seconds = 0.0; seconds < 0.8; seconds += host.GetProcessDeltaTime())
            {
                await Frame(host);
                avatar.Position += Vector3.Left * 8f * (float)host.GetProcessDeltaTime();
                dust = Math.Max(dust, avatar.GetNode<RunEffects>("RunEffects").Dust.Count);
            }

            ground.Free();
            if (dust == 0)
            {
                failures.Add("animazioni: sotto la pedina che corre non c'è polvere");
            }

            animator.PlayAttack();
            await Frame(host);
            if (!motion.IsAttacking)
            {
                failures.Add("animazioni: la pedina non mostra un colpo");
            }

            // Morto, finisce a terra; e il socket del naso con lui.
            animator.IsDead = true;
            await Seconds(host, 1.6);
            var nose = avatar.GetNode("Body/Model").GetNode<Node3D>("%socket_naso").GlobalPosition.Y;
            if (nose > 0.6f)
            {
                failures.Add($"animazioni: la pedina morta ha il naso a {nose} m da terra");
            }
        }

        host.RemoveChild(avatar);
        avatar.Free();
        return failures;
    }

    // Di quanto è girato un osso attorno alla verticale rispetto al corpo, in gradi, positivo a sinistra.
    private static float Turn(Skeleton3D skeleton, string bone)
    {
        var side = skeleton.GetBoneGlobalPose(skeleton.FindBone(bone)).Basis.X;
        return Mathf.RadToDeg(Mathf.Atan2(-side.Z, side.X));
    }

    private static Quaternion Knees(Skeleton3D skeleton) => skeleton.GetBonePoseRotation(skeleton.FindBone("shin_l"));

    private static async Task Frame(Node host) => await host.ToSignal(host.GetTree(), SceneTree.SignalName.ProcessFrame);

    private static async Task Seconds(Node host, double seconds) => await host.ToSignal(host.GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
}
