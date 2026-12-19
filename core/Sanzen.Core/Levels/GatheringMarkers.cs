using System.Globalization;
using Sanzen.Core.Data.Definitions;

namespace Sanzen.Core.Levels;

/// <summary>
/// I marcatori della raccolta (SNZ-34): <c>nodo_minerale</c>, <c>nodo_erba</c>, <c>distruttibile</c>, <c>baule</c> (SNZ-261) e <c>grande_cassa</c> (SNZ-254), col loro tipo di
/// <c>raccolta.json</c> e la chiave di ognuno, il luogo e la cella, uguale su ogni PC e da un salvataggio all'altro. I piani del dungeon
/// li useranno con gli stessi marcatori (RF-132).
/// </summary>
public static class GatheringMarkers
{
    /// <summary>Il tipo della raccolta di un marcatore, o <c>null</c> se il marcatore non è un nodo né un distruttibile.</summary>
    public static GatheringKind? KindOf(LevelMarkerKind marker) => marker switch
    {
        LevelMarkerKind.OreNode => GatheringKind.OreNode,
        LevelMarkerKind.HerbNode => GatheringKind.HerbNode,
        LevelMarkerKind.Breakable => GatheringKind.Breakable,
        LevelMarkerKind.GroupChest => GatheringKind.GroupChest,
        LevelMarkerKind.Chest => GatheringKind.Chest,
        _ => null,
    };

    /// <summary>La chiave del marcatore <paramref name="marker"/> del luogo <paramref name="place"/>: il luogo, il tipo e la cella.</summary>
    public static string KeyOf(string place, LevelMarker marker)
    {
        ArgumentNullException.ThrowIfNull(place);
        ArgumentNullException.ThrowIfNull(marker);
        return string.Create(CultureInfo.InvariantCulture, $"{place}/{marker.Kind}/{marker.X}/{marker.Layer}/{marker.Z}");
    }
}
