using System.Numerics;

namespace Sanzen.Core.Levels;

/// <summary>
/// Il passo di chi va a piedi da una postazione all'altra del lavoro a mano (SNZ-377: niente scivolata a corpo fermo). Sulla strada di
/// <see cref="WalkPath"/> il corpo prima si gira verso il primo tratto, poi cammina alla velocità di chi cammina, sempre rivolto dove va
/// (a ogni svolta il giro si spalma attorno all'angolo, senza scatti), e arrivato si gira verso il pezzo. Se tutto dura meno di
/// <c>leastSeconds</c>, alla fine aspetta fermo. Tutto dipende solo dai numeri che riceve: ogni PC fa lo stesso passo.
/// <para>Il giro è quello di Godot: a giro 0 si guarda verso −Z, e un giro positivo va verso −X (<see cref="YawOf"/>).</para>
/// </summary>
public sealed class StationWalk
{
    // Sotto questa lunghezza, in metri, non si cammina: ci si gira soltanto.
    private const float Still = 0.05f;

    // Quanto prima e dopo uno spigolo, in metri al più, il corpo comincia e finisce di girarsi.
    private const float CornerMeters = 0.4f;

    private readonly Vector3[] _points;
    private readonly float[] _at;
    private readonly float[] _headings;
    private readonly float[] _blends;
    private readonly float _fromYaw;
    private readonly float _toYaw;
    private readonly float _speed;
    private readonly double _firstTurn;
    private readonly double _walk;
    private readonly double _lastTurn;
    private readonly bool _walks;

    /// <summary>
    /// Il passo lungo <paramref name="path"/> (i punti in cui gira, coi due estremi), partendo girati di <paramref name="fromYaw"/> e
    /// arrivando girati di <paramref name="toYaw"/> (radianti), a <paramref name="speed"/> metri al secondo e girandosi di
    /// <paramref name="turnRadiansPerSecond"/> radianti al secondo; dura almeno <paramref name="leastSeconds"/>.
    /// </summary>
    public StationWalk(IReadOnlyList<Vector3> path, float fromYaw, float toYaw, float speed, float turnRadiansPerSecond, double leastSeconds)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (path.Count == 0)
        {
            throw new ArgumentException("Una strada senza punti.", nameof(path));
        }

        if (!(speed > 0f) || !(turnRadiansPerSecond > 0f))
        {
            throw new ArgumentOutOfRangeException(nameof(speed), "La velocità e la svolta devono essere maggiori di 0.");
        }

        // I punti, senza i tratti nulli.
        var points = new List<Vector3> { path[0] };
        foreach (var point in path.Skip(1))
        {
            if (Flat(point - points[^1]).Length() > 1e-4f)
            {
                points.Add(point);
            }
        }

        _points = [.. points];
        _at = new float[_points.Length];
        for (var index = 1; index < _points.Length; index++)
        {
            _at[index] = _at[index - 1] + Flat(_points[index] - _points[index - 1]).Length();
        }

        Length = _at[^1];
        (_fromYaw, _toYaw, _speed) = (fromYaw, toYaw, speed);
        var walks = _walks = Length >= Still;
        _headings = new float[Math.Max(1, _points.Length - 1)];
        for (var leg = 0; leg < _points.Length - 1; leg++)
        {
            _headings[leg] = YawOf(_points[leg + 1] - _points[leg]);
        }

        // Quanto attorno a ogni spigolo il corpo si gira: al più CornerMeters, e mai oltre metà dei due tratti.
        _blends = new float[_points.Length];
        for (var corner = 1; corner < _points.Length - 1; corner++)
        {
            _blends[corner] = Math.Min(CornerMeters, Math.Min(_at[corner] - _at[corner - 1], _at[corner + 1] - _at[corner]) / 2f);
        }

        if (walks)
        {
            _firstTurn = Math.Abs(Difference(fromYaw, _headings[0])) / turnRadiansPerSecond;
            _walk = Length / speed;
            _lastTurn = Math.Abs(Difference(_headings[^1], toYaw)) / turnRadiansPerSecond;
        }
        else
        {
            _lastTurn = Math.Abs(Difference(fromYaw, toYaw)) / turnRadiansPerSecond;
        }

        Seconds = Math.Max(leastSeconds, _firstTurn + _walk + _lastTurn);
    }

    /// <summary>Quanto è lunga la strada, in pianta, in metri.</summary>
    public float Length { get; }

    /// <summary>Quanto dura il passo, in secondi, con l'attesa alla fine.</summary>
    public double Seconds { get; }

    /// <summary>Da quando, in secondi dall'inizio, il corpo è arrivato e si gira verso il pezzo (o aspetta).</summary>
    public double ArrivedSeconds => _firstTurn + _walk;

    /// <summary>Il giro di chi guarda lungo <paramref name="way"/>: a 0 si guarda verso −Z.</summary>
    public static float YawOf(Vector3 way) => MathF.Atan2(-way.X, -way.Z);

    /// <summary>Dove sta il corpo, e com'è girato, <paramref name="seconds"/> secondi dopo l'inizio.</summary>
    public (Vector3 At, float Yaw) At(double seconds)
    {
        if (_walks && seconds <= _firstTurn)
        {
            var share = _firstTurn > 0 ? (float)(Math.Max(0, seconds) / _firstTurn) : 1f;
            return (_points[0], Turn(_fromYaw, _headings[0], share));
        }

        if (seconds < ArrivedSeconds)
        {
            var distance = (float)((seconds - _firstTurn) * _speed);
            return (Along(distance), HeadingAt(distance));
        }

        var end = _walks ? _headings[^1] : _fromYaw;
        var turned = _lastTurn > 0 ? (float)Math.Min(1, (seconds - ArrivedSeconds) / _lastTurn) : 1f;
        return (_points[^1], Turn(end, _toYaw, turned));
    }

    // Il punto della strada a distance metri dall'inizio.
    private Vector3 Along(float distance)
    {
        for (var point = 1; point < _points.Length; point++)
        {
            if (distance <= _at[point] || point == _points.Length - 1)
            {
                var length = _at[point] - _at[point - 1];
                return length <= 0f ? _points[point] : Vector3.Lerp(_points[point - 1], _points[point], Math.Clamp((distance - _at[point - 1]) / length, 0f, 1f));
            }
        }

        return _points[^1];
    }

    // Dove guarda chi è a distance metri: il verso del suo tratto, e attorno a uno spigolo una via di mezzo fra i due tratti.
    private float HeadingAt(float distance)
    {
        for (var corner = 1; corner < _points.Length - 1; corner++)
        {
            var blend = _blends[corner];
            if (blend > 0f && Math.Abs(distance - _at[corner]) < blend)
            {
                return Turn(_headings[corner - 1], _headings[corner], (distance - _at[corner] + blend) / (2f * blend));
            }
        }

        for (var leg = 0; leg < _headings.Length; leg++)
        {
            if (distance <= _at[leg + 1])
            {
                return _headings[leg];
            }
        }

        return _headings[^1];
    }

    private static float Turn(float from, float to, float share) => Wrap(from + (Difference(from, to) * Math.Clamp(share, 0f, 1f)));

    // Di quanto girarsi da from a to, per la via più corta, fra −π e π.
    private static float Difference(float from, float to) => Wrap(to - from);

    private static float Wrap(float angle)
    {
        var turned = (angle + MathF.PI) % MathF.Tau;
        return (turned < 0f ? turned + MathF.Tau : turned) - MathF.PI;
    }

    private static Vector3 Flat(Vector3 way) => new(way.X, 0f, way.Z);
}
