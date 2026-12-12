using System.Numerics;

namespace Sanzen.Core.Models;

/// <summary>Una texture: il nome del PNG accanto al modello e la misura in texel a cui si riferiscono le UV.</summary>
public sealed record ModelTexture(string FileName, Vector2 UvSize);
