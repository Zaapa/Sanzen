using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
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
            check.TheWallsHold();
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

    // In ogni direzione contro muri, spigoli e stipiti, e a metà si gira: mai oltre, mai su, e mai dentro. Premendo contro un
    // muro il motore ogni tanto affonda il corpo di 3 cm e lo rimette fuori al passo dopo: un passo solo si accetta.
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
        GD.Print($"[test-game] di corsa, {walks} corse e {atWalls} passi contro un muro o uno spigolo, {touches} affondati di 3 cm: {(worst.Length == 0 ? "mai dentro" : worst)}");
        Expect(worst.Length == 0 && atWalls > 1000 && touches < 10, $"di corsa contro i muri ({atWalls} passi): {worst}");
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
