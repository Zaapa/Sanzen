namespace Sanzen.Core.Levels;

/// <summary>Un pezzo di un piano del dungeon da mettere nel mondo (SNZ-170): quale <c>.livello</c>, girato come, e che cosa c'è nei suoi punti.</summary>
/// <param name="Level">Il nome del <c>.livello</c>, variante compresa.</param>
/// <param name="Quarter">Di quanti quarti è girato, da 0 a 3, come i <c>giri</c> dei <c>.livello</c>.</param>
/// <param name="Enemies">Per ogni punto <c>nemico</c>, nell'ordine del file, la specie che vi compare, o <c>null</c>.</param>
/// <param name="Loot">Per ogni punto <c>bottino</c>, se è pieno.</param>
/// <param name="Breakables">Per ogni punto <c>distruttibile</c>, se c'è l'oggetto.</param>
/// <param name="LootTable">Il bottino dei punti pieni di questo pezzo (SNZ-227); senza, quello di <see cref="FloorDressing.Loot"/>.</param>
public sealed record FloorPart(string Level, int Quarter, IReadOnlyList<string?> Enemies, IReadOnlyList<bool> Loot, IReadOnlyList<bool> Breakables, IReadOnlyList<FloorLoot>? LootTable = null)
{
    /// <summary>
    /// Nella stanza del boss dell'ultimo piano (SNZ-40), la specie del boss: compare al punto <see cref="BossPoints.Boss"/>, o al primo punto
    /// <c>nemico</c>, e le uscite usate della stanza diventano la sua soglia (<see cref="BossPoints.Threshold"/>). <c>null</c> nelle altre.
    /// </summary>
    public string? Boss { get; init; }
}

/// <summary>
/// Due pezzi che confinano, ognuno col lato dell'uscita che usa, girato col giro del suo <see cref="FloorPart"/>: l'uscita è quella che, girata
/// così, sta da quel lato.
/// </summary>
public sealed record FloorJoin(int From, LevelSide FromSide, int To, LevelSide ToSide);

/// <summary>Un bottino possibile: l'oggetto, quanti, e il peso con cui il seme lo sceglie.</summary>
public sealed record FloorLoot(string Item, int Count, int Weight);

/// <summary>
/// Ciò che il tema del piano dà a chi lo mette insieme (SNZ-186): il muro che chiude un'uscita non usata, pavimento e soffitto dei raccordi, gli
/// oggetti dei punti <c>distruttibile</c> e il bottino. Con <paramref name="Gathered"/> i punti <c>distruttibile</c> pieni restano marcatori
/// senza oggetto: li mostra e li fa rompere la raccolta (SNZ-34, <c>raccolta.json</c>), come negli altri luoghi.
/// </summary>
public sealed record FloorDressing(string Wall, string Floor, string Ceiling, IReadOnlyList<string> Breakables, IReadOnlyList<FloorLoot> Loot, bool Gathered = false);

/// <summary>
/// Il pavimento di un pezzo o di un raccordo nel piano messo insieme (SNZ-243, la mappa del dungeon): le celle dello strato 0 su cui si
/// cammina, in celle dall'angolo del luogo, senza quelle delle uscite chiuse col muro.
/// </summary>
/// <param name="From">Il pezzo, nell'ordine di <see cref="FloorPart"/>; per un raccordo, il pezzo da cui parte.</param>
/// <param name="To">Per un raccordo, il pezzo a cui porta; <c>null</c> per un pezzo.</param>
/// <param name="Cells">Le celle del pavimento.</param>
/// <param name="Doors">Le celle delle uscite che i confini usano: da lì si entra nel pezzo. Vuoto per un raccordo.</param>
public sealed record FloorFootprint(int From, int? To, IReadOnlyList<(int X, int Z)> Cells, IReadOnlyList<(int X, int Z)> Doors);

/// <summary>
/// Un piano messo insieme: il luogo, per la mappa (SNZ-243) il pavimento di ogni pezzo e di ogni raccordo e, per ciò che si disegna (SNZ-266),
/// le zone dei pezzi e dei raccordi coi loro collegamenti.
/// </summary>
public sealed record AssembledFloor(Level Level, IReadOnlyList<FloorFootprint> Pieces, IReadOnlyList<FloorFootprint> Tunnels, FloorSight Sight);

/// <summary>
/// Un piano del dungeon nel mondo (SNZ-170, ARCHITETTURA §7.5): dai pezzi composti (<c>FloorLayout</c>, SNZ-39) un solo luogo, con ogni stanza
/// al suo posto e girata, le uscite unite che combaciano senza sovrapporsi, e i muri sulle uscite non usate. Un luogo come gli altri, che
/// <see cref="LevelLibrary.PlanOf(Level)"/> rende pronto da costruire.
/// <para>Si parte dall'ingresso, col suo giro, e si segue l'albero dei confini: ogni pezzo nuovo si gira perché la sua uscita guardi quella
/// del pezzo da cui si arriva (il compositore sceglie quali uscite si uniscono, non dove stanno), e sta davanti a lei, attaccato o, se attaccato toccherebbe un altro pezzo, in fondo a un raccordo dritto (pavimento, muri e soffitto del tema) lungo quanto
/// basta, fra quelli di <see cref="Gaps"/>. Se nessuno basta il piano non si mette: <c>null</c>, e chi lo chiede prova un'altra composizione.</para>
/// <para>Nel luogo restano l'<c>inizio</c> dell'ingresso; i punti <c>nemico</c> con una specie, che è il loro <see cref="LevelMarker.Id"/>; i
/// punti <c>bottino</c> pieni, con l'oggetto e quanti (<see cref="LevelMarker.Count"/>); i punti <c>distruttibile</c> pieni, con un oggetto
/// del tema; le luci e i portali. Le uscite delle stanze non sono uscite del luogo. Tutto viene dal seme: due PC fanno lo stesso piano.</para>
/// </summary>
public static class FloorAssembly
{
    /// <summary>Le lunghezze dei raccordi, in celle, nell'ordine in cui si provano: prima le stanze attaccate, come le ha disegnate SNZ-38.</summary>
    public static readonly IReadOnlyList<int> Gaps = [0, 2, 4, 6, 8, 12, 16, 20, 24, 32];

    private static readonly LevelMeasures Measures = new();

    // Che cosa si tira col seme, per non ripetere gli stessi numeri.
    private const int BreakableDraw = 1;
    private const int LootDraw = 2;

    /// <param name="name">Il nome del luogo: quello del piano (<c>&lt;bioma&gt;/piano_&lt;n&gt;</c>).</param>
    /// <param name="surroundings">L'ambiente del tema del piano.</param>
    /// <param name="seed">Il seme di ciò che è a caso nel luogo.</param>
    /// <param name="parts">I pezzi; il primo è l'ingresso.</param>
    /// <param name="joins">I confini: un albero che li tocca tutti.</param>
    /// <param name="dressing">I pezzi e il bottino del tema.</param>
    /// <param name="levelOf">Il <c>.livello</c> che ha quel nome.</param>
    public static Level? Build(string name, string surroundings, int seed, IReadOnlyList<FloorPart> parts, IReadOnlyList<FloorJoin> joins, FloorDressing dressing, Func<string, Level> levelOf) =>
        BuildFloor(name, surroundings, seed, parts, joins, dressing, levelOf)?.Level;

    /// <summary>
    /// Come <see cref="Build"/>, col pavimento di ogni pezzo e di ogni raccordo (SNZ-243): la forma della mappa del piano. I pezzi da
    /// <paramref name="late"/> in poi (SNZ-171, il ramo della stanza di riposo) si mettono dopo tutti gli altri, e solo dove non spostano l'angolo
    /// del luogo: il resto del piano, col suo bottino e i suoi rompibili tirati sulle celle, è quello che sarebbe senza di loro. <c>null</c> se un
    /// pezzo non trova posto.
    /// </summary>
    public static AssembledFloor? BuildFloor(string name, string surroundings, int seed, IReadOnlyList<FloorPart> parts, IReadOnlyList<FloorJoin> joins, FloorDressing dressing, Func<string, Level> levelOf, int late = int.MaxValue)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        ArgumentNullException.ThrowIfNull(parts);
        ArgumentNullException.ThrowIfNull(joins);
        ArgumentNullException.ThrowIfNull(dressing);
        ArgumentNullException.ThrowIfNull(levelOf);
        if (parts.Count == 0)
        {
            return null;
        }

        var rooms = parts.Select(part => new Room(levelOf(part.Level), ((part.Quarter % 4) + 4) % 4)).ToList();
        rooms[0].Quarter = rooms[0].Given;
        if (Place(rooms, joins, late) is not { } placed)
        {
            return null;
        }

        return Assemble(name, surroundings, seed, parts, joins, rooms, placed.Tunnels, dressing, placed.Origin);
    }

    // ---------------------------------------------------------------- dove sta ogni pezzo

    // Dove sta ogni pezzo, in ampiezza dall'ingresso: prima quelli prima di late, poi gli altri, che non vanno oltre l'angolo dei primi.
    private static (List<Tunnel> Tunnels, (int Left, int Top)? Origin)? Place(List<Room> rooms, IReadOnlyList<FloorJoin> joins, int late)
    {
        var taken = new List<Rect>();
        var tunnels = new List<Tunnel>();
        rooms[0].Corner = (0, 0);
        taken.Add(rooms[0].Rect);
        if (!Spread(rooms, joins, [0], late, taken, tunnels, (int.MinValue, int.MinValue)))
        {
            return null;
        }

        if (late >= rooms.Count)
        {
            return rooms.All(room => room.Corner is not null) ? (tunnels, null) : null;
        }

        var origin = (taken.Min(rect => rect.X0), taken.Min(rect => rect.Z0));
        var placed = Enumerable.Range(0, Math.Min(late, rooms.Count)).Where(index => rooms[index].Corner is not null).ToList();
        if (placed.Count != Math.Min(late, rooms.Count) || !Spread(rooms, joins, placed, int.MaxValue, taken, tunnels, origin))
        {
            return null;
        }

        return rooms.All(room => room.Corner is not null) ? (tunnels, origin) : null;
    }

    private static bool Spread(List<Room> rooms, IReadOnlyList<FloorJoin> joins, IEnumerable<int> starts, int late, List<Rect> taken, List<Tunnel> tunnels, (int Left, int Top) least)
    {
        var queue = new Queue<int>(starts);
        while (queue.TryDequeue(out var here))
        {
            foreach (var join in joins)
            {
                var (from, fromSide, to, toSide) = join.From == here ? (join.From, join.FromSide, join.To, join.ToSide) : join.To == here ? (join.To, join.ToSide, join.From, join.FromSide) : (-1, default, -1, default);
                if (from < 0 || to < 0 || to >= rooms.Count || to >= late || rooms[to].Corner is not null)
                {
                    continue;
                }

                // Le uscite come stanno nei file; il pezzo nuovo si gira perché la sua guardi quella da cui si arriva.
                var (exit, otherExit) = (Unturned(fromSide, rooms[from].Given), Unturned(toSide, rooms[to].Given));
                if (!rooms[from].Has(exit) || !rooms[to].Has(otherExit))
                {
                    return false;
                }

                var side = QuarterTurn.Side(exit, rooms[from].Quarter);
                rooms[to].Quarter = (((int)Opposite(side) - (int)otherExit) % 4 + 4) % 4;
                rooms[from].Used.Add(exit);
                rooms[to].Used.Add(otherExit);
                if (!Attach(from, rooms[from], rooms[from].Door(exit), to, rooms[to], rooms[to].Door(otherExit), side, taken, tunnels, least))
                {
                    return false;
                }

                queue.Enqueue(to);
            }
        }

        return true;
    }

    private static bool Attach(int fromIndex, Room from, Door door, int toIndex, Room to, Door other, LevelSide side, List<Rect> taken, List<Tunnel> tunnels, (int Left, int Top) least)
    {
        var (stepX, stepZ) = Step(side);
        var (startX, startZ) = (from.Corner!.Value.X + door.X, from.Corner.Value.Z + door.Z);
        foreach (var gap in Gaps)
        {
            var corner = (X: startX + (stepX * (gap + 1)) - other.X, Z: startZ + (stepZ * (gap + 1)) - other.Z);
            var rect = new Rect(corner.X, corner.Z, corner.X + to.Width, corner.Z + to.Depth);
            // Largo come un corridoio (§7.5), col mezzo su quello dell'uscita.
            var doorWidth = Math.Min(door.Width, other.Width);
            var width = Math.Max(Measures.Corridor, doorWidth);
            var tunnel = new Tunnel(startX, startZ, side, gap, -((width - doorWidth) / 2), width, Math.Min(from.Level.Layers, to.Level.Layers) - 2, fromIndex, toIndex);
            if (taken.Any(one => one.Overlaps(rect)) || (gap > 0 && taken.Any(one => one.Overlaps(tunnel.Rect)))
                || rect.X0 < least.Left || rect.Z0 < least.Top || (gap > 0 && (tunnel.Rect.X0 < least.Left || tunnel.Rect.Z0 < least.Top)))
            {
                continue;
            }

            to.Corner = corner;
            taken.Add(rect);
            if (gap > 0)
            {
                taken.Add(tunnel.Rect);
                tunnels.Add(tunnel);
            }

            return true;
        }

        return false;
    }

    private static LevelSide Unturned(LevelSide side, int quarter) => (LevelSide)((((int)side - quarter) % 4 + 4) % 4);

    private static LevelSide Opposite(LevelSide side) => (LevelSide)(((int)side + 2) % 4);

    private static (int X, int Z) Step(LevelSide side) => side switch
    {
        LevelSide.North => (0, -1),
        LevelSide.South => (0, 1),
        LevelSide.West => (-1, 0),
        _ => (1, 0),
    };

    // ---------------------------------------------------------------- il luogo

    private static AssembledFloor Assemble(string name, string surroundings, int seed, IReadOnlyList<FloorPart> parts, IReadOnlyList<FloorJoin> joins, List<Room> rooms, List<Tunnel> tunnels, FloorDressing dressing, (int Left, int Top)? origin)
    {
        var pieces = new List<FloorFootprint>();
        var all = rooms.Select(room => room.Rect).Concat(tunnels.Select(tunnel => tunnel.Rect)).ToList();
        var (left, top) = origin ?? (all.Min(rect => rect.X0), all.Min(rect => rect.Z0));
        var (width, depth) = (all.Max(rect => rect.X1) - left, all.Max(rect => rect.Z1) - top);
        var layers = rooms.Max(room => room.Level.Layers);
        var cells = new List<LevelCell>();
        var copies = new List<LevelCopy>();
        var markers = new List<LevelMarker>();
        var legend = new Dictionary<string, int>(StringComparer.Ordinal);

        for (var index = 0; index < rooms.Count; index++)
        {
            var (room, part) = (rooms[index], parts[index]);
            var (atX, atZ) = (room.Corner!.Value.X - left, room.Corner.Value.Z - top);
            foreach (var (piece, line) in room.Level.Legend)
            {
                legend.TryAdd(piece, line);
            }

            foreach (var cell in room.Level.Cells)
            {
                var (x, z) = QuarterTurn.CellInPlan(cell.X, cell.Z, room.Level.Width, room.Level.Depth, room.Quarter);
                var quarter = cell.Quarter is { } own ? (own + room.Quarter) % 4 : room.Quarter == 0 ? (int?)null : room.Quarter;
                cells.Add(new LevelCell(atX + x, cell.Layer, atZ + z, cell.Piece, quarter));
            }

            foreach (var copy in room.Level.Copies)
            {
                var (x, z) = QuarterTurn.InPlan(copy.X, copy.Z, room.Level.Width, room.Level.Depth, room.Quarter);
                copies.Add(copy with { X = atX + x, Z = atZ + z, Degrees = copy.Degrees + (90f * room.Quarter) });
            }

            AddMarkers(index, room, part, atX, atZ, seed, dressing, markers, copies);
            pieces.Add(Footprint(index, room, atX, atZ));

            // Le uscite che nessun confine usa si chiudono fino al soffitto (§7.5).
            foreach (var exit in room.Unused)
            {
                foreach (var (x, z) in room.Door(exit).Cells)
                {
                    for (var layer = 1; layer < room.Level.Layers; layer++)
                    {
                        cells.Add(new LevelCell(atX + x, layer, atZ + z, dressing.Wall, null));
                    }
                }
            }
        }

        var passages = new List<FloorFootprint>();
        foreach (var tunnel in tunnels)
        {
            passages.Add(new FloorFootprint(tunnel.From, tunnel.To, AddTunnel(tunnel, left, top, dressing, cells), []));
        }

        foreach (var piece in new[] { dressing.Wall, dressing.Floor, dressing.Ceiling }.Concat(dressing.Breakables))
        {
            legend.TryAdd(piece, 0);
        }

        return new AssembledFloor(new Level(name, name, LevelKind.Room, true, surroundings, width, layers, depth, seed, legend, cells, copies, [], [], markers), pieces, passages,
            SightOf(width, depth, left, top, joins, rooms, tunnels));
    }

    // Le zone della vista (SNZ-266): i rettangoli dei pezzi, poi quelli dei raccordi; un confine unisce un pezzo al suo raccordo, o i due pezzi attaccati.
    private static FloorSight SightOf(int width, int depth, int left, int top, IReadOnlyList<FloorJoin> joins, List<Room> rooms, List<Tunnel> tunnels)
    {
        var rects = rooms.Select(room => room.Rect).Concat(tunnels.Select(tunnel => tunnel.Rect)).ToList();
        var zones = rects.Select((rect, id) => new SightZone(id, rect.X0 - left, rect.Z0 - top, rect.X1 - left, rect.Z1 - top)).ToList();
        var links = new List<(int A, int B)>();
        foreach (var join in joins.Where(join => join.From >= 0 && join.From < rooms.Count && join.To >= 0 && join.To < rooms.Count))
        {
            var tunnel = tunnels.FindIndex(one => (one.From == join.From && one.To == join.To) || (one.From == join.To && one.To == join.From));
            if (tunnel < 0)
            {
                links.Add((join.From, join.To));
            }
            else
            {
                links.Add((join.From, rooms.Count + tunnel));
                links.Add((rooms.Count + tunnel, join.To));
            }
        }

        return new FloorSight(width, depth, zones, links);
    }

    // Il pavimento di un pezzo: le celle dello strato 0, girate e al loro posto, senza quelle delle uscite chiuse; e le uscite usate.
    private static FloorFootprint Footprint(int index, Room room, int atX, int atZ)
    {
        var closed = room.Unused.SelectMany(exit => room.Door(exit).Cells).ToHashSet();
        var floor = room.Level.Cells.Where(cell => cell.Layer == 0)
            .Select(cell => QuarterTurn.CellInPlan(cell.X, cell.Z, room.Level.Width, room.Level.Depth, room.Quarter))
            .Where(cell => !closed.Contains(cell)).Distinct().Select(cell => (atX + cell.X, atZ + cell.Z)).ToList();
        var doors = room.Used.SelectMany(exit => room.Door(exit).Cells).Distinct().Select(cell => (atX + cell.X, atZ + cell.Z)).ToList();
        return new FloorFootprint(index, null, floor, doors);
    }

    private static void AddMarkers(int index, Room room, FloorPart part, int atX, int atZ, int seed, FloorDressing dressing, List<LevelMarker> markers, List<LevelCopy> copies)
    {
        var (enemy, loot, breakable) = (0, 0, 0);
        var bossPlaced = false;
        LevelMarker? firstEnemy = null;
        foreach (var marker in room.Level.Markers)
        {
            var cells = marker.Cells.Select(cell => QuarterTurn.CellInPlan(cell.X, cell.Z, room.Level.Width, room.Level.Depth, room.Quarter)).ToList();
            var turned = marker with
            {
                X = atX + cells.Min(cell => cell.X),
                Z = atZ + cells.Min(cell => cell.Z),
                Side = marker.Side is { } side ? QuarterTurn.Side(side, room.Quarter) : null,
            };
            switch (marker.Kind)
            {
                case LevelMarkerKind.Exit when part.Boss is not null && marker.Side is { } own && room.Used.Contains(own):
                    // La soglia della sala del boss (SNZ-40): l'uscita da cui si entra, girata, col suo lato e la sua larghezza.
                    markers.Add(turned with { Kind = LevelMarkerKind.Point, Id = BossPoints.Threshold });
                    break;
                case LevelMarkerKind.Exit:
                case LevelMarkerKind.Start when index != 0:
                    break;
                case LevelMarkerKind.Point when part.Boss is { } boss && marker.Id == BossPoints.Boss:
                    markers.Add(turned);
                    markers.Add(turned with { Kind = LevelMarkerKind.Enemy, Id = boss });
                    bossPlaced = true;
                    break;
                case LevelMarkerKind.Enemy:
                    if (part.Enemies.ElementAtOrDefault(enemy++) is { } species)
                    {
                        markers.Add(turned with { Id = species });
                    }
                    else if (part.Boss is { } boss && firstEnemy is null)
                    {
                        firstEnemy = turned with { Id = boss };
                    }

                    break;
                case LevelMarkerKind.Loot:
                    if (part.Loot.ElementAtOrDefault(loot++) && Pick(part.LootTable ?? dressing.Loot, new LevelRandom(seed, LootDraw, turned.X, turned.Layer, turned.Z)) is { } found)
                    {
                        markers.Add(turned with { Id = found.Item, Count = found.Count });
                    }

                    break;
                case LevelMarkerKind.Breakable:
                    var full = part.Breakables.ElementAtOrDefault(breakable++);
                    if (full && dressing.Gathered)
                    {
                        markers.Add(turned);
                    }
                    else if (full && dressing.Breakables.Count > 0)
                    {
                        var random = new LevelRandom(seed, BreakableDraw, turned.X, turned.Layer, turned.Z);
                        var piece = dressing.Breakables[random.Below(dressing.Breakables.Count)];
                        markers.Add(turned with { Id = piece });
                        copies.Add(new LevelCopy(piece, turned.X + 0.5f, turned.Layer - 1f, turned.Z + 0.5f, random.Below(4) * 90f, 1f, null, marker.Line));
                    }

                    break;
                default:
                    markers.Add(turned);
                    break;
            }
        }

        // Senza il punto «boss», il boss sta al primo punto nemico della sua stanza (SNZ-40).
        if (!bossPlaced && firstEnemy is not null)
        {
            markers.Add(firstEnemy);
        }
    }

    private static FloorLoot? Pick(IReadOnlyList<FloorLoot> loot, LevelRandom random)
    {
        var total = loot.Sum(one => Math.Max(0, one.Weight));
        if (total <= 0)
        {
            return null;
        }

        var drawn = random.Below(total);
        foreach (var one in loot)
        {
            drawn -= Math.Max(0, one.Weight);
            if (drawn < 0)
            {
                return one;
            }
        }

        return null;
    }

    // Un raccordo dritto, largo quanto l'uscita: pavimento, un muro per parte e il soffitto. Restituisce le celle del pavimento.
    private static List<(int X, int Z)> AddTunnel(Tunnel tunnel, int left, int top, FloorDressing dressing, List<LevelCell> cells)
    {
        var floor = new List<(int X, int Z)>();
        var (stepX, stepZ) = Step(tunnel.Side);
        var (acrossX, acrossZ) = (stepZ != 0 ? 1 : 0, stepX != 0 ? 1 : 0);
        for (var step = 1; step <= tunnel.Length; step++)
        {
            for (var across = tunnel.Offset - 1; across <= tunnel.Offset + tunnel.Width; across++)
            {
                var x = tunnel.X + (stepX * step) + (acrossX * across) - left;
                var z = tunnel.Z + (stepZ * step) + (acrossZ * across) - top;
                if (across < tunnel.Offset || across == tunnel.Offset + tunnel.Width)
                {
                    for (var layer = 1; layer <= tunnel.Height; layer++)
                    {
                        cells.Add(new LevelCell(x, layer, z, dressing.Wall, null));
                    }

                    continue;
                }

                cells.Add(new LevelCell(x, 0, z, dressing.Floor, null));
                cells.Add(new LevelCell(x, tunnel.Height + 1, z, dressing.Ceiling, null));
                floor.Add((x, z));
            }
        }

        return floor;
    }

    // ---------------------------------------------------------------- i pezzi

    private readonly record struct Rect(int X0, int Z0, int X1, int Z1)
    {
        public bool Overlaps(Rect other) => X0 < other.X1 && other.X0 < X1 && Z0 < other.Z1 && other.Z0 < Z1;
    }

    /// <summary>Un'uscita girata: il lato, la cella più a nord-ovest, quante celle e quali, dall'angolo del pezzo.</summary>
    private sealed record Door(LevelSide Side, int X, int Z, int Width, IReadOnlyList<(int X, int Z)> Cells);

    /// <summary>
    /// Un raccordo: dalla prima cella dell'uscita da cui parte, verso il suo lato, per <see cref="Length"/> celle; il pavimento comincia
    /// <see cref="Offset"/> celle di traverso da lei ed è largo <see cref="Width"/>, coi muri ai lati.
    /// </summary>
    private sealed record Tunnel(int X, int Z, LevelSide Side, int Length, int Offset, int Width, int Height, int From, int To)
    {
        public Rect Rect
        {
            get
            {
                var (stepX, stepZ) = Step(Side);
                var (acrossX, acrossZ) = (stepZ != 0 ? 1 : 0, stepX != 0 ? 1 : 0);
                var (ax, az) = (X + stepX + (acrossX * (Offset - 1)), Z + stepZ + (acrossZ * (Offset - 1)));
                var (bx, bz) = (X + (stepX * Length) + (acrossX * (Offset + Width)), Z + (stepZ * Length) + (acrossZ * (Offset + Width)));
                return new Rect(Math.Min(ax, bx), Math.Min(az, bz), Math.Max(ax, bx) + 1, Math.Max(az, bz) + 1);
            }
        }
    }

    private sealed class Room(Level level, int given)
    {
        public Level Level { get; } = level;

        /// <summary>Il giro che dice il compositore: quello dell'ingresso, e quello con cui sono girati i lati dei confini.</summary>
        public int Given { get; } = given;

        /// <summary>Il giro nel mondo.</summary>
        public int Quarter { get; set; }

        /// <summary>Le uscite che i confini usano, coi lati dei file.</summary>
        public HashSet<LevelSide> Used { get; } = [];

        public int Width => Quarter % 2 == 0 ? Level.Width : Level.Depth;

        public int Depth => Quarter % 2 == 0 ? Level.Depth : Level.Width;

        public (int X, int Z)? Corner { get; set; }

        public Rect Rect => new(Corner!.Value.X, Corner.Value.Z, Corner.Value.X + Width, Corner.Value.Z + Depth);

        public IEnumerable<LevelSide> Unused => Exits.Select(marker => marker.Side!.Value).Where(side => !Used.Contains(side));

        private IEnumerable<LevelMarker> Exits => Level.Markers.Where(marker => marker.Kind == LevelMarkerKind.Exit && marker.Side is not null);

        public bool Has(LevelSide side) => Exits.Any(marker => marker.Side == side);

        /// <summary>L'uscita che nel file sta dal lato <paramref name="side"/>, girata col giro nel mondo.</summary>
        public Door Door(LevelSide side)
        {
            var marker = Exits.First(marker => marker.Side == side);
            var cells = marker.Cells.Select(cell => QuarterTurn.CellInPlan(cell.X, cell.Z, Level.Width, Level.Depth, Quarter)).ToList();
            return new Door(QuarterTurn.Side(side, Quarter), cells.Min(cell => cell.X), cells.Min(cell => cell.Z), marker.Width, cells);
        }
    }
}
