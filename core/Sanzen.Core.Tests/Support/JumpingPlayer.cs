using System.Numerics;
using Sanzen.Core.Common;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Characters;

namespace Sanzen.Core.Tests.Support;

/// <summary>
/// Chi gioca, salta e scatta (SNZ-113), coi passi della fisica e senza Godot (SNZ-118): gli stessi pezzi e lo stesso ordine di <c>PlayerController</c>,
/// sopra pavimenti e rampe che cambiano quota e, se c'è, sotto un soffitto. Ciò che è più alto di lui lo ferma come un muro.
/// </summary>
internal sealed class JumpingPlayer(MovementParameters parameters, Func<Vector2, float> floorAt, float frame = JumpingPlayer.Frame)
{
    public const float Frame = 1f / 60f;

    private readonly Pace _pace = new();
    private readonly Posture _posture = new();
    private readonly Impulse _impulse = new();
    private readonly Jump _jump = new();
    private Slide? _slide;
    private Dash? _dash;
    private double _seconds;
    private float _fall;
    private bool _wasSupported = true;

    public bool HoldsRun { get; set; }

    public bool HoldsCrouch { get; set; }

    public Vector2 Input { get; set; }

    public float Look { get; set; }

    /// <summary>Fin dove può salire la testa.</summary>
    public float Ceiling { get; set; } = float.PositiveInfinity;

    /// <summary>Dov'è, coi piedi.</summary>
    public Vector3 Position { get; set; }

    public float Speed { get; private set; }

    public bool IsJumping => _jump.IsJumping;

    public bool IsAirborne => _jump.IsAirborne;

    public bool IsSliding => Keys.IsSliding;

    public bool IsLow => _posture.IsLow;

    public int Jumps { get; private set; }

    public bool IsDashing => DashKeys.IsDashing;

    public bool IsSupported => _wasSupported;

    public BodyState State => new(1000 + (long)(_seconds * 1000.0), Position.X, Position.Y, Position.Z, Look, IsLow, _impulse.Kind, _jump.IsAirborne, _jump.Count);

    private Dash DashKeys => _dash ??= new Dash(_posture, _impulse, Keys);

    private Slide Keys => _slide ??= new Slide(_posture, _impulse);

    private bool IsRunning => _pace.IsRunning && _wasSupported && Movement.GaitOf(Input, HoldsRun, false, parameters) == Gait.Run;

    public void PressJump() => _jump.Press(parameters);

    public void PressDash() => DashKeys.Press(parameters);

    public void PressCrouch()
    {
        HoldsCrouch = true;
        if (!_jump.IsJumping && !IsDashing)
        {
            Keys.Press(IsRunning);
        }
    }

    public void PutBack(Vector3 at)
    {
        (Position, _fall) = (at, 0f);
        _impulse.Stop();
        _jump.Stop();
        _pace.PutBack();
    }

    public void Step()
    {
        var fits = Position.Y + parameters.StandHeight <= Ceiling + 0.01f;
        Vector2? leap = null;
        var (lands, isAirborne) = (DashKeys.Lands(_wasSupported), _jump.IsAirborne);
        var jumps = _jump.IsDue(parameters, !DashKeys.IsSpent) && (!IsLow || fits) && !IsDashing;
        if (jumps)
        {
            leap = Keys.Leap(parameters);
            _posture.Rise();
        }

        var dashes = DashKeys.Step(Movement.Velocity(Input == Vector2.Zero ? new Vector2(0f, -1f) : Input, Look, 1f), !jumps && fits, isAirborne, parameters, frame);
        if ((dashes && !isAirborne) || lands)
        {
            _pace.Tire(_impulse.Left + parameters.Dash.WalkSeconds);
        }

        if (dashes && isAirborne)
        {
            _jump.Hold(parameters);
        }

        Keys.Step(HoldsCrouch, IsRunning, Movement.Velocity(Input, Look, 1f), _pace.Speed, parameters);
        _posture.Step(HoldsRun, Movement.GaitOf(Input, HoldsRun, false, parameters) == Gait.Run, fits, IsSliding);
        var isImpulse = _impulse.Kind != ImpulseKind.None;
        if (jumps)
        {
            _jump.Start(leap ?? Movement.Velocity(Input, Look, _pace.Step(Input, HoldsRun, parameters, frame)), parameters);
            Jumps++;
        }

        var (wasJumping, isHeld, isDash) = (_jump.IsJumping, _jump.IsHeld, IsDashing);
        var velocity = isImpulse ? _impulse.Way * _impulse.Step(parameters, frame)
            : wasJumping ? _jump.Steer(Movement.Velocity(Input, Look, 1f), parameters, frame)
            : Movement.Velocity(Input, Look, _pace.Step(Input, HoldsRun, parameters, frame, IsLow));
        _fall = isHeld ? 0f : wasJumping ? _jump.Rise(parameters, frame) : Movement.FallVelocity(_fall, _wasSupported, parameters, frame);

        var from = Position;
        var flat = new Vector2(from.X, from.Z) + (velocity * frame);
        var step = (Vector2.Distance(flat, new Vector2(from.X, from.Z)) * parameters.MaxClimb) + 0.01f;
        var here = new Vector2(from.X, from.Z);
        var isRamp = MathF.Abs(floorAt((here + flat) / 2f) - ((floorAt(here) + floorAt(flat)) / 2f)) < 0.01f;
        step = isHeld && !isRamp ? 0.12f : step; // quanto di uno spigolo il corpo, tondo, può salire
        if (floorAt(flat) > from.Y + step)
        {
            flat = new Vector2(from.X, from.Z); // un muro
        }

        if (isDash && _wasSupported && floorAt(flat) > from.Y)
        {
            // Su per una rampa il motore tiene la lunghezza del passo, non la sua pianta.
            var (way, rise) = (flat - new Vector2(from.X, from.Z), floorAt(flat) - from.Y);
            flat -= way * (1f - (way.Length() / MathF.Sqrt(way.LengthSquared() + (rise * rise))));
        }

        var (floor, y) = (floorAt(flat), from.Y + (_fall * frame));
        if (y + parameters.StandHeight > Ceiling && _fall > 0f)
        {
            (y, _fall) = (Ceiling - parameters.StandHeight, 0f);
        }

        var isOnTheFloor = (_wasSupported && !wasJumping && floor >= from.Y - step) || y <= floor; // scendendo una rampa ci si resta attaccati
        _wasSupported = isOnTheFloor && (_fall <= 0f || y <= floor);
        (y, _fall) = _wasSupported ? (floor, 0f) : (y, _fall);
        Position = new Vector3(flat.X, y, flat.Y);
        var moved = flat - new Vector2(from.X, from.Z);
        Speed = moved.Length() / frame;
        _seconds += frame;
        _impulse.Moved(moved.Length(), _wasSupported, frame);
        _jump.Moved(moved, (Position.Y - from.Y) / frame, _wasSupported, frame);
        if (isHeld && !IsDashing)
        {
            _jump.Release(_impulse.Way, _impulse.Speed);
        }

        if (wasJumping)
        {
            _pace.Follow(MathF.Max(_jump.Across.Length(), parameters.MoveSpeed), parameters, frame);
        }
        else if (isImpulse)
        {
            _pace.Follow(isDash && !IsDashing ? MathF.Min(_impulse.Speed, parameters.MoveSpeed) : _impulse.Speed, parameters, frame);
        }
        else
        {
            _pace.Moved(moved, Look, parameters);
        }
    }

    public void Run(float seconds, Action? each = null)
    {
        for (var step = 0; step < MathF.Round(seconds / frame); step++)
        {
            Step();
            each?.Invoke();
        }
    }
}
