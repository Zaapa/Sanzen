using System.Collections.Generic;
using Godot;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Rules.Combat;
using Sanzen.Gameplay.Enemies;
using CoreVector3 = System.Numerics.Vector3;

namespace Sanzen.Gameplay;

/// <summary>
/// Verso quale nemico del luogo si volta chi colpisce da vicino (SNZ-356, al posto dell'aggancio della camera di SNZ-267): mette i nemici di
/// <see cref="Pack"/> nella forma di Sanzen.Core e chiede a <see cref="StrikeTurn"/>. Il corpo che si volta lo fa <see cref="PlayerController.FaceStrike"/>.
/// Niente si crea a ogni colpo: la lista dei nemici si svuota e si riempie.
/// </summary>
public sealed class StrikeTurner(EnemyPack pack, CombatParameters parameters)
{
    private readonly List<StrikeCandidate> _candidates = [];

    /// <summary>I numeri della svolta (<c>combat.strikeTurn*</c>).</summary>
    public CombatParameters Parameters { get; } = parameters;

    /// <summary>I nemici del luogo.</summary>
    public EnemyPack Pack { get; } = pack;

    /// <summary>La direzione del colpo da <paramref name="from"/> guardando con l'angolo <paramref name="yaw"/>: verso il nemico vivo più vicino davanti, o <c>null</c>.</summary>
    public float? Toward(Vector3 from, float yaw)
    {
        if (!GodotObject.IsInstanceValid(Pack))
        {
            return null;
        }

        _candidates.Clear();
        var enemies = Pack.Enemies;
        for (var index = 0; index < enemies.Count; index++)
        {
            var enemy = enemies[index];
            if (GodotObject.IsInstanceValid(enemy) && enemy.Combatant is { } combatant)
            {
                _candidates.Add(new StrikeCandidate(ToCore(enemy.GlobalPosition), !enemy.IsDying && !combatant.Health.IsDead));
            }
        }

        return StrikeTurn.Toward(Parameters, ToCore(from), yaw, _candidates);
    }

    private static CoreVector3 ToCore(Vector3 vector) => new(vector.X, vector.Y, vector.Z);
}
