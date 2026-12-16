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

    // Il corpo intero, dai piedi alla testa, come lo chiede PlayerController a BodySpace (SNZ-127): lo stesso raggio, e la stessa tolleranza.
    // Fra due stati tanto lontani che in mezzo ci sta un muro (il corpo, largo due raggi, ci passerebbe di là senza toccarlo da nessuna parte)
    // lo si guarda anche a metà strada, ogni AlongStep al più, ma con tutt'altra tolleranza: una sfera stretta, dal ginocchio in su. Lì un corpo
    // onesto, coi messaggi persi, può aver girato uno spigolo o un bordo, e il segmento diritto gli taglia l'angolo.
    private const float AlongFrom = (2f * (BodySpace.BodyRadius - BodySpace.Spare)) - 0.02f;
    private const float AlongStep = 0.35f;
    private const float AlongRadius = 0.2f;
    private const float AlongBottom = 0.3f;
    private const float AlongTop = 0.3f;
    private const int MostAlong = 12;

    private ShapeCast3D _feet = null!;
    private ShapeCast3D _body = null!;
    private SphereShape3D _along = null!;
    private SphereShape3D _whole = null!;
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
        _whole = new SphereShape3D { Radius = BodySpace.BodyRadius - BodySpace.Spare };
        _along = new SphereShape3D { Radius = AlongRadius };
        _body = new ShapeCast3D { Enabled = false, CollisionMask = Solid, MaxResults = 1, Shape = _whole };
        AddChild(_body, false, InternalMode.Back);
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
        _body.Free();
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
            _body.AddException(body);
        }
    }

    /// <summary>Com'è il terreno per chi era in <paramref name="from"/> e dice di essere in <paramref name="to"/>, in piedi o basso.</summary>
    public Footing Read(Vector3 from, bool wasLow, Vector3 to, bool isLow) =>
        to.IsFinite() ? new Footing(IsSupported(to), CrossesFloor(from + Middle(wasLow), to + Middle(isLow)), isLow || _headroom.IsClear(to), FloorUnder(from), FloorUnder(to), FitsBody(from, wasLow, to, isLow)) : new Footing(false, false);

    // Se il corpo, nella posa detta, sta in `to`, e in mezzo fra `from` e `to` non c'è niente da passare (SNZ-127). Senza parametri, non si sa.
    private bool FitsBody(Vector3 from, bool wasLow, Vector3 to, bool isLow)
    {
        if (_parameters is null)
        {
            return true;
        }

        _body.Shape = _whole;
        if (!Fits(to, isLow))
        {
            return false;
        }

        // A metà strada vale la posa più bassa: chi si abbassa o si alza lo fa fra due messaggi.
        var way = from.DistanceTo(to);
        var halves = way > AlongFrom ? Mathf.Min(MostAlong, Mathf.FloorToInt(way / AlongStep)) : 0;
        _body.Shape = _along;
        var fits = true;
        for (var half = 1; fits && half <= halves; half++)
        {
            fits = FitsAbove(from.Lerp(to, half / (halves + 1f)), wasLow || isLow);
        }

        _body.Shape = _whole;
        return fits;
    }

    // Come Fits, per la sfera stretta e senza i primi e gli ultimi 30 cm: i gradini, le casse e gli orli che il corpo onesto ha scavalcato, e
    // il soffitto che sfiora con la testa saltando, non contano. Un muro, o un'anta, sì.
    private bool FitsAbove(Vector3 feet, bool isLow)
    {
        _body.GlobalPosition = feet + (Vector3.Up * (AlongBottom + AlongRadius));
        _body.TargetPosition = Vector3.Up * Mathf.Max(0f, _parameters!.HeightOf(isLow) - AlongBottom - AlongTop - (2f * AlongRadius));
        _body.ForceShapecastUpdate();
        return !_body.IsColliding() && _body.GetClosestCollisionSafeFraction() >= 1f;
    }

    // Come BodySpace.Fits: la sfera sale dai piedi alla testa, e non deve toccare niente.
    private bool Fits(Vector3 feet, bool isLow)
    {
        _body.GlobalPosition = feet + (Vector3.Up * BodySpace.BodyRadius);
        _body.TargetPosition = Vector3.Up * Mathf.Max(0f, _parameters!.HeightOf(isLow) - (2f * BodySpace.BodyRadius));
        _body.ForceShapecastUpdate();
        return !_body.IsColliding() && _body.GetClosestCollisionSafeFraction() >= 1f;
    }

    /// <summary>Se in <paramref name="feet"/> un corpo in piedi sta a terra, senza toccare niente (SNZ-130: il posto di chi arriva col gruppo).</summary>
    public bool HasRoom(Vector3 feet)
    {
        _body.Shape = _whole;
        return feet.IsFinite() && IsSupported(feet) && (_parameters is null || Fits(feet, false));
    }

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

    /// <summary>Se sotto <paramref name="at"/> c'è un pavimento: lì, o più in basso fin dove si posa ciò che si lascia (SNZ-114).</summary>
    public bool HasFloorUnder(Vector3 at)
    {
        if (!at.IsFinite())
        {
            return false;
        }

        if (IsSupported(at))
        {
            return true;
        }

        Cast(at + Middle(isLow: true), at + (Vector3.Down * MaxDrop));
        return _line.IsColliding();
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
