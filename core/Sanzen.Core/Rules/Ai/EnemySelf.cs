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
public sealed record EnemySelf(Vector3 Position, float Yaw, Vector3 Home, IReadOnlyList<Vector3> Patrol, EnemySenses Senses, double AttackRange, AiMemory Memory);
