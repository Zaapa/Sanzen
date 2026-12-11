using System.Numerics;

namespace Sanzen.Core.Rules.Characters;

/// <summary>Dove si trova un personaggio: il luogo e il punto, in metri, nelle coordinate del luogo.</summary>
public readonly record struct CharacterPlace(string LocationId, Vector3 Position);
