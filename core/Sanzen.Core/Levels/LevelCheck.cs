using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;

namespace Sanzen.Core.Levels;

/// <summary>
/// Il controllo dei luoghi (ARCHITETTURA §7.5): al chiuso soffitti, muri senza buchi, corridoi, stanze e porte; all'aperto
/// bordi che non si passano e che nascondono ciò che c'è oltre; dappertutto, scale e marcatori in cui si arriva. Ogni quota
/// in cui si cammina, non solo i metri interi, si guarda come il pianterreno, e dall'una all'altra si passa dalle scale. Lavora su ciò che ferma
/// davvero (<see cref="LevelPlan.Boxes"/>, <see cref="LevelPlan.Ramps"/>), edifici compresi. Lo chiamano le prove, non il gioco.
/// </summary>
public sealed class LevelCheck
{
    // All'altezza di un ginocchio: lì un parapetto ferma.
    private const float Knee = 0.5f;

    private const float Tolerance = 0.01f;

    // Le quote delle celle sono in sedicesimi di metro, la misura dei voxel: un impalcato può stare a 3 m e 3/16.
    private const int Unit = 16;

    private static readonly (LevelSide Side, int X, int Z)[] Around = [(LevelSide.North, 0, -1), (LevelSide.West, -1, 0), (LevelSide.South, 0, 1), (LevelSide.East, 1, 0)];

    private readonly LevelPlan _plan;
    private readonly LevelMeasures _measures;
    private readonly int _width;
    private readonly int _depth;
    private readonly List<LevelBox>[,] _boxes;
    private readonly List<int>[,] _floors;
    private readonly HashSet<(int X, int Z)> _shafts;
    private readonly HashSet<int> _shaftBottoms;
    private readonly HashSet<LevelRamp> _descents;
    private readonly Dictionary<(int X, int Y, int Z), LevelSide> _doors = [];
    private readonly List<Error> _problems = [];

    private LevelCheck(LevelPlan plan, LevelMeasures measures)
    {
        // In una stanza del dungeon il lato, i corridoi, il soffitto e le porte li dice la sua tipologia (SNZ-168).
        (_plan, _measures) = (plan, plan.RoomType is { } type && plan.Level.Kind.IsDungeonRoom()
            ? measures with { RoomSide = type.SideMin, Corridor = type.CorridorMin, Ceiling = (float)type.Ceiling, DoorWidth = type.PassageWidth, DoorHeight = type.PassageHeight }
            : measures);
        (_width, _depth) = (plan.Level.Width, plan.Level.Depth);
        _boxes = new List<LevelBox>[_width, _depth];
        foreach (var box in plan.Boxes)
        {
            for (var x = Math.Max(0, (int)MathF.Floor(box.X0)); x < Math.Min(_width, MathF.Ceiling(box.X1)); x++)
            {
                for (var z = Math.Max(0, (int)MathF.Floor(box.Z0)); z < Math.Min(_depth, MathF.Ceiling(box.Z1)); z++)
                {
                    (_boxes[x, z] ??= []).Add(box);
                }
            }
        }

        (_shafts, _shaftBottoms) = ShaftCells(plan);
        _descents = [.. plan.Ramps.Where(ramp => plan.Pieces.Any(placed => placed.Piece.Descent && PlanRampOf(placed) == ramp))];
        _floors = new List<int>[_width, _depth];
        for (var x = 0; x < _width; x++)
        {
            for (var z = 0; z < _depth; z++)
            {
                _floors[x, z] = FloorsOf(x, z);
            }
        }

        // Solo le uscite del luogo: quelle degli edifici che contiene sono porte fra due sue parti.
        foreach (var exit in plan.Level.Markers.Where(marker => marker.Kind == LevelMarkerKind.Exit))
        {
            foreach (var cell in exit.Cells)
            {
                _doors[(cell.X, FloorIn(cell.X, exit.Layer, cell.Z), cell.Z)] = exit.Side!.Value;
            }
        }
    }

    /// <summary>I problemi del luogo, col codice di <see cref="LevelRuleCodes"/> e le celle; nessuno se è a posto.</summary>
    public static IReadOnlyList<Error> Check(LevelPlan plan, LevelMeasures? measures = null)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var check = new LevelCheck(plan, measures ?? new LevelMeasures());
        check.Run();
        return check._problems;
    }

    private void Run()
    {
        var building = _plan.Level.Kind == LevelKind.Building;
        if (_plan.Level.Kind.IsDungeonRoom() && _plan.RoomType is null)
        {
            _problems.Add(new Error(LevelRuleCodes.RoomType, $"{_plan.Level.File} · senza tipologia · attesa una di tipologie_stanze.json, dopo il tipo"));
        }

        var seeds = _plan.Level.Markers.Where(marker => marker.Kind is LevelMarkerKind.Start or LevelMarkerKind.Exit or LevelMarkerKind.Portal)
            .SelectMany(marker => marker.Cells.Select(cell => (cell.X, Y: FloorIn(cell.X, marker.Layer, cell.Z), cell.Z))).Distinct().ToList();
        if (seeds.Count == 0)
        {
            // Un edificio senza porta è solo da vedere, come uno sfondo: in botteghe e strutture si entra sempre.
            if (!building)
            {
                _problems.Add(new Error(LevelRuleCodes.NoStart, "inizio | uscita | portale"));
            }

            return;
        }

        Exits(building);
        BuildingDoors();
        if (building || _plan.Level.Indoor)
        {
            var (inside, climbed, _) = Reached(seeds, (_, _, _) => true, false, true);
            Indoors(inside, climbed);
        }

        var (walked, stairs, edge) = Reached(seeds, (x, y, z) => !Solid(x, y, z, _measures.StandHeight), true, true);

        // Accovacciati si passa anche dove il soffitto è basso (SNZ-249): un cunicolo non è un difetto, ma ci si deve arrivare.
        var (crouched, _, crouchEdge) = Reached(seeds, (x, y, z) => !Solid(x, y, z, _measures.CrouchHeight), true, false);
        Report(LevelRuleCodes.OpenEdge, crouchEdge.Except(edge));
        Ledges(walked, stairs);
        Stairs(walked, stairs);
        if (!building && !_plan.Level.Indoor)
        {
            Outdoors([.. walked.Select(cell => (cell.X, cell.Z))], 0);

            // Chi sta più in alto, sotto il cielo, vede più lontano (SNZ-143): da ogni metro intero in su, il bordo si conta da lì.
            foreach (var quota in walked.Where(cell => cell.Y >= Unit && IsOpenAbove(cell)).GroupBy(cell => cell.Y / Unit).OrderBy(group => group.Key))
            {
                Outdoors([.. quota.Select(cell => (cell.X, cell.Z))], quota.Key);
            }
        }

        Markers([.. walked.Union(crouched)]);
    }

    // ---------------------------------------------------------------- che cosa c'è in una colonna

    private IEnumerable<LevelBox> At(int x, int z) => _boxes[x, z] ?? [];

    private bool IsInside(int x, int z) => x >= 0 && z >= 0 && x < _width && z < _depth;

    /// <summary>Se un punto sta dentro qualcosa che ferma la camera.</summary>
    private bool Filled(float x, float y, float z) => At((int)x, (int)z).Any(box => box.Camera && box.Contains(x, y, z));

    /// <summary>Se un punto sta dentro qualcosa che nasconde: come <see cref="Filled"/>, ma non una vetrata.</summary>
    private bool Hidden(float x, float y, float z) => At((int)x, (int)z).Any(box => box.Camera && !box.SeeThrough && box.Contains(x, y, z));

    /// <summary>Ciò che riempie tutta la cella in pianta, dal basso: muri, pavimenti, soffitti.</summary>
    private IEnumerable<LevelBox> Filling(int x, int z) => IsInside(x, z)
        ? At(x, z).Where(box => box.Camera && box.X0 <= x + Tolerance && box.X1 >= x + 1 - Tolerance && box.Z0 <= z + Tolerance && box.Z1 >= z + 1 - Tolerance).OrderBy(box => box.Y0)
        : [];

    /// <summary>Come <see cref="Filling"/>, senza ciò che lascia vedere il vuoto: una vetrata va bene in un edificio, da cui si vede il luogo attorno.</summary>
    private IEnumerable<LevelBox> Closing(int x, int z) => Filling(x, z).Where(box => !box.SeeThrough || _plan.Level.Kind == LevelKind.Building);

    /// <summary>
    /// Le quote su cui si può stare. Sopra il pianterreno il pavimento riempie la cella in pianta: il piano di un tavolo no.
    /// </summary>
    private List<int> FloorsOf(int x, int z)
    {
        var filling = Filling(x, z).ToList();
        var tops = filling.Where(box => box.Y1 > Tolerance).Select(box => box.Y1);
        var shaft = _shafts.Contains((x, z)) ? _shaftBottoms.Select(Height) : [];
        return [.. (Filled(x + 0.5f, -0.5f, z + 0.5f) || shaft.Any() ? tops.Append(0f).Concat(shaft) : tops)
            .Where(top => !filling.Any(box => box.Y0 < top + Tolerance && box.Y1 > top + Tolerance)).Select(Quota).Distinct().Order()];
    }

    /// <summary>
    /// Le celle sotto una discesa (<see cref="PieceDef.Descent"/>): il rettangolo che le sue scatole e la sua scala coprono, e le
    /// quote a cui la scala arriva in fondo. Un buco qualsiasi non c'entra: solo il pezzo che dichiara di essere una discesa.
    /// </summary>
    private static (HashSet<(int X, int Z)> Cells, HashSet<int> Bottoms) ShaftCells(LevelPlan plan)
    {
        var cells = new HashSet<(int X, int Z)>();
        var bottoms = new HashSet<int>();
        foreach (var placed in plan.Pieces.Where(placed => placed.Piece.Descent))
        {
            var ramp = LevelPlanner.Turned(placed, placed.Piece.Ramp!);
            bottoms.Add(Quota(ramp.Y0));
            var boxes = placed.Piece.SolidBoxes.Select(numbers => LevelPlanner.Turned(placed, numbers)).Append(ramp).ToList();
            for (var x = (int)MathF.Floor(boxes.Min(box => box.X0) + Tolerance); x < MathF.Ceiling(boxes.Max(box => box.X1) - Tolerance); x++)
            {
                for (var z = (int)MathF.Floor(boxes.Min(box => box.Z0) + Tolerance); z < MathF.Ceiling(boxes.Max(box => box.Z1) - Tolerance); z++)
                {
                    cells.Add((x, z));
                }
            }
        }

        return (cells, bottoms);
    }

    private static LevelRamp PlanRampOf(PlacedPiece placed) => LevelPlanner.RampOf(placed);

    private static int Quota(float height) => (int)MathF.Round(height * Unit);

    private static float Height(int quota) => quota / (float)Unit;

    /// <summary>Se a quella quota c'è un pavimento su cui si può stare.</summary>
    private bool HasFloor(int x, int y, int z) => IsInside(x, z) && _floors[x, z].Contains(y);

    /// <summary>La quota del pavimento su cui si sta in uno strato; se non c'è, la base dello strato.</summary>
    private int FloorIn(int x, int layer, int z) =>
        (IsInside(x, z) ? _floors[x, z] : []).Where(y => y >= (layer - 1) * Unit && y < layer * Unit).DefaultIfEmpty((layer - 1) * Unit).Max();

    /// <summary>Se nel mezzo della cella, a quella quota, un corpo alto <paramref name="body"/> non ci sta. Ciò che si rompe non conta.</summary>
    private bool Solid(int x, int y, int z, float body) =>
        At(x, z).Any(box => box.Walk && !box.Breakable && box.Y0 < Height(y) + body && box.Y1 > Height(y) + Tolerance
            && x + 0.5f > box.X0 && x + 0.5f < box.X1 && z + 0.5f > box.Z0 && z + 0.5f < box.Z1);

    /// <summary>Se lì, a quella quota, c'è il cuneo di una scala.</summary>
    private bool InStairs(int x, int y, int z) =>
        _plan.Ramps.Any(ramp => ramp.Covers(x + 0.5f, z + 0.5f) && ramp.Y0 < Height(y) + _measures.StandHeight && ramp.HeightAt(x + 0.5f, z + 0.5f) > Height(y) + Tolerance);

    /// <summary>
    /// Se fra il mezzo di una cella e quello della vicina, al ginocchio di chi sta a <paramref name="y"/>, c'è qualcosa per
    /// tutta la larghezza di una persona: un parapetto sul filo, o un muro.
    /// </summary>
    private bool Barred((int X, int Z) cell, (int X, int Z) step, float y, bool camera)
    {
        var near = new[] { cell, (X: cell.X + step.X, Z: cell.Z + step.Z) }.Where(at => IsInside(at.X, at.Z)).SelectMany(at => At(at.X, at.Z))
            .Where(box => (box.Walk || (camera && box.Camera)) && !box.Breakable && box.Y0 < y + Knee + Tolerance && box.Y1 > y + Knee).ToList();
        return near.Count > 0 && new[] { -0.3f, 0f, 0.3f }.All(aside =>
        {
            var (x, z) = (cell.X + 0.5f + (step.Z * aside), cell.Z + 0.5f + (step.X * aside));
            return near.Any(box => box.X0 < Math.Max(x, x + step.X) + Tolerance && box.X1 > Math.Min(x, x + step.X) - Tolerance
                && box.Z0 < Math.Max(z, z + step.Z) + Tolerance && box.Z1 > Math.Min(z, z + step.Z) - Tolerance);
        });
    }

    /// <summary>
    /// Da quelle celle, dove si arriva a lato a lato e per le scale; non si esce da un'uscita. Al pianterreno, chi arriva al
    /// bordo o dove manca il pavimento è un problema; più su lo guarda <see cref="Ledges"/>.
    /// </summary>
    private (HashSet<(int X, int Y, int Z)> Cells, HashSet<LevelRamp> Stairs, SortedSet<(int X, int Y, int Z)> Open) Reached(
        IEnumerable<(int X, int Y, int Z)> seeds, Func<int, int, int, bool> free, bool rails, bool report)
    {
        var reached = new HashSet<(int X, int Y, int Z)>(seeds.Where(cell => IsFree(cell.X, cell.Y, cell.Z)));
        var queue = new Queue<(int X, int Y, int Z)>(reached);
        var climbed = new HashSet<LevelRamp>();
        var open = new SortedSet<(int X, int Y, int Z)>();
        while (queue.TryDequeue(out var cell))
        {
            foreach (var (side, stepX, stepZ) in Around)
            {
                var (x, z) = (cell.X + stepX, cell.Z + stepZ);
                if (IsExit(cell, side) || (rails && Barred((cell.X, cell.Z), (stepX, stepZ), Height(cell.Y), false)))
                {
                    continue;
                }

                if (StairsAt(x, Height(cell.Y), z, side) is { } ramp)
                {
                    Climb(ramp);
                }
                else if (IsFree(x, cell.Y, z))
                {
                    Arrive((x, cell.Y, z));
                }
                else if (cell.Y == 0 && !HasFloor(x, 0, z) && !Filling(x, z).Any(box => box.Y0 < Tolerance && box.Y1 > Knee) && (!IsInside(x, z) || free(x, 0, z)))
                {
                    open.Add(cell);
                }
            }
        }

        if (report)
        {
            Report(LevelRuleCodes.OpenEdge, open);
        }

        return (reached, climbed, open);

        bool IsFree(int x, int y, int z) => HasFloor(x, y, z) && free(x, y, z) && !InStairs(x, y, z);

        void Arrive((int X, int Y, int Z) cell)
        {
            if (reached.Add(cell))
            {
                queue.Enqueue(cell);
            }
        }

        // Da una scala si arriva ai suoi due capi, o a un'altra scala che comincia lì.
        void Climb(LevelRamp ramp)
        {
            if (!climbed.Add(ramp))
            {
                return;
            }

            foreach (var (x, y, z, side) in Ends(ramp))
            {
                if (StairsAt(x, y, z, side) is { } other)
                {
                    Climb(other);
                }
                else if (IsFree(x, Quota(y), z))
                {
                    Arrive((x, Quota(y), z));
                }
            }
        }
    }

    private bool IsExit((int X, int Y, int Z) cell, LevelSide side) => _doors.TryGetValue(cell, out var door) && door == side;

    private static LevelSide Opposite(LevelSide side) => QuarterTurn.Side(side, 2);

    /// <summary>La scala che comincia in quella cella, dal basso o dall'alto, per chi ci entra andando da quella parte.</summary>
    private LevelRamp? StairsAt(int x, float y, int z, LevelSide side)
    {
        foreach (var ramp in _plan.Ramps)
        {
            if (ramp.Walk && ramp.Covers(x + 0.5f, z + 0.5f)
                && ((side == ramp.Up && MathF.Abs(ramp.Y0 - y) < Tolerance) || (side == Opposite(ramp.Up) && MathF.Abs(ramp.Y1 - y) < Tolerance)))
            {
                return ramp;
            }
        }

        return null;
    }

    private static IEnumerable<(int X, int Z)> CellsOf(LevelRamp ramp) =>
        from x in Enumerable.Range((int)MathF.Floor(ramp.X0), (int)MathF.Ceiling(ramp.X1) - (int)MathF.Floor(ramp.X0))
        from z in Enumerable.Range((int)MathF.Floor(ramp.Z0), (int)MathF.Ceiling(ramp.Z1) - (int)MathF.Floor(ramp.Z0))
        where ramp.Covers(x + 0.5f, z + 0.5f)
        select (x, z);

    /// <summary>Le celle in cui si arriva in cima e in fondo, con la quota e il verso.</summary>
    private static IEnumerable<(int X, float Y, int Z, LevelSide Side)> Ends(LevelRamp ramp) =>
        from side in new[] { ramp.Up, Opposite(ramp.Up) }
        let step = Around[(int)side]
        from cell in CellsOf(ramp)
        where !ramp.Covers(cell.X + step.X + 0.5f, cell.Z + step.Z + 0.5f)
        select (cell.X + step.X, side == ramp.Up ? ramp.Y1 : ramp.Y0, cell.Z + step.Z, side);

    // ---------------------------------------------------------------- scale e soppalchi

    /// <summary>Sopra il pianterreno, dove il pavimento finisce c'è un parapetto; e così sul fianco di una scala.</summary>
    private void Ledges(HashSet<(int X, int Y, int Z)> walked, HashSet<LevelRamp> climbed)
    {
        var floors = from cell in walked
                     where cell.Y > 0
                     from step in Around
                     where !IsExit(cell, step.Side) && !HasFloor(cell.X + step.X, cell.Y, cell.Z + step.Z)
                         && StairsAt(cell.X + step.X, Height(cell.Y), cell.Z + step.Z, step.Side) is null
                         && !Barred((cell.X, cell.Z), (step.X, step.Z), Height(cell.Y), false)
                     select cell;
        var sides = from ramp in climbed
                    from cell in CellsOf(ramp)
                    let height = ramp.HeightAt(cell.X + 0.5f, cell.Z + 0.5f)
                    from step in Around
                    where step.Side != ramp.Up && step.Side != Opposite(ramp.Up)
                        && height - GroundBelow(cell.X + step.X, height, cell.Z + step.Z) > _measures.Drop
                        && !Barred(cell, (step.X, step.Z), height, true)
                    select (cell.X, Quota(height), cell.Z);
        Report(LevelRuleCodes.OpenLedge, floors.Concat(sides));
    }

    /// <summary>Dove si finisce cadendo da quell'altezza: un pavimento o una scala.</summary>
    private float GroundBelow(int x, float height, int z)
    {
        var floors = (IsInside(x, z) ? _floors[x, z] : []).Select(Height).Where(y => y <= height + Tolerance);
        var stairs = _plan.Ramps.Where(ramp => ramp.Covers(x + 0.5f, z + 0.5f)).Select(ramp => ramp.HeightAt(x + 0.5f, z + 0.5f)).Where(y => y <= height + Tolerance);
        return floors.Concat(stairs).DefaultIfEmpty(float.NegativeInfinity).Max();
    }

    // Una discesa (PieceDef.Descent) è una scala voluta fra pareti: la pendenza e il pianerottolo in fondo al pozzo non si contano.
    private void Stairs(HashSet<(int X, int Y, int Z)> walked, HashSet<LevelRamp> climbed)
    {
        Report(LevelRuleCodes.Stairs, from ramp in climbed where !IsGood(ramp) select ((int)ramp.X0, Quota(ramp.Y0), (int)ramp.Z0));

        bool IsGood(LevelRamp ramp) =>
            ramp.Width >= _measures.StairWidth - Tolerance
            && (_descents.Contains(ramp) || ramp.Y1 - ramp.Y0 <= (_measures.StairSlope * ramp.Length) + Tolerance)
            && Ends(ramp).All(end => StairsAt(end.X, end.Y, end.Z, end.Side) is not null || (_descents.Contains(ramp) && end.Y < -Tolerance) || IsFlat(end.X, Quota(end.Y), end.Z, Around[(int)end.Side]))
            && !CellsOf(ramp).Any(cell => IsLow(ramp, cell.X, cell.Z));

        bool IsFlat(int x, int y, int z, (LevelSide Side, int X, int Z) step) =>
            Enumerable.Range(0, _measures.StairLanding).All(far => walked.Contains((x + (step.X * far), y, z + (step.Z * far))));

        bool IsLow(LevelRamp ramp, int cellX, int cellZ)
        {
            var (x, z) = (cellX + 0.5f, cellZ + 0.5f);
            var height = ramp.HeightAt(x, z);
            return At(cellX, cellZ).Any(box => (box.Walk || box.Camera) && box.Y1 > height + Tolerance && box.Y0 < height + _measures.StairHeadroom
                && x > box.X0 && x < box.X1 && z > box.Z0 && z < box.Z1);
        }
    }

    // ---------------------------------------------------------------- al chiuso

    private void Indoors(HashSet<(int X, int Y, int Z)> inside, HashSet<LevelRamp> climbed)
    {
        // L'aria sopra ogni cella, dal pavimento al soffitto; sopra una scala c'è la stessa, e si guarda dalla sua base.
        var stairs = climbed.SelectMany(ramp => CellsOf(ramp).Select(cell => (cell.X, Y: Quota(ramp.Y0), cell.Z)));
        var ceilings = inside.Union(stairs).ToDictionary(cell => cell, cell => Closing(cell.X, cell.Z)
            .Where(box => box.Y0 >= Height(cell.Y) - Tolerance).Select(box => (float?)box.Y0).FirstOrDefault());
        Report(LevelRuleCodes.NoCeiling, ceilings.Where(pair => pair.Value is null).Select(pair => pair.Key));

        // Di lato all'aria, a ogni altezza, c'è un muro o altra aria dell'interno.
        var air = ceilings.Where(pair => pair.Value is not null).ToLookup(pair => (pair.Key.X, pair.Key.Z), pair => (From: Height(pair.Key.Y), To: pair.Value!.Value));
        Report(LevelRuleCodes.Gap, from column in air
                                   from span in column
                                   from step in Around
                                   where !IsExit((column.Key.X, Quota(span.From), column.Key.Z), step.Side)
                                       && !(span.From < -Tolerance && _shafts.Contains((column.Key.X, column.Key.Z)))
                                   let next = (X: column.Key.X + step.X, Z: column.Key.Z + step.Z)
                                   let gap = FirstGap(span.From, span.To, Closing(next.X, next.Z).Select(box => (box.Y0, box.Y1)).Concat(air[next]))
                                   where gap is not null
                                   select (next.X, Quota(gap!.Value), next.Z));

        // Un cunicolo (SNZ-249): una parte stretta con sopra l'altezza di chi si abbassa e non quella di chi sta in piedi. Non è una porta
        // bassa né un passaggio stretto, ma ci si deve arrivare accovacciati: lo guardano i marcatori.
        var wide = Squares(inside, _measures.Corridor);
        bool IsTunnel((int X, int Y, int Z) cell) => !wide.Contains(cell) && ceilings[cell] - Height(cell.Y) is var headroom
            && headroom >= _measures.CrouchHeight - Tolerance && headroom < _measures.StandHeight - Tolerance;
        Report(LevelRuleCodes.LowCeiling, inside.Where(cell => !IsTunnel(cell) && ceilings[cell] - Height(cell.Y) < -Tolerance
            + (!wide.Contains(cell) ? _measures.DoorHeight : cell.Y > 0 ? _measures.UpperCeiling : _measures.Ceiling)));

        // Davanti a una scala basta la larghezza della scala.
        var landings = (from ramp in climbed
                        from end in Ends(ramp)
                        from far in Enumerable.Range(0, _measures.NicheDepth)
                        let step = Around[(int)end.Side]
                        select (end.X + (step.X * far), Quota(end.Y), end.Z + (step.Z * far))).ToHashSet();
        var narrow = inside.Where(cell => !wide.Contains(cell) && !IsTunnel(cell) && !IsDoorway(cell)).ToHashSet();
        var closed = _plan.Level.Kind == LevelKind.Building ? DeadEnds(inside, narrow) : [];
        Report(LevelRuleCodes.Narrow, narrow.Where(cell => !landings.Contains(cell) && !IsNiche(cell)));

        if (_plan.RoomType is { } type && _plan.Level.Kind.IsDungeonRoom())
        {
            RoomSides(inside, type);
        }
        else if (Squares(inside, _measures.RoomSide).Count == 0)
        {
            _problems.Add(new Error(LevelRuleCodes.SmallRoom, $"{_measures.RoomSide} × {_measures.RoomSide}"));
        }

        // In un edificio: un angolo da cui non si passa e, andando dritti, entro pochi metri c'è una parte larga.
        bool IsNiche((int X, int Y, int Z) cell) => closed.Contains(cell) && Around.Any(step =>
        {
            var line = Enumerable.Range(1, _measures.NicheDepth).Select(far => (cell.X + (step.X * far), cell.Y, cell.Z + (step.Z * far))).TakeWhile(inside.Contains);
            return line.Any(wide.Contains);
        });

        // Nel vano di una porta: da una parte larga all'altra, o all'uscita, al più 2 m; e almeno 2 m di lato.
        bool IsDoorway((int X, int Y, int Z) cell) =>
            (Through(cell, LevelSide.West, LevelSide.East) <= _measures.DoorDepth && Across(cell, 0, 1) >= _measures.DoorWidth)
            || (Through(cell, LevelSide.North, LevelSide.South) <= _measures.DoorDepth && Across(cell, 1, 0) >= _measures.DoorWidth);

        // Quante celle strette di fila portano da questa a una parte larga, o fuori dalla porta, da tutti e due i lati.
        int Through((int X, int Y, int Z) cell, LevelSide one, LevelSide other)
        {
            var count = 1;
            foreach (var side in new[] { one, other })
            {
                var (_, x, z) = Around[(int)side];
                var at = cell;
                while (!IsExit(at, side))
                {
                    at = (at.X + x, at.Y, at.Z + z);
                    if (wide.Contains(at))
                    {
                        break;
                    }

                    if (!inside.Contains(at))
                    {
                        return int.MaxValue;
                    }

                    count++;
                }
            }

            return count;
        }

        int Across((int X, int Y, int Z) cell, int x, int z)
        {
            var count = 1;
            for (var step = 1; inside.Contains((cell.X + (x * step), cell.Y, cell.Z + (z * step))); step++)
            {
                count++;
            }

            for (var step = 1; inside.Contains((cell.X - (x * step), cell.Y, cell.Z - (z * step))); step++)
            {
                count++;
            }

            return count;
        }
    }

    /// <summary>
    /// Le celle strette da cui non si passa: il gruppo in cui stanno si apre da un lato solo. Si apre dove tocca celle che non
    /// sono strette, e quelle che si toccano fra loro, anche di spigolo, sono la stessa apertura.
    /// </summary>
    private HashSet<(int X, int Y, int Z)> DeadEnds(HashSet<(int X, int Y, int Z)> inside, HashSet<(int X, int Y, int Z)> narrow)
    {
        var closed = new HashSet<(int X, int Y, int Z)>();
        var left = new HashSet<(int X, int Y, int Z)>(narrow);
        while (left.Count > 0)
        {
            var group = Group(left, Sides);
            var mouths = group.SelectMany(Sides).Where(next => inside.Contains(next) && !narrow.Contains(next)).ToHashSet();
            var leaves = group.Any(cell => Around.Any(step => IsExit(cell, step.Side)));
            if (!leaves && mouths.Count > 0)
            {
                Group(mouths, cell => from x in Enumerable.Range(-1, 3) from z in Enumerable.Range(-1, 3) select (cell.X + x, cell.Y, cell.Z + z));
                if (mouths.Count == 0)
                {
                    closed.UnionWith(group);
                }
            }
        }

        return closed;

        static IEnumerable<(int X, int Y, int Z)> Sides((int X, int Y, int Z) cell) => Around.Select(step => (cell.X + step.X, cell.Y, cell.Z + step.Z));

        // Toglie da quelle celle la prima e tutte quelle che le sono legate, e le restituisce.
        static List<(int X, int Y, int Z)> Group(HashSet<(int X, int Y, int Z)> cells, Func<(int X, int Y, int Z), IEnumerable<(int X, int Y, int Z)>> near)
        {
            var first = cells.First();
            cells.Remove(first);
            var group = new List<(int X, int Y, int Z)> { first };
            for (var at = 0; at < group.Count; at++)
            {
                group.AddRange(near(group[at]).Where(cells.Remove));
            }

            return group;
        }
    }

    /// <summary>La prima altezza, fra due, che nessuno dei tratti copre.</summary>
    private static float? FirstGap(float from, float to, IEnumerable<(float From, float To)> spans)
    {
        foreach (var span in spans.OrderBy(span => span.From))
        {
            if (span.From > from + Tolerance)
            {
                break;
            }

            from = Math.Max(from, span.To);
        }

        return from < to - Tolerance ? from : null;
    }

    /// <summary>
    /// Il lato di una stanza del dungeon è quello del quadrato libero più grande che ci sta (SNZ-168): sta fra il minimo e il massimo della
    /// sua tipologia. Ciò che resta fuori dai quadrati del lato minimo sono corridoi, larghi al più quanto lei dice.
    /// </summary>
    private void RoomSides(HashSet<(int X, int Y, int Z)> inside, RoomTypeDef type)
    {
        var side = LargestSquare(inside);
        if (side < type.SideMin || side > type.SideMax)
        {
            _problems.Add(new Error(side < type.SideMin ? LevelRuleCodes.SmallRoom : LevelRuleCodes.LargeRoom,
                $"{_plan.Level.File} · {type.Id} · lato {side} m · atteso {type.SideMin}-{type.SideMax} m"));
        }

        // Una stanza troppo piccola sarebbe tutta corridoio: basta dirlo una volta.
        var corridors = side < type.SideMin ? [] : inside.Except(Squares(inside, type.SideMin)).ToHashSet();
        if (LargestSquare(corridors) is var width && width > type.CorridorMax)
        {
            _problems.Add(new Error(LevelRuleCodes.WideCorridor, $"{_plan.Level.File} · {type.Id} · corridoio {width} m · atteso {type.CorridorMin}-{type.CorridorMax} m"));
        }
    }

    /// <summary>Il lato del quadrato più grande tutto fatto di celle date, alla stessa quota.</summary>
    private static int LargestSquare(HashSet<(int X, int Y, int Z)> cells)
    {
        // Per ogni cella, il quadrato più grande che ha lì l'angolo a nord-ovest: uno più del più piccolo dei tre accanto, a est e a sud.
        var sides = new Dictionary<(int X, int Y, int Z), int>();
        var largest = 0;
        foreach (var cell in cells.OrderByDescending(cell => cell.X + cell.Z))
        {
            var side = 1 + Math.Min(sides.GetValueOrDefault((cell.X + 1, cell.Y, cell.Z)), Math.Min(sides.GetValueOrDefault((cell.X, cell.Y, cell.Z + 1)), sides.GetValueOrDefault((cell.X + 1, cell.Y, cell.Z + 1))));
            sides[cell] = side;
            largest = Math.Max(largest, side);
        }

        return largest;
    }

    /// <summary>Le celle che stanno in almeno un quadrato di quel lato tutto fatto di celle date.</summary>
    private static HashSet<(int X, int Y, int Z)> Squares(HashSet<(int X, int Y, int Z)> cells, int side)
    {
        var covered = new HashSet<(int X, int Y, int Z)>();
        foreach (var (x, y, z) in cells)
        {
            var square = from i in Enumerable.Range(0, side) from k in Enumerable.Range(0, side) select (x + i, y, z + k);
            if (square.All(cells.Contains))
            {
                covered.UnionWith(square);
            }
        }

        return covered;
    }

    private void Exits(bool building)
    {
        foreach (var exit in _plan.Level.Markers.Where(marker => marker.Kind == LevelMarkerKind.Exit))
        {
            var onItsSide = exit.Side switch
            {
                LevelSide.North => exit.Z == 0,
                LevelSide.West => exit.X == 0,
                LevelSide.South => exit.Z == _depth - 1,
                _ => exit.X == _width - 1,
            };

            // La porta di un edificio può stare sotto una gronda, dentro la pianta.
            if ((!onItsSide && !building) || exit.Width < _measures.DoorWidth || !IsOpenDoor(exit))
            {
                Report(LevelRuleCodes.Door, exit.Cells.Select(cell => (cell.X, FloorIn(cell.X, exit.Layer, cell.Z), cell.Z)));
            }
        }
    }

    /// <summary>
    /// Le porte degli edifici che il luogo contiene, a ogni quota (SNZ-143): ciò che il luogo mette attorno a un edificio non le chiude.
    /// Le misure le guarda il controllo dell'edificio, da solo.
    /// </summary>
    private void BuildingDoors()
    {
        foreach (var exit in _plan.Markers.Where(marker => marker.Kind == LevelMarkerKind.Exit).Except(_plan.Level.Markers))
        {
            if (!IsOpenDoor(exit))
            {
                Report(LevelRuleCodes.Door, exit.Cells.Select(cell => (cell.X, FloorIn(cell.X, exit.Layer, cell.Z), cell.Z)));
            }
        }
    }

    /// <summary>Se nelle celle di un'uscita c'è il pavimento, e sopra resta libera l'altezza di una porta.</summary>
    private bool IsOpenDoor(LevelMarker exit) =>
        exit.Cells.All(cell => FloorIn(cell.X, exit.Layer, cell.Z) is var y && HasFloor(cell.X, y, cell.Z)
            && !Filling(cell.X, cell.Z).Any(box => box.Y1 > Height(y) + Tolerance && box.Y0 < Height(y) + _measures.DoorHeight - Tolerance));

    // ---------------------------------------------------------------- all'aperto

    /// <summary>
    /// Il bordo nasconde ciò che c'è oltre: da dove si arriva, fra le cose alte abbastanza, non c'è un passaggio fino al bordo. Alte
    /// abbastanza vuol dire dal metro <paramref name="from"/> in su: da terra, o da un terrapieno sotto il cielo.
    /// </summary>
    private void Outdoors(HashSet<(int X, int Z)> walked, int from)
    {
        var crowns = _plan.Pieces.Where(placed => placed.Piece.Hides > 0).ToList();
        var seen = new HashSet<(int X, int Z)>(walked);
        var queue = new Queue<(int X, int Z)>(walked);
        var open = new SortedSet<(int, int, int)>();
        while (queue.TryDequeue(out var cell))
        {
            foreach (var step in Around.Where(step => !IsExit((cell.X, 0, cell.Z), step.Side)))
            {
                var next = (X: cell.X + step.X, Z: cell.Z + step.Z);
                if (!IsInside(next.X, next.Z))
                {
                    open.Add((cell.X, 0, cell.Z));
                }
                else if (!IsHigh(next.X + 0.5f, next.Z + 0.5f) && seen.Add(next))
                {
                    queue.Enqueue(next);
                }
            }
        }

        Report(LevelRuleCodes.LowEdge, open);

        bool IsHigh(float x, float z) => Enumerable.Range(from, _measures.EdgeHeight).All(y => Hidden(x, y + 0.5f, z))
            || crowns.Any(crown => ((crown.X - x) * (crown.X - x)) + ((crown.Z - z) * (crown.Z - z)) <= crown.Piece.Hides * crown.Piece.Hides * crown.Scale * crown.Scale);
    }

    /// <summary>Se sopra quella cella, dalla sua quota in su, non c'è niente che la copra: è sotto il cielo.</summary>
    private bool IsOpenAbove((int X, int Y, int Z) cell) =>
        !At(cell.X, cell.Z).Any(box => box.Camera && box.Y0 >= Height(cell.Y) - Tolerance
            && cell.X + 0.5f > box.X0 && cell.X + 0.5f < box.X1 && cell.Z + 0.5f > box.Z0 && cell.Z + 0.5f < box.Z1);

    // ---------------------------------------------------------------- marcatori

    private void Markers(HashSet<(int X, int Y, int Z)> walked)
    {
        foreach (var marker in _plan.Markers.Where(marker => marker.Kind != LevelMarkerKind.Light))
        {
            // Un baule o un nodo occupano la loro cella: basta arrivarci accanto.
            var near = marker.Cells.SelectMany(cell => Around.Select(step => (X: cell.X + step.X, Z: cell.Z + step.Z)).Append(cell))
                .Select(cell => (cell.X, FloorIn(cell.X, marker.Layer, cell.Z), cell.Z));
            if (!near.Any(walked.Contains))
            {
                _problems.Add(new Error(LevelRuleCodes.Unreachable, $"{marker.Kind} {marker.X} {marker.Layer} {marker.Z}"));
            }
        }
    }

    private void Report(string code, IEnumerable<(int X, int Y, int Z)> cells)
    {
        const int Named = 8;
        var found = cells.Distinct().Order().ToList();
        if (found.Count > 0)
        {
            _problems.Add(new Error(code, $"x y z: {string.Join(", ", found.Take(Named).Select(cell => FormattableString.Invariant($"{cell.X} {Height(cell.Y)} {cell.Z}")))}{(found.Count > Named ? $" (+{found.Count - Named})" : string.Empty)}"));
        }
    }
}
