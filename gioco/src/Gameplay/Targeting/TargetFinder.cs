using System.Collections.Generic;
using Godot;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Combat;
using Sanzen.World;
using CoreVector2 = System.Numerics.Vector2;

namespace Sanzen.Gameplay.Targeting;

/// <summary>
/// Le forme dei bersagli delle abilità (ARCHITETTURA §11.3): la fisica di Godot trova chi c'è dentro, e
/// Sanzen.Core applica gli effetti. <c>self</c> non ha bersagli da cercare (li sceglie Core); <c>melee_arc</c>
/// prende le <see cref="Hurtbox"/> entro la portata (una sfera) e tiene quelle nell'arco della mira
/// (<see cref="MeleeArc"/>), di cui conta solo l'imbardata, e che un muro non copre del tutto (SNZ-101), sullo stesso piano
/// (<see cref="SameFloor"/>, SNZ-110). Una forma nuova è un valore di <see cref="TargetShape"/> e un ramo qui, con la
/// sua prova di livello 2. Per <c>projectile</c> (SNZ-20) qui non c'è nessuno: il bersaglio lo trova il proiettile in volo
/// (<see cref="ProjectileShot"/>), quando arriva. <c>circle</c> (SNZ-299) prende le <see cref="Hurtbox"/> che toccano un cilindro attorno al petto, largo
/// il raggio e alto l'altezza sopra e sotto, tutto il giro, e che un muro non copre del tutto, come l'arco. <c>ally</c> (SNZ-300) non ha bersagli
/// all'uso: all'atterraggio chi lo usa cerca attorno al punto (<see cref="Around"/>).
/// </summary>
public static class TargetFinder
{
    private const int MaxResults = 32;

    // Quanto lontano dal centro si guarda, in parti del bersaglio: a 0,8 si resta dentro il corpo, che è un poco più
    // stretto, e un corpo appoggiato a un muro sottile non spunta dall'altra parte.
    private const float WithinBody = 0.8f;

    /// <summary>I combattenti nella forma <paramref name="targeting"/> di chi sta in <paramref name="caster"/> e mira verso <paramref name="aim"/>.</summary>
    public static IReadOnlyList<Combatant> Find(Node3D caster, AimDirection aim, TargetingDef targeting) =>
        Find(caster, caster.GlobalPosition, aim, targeting);

    /// <summary>Lo stesso, come se <paramref name="caster"/> stesse in <paramref name="from"/>: la pedina di un client si vede in ritardo.</summary>
    public static IReadOnlyList<Combatant> Find(Node3D caster, Vector3 from, AimDirection aim, TargetingDef targeting) => targeting.Shape switch
    {
        TargetShape.MeleeArc => InMeleeArc(caster, from, aim.Yaw, targeting),
        TargetShape.Circle => InCircle(caster, from, targeting),
        _ => [],
    };

    /// <summary>
    /// Chi sta attorno a <paramref name="from"/>, come se <paramref name="caster"/> stesse lì (SNZ-300: l'atterraggio del balzo): le
    /// <see cref="Hurtbox"/> che toccano una sfera di <paramref name="radius"/> metri attorno al petto, e che un muro non copre del tutto, come l'arco.
    /// Chi siano, nemici o compagni, e fin dove valgono gli effetti lo decide Sanzen.Core.
    /// </summary>
    public static IReadOnlyList<Combatant> Around(Node3D caster, Vector3 from, double radius)
    {
        var found = new List<Combatant>();
        if (!(radius > 0))
        {
            return found;
        }

        var space = caster.GetWorld3D().DirectSpaceState;
        var own = caster.GetNode<Hurtbox>("Hurtbox");
        var chest = own.Center + (from - caster.GlobalPosition);
        using var reach = new SphereShape3D { Radius = (float)radius };
        using var query = new PhysicsShapeQueryParameters3D
        {
            Shape = reach,
            Transform = new Transform3D(Basis.Identity, chest),
            CollideWithAreas = true,
            CollideWithBodies = false,
        };
        using var hits = (Godot.Collections.Array)space.IntersectShape(query, MaxResults);
        foreach (var entry in hits)
        {
            using var hit = entry.AsGodotDictionary();
            if (hit["collider"].AsGodotObject() is Hurtbox { Combatant: { } combatant } hurtbox && hurtbox != own && !found.Contains(combatant) && IsOpen(space, own, chest, hurtbox))
            {
                found.Add(combatant);
            }
        }

        return found;
    }

    private static List<Combatant> InCircle(Node3D caster, Vector3 from, TargetingDef targeting)
    {
        var found = new List<Combatant>();
        var space = caster.GetWorld3D().DirectSpaceState;
        var own = caster.GetNode<Hurtbox>("Hurtbox");
        var chest = own.Center + (from - caster.GlobalPosition);
        using var reach = new CylinderShape3D { Radius = (float)targeting.Radius, Height = 2f * (float)targeting.Height };
        using var query = new PhysicsShapeQueryParameters3D
        {
            Shape = reach,
            Transform = new Transform3D(Basis.Identity, chest),
            CollideWithAreas = true,
            CollideWithBodies = false,
        };
        using var hits = (Godot.Collections.Array)space.IntersectShape(query, MaxResults);
        foreach (var entry in hits)
        {
            using var hit = entry.AsGodotDictionary();
            if (hit["collider"].AsGodotObject() is Hurtbox { Combatant: { } combatant } hurtbox && hurtbox != own && !found.Contains(combatant) && IsOpen(space, own, chest, hurtbox))
            {
                found.Add(combatant);
            }
        }

        return found;
    }

    private static List<Combatant> InMeleeArc(Node3D caster, Vector3 from, float yaw, TargetingDef targeting)
    {
        var found = new List<Combatant>();
        var space = caster.GetWorld3D().DirectSpaceState;
        using var reach = new SphereShape3D { Radius = (float)targeting.Range };
        using var query = new PhysicsShapeQueryParameters3D
        {
            Shape = reach,
            Transform = new Transform3D(Basis.Identity, from),
            CollideWithAreas = true,
            CollideWithBodies = false,
        };
        var origin = Flat(from);
        var own = caster.GetNode<Hurtbox>("Hurtbox");
        var chest = own.Center + (from - caster.GlobalPosition);
        using var hits = (Godot.Collections.Array)space.IntersectShape(query, MaxResults);
        foreach (var entry in hits)
        {
            using var hit = entry.AsGodotDictionary();
            if (hit["collider"].AsGodotObject() is Hurtbox { Combatant: { } combatant } hurtbox
                && SameFloor.Includes(from.Y, hurtbox.GlobalPosition.Y)
                && MeleeArc.IsWithinArc(origin, yaw, Flat(hurtbox.GlobalPosition), targeting.ArcDegrees)
                && !found.Contains(combatant)
                && IsOpen(space, own, chest, hurtbox))
            {
                found.Add(combatant);
            }
        }

        return found;
    }

    /// <summary>
    /// Se fra i due corpi passa una linea libera: dal petto al petto, o fra i fianchi e le teste, così chi sporge da uno
    /// spigolo o da un muretto si colpisce. La fermano solo i muri (lo strato <c>camera</c>): non i corpi, quindi né un
    /// compagno né un altro nemico, e non i distruttibili.
    /// </summary>
    private static bool IsOpen(PhysicsDirectSpaceState3D space, Hurtbox from, Vector3 chest, Hurtbox to)
    {
        using var ray = new PhysicsRayQueryParameters3D { CollisionMask = ThirdPersonCamera.CameraLayer, HitFromInside = true };
        if (IsFree(space, ray, chest, to.Center))
        {
            return true;
        }

        var side = ((to.Center - chest) with { Y = 0f }).Normalized().Cross(Vector3.Up);
        var ends = PointsOf(space, ray, to, to.Center, side);
        foreach (var start in PointsOf(space, ray, from, chest, side))
        {
            foreach (var end in ends)
            {
                if (IsFree(space, ray, start, end))
                {
                    return true;
                }
            }
        }

        return false;
    }

    // Il petto, i due fianchi visti dall'altro e la testa; un punto che sta oltre un muro rispetto al petto non conta.
    private static List<Vector3> PointsOf(PhysicsDirectSpaceState3D space, PhysicsRayQueryParameters3D ray, Hurtbox body, Vector3 chest, Vector3 side)
    {
        var flank = side * (body.Radius * WithinBody);
        var points = new List<Vector3> { chest, chest + flank, chest - flank, chest + (Vector3.Up * (body.HalfHeight * WithinBody)) };
        points.RemoveAll(point => point != chest && !IsFree(space, ray, chest, point));
        return points;
    }

    private static bool IsFree(PhysicsDirectSpaceState3D space, PhysicsRayQueryParameters3D ray, Vector3 from, Vector3 to)
    {
        (ray.From, ray.To) = (from, to);
        using var hit = space.IntersectRay(ray);
        return hit.Count == 0;
    }

    private static CoreVector2 Flat(Vector3 position) => new(position.X, position.Z);
}
