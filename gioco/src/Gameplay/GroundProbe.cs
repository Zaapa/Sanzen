using Godot;
using Sanzen.Core.Net.Protocol;
using Sanzen.World;

namespace Sanzen.Gameplay;

/// <summary>
/// Che cosa c'è sotto i piedi (SNZ-110), per chi decide: le misure che <see cref="MoveAuthority"/> giudica, e il pavimento
/// su cui cade ciò che si lascia. Due nodi della fisica spenti, interrogati a mano: così non si alloca a ogni messaggio
/// (ARCHITETTURA §9.2). Nessuna regola qui.
/// </summary>
public partial class GroundProbe : Node3D
{
    // Un po' meno del corpo (0,4 m), così il muro accanto non c'entra.
    private const float Radius = 0.35f;

    // Da quanto sopra i piedi parte la sfera, e fin dove sotto si è ancora a terra.
    private const float Above = 0.2f;
    private const float Below = 0.2f;

    // Dentro il corpo, comunque stia: da qui si guarda se in mezzo c'è un solaio.
    private const float InsideBody = 0.9f;

    private const float MaxDrop = 100f;
    private const uint Solid = ThirdPersonCamera.BodiesLayer | ThirdPersonCamera.CameraLayer;

    private ShapeCast3D _feet = null!;
    private RayCast3D _line = null!;
    private float _leastUp;

    public override void _EnterTree()
    {
        TopLevel = true;
        _feet = new ShapeCast3D
        {
            Enabled = false,
            CollisionMask = Solid,
            MaxResults = 4,
            TargetPosition = Vector3.Down * (Above + Below),
            Shape = new SphereShape3D { Radius = Radius },
        };
        _line = new RayCast3D { Enabled = false, CollisionMask = ThirdPersonCamera.CameraLayer };
        AddChild(_feet, false, InternalMode.Back);
        AddChild(_line, false, InternalMode.Back);
    }

    public override void _ExitTree()
    {
        _feet.Free();
        _line.Free();
    }

    /// <summary>Non conta come pavimento <paramref name="body"/>, e lo è ciò che pende al più <paramref name="maxSlopeDegrees"/>.</summary>
    public void Prepare(CollisionObject3D? body, float maxSlopeDegrees)
    {
        _leastUp = Mathf.Cos(Mathf.DegToRad(maxSlopeDegrees)) - 0.01f;
        if (body is not null)
        {
            _feet.AddException(body);
        }
    }

    /// <summary>Com'è il terreno per chi era in <paramref name="from"/> e dice di essere in <paramref name="to"/>.</summary>
    public Footing Read(Vector3 from, Vector3 to) =>
        to.IsFinite() ? new Footing(IsSupported(to), CrossesFloor(from, to)) : new Footing(false, false);

    /// <summary>Dove si posa ciò che si lascia in <paramref name="at"/>: lì, o sul pavimento sotto se si è per aria.</summary>
    public Vector3 Under(Vector3 at)
    {
        if (IsSupported(at))
        {
            return at;
        }

        Cast(at + (Vector3.Up * InsideBody), at + (Vector3.Down * MaxDrop));
        return _line.IsColliding() ? _line.GetCollisionPoint() : at;
    }

    private bool IsSupported(Vector3 at)
    {
        _feet.GlobalPosition = at + (Vector3.Up * (Radius + Above));
        _feet.ForceShapecastUpdate();
        for (var hit = 0; hit < _feet.GetCollisionCount(); hit++)
        {
            if (_feet.GetCollisionNormal(hit).Y >= _leastUp)
            {
                return true;
            }
        }

        return false;
    }

    // Solo pavimenti e soffitti: fra due messaggi lontani uno spigolo di muro in mezzo ci può stare.
    private bool CrossesFloor(Vector3 from, Vector3 to)
    {
        Cast(from + (Vector3.Up * InsideBody), to + (Vector3.Up * InsideBody));
        return _line.IsColliding() && Mathf.Abs(_line.GetCollisionNormal().Y) >= _leastUp;
    }

    private void Cast(Vector3 from, Vector3 to)
    {
        _line.GlobalPosition = from;
        _line.TargetPosition = to - from;
        _line.ForceRaycastUpdate();
    }
}
