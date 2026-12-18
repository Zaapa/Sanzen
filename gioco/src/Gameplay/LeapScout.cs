using System;
using System.Collections.Generic;
using Godot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Rules.Combat;
using Sanzen.Gameplay.Enemies;
using Sanzen.Net;
using Sanzen.World;
using CoreVector3 = System.Numerics.Vector3;

namespace Sanzen.Gameplay;

/// <summary>
/// Chi c'è attorno a un balzo del protettore (SNZ-300), come lo vede questo PC: i compagni (il personaggio di qui e le pedine degli altri, vivi), se
/// un muro sta in mezzo, e i nemici del luogo. Dove porta il balzo lo decide Sanzen.Core (<see cref="GuardianLeap.Plan"/>). Lo usano chi decide il
/// balzo (<see cref="AbilityCaster"/>, per sé e per la pedina di un client), chi lo fa su un client e il segno sul compagno che verrebbe scelto
/// (<see cref="UI.ShelterMarks"/>), a ogni fotogramma: niente si crea per passo, le liste si svuotano e si riempiono e il muro lo guarda un raggio solo.
/// Uno per scena del luogo, nel gruppo <see cref="Group"/>.
/// </summary>
public partial class LeapScout : Node3D
{
    /// <summary>Il gruppo in cui lo trovano i corpi.</summary>
    public const string Group = "leap_scout";

    /// <summary>Il nome del nodo nella scena del luogo.</summary>
    public const string NodeName = "LeapScout";

    // L'altezza da cui si guarda se un muro sta in mezzo, sopra i piedi: il petto. Il muro è quello della camera, come per i bersagli.
    private const float ChestHeight = 1f;

    private static readonly NodePath MatchPath = "../Match";

    private readonly List<LeapAlly> _allies = [];
    private readonly List<CoreVector3> _foes = [];
    private RayCast3D _ray = null!;

    /// <summary>Il personaggio di questo PC.</summary>
    public PlayerController? Player { get; set; }

    /// <summary>I nemici del luogo.</summary>
    public EnemyPack? Pack { get; set; }

    public override void _EnterTree()
    {
        AddToGroup(Group);
        _ray = new RayCast3D { Enabled = false, TopLevel = true, CollisionMask = ThirdPersonCamera.CameraLayer };
        AddChild(_ray, false, InternalMode.Back);
    }

    public override void _ExitTree() => _ray.Free();

    /// <summary>
    /// Dove porta il balzo di <paramref name="leaper"/> (il combattente <paramref name="leaperId"/>) che parte da <paramref name="from"/> mirando verso
    /// <paramref name="yaw"/>: chi c'è attorno adesso, e la regola di Sanzen.Core.
    /// </summary>
    public LeapPlan Plan(Guid leaperId, Vector3 from, float yaw, TargetingDef targeting)
    {
        ArgumentNullException.ThrowIfNull(targeting);
        _allies.Clear();
        _foes.Clear();
        var chest = from + (Vector3.Up * ChestHeight);
        if (Player is { } player && IsInstanceValid(player) && !player.IsDead && player.Combat.Combatant is { } own && own.Id != leaperId)
        {
            Add(own.Id, player.GlobalPosition, chest);
        }

        if (GetNodeOrNull<MatchSync>(MatchPath) is { } match)
        {
            var present = match.Present;
            for (var index = 0; index < present.Count; index++)
            {
                var character = present[index];
                if (character.CharacterId != leaperId && character.CharacterId != Player?.Combat.Combatant?.Id
                    && match.Avatars.TryGetValue(character.Peer, out var body) && body is PlayerAvatar { Visible: true, IsDead: false } pawn)
                {
                    Add(character.CharacterId, pawn.GlobalPosition, chest);
                }
            }
        }

        if (Pack is { } pack && IsInstanceValid(pack))
        {
            var enemies = pack.Enemies;
            for (var index = 0; index < enemies.Count; index++)
            {
                if (IsInstanceValid(enemies[index]) && !enemies[index].IsDying)
                {
                    _foes.Add(ToCore(enemies[index].GlobalPosition));
                }
            }
        }

        var plan = GuardianLeap.Plan(ToCore(from), yaw, targeting, _allies, _foes);

        // Un muro sulla strada (anche del balzo da soli) lo ferma prima: l'arrivo lo decide chi decide, coi muri che vede lui.
        var landing = new Vector3(plan.Landing.X, plan.Landing.Y, plan.Landing.Z);
        _ray.GlobalPosition = chest;
        _ray.TargetPosition = landing + (Vector3.Up * ChestHeight) - chest;
        _ray.ForceRaycastUpdate();
        return _ray.IsColliding() ? plan with { Landing = GuardianLeap.StopAtWall(ToCore(from), plan.Landing, ToCore(_ray.GetCollisionPoint()), targeting) } : plan;
    }

    // Un compagno, e se dal petto di chi balza al suo un muro sta in mezzo.
    private void Add(Guid id, Vector3 at, Vector3 chest)
    {
        _ray.GlobalPosition = chest;
        _ray.TargetPosition = at + (Vector3.Up * ChestHeight) - chest;
        _ray.ForceRaycastUpdate();
        _allies.Add(new LeapAlly(id, ToCore(at), !_ray.IsColliding()));
    }

    private static CoreVector3 ToCore(Vector3 vector) => new(vector.X, vector.Y, vector.Z);
}
