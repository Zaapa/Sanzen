using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Levels;

/// <summary>
/// Tutti i luoghi e gli edifici del gioco (ARCHITETTURA §7.5, SNZ-108), letti all'avvio come gli altri dati: gli errori si
/// raccolgono tutti, ognuno col file e la riga.
/// </summary>
public sealed class LevelLibrary
{
    /// <summary>La fine del nome di ogni file.</summary>
    public const string Extension = ".livello";

    /// <summary>
    /// Quanti pezzi può avere un luogo, con le celle, le copie, gli edifici e ciò che è sparso: il doppio del pavimento del più
    /// grande. Oltre, si costruirebbe in troppo tempo e troppa memoria.
    /// </summary>
    public const int MaxPieces = 2 * 512 * 512;

    private readonly Dictionary<string, Level> _levels;
    private readonly ContentDb _content;

    private LevelLibrary(Dictionary<string, Level> levels, ContentDb content, string contentHash)
    {
        _levels = levels;
        _content = content;
        ContentHash = contentHash;
    }

    public IReadOnlyCollection<Level> All => _levels.Values;

    /// <summary>
    /// L'impronta che l'ingresso confronta (§11.5): i dati e i luoghi insieme, perché chi gioca insieme abbia gli stessi muri.
    /// </summary>
    public string ContentHash { get; }

    /// <param name="files">I file, col percorso da <c>gioco/livelli/</c> e il testo, in qualunque ordine.</param>
    /// <param name="content">I dati del gioco, coi pezzi.</param>
    public static Result<LevelLibrary> Load(IEnumerable<(string File, string Text)> files, ContentDb content)
    {
        ArgumentNullException.ThrowIfNull(files);
        ArgumentNullException.ThrowIfNull(content);
        var ordered = files.OrderBy(file => file.File, StringComparer.Ordinal).ToList();
        var errors = new List<ContentError>();
        var levels = new Dictionary<string, Level>(StringComparer.Ordinal);
        foreach (var (file, text) in ordered)
        {
            if (LevelReader.Read(file, text, errors) is not { } level)
            {
                continue;
            }

            var expected = file[(file.LastIndexOf('/') + 1)..];
            if (level.Name + Extension != expected)
            {
                errors.Add(LevelErrorCodes.At(file, 1, "nome", LevelErrorCodes.Line, $"{level.Name} ≠ {expected[..^Math.Min(Extension.Length, expected.Length)]}"));
            }
            else if (!levels.TryAdd(level.Name, level))
            {
                errors.Add(LevelErrorCodes.At(file, 1, "nome", LevelErrorCodes.Repeated, $"{level.Name}: {levels[level.Name].File}"));
            }
        }

        foreach (var level in levels.Values)
        {
            CheckReferences(level, levels, content, errors);
        }

        CheckStructures(levels, content, errors);

        if (errors.Count > 0)
        {
            return Result<LevelLibrary>.Failure(errors);
        }

        var hash = Data.Loading.ContentHash.Compute([("dati", content.ContentHash), .. ordered]);
        return Result<LevelLibrary>.Success(new LevelLibrary(levels, content, hash));
    }

    public Level Get(string name) =>
        _levels.TryGetValue(name, out var level) ? level : throw new KeyNotFoundException($"Nessun luogo «{name}» in gioco/livelli.");

    /// <summary>Il luogo che ha questo nome, se c'è.</summary>
    public bool TryGet(string name, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out Level? level) => _levels.TryGetValue(name, out level);

    /// <summary>Il luogo pronto da costruire, con gli edifici dentro.</summary>
    public LevelPlan PlanOf(string name) => PlanOf(name, null);

    /// <summary>
    /// Il luogo pronto da costruire, con gli edifici dentro e, sui lotti di <paramref name="built"/> (il nome del lotto,
    /// <see cref="Plots.IdOf"/>, e quello dell'edificio), gli edifici costruiti (SNZ-26): ognuno al suo posto (<see cref="Plots.Placement"/>),
    /// e del lotto non resta niente, né il marcatore né le copie che ci stavano sopra (il segno del lotto vuoto). Un lotto che il luogo non
    /// ha, o un edificio che non c'è o non ci sta, non cambia niente.
    /// </summary>
    public LevelPlan PlanOf(string name, IReadOnlyDictionary<string, string>? built)
    {
        var level = Get(name);
        return PlanOf(built is { Count: > 0 } ? WithBuilt(level, built) : level);
    }

    /// <summary>
    /// Un luogo che non sta in un file, pronto da costruire coi pezzi dei dati: un piano del dungeon fatto dalle sue stanze (SNZ-170).
    /// </summary>
    public LevelPlan PlanOf(Level level)
    {
        ArgumentNullException.ThrowIfNull(level);
        var plan = new LevelPlanner(level, _levels, _content.Pieces).Plan();
        return level.RoomType is { } type && _content.RoomTypes.TryGet(new RoomTypeId(type.Name), out var definition) ? plan with { RoomType = definition } : plan;
    }

    private Level WithBuilt(Level level, IReadOnlyDictionary<string, string> built)
    {
        var taken = new List<LevelMarker>();
        var buildings = new List<LevelBuilding>(level.Buildings);
        foreach (var plot in Plots.Of(level.Markers))
        {
            if (built.TryGetValue(Plots.IdOf(plot), out var name) && _levels.TryGetValue(name, out var building) && building.Kind == LevelKind.Building
                && Plots.Placement(plot, building, plot.Line) is { } placed)
            {
                taken.Add(plot);
                buildings.Add(placed);
            }
        }

        return taken.Count == 0 ? level : level with
        {
            Buildings = buildings,
            Copies = [.. level.Copies.Where(copy => !taken.Any(plot => Plots.Covers(plot, copy.X, copy.Z)))],
            Markers = [.. level.Markers.Where(marker => !taken.Contains(marker))],
        };
    }

    /// <summary>
    /// Ogni struttura di <c>strutture.json</c> si può costruire su ogni lotto (SNZ-26): il suo <c>visual</c> è un edificio, e girato come
    /// dice il lotto ci sta. L'errore sta sulla riga del lotto. Senza lotti non c'è niente da controllare.
    /// </summary>
    private static void CheckStructures(Dictionary<string, Level> levels, ContentDb content, List<ContentError> errors)
    {
        foreach (var level in levels.Values)
        {
            foreach (var plot in Plots.Of(level.Markers))
            {
                foreach (var structure in content.Structures.All)
                {
                    if (!levels.TryGetValue(structure.Visual, out var building) || building.Kind != LevelKind.Building)
                    {
                        errors.Add(LevelErrorCodes.At(level.File, plot.Line, "marcatori", LevelErrorCodes.UnknownBuilding, $"{structure.Id.Value}: {structure.Visual} → {content.Structures.FileName}"));
                    }
                    else if (Plots.Placement(plot, building) is null)
                    {
                        errors.Add(LevelErrorCodes.At(level.File, plot.Line, "marcatori", LevelErrorCodes.Outside, $"{structure.Id.Value}: {structure.Visual} {building.Width} × {building.Depth} ∉ {Plots.Width} × {Plots.Depth}"));
                    }
                }
            }
        }
    }

    private static void CheckReferences(Level level, Dictionary<string, Level> levels, ContentDb content, List<ContentError> errors)
    {
        foreach (var (piece, line) in level.Legend)
        {
            Known(piece, line, "legenda");
        }

        foreach (var copy in level.Copies)
        {
            if (Known(copy.Piece, copy.Line, "copie") is { Light: null } && copy.Light is not null)
            {
                Report(copy.Line, "copie", LevelErrorCodes.Line, $"{copy.Piece}: light ∉ pezzi.json");
            }
        }

        foreach (var sowing in level.Sowings)
        {
            foreach (var ground in sowing.On)
            {
                Known(ground, sowing.Line, "semina");
            }

            // Ciò che è sparso a caso non ferma nessuno.
            if (Known(sowing.Piece, sowing.Line, "semina") is { } sown && (sown.BlocksWalk || sown.BlocksCamera))
            {
                Report(sowing.Line, "semina", LevelErrorCodes.Line, $"{sowing.Piece}: blocksWalk ∨ blocksCamera");
            }
        }

        var taken = new Dictionary<(int, int, int), string>();
        foreach (var building in level.Buildings)
        {
            if (!levels.TryGetValue(building.Name, out var plan) || plan.Kind != LevelKind.Building)
            {
                Report(building.Line, "edifici", LevelErrorCodes.UnknownBuilding, building.Name);
                continue;
            }

            var (width, depth) = building.Quarter % 2 == 0 ? (plan.Width, plan.Depth) : (plan.Depth, plan.Width);
            if (building.X + width > level.Width || building.Z + depth > level.Depth)
            {
                Report(building.Line, "edifici", LevelErrorCodes.Outside, $"{building.Name}: {building.X} + {width}, {building.Z} + {depth} ∉ {level.Width} × {level.Depth}");
            }

            // Un edificio in quota sta tutto negli strati del luogo (SNZ-143): chi ci sta dentro è ancora nel luogo (PlaceMap).
            if (building.Quota > 0 && building.Quota + plan.Layers > level.Layers)
            {
                Report(building.Line, "edifici", LevelErrorCodes.Outside, $"{building.Name}: quota {building.Quota} + {plan.Layers} ∉ {level.Layers}");
            }

            var other = plan.Cells
                .Select(cell => (Turned: QuarterTurn.CellInPlan(cell.X, cell.Z, plan.Width, plan.Depth, building.Quarter), cell.Layer))
                .Select(cell => (building.X + cell.Turned.X, cell.Layer + building.Quota, building.Z + cell.Turned.Z))
                .Where(cell => !taken.TryAdd(cell, building.Name))
                .Select(cell => taken[cell])
                .FirstOrDefault();
            if (other is not null)
            {
                Report(building.Line, "edifici", LevelErrorCodes.Overlap, $"{building.Name} ∩ {other}");
            }
        }

        // Il mercante che un marcatore nomina c'è (SNZ-30).
        foreach (var marker in level.Markers.Where(marker => marker.Id is not null && marker.Kind == LevelMarkerKind.Merchant))
        {
            if (!content.Merchants.TryGet(new MerchantId(marker.Id!), out _))
            {
                Report(marker.Line, "marcatori", ContentErrorCodes.UnknownReference, $"{marker.Id} → {content.Merchants.FileName}");
            }
        }

        // Il dialogo che il bancone della gilda apre c'è (SNZ-368).
        foreach (var marker in level.Markers.Where(marker => marker.Id is not null && marker.Kind == LevelMarkerKind.QuestDesk))
        {
            if (!content.Dialogues.TryGet(new DialogueId(marker.Id!), out _))
            {
                Report(marker.Line, "marcatori", ContentErrorCodes.UnknownReference, $"{marker.Id} → {content.Dialogues.FileName}");
            }
        }

        // La struttura che un marcatore nomina c'è (SNZ-27).
        foreach (var marker in level.Markers.Where(marker => marker.Id is not null && marker.Kind == LevelMarkerKind.Structure))
        {
            if (!content.Structures.TryGet(new StructureId(marker.Id!), out _))
            {
                Report(marker.Line, "marcatori", ContentErrorCodes.UnknownReference, $"{marker.Id} → {content.Structures.FileName}");
            }
        }

        // La tipologia che una stanza dice c'è (SNZ-168); se non ne dice nessuna, lo dice il controllo.
        if (level.RoomType is { } type && !content.RoomTypes.TryGet(new RoomTypeId(type.Name), out _))
        {
            Report(type.Line, "tipo", ContentErrorCodes.UnknownReference, $"{type.Name} → {content.RoomTypes.FileName}");
        }

        CheckCount(level, levels, errors);

        PieceDef? Known(string piece, int line, string part)
        {
            var pieces = content.Pieces;
            if (pieces.TryGet(new PieceId(piece), out var definition))
            {
                return definition;
            }

            Report(line, part, ContentErrorCodes.UnknownReference, $"{piece} → {pieces.FileName}");
            return null;
        }

        void Report(int line, string part, string code, string detail) =>
            errors.Add(LevelErrorCodes.At(level.File, line, part, code, detail));
    }

    /// <summary>Il tetto ai pezzi: l'errore è uno, sulla prima riga che lo passa.</summary>
    private static void CheckCount(Level level, Dictionary<string, Level> levels, List<ContentError> errors)
    {
        // Ciò che è sparso cade anche sui pavimenti degli edifici, se stanno a terra.
        var grounds = level.Buildings.SelectMany(building => levels.TryGetValue(building.Name, out var plan) ? plan.Cells.Where(cell => cell.Layer + building.Quota == 0) : []).Concat(level.Cells).Where(cell => cell.Layer == 0).GroupBy(cell => cell.Piece, StringComparer.Ordinal).ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);
        var parts = level.Copies.Select(copy => (copy.Line, Part: "copie", Count: 1.0))
            .Concat(level.Sowings.Select(sowing => (sowing.Line, Part: "semina", Count: Math.Ceiling(sowing.PerCell) * sowing.On.Distinct(StringComparer.Ordinal).Sum(piece => grounds.GetValueOrDefault(piece)))))
            .Concat(level.Buildings.Select(building => (building.Line, Part: "edifici", Count: levels.TryGetValue(building.Name, out var plan) ? (double)plan.Cells.Count + plan.Copies.Count : 0.0)));
        double total = level.Cells.Count;
        foreach (var (line, part, count) in parts.Prepend((Line: 1, Part: "strato", Count: 0.0)))
        {
            total += count;
            if (total > MaxPieces)
            {
                errors.Add(LevelErrorCodes.At(level.File, line, part, LevelErrorCodes.TooMany, $"> {MaxPieces}"));
                return;
            }
        }
    }
}
