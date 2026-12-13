using Godot;
using Sanzen.Core.Rules.Characters;
using Sanzen.World;

namespace Sanzen.Gameplay;

/// <summary>
/// Se in un punto un corpo ci sta in piedi (SNZ-112): guarda la parte che chi è accovacciato non occupa, contro ciò che
/// ferma i corpi e contro i solai. Un nodo della fisica spento, interrogato a mano: così non si alloca (ARCHITETTURA §9.2).
/// Lo usano il personaggio, che decide quando rialzarsi, e l'ospite, che controlla.
/// </summary>
public partial class Headroom : ShapeCast3D
{
    private float _center;

    public Headroom()
    {
        Enabled = false;
        TopLevel = true;
        MaxResults = 1;
        TargetPosition = Vector3.Zero;
        CollisionMask = ThirdPersonCamera.BodiesLayer | ThirdPersonCamera.CameraLayer;
    }

    // Un soffio meno in altezza: un soffitto a filo della testa non tocca.
    private const float HeightSpare = 0.02f;

    /// <summary>La misura del corpo, coi fianchi più stretti di <paramref name="spare"/> metri.</summary>
    public void Prepare(MovementParameters parameters, float bodyRadius, float spare)
    {
        // In cima arriva dove arriva chi è in piedi, e in basso comincia dove la testa di chi è basso è già larga.
        var (bottom, top) = (parameters.CrouchHeight - (2f * bodyRadius), parameters.StandHeight);
        Shape = new CapsuleShape3D { Radius = bodyRadius - spare, Height = top - bottom - (2f * HeightSpare) };
        _center = (bottom + top) / 2f;
    }

    /// <summary>Vero se chi ha i piedi in <paramref name="feet"/> ci sta in piedi.</summary>
    public bool Fits(Vector3 feet)
    {
        GlobalPosition = feet + (Vector3.Up * _center);
        ForceShapecastUpdate();
        return !IsColliding();
    }
}
