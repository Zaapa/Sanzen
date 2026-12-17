namespace Sanzen.Core.Levels;

/// <summary>Un marcatore. <see cref="Side"/> e <see cref="Width"/> sono delle uscite, <see cref="Light"/> delle luci.</summary>
public sealed record LevelMarker(LevelMarkerKind Kind, int X, int Layer, int Z, LevelSide? Side, int Width, LevelLightSpec? Light, int Line)
{
    /// <summary>Chi è, per il marcatore che lo dice: il mercante, con l'id di <c>mercanti.json</c> (SNZ-30). Per gli altri <c>null</c>.</summary>
    public string? Id { get; init; }

    /// <summary>
    /// Quanti, per il marcatore che lo dice: il bottino di un piano del dungeon, che in <see cref="Id"/> ha l'oggetto (SNZ-170,
    /// <see cref="FloorAssembly"/>). Per gli altri 0.
    /// </summary>
    public int Count { get; init; }

    /// <summary>Le celle di un'uscita, dalla prima verso +X o verso +Z; per gli altri marcatori la loro.</summary>
    public IEnumerable<(int X, int Z)> Cells =>
        from step in Enumerable.Range(0, Width)
        select Side is LevelSide.East or LevelSide.West ? (X, Z + step) : (X + step, Z);
}
