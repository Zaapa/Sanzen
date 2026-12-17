using System.Numerics;

namespace Sanzen.Core.Rules.Combat;

/// <summary>Un nemico a cui ci si può agganciare (SNZ-267, <see cref="LockOn"/>): chi è, dove sta (il punto da guardare) e se è vivo.</summary>
public readonly record struct LockOnCandidate(Guid Id, Vector3 Position, bool IsAlive);
