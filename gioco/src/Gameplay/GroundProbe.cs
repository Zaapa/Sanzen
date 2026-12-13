using Godot;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Characters;
using Sanzen.World;

namespace Sanzen.Gameplay;

/// <summary>
/// Che cosa c'è sotto i piedi (SNZ-110), per chi decide: le misure che <see cref="MoveAuthority"/> giudica, e il pavimento
/// su cui cade ciò che si lascia. Due nodi della fisica spenti, interrogati a mano: così non si alloca a ogni messaggio
/// (ARCHITETTURA §9.2). Nessuna regola qui.
/// </summary>
public partial class GroundProbe : Node3D
{
    // Un centimetro meno del corpo, così il muro accanto non c'entra.
    private const float Radius = BodySpace.BodyRadius - 0.01f;

    // Quanto oltre la pendenza massima il motore regge ancora un corpo, in radianti.
    private const float SlopeSpare = 0.02f;

    // Da quanto sopra i piedi parte la sfera, e fin dove sotto si è ancora a terra.
    private const float Above = 0.2f;
    private const float Below = 0.2f;

    // Fin quanto sotto si cerca il pavimento da cui si è saltati o su cui si è atterrati: più del soppalco.
    private const float FloorDepth = 8f;

    private const float MaxDrop = 100f;
    private const uint Solid = ThirdPersonCamera.BodiesLayer | ThirdPersonCamera.CameraLayer;

    // Chi sta fra lo spigolo di una cassa e un muro sta su tutti e due: il suo motore lo dice a terra, e nessuno dei due da solo, ripido com'è, lo
    // reggerebbe. Lo si vede così: di tanto più in basso il corpo toccherebbe qualcosa (SNZ-118). Accanto a un muro e basta no;
    // e nemmeno chi è già dentro qualcosa, come chi bara, che toccherebbe quel muro a ogni quota.
    private const float WedgeDrop = 0.1f;

    private ShapeCast3D _feet = null!;
    private ShapeCast3D _lower = null!;
    private RayCast3D _line = null!;
    private Headroom _headroom = null!;
    private MovementParameters? _parameters;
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
        _lower = new ShapeCast3D
        {
            Enabled = false,
            CollisionMask = Solid | LevelPlace.GuardsLayer,
            MaxResults = 1,
            TargetPosition = Vector3.Zero,
            Shape = new SphereShape3D { Radius = BodySpace.BodyRadius - BodySpace.Spare },
        };
        AddChild(_lower, false, InternalMode.Back);
        _line = new RayCast3D { Enabled = false, CollisionMask = ThirdPersonCamera.CameraLayer };
        AddChild(_feet, false, InternalMode.Back);
        _headroom = new Headroom();
        AddChild(_line, false, InternalMode.Back);
        AddChild(_headroom, false, InternalMode.Back);
    }

    public override void _ExitTree()
    {
        _feet.Free();
        _lower.Free();
        _line.Free();
        _headroom.Free();
    }

    /// <summary>Non conta come pavimento <paramref name="body"/>, e lo è ciò che pende al più quanto dicono <paramref name="parameters"/>.</summary>
    public void Prepare(CollisionObject3D? body, MovementParameters parameters)
    {
        _parameters = parameters;
        _headroom.Prepare(parameters, BodySpace.BodyRadius, body);

        // Sullo stesso spigolo una sfera più stretta vede una normale più inclinata di quella che vede il corpo.
        var reach = Mathf.Sin(Mathf.DegToRad(parameters.MaxSlopeDegrees) + SlopeSpare) * BodySpace.BodyRadius / Radius;
        _leastUp = reach < 1f ? Mathf.Sqrt(1f - (reach * reach)) : 0f;
        if (body is not null)
        {
            _feet.AddException(body);
            _lower.AddException(body);
        }
    }

    /// <summary>Com'è il terreno per chi era in <paramref name="from"/> e dice di essere in <paramref name="to"/>, in piedi o basso.</summary>
    public Footing Read(Vector3 from, bool wasLow, Vector3 to, bool isLow) =>
        to.IsFinite() ? new Footing(IsSupported(to), CrossesFloor(from + Middle(wasLow), to + Middle(isLow)), isLow || _headroom.IsClear(to), FloorUnder(from), FloorUnder(to)) : new Footing(false, false);

    /// <summary>Dove si posa ciò che si lascia in <paramref name="at"/>: lì, o sul pavimento sotto se si è per aria.</summary>
    public Vector3 Under(Vector3 at)
    {
        if (IsSupported(at))
        {
            return at;
        }

        Cast(at + Middle(isLow: true), at + (Vector3.Down * MaxDrop));
        return _line.IsColliding() ? _line.GetCollisionPoint() : at;
    }

    // A che quota poserebbe i piedi cadendo da lì; null se sotto non c'è niente.
    private float? FloorUnder(Vector3 at)
    {
        Feel(at, FloorDepth);
        return _feet.IsColliding() ? at.Y + Above - (FloorDepth * _feet.GetClosestCollisionSafeFraction()) : null;
    }

    private void Feel(Vector3 at, float depth)
    {
        _feet.GlobalPosition = at + (Vector3.Up * (Radius + Above));
        _feet.TargetPosition = Vector3.Down * depth;
        _feet.ForceShapecastUpdate();
    }

    private bool IsSupported(Vector3 at)
    {
        Feel(at, Above + Below);
        for (var hit = 0; hit < _feet.GetCollisionCount(); hit++)
        {
            if (_feet.GetCollisionNormal(hit).Y >= _leastUp)
            {
                return true;
            }
        }

        return !Touches(at) && Touches(at + (Vector3.Down * WedgeDrop));
    }

    private bool Touches(Vector3 feet)
    {
        _lower.GlobalPosition = feet + (Vector3.Up * BodySpace.BodyRadius);
        _lower.ForceShapecastUpdate();
        return _lower.IsColliding();
    }

    // A metà del corpo, in piedi o basso: da qui si guarda se in mezzo c'è un solaio.
    private Vector3 Middle(bool isLow) => Vector3.Up * ((_parameters?.HeightOf(isLow) ?? 0f) / 2f);

    // Solo pavimenti e soffitti: fra due messaggi lontani uno spigolo di muro in mezzo ci può stare.
    private bool CrossesFloor(Vector3 from, Vector3 to)
    {
        Cast(from, to);
        return _line.IsColliding() && Mathf.Abs(_line.GetCollisionNormal().Y) >= _leastUp;
    }

    private void Cast(Vector3 from, Vector3 to)
    {
        _line.GlobalPosition = from;
        _line.TargetPosition = to - from;
        _line.ForceRaycastUpdate();
    }
}
