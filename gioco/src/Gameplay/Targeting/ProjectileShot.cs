using System;
using Godot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Combat;
using Sanzen.World;
using CoreVector3 = System.Numerics.Vector3;

namespace Sanzen.Gameplay.Targeting;

/// <summary>
/// La forma <c>projectile</c> (SNZ-20, ARCHITETTURA §11.3): un proiettile in volo, di un tipo di <c>proiettili.json</c>. Come vola lo dice
/// Sanzen.Core (<see cref="ProjectileFlight"/>); qui la fisica trova che cosa tocca, lungo il tratto che percorre a ogni passo, dalla punta di
/// prima alla punta di adesso (al primo passo dalla coda, perché chi tira può stare addosso a un muro). Lo fermano i muri e il pavimento (lo strato
/// <c>camera</c>) e chi è di un'altra squadra; attraversa chi l'ha tirato, i suoi compagni e ciò che ferma solo chi cammina. Il primo combattente che tocca è il suo bersaglio, una volta sola:
/// <c>hit</c> lo dice a chi decide (che applica gli effetti con <see cref="AbilityService.Land"/>), e su chi non decide non c'è e il
/// proiettile si vede e basta. Poi fa ciò che dice la sua voce: si pianta (e segue il nemico in cui è piantato), rimbalza o sparisce.
/// </summary>
public partial class ProjectileShot : Node3D
{
    private const int MostCrossed = 16;

    private ProjectileDef _projectile = null!;
    private ProjectileMotion _motion;
    private Rid _shooter;
    private CombatTeam _team;
    private Action<Combatant>? _hit;
    private Node3D? _look;
    private bool _hasMoved;
    private bool _isStopped;
    private double _left;
    private float _spin;

    /// <summary>Se ha già colpito qualcuno: da qui non colpisce più.</summary>
    public bool HasHit { get; private set; }

    /// <summary>Se si è fermato: piantato, o a terra dopo i rimbalzi.</summary>
    public bool IsStopped => _isStopped;

    /// <summary>
    /// Tira un proiettile di tipo <paramref name="projectile"/> da <paramref name="from"/> verso <paramref name="aim"/>, con la carica
    /// <paramref name="charge"/>, e lo mette in <paramref name="world"/>.
    /// </summary>
    /// <param name="world">Il nodo del mondo in cui vola (il genitore di chi tira).</param>
    /// <param name="projectile">Il tipo.</param>
    /// <param name="from">Da dove parte: la coda.</param>
    /// <param name="aim">La direzione della mira.</param>
    /// <param name="charge">La carica, da 0 a 1.</param>
    /// <param name="shooter">Il corpo di chi tira, che non si tocca.</param>
    /// <param name="team">La squadra di chi tira: i compagni non si toccano.</param>
    /// <param name="hit">Chi decide: il combattente toccato. <c>null</c> dove il colpo lo decide un altro PC.</param>
    public static ProjectileShot Launch(Node world, ProjectileDef projectile, Vector3 from, AimDirection aim, double charge, Rid shooter, CombatTeam team, Action<Combatant>? hit)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(projectile);
        var shot = new ProjectileShot
        {
            Name = "Projectile",
            TopLevel = true,
            _projectile = projectile,
            _motion = ProjectileFlight.Launch(projectile, ToCore(from), aim.Yaw, aim.Pitch, charge),
            _shooter = shooter,
            _team = team,
            _hit = hit,
            _left = projectile.FlightSeconds,
        };
        world.AddChild(shot);
        shot.GlobalPosition = from;
        shot.Face(FromCore(shot._motion.Velocity));
        if (LookPath(projectile) is { } path && GD.Load<PackedScene>(path).Instantiate() is Node3D look)
        {
            shot._look = look;
            shot.AddChild(look);
        }

        return shot;
    }

    /// <summary>La scena dell'aspetto di un proiettile (ARCHITETTURA §11.2).</summary>
    public static string VisualPath(string visual) => $"res://scenes/visual/{visual}.tscn";

    /// <summary>
    /// La scena con cui si vede <paramref name="projectile"/>: la sua, o finché non c'è quella di ripiego (SNZ-301, <see cref="ProjectileDef.StandIn"/>: le
    /// frecce speciali, che si vedono come la freccia di sempre finché non arrivano i loro modelli); <c>null</c> se non c'è nessuna delle due.
    /// </summary>
    public static string? LookPath(ProjectileDef projectile)
    {
        ArgumentNullException.ThrowIfNull(projectile);
        var own = VisualPath(projectile.Visual);
        return ResourceLoader.Exists(own) ? own
            : projectile.StandIn is { } standIn && ResourceLoader.Exists(VisualPath(standIn)) ? VisualPath(standIn)
            : null;
    }

    public override void _PhysicsProcess(double delta)
    {
        _left -= delta;
        if (_left <= 0)
        {
            QueueFree();
            return;
        }

        if (_isStopped)
        {
            return;
        }

        Spin((float)delta);
        var way = FromCore(_motion.Velocity).Normalized();
        var tail = GlobalPosition;
        var from = _hasMoved ? tail + (way * Length) : tail;
        _motion = ProjectileFlight.Advance(_motion, _projectile.Gravity, delta);
        _hasMoved = true;
        var next = FromCore(_motion.Position);
        way = FromCore(_motion.Velocity).Normalized();
        if (Touch(from, next + (way * Length)) is not { } touch)
        {
            GlobalPosition = next;
            Face(way);
            return;
        }

        Land(touch, way);
    }

    private float Length => (float)_projectile.Length;

    private void Land((Vector3 Point, Vector3 Normal, Hurtbox? Target) touch, Vector3 way)
    {
        if (touch.Target is { Combatant: { } target } && !HasHit)
        {
            HasHit = true;
            _hit?.Invoke(target);
        }

        if (_hit is not null && GetTree().GetFirstNodeInGroup(Enemies.EnemyPack.Group) is Enemies.EnemyPack pack)
        {
            // Chi decide: i nemici sentono dove si pianta (SNZ-21).
            pack.HearImpact(touch.Point);
        }

        var landing = ProjectileFlight.Impact(_projectile, _motion.Velocity, ToCore(touch.Normal));
        switch (landing.Kind)
        {
            case ProjectileImpact.Vanish:
                QueueFree();
                break;
            case ProjectileImpact.Bounce:
                HasHit = true; // rimbalzando non colpisce più nessuno
                _motion = new ProjectileMotion(ToCore(touch.Point - (way * Length)), landing.Velocity);
                GlobalPosition = touch.Point - (way * Length);
                _hasMoved = false;
                if (landing.Velocity == CoreVector3.Zero) // più lento della sua restSpeed
                {
                    Stop();
                }

                break;
            default:
                // La punta entra in ciò che tocca per la parte bite della lunghezza, e nel nemico ci resta mentre si muove.
                GlobalPosition = touch.Point - (way * (Length * (1f - (float)_projectile.Bite)));
                Face(way);
                Stop();
                if (touch.Target is { } hurtbox && hurtbox.GetParent() is Node3D body)
                {
                    Callable.From(() => StickTo(body)).CallDeferred();
                }

                break;
        }
    }

    // Piantato in un nemico, si muove con lui; se lui esce, esce anche il proiettile.
    private void StickTo(Node3D body)
    {
        if (!IsInstanceValid(body) || !body.IsInsideTree())
        {
            return;
        }

        var place = GlobalTransform;
        TopLevel = false;
        Reparent(body);
        GlobalTransform = place;
    }

    private void Stop()
    {
        _isStopped = true;
        _left = _projectile.StuckSeconds;
        if (_left <= 0)
        {
            QueueFree();
        }
    }

    // Che cosa tocca il tratto: un muro o il pavimento, cioè ciò che sta nello strato camera (senza bersaglio), o chi è di un'altra squadra (la
    // sua area, o il suo corpo, o ciò che gli sta accanto come ostacolo). Il proprio corpo, i compagni, le altre aree e ciò che ferma solo chi
    // cammina (un cespuglio, il manichino: blocksCamera false) si attraversano, come per i colpi di mischia (ARCHITETTURA §7.6).
    private (Vector3 Point, Vector3 Normal, Hurtbox? Target)? Touch(Vector3 from, Vector3 to)
    {
        var space = GetWorld3D().DirectSpaceState;
        var crossed = new Godot.Collections.Array<Rid> { _shooter };
        using var sphere = _projectile.Radius > 0 ? new SphereShape3D { Radius = (float)_projectile.Radius } : null;
        for (var attempt = 0; attempt < MostCrossed; attempt++)
        {
            if ((sphere is null ? Ray(space, from, to, crossed) : Sweep(space, sphere, from, to, crossed)) is not { } hit)
            {
                return null;
            }

            var hurtbox = hit.Collider as Hurtbox ?? HurtboxBy(hit.Collider as Node) ?? HurtboxBy((hit.Collider as Node)?.GetParent());
            var isOther = hurtbox?.Combatant is { } combatant && combatant.Team != _team;
            if (isOther)
            {
                return (hit.Point, hit.Normal, hurtbox);
            }

            if (hurtbox is null && hit.Collider is CollisionObject3D solid and not Area3D && (solid.CollisionLayer & ThirdPersonCamera.CameraLayer) != 0)
            {
                return (hit.Point, hit.Normal, null);
            }

            crossed.Add(hit.Rid);
        }

        return null;
    }

    // L'area da colpire di chi ha questo corpo: un suo nodo figlio, come nel personaggio e nel nemico di prova.
    private static Hurtbox? HurtboxBy(Node? node) => node?.GetNodeOrNull<Hurtbox>("Hurtbox");

    private static (GodotObject? Collider, Vector3 Point, Vector3 Normal, Rid Rid)? Ray(PhysicsDirectSpaceState3D space, Vector3 from, Vector3 to, Godot.Collections.Array<Rid> crossed)
    {
        using var query = PhysicsRayQueryParameters3D.Create(from, to, ThirdPersonCamera.BodiesLayer | ThirdPersonCamera.CameraLayer, crossed);
        query.CollideWithAreas = true;
        query.HitFromInside = true;
        using var hit = space.IntersectRay(query);
        return hit.Count == 0 ? null : (hit["collider"].AsGodotObject(), hit["position"].AsVector3(), hit["normal"].AsVector3(), hit["rid"].AsRid());
    }

    private static (GodotObject? Collider, Vector3 Point, Vector3 Normal, Rid Rid)? Sweep(PhysicsDirectSpaceState3D space, SphereShape3D sphere, Vector3 from, Vector3 to, Godot.Collections.Array<Rid> crossed)
    {
        using var query = new PhysicsShapeQueryParameters3D
        {
            Shape = sphere,
            Transform = new Transform3D(Basis.Identity, from),
            Motion = to - from,
            CollisionMask = ThirdPersonCamera.BodiesLayer | ThirdPersonCamera.CameraLayer,
            CollideWithAreas = true,
            Exclude = crossed,
        };
        var fractions = space.CastMotion(query);
        if (fractions.Length < 2 || fractions[1] >= 1f)
        {
            return null;
        }

        query.Transform = new Transform3D(Basis.Identity, from + ((to - from) * fractions[1]));
        query.Motion = Vector3.Zero;
        using var rest = space.GetRestInfo(query);
        if (rest.Count == 0)
        {
            return null;
        }

        return (InstanceFromId(rest["collider_id"].AsUInt64()), rest["point"].AsVector3(), rest["normal"].AsVector3(), rest["rid"].AsRid());
    }

    private void Face(Vector3 way)
    {
        if (!way.IsZeroApprox())
        {
            LookAt(GlobalPosition + way, Mathf.Abs(way.Normalized().Y) > 0.99f ? Vector3.Right : Vector3.Up);
        }
    }

    private void Spin(float seconds)
    {
        if (_look is null || _projectile.SpinDegreesPerSecond == 0)
        {
            return;
        }

        _spin += Mathf.DegToRad((float)_projectile.SpinDegreesPerSecond) * seconds;
        var axis = _projectile.SpinAxis switch
        {
            ProjectileSpinAxis.Up => Vector3.Up,
            ProjectileSpinAxis.Side => Vector3.Right,
            _ => Vector3.Forward,
        };
        _look.Basis = new Basis(axis, _spin);
    }

    private static CoreVector3 ToCore(Vector3 value) => new(value.X, value.Y, value.Z);

    private static Vector3 FromCore(CoreVector3 value) => new(value.X, value.Y, value.Z);
}
