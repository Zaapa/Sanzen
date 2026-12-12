using Godot;
using Sanzen.Core.Rules.Combat;

namespace Sanzen.Gameplay;

/// <summary>
/// Dove si può colpire chi combatte (ARCHITETTURA §11.1 E-2): un'area figlia del corpo, che le forme dei
/// bersagli trovano con la fisica (<see cref="Targeting.TargetFinder"/>) e che sa di quale combattente di
/// Sanzen.Core è. Personaggi e nemici hanno la stessa.
/// </summary>
public partial class Hurtbox : Area3D
{
    /// <summary>Il combattente di Sanzen.Core; <c>null</c> finché il corpo non entra in partita.</summary>
    public Combatant? Combatant { get; set; }
}
