using System.Numerics;

namespace Sanzen.Core.Rules.Combat;

/// <summary>Un nemico verso cui ci si può voltare colpendo (SNZ-356, <see cref="StrikeTurn"/>): dove sta e se è vivo.</summary>
public readonly record struct StrikeCandidate(Vector3 Position, bool IsAlive);
