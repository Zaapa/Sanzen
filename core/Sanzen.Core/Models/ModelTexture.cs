using System.Numerics;

namespace Sanzen.Core.Models;

/// <summary>Una texture: il nome del PNG accanto al modello e la misura in texel a cui si riferiscono le UV.</summary>
public sealed record ModelTexture(string FileName, Vector2 UvSize)
{
    /// <summary>Vero se il nome finisce in <c>_emissivo</c>: le facce che la usano fanno luce da sé.</summary>
    public bool IsEmissive => Path.GetFileNameWithoutExtension(FileName).EndsWith("_emissivo", StringComparison.Ordinal);
}
