using Sanzen.Core.Levels;
using Sanzen.Core.Tests.Support;
using Xunit.Abstractions;

namespace Sanzen.Core.Tests.Levels;

/// <summary>
/// SNZ-118: in ogni luogo vero, saltando ovunque, non si sale su muri, tetti, ringhiere e mobili alti, e non si esce. Chi salta è visto
/// meglio del vero: più sottile, e in aria va lontano quanto vuole senza scendere. Se non ci arriva lui, non ci arriva nessuno.
/// </summary>
public sealed class LevelGuardsTests(ITestOutputHelper output)
{
    private const float Step = 0.25f;
    private const float Half = 0.3f;
    private const float Body = 1.8f;
    private const float Jump = 1.1f;

    private static readonly LevelLibrary Library = Load();

    public static TheoryData<string> Places => [.. Library.All.Select(level => level.Name)];

    private static LevelLibrary Load()
    {
        var library = LevelLibrary.Load(LevelCheckTests.GameFiles, LevelSample.Content);
        Assert.Empty(library.Errors);
        return library.Value;
    }

    [Theory]
    [MemberData(nameof(Places))]
    public void Jumping_OneNeverClimbsHighNorGetsOut(string name)
    {
        var plan = Library.PlanOf(name);
        var reached = Reach(plan, plan.Guards);
        output.WriteLine($"{name}: {plan.Boxes.Count} scatole, {plan.Guards.Count} sopra le cose alte; si sta a {string.Join(", ", reached.Heights.Select(one => $"{one.Key:0.00} ({one.Value})"))}");
        Assert.True(reached.Outside.Count == 0, $"{name}: si esce in {string.Join(", ", reached.Outside.Take(5))}");
        Assert.True(reached.High.Count == 0, $"{name}: si sale in {string.Join(", ", reached.High.Take(8))}");
        Assert.True(reached.Heights.Sum(one => one.Value) > 100, "non si cammina");
    }

    // Senza, dalle casse e dalle scale si arriva in posti dove non si deve: la prova li vede.
    [Fact]
    public void WithoutTheGuards_OneDoes()
    {
        var places = Library.All.Select(level => Library.PlanOf(level.Name)).ToList();
        var high = places.Where(plan => Reach(plan, []) is { High.Count: > 0 }).Select(plan => plan.Level.Name).ToList();
        output.WriteLine(string.Join(", ", high));
        Assert.NotEmpty(high);
    }

    // Le cose basse, le scale e i soppalchi restano liberi; sopra un bordo e una ringhiera non si passa.
    [Fact]
    public void LowThingsStayFree_AndHighOnesAreClosedUpToWhatIsOverThem()
    {
        LevelBox floor = new(0, -1, 0, 20, 0, 20, false, true, false, false), crate = new(2, 0, 2, 3, 0.9f, 3, true, true, true, false);
        LevelBox second = crate with { Y0 = 0.9f, Y1 = 1.8f }, rail = new(5, 0, 5, 6, 1, 5.2f, true, false, false, false);
        LevelBox wall = new(8, 0, 0, 12, 3, 1, true, true, false, false), roof = new(10, 4, 0, 16, 5, 8, false, true, false, false);
        LevelBox deck = new(0, 2.6f, 10, 4, 3, 14, true, true, false, false);
        var ramp = new LevelRamp(4, 0, 10, 8, 3, 12, LevelSide.West, true, true);

        var guards = LevelGuards.Of([floor, crate, second, rail, wall, roof, deck], [ramp], new LevelMeasures());

        Assert.Equal(
            [(2f, 1.8f, 9f), (5f, 1f, 9f), (8f, 3f, 9f), (10f, 3f, 4f)],
            guards.Select(guard => (guard.X0, guard.Y0, guard.Y1)).OrderBy(guard => guard.X0));
        Assert.All(guards, guard => Assert.True(guard is { Walk: true, Camera: false }));
    }

    // Ciò che sta su un soppalco si conta da lì, non da terra: su un tavolo si sale anche lassù, su un armadio no.
    [Fact]
    public void OnALoft_LowThingsAreFreeToo()
    {
        LevelBox floor = new(0, -1, 0, 20, 0, 20, false, true, false, false), deck = new(0, 2.6f, 10, 4, 3, 14, true, true, false, false);
        LevelBox table = new(0, 3, 10, 1, 3.8f, 11, true, true, true, false), wardrobe = table with { X0 = 2, X1 = 3, Y1 = 4.8f };
        var ramp = new LevelRamp(4, 0, 10, 8, 3, 12, LevelSide.West, true, true);

        var guards = LevelGuards.Of([floor, deck, table, wardrobe], [ramp], new LevelMeasures());

        Assert.Equal([(2f, 4.8f)], guards.Select(guard => (guard.X0, guard.Y0)));
    }

    private sealed record Reached(SortedDictionary<float, int> Heights, HashSet<string> High, HashSet<string> Outside);

    private static Reached Reach(LevelPlan plan, IReadOnlyList<LevelBox> guards)
    {
        var (width, depth) = ((int)(plan.Level.Width / Step), (int)(plan.Level.Depth / Step));

        // Per ogni punto, ciò che lo tocca: dove stanno i piedi non c'è, e la cima su cui si starebbe, con ciò che è.
        var solids = new List<(float From, float To, float Top, string What)>[width, depth];
        for (var x = 0; x < width; x++)
        {
            for (var z = 0; z < depth; z++)
            {
                solids[x, z] = [];
            }
        }

        foreach (var (box, isGuard) in plan.Boxes.Select(box => (box, false)).Concat(guards.Select(box => (box, true))))
        {
            Each(box.X0, box.Z0, box.X1, box.Z1, (x, z) =>
                solids[x, z].Add((box.Y0 - Body, box.Y1, box.Y1, isGuard ? "sopra" : box.Walk ? "cosa" : "pavimento")));
        }

        foreach (var ramp in plan.Ramps)
        {
            Each(ramp.X0, ramp.Z0, ramp.X1, ramp.Z1, (x, z) =>
            {
                var top = ramp.HeightAt(Math.Clamp((x + 0.5f) * Step, ramp.X0, ramp.X1), Math.Clamp((z + 0.5f) * Step, ramp.Z0, ramp.Z1));
                solids[x, z].Add((ramp.Y0 - Body, top, top, "scala"));
            });
        }

        var free = new (float From, float To, string On)[width, depth][];
        var best = new float[width, depth][];
        for (var x = 0; x < width; x++)
        {
            for (var z = 0; z < depth; z++)
            {
                var (parts, at, on) = (new List<(float, float, string)>(), float.NegativeInfinity, "niente");
                foreach (var (from, to, _, what) in solids[x, z].OrderBy(solid => solid.From))
                {
                    if (from > at + 0.01f)
                    {
                        parts.Add((at, from, on));
                    }

                    (at, on) = to > at + 0.01f ? (to, what) : MathF.Abs(to - at) <= 0.01f && what is "pavimento" or "scala" ? (at, what) : (at, on);
                }

                parts.Add((at, float.PositiveInfinity, on));
                free[x, z] = [.. parts];
                best[x, z] = [.. parts.Select(_ => float.NegativeInfinity)];
            }
        }

        // Dovunque si può cominciare: l'inizio se c'è, se no ogni pavimento basso (un edificio da solo).
        var waiting = new PriorityQueue<(int X, int Z, int Part), float>();
        if (plan.Start is { } start)
        {
            Arrive((int)(start.X / Step), (int)(start.Z / Step), start.Y + 0.1f, start.Y + 0.1f);
        }
        else
        {
            for (var x = 0; x < width; x++)
            {
                for (var z = 0; z < depth; z++)
                {
                    if (free[x, z].Any(part => part.From == 0f && part.On == "pavimento"))
                    {
                        Arrive(x, z, 0.1f, 0.1f);
                    }
                }
            }
        }

        var isOpen = plan.Start is null;
        var reached = new Reached([], [], []);
        while (waiting.TryDequeue(out var here, out var minus))
        {
            if (-minus < best[here.X, here.Z][here.Part])
            {
                continue;
            }

            foreach (var (x, z) in new[] { (here.X + 1, here.Z), (here.X - 1, here.Z), (here.X, here.Z + 1), (here.X, here.Z - 1) })
            {
                if (x >= 0 && z >= 0 && x < width && z < depth)
                {
                    Arrive(x, z, free[here.X, here.Z][here.Part].From, -minus);
                }
                else if (!isOpen && !plan.Markers.Any(marker => marker.Kind == LevelMarkerKind.Exit && marker.Cells.Contains(((int)(here.X * Step), (int)(here.Z * Step)))))
                {
                    reached.Outside.Add($"({here.X * Step}, {here.Z * Step}) a {-minus:0.00}");
                }
            }
        }

        for (var x = 0; x < width; x++)
        {
            for (var z = 0; z < depth; z++)
            {
                for (var part = 0; part < free[x, z].Length; part++)
                {
                    if (best[x, z][part] == float.NegativeInfinity)
                    {
                        continue;
                    }

                    var (on, height) = (free[x, z][part].On, free[x, z][part].From);
                    if (float.IsFinite(height))
                    {
                        var rounded = MathF.Round(height * 4f) / 4f;
                        reached.Heights[rounded] = reached.Heights.GetValueOrDefault(rounded) + 1;
                    }
                    else if (!isOpen)
                    {
                        reached.Outside.Add($"({x * Step}, {z * Step}), nel vuoto");
                    }

                    // Alto vuol dire rispetto a un pavimento, una scala o un soppalco a cui porta.
                    if (on == "sopra" || (on == "cosa" && !IsLow(plan, height)))
                    {
                        reached.High.Add($"({x * Step}, {z * Step}) a {height:0.00}, su {on}");
                    }
                }
            }
        }

        return reached;

        void Each(float x0, float z0, float x1, float z1, Action<int, int> act)
        {
            for (var x = Math.Max(0, (int)MathF.Floor(((x0 - Half) / Step) - 0.5f)); x < width && ((x + 0.5f) * Step) - Half < x1; x++)
            {
                for (var z = Math.Max(0, (int)MathF.Floor(((z0 - Half) / Step) - 0.5f)); z < depth && ((z + 0.5f) * Step) - Half < z1; z++)
                {
                    if (((x + 0.5f) * Step) + Half > x0 && ((z + 0.5f) * Step) + Half > z0)
                    {
                        act(x, z);
                    }
                }
            }
        }

        // Da un posto accanto, a ogni quota da lowest a height: ci si arriva, o la si perde cadendo; e da dove ci si posa si risale di un salto.
        void Arrive(int x, int z, float lowest, float height)
        {
            for (var part = 0; part < free[x, z].Length; part++)
            {
                var (from, to, _) = free[x, z][part];
                if (height < from - 0.01f || lowest > to + 0.01f)
                {
                    continue;
                }

                var most = MathF.Min(to, MathF.Max(height, from + Jump));
                if (most > best[x, z][part] + 0.001f)
                {
                    best[x, z][part] = most;
                    waiting.Enqueue((x, z, part), -most);
                }
            }
        }
    }

    // Su una cosa bassa, contata da terra o dal soppalco a cui porta una scala; o sul soppalco.
    private static bool IsLow(LevelPlan plan, float height) =>
        plan.Ramps.Select(ramp => ramp.Y1).Append(0f).Any(floor => height > floor - 0.02f && height < floor + 1.06f) || height < 0f;
}
