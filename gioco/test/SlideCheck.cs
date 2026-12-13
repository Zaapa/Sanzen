using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Common;
using Sanzen.Core.Save;
using Sanzen.Core.Sim;
using Sanzen.Gameplay;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 di SNZ-119: correndo, Ctrl o la levetta destra premuta fanno scivolare; camminando accovacciano. La scivolata frena piano e
/// finisce in piedi, o accovacciati col comando giù o senza spazio; passa sotto il passaggio basso e ci si ferma sotto; contro
/// muri, spigoli, scale e bordi non si entra in niente, e l'ospite accetta tutto; la camera non scatta; la posa e la polvere si vedono;
/// morire o essere riportati indietro a metà non lascia niente. Passi della fisica dati a mano, come in <see cref="LoftCheck"/>.
/// </summary>
public sealed class SlideCheck
{
    private const double Frame = 1.0 / 60;
    private const float Run = 8f;
    private const float Crouch = 2.5f;
    private const float Way = 4.48f; // (1,1 + 0,3) / 2 della corsa, per 0,8 s

    // Della camera sotto il passaggio: metri di cambio di passo, e fotogrammi di fila (a 60 al secondo).
    private const float MostCameraJump = 0.27f;
    private const int MostBuried = 10;
    private const int MostHidden = 12;

    private static readonly Vector3 Meadow = new(100f, 0f, 100f);
    private static readonly Vector3 Passage = new(100f, 0f, 160f);
    private static readonly string[] Keys = ["run", "move_up", "move_down", "move_left", "move_right", "crouch"];

    private readonly Node _host;
    private readonly TestPlay _play;
    private readonly PlayerController _player;
    private readonly ThirdPersonCamera _camera;
    private readonly List<string> _failures;

    private SlideCheck(Node host, TestPlay play, List<string> failures)
    {
        (_host, _play, _player, _camera, _failures) = (host, play, play.Player, play.Camera, failures);
        TestFloor.Add(play, Meadow);
        TestFloor.Add(play, Passage);
        AddSolid(Passage, (new Vector3(-1.73f, 0.8f, 0f), new Vector3(0.53f, 1.6f, 2f)), (new Vector3(1.73f, 0.8f, 0f), new Vector3(0.53f, 1.6f, 2f)), (new Vector3(0f, 2.1f, 0f), new Vector3(4f, 1f, 2f)));
    }

    private bool IsSliding => _player.Impulse == ImpulseKind.Slide;

    public static async Task<List<string>> RunAll(Node host, PackedScene mainScene)
    {
        if (SaveLocation.FromCommandLine() is not { } root)
        {
            return ["scivolata: la prova vuole la cartella dei salvataggi dalla riga di comando"];
        }

        var campaigns = Path.Combine(root, CampaignStore.CampaignsDirectory);
        var failures = new List<string>();
        try
        {
            var main = await LoftCheck.Open(host, mainScene, Guid.NewGuid(), Main.BaseCampStart);
            var check = new SlideCheck(host, (TestPlay)main.World.GetChild(0), failures);
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
            check.TheRealKeysWork();
            check.ItBrakesGentlyAndEndsAsAsked();
            check.UnderThePassage();
            await check.TheWallsHold();
            check.TheStairsAndTheEdge();
            check.WhateverHappens();
            check.NoBlowWhileSliding(() => main.Simulation!.Tick(new SimTick(0, 60)));
            check.DeathAndPuttingBack();
            check.TheCameraFollowsWithoutJumps();
            await check.ItIsSeen();
            await check.TheOthersSeeIt();
            check.AStepAllocatesNothing();
            LoftCheck.Close(host, main);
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
            ("Ctrl", new InputEventKey { PhysicalKeycode = Key.Ctrl, Keycode = Key.Ctrl, Pressed = true }, new InputEventKey { PhysicalKeycode = Key.Ctrl, Keycode = Key.Ctrl }),
            ("la levetta destra premuta", new InputEventJoypadButton { ButtonIndex = JoyButton.RightStick, Pressed = true }, new InputEventJoypadButton { ButtonIndex = JoyButton.RightStick }),
        })
        {
            foreach (var runs in new[] { true, false })
            {
                Place(Meadow + new Vector3(0f, 0f, 12f));
                Press(runs ? "run,move_up" : "move_up");
                Steps(30);
                Send(press);
                Step();
                var (slides, low) = (IsSliding, _player.IsLow);
                Send(release);
                Steps(70);
                Expect(slides == runs && low && _player.IsLow == !runs, $"con {name} {(runs ? "correndo" : "camminando")}: scivola {slides}, basso {low}, e poi basso {_player.IsLow}");
                Release();
                StandUp();
            }
        }

        static void Send(InputEvent @event)
        {
            Input.ParseInputEvent(@event);
            Input.FlushBufferedEvents();
        }
    }

    private void ItBrakesGentlyAndEndsAsAsked()
    {
        foreach (var holds in new[] { false, true })
        {
            Place(Meadow + new Vector3(0f, 0f, 15f), 20f);
            var host = View();
            var step = RunUp(host);
            var (from, steps, last, jump) = (_player.GlobalPosition, 0, Run, 0f);
            Slide(holds);
            while (steps < 100)
            {
                var speed = Speed();
                See(host, ++step);
                if (!IsSliding)
                {
                    break;
                }

                steps++;
                (last, jump) = (speed, Mathf.Max(jump, Mathf.Abs(speed - last)));
            }

            var way = _player.GlobalPosition.DistanceTo(from);
            for (var after = 0; after < 40; after++)
            {
                Step();
                See(host, ++step);
            }

            var end = Speed();
            See(host, ++step);
            Expect(steps is > 44 and < 50 && Mathf.Abs(way - Way) < 0.2f && jump < 0.9f, $"si scivola per {steps} passi e {way:0.00} m, con salti di {jump:0.00} m/s");
            Expect(_player.IsLow == holds && Near(end, holds ? Crouch : Run), $"col comando {(holds ? "giù" : "lasciato")} si finisce bassi: {_player.IsLow}, a {end:0.00} m/s");
            Expect(host.Rejected == 0, $"scivolando l'ospite rifiuta {host.Rejected} stati su {host.Seen}: {host.Last}");
            Release();
            StandUp();
        }
    }

    private void UnderThePassage()
    {
        // Da lontano ci si ferma sotto, da vicino si passa; lasciando il comando, e ripremendo la corsa, lì sotto non ci si rialza.
        foreach (var (start, isUnder) in new[] { (4.6f, true), (2.2f, false) })
        {
            Place(Passage + new Vector3(0f, 0f, start + 5f));
            var host = View();
            Press("run,move_up");
            var step = 0;
            while (_player.GlobalPosition.Z > Passage.Z + start && step < 200)
            {
                Step();
                See(host, ++step);
            }

            Slide();
            Step();
            See(host, ++step);
            Release("move_up");
            while (IsSliding && step < 300)
            {
                Step();
                See(host, ++step);
            }

            for (var still = 0; still < 20; still++)
            {
                Step();
                See(host, ++step);
            }

            var at = _player.GlobalPosition.Z - Passage.Z;
            Expect((Mathf.Abs(at) < 1.1f) == isUnder && _player.IsLow == isUnder && at < 1.1f, $"scivolando da {start} m ci si ferma a {at:0.00} m dal centro del passaggio, bassi: {_player.IsLow}");
            Press("move_up");
            for (var leaving = 0; leaving < 90; leaving++)
            {
                Step();
                See(host, ++step);
            }

            Expect(!_player.IsLow && _player.GlobalPosition.Z < Passage.Z - 1.3f, $"usciti dal passaggio si è in {_player.GlobalPosition - Passage}, bassi: {_player.IsLow}");
            Expect(host.Rejected == 0, $"scivolando sotto il passaggio l'ospite rifiuta {host.Rejected} stati su {host.Seen}: {host.Last}");
            Release();
            StandUp();
        }
    }

    // Dritti, di striscio, in un angolo e contro uno spigolo: mai dentro, e dritti contro un muro finisce lì.
    private async Task TheWallsHold()
    {
        var walls = AddSolid(Meadow, (new Vector3(0f, 2f, -5f), new Vector3(12f, 4f, 1f)), (new Vector3(4f, 2f, -1f), new Vector3(1f, 4f, 8f)), (new Vector3(-3f, 2f, -1.5f), new Vector3(1f, 4f, 1f)));
        await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        var inside = new PhysicsShapeQueryParameters3D { Shape = new CapsuleShape3D { Radius = 0.37f, Height = 1.35f }, CollisionMask = ThirdPersonCamera.BodiesLayer, Exclude = [_player.GetRid()] };
        var (rejected, slides, stopped, worst) = (0, 0, 0, string.Empty);
        for (var side = -3f; side <= 3f; side += 1.5f)
        {
            for (var heading = -90f; heading <= 90f; heading += 7.5f)
            {
                Place(Meadow + new Vector3(side, 0f, 1.5f), heading, steps: 1);
                var host = View();
                var step = RunUp(host, 22);
                Slide();
                var (sunk, length) = (0, 0);
                for (var after = 0; after < 80; after++)
                {
                    Step();
                    See(host, ++step);
                    length += IsSliding ? 1 : 0;
                    inside.Transform = new Transform3D(Basis.Identity, _player.GlobalPosition + (Vector3.Up * 0.75f));
                    sunk = _player.GetWorld3D().DirectSpaceState.IntersectShape(inside, 1).Count > 0 ? sunk + 1 : 0;
                    worst = worst.Length == 0 && (sunk > 1 || Mathf.Abs(_player.GlobalPosition.Y) > 0.02f) ? $"da {side} m verso {heading}°, al passo {after}, in {_player.GlobalPosition - Meadow}" : worst;
                }

                slides += length > 0 ? 1 : 0;
                stopped += length is > 0 and < 40 ? 1 : 0;
                rejected += host.Rejected;
                worst = host.Rejected > 0 && worst.Length == 0 ? host.Last : worst;
                Release();
                StandUp();
            }
        }

        _play.RemoveChild(walls);
        walls.Free();
        GD.Print($"[test-game] scivolando contro muri e spigoli: {slides} scivolate, {stopped} fermate prima, {rejected} stati rifiutati");
        Expect(worst.Length == 0 && rejected == 0 && slides > 80 && stopped > 20, $"contro i muri {slides} scivolate, {stopped} fermate prima, {rejected} stati rifiutati; {worst}");
    }

    private void TheStairsAndTheEdge()
    {
        foreach (var (name, from, heading, slideAt) in new (string, Vector3, float, Func<Vector3, bool>)[]
        {
            ("verso la salita", new Vector3(-11f, 0f, -4f), 180f, at => at.Z > -0.5f),
            ("a metà salita", new Vector3(-11f, 0f, -4f), 180f, at => at.Y > 1f),
            ("in cima", new Vector3(-11f, 0f, -4f), 180f, at => at.Y > LoftCheck.DeckHeight - 0.8f),
            ("verso la discesa", new Vector3(-11f, LoftCheck.DeckHeight, 10f), 0f, at => at.Z < 7.5f),
            ("a metà discesa", new Vector3(-11f, LoftCheck.DeckHeight, 10f), 0f, at => at.Y < LoftCheck.DeckHeight - 1f),
            ("in fondo", new Vector3(-11f, LoftCheck.DeckHeight, 10f), 0f, at => at.Y < 0.7f),
            ("dal bordo", new Vector3(-11f, LoftCheck.DeckHeight, 7.5f), -90f, at => at.X > -9.2f),
        })
        {
            Place(from, heading);
            var host = View();
            var (step, slid, wrong, airborne, aloft) = (0, 0, 0f, 0, 0);
            Press("run,move_up");
            while (!slideAt(_player.GlobalPosition) && step < 200)
            {
                Step();
                See(host, ++step);
            }

            Expect(step < 200, $"{name} non si arriva dove scivolare, fermi in {_player.GlobalPosition}");
            Slide();
            for (var after = 0; after < 75; after++)
            {
                var at = _player.GlobalPosition;
                Step();
                See(host, ++step);
                var rose = _player.GlobalPosition.Y - at.Y;
                slid += IsSliding ? 1 : 0;
                wrong = Mathf.Max(wrong, name.Contains("salita", StringComparison.Ordinal) || name == "in cima" ? -rose : rose);
                airborne = rose < -0.2f ? airborne + 1 : 0;
                aloft = Math.Max(aloft, IsSliding && airborne > 3 ? airborne : aloft);
            }

            Release();
            var isEdge = name == "dal bordo";
            Expect(isEdge ? slid is > 5 and < 45 && _player.GlobalPosition.Y < 0.01f && !_player.IsLow : slid is > 44 and < 50, $"scivolando {name}: {slid} passi, fino a {_player.GlobalPosition}, basso {_player.IsLow}");
            // Oltre la velocità di corsa, al piede della rampa si va sotto di un soffio per un passo: come in LoftCheck.
            Expect(wrong < 0.06f && aloft == 0, $"scivolando {name} la quota va a ritroso di {wrong:0.000} m, e si scivola per aria per {aloft} passi");
            Expect(host.Rejected == 0, $"scivolando {name} l'ospite rifiuta {host.Rejected} stati su {host.Seen}: {host.Last}");
            StandUp();
        }
    }

    // Comandi e sguardi a caso, correndo quasi sempre, attorno al passaggio e attorno alla scala: l'ospite accetta tutto, non si è mai
    // in piedi sotto l'architrave, e non si scivola mai più in fretta della regola.
    private void WhateverHappens()
    {
        var random = new Random(119);
        var (slides, seen, rejected, worst) = (0, 0, 0, string.Empty);
        for (var walk = 0; walk < 80; walk++)
        {
            var onTheStairs = walk % 2 == 0;
            var middle = onTheStairs ? new Vector3(-11f, 0f, 3f) : Passage;
            Place(onTheStairs ? new Vector3(-11f, 0f, -2f) : Passage + new Vector3(0f, 0f, 5f));
            var host = View();
            var (step, was) = (0, false);
            for (var change = 0; change < 40; change++)
            {
                Release();
                var away = _player.GlobalPosition - middle;
                _camera.SetLook(random.Next(4) > 0 ? Mathf.Atan2(away.X, away.Z) : random.Next(24) * Mathf.Pi / 12f, 0f);
                Press($"{(random.Next(5) > 0 ? "run" : string.Empty)},{(random.Next(4) > 0 ? "move_up" : Keys[random.Next(1, 5)])}{(random.Next(4) == 0 ? ",move_left" : string.Empty)}");
                var pressAt = random.Next(3) > 0 ? random.Next(10) : -1;
                var steps = 10 + random.Next(30);
                for (var held = 0; held < steps; held++)
                {
                    if (held == pressAt)
                    {
                        Slide(random.Next(2) == 0);
                    }

                    var at = _player.GlobalPosition;
                    Step();
                    See(host, ++step);
                    slides += IsSliding && !was ? 1 : 0;
                    was = IsSliding;
                    var flat = (_player.GlobalPosition - at) with { Y = 0f };
                    var place = _player.GlobalPosition - Passage;
                    worst = worst.Length == 0 && !_player.IsLow && Mathf.Abs(place.X) < 2f && Mathf.Abs(place.Z) < 1f ? $"in piedi sotto l'architrave in {place}" : worst;
                    worst = worst.Length == 0 && flat.Length() * 60f > Run * 1.12f ? $"a {flat.Length() * 60f:0.0} m/s in {at}" : worst;
                }
            }

            Release();
            seen += host.Seen;
            rejected += host.Rejected;
            worst = host.Rejected > 0 && worst.Length == 0 ? host.Last : worst;
            Place(Meadow);
            StandUp();
        }

        GD.Print($"[test-game] comandi a caso: {slides} scivolate, {seen} stati, {rejected} rifiutati");
        Expect(slides > 300 && rejected == 0 && worst.Length == 0, $"comandi a caso: {slides} scivolate, {rejected} stati rifiutati su {seen}; {worst}");
    }

    private void NoBlowWhileSliding(Action skipCooldowns)
    {
        Place(Meadow + new Vector3(0f, 0f, 15f));
        RunUp(View());
        Slide();
        Steps(5);
        var during = _play.PlayerCombat.Attack();
        Steps(60);
        var after = _play.PlayerCombat.Attack();

        // Nello stesso passo, prima l'uno o prima l'altro: il colpo parte, e non si scivola.
        foreach (var strikesFirst in new[] { true, false })
        {
            Release();
            Steps(60);
            Place(Meadow + new Vector3(0f, 0f, 15f));
            RunUp(View());
            skipCooldowns();
            var blow = strikesFirst ? _play.PlayerCombat.Attack() : null;
            Slide();
            blow ??= _play.PlayerCombat.Attack();
            Step();
            Expect(blow is { IsSuccess: true } && !IsSliding, $"colpo e scivolata nello stesso passo ({(strikesFirst ? "prima il colpo" : "prima il tasto")}): colpisce {blow is { IsSuccess: true }}, scivola {IsSliding}");
            Release();
            StandUp();
        }

        Expect(during is null && after is { IsSuccess: true }, $"scivolando si colpisce: {during is not null}, e dopo: {after is { IsSuccess: true }}");
        Release();
        Steps(60);
    }

    private void DeathAndPuttingBack()
    {
        var health = _player.Combat.Combatant!.Health;
        Place(Meadow + new Vector3(0f, 0f, 15f));
        RunUp(View());
        Slide(holds: true);
        Steps(15);
        health.Lose(health.Max * 2);
        Step();
        var at = _player.GlobalPosition;
        Steps(20);
        var fallen = _player.IsDead && !IsSliding && _player.GlobalPosition.IsEqualApprox(at);
        Release();
        health.Show(health.Max);
        Steps(3);
        Expect(fallen && !IsSliding && !_player.IsLow, $"morto scivolando resta lì: {fallen}; tornato in vita scivola {IsSliding}, basso {_player.IsLow}");

        Place(Meadow + new Vector3(0f, 0f, 15f));
        RunUp(View());
        Slide();
        Steps(10);
        var back = Meadow + new Vector3(0f, 0f, 12f);
        _player.PutBack(back);
        var stopped = !IsSliding;
        Release("run,move_up");
        Steps(2);
        Expect(stopped && !IsSliding && !_player.IsLow && _player.GlobalPosition.DistanceTo(back) < 0.02f, $"riportato indietro scivola {IsSliding}, basso {_player.IsLow}, in {_player.GlobalPosition - Meadow}");
        Release();
    }

    // Sotto il passaggio basso la pietra si mette fra la testa e la camera, entrando; e uscendo, quando ci si rialza. Da ogni distanza
    // e con ogni sguardo la camera ci passa con un movimento solo: di quanto cambia il suo spostamento da un fotogramma
    // all'altro, per quanti fotogrammi di fila la pietra la tocca, e per quanti copre la testa.
    private void TheCameraFollowsWithoutJumps()
    {
        var query = new PhysicsShapeQueryParameters3D { Shape = new SphereShape3D { Radius = 0.1f }, CollisionMask = ThirdPersonCamera.CameraLayer };
        var space = _player.GetWorld3D().DirectSpaceState;
        foreach (var mode in new[] { "scivolando sul prato", "scivolando, e poi di corsa", "scivolando, e fermandosi", "accovacciati al passo" })
        {
            var isMeadow = mode == "scivolando sul prato";
            var (worst, when) = ((Jump: 0f, Buried: 0, Hidden: 0), ("-", "-", "-"));
            var turn = 0;
            foreach (var pitch in new[] { -60f, -45f, -35f, -25f, -20f, -15f, -10f, -5f, 0f, 10f, 25f })
            {
                for (var start = 1.5f; start <= (isMeadow ? 1.5f : 5f); start += 0.5f)
                {
                    var aside = new[] { 0.9f, 0.2f, -0.8f }[turn++ % 3];
                    var runs = mode != "accovacciati al passo";
                    Place((isMeadow ? Meadow : Passage) + new Vector3(aside, 0f, start + 4f));
                    _camera.SetLook(0f, Mathf.DegToRad(pitch));
                    Show(60);
                    Press(runs ? "run,move_up" : "move_up");
                    var (before, velocity, pressed, buried, hidden) = (_camera.GlobalPosition, Vector3.Zero, -1, 0, 0);
                    for (var frame = 0; frame < (isMeadow ? 130 : 260); frame++)
                    {
                        var z = _player.GlobalPosition.Z - Passage.Z;
                        if (pressed < 0 && (isMeadow ? frame == 30 : z <= start))
                        {
                            Slide();
                            pressed = frame;
                        }

                        if (mode == "scivolando, e fermandosi" && pressed >= 0 && frame == pressed + 2)
                        {
                            Release();
                        }
                        else if (mode == "scivolando, e fermandosi" && frame == pressed + 90)
                        {
                            Press("move_up");
                        }
                        else if (!runs && pressed >= 0 && z < 0f && z > -0.05f && _player.IsLow)
                        {
                            Slide(); // chiede di rialzarsi: succede appena fuori
                        }

                        Show(1);
                        var at = _camera.GlobalPosition;
                        var moved = at - before;
                        before = at;
                        query.Transform = new Transform3D(Basis.Identity, at);
                        buried = at.Y > 0.15f && space.IntersectShape(query, 1).Count > 0 ? buried + 1 : 0;
                        var head = _player.GlobalPosition + (Vector3.Up * 1.2f);
                        hidden = space.IntersectRay(PhysicsRayQueryParameters3D.Create(head, at, ThirdPersonCamera.CameraLayer)).Count > 0 ? hidden + 1 : 0;
                        var jump = frame > 5 ? (moved - velocity).Length() : 0f;
                        velocity = moved;
                        var place = $"da {start} m a {pitch}°, {aside} m di lato, fotogramma {frame}, in {z:0.0}";
                        when = (jump > worst.Jump ? place : when.Item1, buried > worst.Buried ? place : when.Item2, hidden > worst.Hidden ? place : when.Item3);
                        worst = (Mathf.Max(worst.Jump, jump), Math.Max(worst.Buried, buried), Math.Max(worst.Hidden, hidden));
                    }

                    Release();
                    Place(Meadow);
                    StandUp();
                }
            }

            GD.Print($"[test-game] la camera {mode}: cambia passo al più di {worst.Jump * 1000f:0} mm ({when.Item1}); tocca la pietra per {worst.Buried} fotogrammi ({when.Item2}); la testa è coperta per {worst.Hidden} ({when.Item3})");
            Expect(worst.Jump < (isMeadow ? 0.08f : MostCameraJump) && worst.Buried <= (isMeadow ? 0 : MostBuried) && worst.Hidden <= (isMeadow ? 0 : MostHidden),
                $"{mode} la camera scatta di {worst.Jump:0.000} m ({when.Item1}), tocca la pietra per {worst.Buried} fotogrammi ({when.Item2}), e la testa è coperta per {worst.Hidden} ({when.Item3})");
        }
    }

    // Ai fotogrammi veri: la posa, la polvere, e niente memoria.
    private async Task ItIsSeen()
    {
        var motion = _player.Animator.Motion!;
        var effects = _player.GetNode<RunEffects>("RunEffects");
        var before = GraphicsOptions.Settings;
        var seen = new List<string>();
        foreach (var level in new[] { Core.Data.Graphics.GraphicsLevel.High, Core.Data.Graphics.GraphicsLevel.Low })
        {
            GraphicsOptions.Use(before.Choose(level));
            Place(Meadow + new Vector3(0f, 0f, 15f), steps: 1);
            Press("run,move_up");
            await Seconds(0.6);
            Slide();
            await Seconds(0.35);
            var (pose, low) = (motion.SlideWeight, motion.LowWeight);
            var (most, least) = (0, int.MaxValue);
            for (var time = 0.0; time < 0.3; time += _host.GetProcessDeltaTime())
            {
                await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.ProcessFrame);
                (most, least) = (Math.Max(most, effects.Dust.Count), Math.Min(least, effects.Dust.Count));
            }

            Release();
            await Seconds(1.0);
            var left = effects.Dust.Count;
            seen.Add($"{level}: {least}-{most}");
            var isHigh = level == Core.Data.Graphics.GraphicsLevel.High;
            Expect(pose == 1f && low == 1f && motion.SlideWeight == 0f && motion.LowWeight == 0f, $"a schermo la scivolata conta {pose:0.00}, bassi {low:0.00}, e alla fine {motion.SlideWeight:0.00} e {motion.LowWeight:0.00}");
            Expect(least >= (isHigh ? 4 : 1) && most <= (isHigh ? 24 : 12) && left == 0, $"scivolando a {level} i cubetti di polvere sono da {least} a {most}, e dopo {left}");
        }

        GraphicsOptions.Use(before);
        GD.Print($"[test-game] polvere di chi scivola, {string.Join(", ", seen)}");
        Place(Meadow + new Vector3(0f, 0f, 15f), steps: 1);
        Press("run,move_up");
        await Seconds(0.5);
        Slide();
        var probe = new AllocationProbe();
        _play.AddChild(probe);
        await probe.Finished;
        probe.Free();
        Release();
        Expect(probe.Bytes < CameraCheck.MaxFrameBytes * (probe.Frames + probe.Steps), $"scivolando {probe.Frames} fotogrammi e {probe.Steps} passi allocano {probe.Bytes} byte");
        await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.PhysicsFrame);
    }

    // La pedina di uno che sta già scivolando quando compare è distesa dal primo fotogramma.
    private async Task TheOthersSeeIt()
    {
        var avatar = GD.Load<PackedScene>("res://scenes/gameplay/player_avatar.tscn").Instantiate<PlayerAvatar>();
        avatar.CrouchDrop = 0.35f;
        avatar.Animator.SetSpeeds(_player.Parameters!);
        (avatar.IsLow, avatar.Impulse) = (true, ImpulseKind.Slide);
        _play.AddChild(avatar);
        avatar.GlobalPosition = Meadow;
        await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.ProcessFrame);
        await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.ProcessFrame);
        var motion = avatar.Animator.Motion!;
        var (first, dust) = (motion.SlideWeight, 0);
        for (var time = 0.0; time < 0.5; time += _host.GetProcessDeltaTime())
        {
            await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.ProcessFrame);
            avatar.Position += Vector3.Forward * 6f * (float)_host.GetProcessDeltaTime();
            dust = Math.Max(dust, avatar.GetNode<RunEffects>("RunEffects").Dust.Count);
        }

        (avatar.IsLow, avatar.Impulse) = (false, ImpulseKind.None);
        await Seconds(0.5);
        Expect(first == 1f && dust > 3 && motion.SlideWeight == 0f, $"la pedina che scivola quando compare conta {first:0.00}, con {dust} cubetti, e finita {motion.SlideWeight:0.00}");
        _play.RemoveChild(avatar);
        avatar.Free();
        await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.PhysicsFrame);
    }

    private void AStepAllocatesNothing()
    {
        Measure();
        var (allocated, slid) = Measure();
        Expect(allocated == 0 && slid > 40, $"{slid} passi di scivolata allocano {allocated} byte");

        (long Bytes, int Slid) Measure()
        {
            Place(Meadow + new Vector3(0f, 0f, 15f));
            RunUp(View());
            Slide();
            var slid = 0;
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var step = 0; step < 60; step++)
            {
                _player._PhysicsProcess(Frame);
                slid += IsSliding ? 1 : 0;
            }

            var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            Release();
            Steps(40);
            return (bytes, slid);
        }
    }

    private StaticBody3D AddSolid(Vector3 at, params (Vector3 At, Vector3 Size)[] boxes)
    {
        var body = new StaticBody3D { CollisionLayer = ThirdPersonCamera.BodiesLayer | ThirdPersonCamera.CameraLayer, Position = at };
        foreach (var box in boxes)
        {
            body.AddChild(new CollisionShape3D { Position = box.At, Shape = new BoxShape3D { Size = box.Size } });
        }

        _play.AddChild(body);
        return body;
    }

    private LoftCheck.HostView View() => new(_play, _player.Parameters!, _player.GlobalPosition, _player.Rotation.Y, _player.IsLow);

    private void See(LoftCheck.HostView host, int step) => host.See(_player.GlobalPosition, step, _player.Rotation.Y, _player.IsLow, _player.Impulse);

    private int RunUp(LoftCheck.HostView host, int steps = 30)
    {
        Press("run,move_up");
        for (var step = 1; step <= steps; step++)
        {
            Step();
            See(host, step);
        }

        return steps;
    }

    // Il comando, tenuto giù o solo toccato.
    private void Slide(bool holds = false)
    {
        if (holds)
        {
            Input.ActionPress("crouch");
        }

        _host.GetViewport().PushInput(new InputEventAction { Action = "crouch", Pressed = true });
        _host.GetViewport().PushInput(new InputEventAction { Action = "crouch", Pressed = false });
    }

    // Comunque fosse, all'aperto e fermo.
    private void StandUp()
    {
        Steps(2);
        for (var step = 0; step < 60 && IsSliding; step++)
        {
            Step();
        }

        Steps(2);
        if (_player.IsLow)
        {
            Slide();
            Step();
        }

        Steps(35); // anche l'attesa
        Expect(!_player.IsLow, $"in {_player.GlobalPosition} non ci si rialza");
    }

    private void Place(Vector3 at, float heading = 0f, int steps = 15)
    {
        _player.GlobalPosition = at;
        _player.Velocity = Vector3.Zero;
        _player.ResetPhysicsInterpolation();
        _player.Rotation = new Vector3(0f, Mathf.DegToRad(heading), 0f);
        _camera.SetLook(Mathf.DegToRad(heading), 0f);
        Steps(steps);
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
        foreach (var action in only?.Split(',') ?? Keys)
        {
            Input.ActionRelease(action);
        }
    }

    private static bool Near(float value, float expected) => Mathf.Abs(value - expected) < 0.05f;

    private void Expect(bool condition, string failure)
    {
        if (!condition && _failures.Count < 40)
        {
            _failures.Add($"scivolata: {failure}");
        }
    }

    private async Task Seconds(double seconds) => await _host.ToSignal(_host.GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
}
