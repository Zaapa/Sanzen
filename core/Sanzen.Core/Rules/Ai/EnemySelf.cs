using System.Numerics;
using Sanzen.Core.Data.Definitions;

namespace Sanzen.Core.Rules.Ai;

/// <summary>Il nemico che decide (SNZ-21): dove sta, dove guarda, il suo posto, i suoi sensi e ciò che ricorda.</summary>
/// <param name="Position">Dove sta, in metri.</param>
/// <param name="Yaw">Dove guarda, in radianti, come i nodi di Godot: 0 è verso −Z.</param>
/// <param name="Home">Il suo posto, dove torna.</param>
/// <param name="Patrol">I punti della sua pattuglia, in giro; vuoto se sta fermo.</param>
/// <param name="Senses">I sensi del suo stadio.</param>
/// <param name="AttackRange">Fin dove arriva il suo attacco, in metri.</param>
/// <param name="Memory">Ciò che ricordava dal passo prima.</param>
public sealed record EnemySelf(Vector3 Position, float Yaw, Vector3 Home, IReadOnlyList<Vector3> Patrol, EnemySenses Senses, double AttackRange, AiMemory Memory)
{
    /// <summary>Il suo combattente: fra due nemici nello stesso punto, chi va da che parte (SNZ-223).</summary>
    public Guid Id { get; init; }

    /// <summary>Come combatte il suo stadio (SNZ-223); <c>null</c> combatte da fermo, come prima.</summary>
    public EnemyTactics? Tactics { get; init; }

    /// <summary>La parte della vita che gli resta, fra 0 e 1 (SNZ-223).</summary>
    public double HealthShare { get; init; } = 1;

    /// <summary>Il caso di questo passo, fra 0 e 1 (SNZ-239): ferito, si ritira se è sotto <c>retreatChance</c>. 1 non si ritira mai.</summary>
    public double Chance { get; init; } = 1;

    /// <summary>Se il suo attacco è carico (SNZ-223): se no, combattendo, gira attorno al bersaglio.</summary>
    public bool IsAttackReady { get; init; } = true;

    /// <summary>Chi l'ha provocato (SNZ-300, lo stato «provocato»): insegue e attacca solo lui, finché dura; <c>null</c> se non è provocato.</summary>
    public Guid? TauntedBy { get; init; }
}
