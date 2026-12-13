using System.Numerics;
using Sanzen.Core.Common;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Characters;

namespace Sanzen.Core.Tests.Support;

/// <summary>
/// Chi gioca, coi passi della fisica e senza Godot: gli stessi pezzi e lo stesso ordine di <c>PlayerController</c>, su un
/// prato piano. Corre in avanti, verso −Z.
/// </summary>
internal sealed class SlidingPlayer(MovementParameters parameters)
{
    public const float Frame = 1f / 60f;

    private readonly Pace _pace = new();
    private readonly Posture _posture = new();
    private readonly Impulse _impulse = new();
    private Slide? _slide;
    private Dash? _dash;

    public bool HoldsRun { get; set; } = true;

    public bool HoldsCrouch { get; set; }

    public bool Fits { get; set; } = true;

    public bool IsSupported { get; set; } = true;

    /// <summary>Quanta strada gli lascia fare ciò che ha davanti: 0 è un muro.</summary>
    public float Free { get; set; } = 1f;

    public Vector2 Input { get; set; } = new(0f, -1f);

    public float Look { get; set; }

    public Vector2 Position { get; private set; }

    public float Speed { get; private set; }

    public int Steps { get; private set; }

    public bool IsLow => _posture.IsLow;

    public bool IsSliding => Keys.IsSliding;

    public BodyState State => new(1000 + (long)(Steps * 1000.0 / 60.0), Position.X, 0f, Position.Y, Look, IsLow, _impulse.Kind);

    public bool IsDashing => DashKeys.IsDashing;

    private Dash DashKeys => _dash ??= new Dash(_posture, _impulse, Keys);

    private Slide Keys => _slide ??= new Slide(_posture, _impulse);

    private bool IsRunning => _pace.IsRunning && IsSupported && Movement.GaitOf(Input, HoldsRun, false, parameters) == Gait.Run;

    public void PressCrouch()
    {
        HoldsCrouch = true;
        if (!IsDashing)
        {
            Keys.Press(IsRunning);
        }
    }

    public void PressDash() => DashKeys.Press(parameters);

    public void Strike() => _pace.Strike(parameters);

    public void Stop() => _impulse.Stop();

    /// <summary>L'ospite lo rimette lì.</summary>
    public void PutBack(BodyState at)
    {
        Position = new Vector2(at.X, at.Z);
        Stop();
        _pace.PutBack();
    }

    public void Step()
    {
        var wouldRun = Movement.GaitOf(Input, HoldsRun, false, parameters) == Gait.Run;
        DashKeys.Lands(IsSupported);
        if (DashKeys.Step(Movement.Velocity(Input == Vector2.Zero ? new Vector2(0f, -1f) : Input, Look, 1f), Fits, isAirborne: false, parameters, Frame))
        {
            _pace.Tire(parameters.Dash.Seconds + parameters.Dash.WalkSeconds);
        }

        Keys.Step(HoldsCrouch, IsRunning, Movement.Velocity(Input, Look, 1f), _pace.Speed, parameters);
        _posture.Step(HoldsRun, wouldRun, Fits, IsSliding);
        var isDash = IsDashing;
        var isImpulse = _impulse.Kind != ImpulseKind.None;
        var velocity = Vector2.Zero;
        if (isImpulse)
        {
            velocity = _impulse.Way * _impulse.Step(parameters, Frame);
        }
        else
        {
            velocity = Movement.Velocity(Input, Look, _pace.Step(Input, HoldsRun, parameters, Frame, IsLow));
        }

        var moved = velocity * (Frame * Free);
        Position += moved;
        Speed = moved.Length() / Frame;
        Steps++;
        _impulse.Moved(moved.Length(), IsSupported, Frame);
        if (isImpulse)
        {
            _pace.Follow(isDash && !IsDashing ? MathF.Min(_impulse.Speed, parameters.MoveSpeed) : _impulse.Speed, parameters, Frame);
        }
        else
        {
            _pace.Moved(moved, Look, parameters);
        }
    }

    public void Run(float seconds, Action? each = null)
    {
        for (var step = 0; step < MathF.Round(seconds / Frame); step++)
        {
            Step();
            each?.Invoke();
        }
    }
}
