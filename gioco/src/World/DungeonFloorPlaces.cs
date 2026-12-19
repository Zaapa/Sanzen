using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Levels;
using Sanzen.Core.Rules.Dungeon;
using Sanzen.Core.Sim;

namespace Sanzen.World;

/// <summary>
/// I piani del dungeon come luoghi (SNZ-170, ARCHITETTURA §7.5): li fa nascere <see cref="DungeonFloorBirth"/> di Sanzen.Core, a cui qui si
/// danno solo i file (<c>res://livelli/stanze/&lt;gruppo&gt;/gruppo.json</c> e i <c>.livello</c> letti all'avvio), e si tengono pronti da
/// costruire. Lo stesso seme e gli stessi file danno lo stesso piano su ogni PC, quindi in gruppo ognuno lo costruisce da sé, col solo nome.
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

    private readonly LevelLibrary _levels;
    private readonly DungeonFloorBirth _birth;
    private readonly Dictionary<string, LevelPlan> _plans = [];
    private readonly Dictionary<string, FloorChart> _charts = [];
    private readonly Dictionary<string, FloorSight> _sights = [];
    private readonly Dictionary<string, IReadOnlyList<(int X, int Z)>> _rests = [];

    public DungeonFloorPlaces(Simulation simulation, LevelLibrary levels)
    {
        ArgumentNullException.ThrowIfNull(simulation);
        ArgumentNullException.ThrowIfNull(levels);
        _levels = levels;
        _birth = new DungeonFloorBirth(simulation, levels, ReadGroup);

        Biome = DungeonBiome(simulation.Content);
        Floors = Biome is null ? null : new DungeonFloors(Biome);
    }

    public BiomeDef? Biome { get; }

    /// <summary>Il bioma del dungeon: il primo dei dati, perché il dungeon è uno solo (D-86) e ci si entra dal portale della città.</summary>
    public static BiomeDef? DungeonBiome(ContentDb content)
    {
        ArgumentNullException.ThrowIfNull(content);
        return content.Biomes.All.FirstOrDefault();
    }

    /// <summary>I piani del dungeon, o <c>null</c> se i dati non hanno un bioma.</summary>
    public DungeonFloors? Floors { get; }

    /// <summary>Il piano del luogo <paramref name="place"/>, o <c>null</c> se non è un piano.</summary>
    public int? FloorOf(string place) => Floors?.FloorOf(place);

    /// <summary>Il nome del dungeon per la mappa del gruppo (SNZ-243): l'id del bioma, o <c>null</c> se i dati non ne hanno uno.</summary>
    public string? Dungeon => Biome?.Id.Value;

    /// <summary>La forma della mappa del piano <paramref name="place"/> (SNZ-243), se il piano è già nato (<see cref="PlanOf"/>); se no <c>null</c>.</summary>
    public FloorChart? ChartOf(string place) => _charts.GetValueOrDefault(place);

    /// <summary>Le zone di ciò che si disegna del piano <paramref name="place"/> (SNZ-266), se il piano è già nato (<see cref="PlanOf"/>); se no <c>null</c>.</summary>
    public FloorSight? SightOf(string place) => _sights.GetValueOrDefault(place);

    /// <summary>Il pavimento della stanza di riposo del piano <paramref name="place"/> (SNZ-171), in celle dall'angolo, se il piano è già nato; se no <c>null</c>.</summary>
    public IReadOnlyList<(int X, int Z)>? RestOf(string place) => _rests.GetValueOrDefault(place);

    /// <summary>
    /// Il piano <paramref name="place"/> pronto da costruire, fatto nascere la prima volta e poi tenuto. Un piano che non nasce (§7.5) è
    /// un'eccezione: chi apre il luogo torna al menu con l'avviso.
    /// </summary>
    public LevelPlan PlanOf(string place)
    {
        if (_plans.TryGetValue(place, out var known))
        {
            return known;
        }

        var floor = FloorOf(place) ?? throw new ArgumentException($"«{place}» non è un piano del dungeon.", nameof(place));
        var born = _birth.Floor(Biome!, Week, floor);
        if (!born.IsSuccess)
        {
            throw new InvalidOperationException($"{place}: {string.Join("; ", born.Errors)}");
        }

        var plan = _levels.PlanOf(born.Value.Level);
        _plans[place] = plan;
        _charts[place] = born.Value.Chart;
        _rests[place] = born.Value.Rest;
        // Le linee di vista fino a dove la nebbia del dungeon copre tutto (SNZ-266); senza grafica.json, solo i collegamenti.
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var sight = GraphicsOptions.Data is { } graphics ? born.Value.Sight.Seeing(plan.Boxes, (float)graphics.Dungeon.View.FogEnd) : born.Value.Sight;
        _sights[place] = sight;
        GD.Print($"[piani] {place}: {plan.Level.Width} × {plan.Level.Depth} m, {plan.Markers.Count(marker => marker.Kind == LevelMarkerKind.Enemy)} nemici, {sight.Zones.Count} zone{(sight.HasSightLines ? $" con le linee di vista in {watch.Elapsed.TotalMilliseconds:0} ms" : string.Empty)}");
        return plan;
    }

    private static string? ReadGroup(string name)
    {
        var path = $"{LevelFiles.Directory}/{GroupsFolder}/{name}/{GroupFile}";
        return FileAccess.FileExists(path) ? FileAccess.GetFileAsString(path) : null;
    }
}
