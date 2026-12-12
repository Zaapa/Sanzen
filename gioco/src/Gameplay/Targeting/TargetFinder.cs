using System.Collections.Generic;
using Godot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Combat;
using CoreVector2 = System.Numerics.Vector2;

namespace Sanzen.Gameplay.Targeting;

/// <summary>
/// Le forme dei bersagli delle abilità (ARCHITETTURA §11.3): la fisica di Godot trova chi c'è dentro, e
/// Sanzen.Core applica gli effetti. <c>self</c> non ha bersagli da cercare (li sceglie Core); <c>melee_arc</c>
/// prende le <see cref="Hurtbox"/> entro la portata (una sfera) e tiene quelle nell'arco della mira
/// (<see cref="MeleeArc"/>), di cui conta solo l'imbardata. Una forma nuova è un valore di <see cref="TargetShape"/> e un ramo qui, con la
/// sua prova di livello 2.
/// </summary>
public static class TargetFinder
{
    private const int MaxResults = 32;

    /// <summary>I combattenti nella forma <paramref name="targeting"/> di chi sta in <paramref name="caster"/> e mira verso <paramref name="aim"/>.</summary>
    public static IReadOnlyList<Combatant> Find(Node3D caster, AimDirection aim, TargetingDef targeting) =>
        Find(caster.GetWorld3D(), caster.GlobalPosition, aim, targeting);

    /// <summary>I combattenti di <paramref name="world"/> nella forma <paramref name="targeting"/> che parte da <paramref name="from"/> verso <paramref name="aim"/>.</summary>
    public static IReadOnlyList<Combatant> Find(World3D world, Vector3 from, AimDirection aim, TargetingDef targeting) => targeting.Shape switch
    {
        TargetShape.MeleeArc => InMeleeArc(world, from, aim.Yaw, targeting),
        _ => [],
    };

    private static List<Combatant> InMeleeArc(World3D world, Vector3 from, float yaw, TargetingDef targeting)
    {
        var found = new List<Combatant>();
        var query = new PhysicsShapeQueryParameters3D
        {
            Shape = new SphereShape3D { Radius = (float)targeting.Range },
            Transform = new Transform3D(Basis.Identity, from),
            CollideWithAreas = true,
            CollideWithBodies = false,
        };
        var origin = Flat(from);
        foreach (var hit in world.DirectSpaceState.IntersectShape(query, MaxResults))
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
