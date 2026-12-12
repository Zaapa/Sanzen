using System.Numerics;

namespace Sanzen.Core.Models;

/// <summary>
/// Una faccia disegnata: guardandola da fuori, l'angolo in alto a sinistra prende il texel
/// <paramref name="UvStart"/> e quello in basso a destra <paramref name="UvEnd"/> (che può venire prima:
/// faccia specchiata). <paramref name="Texture"/> è l'indice in <see cref="BlockModel.Textures"/>.
/// </summary>
public sealed record ModelFace(CubeSide Side, Vector2 UvStart, Vector2 UvEnd, int Texture);
