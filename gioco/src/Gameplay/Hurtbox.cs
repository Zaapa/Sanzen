using Godot;
using Sanzen.Core.Rules.Combat;

namespace Sanzen.Gameplay;

/// <summary>
/// Dove si può colpire chi combatte (ARCHITETTURA §11.1 E-2): un'area figlia del corpo, che le forme dei
/// bersagli trovano con la fisica (<see cref="Targeting.TargetFinder"/>) e che sa di quale combattente di
/// Sanzen.Core è. Personaggi e nemici hanno la stessa: una capsula in piedi, nel figlio <c>Collision</c>.
/// </summary>
public partial class Hurtbox : Area3D
{
    private Combatant? _combatant;
    private LowerableCapsule? _capsule;
    private float _halfHeight;
    private float _lowered;

    /// <summary>Chi riceve gli errori della forma (SNZ-103); la prova lo sostituisce per non sporcare il registro.</summary>
    public static System.Action<string> ReportError { get; set; } = message => GD.PushError(message);

    /// <summary>
    /// Il combattente di Sanzen.Core; <c>null</c> finché il corpo non entra in partita. Senza una capsula valida
    /// resta <c>null</c> (SNZ-103): il bersaglio non è colpibile, per l'ospite come per i client.
    /// </summary>
    public Combatant? Combatant
    {
        get => HasCapsule ? _combatant : null;
        set => _combatant = value;
    }

    /// <summary>Vero se la scena ha la capsula in piedi nel figlio <c>Collision</c>; si decide in <c>_Ready</c> (prima si presume di sì: il combattente si può assegnare prima).</summary>
    public bool HasCapsule { get; private set; } = true;

    /// <summary>Il centro della capsula, nel mondo.</summary>
    public Vector3 Center => GetNodeOrNull<Node3D>("Collision")?.GlobalPosition ?? GlobalPosition;

    /// <summary>Il raggio della capsula.</summary>
    public float Radius { get; private set; }

    /// <summary>Quanto è alta la capsula dal centro in su.</summary>
    public float HalfHeight => _halfHeight - (_lowered / 2f);

    /// <summary>
    /// Chi si accovaccia si colpisce più in basso (SNZ-112): la capsula è più bassa di <paramref name="by"/> metri di quella
    /// della scena, coi piedi dove sono.
    /// </summary>
    public void Lower(float by)
    {
        if (by != _lowered && HasCapsule)
        {
            _lowered = by;
            _capsule ??= new LowerableCapsule(GetNode<CollisionShape3D>("Collision"));
            _capsule.Lower(by);
        }
    }

    /// <summary>Che cosa manca alla scena per avere la capsula, o <c>null</c> se c'è.</summary>
    private string? WhatIsMissing()
    {
        if (GetNodeOrNull<CollisionShape3D>("Collision") is null)
        {
            return "manca il figlio «Collision» (un CollisionShape3D)";
        }

        if (PhysicsServer3D.AreaGetShapeCount(GetRid()) == 0)
        {
            return "il figlio «Collision» non ha una forma";
        }

        return PhysicsServer3D.ShapeGetType(PhysicsServer3D.AreaGetShape(GetRid(), 0)) == PhysicsServer3D.ShapeType.Capsule
            ? null
            : "la forma di «Collision» non è una CapsuleShape3D";
    }

    // Le misure si chiedono al motore della fisica: leggere la forma del nodo creerebbe un altro involucro C# (SNZ-92).
    public override void _Ready()
    {
        if (WhatIsMissing() is { } missing)
        {
            HasCapsule = false;
            var scene = Owner?.SceneFilePath is { Length: > 0 } path ? path : GetParent()?.Name.ToString() ?? Name.ToString();
            ReportError($"[Hurtbox] scena {scene}: {missing}; il bersaglio non è colpibile");
            return;
        }

        HasCapsule = true;
        using var capsule = PhysicsServer3D.ShapeGetData(PhysicsServer3D.AreaGetShape(GetRid(), 0)).AsGodotDictionary();
        (Radius, _halfHeight) = (capsule["radius"].AsSingle(), (capsule["height"].AsSingle() + _lowered) / 2f);
    }
}
