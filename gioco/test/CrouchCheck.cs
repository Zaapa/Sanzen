using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Save;
using Sanzen.Gameplay;
using Sanzen.Gameplay.Targeting;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 di SNZ-112: con Ctrl, o premendo la levetta destra, ci si accovaccia e ci si rialza; la capsula che urta e
/// quella che si colpisce si abbassano; sotto un passaggio basso, come quello della piazza campione, si passa solo così, lì sotto non ci si
/// rialza e fuori sì, e non ci si incastra comunque ci si muova; l'ospite accetta tutto; la camera scende dolce e non entra
/// nell'architrave; morire, e rientrare lì sotto, non lascia niente a metà. Passi della fisica dati a mano, come in
/// <see cref="LoftCheck"/>, di cui usa l'ospite.
/// </summary>
public sealed class CrouchCheck
{
    private const double Frame = 1.0 / 60;
    private const float Walk = 5f;
    private const float Run = 8f;
    private const float Crouch = 2.5f;
    private const float High = 1.8f;
    private const float Low = 1.45f;

    // Un pavimento vuoto, lontano dalla scena, e su un altro un passaggio come quello della piazza: alto 1,6 m, profondo 2.
    private static readonly Vector3 Meadow = new(100f, 0f, 100f);
    private static readonly Vector3 Passage = new(100f, 0f, 160f);
    private static readonly string[] Keys = ["run", "move_up", "move_down", "move_left", "move_right"];

    private readonly Node _host;
    private readonly TestPlay _play;
    private readonly PlayerController _player;
    private readonly ThirdPersonCamera _camera;
    private readonly CapsuleShape3D _capsule;
    private readonly List<string> _failures;

    private CrouchCheck(Node host, TestPlay play, List<string> failures)
    {
        (_host, _play, _player, _camera, _failures) = (host, play, play.Player, play.Camera, failures);
        _capsule = (CapsuleShape3D)_player.GetNode<CollisionShape3D>("Collision").Shape;
        TestFloor.Add(play, Meadow);
        TestFloor.Add(play, Passage);
        var passage = new StaticBody3D { CollisionLayer = ThirdPersonCamera.BodiesLayer | ThirdPersonCamera.CameraLayer, Position = Passage };
        foreach (var (at, size) in new[] { (new Vector3(-1.73f, 0.8f, 0f), new Vector3(0.53f, 1.6f, 2f)), (new Vector3(1.73f, 0.8f, 0f), new Vector3(0.53f, 1.6f, 2f)), (new Vector3(0f, 2.1f, 0f), new Vector3(4f, 1f, 2f)) })
        {
            passage.AddChild(new CollisionShape3D { Position = at, Shape = new BoxShape3D { Size = size } });
        }

        play.AddChild(passage);
    }

    public static async Task<List<string>> RunAll(Node host, PackedScene mainScene)
    {
        if (SaveLocation.FromCommandLine() is not { } root)
        {
            return ["accovacciati: la prova vuole la cartella dei salvataggi dalla riga di comando"];
        }

        var campaigns = Path.Combine(root, CampaignStore.CampaignsDirectory);
        var failures = new List<string>();
        try
        {
            var main = await LoftCheck.Open(host, mainScene, Guid.NewGuid(), Main.BaseCampStart);
            var check = new CrouchCheck(host, (TestPlay)main.World.GetChild(0), failures);
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
            check.TheRealKeysWork();
            check.TheSpeedIsItsOwn();
            check.TheBodiesAreLower();
            check.UnderThePassage();
            check.NobodyGetsStuck();
            check.TheStairs();
            check.AWallDoesNotLower();
            check.TheLowSlabs();
            await check.ItIsSeen();
            check.TheCameraGoesDownGently();
            check.TheCameraStaysOutOfTheLintel();
            check.TheCameraDivesUnderTheLintel();
            check.DeathAndReturn();
            await check.AWallCoversWhoIsLow(main);
            check.AStepAllocatesNothing();
            LoftCheck.Close(host, main);
            await OneComesBackUnderThePassage(host, mainScene, failures);
            await ARealDoor(host, mainScene, failures);
            return failures;
        }
        finally
        {
            Release();
            if (Directory.Exists(campaigns))
            {
                Directory.Delete(campaigns, recursive: true);
            }
        }
    }

    private void TheRealKeysWork()
    {
        foreach (var (name, press, release) in new (string, InputEvent, InputEvent)[]
        {
            ("Ctrl", CtrlKey(true), CtrlKey(false)),
            ("la levetta destra premuta", new InputEventJoypadButton { ButtonIndex = JoyButton.RightStick, Pressed = true }, new InputEventJoypadButton { ButtonIndex = JoyButton.RightStick }),
        })
        {
            Place(Meadow);
            foreach (var expected in new[] { true, false, true, false })
            {
                _host.GetViewport().PushInput(press);
                Step();
                var pressed = _player.IsLow;
                _host.GetViewport().PushInput(release);
                Step();
                Expect(pressed == expected && _player.IsLow == expected, $"con {name} il corpo è basso: {pressed}, e lasciando {_player.IsLow}; atteso {expected}");
            }

            // Con una schermata aperta il comando è suo.
            var screen = new Button();
            _play.AddChild(screen);
            screen.GrabFocus();
            _host.GetViewport().PushInput(press);
            _host.GetViewport().PushInput(release);
            Step();
            Expect(!_player.IsLow, $"con una schermata aperta {name} fa accovacciare");
            _play.RemoveChild(screen);
            screen.Free();
        }
    }

    private void TheSpeedIsItsOwn()
    {
        Place(Meadow);
        Press("run,move_up");
        Steps(40);
        var running = Speed();
        Input.ActionPress("crouch"); // tenuto giù fino in fondo alla scivolata (SNZ-119)
        Toggle();
        Steps(70);
        Input.ActionRelease("crouch");
        var (low, isLow) = (Speed(), _player.IsLow);
        Release("run");
        Steps(2);
        Press("run");
        Steps(40);
        var (again, stands) = (Speed(), !_player.IsLow);
        Release();
        Expect(Near(running, Run) && Near(low, Crouch) && isLow && Near(again, Run) && stands,
            $"di corsa a {running:0.00} m/s, premendo Ctrl a {low:0.00} (basso: {isLow}), ripremendo la corsa a {again:0.00} (in piedi: {stands})");
        Press("move_left,move_down");
        Toggle();
        Steps(40);
        Expect(Near(Speed(), Crouch), "accovacciati all'indietro non si va alla velocità di chi è accovacciato");
        Press("run");
        Steps(5);
        Expect(_player.IsLow, "all'indietro non si corre, e il comando della corsa fa rialzare lo stesso");
        Release();
        StandUp();
    }

    // Le misure sono una cosa sola nei parametri, e due pedine della stessa scena non si abbassano insieme.
    private void TheBodiesAreLower()
    {
        Place(Meadow);
        var hurtbox = _player.GetNode<Hurtbox>("Hurtbox");
        var standing = hurtbox.HalfHeight;
        var feet = HurtFeet(hurtbox);
        Expect(Mathf.IsEqualApprox(_capsule.Height, High), $"in piedi la capsula è alta {_capsule.Height}");
        Toggle();
        Step();
        Expect(Mathf.IsEqualApprox(_capsule.Height, Low) && Near(Feet(), 0f), $"accovacciati la capsula è alta {_capsule.Height} e comincia a {Feet()}");
        Expect(Near(standing - hurtbox.HalfHeight, (High - Low) / 2f) && Near(HurtFeet(hurtbox), feet), $"accovacciati ciò che si colpisce passa da {standing * 2f} a {hurtbox.HalfHeight * 2f} m, coi piedi da {feet} a {HurtFeet(hurtbox)}");
        Toggle();
        Step();
        Expect(Mathf.IsEqualApprox(_capsule.Height, High) && Near(Feet(), 0f) && Mathf.IsEqualApprox(hurtbox.HalfHeight, standing), "rialzati le capsule non tornano com'erano");

        var scene = GD.Load<PackedScene>("res://scenes/gameplay/player_avatar.tscn");
        PlayerAvatar[] avatars = [scene.Instantiate<PlayerAvatar>(), scene.Instantiate<PlayerAvatar>()];
        foreach (var avatar in avatars)
        {
            avatar.CrouchDrop = High - Low;
        }

        avatars[0].IsLow = true; // prima di entrare nella scena, come per chi arriva dopo
        foreach (var avatar in avatars)
        {
            _play.AddChild(avatar);
        }

        var tops = avatars.Select(avatar => avatar.GetNode<Hurtbox>("Hurtbox")).Select(box => HurtFeet(box) + (box.HalfHeight * 2f)).ToArray();
        Expect(Near(tops[1] - tops[0], High - Low) && Near(tops[1], feet + (standing * 2f)) && avatars[0].Animator.IsLow && !avatars[1].Animator.IsLow,
            $"di due pedine, una accovacciata, si colpiscono fino a {tops[0]:0.00} e a {tops[1]:0.00} m");
        foreach (var avatar in avatars)
        {
            _play.RemoveChild(avatar);
            avatar.Free();
        }

        static float HurtFeet(Hurtbox box) => box.GetNode<CollisionShape3D>("Collision").GlobalPosition.Y - box.HalfHeight;
    }

    private void UnderThePassage()
    {
        // In piedi non si passa, nemmeno correndo, e contro l'architrave non ci si abbassa da sé.
        foreach (var keys in new[] { "move_up", "run,move_up" })
        {
            Place(Passage + new Vector3(0f, 0f, 3f));
            Press(keys);
            var lowered = 0;
            for (var step = 0; step < 90; step++)
            {
                Step();
                lowered += _player.IsLow ? 1 : 0;
            }

            Release();
            Expect(lowered == 0 && _player.GlobalPosition.Z > Passage.Z + 1.2f, $"in piedi con «{keys}» si arriva a {_player.GlobalPosition - Passage} dal passaggio basso, e in {lowered} passi ci si è abbassati da soli");
        }

        // Bassi si passa; sotto, né il comando né la corsa rialzano; fuori ci si rialza senza ripetere.
        foreach (var byRunning in new[] { true, false })
        {
            Place(Passage + new Vector3(0f, 0f, 3f));
            var host = View();
            Toggle();
            Press("move_up");
            var step = 0;
            while (_player.GlobalPosition.Z > Passage.Z && step++ < 200)
            {
                Step();
                See(host, step);
            }

            Expect(_player.IsLow && Mathf.Abs(_player.GlobalPosition.Z - Passage.Z) < 0.1f, $"accovacciati sotto l'architrave si arriva a {_player.GlobalPosition - Passage}");
            Release();
            if (byRunning)
            {
                Press("run,move_up");
            }
            else
            {
                Toggle();
            }

            for (var still = 0; still < 5; still++)
            {
                Step();
                See(host, ++step);
            }

            Expect(_player.IsLow && Mathf.IsEqualApprox(_capsule.Height, Low), $"sotto l'architrave ci si rialza ({(byRunning ? "correndo" : "col comando")})");
            Press("move_up");
            var (last, most) = (_player.GlobalPosition.Z, 0f);
            while (_player.IsLow && step++ < 400)
            {
                Step();
                See(host, step);
                most = Mathf.Max(most, _player.IsLow ? (last - _player.GlobalPosition.Z) * 60f : 0f);
                last = _player.GlobalPosition.Z;
            }

            var rose = Passage.Z - _player.GlobalPosition.Z;
            for (var after = 0; after < 40; after++)
            {
                Step();
                See(host, ++step);
            }

            var speed = Speed();
            Release();
            Expect(rose is > 1.2f and < 1.5f && Near(most, Crouch) && !_player.IsLow && Near(speed, byRunning ? Run : Walk),
                $"usciti dal passaggio ci si rialza a {rose:0.00} m dal centro, fin lì al più a {most:0.00} m/s, e poi si va a {speed:0.00}");
            Expect(host.Rejected == 0, $"sotto il passaggio l'ospite rifiuta {host.Rejected} stati su {host.Seen}: {host.Last}");
        }

        // Chi dice di stare in piedi lì sotto, l'ospite lo rimanda indietro.
        var liar = new LoftCheck.HostView(_play, _player.Parameters!, Passage, isLow: true);
        liar.See(Passage, 2, isLow: true);
        var honest = liar.Rejected;
        liar.See(Passage, 4);
        Expect(honest == 0 && liar.Rejected == 1, $"sotto l'architrave l'ospite rifiuta {honest} stati bassi su 2 e {liar.Rejected - honest} in piedi su 1");
    }

    // Cambi a caso attorno e sotto il passaggio, anche contro gli stipiti, anche a metà: il corpo non è mai in piedi dentro
    // l'architrave, l'ospite accetta tutto, e alla fine si esce sempre.
    private void NobodyGetsStuck()
    {
        var random = new Random(112);
        var (rejected, seen, inside, worst) = (0, 0, 0, string.Empty);
        for (var walk = 0; walk < 60; walk++)
        {
            Place(Passage + new Vector3(0f, 0f, 2.4f), random.Next(8) * 45f);
            var host = View();
            var step = 0;
            for (var change = 0; change < 35; change++)
            {
                Release();
                if (random.Next(3) == 0)
                {
                    Toggle();
                }

                // Perlopiù verso il centro del passaggio.
                var away = _player.GlobalPosition - Passage;
                var heading = random.Next(3) > 0 ? Mathf.Atan2(away.X, away.Z) : random.Next(24) * Mathf.Pi / 12f;
                _camera.SetLook(heading, 0f);
                Press($"{Keys[random.Next(1, 5)]}{(random.Next(2) == 0 ? ",move_up" : string.Empty)}{(random.Next(3) == 0 ? ",run" : string.Empty)}");
                for (var held = random.Next(4, 30); held > 0; held--)
                {
                    Step();
                    See(host, ++step);
                    var at = _player.GlobalPosition - Passage;
                    var isUnder = Mathf.Abs(at.X) < 2f && Mathf.Abs(at.Z) < 1f;
                    inside += isUnder ? 1 : 0;
                    worst = isUnder && !_player.IsLow && worst.Length == 0 ? $"in piedi sotto l'architrave in {at}" : worst;
                }
            }

            Release();
            var end = _player.GlobalPosition - Passage;
            if (Mathf.Abs(end.X) < 1.1f && Mathf.Abs(end.Z) < 1.3f)
            {
                _camera.SetLook(0f, 0f);
                Press("move_up");
                for (var held = 0; held < 120; held++)
                {
                    Step();
                    See(host, ++step);
                }

                Release();
                end = _player.GlobalPosition - Passage;
                worst = end.Z > -1.3f && worst.Length == 0 ? $"da lì sotto non si esce, fermi in {end}" : worst;
            }

            Place(Meadow);
            StandUp();
            rejected += host.Rejected;
            seen += host.Seen;
            worst = host.Rejected > 0 && worst.Length == 0 ? host.Last : worst;
        }

        GD.Print($"[test-game] attorno al passaggio basso: {seen} stati, {rejected} rifiutati, {inside} passi lì sotto");
        Expect(inside > 1000 && rejected == 0 && worst.Length == 0, $"attorno al passaggio basso: {inside} passi sotto, {rejected} stati rifiutati su {seen}; {worst}");
    }

    private void TheStairs()
    {
        foreach (var (name, from, heading, stop) in new (string, Vector3, float, Func<Vector3, bool>)[]
        {
            ("salendo", new Vector3(-11f, 0f, -0.5f), 180f, at => at.Z > 6.6f),
            ("scendendo", new Vector3(-11f, LoftCheck.DeckHeight, 7f), 0f, at => at.Z < -0.2f),
            ("dal bordo", new Vector3(-8f, LoftCheck.DeckHeight, 7.5f), -90f, at => at.X > -6f && at.Y < 0.01f),
        })
        {
            Place(from, heading);
            Toggle();
            var host = View();
            var (steps, back, stood) = (0, 0f, 0);
            Press("move_up");
            while (!stop(_player.GlobalPosition) && ++steps < 400)
            {
                var at = _player.GlobalPosition;
                Step();
                See(host, steps);
                var moved = _player.GlobalPosition.Y - at.Y;
                back = Mathf.Max(back, name == "salendo" ? -moved : moved);
                stood += _player.IsLow ? 0 : 1;
            }

            Release();
            Expect(steps < 400 && back < 0.02f && stood == 0, $"{name} accovacciati: {steps} passi, a ritroso di {back:0.000} m, {stood} in piedi, fino a {_player.GlobalPosition}");
            Expect(host.Rejected == 0, $"{name} accovacciati l'ospite rifiuta {host.Rejected} stati su {host.Seen}: {host.Last}");
            StandUp();
        }
    }

    // Premendo contro un muro alto, dritto o in un angolo, non ci si abbassa; e chi è accovacciato contro il muro si rialza.
    private void AWallDoesNotLower()
    {
        var wall = new StaticBody3D { CollisionLayer = ThirdPersonCamera.BodiesLayer | ThirdPersonCamera.CameraLayer, Position = Meadow + new Vector3(0f, 2f, -5f) };
        wall.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(20f, 4f, 1f) } });
        wall.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(1f, 4f, 20f) }, Position = new Vector3(3f, 0f, 5f) });
        _play.AddChild(wall);
        var lowered = 0;
        for (var heading = -75f; heading < 90f; heading += 15f)
        {
            Place(Meadow + new Vector3(0f, 0f, -2f), heading);
            Press("run,move_up");
            for (var step = 0; step < 90; step++)
            {
                Step();
                lowered += _player.IsLow ? 1 : 0;
            }

            Release();
            Toggle();
            Press("move_up");
            Steps(30);
            var low = _player.IsLow;
            Toggle();
            Steps(3);
            Expect(low && !_player.IsLow, $"contro un muro a {heading}° ci si abbassa: {low}, e ci si rialza: {!_player.IsLow}");
            Release();
        }

        _play.RemoveChild(wall);
        wall.Free();
        Expect(lowered == 0, $"premendo contro un muro ci si abbassa da soli in {lowered} passi");
    }

    // Lastre col sotto a ogni altezza: premendo in piedi contro il bordo, con partenze sfasate di poco, l'ospite non trova mai che
    // lì in piedi non ci si sta, e non ci si abbassa da sé; chi bara e ci sta sotto in piedi è respinto, anche vicino al bordo.
    private void TheLowSlabs()
    {
        // Ogni lastra ha il suo pavimento, nuovo: di quanto il motore affonda il corpo dipende anche da chi dei due trova prima.
        var center = Passage;
        foreach (var bottom in new[] { 1.5f, 1.65f, 1.7f, 1.75f, 1.82f })
        {
            center += new Vector3(0f, 0f, 60f);
            TestFloor.Add(_play, center);
            var slab = new StaticBody3D { CollisionLayer = ThirdPersonCamera.BodiesLayer | ThirdPersonCamera.CameraLayer, Position = center + new Vector3(0f, bottom + 0.25f, 0f) };
            slab.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(3f, 0.5f, 2f) } });
            _play.AddChild(slab);
            var (lowered, unfit, where) = (0, 0, string.Empty);
            var passed = 0;
            foreach (var keys in new[] { "move_up", "run,move_up" })
            {
                foreach (var heading in new[] { 0f, 30f, 60f, 90f, 135f, 180f, 225f, 270f })
                {
                    for (var late = 0f; late < 0.14f; late += 0.01f)
                    {
                        var (sin, cos) = Mathf.SinCos(Mathf.DegToRad(heading));
                        Place(center + (new Vector3(sin, 0f, cos) * (2.9f + late)), heading);
                        var host = View();
                        Press(keys);
                        for (var step = 1; step <= 60; step++)
                        {
                            Step();
                            See(host, step * 2); // ogni passo, non uno su due
                            lowered += _player.IsLow ? 1 : 0;
                            var at = _player.GlobalPosition - center;
                            passed += Mathf.Abs(at.X) < 1.5f && Mathf.Abs(at.Z) < 1f ? 1 : 0;
                        }

                        Release();
                        unfit += host.Unfit;
                        where = host.Unfit > 0 && where.Length == 0 ? $"{keys} a {heading}°, {host.Last}" : where;
                        Place(Meadow);
                        StandUp();
                    }
                }
            }

            GD.Print($"[test-game] contro una lastra a {bottom} m: {passed} passi lì sotto, {lowered} bassi da soli, {unfit} stati dove per l'ospite non ci si sta");
            Expect(lowered == 0 && unfit == 0 && passed > 0 == bottom > High, $"contro una lastra a {bottom} m ci si abbassa da soli in {lowered} passi, in piedi si arriva sotto in {passed}, e per l'ospite non ci si sta {unfit} volte: {where}");
            foreach (var under in new[] { center, center + new Vector3(0f, 0f, 0.95f), center + new Vector3(1.45f, 0f, 0f) })
            {
                var liar = new LoftCheck.HostView(_play, _player.Parameters!, under, isLow: true);
                liar.See(under, 2);
                Expect(liar.Rejected == (bottom < High ? 1 : 0), $"in piedi sotto una lastra a {bottom} m, in {under - center} dal centro, l'ospite rifiuta {liar.Rejected} stati su 1");
            }

            _play.RemoveChild(slab);
            slab.Free();
        }
    }

    // Ai fotogrammi veri: la posa e il passo. Ciò che vedono gli altri è in strumenti/test-sync.
    private async Task ItIsSeen()
    {
        var motion = _player.Animator.Motion!;
        Place(Meadow);
        Press("move_up");
        await Seconds(0.3);
        Toggle();
        await Seconds(0.1);
        var halfway = motion.LowWeight;
        await Seconds(0.5);
        var (low, walks) = (motion.LowWeight, motion.StepWeight);
        Release();
        await Seconds(0.4);
        var (still, stillSteps) = (motion.LowWeight, motion.StepWeight);
        Toggle();
        await Seconds(0.6);
        Expect(halfway is > 0f and < 1f && low == 1f && walks > 0.9f && still == 1f && stillSteps < 0.05f && motion.LowWeight == 0f,
            $"a schermo ci si abbassa di {halfway:0.00} e poi di {low:0.00}, coi passi a {walks:0.00}; da fermi {still:0.00}, coi passi a {stillSteps:0.00}; rialzati {motion.LowWeight:0.00}");
        await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.PhysicsFrame);
    }

    private void TheCameraGoesDownGently()
    {
        Place(Meadow);
        Show(60);
        var start = _camera.GlobalPosition.Y;
        foreach (var down in new[] { true, false })
        {
            Toggle();
            var (before, most, wrong, frames, end) = (_camera.GlobalPosition.Y, 0f, 0f, 0, down ? start - (High - Low) : start);
            while (Mathf.Abs(_camera.GlobalPosition.Y - end) > 0.001f && ++frames < 60)
            {
                Show(1);
                var moved = _camera.GlobalPosition.Y - before;
                (most, wrong) = (Mathf.Max(most, Mathf.Abs(moved)), Mathf.Max(wrong, down ? moved : -moved));
                before = _camera.GlobalPosition.Y;
            }

            Expect(frames is > 10 and < 30 && most < 0.04f && wrong < 0.001f, $"la camera {(down ? "scende" : "risale")} in {frames} fotogrammi, al più di {most:0.000} m in uno, al contrario di {wrong:0.000}, fino a {before - start:0.00} m");
        }
    }

    // Abbassandosi di corsa a ridosso dell'architrave, girando lo sguardo lì sotto e uscendo: la camera resta fuori dalla pietra.
    private void TheCameraStaysOutOfTheLintel()
    {
        var query = new PhysicsShapeQueryParameters3D { Shape = new SphereShape3D { Radius = 0.1f }, CollisionMask = ThirdPersonCamera.CameraLayer };
        var space = _player.GetWorld3D().DirectSpaceState;
        var (shown, inARow, buried, where) = (0, 0, 0, string.Empty);
        foreach (var pitch in new[] { 0f, -35f, 35f })
        {
            for (var heading = 0f; heading < 360f; heading += 45f)
            {
                Place(Passage + new Vector3(0.2f, 0f, 2.2f));
                Show(30);
                Press("run,move_up");
                for (var step = 0; step < 150; step++)
                {
                    if (step is 6 or 60)
                    {
                        Toggle();
                    }

                    if (step == 60)
                    {
                        Release();
                    }

                    if (step == 90)
                    {
                        Press("move_up");
                    }

                    // Fermi lì sotto lo sguardo gira; poi si esce dritti.
                    _camera.SetLook(step is > 60 and < 90 ? Mathf.DegToRad(heading) * (step - 60) / 30f : 0f, Mathf.DegToRad(pitch));
                    Show(1);
                    shown++;
                    query.Transform = new Transform3D(Basis.Identity, _camera.GlobalPosition);
                    if (_camera.GlobalPosition.Y > 0.15f && space.IntersectShape(query, 1).Count > 0)
                    {
                        inARow++;
                        where = inARow > buried ? $"in {_camera.GlobalPosition - Passage}, personaggio in {_player.GlobalPosition - Passage}, passo {step}, sguardo {heading}° e {pitch}°" : where;
                        buried = Math.Max(buried, inARow);
                    }
                    else
                    {
                        inARow = 0;
                    }
                }

                Release();
                Place(Meadow);
                StandUp();
            }
        }

        // Entrando la camera passa sotto in fretta, e per un attimo taglia lo spigolo: mai di più (SNZ-119).
        GD.Print($"[test-game] accovacciandosi di corsa sotto l'architrave la camera tocca la pietra al più per {buried} fotogrammi di fila, su {shown}");
        Expect(buried <= 5, $"sotto l'architrave la camera sta nella pietra per {buried} fotogrammi di fila: {where}");
    }

    // Abbassandosi all'ultimo, di corsa, sotto l'ostacolo più basso che c'è: il perno della camera non è ancora sceso tutto, e
    // deve stare sotto la pietra con la sfera intera (il ciclo di ThirdPersonCamera.Lower). Guardando in piano è alto come lei.
    private void TheCameraDivesUnderTheLintel()
    {
        var center = Meadow + new Vector3(0f, 0f, -3f);
        var slab = new StaticBody3D { CollisionLayer = ThirdPersonCamera.BodiesLayer | ThirdPersonCamera.CameraLayer, Position = center + new Vector3(0f, 1.75f, 0f) };
        slab.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(6f, 0.5f, 3f) } });
        _play.AddChild(slab);
        var (under, where, highest) = (0, string.Empty, 0f);
        for (var late = 1; late <= 30; late++)
        {
            Place(Meadow);
            Show(30);
            Press("run,move_up");
            for (var step = 1; step <= 60; step++)
            {
                if (step == late)
                {
                    Toggle();
                }

                Show(1);
                var isUnder = Mathf.Abs(_player.GlobalPosition.Z - center.Z) < 1.35f;
                under += isUnder ? 1 : 0;
                if (isUnder && _camera.GlobalPosition.Y > highest)
                {
                    highest = _camera.GlobalPosition.Y;
                    where = $"personaggio in {_player.GlobalPosition - center}, Ctrl al passo {late}, adesso {step}";
                }
            }

            Release();
            Place(Meadow);
            StandUp();
        }

        _play.RemoveChild(slab);
        slab.Free();
        Expect(under > 300 && highest > 1f && highest < 1.5f - (0.95f * _camera.WallRadius), $"abbassandosi all'ultimo sotto una lastra a 1,5 m il perno della camera sta a {highest:0.00} m, con la sfera nella pietra, {under} passi lì sotto: {where}");
    }

    private void DeathAndReturn()
    {
        var health = _player.Combat.Combatant!.Health;

        // All'aperto: muore basso, resta basso, e tornando in vita è in piedi.
        Place(Meadow);
        Toggle();
        Steps(3);
        health.Lose(health.Max * 2);
        Steps(3);
        var fallen = _player.IsLow && _player.IsDead;
        Toggle();
        Steps(3);
        fallen &= _player.IsLow;
        health.Show(health.Max);
        Steps(2);
        Expect(fallen && !_player.IsLow && Mathf.IsEqualApprox(_capsule.Height, High), $"morto da accovacciato (basso e morto: {fallen}) torna in vita basso: {_player.IsLow}, alto {_capsule.Height}");

        // Sotto l'architrave resta basso finché non esce.
        Toggle();
        Place(Passage);
        health.Lose(health.Max * 2);
        Steps(3);
        health.Show(health.Max);
        Steps(3);
        var under = _player.IsLow;
        Press("move_up");
        Steps(60);
        Release();
        Expect(under && !_player.IsLow, $"tornato in vita sotto l'architrave è basso: {under}, e uscito resta basso: {_player.IsLow}");
        StandUp();
    }

    // Dietro un muro di 1,55 m chi sta in piedi si colpisce e chi è accovacciato no; senza muro tutti e due.
    private async Task AWallCoversWhoIsLow(Main main)
    {
        var strike = main.Simulation!.Content.Abilities.All.First(ability => ability.Targeting.Shape == TargetShape.MeleeArc).Targeting;
        var enemy = _play.Dummy!;
        var wall = new StaticBody3D { CollisionLayer = ThirdPersonCamera.BodiesLayer | ThirdPersonCamera.CameraLayer, Position = enemy.GlobalPosition + new Vector3(0f, 1.55f / 2f, 0.85f) };
        wall.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(4f, 1.55f, 0.1f) } });
        foreach (var (isLow, isWalled) in new[] { (false, false), (true, false), (false, true), (true, true) })
        {
            if (isWalled && wall.GetParent() is null)
            {
                _play.AddChild(wall);
            }

            Place(enemy.GlobalPosition + new Vector3(0f, 0f, 1.7f));
            if (isLow)
            {
                Toggle();
            }

            Steps(2);
            for (var frame = 0; frame < 3; frame++)
            {
                await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.PhysicsFrame);
            }

            var hit = TargetFinder.Find(enemy, new AimDirection(Mathf.Pi, 0f), strike).Contains(_player.Combat.Combatant!);
            Expect(_player.IsLow == isLow && hit == !(isLow && isWalled), $"{(isLow ? "accovacciato" : "in piedi")}{(isWalled ? " dietro un muro basso" : string.Empty)} il colpo prende: {hit}");
            StandUp();
        }

        _play.RemoveChild(wall);
        wall.Free();
    }

    // ARCHITETTURA §9.2, anche accovacciati e sotto l'architrave; e l'ospite che guarda se uno in piedi ci sta.
    private void AStepAllocatesNothing()
    {
        const int Count = 40;
        var ground = _play.GetNode<GroundProbe>("Match/GroundProbe");
        Bytes();
        var allocated = Bytes();
        Expect(allocated == 0, $"{Count} passi accovacciati allocano {allocated} byte");

        long Bytes()
        {
            Place(Passage + new Vector3(0f, 0f, 2f));
            Toggle();
            Press("move_up");
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var step = 0; step < Count; step++)
            {
                _player._PhysicsProcess(Frame);
                ground.Read(Passage, true, _player.GlobalPosition, false);
            }

            var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            Release();
            Place(Meadow);
            StandUp();
            return bytes;
        }
    }

    // Chi ha lasciato la partita sotto il passaggio vero, quello della piazza campione, vi rientra basso; esce e si rialza.
    private static async Task OneComesBackUnderThePassage(Node host, PackedScene mainScene, List<string> failures)
    {
        var place = new Vector3(210f, 0f, 56f);
        var main = await LoftCheck.Open(host, mainScene, Guid.NewGuid(), Main.BaseCampStart with { X = place.X, Y = place.Y, Z = place.Z }, debugCommands: true);
        var player = ((TestPlay)main.World.GetChild(0)).Player;
        var (at, low) = (player.GlobalPosition, player.IsLow);
        Press("move_up");
        for (var step = 0; step < 60; step++)
        {
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        }

        Release();
        if (at.DistanceTo(place) > 0.1f || !low || player.IsLow || Mathf.Abs(player.GlobalPosition.Z - place.Z) < 1.3f)
        {
            failures.Add($"accovacciati: chi rientra sotto il passaggio della piazza è in {at} (basso: {low}), e avanzando in {player.GlobalPosition} (basso: {player.IsLow})");
        }

        LoftCheck.Close(host, main);
    }

    // Le porte vere della piazza campione, con gli stipiti di 25 cm: passandoci in piedi, dritti e di sbieco, anche strisciando, non
    // ci si abbassa mai da soli, e l'ospite non trova mai che lì in piedi non ci si sta.
    private static async Task ARealDoor(Node host, PackedScene mainScene, List<string> failures)
    {
        var main = await LoftCheck.Open(host, mainScene, Guid.NewGuid(), Main.BaseCampStart with { X = 210f, Y = 0f, Z = 53f }, debugCommands: true);
        var check = new CrouchCheck(host, (TestPlay)main.World.GetChild(0), failures);
        await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        foreach (var jamb in new[] { new Vector3(211.09375f, 0f, 43.1875f), new Vector3(188.90625f, 0f, 25.1875f) })
        {
            check.PassTheDoor(jamb);
        }

        LoftCheck.Close(host, main);
    }

    private void PassTheDoor(Vector3 jamb)
    {
        var (lowered, unfit, tries, where) = (0, 0, 0, string.Empty);
        foreach (var keys in new[] { "move_up", "run,move_up" })
        {
            foreach (var side in new[] { -1f, 1f })
            {
                for (var offset = -0.4f; offset <= 1.2f; offset += 0.2f)
                {
                    for (var angle = -30f; angle <= 30f; angle += 15f)
                    {
                        var (from, heading) = (jamb + new Vector3(side * 1.6f, 0f, offset), (side * 90f) + angle);
                        Place(from, heading);
                        var view = View();
                        Press(keys);
                        var low = 0;
                        for (var step = 1; step <= 50; step++)
                        {
                            Step();
                            See(view, step);
                            low += _player.IsLow ? 1 : 0;
                        }

                        Release();
                        (lowered, unfit, tries) = (lowered + low, unfit + view.Unfit, tries + 1);
                        where = low + view.Unfit > 0 && where.Length == 0 ? $"da {from - jamb} dallo stipite, verso {heading}° con «{keys}»: bassi {low} passi su 50" : where;
                        Place(Meadow);
                        StandUp();
                    }
                }
            }
        }

        GD.Print($"[test-game] alla porta in {jamb}: {tries} passaggi, {lowered} passi bassi da soli, {unfit} stati dove per l'ospite non ci si sta");
        Expect(lowered == 0 && unfit == 0, $"alla porta in {jamb}, in piedi, ci si abbassa da soli in {lowered} passi e per l'ospite non ci si sta {unfit} volte, in {tries} passaggi; {where}");
    }

    private static InputEventKey CtrlKey(bool pressed) => new() { PhysicalKeycode = Key.Ctrl, Keycode = Key.Ctrl, Pressed = pressed };

    private LoftCheck.HostView View() => new(_play, _player.Parameters!, _player.GlobalPosition, _player.Rotation.Y, _player.IsLow);

    private void See(LoftCheck.HostView host, int step) => host.See(_player.GlobalPosition, step, _player.Rotation.Y, _player.IsLow, _player.Impulse);

    private void Toggle()
    {
        _host.GetViewport().PushInput(CtrlKey(true));
        _host.GetViewport().PushInput(CtrlKey(false));
    }

    // Comunque fosse, all'aperto.
    private void StandUp()
    {
        Step();
        if (_player.IsLow)
        {
            Toggle();
            Step();
        }

        Expect(!_player.IsLow, $"in {_player.GlobalPosition} non ci si rialza");
    }

    // Da dove comincia la capsula che urta, sopra il personaggio.
    private float Feet() => _player.GetNode<CollisionShape3D>("Collision").Position.Y - (_capsule.Height / 2f);

    private void Place(Vector3 at, float heading = 0f)
    {
        _player.GlobalPosition = at;
        _player.Velocity = Vector3.Zero;
        _player.ResetPhysicsInterpolation();
        _player.Rotation = new Vector3(0f, Mathf.DegToRad(heading), 0f);
        _camera.SetLook(Mathf.DegToRad(heading), 0f);
        Steps(15);
    }

    private void Step()
    {
        _player._PhysicsProcess(Frame);
        _camera._PhysicsProcess(Frame);
    }

    private void Steps(int count)
    {
        for (var step = 0; step < count; step++)
        {
            Step();
        }
    }

    // Un fotogramma per passo.
    private void Show(int frames)
    {
        for (var frame = 0; frame < frames; frame++)
        {
            Step();
            _camera._Process(Frame);
        }
    }

    private float Speed()
    {
        var at = _player.GlobalPosition;
        Step();
        return _player.GlobalPosition.DistanceTo(at) * 60f;
    }

    private static void Press(string actions)
    {
        foreach (var action in actions.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            Input.ActionPress(action);
        }
    }

    private static void Release(string? only = null)
    {
        foreach (var action in Keys.Where(key => only is null || key == only))
        {
            Input.ActionRelease(action);
        }
    }

    private static bool Near(float value, float expected) => Mathf.Abs(value - expected) < 0.05f;

    private void Expect(bool condition, string failure)
    {
        if (!condition && _failures.Count < 40)
        {
            _failures.Add($"accovacciati: {failure}");
        }
    }

    private async Task Seconds(double seconds) => await _host.ToSignal(_host.GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
}
