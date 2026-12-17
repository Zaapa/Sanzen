namespace Sanzen.Core.Levels;

/// <summary>Una zona della vista di un piano (SNZ-266): il rettangolo di un pezzo o di un raccordo, in celle dall'angolo del luogo, <c>X1</c> e <c>Z1</c> esclusi.</summary>
/// <param name="Id">Il suo numero: prima i pezzi, nell'ordine di <see cref="FloorPart"/>, poi i raccordi.</param>
public sealed record SightZone(int Id, int X0, int Z0, int X1, int Z1);

/// <summary>
/// Che cosa si disegna di un piano del dungeon (SNZ-266, ARCHITETTURA §7.5): il piano è un luogo solo, ma fra i suoi pezzi ci sono i muri, e
/// da una stanza si vede solo dentro quelle che le stanno vicine. Le zone sono i rettangoli dei pezzi e dei raccordi, che non si sovrappongono e
/// tengono anche i loro muri; due zone sono collegate se un confine le unisce (un pezzo e il suo raccordo, o due pezzi attaccati). Si vede la
/// zona in cui si è, quelle a non più di <c>depth</c> collegamenti e, con le linee di vista (<see cref="Seeing"/>), ogni zona che una linea
/// dritta raggiunge da lei senza passare per un muro. È solo grafica, di questo PC: le collisioni restano tutte.
/// </summary>
public sealed class FloorSight
{
    /// <summary>Fra queste altezze, in metri, una scatola ferma lo sguardo: un muro, non un sasso basso o una trave sopra la testa.</summary>
    public const float EyeLow = 1f;

    /// <inheritdoc cref="EyeLow"/>
    public const float EyeHigh = 3f;

    // Le direzioni delle linee di vista da ogni punto di partenza, il passo con cui le si segue e ogni quante celle si parte, in metri.
    private const int Directions = 128;
    private const float Stride = 0.5f;
    private const int OriginEvery = 3;

    private readonly int[] _zoneAt;
    private readonly List<int>[] _links;
    private readonly IReadOnlyList<(int A, int B)> _pairs;
    private readonly IReadOnlySet<int>[]? _sees;

    /// <param name="width">Le celle lungo x del piano.</param>
    /// <param name="depth">Le celle lungo z.</param>
    /// <param name="zones">Le zone, coi numeri da 0 nell'ordine; dove due si sovrappongono vale la prima.</param>
    /// <param name="links">I collegamenti fra due zone, nei due versi.</param>
    public FloorSight(int width, int depth, IReadOnlyList<SightZone> zones, IReadOnlyList<(int A, int B)> links)
        : this(width, depth, zones, links, null)
    {
    }

    private FloorSight(int width, int depth, IReadOnlyList<SightZone> zones, IReadOnlyList<(int A, int B)> links, IReadOnlySet<int>[]? sees)
    {
        ArgumentNullException.ThrowIfNull(zones);
        ArgumentNullException.ThrowIfNull(links);
        (Width, Depth, Zones, _pairs, _sees) = (width, depth, zones, links, sees);
        _zoneAt = new int[Math.Max(0, width * depth)];
        Array.Fill(_zoneAt, -1);
        foreach (var zone in zones)
        {
            for (var z = Math.Max(0, zone.Z0); z < Math.Min(depth, zone.Z1); z++)
            {
                for (var x = Math.Max(0, zone.X0); x < Math.Min(width, zone.X1); x++)
                {
                    if (_zoneAt[(z * width) + x] < 0)
                    {
                        _zoneAt[(z * width) + x] = zone.Id;
                    }
                }
            }
        }

        _links = [.. zones.Select(_ => new List<int>())];
        foreach (var (a, b) in links.Where(link => IsZone(link.A) && IsZone(link.B) && link.A != link.B))
        {
            _links[a].Add(b);
            _links[b].Add(a);
        }
    }

    public int Width { get; }

    public int Depth { get; }

    public IReadOnlyList<SightZone> Zones { get; }

    /// <summary>Se ha le linee di vista (<see cref="Seeing"/>).</summary>
    public bool HasSightLines => _sees is not null;

    /// <summary>Le zone collegate a <paramref name="zone"/>.</summary>
    public IReadOnlyList<int> LinksOf(int zone) => _links[zone];

    /// <summary>La zona del punto (<paramref name="x"/>, <paramref name="z"/>), in metri dall'angolo del piano; <c>null</c> fuori da ogni zona.</summary>
    public int? ZoneAt(float x, float z)
    {
        if (!float.IsFinite(x) || !float.IsFinite(z))
        {
            return null;
        }

        var (cellX, cellZ) = ((int)MathF.Floor(x), (int)MathF.Floor(z));
        return cellX >= 0 && cellZ >= 0 && cellX < Width && cellZ < Depth && _zoneAt[(cellZ * Width) + cellX] is var id and >= 0 ? id : null;
    }

    /// <summary>
    /// La zona del punto o, se il punto sta sul bordo di fuori di una zona (una copia sullo spigolo del suo pezzo, come un soffitto girato),
    /// di quella che sta a mezza cella da lui; <c>null</c> se non ce n'è.
    /// </summary>
    public int? ZoneNear(float x, float z)
    {
        foreach (var (dx, dz) in Around)
        {
            if (ZoneAt(x + dx, z + dz) is { } zone)
            {
                return zone;
            }
        }

        return null;
    }

    private static readonly (float X, float Z)[] Around = [(0f, 0f), (-0.5f, 0f), (0f, -0.5f), (-0.5f, -0.5f), (0.5f, 0f), (0f, 0.5f), (0.5f, 0.5f), (-0.5f, 0.5f), (0.5f, -0.5f)];

    /// <summary>
    /// Le zone che si vedono da quelle in <paramref name="from"/>: loro, quelle a non più di <paramref name="depth"/> collegamenti e, con le linee
    /// di vista, quelle che si vedono da ognuna. Un punto fuori da ogni zona (<c>null</c>) non sa che cosa ha intorno: si vede tutto.
    /// </summary>
    public IReadOnlySet<int> Seen(IEnumerable<int?> from, int depth)
    {
        ArgumentNullException.ThrowIfNull(from);
        var seen = new HashSet<int>();
        var edge = new List<int>();
        foreach (var start in from)
        {
            if (start is not { } zone || !IsZone(zone))
            {
                return Enumerable.Range(0, Zones.Count).ToHashSet();
            }

            if (seen.Add(zone))
            {
                edge.Add(zone);
            }
        }

        var starts = edge.ToList();

        for (var step = 0; step < depth && edge.Count > 0; step++)
        {
            var next = new List<int>();
            foreach (var other in edge.SelectMany(zone => _links[zone]).Where(seen.Add))
            {
                next.Add(other);
            }

            edge = next;
        }

        if (_sees is not null)
        {
            foreach (var start in starts)
            {
                seen.UnionWith(_sees[start]);
            }
        }

        return seen;
    }

    /// <summary>
    /// Le stesse zone, con le linee di vista fra loro (SNZ-266): da una cella su <see cref="OriginEvery"/> di ogni zona, in <see cref="Directions"/>
    /// direzioni e fino a <paramref name="reach"/> metri, una linea dritta in pianta va avanti finché trova un muro (una scatola di
    /// <paramref name="boxes"/> che ferma il personaggio o la camera e copre il mezzo della cella da <see cref="EyeLow"/> a <see cref="EyeHigh"/>,
    /// non trasparente) o esce dalle zone, e ogni zona che attraversa si vede dalla zona da cui è partita. Si sbaglia solo per eccesso: un
    /// muro più corto di una cella o più basso degli occhi non ferma niente.
    /// </summary>
    public FloorSight Seeing(IReadOnlyList<LevelBox> boxes, float reach)
    {
        ArgumentNullException.ThrowIfNull(boxes);
        var open = new bool[_zoneAt.Length];
        for (var cell = 0; cell < open.Length; cell++)
        {
            open[cell] = _zoneAt[cell] >= 0;
        }

        foreach (var box in boxes.Where(box => (box.Walk || box.Camera) && !box.SeeThrough && box.Y0 <= EyeLow && box.Y1 >= EyeHigh))
        {
            for (var z = Math.Max(0, (int)MathF.Ceiling(box.Z0 - 0.5f)); z < Depth && z + 0.5f <= box.Z1; z++)
            {
                for (var x = Math.Max(0, (int)MathF.Ceiling(box.X0 - 0.5f)); x < Width && x + 0.5f <= box.X1; x++)
                {
                    open[(z * Width) + x] = false;
                }
            }
        }

        var steps = (int)(reach / Stride);
        var turns = Enumerable.Range(0, Directions).Select(turn => (MathF.Cos(MathF.Tau * (turn + 0.5f) / Directions) * Stride, MathF.Sin(MathF.Tau * (turn + 0.5f) / Directions) * Stride)).ToArray();
        var sees = new IReadOnlySet<int>[Zones.Count];
        foreach (var zone in Zones)
        {
            var seen = new HashSet<int> { zone.Id };
            for (var z = Math.Max(0, zone.Z0); z < Math.Min(Depth, zone.Z1); z++)
            {
                for (var x = Math.Max(0, zone.X0); x < Math.Min(Width, zone.X1); x++)
                {
                    if ((x + z) % OriginEvery != 0 || !open[(z * Width) + x] || _zoneAt[(z * Width) + x] != zone.Id)
                    {
                        continue;
                    }

                    foreach (var (dx, dz) in turns)
                    {
                        var (atX, atZ) = (x + 0.5f, z + 0.5f);
                        for (var step = 0; step < steps; step++)
                        {
                            (atX, atZ) = (atX + dx, atZ + dz);
                            var (cellX, cellZ) = ((int)MathF.Floor(atX), (int)MathF.Floor(atZ));
                            if (cellX < 0 || cellZ < 0 || cellX >= Width || cellZ >= Depth || !open[(cellZ * Width) + cellX])
                            {
                                break;
                            }

                            seen.Add(_zoneAt[(cellZ * Width) + cellX]);
                        }
                    }
                }
            }

            sees[zone.Id] = seen;
        }

        return new FloorSight(Width, Depth, Zones, _pairs, sees);
    }

    private bool IsZone(int zone) => zone >= 0 && zone < Zones.Count;
}
