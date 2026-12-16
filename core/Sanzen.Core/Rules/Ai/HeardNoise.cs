using System.Numerics;

namespace Sanzen.Core.Rules.Ai;

/// <summary>Un rumore di questo passo (SNZ-21): dove, e fin dove si sente (<see cref="Noise"/>).</summary>
/// <param name="Position">Dove è nato, in metri.</param>
/// <param name="Radius">Fin dove lo sente un nemico con l'udito 1, in metri.</param>
/// <param name="IsBehindWall">Se fra il rumore e chi ascolta c'è un muro: allora passa solo la parte <c>noise.wallShare</c>.</param>
public readonly record struct HeardNoise(Vector3 Position, double Radius, bool IsBehindWall);
