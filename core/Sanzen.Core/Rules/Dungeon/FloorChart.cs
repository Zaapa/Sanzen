namespace Sanzen.Core.Rules.Dungeon;

/// <summary>Come si disegna una zona della mappa del piano (SNZ-243).</summary>
public enum ChartAreaKind
{
    /// <summary>Una stanza: l'ingresso, il passaggio, il boss, il premio, e la parte di una zona segreta che si vede dall'uscita.</summary>
    Room,

    /// <summary>Un corridoio, o un raccordo fra due pezzi.</summary>
    Corridor,

    /// <summary>La parte nascosta di una zona segreta, oltre la sua fenditura.</summary>
    Secret,
}

/// <summary>Che cosa segna la mappa in un punto (SNZ-243).</summary>
public enum ChartMarkKind
{
    /// <summary>L'ingresso del piano: dove si arriva.</summary>
    Entrance,

    /// <summary>La discesa al piano dopo.</summary>
    Descent,
}

/// <summary>Una zona della mappa: si scrive tutta insieme, la prima volta che qualcuno del gruppo ci entra.</summary>
/// <param name="Id">Il suo numero nel piano: lo stesso su ogni PC, perché il piano nasce dal seme.</param>
/// <param name="Kind">Come si disegna.</param>
/// <param name="Cells">Le celle del pavimento, dall'angolo del piano.</param>
public sealed record ChartArea(int Id, ChartAreaKind Kind, IReadOnlyList<(int X, int Z)> Cells);

/// <summary>
/// Ciò che si disegna della mappa di un piano (SNZ-243): solo le zone scritte. Le celle col loro tipo; i muri, cioè i lati di una cella scritta
/// verso una cella senza pavimento o verso una zona segreta non ancora trovata, che si disegna come la roccia (verso il pavimento di un'altra zona
/// ancora da scrivere il lato resta aperto: di là non si sa); i segni delle zone scritte; e il rettangolo che le contiene, in celle (<c>MaxX</c> e <c>MaxZ</c> compresi), vuoto (<c>MinX &gt; MaxX</c>) se niente è scritto.
/// </summary>
public sealed record ChartView(
    IReadOnlyList<(int X, int Z, ChartAreaKind Kind)> Cells,
    IReadOnlyList<(int X, int Z, RoomSide Side)> Walls,
    IReadOnlyList<ChartMark> Marks,
    (int MinX, int MinZ, int MaxX, int MaxZ) Bounds)
{
    /// <summary>Se non c'è niente da disegnare.</summary>
    public bool IsEmpty => Cells.Count == 0;
}

/// <summary>Un segno della mappa, in una cella della zona <paramref name="Area"/>: si vede quando la zona è scritta.</summary>
public sealed record ChartMark(ChartMarkKind Kind, int Area, int X, int Z);

/// <summary>
/// La forma della mappa di un piano del dungeon (SNZ-243, D-63, RF-119): le zone in cui si divide il suo pavimento e i segni. Ogni pezzo del
/// piano è una zona, e ogni raccordo fra due pezzi; una zona segreta (<see cref="RoomRole.Secret"/>) ne fa due, la parte che si vede dall'uscita
/// e quella nascosta oltre la fenditura (<see cref="Split"/>). Nasce dal seme con il piano, uguale su ogni PC: della mappa del gruppo si
/// salvano e viaggiano solo i numeri delle zone scritte (<see cref="DungeonCharts"/>).
/// </summary>
public sealed class FloorChart
{
    private readonly int[] _areaAt;

    /// <param name="width">Le celle lungo x del piano.</param>
    /// <param name="depth">Le celle lungo z.</param>
    /// <param name="areas">Le zone, coi numeri da 0 nell'ordine.</param>
    /// <param name="marks">I segni.</param>
    public FloorChart(int width, int depth, IReadOnlyList<ChartArea> areas, IReadOnlyList<ChartMark> marks)
    {
        ArgumentNullException.ThrowIfNull(areas);
        ArgumentNullException.ThrowIfNull(marks);
        (Width, Depth, Areas, Marks) = (width, depth, areas, marks);
        _areaAt = new int[Math.Max(0, width * depth)];
        Array.Fill(_areaAt, -1);
        foreach (var area in areas)
        {
            foreach (var (x, z) in area.Cells.Where(cell => IsInside(cell.X, cell.Z)))
            {
                _areaAt[(z * width) + x] = area.Id;
            }
        }
    }

    /// <summary>Le celle lungo x.</summary>
    public int Width { get; }

    /// <summary>Le celle lungo z.</summary>
    public int Depth { get; }

    /// <summary>Le zone, coi numeri da 0 nell'ordine.</summary>
    public IReadOnlyList<ChartArea> Areas { get; }

    /// <summary>I segni.</summary>
    public IReadOnlyList<ChartMark> Marks { get; }

    /// <summary>La zona della cella in cui sta il punto (<paramref name="x"/>, <paramref name="z"/>), in metri dall'angolo del piano; <c>null</c> fuori dal pavimento.</summary>
    public int? AreaAt(float x, float z)
    {
        if (!float.IsFinite(x) || !float.IsFinite(z))
        {
            return null;
        }

        var (cellX, cellZ) = ((int)MathF.Floor(x), (int)MathF.Floor(z));
        return IsInside(cellX, cellZ) && _areaAt[(cellZ * Width) + cellX] is var id and >= 0 ? id : null;
    }

    /// <summary>Ciò che si disegna della mappa quando sono scritte le zone <paramref name="known"/>: delle altre niente, neanche i segni.</summary>
    public ChartView View(IReadOnlyCollection<int> known)
    {
        ArgumentNullException.ThrowIfNull(known);
        var cells = new List<(int X, int Z, ChartAreaKind Kind)>();
        var walls = new List<(int X, int Z, RoomSide Side)>();
        var (minX, minZ, maxX, maxZ) = (int.MaxValue, int.MaxValue, int.MinValue, int.MinValue);
        foreach (var area in Areas.Where(area => known.Contains(area.Id)))
        {
            foreach (var (x, z) in area.Cells)
            {
                cells.Add((x, z, area.Kind));
                (minX, minZ, maxX, maxZ) = (Math.Min(minX, x), Math.Min(minZ, z), Math.Max(maxX, x), Math.Max(maxZ, z));
                foreach (var (side, dx, dz) in Sides)
                {
                    if (AreaAt(x + dx + 0.5f, z + dz + 0.5f) is not { } next || (Areas[next].Kind == ChartAreaKind.Secret && !known.Contains(next)))
                    {
                        walls.Add((x, z, side));
                    }
                }
            }
        }

        return new ChartView(cells, walls, [.. Marks.Where(mark => known.Contains(mark.Area))], (minX, minZ, maxX, maxZ));
    }

    private static readonly (RoomSide Side, int X, int Z)[] Sides = [(RoomSide.North, 0, -1), (RoomSide.East, 1, 0), (RoomSide.South, 0, 1), (RoomSide.West, -1, 0)];

    // La zona della cella o, se lì il pavimento non c'è (la discesa è un buco), della più vicina entro MarkReach celle.
    private int? NearestArea(int x, int z)
    {
        for (var reach = 0; reach <= MarkReach; reach++)
        {
            for (var dz = -reach; dz <= reach; dz++)
            {
                for (var dx = -reach; dx <= reach; dx++)
                {
                    if ((Math.Abs(dx) == reach || Math.Abs(dz) == reach) && AreaAt(x + dx + 0.5f, z + dz + 0.5f) is { } area)
                    {
                        return area;
                    }
                }
            }
        }

        return null;
    }

    // Quanto lontano dal pavimento può stare un segno, in celle: la discesa è un pozzo di qualche metro.
    private const int MarkReach = 4;

    private bool IsInside(int x, int z) => x >= 0 && z >= 0 && x < Width && z < Depth;

    /// <summary>
    /// Le zone di un piano messo insieme: un pezzo è una zona, del tipo della sua parte; una zona segreta si divide alla fenditura; poi i raccordi;
    /// poi la stanza di riposo (SNZ-171), così le zone del resto del piano hanno i numeri che avrebbero senza di lei.
    /// Ogni cella sta in una zona sola: dove due si toccano vale la prima.
    /// </summary>
    /// <param name="width">Le celle lungo x del piano.</param>
    /// <param name="depth">Le celle lungo z.</param>
    /// <param name="layout">Il piano composto: la parte di ogni pezzo.</param>
    /// <param name="pieces">Per ogni pezzo, nell'ordine di <see cref="FloorLayout.Rooms"/>, le celle del pavimento e quelle delle sue uscite usate.</param>
    /// <param name="tunnels">Le celle del pavimento di ogni raccordo.</param>
    /// <param name="hidden">Le celle che devono stare dietro la fenditura di una zona segreta: i punti del bottino.</param>
    /// <param name="marks">I segni, in celle: ognuno va nella zona della sua cella, o della più vicina se lì non c'è pavimento; uno lontano dal pavimento non si mostra.</param>
    public static FloorChart Of(
        int width,
        int depth,
        FloorLayout layout,
        IReadOnlyList<(IReadOnlyList<(int X, int Z)> Cells, IReadOnlyList<(int X, int Z)> Doors)> pieces,
        IReadOnlyList<IReadOnlyList<(int X, int Z)>> tunnels,
        IReadOnlyCollection<(int X, int Z)> hidden,
        IReadOnlyList<(ChartMarkKind Kind, int X, int Z)> marks)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(pieces);
        ArgumentNullException.ThrowIfNull(tunnels);
        ArgumentNullException.ThrowIfNull(hidden);
        ArgumentNullException.ThrowIfNull(marks);
        var taken = new HashSet<(int X, int Z)>();
        var areas = new List<ChartArea>();
        void Add(ChartAreaKind kind, IEnumerable<(int X, int Z)> cells)
        {
            var own = cells.Where(taken.Add).ToList();
            if (own.Count > 0)
            {
                areas.Add(new ChartArea(areas.Count, kind, own));
            }
        }

        for (var index = 0; index < pieces.Count && index < layout.Rooms.Count; index++)
        {
            var (cells, doors) = pieces[index];
            switch (layout.Rooms[index].Role)
            {
                case RoomRole.Secret:
                    var (front, back) = Split(cells, doors, [.. cells.Where(hidden.Contains)]);
                    Add(ChartAreaKind.Room, front);
                    Add(ChartAreaKind.Secret, back);
                    break;
                case RoomRole.Corridor:
                    Add(ChartAreaKind.Corridor, cells);
                    break;
                case RoomRole.Rest:
                    break; // dopo i raccordi
                default:
                    Add(ChartAreaKind.Room, cells);
                    break;
            }
        }

        foreach (var tunnel in tunnels)
        {
            Add(ChartAreaKind.Corridor, tunnel);
        }

        // La stanza di riposo (SNZ-171) per ultima: le zone del resto del piano hanno i numeri che avevano senza, e una mappa salvata vale ancora.
        for (var index = 0; index < pieces.Count && index < layout.Rooms.Count; index++)
        {
            if (layout.Rooms[index].Role == RoomRole.Rest)
            {
                Add(ChartAreaKind.Room, pieces[index].Cells);
            }
        }

        var chart = new FloorChart(width, depth, areas, []);
        var placed = marks.Select(mark => chart.NearestArea(mark.X, mark.Z) is { } area ? new ChartMark(mark.Kind, area, mark.X, mark.Z) : null)
            .OfType<ChartMark>().ToList();
        return new FloorChart(width, depth, areas, placed);
    }

    /// <summary>
    /// Una zona segreta divisa alla fenditura: la parte che si raggiunge dalle uscite (<paramref name="doors"/>) e quella oltre la strettoia di una o
    /// due celle vicine, con la roccia ai due capi, che sola stacca dalle uscite tutte le celle <paramref name="behind"/> (il bottino; SNZ-226,
    /// <c>prova/controlla_segreti.py</c>). Fra le strettoie che lo fanno vale quella più vicina alle uscite, e le sue celle stanno di là: dalla
    /// parte che si vede la fenditura non si disegna. Senza una strettoia così, o senza celle da nascondere, la zona resta intera e tutta nascosta.
    /// </summary>
    public static ((int X, int Z)[] Front, (int X, int Z)[] Back) Split(IReadOnlyList<(int X, int Z)> cells, IReadOnlyList<(int X, int Z)> doors, IReadOnlyList<(int X, int Z)> behind)
    {
        ArgumentNullException.ThrowIfNull(cells);
        ArgumentNullException.ThrowIfNull(doors);
        ArgumentNullException.ThrowIfNull(behind);
        var floor = cells.ToHashSet();
        var entries = doors.Where(floor.Contains).ToHashSet();
        if (behind.Count == 0 || entries.Count == 0)
        {
            return ([], [.. cells]);
        }

        (int X, int Z)[]? best = null;
        foreach (var cut in Necks(floor, entries))
        {
            var front = Reach(floor, entries, cut);
            if (!behind.Any(front.Contains) && (best is null || front.Count < best.Length))
            {
                best = [.. cells.Where(front.Contains)];
            }
        }

        return best is null ? ([], [.. cells]) : (best, [.. cells.Where(cell => !best.Contains(cell))]);
    }

    private static readonly (int X, int Z)[] Steps = [(1, 0), (-1, 0), (0, 1), (0, -1)];

    // Le strettoie: una cella, o due vicine, con la roccia ai due capi della fila che fanno, fuori dalle uscite.
    private static IEnumerable<HashSet<(int X, int Z)>> Necks(HashSet<(int X, int Z)> floor, HashSet<(int X, int Z)> entries)
    {
        foreach (var cell in floor.Where(cell => !entries.Contains(cell)).OrderBy(cell => cell.Z).ThenBy(cell => cell.X))
        {
            foreach (var (dx, dz) in new[] { (1, 0), (0, 1) })
            {
                // Una cella sola, con la roccia ai due lati della fila.
                if (!floor.Contains((cell.X - dx, cell.Z - dz)) && !floor.Contains((cell.X + dx, cell.Z + dz)))
                {
                    yield return [cell];
                }

                var other = (X: cell.X + dx, Z: cell.Z + dz);
                if (floor.Contains(other) && !entries.Contains(other) && !floor.Contains((cell.X - dx, cell.Z - dz)) && !floor.Contains((other.X + dx, other.Z + dz)))
                {
                    yield return [cell, other];
                }
            }
        }
    }

    private static HashSet<(int X, int Z)> Reach(HashSet<(int X, int Z)> floor, HashSet<(int X, int Z)> from, HashSet<(int X, int Z)> cut)
    {
        var seen = from.Where(cell => !cut.Contains(cell)).ToHashSet();
        var queue = new Queue<(int X, int Z)>(seen);
        while (queue.TryDequeue(out var here))
        {
            foreach (var (dx, dz) in Steps)
            {
                var next = (here.X + dx, here.Z + dz);
                if (floor.Contains(next) && !cut.Contains(next) && seen.Add(next))
                {
                    queue.Enqueue(next);
                }
            }
        }

        return seen;
    }
}
