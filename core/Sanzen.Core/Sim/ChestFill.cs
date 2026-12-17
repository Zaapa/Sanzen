using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Rules.Dungeon;

namespace Sanzen.Core.Sim;

/// <summary>
/// La tabella del bottino da cui si riempie una cassa (SNZ-241), secondo il suo luogo: in un piano del dungeon quella delle stanze del
/// piano in <c>bottino_piani.json</c> (SNZ-227), e se non ce n'è il bottino del tema del piano in <c>biomi.json</c>, come i punti
/// <c>bottino</c> delle stanze (<see cref="DungeonFloorBirth"/>); fuori dal dungeon nessuna, e la cassa è un deposito vuoto (il campo base).
/// È un punto di composizione fra le casse (<c>Rules/World</c>) e il dungeon (<c>Rules/Dungeon</c>), come la nascita dei piani.
/// </summary>
public static class ChestFill
{
    /// <summary>La tabella del luogo <paramref name="place"/> nel dungeon del bioma <paramref name="biome"/>; vuota fuori dal dungeon.</summary>
    public static IReadOnlyList<BiomeLootDef> TableOf(ContentDb content, BiomeDef? biome, string place)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(place);
        if (biome is null || new DungeonFloors(biome).FloorOf(place) is not { } floor)
        {
            return [];
        }

        return content.FloorLoot.All.FirstOrDefault(table => table.IsOn(floor))?.Room is { Count: > 0 } room
            ? room
            : biome.ThemeOn(floor)?.LootOrNone ?? [];
    }

    /// <summary>Se il luogo <paramref name="place"/> è un piano del dungeon del bioma <paramref name="biome"/>: lì le casse si azzerano al reset.</summary>
    public static bool IsDungeon(BiomeDef? biome, string place)
    {
        ArgumentNullException.ThrowIfNull(place);
        return biome is not null && new DungeonFloors(biome).FloorOf(place) is not null;
    }
}
