using Sanzen.Core.Common;

namespace Sanzen.Core.Levels;

/// <summary>
/// Il controllo dei luoghi (ARCHITETTURA §7.5): al chiuso soffitti, muri senza buchi, corridoi, stanze e porte; all'aperto
/// bordi che non si passano e che nascondono ciò che c'è oltre; dappertutto, marcatori in cui si arriva. Lavora su ciò che
/// ferma davvero (<see cref="LevelPlan.Boxes"/>), edifici compresi. Lo chiamano le prove, non il gioco.
/// </summary>
public sealed class LevelCheck
{
    private const int Corridor = 4;
    private const int DoorWidth = 2;
    private const int DoorHeight = 3;
    private const int DoorDepth = 2;
    private const int RoomSide = 8;
    private const int BossRoomSide = 16;
    private const int CeilingHeight = 4;
    private const int BossCeilingHeight = 6;
    private const int EdgeHeight = 4;

    private static readonly (LevelSide Side, int X, int Z)[] Around = [(LevelSide.North, 0, -1), (LevelSide.West, -1, 0), (LevelSide.South, 0, 1), (LevelSide.East, 1, 0)];

    private readonly LevelPlan _plan;
    private readonly int _width;
    private readonly int _depth;
    private readonly List<LevelBox>[,] _boxes;
    private readonly Dictionary<(int X, int Z), LevelSide> _doors = [];
    private readonly List<Error> _problems = [];

    private LevelCheck(LevelPlan plan)
    {
        _plan = plan;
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

        // Solo le uscite del luogo: quelle degli edifici che contiene sono porte fra due sue parti.
        foreach (var exit in plan.Level.Markers.Where(marker => marker.Kind == LevelMarkerKind.Exit))
        {
            foreach (var cell in exit.Cells)
            {
                _doors[cell] = exit.Side!.Value;
            }
        }
    }

    /// <summary>I problemi del luogo, col codice di <see cref="LevelRuleCodes"/> e le celle; nessuno se è a posto.</summary>
    public static IReadOnlyList<Error> Check(LevelPlan plan)
    {
        ArgumentNullException.ThrowIfNull(plan);
        var check = new LevelCheck(plan);
        check.Run();
        return check._problems;
    }

    private void Run()
    {
        var building = _plan.Level.Kind == LevelKind.Building;
        var seeds = _plan.Level.Markers.Where(marker => marker.Kind is LevelMarkerKind.Start or LevelMarkerKind.Exit or LevelMarkerKind.Portal)
            .SelectMany(marker => marker.Cells).Distinct().ToList();
        if (seeds.Count == 0)
        {
            // Un edificio senza porta è solo da vedere: una bottega col banco sulla strada.
            if (!building)
            {
                _problems.Add(new Error(LevelRuleCodes.NoStart, "inizio | uscita | portale"));
            }

            return;
        }

        Exits(building);
        if (building || _plan.Level.Indoor)
        {
            Indoors(Reached(seeds, (x, z) => !Full(x, 0, z)));
        }

        var walked = Reached(seeds, (x, z) => !Solid(x, z));
        if (!building && !_plan.Level.Indoor)
        {
            Outdoors(walked);
        }

        Markers(walked);
    }

    // ---------------------------------------------------------------- che cosa c'è in una colonna

    private IEnumerable<LevelBox> At(int x, int z) => _boxes[x, z] ?? [];

    private bool IsInside(int x, int z) => x >= 0 && z >= 0 && x < _width && z < _depth;

    /// <summary>Se un punto sta dentro qualcosa che ferma la camera.</summary>
    private bool Hidden(float x, float y, float z) => At((int)x, (int)z).Any(box => box.Camera && box.Contains(x, y, z));

    /// <summary>Se la cella, alta da <paramref name="y"/> a un metro più su, è piena.</summary>
    private bool Full(int x, int y, int z) => IsInside(x, z) && At(x, z).Any(box => box.Camera && box.X0 <= x + 0.01f && box.X1 >= x + 0.99f
        && box.Y0 <= y + 0.01f && box.Y1 >= y + 0.99f && box.Z0 <= z + 0.01f && box.Z1 >= z + 0.99f);

    private bool HasFloor(int x, int z) => IsInside(x, z) && Hidden(x + 0.5f, -0.5f, z + 0.5f);

    /// <summary>Se nel mezzo della cella non ci si sta in piedi. Ciò che si rompe non conta.</summary>
    private bool Solid(int x, int z) =>
        At(x, z).Any(box => box.Walk && !box.Breakable && box.Y0 < 1.8f && box.Y1 > 0f && x + 0.5f > box.X0 && x + 0.5f < box.X1 && z + 0.5f > box.Z0 && z + 0.5f < box.Z1);

    /// <summary>Da quelle celle, dove si arriva a lato a lato; non si esce da un'uscita. Chi arriva al bordo o dove manca il pavimento è un problema.</summary>
    private HashSet<(int X, int Z)> Reached(IEnumerable<(int X, int Z)> seeds, Func<int, int, bool> free)
    {
        var reached = new HashSet<(int X, int Z)>(seeds.Where(cell => HasFloor(cell.X, cell.Z) && free(cell.X, cell.Z)));
        var queue = new Queue<(int X, int Z)>(reached);
        var open = new SortedSet<(int, int)>();
        while (queue.TryDequeue(out var cell))
        {
            foreach (var next in Beside(cell))
            {
                if (!HasFloor(next.X, next.Z))
                {
                    if (!IsInside(next.X, next.Z) || free(next.X, next.Z))
                    {
                        open.Add(cell);
                    }
                }
                else if (free(next.X, next.Z) && reached.Add(next))
                {
                    queue.Enqueue(next);
                }
            }
        }

        Report(LevelRuleCodes.OpenEdge, open);
        return reached;
    }

    /// <summary>Le celle accanto, senza quella oltre la porta se questa è la cella di un'uscita.</summary>
    private IEnumerable<(int X, int Z)> Beside((int X, int Z) cell) =>
        from step in Around
        where !(_doors.TryGetValue(cell, out var door) && door == step.Side)
        select (cell.X + step.X, cell.Z + step.Z);

    // ---------------------------------------------------------------- al chiuso

    private void Indoors(HashSet<(int X, int Z)> inside)
    {
        var top = _plan.Boxes.Count == 0 ? 0 : (int)MathF.Ceiling(_plan.Boxes.Max(box => box.Y1));
        var ceilings = inside.ToDictionary(cell => cell, cell => Enumerable.Range(0, top).FirstOrDefault(y => Full(cell.X, y, cell.Z), -1));
        Report(LevelRuleCodes.NoCeiling, inside.Where(cell => ceilings[cell] < 0));

        // Di lato, da terra al soffitto, c'è un muro o un'altra cella dell'interno.
        Report(LevelRuleCodes.Gap, from cell in inside
                                   from next in Beside(cell)
                                   where Enumerable.Range(0, Math.Max(0, ceilings[cell])).Any(y => !Full(next.X, y, next.Z) && !(ceilings.TryGetValue(next, out var other) && y < other))
                                   select next);

        var wide = Squares(inside, Corridor);
        var lowest = _plan.Level.Kind == LevelKind.BossRoom ? BossCeilingHeight : CeilingHeight;
        Report(LevelRuleCodes.LowCeiling, inside.Where(cell => ceilings[cell] >= 0 && ceilings[cell] < (wide.Contains(cell) ? lowest : DoorHeight)));
        Report(LevelRuleCodes.Narrow, inside.Where(cell => !wide.Contains(cell) && !IsDoorway(cell)));

        var side = _plan.Level.Kind == LevelKind.BossRoom ? BossRoomSide : RoomSide;
        if (Squares(inside, side).Count == 0)
        {
            _problems.Add(new Error(LevelRuleCodes.SmallRoom, $"{side} × {side}"));
        }

        // Nel vano di una porta: da una parte larga all'altra, o all'uscita, al più 2 m; e almeno 2 m di lato.
        bool IsDoorway((int X, int Z) cell) =>
            (Through(cell, LevelSide.West, LevelSide.East) <= DoorDepth && Across(cell, 0, 1) >= DoorWidth)
            || (Through(cell, LevelSide.North, LevelSide.South) <= DoorDepth && Across(cell, 1, 0) >= DoorWidth);

        // Quante celle strette di fila portano da questa a una parte larga, o fuori dalla porta, da tutti e due i lati.
        int Through((int X, int Z) cell, LevelSide one, LevelSide other)
        {
            var count = 1;
            foreach (var side in new[] { one, other })
            {
                var (_, x, z) = Around[(int)side];
                var at = cell;
                while (!(_doors.TryGetValue(at, out var door) && door == side))
                {
                    at = (at.X + x, at.Z + z);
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

        int Across((int X, int Z) cell, int x, int z)
        {
            var count = 1;
            for (var step = 1; inside.Contains((cell.X + (x * step), cell.Z + (z * step))); step++)
            {
                count++;
            }

            for (var step = 1; inside.Contains((cell.X - (x * step), cell.Z - (z * step))); step++)
            {
                count++;
            }

            return count;
        }
    }

    /// <summary>Le celle che stanno in almeno un quadrato di quel lato tutto fatto di celle date.</summary>
    private static HashSet<(int X, int Z)> Squares(HashSet<(int X, int Z)> cells, int side)
    {
        var covered = new HashSet<(int X, int Z)>();
        foreach (var (x, z) in cells)
        {
            var square = from i in Enumerable.Range(0, side) from k in Enumerable.Range(0, side) select (x + i, z + k);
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
            var free = exit.Cells.All(cell => HasFloor(cell.X, cell.Z) && Enumerable.Range(0, DoorHeight).All(y => !Full(cell.X, y, cell.Z)));
            if ((!onItsSide && !building) || exit.Width < DoorWidth || !free)
            {
                Report(LevelRuleCodes.Door, exit.Cells);
            }
        }
    }

    // ---------------------------------------------------------------- all'aperto

    /// <summary>Il bordo nasconde ciò che c'è oltre: da dove si arriva, fra le cose alte 4 m, non c'è un passaggio fino al bordo.</summary>
    private void Outdoors(HashSet<(int X, int Z)> walked)
    {
        var crowns = _plan.Pieces.Where(placed => placed.Piece.Hides > 0).ToList();
        var seen = new HashSet<(int X, int Z)>(walked);
        var queue = new Queue<(int X, int Z)>(walked);
        var open = new SortedSet<(int, int)>();
        while (queue.TryDequeue(out var cell))
        {
            foreach (var next in Beside(cell))
            {
                if (!IsInside(next.X, next.Z))
                {
                    open.Add(cell);
                }
                else if (!IsHigh(next.X + 0.5f, next.Z + 0.5f) && seen.Add(next))
                {
                    queue.Enqueue(next);
                }
            }
        }

        Report(LevelRuleCodes.LowEdge, open);

        bool IsHigh(float x, float z) => Enumerable.Range(0, EdgeHeight).All(y => Hidden(x, y + 0.5f, z))
            || crowns.Any(crown => ((crown.X - x) * (crown.X - x)) + ((crown.Z - z) * (crown.Z - z)) <= crown.Piece.Hides * crown.Piece.Hides * crown.Scale * crown.Scale);
    }

    // ---------------------------------------------------------------- marcatori

    private void Markers(HashSet<(int X, int Z)> walked)
    {
        foreach (var marker in _plan.Markers.Where(marker => marker.Kind != LevelMarkerKind.Light))
        {
            // Un baule o un nodo occupano la loro cella: basta arrivarci accanto.
            var near = marker.Cells.SelectMany(cell => Around.Select(step => (cell.X + step.X, cell.Z + step.Z)).Append(cell));
            if (marker.Layer != 1 || !near.Any(walked.Contains))
            {
                _problems.Add(new Error(LevelRuleCodes.Unreachable, $"{marker.Kind} {marker.X} {marker.Layer} {marker.Z}"));
            }
        }
    }

    private void Report(string code, IEnumerable<(int X, int Z)> cells)
    {
        const int Named = 8;
        var found = cells.Distinct().Order().ToList();
        if (found.Count > 0)
        {
            _problems.Add(new Error(code, $"x z: {string.Join(", ", found.Take(Named).Select(cell => $"{cell.X} {cell.Z}"))}{(found.Count > Named ? $" (+{found.Count - Named})" : string.Empty)}"));
        }
    }
}
