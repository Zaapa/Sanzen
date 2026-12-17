using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Levels;
using Sanzen.Core.Rules.Dungeon;
using Sanzen.Core.Sim;

namespace Sanzen.World;

/// <summary>
/// I piani del dungeon come luoghi (SNZ-170, ARCHITETTURA §7.5): carica i gruppi di stanze dei temi del bioma
/// (<c>res://livelli/stanze/&lt;gruppo&gt;/gruppo.json</c> e i <c>.livello</c> letti all'avvio), compone il piano con il compositore del bioma
/// (<see cref="Simulation.ComposeFloor"/>) e lo mette insieme con <see cref="FloorAssembly"/>. Non decide niente: lo stesso seme e gli stessi
/// file danno lo stesso piano su ogni PC, quindi in gruppo ognuno lo costruisce da sé, col solo nome.
/// <para>Il seme della settimana è <see cref="Week"/>, qui soltanto: finché non c'è il reset settimanale (SNZ-41) è fisso.</para>
/// </summary>
public sealed class DungeonFloorPlaces
{
    /// <summary>La cartella dei gruppi di stanze, da <see cref="LevelFiles.Directory"/>.</summary>
    public const string GroupsFolder = "stanze";

    /// <summary>Il file delle regole di un gruppo.</summary>
    public const string GroupFile = "gruppo.json";

    /// <summary>
    /// Il seme della settimana (RF-112): l'unico posto in cui il gioco lo prende. Fisso finché SNZ-41 non lo dà dal reset e dal salvataggio.
    /// </summary>
    public const long Week = 1;

    // Quante composizioni si provano, se i pezzi della prima non stanno nel mondo senza sovrapporsi; e di quanto si sposta il seme ogni volta,
    // per non incontrare quello di un'altra settimana.
    private const int Attempts = 16;
    private const long AttemptStride = 1L << 32;

    // Il caso del luogo, dal seme e dal piano: lo stesso su ogni PC.
    private const int SeedMix = 31;

    private readonly Simulation _simulation;
    private readonly LevelLibrary _levels;
    private readonly Dictionary<string, LevelPlan> _plans = [];
    private IReadOnlyList<RoomGroup>? _groups;

    public DungeonFloorPlaces(Simulation simulation, LevelLibrary levels)
    {
        ArgumentNullException.ThrowIfNull(simulation);
        ArgumentNullException.ThrowIfNull(levels);
        (_simulation, _levels) = (simulation, levels);

        // Il dungeon è quello del primo bioma dei dati: la regione che sceglie il suo (T-033) non c'è ancora.
        Biome = simulation.Content.Biomes.All.FirstOrDefault();
        Floors = Biome is null ? null : new DungeonFloors(Biome);
    }

    public BiomeDef? Biome { get; }

    /// <summary>I piani del dungeon, o <c>null</c> se i dati non hanno un bioma.</summary>
    public DungeonFloors? Floors { get; }

    /// <summary>Il piano del luogo <paramref name="place"/>, o <c>null</c> se non è un piano.</summary>
    public int? FloorOf(string place) => Floors?.FloorOf(place);

    /// <summary>Il piano <paramref name="place"/> pronto da costruire, composto la prima volta e poi tenuto.</summary>
    public LevelPlan PlanOf(string place)
    {
        if (_plans.TryGetValue(place, out var known))
        {
            return known;
        }

        var floor = FloorOf(place) ?? throw new ArgumentException($"«{place}» non è un piano del dungeon.", nameof(place));
        var plan = _levels.PlanOf(Assemble(floor));
        _plans[place] = plan;
        GD.Print($"[piani] {place}: {plan.Level.Width} × {plan.Level.Depth} m, {plan.Markers.Count(marker => marker.Kind == LevelMarkerKind.Enemy)} nemici");
        return plan;
    }

    private Level Assemble(int floor)
    {
        var biome = Biome!;
        var theme = biome.ThemeOn(floor) ?? throw new InvalidOperationException($"{biome.Id.Value}: nessun tema al piano {floor}.");
        var groups = _groups ??= LoadGroups(biome);
        var dressing = new FloorDressing(theme.Pieces.Wall.Value, theme.Pieces.Floor.Value, theme.Pieces.Ceiling.Value,
            [.. theme.Pieces.BreakablesOrNone.Select(piece => piece.Value)], [.. theme.LootOrNone.Select(loot => new FloorLoot(loot.ItemId.Value, loot.Count, loot.Weight))]);
        var place = Floors!.PlaceOf(floor);
        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            var composed = _simulation.ComposeFloor(new FloorSeed(Week + (attempt * AttemptStride), floor), biome, groups);
            if (!composed.IsSuccess)
            {
                throw new InvalidOperationException($"{place}: {string.Join("; ", composed.Errors)}");
            }

            var layout = composed.Value;
            var parts = layout.Rooms.Select(room => new FloorPart(VariantOf(room), room.Turns, [.. room.Enemies.Select(species => species?.Value)], room.Loot, room.Breakables)).ToList();
            var joins = layout.Links.Select(link => new FloorJoin(link.From, (LevelSide)(int)link.FromExit, link.To, (LevelSide)(int)link.ToExit)).ToList();
            if (FloorAssembly.Build(place, theme.Surroundings, unchecked((int)((Week * SeedMix) + floor)), parts, joins, dressing, _levels.Get) is { } level)
            {
                return level;
            }
        }

        throw new InvalidOperationException($"{place}: in {Attempts} composizioni le stanze non stanno nel mondo senza sovrapporsi.");
    }

    // La variante d'arredo: il primo è il pezzo, le altre stanno in varianti/ col nome <pezzo>_v<n> (SNZ-38).
    private string VariantOf(PlacedRoom room)
    {
        var name = room.Variant == 0 ? room.Piece : $"{room.Piece}_v{room.Variant}";
        return _levels.TryGet(name, out _) ? name : room.Piece;
    }

    private IReadOnlyList<RoomGroup> LoadGroups(BiomeDef biome)
    {
        var groups = new List<RoomGroup>();
        foreach (var name in biome.Themes.Select(theme => theme.RoomGroup).Distinct(StringComparer.Ordinal))
        {
            var path = $"{LevelFiles.Directory}/{GroupsFolder}/{name}/{GroupFile}";
            var group = RoomGroup.Read(name, FileAccess.GetFileAsString(path), ShapeOf, _simulation.Content.Parameters.Dungeon.Floor);
            if (!group.IsSuccess)
            {
                throw new InvalidOperationException($"{path}: {string.Join("; ", group.Errors)}");
            }

            groups.Add(group.Value);
        }

        return groups;
    }

    private RoomShape? ShapeOf(string name)
    {
        if (!_levels.TryGet(name, out var level))
        {
            return null;
        }

        var outline = LevelOutline.Of(level);
        return new RoomShape([.. outline.Exits.Select(side => (RoomSide)(int)side)], outline.Enemies, outline.Loot, outline.Breakables);
    }
}
