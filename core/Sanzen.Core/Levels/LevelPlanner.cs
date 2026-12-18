using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;

namespace Sanzen.Core.Levels;

/// <summary>Da un luogo scritto (<see cref="Level"/>) a uno pronto da costruire (<see cref="LevelPlan"/>).</summary>
internal sealed class LevelPlanner(Level level, IReadOnlyDictionary<string, Level> levels, Registry<PieceId, PieceDef> pieces)
{
    // Di quanto si alzano le cose sparse, ognuna un po' diversa: dove due si sovrappongono le facce non sfarfallano.
    private const float SownLift = 0.012f;

    // Quanto stanno lontane le cose sparse da ciò che ferma.
    private const float SownGap = 0.25f;

    // Entro quanto una scatola conta come fatta di celle intere.
    private const float WholeCellTolerance = 0.001f;

    // Oltre queste celle una scatola resta com'è: è già grande, e spezzarla per riunirla alle vicine costerebbe troppo.
    private const int MergedCells = 64;

    private readonly Dictionary<(int X, int Layer, int Z), (string Piece, float Degrees, bool InBuilding)> _cells = [];
    private readonly List<PlacedPiece> _placed = [];
    private readonly List<PlacedLight> _lights = [];
    private readonly List<LevelMarker> _markers = [];

    public LevelPlan Plan()
    {
        Add(level, 0, 0, 0, 0, false);
        foreach (var building in level.Buildings)
        {
            // Dove un edificio ha una cella, quella del luogo sparisce: il suo pavimento prende il posto del prato. In quota (SNZ-143)
            // sale tutto, e il prato sotto resta.
            Add(levels[building.Name], building.X, building.Z, building.Quota, building.Quarter, true);
        }

        foreach (var ((x, layer, z), cell) in _cells.OrderBy(pair => pair.Key.Layer).ThenBy(pair => pair.Key.Z).ThenBy(pair => pair.Key.X))
        {
            Place(Piece(cell.Piece), x + 0.5f, layer - 1, z + 0.5f, cell.Degrees, 1f, null, cell.InBuilding);
        }

        var boxes = Boxes();
        var ramps = _placed.Where(placed => placed.Piece.Ramp is not null).Select(RampOf).ToList();
        var obstacles = boxes.Select(box => (box.X0, box.Y0, box.Z0, box.X1, box.Y1, box.Z1))
            .Concat(ramps.Select(ramp => (ramp.X0, ramp.Y0, ramp.Z0, ramp.X1, ramp.Y1, ramp.Z1)))
            .Where(box => box.Y1 > 0f && box.Y0 < 1f);
        var kept = level.Sowings.Count == 0 ? [] : KeptClear(obstacles.Select(box => (box.X0 - SownGap, box.Z0 - SownGap, box.X1 + SownGap, box.Z1 + SownGap)));
        for (var index = 0; index < level.Sowings.Count; index++)
        {
            Sow(level.Sowings[index], index, kept);
        }

        return new LevelPlan(level, _placed, boxes, LevelGuards.Of(boxes, ramps, new LevelMeasures()), ramps, _lights, _markers);
    }

    private PieceDef Piece(string id) => pieces.Get(new PieceId(id));

    /// <summary>
    /// Mette le celle, le copie e i marcatori di un file con la cella più a nord-ovest in (<paramref name="atX"/>, <paramref name="atZ"/>),
    /// <paramref name="lift"/> strati più su e girato di <paramref name="quarter"/> quarti. Il caso dei giri non guarda la quota: un
    /// edificio è uguale a ogni altezza.
    /// </summary>
    private void Add(Level part, int atX, int atZ, int lift, int quarter, bool building)
    {
        foreach (var cell in part.Cells)
        {
            var (x, z) = QuarterTurn.CellInPlan(cell.X, cell.Z, part.Width, part.Depth, quarter);
            var turn = cell.Quarter ?? (Piece(cell.Piece).Turns ? new LevelRandom(level.Seed, -1, atX + x, cell.Layer, atZ + z).Below(4) : 0);
            _cells[(atX + x, cell.Layer + lift, atZ + z)] = (cell.Piece, 90f * ((turn + quarter) % 4), building);
        }

        foreach (var copy in part.Copies)
        {
            var (x, z) = QuarterTurn.InPlan(copy.X, copy.Z, part.Width, part.Depth, quarter);
            Place(Piece(copy.Piece), atX + x, copy.Y + lift, atZ + z, copy.Degrees + (90f * quarter), copy.Scale, copy.Light, building, copy.Group);
        }

        foreach (var marker in part.Markers)
        {
            var cells = marker.Cells.Select(cell => QuarterTurn.CellInPlan(cell.X, cell.Z, part.Width, part.Depth, quarter)).ToList();
            var turned = marker with
            {
                X = atX + cells.Min(cell => cell.X),
                Layer = marker.Layer + lift,
                Z = atZ + cells.Min(cell => cell.Z),
                Side = marker.Side is { } side ? QuarterTurn.Side(side, quarter) : null,
                Quarter = (marker.Quarter + quarter) % 4,
            };
            _markers.Add(turned);
            if (marker.Light is { } light)
            {
                _lights.Add(new PlacedLight(turned.X + 0.5f, turned.Layer - 0.5f, turned.Z + 0.5f, light, building));
            }
        }
    }

    private void Place(PieceDef piece, float x, float y, float z, float degrees, float scale, LevelLightSpec? light, bool building, string? group = null) =>
        _placed.Add(new PlacedPiece(piece, x, y, z, degrees, scale,
            light ?? (piece.Light is { } own ? new LevelLightSpec((float)own.Energy, (float)own.Range, false) : null), building)
        {
            Group = group,
        });

    // ---------------------------------------------------------------- ciò che ferma

    private List<LevelBox> Boxes()
    {
        var whole = new HashSet<(int Y, int Z, int X)>();
        var glass = new HashSet<(int Y, int Z, int X)>();
        var cameraOnly = new HashSet<(int Y, int Z, int X)>();
        var walkOnly = new HashSet<(int Y, int Z, int X)>();
        var others = new List<LevelBox>();
        foreach (var placed in _placed)
        {
            foreach (var numbers in placed.Piece.SolidBoxes)
            {
                var box = Turned(placed, numbers);
                if (box.Breakable || !IsMadeOfCells(box) || (box.X1 - box.X0) * (box.Y1 - box.Y0) * (box.Z1 - box.Z0) > MergedCells || (box.SeeThrough && !(box.Walk && box.Camera)))
                {
                    others.Add(box);
                    continue;
                }

                var cells = box switch
                {
                    { SeeThrough: true } => glass,
                    { Walk: true, Camera: true } => whole,
                    { Camera: true } => cameraOnly,
                    _ => walkOnly,
                };
                for (var y = Round(box.Y0); y < Round(box.Y1); y++)
                {
                    for (var z = Round(box.Z0); z < Round(box.Z1); z++)
                    {
                        for (var x = Round(box.X0); x < Round(box.X1); x++)
                        {
                            cells.Add((y, z, x));
                        }
                    }
                }
            }
        }

        glass.ExceptWith(whole);
        cameraOnly.ExceptWith(whole);
        walkOnly.ExceptWith(whole);
        return [.. Merged(whole, true, true), .. Merged(glass, true, true, true), .. Merged(cameraOnly, false, true), .. Merged(walkOnly, true, false), .. Decks(others)];
    }

    /// <summary>Le celle di un impalcato, intere solo in pianta, in poche scatole: chi ci cammina non trova giunture.</summary>
    private static IEnumerable<LevelBox> Decks(List<LevelBox> boxes)
    {
        var decks = boxes.Where(box => !box.Breakable && IsWhole(box.X0) && IsWhole(box.X1) && IsWhole(box.Z0) && IsWhole(box.Z1) && (box.X1 - box.X0) * (box.Z1 - box.Z0) <= MergedCells).ToHashSet();
        return boxes.Where(box => !decks.Contains(box)).Concat(
            from deck in decks.GroupBy(box => box with { X0 = 0f, X1 = 0f, Z0 = 0f, Z1 = 0f })
            let cells = from box in deck
                        from x in Enumerable.Range(Round(box.X0), Round(box.X1) - Round(box.X0))
                        from z in Enumerable.Range(Round(box.Z0), Round(box.Z1) - Round(box.Z0))
                        select (0, z, x)
            from merged in Merged([.. cells], true, true)
            select deck.Key with { X0 = merged.X0, X1 = merged.X1, Z0 = merged.Z0, Z1 = merged.Z1 });
    }

    /// <summary>
    /// Una scatola del pezzo nel luogo. Le scatole restano dritte, quindi un pezzo di traverso la gira al quarto più
    /// vicino: senza seni e coseni il risultato è lo stesso su ogni PC.
    /// </summary>
    internal static LevelBox Turned(PlacedPiece placed, IReadOnlyList<double> box)
    {
        var quarter = QuarterTurn.Nearest(placed.Degrees);
        var (ax, az) = QuarterTurn.Point((float)box[0], (float)box[2], quarter);
        var (bx, bz) = QuarterTurn.Point((float)box[3], (float)box[5], quarter);
        var scale = placed.Scale;
        return new LevelBox(
            placed.X + (scale * Math.Min(ax, bx)), placed.Y + (scale * (float)box[1]), placed.Z + (scale * Math.Min(az, bz)),
            placed.X + (scale * Math.Max(ax, bx)), placed.Y + (scale * (float)box[4]), placed.Z + (scale * Math.Max(az, bz)),
            placed.Piece.BlocksWalk, placed.Piece.BlocksCamera, placed.Piece.Breakable, placed.Piece.SeeThrough);
    }

    internal static LevelRamp RampOf(PlacedPiece placed)
    {
        var box = Turned(placed, placed.Piece.Ramp!);
        var up = QuarterTurn.Side(LevelSide.North, QuarterTurn.Nearest(placed.Degrees));
        return new LevelRamp(box.X0, box.Y0, box.Z0, box.X1, box.Y1, box.Z1, up, box.Walk, box.Camera);
    }

    private static int Round(float value) => (int)MathF.Round(value);

    private static bool IsMadeOfCells(LevelBox box) =>
        IsWhole(box.X0) && IsWhole(box.Y0) && IsWhole(box.Z0) && IsWhole(box.X1) && IsWhole(box.Y1) && IsWhole(box.Z1);

    private static bool IsWhole(float value) => MathF.Abs(value - MathF.Round(value)) < WholeCellTolerance;

    /// <summary>Le celle vicine in scatole più grandi: prima lungo x, poi le file uguali lungo z, poi gli strati uguali.</summary>
    private static IEnumerable<LevelBox> Merged(HashSet<(int Y, int Z, int X)> cells, bool walk, bool camera, bool seeThrough = false)
    {
        foreach (var (y, z, x) in cells.Order().ToList())
        {
            if (!cells.Contains((y, z, x)))
            {
                continue;
            }

            int width = 1, depth = 1, height = 1;
            while (cells.Contains((y, z, x + width)))
            {
                width++;
            }

            while (Enumerable.Range(0, width).All(i => cells.Contains((y, z + depth, x + i))))
            {
                depth++;
            }

            while (Enumerable.Range(0, width * depth).All(i => cells.Contains((y + height, z + (i / width), x + (i % width)))))
            {
                height++;
            }

            for (var i = 0; i < width * depth * height; i++)
            {
                cells.Remove((y + (i / (width * depth)), z + (i / width % depth), x + (i % width)));
            }

            yield return new LevelBox(x, y, z, x + width, y + height, z + depth, walk, camera, false, seeThrough);
        }
    }

    // ---------------------------------------------------------------- ciò che è sparso

    /// <summary>Per ogni cella, dove non si sparge niente: così una copia guarda solo gli ostacoli vicini.</summary>
    private Dictionary<(int X, int Z), List<(float X0, float Z0, float X1, float Z1)>> KeptClear(IEnumerable<(float X0, float Z0, float X1, float Z1)> areas)
    {
        var kept = new Dictionary<(int X, int Z), List<(float X0, float Z0, float X1, float Z1)>>();
        foreach (var area in areas)
        {
            for (var x = Math.Max(0, (int)MathF.Floor(area.X0)); x < Math.Min(level.Width, area.X1); x++)
            {
                for (var z = Math.Max(0, (int)MathF.Floor(area.Z0)); z < Math.Min(level.Depth, area.Z1); z++)
                {
                    if (!kept.TryGetValue((x, z), out var here))
                    {
                        kept.Add((x, z), here = []);
                    }

                    // Una cella già tutta occupata non ha bisogno di altro.
                    if (area.X0 < x && area.X1 > x + 1 && area.Z0 < z && area.Z1 > z + 1)
                    {
                        here.Clear();
                    }
                    else if (here is [var first, ..] && first.X0 < x && first.X1 > x + 1 && first.Z0 < z && first.Z1 > z + 1)
                    {
                        continue;
                    }

                    here.Add(area);
                }
            }
        }

        return kept;
    }

    private void Sow(LevelSowing sowing, int index, Dictionary<(int X, int Z), List<(float X0, float Z0, float X1, float Z1)>> kept)
    {
        var piece = Piece(sowing.Piece);
        var sown = new List<(ulong Order, PlacedPiece Piece)>();
        for (var z = 0; z < level.Depth; z++)
        {
            for (var x = 0; x < level.Width; x++)
            {
                if (!_cells.TryGetValue((x, 0, z), out var ground) || !sowing.On.Contains(ground.Piece, StringComparer.Ordinal) || _cells.ContainsKey((x, 1, z)))
                {
                    continue;
                }

                var near = kept.GetValueOrDefault((x, z));
                var random = new LevelRandom(level.Seed, index, x, 0, z);
                var count = (int)sowing.PerCell + (random.Fraction() < sowing.PerCell - (int)sowing.PerCell ? 1 : 0);
                for (var one = 0; one < count; one++)
                {
                    var (atX, atZ) = (x + random.Fraction(), z + random.Fraction());
                    var copy = new PlacedPiece(piece, atX, random.Fraction() * SownLift, atZ, random.Below(360), 1f, null, false);
                    var order = random.Next();
                    if (near is null || !near.Any(area => atX > area.X0 && atX < area.X1 && atZ > area.Z0 && atZ < area.Z1))
                    {
                        sown.Add((order, copy));
                    }
                }
            }
        }

        _placed.AddRange(sown.OrderBy(one => one.Order).Select(one => one.Piece));
    }
}
