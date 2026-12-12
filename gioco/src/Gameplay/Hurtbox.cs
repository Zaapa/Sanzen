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
    /// <summary>Il combattente di Sanzen.Core; <c>null</c> finché il corpo non entra in partita.</summary>
    public Combatant? Combatant { get; set; }

    /// <summary>Il centro della capsula, nel mondo.</summary>
    public Vector3 Center => GetNode<Node3D>("Collision").GlobalPosition;

    /// <summary>Il raggio della capsula.</summary>
    public float Radius { get; private set; }

    /// <summary>Quanto è alta la capsula dal centro in su.</summary>
    public float HalfHeight { get; private set; }

    // Le misure si chiedono al motore della fisica: leggere la forma del nodo creerebbe un altro involucro C# (SNZ-92).
    public override void _Ready()
    {
        using var capsule = PhysicsServer3D.ShapeGetData(PhysicsServer3D.AreaGetShape(GetRid(), 0)).AsGodotDictionary();
        (Radius, HalfHeight) = (capsule["radius"].AsSingle(), capsule["height"].AsSingle() / 2f);
    }
}
