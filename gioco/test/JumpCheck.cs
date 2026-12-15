using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Common;
using Sanzen.Core.Save;
using Sanzen.Gameplay;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 di SNZ-118: Spazio o A fanno saltare una volta, anche tenuti giù, e su un menu no. Si sale di 1,1 m e si va lontano quanto si
/// correva; un attimo prima di terra e un attimo dopo il bordo valgono. La testa si ferma su soffitti e solai, sopra muri, rocce e
/// ringhiere non si sale e non si passa, e l'ospite accetta tutto; la camera non scatta; la posa e la polvere si vedono, e gli
/// altri le vedono. Passi della fisica dati a mano, come in <see cref="LoftCheck"/>.
/// </summary>
public sealed class JumpCheck
{
    private const double Frame = 1.0 / 60;
    private const float Height = 1.1f;

    // Passi da 1/60 s in aria per un salto da fermi, dalla gravità dei parametri: le prove seguono il parametro (SNZ-118).
    private int Air => Mathf.RoundToInt(2f * Mathf.Sqrt(2f * Height / _player.Parameters!.Gravity) * 60f);

    private static readonly Vector3 Meadow = new(140f, 0f, 100f);
    private static readonly Vector3 Passage = new(140f, 0f, 160f);
    private static readonly string[] Keys = ["run", "move_up", "move_down", "move_left", "move_right", "crouch", "jump"];

    private readonly Node _host;
    private readonly TestPlay _play;
    private readonly PlayerController _player;
    private readonly ThirdPersonCamera _camera;
    private readonly List<string> _failures;
    private float _heightBefore;

    private JumpCheck(Node host, TestPlay play, List<string> failures)
    {
        (_host, _play, _player, _camera, _failures) = (host, play, play.Player, play.Camera, failures);
        TestFloor.Add(play, Meadow);
        TestFloor.Add(play, Passage);
        AddSolid(Passage, (new Vector3(-1.73f, 0.8f, 0f), new Vector3(0.53f, 1.6f, 2f)), (new Vector3(1.73f, 0.8f, 0f), new Vector3(0.53f, 1.6f, 2f)), (new Vector3(0f, 2.1f, 0f), new Vector3(4f, 1f, 2f)));
    }

    public static async Task<List<string>> RunAll(Node host, PackedScene mainScene)
    {
        if (SaveLocation.FromCommandLine() is not { } root)
        {
            return ["salto: la prova vuole la cartella dei salvataggi dalla riga di comando"];
        }

        var campaigns = Path.Combine(root, CampaignStore.CampaignsDirectory);
        var failures = new List<string>();
        try
        {
            var main = await LoftCheck.Open(host, mainScene, Guid.NewGuid(), Main.BaseCampStart);
            var check = new JumpCheck(host, (TestPlay)main.World.GetChild(0), failures);
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
            check.TheRealKeysWork();
            check.ItIsAsHighAndAsFarAsItShould();
            check.JustBeforeTheGroundAndJustAfterTheEdge();
            await check.TheHeadStops();
            await check.WhoStandsOnAWallIsSeen();
            check.NoOneGetsOverTheRails();
            check.NearSomethingLow();
            await check.TheWedgedCanJumpAgain();
            await check.NoOneStaysInAGap();
            await check.WhoIsInTheStoneGetsOut();
            await check.ARailByACrateStillStops();
            check.WhateverHappens();
            check.CrouchedAndSliding();
            check.BlowsDeathAndPuttingBack();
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
        var button = new Button { Text = "menu" };
        _play.AddChild(button);
        button.Pressed += button.Hide;
        foreach (var (name, press, release) in new (string, InputEvent, InputEvent)[]
        {
            ("Spazio", new InputEventKey { PhysicalKeycode = Key.Space, Keycode = Key.Space, Pressed = true }, new InputEventKey { PhysicalKeycode = Key.Space, Keycode = Key.Space }),
            ("A", new InputEventJoypadButton { ButtonIndex = JoyButton.A, Pressed = true }, new InputEventJoypadButton { ButtonIndex = JoyButton.A }),
        })
        {
            button.Hide();
            Place(Meadow);
            var jumps = _player.Jumps;
            Send(press);
            Step();
            var (leaves, top) = (_player.IsAirborne, 0f);
            for (var step = 0; step < 180; step++)
            {
                Step();
                top = Mathf.Max(top, _player.GlobalPosition.Y);
            }

            Send(release);
            Expect(leaves && (byte)(_player.Jumps - jumps) == 1 && Near(top, Height, 0.04f) && !_player.IsAirborne, $"tenendo giù {name} si salta {(byte)(_player.Jumps - jumps)} volte, fino a {top:0.00} m");

            // Su un menu sceglie e basta, anche se la scelta lo chiude.
            button.Show();
            button.GrabFocus();
            jumps = _player.Jumps;
            Send(press);
            Steps(3);
            Send(release);
            Steps(20);
            Expect(!button.Visible && _player.Jumps == jumps, $"con {name} su un menu si salta {(byte)(_player.Jumps - jumps)} volte, e il menu è ancora aperto: {button.Visible}");
        }

        _play.RemoveChild(button);
        button.Free();

        static void Send(InputEvent @event)
        {
            Input.ParseInputEvent(@event);
            Input.FlushBufferedEvents();
        }
    }

    private void ItIsAsHighAndAsFarAsItShould()
    {
        var ways = new List<float>();
        foreach (var keys in new[] { string.Empty, "move_up", "run,move_up", "move_left", "move_down" })
        {
            Place(Meadow + new Vector3(0f, 0f, 12f));
            var host = View();
            var step = 0;
            Press(keys);
            StepAndSee(host, ref step, 30);
            var (from, speed, top, steps) = (_player.GlobalPosition, Speed(), 0f, 0);
            Jump();
            do
            {
                StepAndSee(host, ref step, 1);
                top = Mathf.Max(top, _player.GlobalPosition.Y);
                steps++;
            }
            while (_player.IsAirborne && steps < 100);

            var way = _player.GlobalPosition.DistanceTo(from);
            StepAndSee(host, ref step, 20);
            ways.Add(way);
            Expect(Near(top, Height, 0.04f) && steps >= Air - 1 && steps <= Air + 2 && Mathf.Abs(_player.GlobalPosition.Y) < 0.01f, $"saltando con «{keys}» si sale di {top:0.00} m in {steps} passi, e si finisce in {_player.GlobalPosition - Meadow}");
            Expect(Near(way, speed * steps / 60f, 0.15f) && (keys.Length == 0 || Near(Speed(), speed, 0.1f)), $"saltando con «{keys}» a {speed:0.0} m/s si fanno {way:0.00} m, e poi si va a {Speed():0.0}");
            Accepted(host, $"saltando con «{keys}»");
            Release();
        }

        GD.Print($"[test-game] salto: da fermi {ways[0]:0.00} m, camminando {ways[1]:0.00}, correndo {ways[2]:0.00}");
        Expect(ways[0] < 0.01f && ways[2] > ways[1] * 1.5f, "correndo non si va più lontano");
    }

    private void JustBeforeTheGroundAndJustAfterTheEdge()
    {
        foreach (var (after, expected) in new[] { (Air - 4, 2), (Air - 12, 1) })
        {
            Place(Meadow);
            var jumps = _player.Jumps;
            Jump();
            Steps(after);
            Jump();
            Steps(60);
            Expect((byte)(_player.Jumps - jumps) == expected, $"premendo di nuovo dopo {after} passi si salta {(byte)(_player.Jumps - jumps)} volte, non {expected}");
        }

        foreach (var (late, expected) in new[] { (4, true), (14, false) })
        {
            Place(new Vector3(-9f, LoftCheck.DeckHeight, 7.5f), -90f);
            var (host, step) = (View(), 0);
            Press("run,move_up");
            while (_player.GlobalPosition.Y > LoftCheck.DeckHeight - 0.005f && step < 120)
            {
                StepAndSee(host, ref step, 1);
            }

            StepAndSee(host, ref step, late - 1);
            var at = _player.GlobalPosition.Y;
            Jump();
            var top = 0f;
            for (var fly = 0; fly < 100; fly++)
            {
                StepAndSee(host, ref step, 1);
                top = Mathf.Max(top, _player.GlobalPosition.Y);
            }

            Release();
            Expect(expected ? Near(top, at + Height, 0.05f) : top <= at, $"{late} passi dopo il bordo, a {at:0.00} m, saltando si arriva a {top:0.00}");
            Expect(_player.GlobalPosition.Y is < 0.01f and > -0.01f && !_player.IsAirborne, $"dal bordo si finisce in {_player.GlobalPosition}");
            Accepted(host, $"saltando {late} passi dopo il bordo");
        }
    }

    // Un soffitto pieno e un solaio (che ferma solo la camera e i piedi), da sotto e arrivandoci di corsa: mai dentro.
    private async Task TheHeadStops()
    {
        var middle = Meadow + new Vector3(0f, 0f, -8f);
        var stone = AddSolid(middle, (new Vector3(-3f, 2.8f, 0f), new Vector3(6f, 1f, 6f)));
        var slab = AddSolid(middle, (new Vector3(3f, 2.4f, 0f), new Vector3(6f, 0.2f, 6f)));
        slab.CollisionLayer = ThirdPersonCamera.CameraLayer;
        await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        var inside = new PhysicsShapeQueryParameters3D { Shape = new CapsuleShape3D { Radius = 0.36f, Height = 1.7f }, CollisionMask = ThirdPersonCamera.BodiesLayer | ThirdPersonCamera.CameraLayer, Exclude = [_player.GetRid()] };
        var (sunk, seen, rejected, last, tops) = (0, 0, 0, string.Empty, new Dictionary<float, float>());
        for (var x = -5f; x <= 5f; x += 0.5f)
        {
            foreach (var keys in new[] { string.Empty, "run,move_up", "move_left" })
            {
                for (var z = keys.Length == 0 ? 0f : 4.5f; z <= 7.5f; z += 0.75f)
                {
                    Place(middle + new Vector3(x, 0f, z), steps: 2);
                    var (host, step) = (View(), 0);
                    Press(keys);
                    Jump();
                    for (var fly = 0; fly < 55; fly++)
                    {
                        StepAndSee(host, ref step, 1);
                        inside.Transform = new Transform3D(Basis.Identity, _player.GlobalPosition + (Vector3.Up * 0.93f));
                        sunk += _player.GetWorld3D().DirectSpaceState.IntersectShape(inside, 1).Count > 0 ? 1 : 0;
                        if (keys.Length == 0 && z == 0f)
                        {
                            tops[x] = Mathf.Max(tops.GetValueOrDefault(x), _player.GlobalPosition.Y);
                        }
                    }

                    (seen, rejected) = (seen + host.Seen, rejected + host.Rejected);
                    last = host.Last.Length > 0 ? host.Last : last;
                    Release();
                }
            }
        }

        _play.RemoveChild(stone);
        _play.RemoveChild(slab);
        stone.Free();
        slab.Free();
        GD.Print($"[test-game] saltando sotto due soffitti: {seen} stati, {rejected} rifiutati, {sunk} passi dentro; si arriva a {tops[-3f]:0.00} e {tops[3f]:0.00} m");
        Expect(sunk == 0 && rejected == 0, $"sotto un soffitto {sunk} passi dentro la pietra, {rejected} stati rifiutati su {seen}: {last}");
        Expect(Near(tops[-3f], 0.5f, 0.02f) && Near(tops[3f], 0.5f, 0.02f), $"sotto i soffitti si arriva a {tops[-3f]:0.00} e {tops[3f]:0.00} m, non a 0,50");
    }

    // La prova qui sotto vede chi ci sta davvero: senza le scatole che stanno sopra, fermo e camminando su una roccia, su un muro e su una ringhiera.
    private async Task WhoStandsOnAWallIsSeen()
    {
        var guards = _play.FindChildren("*", nameof(StaticBody3D), true, false).Cast<StaticBody3D>().Where(body => body.CollisionLayer == LevelPlace.GuardsLayer).ToList();
        guards.ForEach(body => body.CollisionLayer = 0);
        await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        foreach (var (what, on, heading) in new[]
        {
            ("una roccia", new Vector3(-5f, 1.5f, -4f), 0f), ("un muro", new Vector3(0f, 2f, -11.94f), 90f),
            ("una ringhiera", new Vector3(-7.0625f, LoftCheck.DeckHeight + 1f, 10.25f), 0f),
        })
        {
            foreach (var keys in new[] { string.Empty, "move_up" })
            {
                Place(on, heading, steps: 2);
                Press(keys);
                var seen = 0;
                for (var step = 0; step < 6; step++)
                {
                    Step();
                    seen += Strays(_player.GlobalPosition) is null ? 0 : 1;
                }

                Release();
                Expect(seen >= 4, $"chi sta su {what}, coi tasti «{keys}», si vede solo {seen} passi su 6: in {_player.GlobalPosition}");
            }
        }

        guards.ForEach(body => body.CollisionLayer = LevelPlace.GuardsLayer);
        await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        Place(Meadow);
    }

    // Dal soppalco contro la ringhiera e i muri, in ogni direzione: non si passa e non ci si sale. Dal varco si scende, saltando, ed è
    // giusto così; ma non si arriva oltre il muro basso dell'area.
    private void NoOneGetsOverTheRails()
    {
        var (tries, rejected, worst) = (0, 0, string.Empty);
        foreach (var from in new[] { new Vector3(-8.5f, LoftCheck.DeckHeight, 8f), new Vector3(-8f, LoftCheck.DeckHeight, 10.5f), new Vector3(-11f, LoftCheck.DeckHeight, 8f) })
        {
            for (var heading = 0f; heading < 360f; heading += 15f)
            {
                foreach (var pressAt in new[] { 8, 14, 20 })
                {
                    Place(from, heading, steps: 2);
                    var (host, step) = (View(), 0);
                    Press("run,move_up");
                    for (var run = 0; run < 130; run++)
                    {
                        if (run == pressAt || run == pressAt + 55)
                        {
                            Jump();
                        }

                        StepAndSee(host, ref step, 1);
                        worst = worst.Length == 0 && Strays(_player.GlobalPosition) is { } how ? $"da {from} verso {heading}°: {how}" : worst;
                    }

                    tries++;
                    rejected += host.Rejected;
                    worst = host.Rejected > 0 && worst.Length == 0 ? host.Last : worst;
                    Release();
                }
            }
        }

        GD.Print($"[test-game] saltando dal soppalco: {tries} corse, {rejected} stati rifiutati");
        Expect(worst.Length == 0, $"saltando dal soppalco {worst}");
    }

    // Fuori dall'area, o fermo sopra un muro, una roccia o una ringhiera.
    private string? Strays(Vector3 at)
    {
        var before = _heightBefore;
        _heightBefore = at.Y;
        if (Mathf.Abs(at.X) > 11.95f || Mathf.Abs(at.Z) > 11.95f || at.Y < -0.05f)
        {
            return $"si esce in {at}";
        }

        // In piano il motore non ha un pavimento (il modo fluttuante di PlayerController.Walk): chi sta in piedi lo dice solo il controllore.
        var isStill = !_player.IsAirborne;
        var isOnRail = isStill && Near(at.Y, before, 0.002f) && Near(at.Y, LoftCheck.DeckHeight + 1f, 0.1f);
        // Chi ci sta sopra, anche camminando, tiene la quota; chi ne scavalca di corsa lo spigolo ci passa per caso, un passo solo.
        var isOnWall = isStill && Near(at.Y, before, 0.002f) && (Near(at.Y, 2f, 0.02f) || Near(at.Y, 1.5f, 0.005f)) && at.X > -9.5f;
        return isOnRail || isOnWall ? $"ci si ferma in {at}" : null;
    }

    // Contro l'architrave a 1,6 m, da ogni parte e in ogni momento: in piedi lì sotto non si va (SNZ-112), ma non si resta appesi, non si
    // torna indietro e a terra si riparte. Il motore scosta da uno spigolo di 6 cm in un passo, anche chi ci cammina contro; una volta
    // ogni tante di 10 (SNZ-126), ma in tutto non si torna indietro di più.
    private void NearSomethingLow()
    {
        var (tries, rejected, longest, pushes, back, whole, worst) = (0, 0, 0, 0, 0f, 0f, string.Empty);
        foreach (var keys in new[] { "move_up", "run,move_up", "run,move_up,move_left" })
        {
            for (var x = -1.3f; x <= 1.31f; x += 0.2f)
            {
                for (var away = 1.3f; away < 4.6f; away += 0.3f)
                {
                    Place(Passage + new Vector3(x, 0f, away), steps: 2);
                    var (host, step, flown) = (View(), 0, 0);
                    Press(keys);
                    StepAndSee(host, ref step, 8);
                    Jump();
                    var front = _player.GlobalPosition.Z;
                    for (var fly = 0; fly < 75; fly++)
                    {
                        var at = _player.GlobalPosition;
                        StepAndSee(host, ref step, 1);
                        flown = _player.IsAirborne ? flown + 1 : 0;
                        longest = Math.Max(longest, flown);
                        pushes += _player.GlobalPosition.Z - at.Z > 0.07f ? 1 : 0;
                        front = Mathf.Min(front, _player.GlobalPosition.Z);
                        (back, whole) = (Mathf.Max(back, _player.GlobalPosition.Z - at.Z), Mathf.Max(whole, _player.GlobalPosition.Z - front));
                    }

                    var stopped = _player.GlobalPosition;
                    Release();
                    Press("move_down");
                    StepAndSee(host, ref step, 30);
                    Release();
                    if (worst.Length == 0 && (host.Rejected > 0 || _player.IsAirborne || _player.GlobalPosition.Z - stopped.Z < 1.5f))
                    {
                        worst = $"con «{keys}» da {x:0.0}, {away:0.0}: da {stopped - Passage} a {_player.GlobalPosition - Passage}, bassi {_player.IsLow}; {host.Last}";
                    }

                    tries++;
                    rejected += host.Rejected;
                    Place(Meadow);
                    StandUp();
                }
            }
        }

        GD.Print($"[test-game] saltando contro un ostacolo basso: {tries} salti, {rejected} stati rifiutati, in aria al più {longest} passi, indietro al più {back * 1000f:0} mm in un passo e {whole * 1000f:0} in tutto");
        Expect(worst.Length == 0 && rejected == 0 && longest < 50 && pushes <= 2 && whole < 0.15f, $"contro un ostacolo basso si sta in aria {longest} passi e si torna indietro di {back:0.000} m in un passo ({pushes} passi oltre 0,07), {whole:0.000} in tutto; {worst}");
    }

    // In un varco più stretto del corpo, per aria: il motore lo tiene fermo, ma il salto finisce e se ne può fare un altro.
    private async Task TheWedgedCanJumpAgain()
    {
        var middle = Meadow + new Vector3(0f, 0f, -8f);
        var walls = AddSolid(middle, (new Vector3(-1.395f, 2f, 0f), new Vector3(2f, 4f, 4f)), (new Vector3(1.395f, 2f, 0f), new Vector3(2f, 4f, 4f)));
        await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        Place(middle + (Vector3.Up * 0.5f));
        var (jumps, height) = (_player.Jumps, _player.GlobalPosition.Y);
        for (var press = 0; press < 3; press++)
        {
            Jump();
            Steps(20);
        }

        Expect((byte)(_player.Jumps - jumps) == 3, $"incastrati a {height:0.00} m, ora a {_player.GlobalPosition.Y:0.00}, premendo tre volte si salta {(byte)(_player.Jumps - jumps)} volte");
        _play.RemoveChild(walls);
        walls.Free();

        // Fra un muro e lo spigolo di uno sgabello ci sta appena: il motore lo terrebbe appeso, e invece cade.
        var corner = AddSolid(middle, (new Vector3(0f, 2f, -0.5f), new Vector3(4f, 4f, 1f)), (new Vector3(0.7f, 0.5f, 0.7f), new Vector3(0.6f, 1f, 0.6f)));
        await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        var hung = 0;
        for (var aside = 0; aside < 40; aside++)
        {
            Place(middle + new Vector3(0.4f - 0.394f - (aside * 0.0001f), 0.5f, 0.3989f), steps: 60);
            hung += _player.IsAirborne ? 1 : 0;
        }

        Expect(hung == 0, $"fra un muro e uno sgabello si resta appesi {hung} volte su 40");
        _play.RemoveChild(corner);
        corner.Free();
        Place(Meadow);
    }

    // Fra due mobili a 0,80 m, quanto è largo il corpo, coi muri dietro: camminando o saltando ci si può finire, ma se ne esce sempre.
    private async Task NoOneStaysInAGap()
    {
        var middle = Meadow + new Vector3(0f, 0f, -8f);
        var furniture = AddSolid(middle, (new Vector3(-0.85f, 0.4f, 0f), new Vector3(0.9f, 0.8f, 0.8f)), (new Vector3(0.85f, 0.9f, 0f), new Vector3(0.9f, 1.8f, 0.6f)), (new Vector3(0f, 1.5f, -1f), new Vector3(6f, 3f, 1f)));
        await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        foreach (var jumps in new[] { false, true })
        {
            var (tries, stuck, where) = (0, 0, string.Empty);
            for (var x = -1.5f; x <= 1.51f; x += 0.5f)
            {
                for (var aim = -0.25f; aim <= 0.26f; aim += 0.1f)
                {
                    foreach (var pressAt in new[] { 2, 8, 14 })
                    {
                        Place(middle + new Vector3(x, 0f, 1.6f), Mathf.RadToDeg(Mathf.Atan2(x - aim, 1.6f)), steps: 2);
                        Press("run,move_up");
                        Steps(pressAt);
                        if (jumps)
                        {
                            Jump();
                        }

                        Steps(80);
                        Release();
                        Steps(20);
                        var at = _player.GlobalPosition;
                        tries++;
                        if (!GetsAway())
                        {
                            stuck++;
                            where = $"in {at - middle}, per aria: {_player.IsAirborne}";
                        }
                    }
                }
            }

            GD.Print($"[test-game] {(jumps ? "saltando" : "correndo")} in un varco di 0,80 m: {tries} prove, {stuck} bloccati");
            Expect(stuck == 0, $"{(jumps ? "saltando" : "correndo")} in un varco di 0,80 m si resta bloccati {stuck} volte su {tries}, {where}");
        }

        _play.RemoveChild(furniture);
        furniture.Free();

        // Provando da ogni parte ci si scosta almeno di 30 cm.
        bool GetsAway()
        {
            var at = _player.GlobalPosition;
            for (var way = 0; way < 8; way++)
            {
                _camera.SetLook(way * Mathf.Pi / 4f, 0f);
                Press("move_up");
                Steps(30);
                Release();
                if (_player.GlobalPosition.DistanceTo(at) > 0.3f)
                {
                    return true;
                }
            }

            return false;
        }
    }

    // Messo dentro lo spigolo di un muro, anche dove la fisica per una capsula dritta non trova il contatto, chi sta fermo ne esce, a terra e per
    // aria.
    private async Task WhoIsInTheStoneGetsOut()
    {
        Expect(_player.GetNode<CollisionShape3D>("Collision").Shape is CapsuleShape3D { Radius: BodySpace.BodyRadius }, "la capsula di player.tscn non è larga come dice BodySpace");
        var corner = Meadow + new Vector3(0f, 0f, -8f);
        var wall = AddSolid(corner, (new Vector3(2f, 2f, -2f), new Vector3(4f, 4f, 4f)));
        await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        var (tries, inside, fastest, where) = (0, 0, 0f, string.Empty);
        foreach (var height in new[] { 0f, 1.5f })
        {
            foreach (var deep in new[] { 0.05f, 0.12f, 0.2f, 0.3f })
            {
                foreach (var aside in new[] { -0.2f, -0.0014f, 0f, 0.0014f, 0.1f })
                {
                    Place(corner + new Vector3(aside, height, 0.4f - deep), steps: 0);
                    for (var step = 0; step < 50; step++)
                    {
                        var at = _player.GlobalPosition;
                        Step();
                        fastest = Mathf.Max(fastest, ((_player.GlobalPosition - at) with { Y = 0f }).Length() * 60f);
                    }

                    var off = _player.GlobalPosition - corner;
                    var away = new Vector2(Mathf.Min(off.X, 0f), Mathf.Max(off.Z, 0f)).Length();
                    tries++;
                    if (away < 0.375f || off.Y > 0.01f)
                    {
                        (inside, where) = (inside + 1, $"da {aside}, {height}, dentro {deep}: in {off}");
                    }
                }
            }
        }

        GD.Print($"[test-game] messo dentro uno spigolo: {tries} volte, {inside} non ne esce, al più a {fastest:0.0} m/s");
        Expect(inside == 0, $"messo dentro uno spigolo non ne esce {inside} volte su {tries}, {where}");
        _play.RemoveChild(wall);
        wall.Free();
        Place(Meadow);
    }

    // Da sopra una cassa la ringhiera accanto, più bassa, non si scavalca camminando: la scatola che ha sopra ferma anche chi è in piano.
    private async Task ARailByACrateStillStops()
    {
        var middle = Meadow + new Vector3(0f, 0f, -8f);
        var crate = AddSolid(middle, (new Vector3(0f, 0.45f, 0f), new Vector3(20f, 0.9f, 1.5f)));
        var rail = AddSolid(middle, (new Vector3(0f, 0.35f, -0.82f), new Vector3(30f, 0.7f, 0.12f)));
        var guard = AddSolid(middle, (new Vector3(0f, 4.7f, -0.82f), new Vector3(30f, 8f, 0.12f)));
        (rail.CollisionLayer, guard.CollisionLayer) = (ThirdPersonCamera.BodiesLayer, LevelPlace.GuardsLayer);
        await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        foreach (var keys in new[] { "move_up", "run,move_up" })
        {
            for (var heading = -40f; heading <= 40f; heading += 20f)
            {
                Place(middle + new Vector3(0f, 0.9f, 0.2f), heading);
                Press(keys);
                Steps(30);
                Release();
                var at = _player.GlobalPosition - middle;
                Expect(at.Z > -0.4f && Near(at.Y, 0.9f, 0.01f), $"dalla cassa con «{keys}» a {heading}° la ringhiera più bassa non ferma: si arriva in {at}");
            }
        }

        foreach (var body in new[] { crate, rail, guard })
        {
            _play.RemoveChild(body);
            body.Free();
        }
    }

    // Comandi e sguardi a caso, saltando spesso, attorno alla scala, alla roccia e al passaggio basso: l'ospite accetta tutto, non si esce,
    // non si sale dove non si deve, e non si va mai più in fretta di chi corre, né in un passo per aria né su mezzo secondo. A terra, in
    // un passo solo, c'è ogni tanto anche la spinta del motore che rimette fuori da uno spigolo, pure senza saltare (fino a 9,7 m/s).
    private void WhateverHappens()
    {
        var random = new Random(118);
        var (jumps, seen, rejected, worst) = (0, 0, 0, string.Empty);
        var (fastest, steady, ago) = (0f, 0f, new Vector3[30]);
        for (var walk = 0; walk < 120; walk++)
        {
            var middle = (walk % 3) switch { 0 => new Vector3(-10f, 0f, 4f), 1 => new Vector3(-5f, 0f, -4f), _ => Passage };
            Place(middle == Passage ? Passage + new Vector3(0f, 0f, 5f) : new Vector3(-9f, 0f, -2f));
            var (host, step, count) = (View(), 0, _player.Jumps);
            Array.Fill(ago, _player.GlobalPosition);
            for (var change = 0; change < 40; change++)
            {
                Release();
                var away = _player.GlobalPosition - middle;
                _camera.SetLook(random.Next(4) > 0 || away.Length() > 10f ? Mathf.Atan2(away.X, away.Z) : random.Next(24) * Mathf.Pi / 12f, 0f);
                Press($"{(random.Next(4) > 0 ? "run" : string.Empty)},{(random.Next(4) > 0 ? "move_up" : Keys[random.Next(1, 5)])}{(random.Next(4) == 0 ? ",move_left" : string.Empty)}");
                var (jumpAt, crouchAt, steps) = (random.Next(4) > 0 ? random.Next(25) : -1, random.Next(4) == 0 ? random.Next(25) : -1, 10 + random.Next(30));
                for (var held = 0; held < steps; held++)
                {
                    if (held == jumpAt)
                    {
                        Jump();
                    }

                    if (held == crouchAt)
                    {
                        Crouch(random.Next(2) == 0);
                    }

                    var at = _player.GlobalPosition;
                    StepAndSee(host, ref step, 1);
                    var flat = (_player.GlobalPosition - at) with { Y = 0f };
                    var place = _player.GlobalPosition - Passage;
                    worst = worst.Length == 0 && !_player.IsLow && place.Y < 1f && Mathf.Abs(place.X) < 1.4f && Mathf.Abs(place.Z) < 1f ? $"in piedi sotto l'architrave in {place}" : worst;
                    fastest = _player.IsAirborne ? Mathf.Max(fastest, flat.Length() * 60f) : fastest;
                    steady = Mathf.Max(steady, ((_player.GlobalPosition - ago[step % ago.Length]) with { Y = 0f }).Length() * 60f / ago.Length);
                    ago[step % ago.Length] = _player.GlobalPosition;
                    worst = worst.Length == 0 && middle != Passage && Strays(_player.GlobalPosition) is { } how ? how : worst;
                }
            }

            Release();
            jumps += (byte)(_player.Jumps - count);
            seen += host.Seen;
            rejected += host.Rejected;
            worst = host.Rejected > 0 && worst.Length == 0 ? host.Last : worst;
            Place(Meadow);
            StandUp();
        }

        GD.Print($"[test-game] saltando a caso: {jumps} salti, {seen} stati, {rejected} rifiutati; al più {fastest:0.0} m/s in un passo per aria e {steady:0.00} su mezzo secondo");
        var most = _player.Parameters!.RunSpeed;
        Expect(fastest < most * 1.12f && steady < most * 1.05f, $"saltando a caso si va a {fastest:0.0} m/s in un passo per aria, e a {steady:0.00} su mezzo secondo");
        Expect(jumps > 1000 && rejected == 0 && worst.Length == 0, $"saltando a caso: {jumps} salti, {rejected} stati rifiutati su {seen}; {worst}");
    }

    private void CrouchedAndSliding()
    {
        foreach (var (name, at, jumps) in new[] { ("all'aperto", Meadow, true), ("sotto l'architrave", Passage, false) })
        {
            Place(Meadow);
            Crouch();
            Steps(2);
            Place(at);
            var low = _player.IsLow;
            Jump();
            Steps(5);
            Expect(low && _player.IsAirborne == jumps && _player.IsLow != jumps, $"accovacciati {name} saltando si è per aria: {_player.IsAirborne}, bassi: {_player.IsLow}");
            Steps(60);
            Place(Meadow);
            StandUp();
        }

        Place(Meadow + new Vector3(0f, 0f, 15f));
        var (host, step) = (View(), 0);
        Press("run,move_up");
        StepAndSee(host, ref step, 30);
        Crouch(holds: true);
        StepAndSee(host, ref step, 10);
        var slides = _player.Impulse == ImpulseKind.Slide;
        Jump();
        StepAndSee(host, ref step, 1);
        Expect(slides && _player is { IsAirborne: true, Impulse: ImpulseKind.None, IsLow: false }, $"scivolando ({slides}) e saltando si è per aria: {_player.IsAirborne}, e si scivola ancora: {_player.Impulse}");
        var fastest = 0f;
        for (var fly = 0; fly < 40; fly++)
        {
            StepAndSee(host, ref step, 1);
            fastest = Mathf.Max(fastest, Speed());
        }

        Expect(fastest <= _player.Parameters!.RunSpeed + 0.01f, $"saltando dalla scivolata si va a {fastest:0.00} m/s");
        StepAndSee(host, ref step, 40);
        Accepted(host, "saltando dalla scivolata");
        Release();
        StandUp();
    }

    private void BlowsDeathAndPuttingBack()
    {
        // Un colpo in aria parte, e non frena.
        Place(Meadow + new Vector3(0f, 0f, 15f));
        Press("run,move_up");
        Steps(30);
        Jump();
        Steps(5);
        var speed = Speed();
        var blow = _play.PlayerCombat.Attack();
        Steps(10);
        Expect(blow is { IsSuccess: true } && Near(Speed(), speed, 0.01f), $"in aria si colpisce: {blow is { IsSuccess: true }}, e da {speed:0.0} m/s si va a {Speed():0.0}");
        Release();
        Steps(90);

        // Chi muore in aria cade dritto, e tornato in vita non riparte.
        var health = _player.Combat.Combatant!.Health;
        Place(Meadow + new Vector3(0f, 0f, 15f));
        Press("run,move_up");
        Steps(30);
        Jump();
        Steps(15);
        health.Lose(health.Max * 2);
        Step();
        var at = _player.GlobalPosition;
        Steps(60);
        var fallen = _player.GlobalPosition;
        Expect(at.Y > 0.8f && Mathf.Abs(fallen.Y) < 0.01f && (fallen - at).Length() < at.Y + 0.05f && !_player.IsAirborne, $"morto in aria in {at - Meadow} si finisce in {fallen - Meadow}");
        Release();
        health.Show(health.Max);
        Steps(5);
        Expect(!_player.IsAirborne, "tornato in vita salta da sé");

        Place(Meadow);
        Jump();
        Steps(15);
        var back = Meadow + new Vector3(0f, 0f, 3f);
        _player.PutBack(back);
        Steps(3);
        Expect(_player.GlobalPosition.DistanceTo(back) < 0.02f, $"riportato a terra a metà del salto si è in {_player.GlobalPosition - Meadow}");
        Steps(10);
    }

    // Di quanto cambia, da un fotogramma all'altro, lo spostamento della camera: allo stacco, in aria e atterrando, mai uno scatto.
    // Guardando in su è il prato che accorcia il braccio, al passo di sempre (SNZ-107).
    private void TheCameraFollowsWithoutJumps()
    {
        var query = new PhysicsShapeQueryParameters3D { Shape = new SphereShape3D { Radius = 0.1f }, CollisionMask = ThirdPersonCamera.CameraLayer };
        var space = _player.GetWorld3D().DirectSpaceState;
        foreach (var (name, keys, pitch) in new[] { ("da fermi", string.Empty, 0f), ("correndo", "run,move_up", 0f), ("guardando in su", "run,move_up", 35f), ("guardando in giù", string.Empty, -50f) })
        {
            Place(Meadow + new Vector3(0.2f, 0f, 10f));
            _camera.SetLook(0f, Mathf.DegToRad(pitch));
            Show(60);
            Press(keys);
            var (before, velocity, jump, buried, when) = (_camera.GlobalPosition, Vector3.Zero, 0f, 0, 0);
            for (var frame = 0; frame < 130; frame++)
            {
                if (frame == 45)
                {
                    Jump();
                }

                Show(1);
                var moved = _camera.GlobalPosition - before;
                before = _camera.GlobalPosition;
                if (frame > 30 && (moved - velocity).Length() > jump)
                {
                    (jump, when) = ((moved - velocity).Length(), frame);
                }

                velocity = moved;
                query.Transform = new Transform3D(Basis.Identity, _camera.GlobalPosition);
                buried += space.IntersectShape(query, 1).Count > 0 && _camera.GlobalPosition.Y > 0.15f ? 1 : 0;
            }

            Release();
            GD.Print($"[test-game] saltando {name} la camera cambia passo al più di {jump * 1000f:0} mm in un fotogramma, al {when}");
            Expect(jump < (pitch > 0f ? 0.12f : 0.03f) && buried == 0, $"saltando {name} la camera scatta di {jump:0.000} m al fotogramma {when}, e sta nella pietra in {buried}");
        }

        Place(Meadow);
        Show(30);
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
            Place(Meadow, steps: 1);
            await Seconds(0.8);
            Jump();
            var (air, land, dust, early, share) = (0f, 0f, 0, 0, 1f);
            for (var time = 0.0; time < 1.2; time += _host.GetProcessDeltaTime())
            {
                await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.ProcessFrame);
                (air, land) = (Mathf.Max(air, motion.AirWeight), Mathf.Max(land, motion.LandWeight));
                share = motion.AirWeight == 1f ? Mathf.Min(share, motion.LeapShare) : share;
                dust = Math.Max(dust, effects.Dust.Count);
                early = land == 0f ? dust : early;
            }

            await Seconds(0.8);
            seen.Add($"{level}: {dust}");
            Expect(air == 1f && land > 0.8f && share < 0.05f && motion is { AirWeight: 0f, LandWeight: 0f }, $"a schermo il salto da fermi conta {air:0.00}, la falcata {share:0.00}, l'atterraggio {land:0.00}");
            Expect(early == 0 && dust >= (level == Core.Data.Graphics.GraphicsLevel.High ? 6 : 3) && dust <= 12 && effects.Dust.Count == 0, $"a {level} i cubetti di polvere sono {early} in volo, {dust} atterrando e {effects.Dust.Count} dopo");
        }

        GraphicsOptions.Use(before);
        GD.Print($"[test-game] polvere di chi atterra, {string.Join(", ", seen)}");
        Place(Meadow + new Vector3(0f, 0f, 15f), steps: 1);
        Press("run,move_up");
        await Seconds(0.5);
        Jump();
        await Seconds(0.3);
        Expect(motion is { AirWeight: 1f, LeapShare: > 0.9f }, $"saltando di corsa il volo conta {motion.AirWeight:0.00} e la falcata {motion.LeapShare:0.00}");
        await Seconds(0.6);
        Jump();
        var probe = new AllocationProbe();
        _play.AddChild(probe);
        await probe.Finished;
        probe.Free();
        Release();
        Expect(probe.Bytes < CameraCheck.MaxFrameBytes * (probe.Frames + probe.Steps), $"saltando {probe.Frames} fotogrammi e {probe.Steps} passi allocano {probe.Bytes} byte");
        await Seconds(0.5);
    }

    // La pedina di uno che è già per aria quando compare è in volo dal primo fotogramma; e quella di chi salta due volte di fila,
    // coi messaggi dell'atterraggio persi, ricomincia lo stacco.
    private async Task TheOthersSeeIt()
    {
        var avatar = GD.Load<PackedScene>("res://scenes/gameplay/player_avatar.tscn").Instantiate<PlayerAvatar>();
        avatar.Animator.SetSpeeds(_player.Parameters!);
        (avatar.IsAirborne, avatar.Jumps) = (true, 7);
        _play.AddChild(avatar);
        avatar.GlobalPosition = Meadow + Vector3.Up;
        await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.ProcessFrame);
        await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.ProcessFrame);
        var motion = avatar.Animator.Motion!;
        var first = motion.AirWeight;
        for (var time = 0.0; time < 0.4; time += _host.GetProcessDeltaTime())
        {
            await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.ProcessFrame);
            avatar.Position += Vector3.Down * 2.5f * (float)_host.GetProcessDeltaTime();
        }

        var late = motion.AirPhase;
        avatar.Jumps = 8;
        await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.ProcessFrame);
        await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.ProcessFrame);
        var again = motion.AirPhase;
        avatar.IsAirborne = false;
        await Seconds(0.8);
        Expect(first == 1f && late > 0.6f && again < 0.4f && motion.AirWeight == 0f, $"la pedina per aria quando compare conta {first:0.00}, al punto {late:0.00}; saltando di nuovo {again:0.00}; a terra {motion.AirWeight:0.00}");
        _play.RemoveChild(avatar);
        avatar.Free();
        await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.PhysicsFrame);
    }

    private void AStepAllocatesNothing()
    {
        Measure();
        var (allocated, flown) = Measure();
        Expect(allocated == 0 && flown > Air - 6, $"{flown} passi di salto allocano {allocated} byte");

        (long Bytes, int Flown) Measure()
        {
            Place(Meadow + new Vector3(0f, 0f, 15f));
            Press("run,move_up");
            Steps(30);
            Jump();
            var flown = 0;
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (var step = 0; step < 60; step++)
            {
                _player._PhysicsProcess(Frame);
                flown += _player.IsAirborne ? 1 : 0;
            }

            var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            Release();
            Steps(40);
            return (bytes, flown);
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

    private LoftCheck.HostView View() => new(_play, _player.Parameters!, _player.GlobalPosition, _player.Rotation.Y, _player.IsLow, _player.Jumps);

    private void StepAndSee(LoftCheck.HostView host, ref int step, int count)
    {
        for (var one = 0; one < count; one++)
        {
            Step();
            host.See(_player.GlobalPosition, ++step, _player.Rotation.Y, _player.IsLow, _player.Impulse, _player.IsAirborne, _player.Jumps);
        }
    }

    private void Accepted(LoftCheck.HostView host, string how) => Expect(host.Rejected == 0, $"{how} l'ospite rifiuta {host.Rejected} stati su {host.Seen}: {host.Last}");

    private void Jump()
    {
        _host.GetViewport().PushInput(new InputEventAction { Action = "jump", Pressed = true });
        _host.GetViewport().PushInput(new InputEventAction { Action = "jump", Pressed = false });
    }

    private void Crouch(bool holds = false)
    {
        if (holds)
        {
            Input.ActionPress("crouch");
        }

        _host.GetViewport().PushInput(new InputEventAction { Action = "crouch", Pressed = true });
        _host.GetViewport().PushInput(new InputEventAction { Action = "crouch", Pressed = false });
    }

    private void StandUp()
    {
        Steps(60);
        if (_player.IsLow)
        {
            Crouch();
            Step();
        }

        Steps(35);
        Expect(!_player.IsLow, $"in {_player.GlobalPosition} non ci si rialza");
    }

    private void Place(Vector3 at, float heading = 0f, int steps = 15)
    {
        _player.PutBack(at);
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

    private async Task Seconds(double seconds)
    {
        for (var time = 0.0; time < seconds; time += _host.GetProcessDeltaTime())
        {
            await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.ProcessFrame);
        }
    }

    private float Speed()
    {
        var velocity = _player.Velocity;
        return new Vector2(velocity.X, velocity.Z).Length();
    }

    private static void Press(string keys)
    {
        foreach (var key in keys.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            Input.ActionPress(key);
        }
    }

    private static void Release()
    {
        foreach (var key in Keys)
        {
            Input.ActionRelease(key);
        }
    }

    private static bool Near(float value, float expected, float within) => Mathf.Abs(value - expected) < within;

    private void Expect(bool isRight, string failure)
    {
        if (!isRight)
        {
            _failures.Add($"salto: {failure}");
        }
    }
}
