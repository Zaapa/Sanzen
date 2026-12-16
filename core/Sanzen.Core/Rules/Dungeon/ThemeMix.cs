using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Parameters;

namespace Sanzen.Core.Rules.Dungeon;

/// <summary>
/// La miscela dei temi di un piano (SNZ-186, DG-15): il tema del piano e, nei piani che precedono il cambio, il tema dopo con quante delle
/// stanze normali vengono già da lui (<c>dungeon.floor.themeBlend</c>). Il primo piano di un tema è tutto suo.
/// </summary>
/// <param name="Theme">Il tema del piano: suoi l'ingresso, la fine, i vicoli e le stanze che non vengono dal tema dopo.</param>
/// <param name="Next">Il tema dopo, se il piano ne ha già delle stanze; <c>null</c> se il piano è tutto di <paramref name="Theme"/>.</param>
/// <param name="NextRooms">Quante stanze normali vengono da <paramref name="Next"/>.</param>
public sealed record ThemeMix(BiomeThemeDef Theme, BiomeThemeDef? Next, int NextRooms)
{
    /// <summary>La miscela del piano <paramref name="floor"/> del bioma, o <c>null</c> se il bioma non ha un tema per quel piano.</summary>
    public static ThemeMix? On(BiomeDef biome, int floor, DungeonFloorParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(biome);
        ArgumentNullException.ThrowIfNull(parameters);
        var theme = biome.ThemeOn(floor);
        if (theme is null)
        {
            return null;
        }

        var next = biome.ThemeAfter(theme);
        var before = theme.To + 1 - floor;
        var at = parameters.ThemeBlend.Count - before;
        if (next is null || floor == theme.From || at < 0)
        {
            return new ThemeMix(theme, null, 0);
        }

        var rooms = ((parameters.Rooms * parameters.ThemeBlend[at]) + 50) / 100;
        return rooms > 0 ? new ThemeMix(theme, next, Math.Min(rooms, parameters.Rooms)) : new ThemeMix(theme, null, 0);
    }
}
