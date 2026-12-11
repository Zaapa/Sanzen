using System.Collections.Generic;
using Godot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Rules.Combat;
using CoreVector2 = System.Numerics.Vector2;

namespace Sanzen.Gameplay.Targeting;

/// <summary>
/// Le forme dei bersagli delle abilità (ARCHITETTURA §11.3): la fisica di Godot trova chi c'è dentro, e
/// Sanzen.Core applica gli effetti. <c>self</c> non ha bersagli da cercare (li sceglie Core); <c>melee_arc</c>
/// prende le <see cref="Hurtbox"/> entro la portata (una sfera) e tiene quelle nell'arco dello sguardo
/// (<see cref="MeleeArc"/>). Una forma nuova è un valore di <see cref="TargetShape"/> e un ramo qui, con la
/// sua prova di livello 2.
/// </summary>
public static class TargetFinder
{
    private const int MaxResults = 32;

    /// <summary>I combattenti nella forma <paramref name="targeting"/> di chi sta in <paramref name="caster"/> e guarda come lui.</summary>
    public static IReadOnlyList<Combatant> Find(Node3D caster, TargetingDef targeting) => targeting.Shape switch
    {
        TargetShape.MeleeArc => InMeleeArc(caster, targeting),
        _ => [],
    };

    private static List<Combatant> InMeleeArc(Node3D caster, TargetingDef targeting)
    {
        var found = new List<Combatant>();
        var query = new PhysicsShapeQueryParameters3D
        {
            Shape = new SphereShape3D { Radius = (float)targeting.Range },
            Transform = new Transform3D(Basis.Identity, caster.GlobalPosition),
            CollideWithAreas = true,
            CollideWithBodies = false,
        };
        var origin = Flat(caster.GlobalPosition);
        var yaw = caster.GlobalRotation.Y;
        foreach (var hit in caster.GetWorld3D().DirectSpaceState.IntersectShape(query, MaxResults))
        {
            if (hit["collider"].AsGodotObject() is Hurtbox { Combatant: { } combatant } hurtbox
                && MeleeArc.IsWithinArc(origin, yaw, Flat(hurtbox.GlobalPosition), targeting.ArcDegrees)
                && !found.Contains(combatant))
            {
                found.Add(combatant);
            }
        }

        return found;
    }

    private static CoreVector2 Flat(Vector3 position) => new(position.X, position.Z);
}
