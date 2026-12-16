using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Save;
using Sanzen.Gameplay;
using Sanzen.World;

namespace Sanzen.Tests;

/// <summary>
/// Livello 2 di SNZ-107: la camera nei corridoi. Si cammina coi tasti e si gira col mouse, simulati, nel corridoio di
/// 2 m di test_interior.tscn e in uno di 4 m montato solo qui, e a ogni fotogramma si guarda dove sta la camera rispetto
/// alla testa: quanto dietro, quanto di lato, quanto il corpo è trasparente. Un fotogramma è un passo da 1/60 di secondo
/// dato a mano, tutti nello stesso passo della fisica: i numeri non dipendono da quanto è carico il PC.
/// </summary>
public sealed class CorridorCheck
{
    private const float Degree = Mathf.Pi / 180f;
    private const double Frame = 1.0 / 60;

    // Uno scatto è uno spostamento rispetto alla testa, in un fotogramma, più lungo di così: 20 cm sono 12 m al secondo.
    // Due si accettano, e corti: girando in fretta contro uno spigolo la camera non può che seguirlo.
    private const float JumpMeters = 0.2f;
    private const int MostJumps = 2;
    private const float LongestJumpMeters = 0.5f;

    // Fermi (SNZ-116), girando lo sguardo la camera si muove di qualche centimetro per fotogramma, mai di più. Premendo avanti contro il muro la testa
    // scivola lungo la parete di 8 cm a fotogramma e la camera con lei: scatti no, ma 16 cm in un fotogramma sì, a 60 come a 180 fotogrammi al secondo.
    private const float StillMeters = 0.02f;
    private const float SlidingMeters = 0.16f;

    // Un'inversione conta se la distanza torna indietro di tanto, e la trasparenza di tanto.
    private const float TurnMeters = 0.1f;
    private const float TurnTransparency = 0.15f;

    // In un giro intero fra due muri la camera si avvicina due volte, e il corpo con lei: tre inversioni.
    private const int MostTurns = 3;

    private readonly Node _host;
    private readonly PlayerController _player;
    private readonly ThirdPersonCamera _camera;
    private readonly PhysicsShapeQueryParameters3D _inWall = new()
    {
        Shape = new SphereShape3D { Radius = 0.15f },
        CollisionMask = ThirdPersonCamera.CameraLayer,
    };

    private bool _running;

    private readonly List<(string Place, string Walk, Seen Seen)> _seen = [];

    private CorridorCheck(Node host, Node play)
    {
        _host = host;
        _player = play.GetNode<PlayerController>("Player");
        _camera = play.GetNode<ThirdPersonCamera>("ThirdPersonCamera");
    }

    public static async Task<List<string>> Run(Node host, PackedScene playScene)
    {
        var play = playScene.Instantiate<Node3D>();
        host.AddChild(play);
        var wide = WideCorridor();
        play.AddChild(wide);
        wide.GlobalPosition = new Vector3(60f, 0f, 0f);
        try
        {
            var check = new CorridorCheck(host, play);
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);

            // Il corridoio va lungo x; a est c'è la stanza. Dentro: da dove si comincia a camminare verso ovest.
            check.Walk(new Vector3(5f, 0f, -8.7f), new Vector3(-1f, 0f, -8.7f), new Vector3(8.7f, 0f, -8.7f));
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
            check.Walk(new Vector3(59f, 0f, 0f), new Vector3(49f, 0f, 0f), new Vector3(64f, 0f, 0f));

            // Di corsa (SNZ-111) gli stessi due corridoi, per la stessa strada: a 8 m/s invece di 5 ci vogliono meno passi.
            check._running = true;
            Input.ActionPress("run");
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
            check.Walk(new Vector3(5f, 0f, -8.7f), new Vector3(-1f, 0f, -8.7f), new Vector3(8.7f, 0f, -8.7f));
            await host.ToSignal(host.GetTree(), SceneTree.SignalName.PhysicsFrame);
            check.Walk(new Vector3(59f, 0f, 0f), new Vector3(49f, 0f, 0f), new Vector3(64f, 0f, 0f));
            return check.Failures();
        }
        finally
        {
            Input.ActionRelease("run");
            CameraOptions.Use(CameraSettings.Default);
            host.RemoveChild(play);
            play.Free();
        }
    }

    /// <summary>Le misure minime di ARCHITETTURA §7.5: corridoio di 4 m, soffitto a 4 m, porta di 2 × 3 m, stanza di 8 m.</summary>
    private static StaticBody3D WideCorridor()
    {
        var body = new StaticBody3D { CollisionLayer = ThirdPersonCamera.BodiesLayer | ThirdPersonCamera.CameraLayer };
        void Box(float x0, float x1, float y0, float y1, float z0, float z1) => body.AddChild(new CollisionShape3D
        {
            Shape = new BoxShape3D { Size = new Vector3(x1 - x0, y1 - y0, z1 - z0) },
            Position = new Vector3(x0 + x1, y0 + y1, z0 + z1) / 2f,
        });

        Box(-13f, 9f, 4f, 4.2f, -5f, 5f);
        Box(-12.3f, 0f, 0f, 4f, -2.3f, -2f);
        Box(-12.3f, 0f, 0f, 4f, 2f, 2.3f);
        Box(-12.3f, -12f, 0f, 4f, -2f, 2f);
        Box(0f, 0.3f, 0f, 4f, -4f, -1f);
        Box(0f, 0.3f, 0f, 4f, 1f, 4f);
        Box(0f, 0.3f, 3f, 4f, -1f, 1f);
        Box(0f, 8.6f, 0f, 4f, -4.3f, -4f);
        Box(0f, 8.6f, 0f, 4f, 4f, 4.3f);
        Box(8.3f, 8.6f, 0f, 4f, -4f, 4f);

        // Il pavimento ferma solo la camera, come in ogni luogo.
        var ground = new StaticBody3D { CollisionLayer = ThirdPersonCamera.CameraLayer };
        ground.AddChild(new CollisionShape3D { Shape = new BoxShape3D { Size = new Vector3(22f, 1f, 10f) }, Position = new Vector3(-2f, -0.5f, 0f) });
        body.AddChild(ground);
        return body;
    }

    private void Walk(Vector3 east, Vector3 west, Vector3 room)
    {
        const float toWest = 90f;
        foreach (var shoulder in new[] { CameraShoulder.Right, CameraShoulder.Left })
        {
            CameraOptions.Use(CameraSettings.Default with { Shoulder = shoulder });
            foreach (var aside in new[] { 0f, 5f, -5f, 15f, -15f, 30f, -30f, 60f, -60f })
            {
                // A 60° si parte da fermi a un passo dallo spigolo della stanza: lì non c'è un prima in cui avvicinarsi.
                See($"dritto a {aside}°", east, toWest + aside, 70, _ => 0f, "move_up", longest: Mathf.Abs(aside) > 45f ? 1f : LongestJumpMeters);
                See($"indietro a {aside}°", west, toWest + aside, 70, _ => 0f, "move_down");
            }

            See("girando piano da -30° a 30° e ritorno", east, toWest - 30f, 240, frame => frame < 120 ? 0.5f : -0.5f, "move_up");
            See("sguardo che oscilla di 10°", east, toWest, 180, frame => 10f * Swing(frame, 60), "move_up");
            See("sguardo che oscilla di 20°", east, toWest, 180, frame => 20f * Swing(frame, 90), "move_up");
            if (room.X > 20f)
            {
                // SNZ-116: fermi contro il muro in fondo al corridoio di 4 m, la camera ha il muro dietro e di lato; girando lo sguardo non salta, né a 60 né a 180 fotogrammi al secondo.
                var wall = west + new Vector3(0.41f, 0f, 0f);
                foreach (var fps in new[] { 60, 180 })
                {
                    See("contro il muro in fondo premendo avanti, sguardo che oscilla di 20°", west, toWest, 180, frame => 20f * Swing(frame, 90), "move_up", longest: SlidingMeters, fps: fps);
                    See("fermi contro il muro in fondo, sguardo che oscilla di 20°", wall, toWest, 180, frame => 20f * Swing(frame, 90), longest: StillMeters, fps: fps);
                }
            }

            See("sguardo che trema di 1° a 15°", east, toWest + 15f, 120, frame => 1f * Swing(frame, 12), "move_up");
            See("sguardo che trema di 1° a -15°", east, toWest - 15f, 120, frame => 1f * Swing(frame, 12), "move_up");
            See("di lato, da un muro all'altro", (east + west) / 2f, toWest, 160, _ => 0f, "move_left", "move_right", 40);
            See("un giro intero da fermi", (east + west) / 2f, toWest, 360, _ => 1f);
            See("dalla stanza al corridoio", room, toWest, 120, _ => 0f, "move_up");
            See("dal corridoio alla stanza", (east + west) / 2f, -toWest, 120, _ => 0f, "move_up");
            foreach (var pitch in new[] { -12f, -30f, -50f })
            {
                // Sotto l'architrave: a 2 m la porta a sud della stanza, a 4 m quella verso il corridoio.
                var (start, south) = room.X > 20f ? (room, toWest) : (new Vector3(8.7f, 0f, -8.7f), 180f);
                See($"sotto l'architrave guardando a {pitch}°", start, south, 100, _ => 0f, "move_up", pitch: pitch);
            }

            See("dalla stanza al corridoio, di sbieco", room + new Vector3(0f, 0f, 0.5f), toWest - 8f, 120, frame => 8f * Swing(frame, 60), "move_up");
            See("dal corridoio alla stanza, di spalle", (east + west) / 2f, toWest, 120, _ => 0f, "move_down");
        }
    }

    // Di quanto gira in questo fotogramma uno sguardo che va e viene, in seno, fra -1 e 1.
    private static float Swing(int frame, int period) =>
        Mathf.Sin(Mathf.Tau * (frame + 1) / period) - Mathf.Sin(Mathf.Tau * frame / period);

    // Un passo della fisica è sempre 1/60 di secondo; con `fps` più alti, a ogni passo si disegnano più fotogrammi (SNZ-116).
    private void See(string walk, Vector3 from, float yaw, int frames, Func<int, float> turn, string? key = null, string? other = null, int swap = int.MaxValue, float pitch = -12f, float longest = LongestJumpMeters, int fps = 60)
    {
        var place = (from.X > 20f ? "4 m" : "2 m") + (_running ? " di corsa" : string.Empty);
        _player.GlobalPosition = from;
        _player.ResetPhysicsInterpolation();
        _camera.SetLook(yaw * Degree, pitch * Degree);
        for (var i = 0; i < 2; i++)
        {
            _player._PhysicsProcess(Frame);
            _camera._PhysicsProcess(Frame);
        }

        for (var i = 0; i < 180; i++)
        {
            _camera._Process(Frame);
        }

        var fraction = (float)Engine.GetPhysicsInterpolationFraction();
        var seen = new Seen(longest);
        var before = _player.GlobalPosition;
        for (var frame = 0; frame < frames; frame++)
        {
            var pressed = frame / swap % 2 == 0 ? key : other;
            if (pressed is not null)
            {
                Input.ActionPress(pressed);
            }

            _player._PhysicsProcess(Frame);
            _camera._PhysicsProcess(Frame);
            var head = before.Lerp(_player.GlobalPosition, fraction) + (Vector3.Up * _camera.Height);
            before = _player.GlobalPosition;
            for (var shot = 0; shot < fps / 60; shot++)
            {
                var pixels = new Vector2(-turn(frame) / _camera.MouseDegreesPerPixel / (fps / 60), 0f);
                Input.ParseInputEvent(new InputEventMouseMotion { ScreenRelative = pixels, Relative = pixels });
                Input.FlushBufferedEvents();
                _camera._Process(Frame * 60 / fps);
                var from0 = _camera.GlobalPosition - head;
                _inWall.Transform = new Transform3D(Basis.Identity, _camera.GlobalPosition);
                var inWall = _camera.GetWorld3D().DirectSpaceState.IntersectShape(_inWall, 1).Count > 0;
                seen.Add(from0.Dot(_camera.GlobalBasis.Z), from0.Dot(_camera.GlobalBasis.X), _camera.BodyTransparency, inWall);
            }

            if (pressed is not null)
            {
                Input.ActionRelease(pressed);
            }
        }

        _seen.Add((place, $"{walk}{(fps == 60 ? string.Empty : $" a {fps} fps")}, spalla {_camera.Shoulder}", seen));
    }

    private List<string> Failures()
    {
        var failures = new List<string>();
        foreach (var place in _seen.GroupBy(one => one.Place))
        {
            GD.Print(FormattableString.Invariant($"[test-game] corridoio di {place.Key}: in {place.Sum(one => one.Seen.Frames)} fotogrammi {place.Sum(one => one.Seen.Jumps)} scatti (il più grande {place.Max(one => one.Seen.Biggest) * 100f:0} cm), {place.Sum(one => one.Seen.Turns)} inversioni della distanza e {place.Sum(one => one.Seen.Flickers)} della trasparenza, {place.Sum(one => one.Seen.Faded)} col corpo che sfuma, distanza minima {place.Min(one => one.Seen.Nearest):0.00} m, {place.Sum(one => one.Seen.InWall)} in un muro"));
            foreach (var (_, walk, seen) in place)
            {
                if (seen.Jumps > MostJumps || seen.Biggest > seen.Longest || seen.Turns > MostTurns || seen.Flickers > MostTurns || seen.InWall > 0)
                {
                    failures.Add(FormattableString.Invariant($"corridoio di {place.Key}, {walk}: {seen.Jumps} scatti (fino a {seen.Biggest * 100f:0} cm in un fotogramma), la distanza s'inverte {seen.Turns} volte, il corpo sfuma e ricompare {seen.Flickers} volte, {seen.InWall} fotogrammi in un muro"));
                }
            }
        }

        return failures;
    }

    /// <summary>Ciò che si è visto in una camminata.</summary>
    private sealed class Seen(float longest)
    {
        private Reversals _distance = new(TurnMeters);
        private Reversals _transparency = new(TurnTransparency);

        /// <summary>Lo scatto più lungo che si accetta.</summary>
        public float Longest { get; } = longest;

        public int Frames { get; private set; }

        public int Jumps { get; private set; }

        public float Biggest { get; private set; }

        public int Faded { get; private set; }

        public int InWall { get; private set; }

        public float Nearest { get; private set; } = float.MaxValue;

        public float LastBack { get; private set; }

        public float LastSide { get; private set; }

        public int Turns => _distance.Count;

        public int Flickers => _transparency.Count;

        public void Add(float back, float side, float transparency, bool inWall)
        {
            if (Frames++ > 0)
            {
                var step = new Vector2(back - LastBack, side - LastSide).Length();
                Biggest = Math.Max(Biggest, step);
                Jumps += step > JumpMeters ? 1 : 0;
            }

            (LastBack, LastSide) = (back, side);
            Nearest = Math.Min(Nearest, new Vector2(back, side).Length());
            Faded += transparency > 0f ? 1 : 0;
            InWall += inWall ? 1 : 0;
            _distance.Add(back);
            _transparency.Add(transparency);
        }
    }

    /// <summary>Quante volte un valore torna indietro di almeno <paramref name="least"/>: il primo verso non conta.</summary>
    private struct Reversals(float least)
    {
        private float? _extreme;
        private int _direction;

        public int Count { get; private set; }

        public void Add(float value)
        {
            _extreme ??= value;
            var moved = value - _extreme.Value;
            if (_direction != 0 && Math.Sign(moved) == _direction)
            {
                _extreme = value;
            }
            else if (Math.Abs(moved) >= least)
            {
                Count += _direction == 0 ? 0 : 1;
                _direction = Math.Sign(moved);
                _extreme = value;
            }
        }
    }
}
