using System.Numerics;
using Sanzen.Core.Common;

namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// Lo slancio in corso, passo dopo passo (SNZ-119): la direzione è quella di quando parte e non cambia, la velocità la dà la
/// sua <see cref="ImpulseShape"/>. Finisce da sé, o prima se qualcosa lo ferma o se sotto i piedi non c'è più niente; poi per
/// un poco non ne parte un altro, di nessun tipo, se non passa avanti. Non sa perché si parte: lo decide chi lo chiama (<see cref="Slide"/>,
/// <see cref="Dash"/>).
/// </summary>
public sealed class Impulse
{
    // Fermo contro qualcosa: si va a meno di questa parte di quanto si dovrebbe, per questo tempo.
    private const float StuckShare = 0.3f;
    private const float StuckSeconds = 0.1f;

    // Per quanto si può essere senza pavimento: dal piano a una rampa il motore a volte lo perde per un passo.
    private const float AirSeconds = 0.05f;
    private const float Epsilon = 0.0001f;

    private ImpulseShape _shape;
    private float _time;
    private float _rest;
    private float _stuck;
    private float _air;

    /// <summary>Quale, o <see cref="ImpulseKind.None"/>.</summary>
    public ImpulseKind Kind { get; private set; }

    /// <summary>Dove va, sul piano del mondo, lunga uno.</summary>
    public Vector2 Way { get; private set; }

    /// <summary>A quanto va nell'ultimo passo, in metri al secondo.</summary>
    public float Speed { get; private set; }

    /// <summary>Quanto gli manca, in secondi.</summary>
    public float Left => Kind == ImpulseKind.None ? 0f : MathF.Max(0f, _shape.Seconds - _time);

    /// <summary>Vero se può partire uno fatto così: non ce n'è un altro e l'attesa è finita, o passa avanti (<see cref="ImpulseShape.Outranks"/>).</summary>
    public bool IsReady(ImpulseShape shape) => (Kind == ImpulseKind.None && _rest <= Epsilon) || shape.Outranks(_shape);

    /// <summary>Parte, verso <paramref name="way"/> e dalla velocità a cui si sta andando; se non si può ancora non fa niente.</summary>
    public bool TryStart(ImpulseKind kind, ImpulseShape shape, Vector2 way, float speed)
    {
        if (!IsReady(shape) || kind == ImpulseKind.None || shape.Seconds <= 0f || way == Vector2.Zero)
        {
            return false;
        }

        (Kind, _shape, Way, Speed) = (kind, shape, Vector2.Normalize(way), speed);
        (_time, _stuck, _air) = (0f, 0f, 0f);
        return true;
    }

    /// <summary>La velocità di questo passo. Chi parte più piano della forma la raggiunge come si passa al passo alla corsa.</summary>
    public float Step(MovementParameters parameters, float seconds)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        if (Kind == ImpulseKind.None || seconds <= 0f)
        {
            return Speed = 0f;
        }

        // La media di questo passo, non la velocità di un istante: così la strada è la stessa a ogni ritmo.
        var wanted = _shape.Distance(_time, _time + seconds) / seconds * parameters.RunSpeed;
        return Speed = MathF.Min(wanted, Speed + (parameters.GaitAcceleration * seconds));
    }

    /// <summary>Dopo un passo: quanto ci si è mossi davvero, in metri, e se sotto c'è un pavimento. Da fermi scorre l'attesa.</summary>
    public void Moved(float distance, bool isSupported, float seconds)
    {
        if (Kind == ImpulseKind.None)
        {
            _rest = MathF.Max(0f, _rest - seconds);
            return;
        }

        _time += seconds;
        _stuck = distance < Speed * seconds * StuckShare ? _stuck + seconds : 0f;
        _air = isSupported || Kind != ImpulseKind.Slide ? 0f : _air + seconds; // solo chi striscia ha bisogno di terra: il dash finisce cadendo
        if (_time >= _shape.Seconds - Epsilon || _stuck >= StuckSeconds - Epsilon || _air >= AirSeconds - Epsilon)
        {
            Stop();
        }
    }

    /// <summary>Finisce adesso: è morto, o l'ospite l'ha riportato indietro. L'attesa vale lo stesso.</summary>
    public void Stop()
    {
        if (Kind != ImpulseKind.None)
        {
            (Kind, _rest) = (ImpulseKind.None, _shape.RestSeconds);
        }
    }
}
