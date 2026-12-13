using System.Numerics;

namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// Il salto, passo dopo passo (SNZ-118): quando si può, quanto si sale e dove si va intanto. Il comando vale una volta, anche un
/// attimo prima di toccare terra o un attimo dopo il bordo; tenerlo giù non conta. Ci si stacca con la velocità che si ha, e in aria
/// la si cambia solo un poco, mai oltre quella di prima (o quella di chi cammina, per chi salta da fermo). L'arco è lo stesso a
/// ogni ritmo di passi. Sa anche da quanto non c'è niente sotto i piedi, pure senza un salto. Uno scatto in volo (SNZ-113) lo tiene alla
/// quota a cui è (<see cref="Hold"/>); finito, ricomincia a cadere da lì con la velocità che aveva prima (<see cref="Release"/>).
/// </summary>
public sealed class Jump
{
    // Per tanto si può non avere un pavimento ed essere ancora a terra: dal piano a una rampa il motore a volte lo perde.
    private const float GroundSeconds = 0.06f;

    // Chi salta correndo su per una scala la ritrova subito sotto i piedi: passato questo tempo conta, anche se sta salendo.
    private const float LeaveSeconds = 0.05f;

    // In metri al secondo: oltre, qualcosa l'ha fermato o deviato, e non è un arrotondamento.
    private const float Obstructed = 0.05f;

    // Incastrato fra due spigoli: senza pavimento, e fermo. Per un attimo è chi batte la testa.
    private const float StillRise = 0.1f;
    private const float StillSeconds = 0.1f;

    private const float Epsilon = 0.0001f;

    private float _asked;
    private float _offGround;
    private float _time;
    private float _rise;
    private float _planned;
    private float _most;
    private float _still;

    /// <summary>Vero da quando ci si stacca a quando si tocca terra.</summary>
    public bool IsJumping { get; private set; }

    /// <summary>Vero se è per aria, per un salto o perché è caduto.</summary>
    public bool IsAirborne => IsJumping || _offGround > GroundSeconds;

    /// <summary>Vero mentre scatta in volo: non sale e non scende.</summary>
    public bool IsHeld { get; private set; }

    /// <summary>Quanti salti ha fatto, e dopo 255 si ricomincia: viaggia con la posizione, così chi ne fa due di fila ne dice due.</summary>
    public byte Count { get; private set; }

    /// <summary>Dove va in aria, sul piano del mondo, in metri al secondo; a terra, quanto si è mosso nell'ultimo passo.</summary>
    public Vector2 Across { get; private set; }

    /// <summary>Il comando è stato premuto.</summary>
    public void Press(MovementParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        _asked = parameters.Jump.EarlySeconds;
    }

    /// <summary>Vero se l'ha chiesto e i piedi glielo permettono. Anche a chi è incastrato fra due spigoli, se no non ne uscirebbe.</summary>
    /// <param name="parameters">I parametri del movimento.</param>
    /// <param name="isLateAllowed">Si può anche un attimo dopo il bordo: no, se da lì si è scattato.</param>
    public bool IsDue(MovementParameters parameters, bool isLateAllowed = true)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return _asked > Epsilon && !IsJumping && (_offGround <= (isLateAllowed ? parameters.Jump.LateSeconds : 0f) + Epsilon || _still > StillSeconds);
    }

    /// <summary>Si stacca, andando a <paramref name="across"/>.</summary>
    public void Start(Vector2 across, MovementParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        (IsJumping, Across, _asked, _time, _still) = (true, across, 0f, 0f, 0f);
        _rise = parameters.Jump.SpeedUnder(parameters.Gravity);
        _most = MathF.Max(across.Length(), parameters.MoveSpeed);
        Count++;
    }

    /// <summary>Comincia uno scatto in volo, saltando o cadendo: ciò che si stava salendo finisce qui.</summary>
    public void Hold(MovementParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        if (!IsJumping)
        {
            Across = Across.Length() > parameters.RunSpeed ? Vector2.Normalize(Across) * parameters.RunSpeed : Across;
            _most = MathF.Max(Across.Length(), parameters.MoveSpeed);
        }

        (IsJumping, IsHeld, _rise, _planned, _still) = (true, true, 0f, 0f, 0f);
    }

    /// <summary>Lo scatto in volo è finito: si cade, andando dov'è andato lui in fretta come prima, e mai più piano di come finisce. Se un muro l'ha fermato a metà, la sua velocità non resta.</summary>
    public void Release(Vector2 way, float speed)
    {
        if (IsHeld)
        {
            (IsHeld, Across) = (false, way * MathF.Max(Across.Length(), MathF.Min(speed, _most)));
        }
    }

    /// <summary>La velocità sul piano in questo passo: verso <paramref name="way"/>, lunga uno, o frenando se è zero.</summary>
    public Vector2 Steer(Vector2 way, MovementParameters parameters, float seconds)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var change = (way * _most) - Across;
        var most = parameters.Jump.AirAcceleration * seconds;
        return Across += change.Length() <= most ? change : Vector2.Normalize(change) * most;
    }

    /// <summary>E in verticale: la media del passo, non la velocità di un istante, così l'altezza è quella a ogni ritmo.</summary>
    public float Rise(MovementParameters parameters, float seconds)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        var next = MathF.Max(_rise - (parameters.Gravity * seconds), -parameters.MaxFallSpeed);
        _planned = (_rise + next) / 2f;
        _rise = next;
        return _planned;
    }

    /// <summary>Dopo un passo, anche di chi non salta: ciò che è successo davvero.</summary>
    /// <param name="moved">Quanto ci si è mossi sul piano, in metri.</param>
    /// <param name="rising">Di quanto si è saliti davvero, in metri al secondo, non la velocità che si voleva: contro un soffitto è zero, e si
    /// comincia a cadere; chi è incastrato e non scende non cade.</param>
    /// <param name="isSupported">Sotto c'è un pavimento.</param>
    /// <param name="seconds">Quanto è durato il passo.</param>
    public void Moved(Vector2 moved, float rising, bool isSupported, float seconds)
    {
        _asked = MathF.Max(0f, _asked - seconds);
        _time += seconds;
        Across = IsJumping || seconds <= 0f ? Across : moved / seconds;
        if (isSupported && (!IsJumping || _rise <= 0f || _time > LeaveSeconds))
        {
            (IsJumping, IsHeld, _offGround, _still) = (false, false, 0f, 0f);
            return;
        }

        _offGround += seconds;
        if (IsHeld)
        {
            return;
        }

        _still = MathF.Abs(rising) < StillRise ? _still + seconds : 0f;
        IsJumping &= _still <= StillSeconds;
        if (!IsJumping)
        {
            return;
        }

        if (_planned > 0f ? rising < _planned - Obstructed : rising > _planned + Obstructed)
        {
            _rise = _planned > 0f ? MathF.Max(0f, rising) : MathF.Min(0f, rising);
        }

        if (seconds > 0f && Vector2.Distance(moved / seconds, Across) > Obstructed)
        {
            Across = Slowest(Across, moved / seconds);
        }
    }

    // La più lenta fra la velocità che si aveva e quella vera. Lungo un muro è quella vera; se il motore, rimettendo fuori da uno
    // spigolo, ha anche spinto, la spinta non conta: un urto toglie velocità, non ne dà e non rimanda indietro.
    private static Vector2 Slowest(Vector2 before, Vector2 real)
    {
        var lost = before - real;
        return before - (lost * Math.Clamp(Vector2.Dot(before, lost) / lost.LengthSquared(), 0f, 1f));
    }

    /// <summary>Finisce adesso: è morto, e cade, o l'ospite l'ha riportato indietro.</summary>
    public void Stop() => (IsJumping, IsHeld, _asked) = (false, false, 0f);
}
