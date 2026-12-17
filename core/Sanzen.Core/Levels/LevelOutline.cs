namespace Sanzen.Core.Levels;

/// <summary>
/// Ciò che il <c>.livello</c> di un pezzo del dungeon dice a chi compone il piano (SNZ-39, SNZ-170, ARCHITETTURA §7.5): le uscite, nell'ordine
/// del file, e quanti punti <c>nemico</c>, <c>bottino</c> e <c>distruttibile</c> ha. Chi carica un gruppo di stanze ne fa il <c>RoomShape</c>
/// del compositore, che i <c>.livello</c> non li legge (§11.4).
/// </summary>
/// <param name="Exits">I lati delle uscite, nell'ordine dei marcatori.</param>
/// <param name="Enemies">I punti <c>nemico</c>.</param>
/// <param name="Loot">I punti <c>bottino</c>.</param>
/// <param name="Breakables">I punti <c>distruttibile</c>.</param>
public sealed record LevelOutline(IReadOnlyList<LevelSide> Exits, int Enemies, int Loot, int Breakables)
{
    private static readonly LevelMarkerKind[] PlanKinds = [LevelMarkerKind.Exit, LevelMarkerKind.Enemy, LevelMarkerKind.Loot, LevelMarkerKind.Breakable];

    /// <summary>La pianta del pezzo <paramref name="level"/>.</summary>
    public static LevelOutline Of(Level level)
    {
        ArgumentNullException.ThrowIfNull(level);
        return new LevelOutline(
            [.. level.Markers.Where(marker => marker.Kind == LevelMarkerKind.Exit && marker.Side is not null).Select(marker => marker.Side!.Value)],
            level.Markers.Count(marker => marker.Kind == LevelMarkerKind.Enemy),
            level.Markers.Count(marker => marker.Kind == LevelMarkerKind.Loot),
            level.Markers.Count(marker => marker.Kind == LevelMarkerKind.Breakable));
    }

    /// <summary>
    /// Se due pezzi hanno le stesse uscite e gli stessi punti negli stessi posti: le varianti d'arredo di un pezzo (SNZ-38), che il seme sceglie
    /// al posto del primo, cambiano solo l'arredo.
    /// </summary>
    public static bool SamePlan(Level one, Level other)
    {
        ArgumentNullException.ThrowIfNull(one);
        ArgumentNullException.ThrowIfNull(other);
        return one.Width == other.Width && one.Depth == other.Depth && PlanOf(one).SequenceEqual(PlanOf(other), StringComparer.Ordinal);
    }

    private static IEnumerable<string> PlanOf(Level level) =>
        level.Markers.Where(marker => PlanKinds.Contains(marker.Kind))
            .Select(marker => $"{marker.Kind} {marker.Side} {marker.X} {marker.Layer} {marker.Z} {marker.Width}")
            .Order(StringComparer.Ordinal);
}
