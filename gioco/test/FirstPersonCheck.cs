using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Levels;
using Sanzen.Gameplay.Interactions;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// La prima persona dentro gli edifici (SNZ-161), nella città vera. Il flag nasce spento, e spento dentro la bottega dell'erborista si resta in terza persona. Acceso:
/// in piazza terza persona, dentro prima, col corpo visibile; correndo e scattando testa, busto e spalle non passano davanti agli occhi; uscendo, e spegnendolo da
/// dentro, tutto torna com'era. SNZ-165: entrando e uscendo il corpo sfuma col passaggio, senza salti, e la testa cambia solo mentre non si vede;
/// dentro l'ombra ha la testa (lo scheletro gemello <see cref="HeadShadow"/>), i mercanti restano come sono, mirando con l'arma si resta negli
/// occhi; nella stanza di un dungeon, sotto il soffitto, si resta in terza persona, se non lo dice <see cref="ThirdPersonCamera.FirstPersonPlaces"/>.
/// </summary>
public static class FirstPersonCheck
{
    // Nella città babilonese (SNZ-363): la piazza della fontana, al fondo, e la sala della gilda, sulla terrazza a +9, fra il bancone
    // e il muro a sud, con 5 m liberi avanti e indietro per la corsa e gli scatti (le botteghe, piccole, hanno il banco a 4 m dalla porta).
    private static readonly Vector3 Square = new(40f, 11.05f, 117f);
    private static readonly Vector3 Shop = new(35.5f, 20.05f, 48f);
    private const string Dungeon = "dungeon_campione";
    private static readonly string[] Upper = ["head", "torso", "upper_arm_l", "upper_arm_r"];

    // Quanto dura ognuno dei due terzi in cui il corpo sfuma: 0,45 s / 3.
    private const double FadeSeconds = 0.15;

    public static async Task<List<string>> Run(Node host, PackedScene testPlayScene)
    {
        var failures = new List<string>();
        var content = ContentLoader.Load(new GodotContentSource("res://dati")).Value;
        var play = testPlayScene.Instantiate<TestPlay>();
        play.DebugCommandsOverride = true;
        play.Levels = LevelLibrary.Load(LevelFiles.ReadAll(), content).Value;
        play.Interactions = GameComposition.Interactions(content);
        host.AddChild(play);
        await Frames(host, 3);
        try
        {
            var trial = play.GetNode<LevelTrial>("LevelTrial");
            trial.Go("citta");
            await Frames(host, 3);
            var (camera, player) = (play.Camera, play.Player);
            var skeleton = player.GetNode<Skeleton3D>("Body/Model/Skeleton3D");
            var head = skeleton.FindBone("head");
            var usualFov = camera.Fov;

            async Task GoTo(Vector3 place)
            {
                Release();
                player.GlobalPosition = trial.Shown!.Position + place;
                await Frames(host, 90);
            }

            void Third(string where)
            {
                if (camera.IsIndoors || camera.IsFirstPerson || !Mathf.IsEqualApprox(camera.Fov, usualFov) || camera.DistanceFromHead < 1f || !skeleton.GetBonePoseScale(head).IsEqualApprox(Vector3.One))
                {
                    failures.Add($"prima persona, {where}: non è la terza persona di sempre (dentro {camera.IsIndoors}, campo {camera.Fov}, a {camera.DistanceFromHead:0.00} m dalla testa, testa {skeleton.GetBonePoseScale(head)})");
                }

                if (skeleton.GetParent().GetNodeOrNull(HeadShadow.NodeName) is not null || Meshes(skeleton).Any(mesh => mesh.CastShadow != GeometryInstance3D.ShadowCastingSetting.On))
                {
                    failures.Add($"prima persona, {where}: l'ombra non è tornata quella del corpo");
                }
            }

            // Il passaggio, un passo della fisica alla volta: il corpo sfuma al più quanto il tempo passato chiede, e la testa cambia solo quando non si vede.
            async Task Passing(string what, Vector3 place)
            {
                Release();
                player.GlobalPosition = trial.Shown!.Position + place;
                var (was, wasHead, wasAt) = (camera.BodyTransparency, skeleton.GetBonePoseScale(head).X, Time.GetTicksUsec());
                for (var frame = 0; frame < 90; frame++)
                {
                    await Frames(host, 1);
                    var (now, nowHead, at) = (camera.BodyTransparency, skeleton.GetBonePoseScale(head).X, Time.GetTicksUsec());
                    var most = ((at - wasAt) / 1e6 / FadeSeconds * 1.5) + 0.05;
                    if (Math.Abs(now - was) > most)
                    {
                        failures.Add($"prima persona, {what}: al passo {frame} il corpo passa d'un tratto da trasparente {was:0.00} a {now:0.00} (al più {most:0.00})");
                        return;
                    }

                    if (!Mathf.IsEqualApprox(nowHead, wasHead) && (now < 1f || was < 1f))
                    {
                        failures.Add($"prima persona, {what}: al passo {frame} la testa cambia col corpo che si vede (trasparente {was:0.00}, poi {now:0.00})");
                        return;
                    }

                    (was, wasHead, wasAt) = (now, nowHead, at);
                }
            }

            if (!camera.FirstPersonIndoors)
            {
                failures.Add("prima persona: il flag non nasce acceso");
            }

            camera.FirstPersonIndoors = false;
            await GoTo(Shop);
            Third("flag spento, in bottega");

            camera.FirstPersonIndoors = true;
            await GoTo(Square);
            Third("flag acceso, in piazza");
            await Passing("entrando", Shop);
            if (!camera.IsFirstPerson || camera.BodyTransparency > 0f || !player.GetNode<Node3D>("Body").Visible)
            {
                failures.Add($"prima persona, in bottega: prima persona {camera.IsFirstPerson}, corpo trasparente {camera.BodyTransparency}");
            }

            Shadow(failures, skeleton, head);
            Merchants(failures, trial);

            // Mirando con l'arma la camera resta negli occhi e il campo visivo quello della prima persona: nessun salto sopra la spalla.
            var (eyes, indoorFov) = (camera.DistanceFromHead, camera.Fov);
            camera.IsAimingWeapon = true;
            await Frames(host, 30);
            if (!camera.IsFirstPerson || Math.Abs(camera.DistanceFromHead - eyes) > 0.1f || !Mathf.IsEqualApprox(camera.Fov, indoorFov))
            {
                failures.Add($"prima persona, mirando: prima persona {camera.IsFirstPerson}, a {camera.DistanceFromHead:0.00} m dalla testa (prima {eyes:0.00}), campo {camera.Fov} (prima {indoorFov})");
            }

            camera.IsAimingWeapon = false;
            await Frames(host, 30);

            foreach (var bone in Upper)
            {
                if (skeleton.FindBone(bone) < 0)
                {
                    failures.Add($"prima persona: il corpo non ha l'osso {bone}, e il controllo non varrebbe");
                }
            }

            foreach (var (name, way, isDash) in new[] { ("corsa", "move_up", false), ("scatto", "move_up", true), ("scatto indietro", "move_down", true) })
            {
                await GoTo(Shop);
                Input.ActionPress(way);
                if (isDash)
                {
                    await Frames(host, 2);
                }
                else
                {
                    Input.ActionPress("run");
                }

                var start = player.GlobalPosition;
                if (isDash)
                {
                    Input.ActionPress("dash");
                }

                // Finché si va: lo scatto dura 18 passi.
                for (var frame = 0; frame < 24; frame++)
                {
                    await Frames(host, 1);
                    foreach (var bone in Upper)
                    {
                        var at = camera.GlobalTransform.AffineInverse() * (skeleton.GlobalTransform * skeleton.GetBoneGlobalPose(skeleton.FindBone(bone)).Origin);
                        if (-at.Z > 0.05f)
                        {
                            failures.Add($"prima persona, {name}: {bone} sta {-at.Z:0.00} m davanti agli occhi, al passo {frame}");
                            break;
                        }
                    }
                }

                if (player.GlobalPosition.DistanceTo(start) < 1f)
                {
                    failures.Add($"prima persona, {name}: il personaggio si è mosso solo di {player.GlobalPosition.DistanceTo(start):0.00} m");
                }
            }

            await GoTo(Shop);
            await Passing("uscendo", Square);
            Third("uscendo");
            await GoTo(Shop);
            camera.FirstPersonIndoors = false;
            await Frames(host, 60);
            Third("spegnendola da dentro");

            // Il dungeon: sotto il soffitto della stanza si resta in terza persona. Che sia un dato si vede aggiungendo «stanza» ai tipi di luogo.
            camera.FirstPersonIndoors = true;
            var places = camera.FirstPersonPlaces;
            camera.FirstPersonPlaces = [.. places, "stanza"];
            trial.Go(Dungeon);
            await Frames(host, 90);
            if (!camera.IsFirstPerson)
            {
                failures.Add($"prima persona, nel dungeon con «stanza» fra i tipi di luogo: il posto di arrivo non è al chiuso, e il controllo non varrebbe");
            }

            camera.FirstPersonPlaces = places;
            trial.Go(Dungeon);
            await Frames(host, 90);
            Third("nel dungeon, sotto il soffitto");

            // Ogni edificio di gioco/livelli/edifici (SNZ-219), aperto come con --luogo: al punto di arrivo, in mezzo alla stanza, la prima persona.
            var buildings = play.Levels.All.Where(level => level.Kind == LevelKind.Building && level.File.Contains("edifici", StringComparison.Ordinal)).Select(level => level.Name).Order(StringComparer.Ordinal).ToList();
            if (buildings.Count == 0)
            {
                failures.Add("prima persona: non c'è nessun edificio da visitare");
            }

            foreach (var building in buildings)
            {
                trial.Go(building);
                await Frames(host, 90);
                GD.Print($"[test-citta] edificio {building}: arrivo {player.GlobalPosition - trial.Shown!.Position}, prima persona {camera.IsFirstPerson}");
                if (!camera.FirstPersonHere || !camera.IsIndoors || !camera.IsFirstPerson)
                {
                    failures.Add($"prima persona, nell'edificio {building}: luogo da prima persona {camera.FirstPersonHere}, dentro {camera.IsIndoors}, prima persona {camera.IsFirstPerson}");
                }
            }
        }
        finally
        {
            Release();
            host.RemoveChild(play);
            play.Free();
        }

        return failures;
    }

    // Le mesh del corpo, quelle sotto il suo scheletro.
    private static IEnumerable<MeshInstance3D> Meshes(Skeleton3D skeleton) => skeleton.GetChildren().OfType<MeshInstance3D>();

    // L'ombra ha la testa: il gemello ha l'osso intero, dove sta quello vero, e una mesh che fa solo ombra per ogni mesh del corpo, che non ne fa.
    private static void Shadow(List<string> failures, Skeleton3D skeleton, int head)
    {
        if (skeleton.GetParent().GetNodeOrNull<Skeleton3D>(HeadShadow.NodeName) is not { } shadow)
        {
            failures.Add("prima persona, l'ombra: non c'è lo scheletro che la fa con la testa");
            return;
        }

        var (real, twin) = (skeleton.GlobalTransform * skeleton.GetBoneGlobalPose(head).Origin, shadow.GlobalTransform * shadow.GetBoneGlobalPose(head).Origin);
        if (!shadow.GetBonePoseScale(head).IsEqualApprox(Vector3.One) || real.DistanceTo(twin) > 0.01f)
        {
            failures.Add($"prima persona, l'ombra: la testa è grande {shadow.GetBonePoseScale(head)}, a {real.DistanceTo(twin):0.000} m da quella del corpo");
        }

        var meshes = Meshes(skeleton).ToList();
        var shadows = shadow.GetChildren().OfType<MeshInstance3D>().ToList();
        if (meshes.Count == 0 || meshes.Any(mesh => mesh.CastShadow != GeometryInstance3D.ShadowCastingSetting.Off)
            || meshes.Count != shadows.Count || shadows.Any(copy => copy.CastShadow != GeometryInstance3D.ShadowCastingSetting.ShadowsOnly || meshes.All(mesh => mesh.Mesh != copy.Mesh)))
        {
            failures.Add($"prima persona, l'ombra: {meshes.Count} mesh del corpo e {shadows.Count} copie che fanno solo ombra, non una per una");
        }
    }

    // In bottega i mercanti si vedono come sempre: la prima persona tocca solo il corpo di chi gioca.
    private static void Merchants(List<string> failures, LevelTrial trial)
    {
        var bodies = trial.Level!.GetChildren().OfType<InteractionSpot>().Where(spot => spot.Marker?.Kind == LevelMarkerKind.Merchant)
            .Select(spot => spot.GetNode<Node3D>("Merchant/Body")).ToList();
        if (bodies.Count == 0)
        {
            failures.Add("prima persona: in città non c'è un mercante da guardare");
        }

        foreach (var body in bodies.Where(body => !body.IsVisibleInTree() || body.FindChildren("*", nameof(GeometryInstance3D), true, false).OfType<GeometryInstance3D>().Any(shape => shape.Transparency > 0f)))
        {
            failures.Add($"prima persona: il mercante {body.GetParent().GetParent().Name} non si vede come sempre");
        }
    }

    private static void Release()
    {
        foreach (var action in new[] { "move_up", "move_down", "run", "dash" })
        {
            Input.ActionRelease(action);
        }
    }

    private static async Task Frames(Node host, int count)
    {
        for (var frame = 0; frame < count; frame++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }
    }
}
