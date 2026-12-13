using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Graphics;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Save;
using Sanzen.Gameplay;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 di SNZ-111, nella scena di prova: tenendo Maiusc, o premendo la levetta sinistra, si corre, e lasciando si
/// torna al passo senza scatti; all'indietro, da fermi e durante un colpo no; di corsa non si entra nei muri, si sale e si
/// scende la scala e si cade dal bordo, e l'ospite accetta tutto; a schermo c'è la corsa. Passi della fisica dati a mano,
/// come in <see cref="LoftCheck"/>, di cui usa la scena e l'ospite.
/// </summary>
public sealed class RunCheck
{
    private const double Frame = 1.0 / 60;
    private const float Walk = 5f;
    private const float Run = 8f;

    // Un pavimento vuoto, lontano dalla scena.
    private static readonly Vector3 Meadow = new(100f, 0f, 100f);

    private readonly Node _host;
    private readonly TestPlay _play;
    private readonly PlayerController _player;
    private readonly ThirdPersonCamera _camera;
    private readonly List<string> _failures = [];

    private RunCheck(Node host, TestPlay play) => (_host, _play, _player, _camera) = (host, play, play.Player, play.Camera);

    public static async Task<List<string>> RunAll(Node host, PackedScene mainScene)
    {
        if (SaveLocation.FromCommandLine() is not { } root)
        {
            return ["corsa: la prova vuole la cartella dei salvataggi dalla riga di comando"];
        }

        var campaigns = Path.Combine(root, CampaignStore.CampaignsDirectory);
        try
        {
            var main = await LoftCheck.Open(host, mainScene, Guid.NewGuid(), Main.BaseCampStart);
            var check = new RunCheck(host, (TestPlay)main.World.GetChild(0));
            TestFloor.Add(check._play, Meadow);
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
            check.Expect(check._player.Parameters is { MoveSpeed: Walk, RunSpeed: Run }, $"dal file dei parametri vengono {check._player.Parameters}");
            check.TheRealKeysWork();
            check.TheSpeedFollowsTheCommandAndTheWay();
            check.ABlowStopsTheRun();
            await check.TheRunIsSeen();
            await check.ADiagonalDoesNotHop();
            await check.TheDustAndTheWindAreSeen();
            check.TheWallsHold();
            await check.TheHostAcceptsWhoSlidesAlongAWall();
            check.TheStairsAndTheEdge();
            LoftCheck.Close(host, main);
            return check._failures;
        }
        finally
        {
            foreach (var action in new[] { "run", "move_up", "move_down", "move_left", "move_right" })
            {
                Input.ActionRelease(action);
            }

            if (Directory.Exists(campaigns))
            {
                Directory.Delete(campaigns, recursive: true);
            }
        }
    }

    // Come arrivano davvero: con Maiusc giù, anche la W dice di avere Maiusc.
    private void TheRealKeysWork()
    {
        foreach (var (name, press, release) in new (string, InputEvent, InputEvent)[]
        {
            ("Maiusc", new InputEventKey { PhysicalKeycode = Key.Shift, Keycode = Key.Shift, Pressed = true }, new InputEventKey { PhysicalKeycode = Key.Shift, Keycode = Key.Shift }),
            ("la levetta sinistra", new InputEventJoypadButton { ButtonIndex = JoyButton.LeftStick, Pressed = true }, new InputEventJoypadButton { ButtonIndex = JoyButton.LeftStick }),
        })
        {
            Place(Meadow, 0f);
            Send(press);
            Send(new InputEventKey { PhysicalKeycode = Key.W, Keycode = Key.W, ShiftPressed = name == "Maiusc", Pressed = true });
            var running = Speeds(20)[^1];
            Send(release);
            var walking = Speeds(20)[^1];
            Send(new InputEventKey { PhysicalKeycode = Key.W, Keycode = Key.W });
            var still = Speeds(1)[^1];
            Expect(Near(running, Run) && Near(walking, Walk) && still == 0f, $"con {name} si va a {running:0.00} m/s, lasciando a {walking:0.00}, lasciando anche la W a {still:0.00}");
        }

        static void Send(InputEvent @event)
        {
            Input.ParseInputEvent(@event);
            Input.FlushBufferedEvents();
        }
    }

    private void TheSpeedFollowsTheCommandAndTheWay()
    {
        foreach (var (keys, expected) in new[]
        {
            ("move_up", Run), ("move_up,move_left", Run), ("move_up,move_right", Run), ("move_left", Run), ("move_right", Run),
            ("move_down", Walk), ("move_down,move_left", Walk), ("move_down,move_right", Walk), ("", 0f),
        })
        {
            Place(Meadow, 30f);
            Press(keys);
            var before = Speeds(10);
            Press("run");
            var during = Speeds(25);
            Release("run");
            var after = Speeds(25);
            Release(keys);
            var walk = keys.Length == 0 ? 0f : Walk;
            float[] all = [.. before, .. during, .. after];
            var jump = all.Zip(all.Skip(1)).Max(pair => Mathf.Abs(pair.Second - pair.First));
            Expect(Near(before[^1], walk) && Near(during[^1], expected) && Near(after[^1], walk) && jump < 0.3f,
                $"con «{keys}» si va a {before[^1]:0.00} m/s, con la corsa a {during[^1]:0.00}, lasciandola a {after[^1]:0.00}, con salti di {jump:0.00} m/s in un passo");
        }
    }

    // Come giocando: col tasto della corsa sempre giù, si colpisce e si ricomincia a correre da sé.
    private void ABlowStopsTheRun()
    {
        Place(Meadow, -60f);
        Press("run,move_up");
        Speeds(30);
        var host = new LoftCheck.HostView(_play, _player.Parameters!, _player.GlobalPosition, _player.Rotation.Y);
        var used = _play.PlayerCombat.Attack();
        host.Strike();
        var speeds = new List<float>();
        for (var step = 1; step <= 60; step++)
        {
            speeds.AddRange(Speeds(1));
            host.See(_player.GlobalPosition, step, _player.Rotation.Y);
        }

        Release("run,move_up");
        Expect(used is { IsSuccess: true }, $"correndo non si colpisce: {used?.Errors.FirstOrDefault()}");
        Expect(speeds.Take(30).Skip(13).All(speed => Near(speed, Walk)) && Near(speeds[^1], Run), $"colpendo di corsa si va a {string.Join(" ", speeds.Select(speed => speed.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)))}");
        Expect(host.Rejected == 0, $"colpendo di corsa l'ospite rifiuta {host.Rejected} stati: {host.Last}");
    }

    // Ai fotogrammi veri: la posa la fa CharacterAnimator da quanto si sposta il corpo.
    private async Task TheRunIsSeen()
    {
        var motion = _player.Animator.Motion!;
        Place(Meadow, 0f);
        Press("move_up");
        await Seconds(0.4);
        var walking = motion.RunWeight;
        Press("run");
        await Seconds(0.6);
        var running = motion.RunWeight;
        Release("run");
        await Seconds(0.6);
        var back = motion.RunWeight;
        Release("move_up");

        // I passi dati a mano durano un sessantesimo solo dentro un passo della fisica.
        await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        Expect(walking < 0.01f && running > 0.95f && back < 0.05f, $"a schermo la corsa conta {walking:0.00} camminando, {running:0.00} correndo e {back:0.00} tornando al passo");
    }

    // Passando da avanti alla diagonale e ritorno, al passo e di corsa, il bacino va su e giù quanto andando dritto.
    private async Task ADiagonalDoesNotHop()
    {
        var skeleton = _player.GetNode<Skeleton3D>("Body/Model/Skeleton3D");
        var pelvis = skeleton.FindBone("pelvis");
        foreach (var run in new[] { "", "run" })
        {
            var ranges = new List<float>();
            foreach (var side in new[] { "", "move_left", "move_right" })
            {
                Place(Meadow + new Vector3(0f, 0f, 15f), 0f);
                Press(run);
                Press("move_up");
                await Seconds(0.4);
                var (low, high) = (float.MaxValue, float.MinValue);
                for (var turn = 0; turn < 6; turn++)
                {
                    Press(turn % 2 == 0 ? side : "");
                    Release(turn % 2 == 0 ? "" : side);
                    for (var time = 0.0; time < 0.25; time += _host.GetProcessDeltaTime())
                    {
                        await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.ProcessFrame);
                        var height = skeleton.GetBonePosePosition(pelvis).Y * 750f;
                        (low, high) = (Mathf.Min(low, height), Mathf.Max(high, height));
                    }
                }

                Release("run,move_up,move_left,move_right");
                ranges.Add(high - low);
            }

            GD.Print($"[test-game] {(run.Length > 0 ? "di corsa" : "al passo")} il bacino va su e giù di {ranges[0]:0} mm andando dritto, di {ranges[1]:0} e {ranges[2]:0} entrando e uscendo dalle diagonali");
            Expect(ranges[0] > 25f && ranges.Max() < ranges[0] + 5f, $"{(run.Length > 0 ? "di corsa" : "al passo")} nelle diagonali il bacino va su e giù di {ranges[1]:0} e {ranges[2]:0} mm, dritto di {ranges[0]:0}");
        }

        await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.PhysicsFrame);
    }

    // SNZ-111: polvere a ogni appoggio e poche scie, solo di corsa e coi piedi a terra; mai davanti al mirino; meno con Bassa.
    private async Task TheDustAndTheWindAreSeen()
    {
        var effects = _player.GetNode<RunEffects>("RunEffects");
        var before = GraphicsOptions.Settings;
        GraphicsOptions.Use(before.Choose(GraphicsLevel.High));
        var walking = await Seen("move_up", Meadow);
        var running = await Seen("run,move_up", Meadow);
        var backwards = await Seen("run,move_down", Meadow);
        var falling = await Seen("run,move_up", Meadow + (Vector3.Up * 300f));

        // In pausa restano dove sono, e riprendono.
        Place(Meadow + new Vector3(0f, 0f, 15f), 0f);
        Press("run,move_up");
        await Seconds(0.7);
        var probe = new AllocationProbe();
        _play.AddChild(probe);
        await probe.Finished;
        _host.GetTree().Paused = true;
        await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.ProcessFrame);
        var (dust, wind) = (effects.Dust.Count, effects.Wind.Count);
        var places = Enumerable.Range(0, dust).Select(effects.Dust.PlaceOf).ToList();
        await Seconds(0.6);
        var isStill = (dust, wind) == (effects.Dust.Count, effects.Wind.Count) && places.SequenceEqual(Enumerable.Range(0, dust).Select(effects.Dust.PlaceOf)) && dust + wind > 0;
        _host.GetTree().Paused = false;
        Release("run,move_up");
        await Seconds(0.6);
        var left = effects.Dust.Count + effects.Wind.Count;

        GraphicsOptions.Use(before.Choose(GraphicsLevel.Low));
        var low = await Seen("run,move_up", Meadow);
        GraphicsOptions.Use(before);
        await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.PhysicsFrame);

        GD.Print($"[test-game] effetti insieme, al più, polvere e scie: al passo {walking}, di corsa {running}, all'indietro {backwards}, cadendo {falling}, a Bassa {low}; {probe.Frames} fotogrammi e {probe.Steps} passi di corsa allocano {probe.Bytes} byte");
        Expect(walking == (0, 0) && backwards == (0, 0) && falling == (0, 0) && left == 0, $"polvere e scie ci sono anche al passo {walking}, all'indietro {backwards}, cadendo {falling}, da fermi {left}");
        Expect(running is { Dust: >= 4 and <= 16, Wind: >= 1 and <= 8 } && low is { Dust: >= 2 and <= 8, Wind: 0 }, $"di corsa si vedono {running} polvere e scie, a Bassa {low}");
        Expect(isStill, "col gioco in pausa polvere e scie si muovono");
        Expect(probe.Bytes < CameraCheck.MaxFrameBytes * (probe.Frames + probe.Steps), $"correndo {probe.Frames} fotogrammi e {probe.Steps} passi allocano {probe.Bytes} byte");

        async Task<(int Dust, int Wind)> Seen(string keys, Vector3 middle)
        {
            Place(middle + new Vector3(0f, 0f, 15f), 0f, steps: 1);
            Press(keys);
            await Seconds(0.7);
            var most = (Dust: 0, Wind: 0);
            for (var time = 0.0; time < 1.0; time += _host.GetProcessDeltaTime())
            {
                await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.ProcessFrame);
                most = (Math.Max(most.Dust, effects.Dust.Count), Math.Max(most.Wind, effects.Wind.Count));
                for (var trail = 0; trail < effects.Wind.Count; trail++)
                {
                    var off = Mathf.RadToDeg((-_camera.GlobalBasis.Z).AngleTo(effects.Wind.PlaceOf(trail) - _camera.GlobalPosition));
                    Expect(off > 3f, $"una scia sta a {off:0.0}° dal mirino");
                }
            }

            Release(keys);
            await Seconds(0.5);
            return most;
        }
    }

    // In ogni direzione contro muri, spigoli e stipiti, e a metà si gira: mai oltre, mai su, e mai dentro. Premendo contro un
    // muro il motore ogni tanto affonda il corpo di qualche centimetro (fino a 8, a ogni velocità, anche al passo) e lo rimette
    // fuori al passo dopo: un passo solo si accetta.
    private void TheWallsHold()
    {
        var inside = new PhysicsShapeQueryParameters3D
        {
            Shape = new CapsuleShape3D { Radius = 0.37f, Height = 1.7f }, // 3 cm meno del corpo
            CollisionMask = ThirdPersonCamera.BodiesLayer,
            Exclude = [_player.GetRid()],
        };
        var (walks, atWalls, sunk, touches, worst) = (0, 0, 0, 0, string.Empty);
        Press("run,move_up");
        foreach (var start in new[]
        {
            new Vector3(0f, 0f, 3f), new Vector3(-5f, 0f, -1.5f), new Vector3(3f, 0f, 5f), new Vector3(1.5f, 0f, 0f),
            new Vector3(2f, 0f, -8.7f), new Vector3(8.7f, 0f, -8.7f), new Vector3(-2f, 0f, 1.2f), new Vector3(8.7f, 0f, -4f),
        })
        {
            for (var heading = 0f; heading < 360f; heading += 7.5f)
            {
                Place(start, heading, steps: 0);
                (walks, sunk) = (walks + 1, 0);
                for (var step = 0; step < 100; step++)
                {
                    _camera.SetLook(Mathf.DegToRad(heading + (step < 50 ? 0f : 50f)), 0f);
                    var moved = Speeds(1)[0];
                    atWalls += moved < Run - 0.1f ? 1 : 0;
                    inside.Transform = new Transform3D(Basis.Identity, _player.GlobalPosition + (Vector3.Up * 0.95f));
                    var onTheStairs = _player.GlobalPosition is { X: < -9f, Z: > 0f };
                    var hits = _player.GetWorld3D().DirectSpaceState.IntersectShape(inside, 1);
                    (sunk, touches) = hits.Count > 0 ? (sunk + 1, touches + 1) : (0, touches);
                    if (worst.Length == 0 && (moved > Run * 1.02f || _player.GlobalPosition.Y < -0.01f || (_player.GlobalPosition.Y > 0.6f && !onTheStairs) || sunk > 1))
                    {
                        var into = hits.Count > 0 ? ((Node)hits[0]["collider"]).GetPath().ToString() : "niente";
                        worst = $"da {start} verso {heading}°, al passo {step}, a {moved:0.00} m/s in {_player.GlobalPosition}, dentro {into}";
                    }
                }
            }
        }

        Release("run,move_up");
        GD.Print($"[test-game] di corsa, {walks} corse e {atWalls} passi contro un muro o uno spigolo, {touches} affondati per un passo: {(worst.Length == 0 ? "mai dentro" : worst)}");
        Expect(worst.Length == 0 && atWalls > 1000 && touches < 10, $"di corsa contro i muri ({atWalls} passi): {worst}");
    }

    // Un muro lungo: tenendo la corsa di lato o in diagonale ci si scorre contro, e dove si va lo decide il muro. Chi finisce
    // all'indietro rispetto allo sguardo rallenta al passo, e l'ospite, che guarda gli spostamenti, non rifiuta niente.
    private async Task TheHostAcceptsWhoSlidesAlongAWall()
    {
        var wall = new StaticBody3D { CollisionLayer = ThirdPersonCamera.BodiesLayer | ThirdPersonCamera.CameraLayer, Position = Meadow + new Vector3(2f, 1.5f, 0f) };
        wall.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(0.5f, 3f, 39f) } });
        _play.AddChild(wall);
        await _host.ToSignal(_host.GetTree(), SceneTree.SignalName.PhysicsFrame);
        var (walks, rejected, shortest, worst) = (0, 0, float.MaxValue, string.Empty);
        foreach (var keys in new[] { "move_left", "move_right", "move_up,move_left", "move_up,move_right", "move_up" })
        {
            for (var heading = 0f; heading < 360f; heading += 7.5f)
            {
                // Da quale parte si finirà: si parte dall'altro capo, per avere muro davanti.
                Press(keys);
                var input = Input.GetVector("move_left", "move_right", "move_up", "move_down");
                var way = new Vector3(input.X, 0f, input.Y).Rotated(Vector3.Up, Mathf.DegToRad(heading));
                if (way.X < 0.25f)
                {
                    Release(keys);
                    continue; // non va contro il muro
                }

                Place(Meadow + new Vector3(0f, 0f, way.Z > 0f ? -14f : 14f), heading, steps: 0);
                var host = new LoftCheck.HostView(_play, _player.Parameters!, _player.GlobalPosition, _player.Rotation.Y);
                var from = _player.GlobalPosition;
                Press("run");
                for (var step = 1; step <= 180; step++)
                {
                    Step();
                    host.See(_player.GlobalPosition, step, _player.Rotation.Y);
                }

                Release("run");
                Release(keys);
                walks++;
                rejected += host.Rejected;
                var along = Mathf.Abs(_player.GlobalPosition.Z - from.Z);
                shortest = Mathf.Abs(way.Z) > 0.5f ? Mathf.Min(shortest, along) : shortest;
                worst = host.Rejected > 0 && worst.Length == 0 ? $"«{keys}» guardando a {heading}°: {host.Rejected} rifiuti su {host.Seen}, {along:0.0} m lungo il muro" : worst;
            }
        }

        _play.RemoveChild(wall);
        wall.Free();
        GD.Print($"[test-game] di corsa lungo un muro: {walks} corse, {rejected} stati rifiutati dall'ospite, la più corta {shortest:0.0} m in 3 s");
        Expect(walks > 50 && rejected == 0 && shortest > 4.5f * 3f, $"di corsa lungo un muro l'ospite rifiuta {rejected} stati in {walks} corse: {worst}; la più corta fa {shortest:0.0} m");
    }

    // La scala del soppalco su e giù col comando della corsa, e giù dal bordo: i numeri della scena sono in LoftCheck.
    private void TheStairsAndTheEdge()
    {
        foreach (var (name, from, heading, stop) in new (string, Vector3, float, Func<Vector3, bool>)[]
        {
            ("salendo", new Vector3(-11f, 0f, -3f), 180f, at => at.Z > 6.6f),
            ("scendendo", new Vector3(-11f, LoftCheck.DeckHeight, 9f), 0f, at => at.Z < -1f),
            ("dal bordo", new Vector3(-9.5f, LoftCheck.DeckHeight, 7.5f), -90f, at => at.X > -6f && at.Y < 0.01f),
        })
        {
            Place(from, heading);
            var host = new LoftCheck.HostView(_play, _player.Parameters!, _player.GlobalPosition, _player.Rotation.Y);
            var (steps, fastest, back) = (0, 0f, 0f);
            Press("run,move_up");
            while (!stop(_player.GlobalPosition) && ++steps < 200)
            {
                var at = _player.GlobalPosition;
                Step();
                var moved = _player.GlobalPosition - at;
                fastest = Mathf.Max(fastest, (name == "dal bordo" ? moved with { Y = 0f } : moved).Length() * 60f);
                back = Mathf.Max(back, name == "salendo" ? -moved.Y : moved.Y);
                host.See(_player.GlobalPosition, steps, _player.Rotation.Y);
            }

            Release("run,move_up");
            Expect(steps < 200 && fastest is > Run - 0.2f and < Run * 1.25f && back < 0.02f, $"{name} di corsa: {steps} passi, al più {fastest:0.00} m/s, a ritroso di {back:0.000} m, fino a {_player.GlobalPosition}");
            Expect(host.Rejected == 0, $"{name} di corsa l'ospite rifiuta {host.Rejected} stati su {host.Seen}: {host.Last}");
        }
    }

    private void Place(Vector3 at, float heading, int steps = 15)
    {
        _player.GlobalPosition = at;
        _player.Velocity = Vector3.Zero;
        _player.ResetPhysicsInterpolation();
        _player.Rotation = new Vector3(0f, Mathf.DegToRad(heading), 0f);
        _camera.SetLook(Mathf.DegToRad(heading), 0f);
        for (var step = 0; step < steps; step++)
        {
            Step();
        }
    }

    private void Step()
    {
        _player._PhysicsProcess(Frame);
        _camera._PhysicsProcess(Frame);
    }

    // Quanto ci si sposta in ogni passo, in metri al secondo.
    private float[] Speeds(int steps)
    {
        var speeds = new float[steps];
        for (var step = 0; step < steps; step++)
        {
            var at = _player.GlobalPosition;
            Step();
            speeds[step] = _player.GlobalPosition.DistanceTo(at) * 60f;
        }

        return speeds;
    }

    private static void Press(string actions)
    {
        foreach (var action in actions.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            Input.ActionPress(action);
        }
    }

    private static void Release(string actions)
    {
        foreach (var action in actions.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            Input.ActionRelease(action);
        }
    }

    private static bool Near(float speed, float expected) => Mathf.Abs(speed - expected) < 0.05f;

    private void Expect(bool condition, string failure)
    {
        if (!condition)
        {
            _failures.Add($"corsa: {failure}");
        }
    }

    private async Task Seconds(double seconds) => await _host.ToSignal(_host.GetTree().CreateTimer(seconds), SceneTreeTimer.SignalName.Timeout);
}
