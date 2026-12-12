using System.Numerics;

namespace Sanzen.Core.Models;

/// <summary>
/// Un osso: un gruppo del file. <paramref name="Parent"/> è l'indice del padre, −1 per una radice;
/// <paramref name="Origin"/> è il pivot assoluto in unità, <paramref name="Rotation"/> in gradi.
/// </summary>
public sealed record ModelBone(string Name, int Parent, Vector3 Origin, Vector3 Rotation);
