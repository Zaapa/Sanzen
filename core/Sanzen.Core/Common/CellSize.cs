namespace Sanzen.Core.Common;

/// <summary>La misura di un oggetto nella griglia dell'inventario (SNZ-198): colonne × righe, a forma fissa (non si ruota).</summary>
public readonly record struct CellSize(int Width, int Height)
{
    /// <summary>Una cella sola.</summary>
    public static CellSize One { get; } = new(1, 1);
}
