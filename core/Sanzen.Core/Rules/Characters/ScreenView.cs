using System.Numerics;

namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// Ciò che la camera inquadra, per i segni di ciò che è fuori schermo (SNZ-94, RF-104): dove cade un punto del mondo
/// sullo schermo, da che parte sta se non si vede, e da dove arriva un colpo. Vale per qualunque verso della camera,
/// anche girata davanti al personaggio: conta ciò che si vede, non dove guarda il corpo. Pixel con la y verso il basso.
/// </summary>
public readonly struct ScreenView
{
    /// <summary>Da questo angolo in poi, in radianti, un colpo arriva alle spalle: 120° da davanti, per parte.</summary>
    public const float BehindAngle = MathF.PI * 2f / 3f;

    private readonly Vector3 _position;
    private readonly Vector3 _right;
    private readonly Vector3 _up;
    private readonly Vector3 _forward;
    private readonly float _yaw;
    private readonly float _pixelsPerSlope;

    /// <summary>La vista di una camera prospettica senza rollio.</summary>
    /// <param name="position">Dove sta.</param>
    /// <param name="look">Dove guarda.</param>
    /// <param name="fieldOfView">Il campo visivo verticale, in radianti.</param>
    /// <param name="size">Lo schermo, in pixel.</param>
    public ScreenView(Vector3 position, AimDirection look, float fieldOfView, Vector2 size)
    {
        var (sinYaw, cosYaw) = MathF.SinCos(look.Yaw);
        var (sinPitch, cosPitch) = MathF.SinCos(look.Pitch);
        _position = position;
        _right = new Vector3(cosYaw, 0f, -sinYaw);
        _up = new Vector3(sinPitch * sinYaw, cosPitch, sinPitch * cosYaw);
        _forward = new Vector3(-cosPitch * sinYaw, sinPitch, -cosPitch * cosYaw);
        _yaw = look.Yaw;
        _pixelsPerSlope = size.Y / 2f / MathF.Tan(fieldOfView / 2f);
        Size = size;
    }

    /// <summary>Lo schermo, in pixel.</summary>
    public Vector2 Size { get; }

    /// <summary>Dove cade <paramref name="point"/>, anche oltre i bordi; falso se sta dietro la camera.</summary>
    public bool TryProject(Vector3 point, out Vector2 screen)
    {
        var offset = point - _position;
        var depth = Vector3.Dot(offset, _forward);
        if (depth <= 0.001f)
        {
            screen = default;
            return false;
        }

        screen = (Size / 2f) + (new Vector2(Vector3.Dot(offset, _right), -Vector3.Dot(offset, _up)) * (_pixelsPerSlope / depth));
        return true;
    }

    /// <summary>Se <paramref name="point"/> è inquadrato; i muri non contano.</summary>
    public bool IsInView(Vector3 point) =>
        TryProject(point, out var screen) && screen.X >= 0f && screen.Y >= 0f && screen.X <= Size.X && screen.Y <= Size.Y;

    /// <summary>
    /// Da che parte dello schermo sta un punto che non si vede, come direzione lunga 1 dal centro. Davanti è quella in cui
    /// girare la camera per inquadrarlo; alle spalle scende verso il basso, e proprio dietro è in basso al centro, anche se
    /// la camera guarda in giù.
    /// </summary>
    public Vector2 DirectionTo(Vector3 point)
    {
        var offset = point - _position;
        var right = Vector3.Dot(offset, _right);
        var (sinYaw, cosYaw) = MathF.SinCos(_yaw);
        var ahead = -(offset.X * sinYaw) - (offset.Z * cosYaw);
        var down = ahead >= 0f ? -Vector3.Dot(offset, _up) : -ahead + Math.Max(0f, -offset.Y * _up.Y);
        var direction = new Vector2(right, down);
        return direction.LengthSquared() < 1e-8f ? Vector2.UnitY : Vector2.Normalize(direction);
    }

    /// <summary>
    /// Il riquadro grande <paramref name="size"/> sul bordo di <paramref name="area"/>, nella direzione
    /// <paramref name="direction"/> dal suo centro, e il lato su cui sta.
    /// </summary>
    public static (ScreenBox Box, ScreenSide Side) AtEdge(ScreenBox area, Vector2 direction, Vector2 size)
    {
        var half = Vector2.Max(Vector2.Zero, (new Vector2(area.Width, area.Height) - size) / 2f);
        var toSide = direction.X == 0f ? float.PositiveInfinity : half.X / MathF.Abs(direction.X);
        var toTop = direction.Y == 0f ? float.PositiveInfinity : half.Y / MathF.Abs(direction.Y);
        var side = toSide < toTop
            ? direction.X > 0f ? ScreenSide.Right : ScreenSide.Left
            : direction.Y > 0f ? ScreenSide.Bottom : ScreenSide.Top;
        return (ScreenBox.Around(area.Center + (direction * Math.Min(toSide, toTop)), size), side);
    }

    /// <summary>
    /// Da dove arriva qualcosa a chi sta in <paramref name="target"/>, rispetto a dove guarda la camera, in radianti: 0 da
    /// davanti, positivo da destra, ±π da dietro. L'altezza non conta; dallo stesso punto, da davanti.
    /// </summary>
    public float BearingOf(Vector3 target, Vector3 source)
    {
        var flat = new Vector2(source.X - target.X, source.Z - target.Z);
        return MathF.IEEERemainder(_yaw - Facing.YawOf(flat, _yaw), 2f * MathF.PI);
    }

    /// <summary>Se un colpo da <paramref name="bearing"/> (<see cref="BearingOf"/>) arriva alle spalle.</summary>
    public static bool IsBehind(float bearing) => MathF.Abs(bearing) >= BehindAngle;
}
