using Godot;
using Sanzen.Core.Rules.Characters;
using Sanzen.World;

namespace Sanzen.Gameplay;

/// <summary>
/// Se in un punto un corpo ci sta in piedi (SNZ-112), contro ciò che ferma i corpi e contro i solai. Due domande: se chi è
/// basso si può rialzare (<see cref="CanRise"/>), e se chi è in piedi ha qualcosa sopra la testa (<see cref="IsClear"/>). La
/// seconda la fanno con le stesse misure il personaggio, che allora si abbassa, e l'ospite, che allora lo respinge. Nodi della
/// fisica spenti, interrogati a mano: così non si alloca (ARCHITETTURA §9.2).
/// </summary>
public partial class Headroom : ShapeCast3D
{
    // Per rialzarsi serve lo spazio vero, meno un soffio: chi tocca un muro non ci sta dentro, e un soffitto a filo non tocca.
    private const float RisingSpare = 0.01f;
    private const float HeightSpare = 0.02f;

    // Di quanto è più stretto del vero, a ogni altezza, il corpo in piedi di cui si guarda che cosa ha sopra: premendo contro il
    // bordo di un ostacolo basso il motore per un passo ce lo affonda.
    private const float StandingSpare = 0.12f;

    // I raggi che salgono: uno al centro e gli altri in cerchio, a questa distanza.
    private const int Around = 8;
    private const float AroundRadius = 0.2f;

    private RayCast3D _up = null!;
    private float _center;
    private float _low;
    private float _high;
    private float _bodyRadius;

    public Headroom()
    {
        Enabled = false;
        TopLevel = true;
        MaxResults = 1;
        TargetPosition = Vector3.Zero;
        CollisionMask = ThirdPersonCamera.BodiesLayer | ThirdPersonCamera.CameraLayer;
    }

    public override void _EnterTree()
    {
        _up = new RayCast3D { Enabled = false, TopLevel = true, HitFromInside = true, CollisionMask = CollisionMask };
        AddChild(_up, false, InternalMode.Back);
    }

    public override void _ExitTree() => _up.Free();

    /// <summary>La misura del corpo, e il corpo stesso, che non conta.</summary>
    public void Prepare(MovementParameters parameters, float bodyRadius, CollisionObject3D? body)
    {
        // In cima arriva dove arriva chi è in piedi, e in basso comincia dove la testa di chi è basso è già larga.
        var (bottom, top) = (parameters.CrouchHeight - (2f * bodyRadius), parameters.StandHeight);
        Shape = new CapsuleShape3D { Radius = bodyRadius - RisingSpare, Height = top - bottom - (2f * HeightSpare) };
        _center = (bottom + top) / 2f;
        (_low, _high, _bodyRadius) = (parameters.CrouchHeight - bodyRadius, parameters.StandHeight - bodyRadius, bodyRadius);
        if (body is not null)
        {
            AddException(body);
            _up.AddException(body);
        }
    }

    /// <summary>Vero se chi è basso, coi piedi in <paramref name="feet"/>, lì si può rialzare.</summary>
    public bool CanRise(Vector3 feet)
    {
        GlobalPosition = feet + (Vector3.Up * _center);
        ForceShapecastUpdate();
        return !IsColliding();
    }

    /// <summary>
    /// Vero se chi è in piedi in <paramref name="feet"/> non ha niente sopra la testa. Ciò in cui il corpo è affondato di
    /// fianco, uno stipite o un muro, non conta.
    /// </summary>
    public bool IsClear(Vector3 feet)
    {
        var isClear = !IsUnder(feet, 0f);
        for (var ray = 0; isClear && ray < Around; ray++)
        {
            var (sin, cos) = Mathf.SinCos(ray * Mathf.Tau / Around);
            isClear = !IsUnder(feet + new Vector3(sin * AroundRadius, 0f, cos * AroundRadius), AroundRadius);
        }

        return isClear;
    }

    // Un raggio dalla testa di chi è basso a quella di chi è in piedi, com'è alta a `aside` metri dal centro. Se comincia già
    // dentro qualcosa la normale è zero: quello non sta sopra, sta di fianco. Allo spigolo di uno stipite il motore ci fa
    // entrare per un passo anche il centro del corpo.
    private bool IsUnder(Vector3 at, float aside)
    {
        var from = _low + Cap(aside);
        _up.GlobalPosition = at + (Vector3.Up * from);
        _up.TargetPosition = Vector3.Up * (_high + Cap(aside + StandingSpare) - from);
        _up.ForceRaycastUpdate();
        return _up.IsColliding() && !_up.GetCollisionNormal().IsZeroApprox();
    }

    private float Cap(float aside) => Mathf.Sqrt((_bodyRadius * _bodyRadius) - (aside * aside));
}
