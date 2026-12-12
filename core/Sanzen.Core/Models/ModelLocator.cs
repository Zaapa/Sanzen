using System.Numerics;

namespace Sanzen.Core.Models;

/// <summary>Un punto d'attacco: posizione assoluta in unità, rotazione in gradi, indice del suo osso.</summary>
public sealed record ModelLocator(string Name, int Bone, Vector3 Position, Vector3 Rotation);
