using System.Collections.Concurrent;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Levels;
using Sanzen.Core.Rules.Dungeon;

namespace Sanzen.Core.Sim;

/// <summary>
/// Un piano nato dal seme: com'è composto, il luogo che ne viene, la forma della sua mappa (SNZ-243), le zone di ciò che si disegna (SNZ-266) e il
/// pavimento della stanza di riposo (SNZ-171), in celle dall'angolo del luogo, vuoto se il piano non ne ha.
/// </summary>
public sealed record BornFloor(FloorLayout Layout, Level Level, FloorChart Chart, FloorSight Sight)
{
    public IReadOnlyList<(int X, int Z)> Rest { get; init; } = [];
}

/// <summary>
/// La nascita di un piano del dungeon dal seme (SNZ-170, ARCHITETTURA §7.5 «Il piano nel mondo»), in un punto solo per il gioco e per le
/// prove: i gruppi di stanze dei temi da <c>gruppo.json</c> e dai <c>.livello</c> (la forma dei pezzi è <see cref="LevelOutline"/>), la
/// composizione col compositore del bioma (<see cref="Simulation.ComposeFloor"/>) e il luogo messo insieme da <see cref="FloorAssembly"/>, coi
/// pezzi del tema, il bottino del piano e le varianti d'arredo: i punti <c>bottino</c> dalla tabella del piano in <c>bottino_piani.json</c>,
/// quella delle stanze o, nel vicolo col premio e nella zona segreta, quella del premio (SNZ-227); senza tabella, il bottino del tema. I
/// distruttibili sono quelli della raccolta (<c>raccolta.json</c>, SNZ-34) se i dati ne hanno; se no gli oggetti del tema, che non si rompono. Se i pezzi di una composizione non stanno nel mondo senza sovrapporsi si prova la
/// composizione del tentativo dopo, fino a <see cref="Attempts"/>; oltre è l'errore <see cref="DungeonErrorCodes.NoPlace"/>.
/// <para>È il punto di composizione fra le regole del dungeon e i luoghi (<c>Sim</c> usa <c>Levels</c>, §11.4): chi lo usa dà solo i file.</para>
/// </summary>
/// <param name="simulation">La simulazione coi dati e i compositori.</param>
/// <param name="levels">I <c>.livello</c> letti.</param>
/// <param name="groupFile">Il testo di <c>gruppo.json</c> del gruppo con quel nome, o <c>null</c> se non c'è.</param>
public sealed class DungeonFloorBirth(Simulation simulation, LevelLibrary levels, Func<string, string?> groupFile)
{
    /// <summary>Quante composizioni si provano per un piano.</summary>
    public const int Attempts = 16;

    // Di quanto si sposta il seme a ogni tentativo: lontano dai semi delle altre settimane.
    private const long AttemptStride = 1L << 32;

    // Il caso del luogo, dal seme e dal piano: lo stesso su ogni PC.
    private const int SeedMix = 31;

    // Più fili possono chiedere gruppi insieme (le prove in parallelo): la cache è sicura fra fili (SNZ-260).
    private readonly ConcurrentDictionary<string, Result<RoomGroup>> _groups = new(StringComparer.Ordinal);

    /// <summary>Il nome del <c>.livello</c> della variante d'arredo: il pezzo, o <c>&lt;pezzo&gt;_v&lt;n&gt;</c> in <c>varianti/</c> (SNZ-38).</summary>
    public static string VariantName(string piece, int variant) => variant == 0 ? piece : $"{piece}_v{variant}";

    /// <summary>La variante che c'è: se il suo <c>.livello</c> manca, il pezzo stesso.</summary>
    public string VariantOf(string piece, int variant) => levels.TryGet(VariantName(piece, variant), out _) ? VariantName(piece, variant) : piece;

    /// <summary>La forma di un pezzo per il compositore, dal suo <c>.livello</c>.</summary>
    public static RoomShape ShapeOf(Level level)
    {
        var outline = LevelOutline.Of(level);
        return new RoomShape([.. outline.Exits.Select(side => (RoomSide)(int)side)], outline.Enemies, outline.Loot, outline.Breakables);
    }

    /// <summary>Il gruppo di stanze con questo nome, letto la prima volta e poi tenuto.</summary>
    public Result<RoomGroup> Group(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        return _groups.GetOrAdd(name, key => groupFile(key) is { } json
            ? RoomGroup.Read(key, json, piece => levels.TryGet(piece, out var level) ? ShapeOf(level) : null, simulation.Content.Parameters.Dungeon.Floor)
            : Result<RoomGroup>.Failure([new Error(DungeonErrorCodes.InvalidGroup, $"{key}/gruppo.json")]));
    }

    /// <summary>Il piano <paramref name="floor"/> del bioma nella settimana <paramref name="week"/>: lo stesso su ogni PC.</summary>
    public Result<BornFloor> Floor(BiomeDef biome, long week, int floor)
    {
        ArgumentNullException.ThrowIfNull(biome);
        var floors = new DungeonFloors(biome);
        if (!floors.Has(floor) || biome.ThemeOn(floor) is not { } theme)
        {
            return Result<BornFloor>.Failure([new Error(DungeonErrorCodes.FloorOutOfRange, $"{biome.Id.Value}: piano {floor}")]);
        }

        var groups = new List<RoomGroup>();
        foreach (var name in biome.Themes.Select(one => one.RoomGroup).Distinct(StringComparer.Ordinal))
        {
            var group = Group(name);
            if (!group.IsSuccess)
            {
                return Result<BornFloor>.Failure(group.Errors);
            }

            groups.Add(group.Value);
        }

        var dressing = new FloorDressing(theme.Pieces.Wall.Value, theme.Pieces.Floor.Value, theme.Pieces.Ceiling.Value,
            [.. theme.Pieces.BreakablesOrNone.Select(piece => piece.Value)], [.. theme.LootOrNone.Select(loot => new FloorLoot(loot.ItemId.Value, loot.Count, loot.Weight))],
            simulation.Content.Gatherings.All.Any(one => one.Kind == GatheringKind.Breakable));
        var table = simulation.Content.FloorLoot.All.FirstOrDefault(one => one.IsOn(floor));
        var normal = LootOf(table?.Room);
        var prize = LootOf(table?.Prize);
        var place = floors.PlaceOf(floor);
        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            var composed = simulation.ComposeFloor(new FloorSeed(week + (attempt * AttemptStride), floor), biome, groups);
            if (!composed.IsSuccess)
            {
                return Result<BornFloor>.Failure(composed.Errors);
            }

            var layout = composed.Value;
            // Il boss del bioma sta nella sua stanza, che c'è solo all'ultimo piano (SNZ-40).
            var parts = layout.Rooms.Select(room => new FloorPart(VariantOf(room.Piece, room.Variant), room.Turns, [.. room.Enemies.Select(species => species?.Value)], room.Loot, room.Breakables,
                IsPrize(room.Role) ? prize : normal)
            {
                Boss = room.Role == RoomRole.Boss ? biome.Boss?.Value : null,
            }).ToList();
            var joins = layout.Links.Select(link => new FloorJoin(link.From, (LevelSide)(int)link.FromExit, link.To, (LevelSide)(int)link.ToExit)).ToList();
            if (FloorAssembly.BuildFloor(place, theme.Surroundings, unchecked((int)((week * SeedMix) + floor)), parts, joins, dressing, levels.Get) is { } assembled)
            {
                var rest = layout.Rooms.FirstOrDefault(room => room.Role == RoomRole.Rest) is { } haven
                    ? assembled.Pieces.FirstOrDefault(piece => piece.From == haven.Index && piece.To is null)?.Cells ?? []
                    : [];
                return Result<BornFloor>.Success(new BornFloor(layout, assembled.Level, ChartOf(layout, assembled), assembled.Sight) { Rest = rest });
            }
        }

        return Result<BornFloor>.Failure([new Error(DungeonErrorCodes.NoPlace, $"{place}: {Attempts} composizioni")]);
    }

    /// <summary>
    /// La forma della mappa del piano (SNZ-243): le zone dai pavimenti dei pezzi e dei raccordi; nelle zone segrete i punti del bottino stanno
    /// oltre la fenditura; i segni sono l'<c>inizio</c> dell'ingresso e le discese (i portali).
    /// </summary>
    private static FloorChart ChartOf(FloorLayout layout, AssembledFloor assembled)
    {
        var level = assembled.Level;
        var hidden = level.Markers.Where(marker => marker.Kind == LevelMarkerKind.Loot).Select(marker => (marker.X, marker.Z)).ToHashSet();
        var marks = level.Markers.Select(marker => marker.Kind switch
        {
            LevelMarkerKind.Start => (Kind: (ChartMarkKind?)ChartMarkKind.Entrance, marker.X, marker.Z),
            LevelMarkerKind.Portal => (ChartMarkKind.Descent, marker.X, marker.Z),
            _ => (null, marker.X, marker.Z),
        }).Where(mark => mark.Kind is not null).Select(mark => (mark.Kind!.Value, mark.X, mark.Z)).ToList();
        return FloorChart.Of(level.Width, level.Depth, layout,
            [.. assembled.Pieces.Select(piece => (piece.Cells, piece.Doors))], [.. assembled.Tunnels.Select(tunnel => tunnel.Cells)], hidden, marks);
    }

    // Il vicolo col premio e la zona segreta hanno il bottino del premio; gli altri pezzi quello delle stanze.
    private static bool IsPrize(RoomRole role) => role is RoomRole.Reward or RoomRole.Secret;

    // Una tabella di bottino_piani.json; se non c'è o è vuota, null: vale il bottino del tema.
    private static List<FloorLoot>? LootOf(IReadOnlyList<BiomeLootDef>? loot) =>
        loot is { Count: > 0 } ? [.. loot.Select(one => new FloorLoot(one.ItemId.Value, one.Count, one.Weight))] : null;
}
