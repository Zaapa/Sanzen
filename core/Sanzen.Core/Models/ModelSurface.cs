using System.Numerics;

namespace Sanzen.Core.Models;

/// <summary>
/// La parte di mesh che usa una texture, come array pronti per il motore: posizioni in metri nello
/// spazio del modello a riposo, normali, UV da 0 a 1, indici (triangoli in senso orario visti da
/// fuori) e, per ogni vertice, <see cref="BonesPerVertex"/> ossa coi loro pesi.
/// </summary>
public sealed record ModelSurface(
    int Texture,
    IReadOnlyList<Vector3> Positions,
    IReadOnlyList<Vector3> Normals,
    IReadOnlyList<Vector2> Uvs,
    IReadOnlyList<int> Indices,
    IReadOnlyList<int> Bones,
    IReadOnlyList<float> Weights)
{
    public const int BonesPerVertex = 4;
}
