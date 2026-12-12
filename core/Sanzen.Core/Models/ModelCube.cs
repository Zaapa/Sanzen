using System.Numerics;

namespace Sanzen.Core.Models;

/// <summary>
/// Un cubo, in unità assolute prima di ogni rotazione; <paramref name="Bone"/> è l'indice del suo osso.
/// <paramref name="Faces"/> ha solo le facce disegnate.
/// </summary>
public sealed record ModelCube(
    string Name,
    int Bone,
    Vector3 From,
    Vector3 To,
    Vector3 Origin,
    Vector3 Rotation,
    IReadOnlyList<ModelFace> Faces);
