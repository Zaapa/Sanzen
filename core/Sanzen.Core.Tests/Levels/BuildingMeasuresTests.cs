using System.Numerics;
using Sanzen.Core.Levels;
using Sanzen.Core.Models;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Levels;

/// <summary>
/// Le misure degli interni (SNZ-109, ARCHITETTURA §7.5) su ogni <c>tipo edificio</c> del gioco: ciò che <see cref="LevelCheck"/>
/// non guarda perché riguarda gli arredi. Fra gli arredi si passa con 2 m, a ogni piano, e all'altezza della camera non c'è
/// niente a mezz'aria, nemmeno ciò che non la ferma. I 2 m di una porta sono quelli del vano: le ante aperte, che fermano chi
/// cammina (SNZ-126), ne tolgono, e hanno una misura loro. Soffitti, scale e parapetti li guarda LevelCheck.
/// </summary>
public class BuildingMeasuresTests
{
    private const float Step = 0.1f;

    // Mezzo passaggio di 2 m, meno un dito: chi cammina è un cerchio largo così.
    private const float Half = 0.99f;

    // Fin dove si arriva con la mano, dal mezzo del passaggio; e gli arredi che fanno un gruppo solo, come un tavolo e le sue sedie.
    private const float Reach = 1.6f;
    private const float Together = 0.6f;

    // Quanto resta almeno fra le due ante aperte: il corpo, largo 0,8 m, e 20 cm per parte.
    private const string Leaf = "porta_anta";
    private const float BetweenLeaves = 1.2f;

    private const int InteriorSide = 12;
    private const float RailHeight = 1f;

    // A che altezza sta la camera sopra i piedi, e quanto sta lontana dai muri.
    private const float CameraLow = 1.9f;
    private const float CameraHigh = 2.35f;
    private const float FromWalls = 1f;

    private static readonly string Folder = Path.Combine(RepositoryPaths.Root, "gioco", "livelli", "edifici");

    // Il vetro è un pezzo a parte, che si chiama come il suo telaio e sta nello stesso posto; quello della finestra alta è lo
    // stesso della finestra, mezzo metro più su.
    private const string Glass = "_vetro";
    private const string TallWindow = "finestra_alta";

    private static readonly Dictionary<string, BlockModel> Models = [];

    public static TheoryData<string> Buildings => [.. Directory.EnumerateFiles(Folder).Select(path => Path.GetFileNameWithoutExtension(path))];

    [Theory]
    [MemberData(nameof(Buildings))]
    public void ABuilding_CanBeLivedIn(string name)
    {
        var problems = Problems(Text(name), name);

        Assert.True(problems.Count == 0, string.Join('\n', problems));
    }

    [Theory]
    [InlineData("bottega_fabbro", "armadio 8 0 10 0", "non si arriva a")]
    [InlineData("bottega_fabbro", "muro_legno 2 0 13 0 scala 1.5", "non si arriva alla scala")]
    [InlineData("bottega_fabbro", "armadio 4.7 4.5 5.8 0\narmadio 4.7 4.5 7.2 0", "non si arriva a")]
    [InlineData("bottega_fabbro", "trave 9 1.6 11 0", "all'altezza della camera")]
    [InlineData("bottega_fabbro", "trave 9 6.1 6.5 0", "all'altezza della camera")]
    [InlineData("bottega_erborista", "armadio 4.4 0 11.6 0", "non si arriva a")]
    [InlineData("fucina", "trave 5 1.6 13 0", "all'altezza della camera")]
    [InlineData("laboratorio", "muro_legno 12.5 0 5 0 scala 1.5", "non si arriva alla scala")]
    [InlineData("casa", "porta_anta 8.5 0 2.5 90", "fra le ante restano")]
    [InlineData("casa", "muro_legno 10 0 12.5 0 scala 2", "non si arriva a")]
    public void AnInteriorWithADefect_IsStopped(string name, string copies, string problem)
    {
        var text = Text(name);

        Assert.Contains(Problems(text.Replace("\ncopie\n", $"\ncopie\n{copies}\n"), name), one => one.Contains(problem, StringComparison.Ordinal));
    }

    // Ogni finestra e ogni vetrata ha il suo vetro: toltone uno qualsiasi, la prova lo dice. Un edificio senza finestre (SNZ-197),
    // come la bottega chiusa che fa da sfondo, non ha vetri da togliere né telai senza vetro: passa.
    [Theory]
    [MemberData(nameof(Buildings))]
    public void AMissingPane_IsStopped(string name) => EachPaneIsMissed(Text(name), name);

    // Il corpo pieno senza finestre né uscita (SNZ-197): niente vetri, e la prova non lo segnala.
    [Fact]
    public void ABuilding_WithoutWindowsOrExits_HasNoMissingPane() => Assert.Equal(0, EachPaneIsMissed(TextOf(12, 12, []), "finto"));

    // Una finestra col suo vetro, nell'edificio finto: tolto il vetro, la prova lo dice ancora.
    [Fact]
    public void AWindowWithoutItsPane_IsStillStopped() =>
        Assert.Equal(1, EachPaneIsMissed(TextOf(12, 12, ["nord 6"], copies: "finestra 6.5 1 3.5 0\nfinestra_vetro 6.5 1 3.5 0"), "finto"));

    // Con tutti i vetri al loro posto non manca niente; toltone uno, manca proprio quello. Dice quanti vetri ha provato a togliere.
    private static int EachPaneIsMissed(string text, string name)
    {
        var lines = text.Split('\n');
        var panes = Enumerable.Range(0, lines.Length).Where(at => lines[at].Split(' ')[0].EndsWith(Glass, StringComparison.Ordinal)).ToList();

        Assert.Empty(MissingPanes(LevelSample.Load(($"{name}.livello", text)).Value.PlanOf(name)));
        Assert.All(panes, pane => Assert.Single(MissingPanes(LevelSample.Load(($"{name}.livello", string.Join('\n', lines.Where((_, at) => at != pane)))).Value.PlanOf(name))));
        return panes.Count;
    }

    // Più uscite (SNZ-140): l'interno resta nella pianta e si ferma alle uscite, in qualunque ordine e su qualunque lato.
    [Theory]
    [InlineData(12, 12, "nord 6", "sud 6")]
    [InlineData(12, 12, "sud 6", "nord 6")]
    [InlineData(12, 12, "nord 6", "est 5")]
    [InlineData(12, 12, "est 5", "nord 6")]
    [InlineData(12, 12, "ovest 3", "sud 8")]
    [InlineData(12, 12, "sud 8", "ovest 3")]
    [InlineData(12, 12, "nord 3", "sud 9", "est 5")]
    [InlineData(12, 12, "ovest 4", "est 4")]
    public void AnInterior_WithMoreExits_IsMeasuredInItsPlan(int width, int depth, params string[] exits)
    {
        var inside = InteriorOf(PlanOf(width, depth, exits));

        Assert.Equal(width * depth, inside.Count);
        Assert.Empty(InteriorProblems(inside));
    }

    [Theory]
    [InlineData(12, 8, "nord 6", "sud 6")]
    [InlineData(8, 12, "nord 4", "est 5")]
    [InlineData(11, 12, "sud 3", "ovest 3")]
    public void ATooNarrowInterior_WithMoreExits_IsStillFound(int width, int depth, params string[] exits) =>
        Assert.Contains(InteriorProblems(InteriorOf(PlanOf(width, depth, exits))), one => one.StartsWith("l'interno è", StringComparison.Ordinal));

    // Un interno chiuso a metà da un muro, che l'uscita non apre, è troppo stretto anche con la seconda porta.
    [Fact]
    public void AnUnreachableHalf_WithMoreExits_IsStillFound() =>
        Assert.Contains(InteriorProblems(InteriorOf(PlanOf(12, 12, ["nord 6", "sud 6"], partition: 7))), one => one.StartsWith("l'interno è", StringComparison.Ordinal));

    // La casa con una seconda porta, a sud, scritta dopo la sua (la prova dell'arredo parte dalla prima): stesse misure di prima, e gli arredi che non si raggiungono si trovano ancora.
    [Fact]
    public void AHouse_WithASecondDoor_IsMeasuredAsBefore()
    {
        var text = WithSouthDoor(Text("casa"));

        Assert.Equal(Problems(Text("casa"), "casa"), Problems(text, "casa"));
        Assert.Equal(InteriorOf(LevelSample.Load(("casa.livello", Text("casa"))).Value.PlanOf("casa")), InteriorOf(LevelSample.Load(("casa.livello", text)).Value.PlanOf("casa")));
        Assert.Contains(Problems(text.Replace("\ncopie\n", "\ncopie\nmuro_legno 10 0 12.5 0 scala 2\n"), "casa"), one => one.Contains("non si arriva a", StringComparison.Ordinal));
    }

    // LevelCheck guarda tutte le uscite, non la prima: un edificio a due porte, su lati opposti o adiacenti, è a posto, e uno col muro al posto di una porta no.
    [Theory]
    [InlineData("nord 6", "sud 6")]
    [InlineData("est 5", "nord 6")]
    [InlineData("ovest 3", "sud 8", "est 5")]
    public void ABuilding_WithMoreExits_PassesTheLevelCheck(params string[] exits) => Assert.Empty(LevelCheck.Check(PlanOf(12, 12, exits)));

    [Fact]
    public void ABuilding_WithAWallInASecondExit_IsStoppedByTheLevelCheck() =>
        Assert.Contains(LevelCheck.Check(PlanOf(12, 12, ["nord 6", "sud 6"], closed: true)), error => error.Code == LevelRuleCodes.Door);

    // Le ante sono facoltative (SNZ-196): un edificio con l'uscita e senza ante, come una bottega con la tendina, ha le sue misure e basta.
    [Fact]
    public void ABuilding_WithAnExitAndNoLeaves_Passes() => Assert.Empty(Problems(TextOf(12, 12, ["nord 6"]), "finto"));

    // Un edificio senza porta è solo da vedere, come in LevelCheck: la prova non lo misura e non si ferma.
    [Fact]
    public void ABuilding_WithoutExits_IsOnlyToBeSeen() => Assert.Empty(Problems(TextOf(12, 12, []), "finto"));

    // L'uscita nord 6 sta nelle celle 9 e 10, come quella della casa nelle 7 e 8: lì le sue ante, ma una sola.
    [Fact]
    public void ABuilding_WithASingleLeaf_IsStopped() =>
        Assert.Contains(Problems(TextOf(12, 12, ["nord 6"], copies: "porta_anta 9.1875 0 3.5 90"), "finto"), one => one.Contains("una sola anta", StringComparison.Ordinal));

    private static string WithSouthDoor(string text)
    {
        var lines = text.Split('\n');
        var start = 0;
        for (var at = 0; at < lines.Length; at++)
        {
            if (lines[at].StartsWith("strato ", StringComparison.Ordinal))
            {
                start = at;
                var layer = int.Parse(lines[at][7..], System.Globalization.CultureInfo.InvariantCulture);
                if (layer <= 3)
                {
                    var row = lines[at + 1 + 15].ToCharArray();
                    row[11] = row[12] = layer == 0 ? 's' : '.';
                    lines[at + 1 + 15] = new string(row);
                }
            }
        }

        Assert.True(start > 0);
        var joined = string.Join('\n', lines);
        return joined.Replace("uscita nord 7 1 2", "uscita nord 7 1 2\nuscita sud 11 1 15");
    }

    // Un edificio finto: una sala di width × depth con un anello di muri e un margine di prato di 3 celle intorno, a ogni lato un'uscita larga 2.
    private static LevelPlan PlanOf(int width, int depth, string[] exits, int partition = 0, bool closed = false)
    {
        var library = LevelSample.Load(("finto.livello", TextOf(width, depth, exits, partition, closed)));
        Assert.Empty(library.Errors);
        return library.Value.PlanOf("finto");
    }

    private static string TextOf(int width, int depth, string[] exits, int partition = 0, bool closed = false, string copies = "")
    {
        const int margin = 3;
        var (columns, rows) = (width + 2 + (2 * margin), depth + 2 + (2 * margin));
        var gaps = exits.Select(one => one.Split(' ')).Select(parts => (Side: parts[0], At: int.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture))).ToList();
        var (left, top, right, bottom) = (margin, margin, margin + width + 1, margin + depth + 1);
        string Cell(int layer, int x, int z)
        {
            var onRing = x >= left && x <= right && z >= top && z <= bottom && (x == left || x == right || z == top || z == bottom);
            var inGap = gaps.Take(closed ? gaps.Count - 1 : gaps.Count).Any(gap => gap.Side switch
            {
                "nord" => z == top && x >= left + gap.At && x < left + gap.At + 2,
                "sud" => z == bottom && x >= left + gap.At && x < left + gap.At + 2,
                "ovest" => x == left && z >= top + gap.At && z < top + gap.At + 2,
                _ => x == right && z >= top + gap.At && z < top + gap.At + 2,
            });
            var cut = partition > 0 && x == left + partition && z > top && z < bottom;
            return layer == 0 || (layer == 5 && x >= left && x <= right && z >= top && z <= bottom) ? "#" : layer <= 4 && ((onRing && !inGap) || cut) ? "M" : ".";
        }

        var layers = string.Join('\n', Enumerable.Range(0, 6).Select(layer => $"strato {layer}\n" + string.Join('\n', Enumerable.Range(0, rows).Select(z => string.Concat(Enumerable.Range(0, columns).Select(x => Cell(layer, x, z)))))));
        var markers = string.Join('\n', gaps.Select(gap => gap.Side switch
        {
            "nord" => $"uscita nord {left + gap.At} 1 {top}",
            "sud" => $"uscita sud {left + gap.At} 1 {bottom}",
            "ovest" => $"uscita ovest {left} 1 {top + gap.At}",
            _ => $"uscita est {right} 1 {top + gap.At}",
        }));
        var copied = copies.Length > 0 ? $"copie\n{copies}\n\n" : string.Empty;
        return $"sanzen-livello 1\nnome finto\ntipo edificio\ndimensioni {columns} 6 {rows}\n\nlegenda\n# pavimento_pietra_scura\nM muro_pietra_scura\n\n{layers}\n\n{copied}marcatori\n{markers}\n";
    }

    private static string Text(string name) => File.ReadAllText(Path.Combine(Folder, name + LevelLibrary.Extension)).ReplaceLineEndings("\n");

    private static List<string> Problems(string text, string name)
    {
        var library = LevelSample.Load(($"{name}.livello", text));
        Assert.Empty(library.Errors);
        var plan = library.Value.PlanOf(name);
        var problems = new List<string>();

        // Un edificio senza porta è solo da vedere, come uno sfondo (LevelCheck): non ha un interno da misurare.
        var door = plan.Markers.FirstOrDefault(marker => marker.Kind == LevelMarkerKind.Exit);
        if (door is null)
        {
            return problems;
        }

        var inside = InteriorOf(plan);
        problems.AddRange(InteriorProblems(inside));

        // Le ante sono facoltative, come la porta con la tendina delle botteghe (SNZ-141); se ci sono, sono due.
        var leaves = plan.Pieces.Where(placed => placed.Piece.Id.Value == Leaf).SelectMany(BoxesOf).Select(box => new Area(box.Low.X, box.Low.Z, box.High.X, box.High.Z)).ToList();
        if (leaves.Count == 1)
        {
            problems.Add($"{name} ha una sola anta");
        }

        problems.AddRange(from one in leaves
                          from other in leaves
                          where one.X0 < other.X0 && one.Gap(other) < BetweenLeaves
                          select $"fra le ante restano {one.Gap(other)} m");

        var rooms = inside.Select(cell => new Area(cell.X, cell.Z, cell.X + 1, cell.Z + 1))
            .Concat(plan.Markers.Where(marker => marker.Kind == LevelMarkerKind.Exit).SelectMany(marker => marker.Cells).Select(cell => new Area(cell.X, cell.Z, cell.X + 1, cell.Z + 1))).ToList();
        var (doorX, doorZ) = (door.Cells.Average(cell => cell.X + 0.5f), door.Cells.Average(cell => cell.Z + 0.5f));
        LookAround(0f, new Vector2(doorX, doorZ), rooms);
        foreach (var ramp in plan.Ramps)
        {
            var stairs = new Area(ramp.X0, ramp.Z0, ramp.X1, ramp.Z1);
            var deck = plan.Boxes.Where(box => box.Walk && MathF.Abs(box.Y1 - ramp.Y1) < 0.01f && box.Y1 - box.Y0 < 1f).Select(box => new Area(box.X0, box.Z0, box.X1, box.Z1));
            LookAround(ramp.Y1, End(ramp, true), [.. deck, stairs]);
        }

        problems.AddRange(from placed in plan.Pieces
                          where placed.Piece.Id.Value == "ringhiera" && BoxesOf(placed).Max(box => box.High.Y) - placed.Y < RailHeight
                          select $"la ringhiera in {placed.X} {placed.Z} è bassa");
        problems.AddRange(MissingPanes(plan));
        return problems;

        // Un piano: dove si passa, che cosa si raggiunge, che cosa pende.
        void LookAround(float floor, Vector2 start, List<Area> floors)
        {
            var solid = plan.Boxes.Where(box => box.Walk && box.Y0 < floor + 1.8f && box.Y1 > floor + 0.1f && !leaves.Any(leaf => leaf.IsSame(box))).ToList();
            var stairs = plan.Ramps.Where(ramp => MathF.Abs(ramp.Y0 - floor) < 0.1f).ToList();
            var stops = solid.Select(box => new Area(box.X0, box.Z0, box.X1, box.Z1)).Concat(stairs.Select(ramp => new Area(ramp.X0, ramp.Z0, ramp.X1, ramp.Z1))).ToList();
            var free = Walked(start, at => floors.Any(area => area.Distance(at) <= 0f) && stops.All(stop => stop.Distance(at) >= Half));

            foreach (var ramp in stairs.Where(ramp => !free.Any(at => Vector2.Distance(at, End(ramp, false)) < 2f * Step)))
            {
                problems.Add($"a {floor} m non si arriva alla scala in {ramp.X0} {ramp.Z0}");
            }

            var groups = Groups(from placed in plan.Pieces
                                where placed.Piece.BlocksWalk && placed.Piece.Id.Value != Leaf && MathF.Abs(placed.Y - floor) < 0.1f && floors.Any(area => area.Distance(new Vector2(placed.X, placed.Z)) <= 0f)
                                    && plan.Level.Copies.Any(copy => (copy.X, copy.Z) == (placed.X, placed.Z))
                                from box in BoxesOf(placed)
                                where box.Low.Y <= floor + 0.1f
                                select (placed, new Area(box.Low.X, box.Low.Z, box.High.X, box.High.Z)));
            problems.AddRange(from things in groups
                              where !things.Any(thing => free.Any(at => thing.Area.Distance(at) <= Reach))
                              select $"a {floor} m non si arriva a {string.Join(", ", things.Select(thing => $"{thing.Piece.Piece.Id.Value} {thing.Piece.X} {thing.Piece.Z}"))}");

            var tall = plan.Boxes.Where(box => box.Camera && box.Y0 < floor + CameraLow && box.Y1 > floor + CameraLow).Select(box => new Area(box.X0, box.Z0, box.X1, box.Z1)).ToList();
            problems.AddRange((from placed in plan.Pieces
                               where !placed.Piece.BlocksCamera && placed.Piece.Model is not null
                               from cube in ModelOf(placed.Piece.Model!).Cubes
                               let space = SpaceOf(placed, cube)
                               where space.Low.Y < floor + CameraHigh && space.High.Y > floor + CameraLow
                               let middle = new Vector2(space.Low.X + space.High.X, space.Low.Z + space.High.Z) / 2f
                               where floors.Any(area => area.Distance(middle) <= 0f) && tall.All(wall => wall.Distance(middle) >= FromWalls)
                               select $"a {floor} m {placed.Piece.Id.Value} in {placed.X} {placed.Z} è all'altezza della camera").Distinct());
        }
    }

    private static List<string> MissingPanes(LevelPlan plan)
    {
        var glasses = LevelSample.Content.Pieces.All.Select(piece => piece.Id.Value).Where(id => id.EndsWith(Glass, StringComparison.Ordinal)).ToHashSet();
        return [.. from frame in plan.Pieces
                   let id = frame.Piece.Id.Value
                   let pane = (id == TallWindow ? "finestra" : id) + Glass
                   let height = frame.Y + (id == TallWindow ? 0.5f : 0f)
                   where glasses.Contains(pane) && !plan.Pieces.Any(placed => placed.Piece.Id.Value == pane && placed.Degrees == frame.Degrees
                       && Vector3.Distance(new Vector3(placed.X, placed.Y, placed.Z), new Vector3(frame.X, height, frame.Z)) < 0.01f)
                   select $"manca il vetro di {id} in {frame.X} {frame.Y} {frame.Z}"];
    }

    // Il mezzo del pianerottolo, in cima o in fondo a una scala.
    private static Vector2 End(LevelRamp ramp, bool top)
    {
        var middle = new Vector2(ramp.X0 + ramp.X1, ramp.Z0 + ramp.Z1) / 2f;
        var up = ramp.Up switch { LevelSide.North => -Vector2.UnitY, LevelSide.South => Vector2.UnitY, LevelSide.West => -Vector2.UnitX, _ => Vector2.UnitX };
        return middle + ((top ? up : -up) * ((ramp.Length / 2f) + Half));
    }

    /// <summary>
    /// L'interno: dalla prima uscita verso dentro, dove al pianterreno non c'è un muro, dentro la pianta del luogo e senza passare
    /// da nessuna uscita, in qualunque ordine e su qualunque lato stiano.
    /// </summary>
    private static HashSet<(int X, int Z)> InteriorOf(LevelPlan plan)
    {
        var exits = plan.Markers.Where(marker => marker.Kind == LevelMarkerKind.Exit).ToList();
        var door = exits[0];
        var walls = plan.Level.Cells.Where(cell => cell.Layer == 1).Select(cell => (cell.X, cell.Z)).ToHashSet();
        var doors = exits.SelectMany(marker => marker.Cells).ToHashSet();
        var (stepX, stepZ) = door.Side switch { LevelSide.North => (0, 1), LevelSide.South => (0, -1), LevelSide.West => (1, 0), _ => (-1, 0) };
        var first = door.Cells.First();
        return Inside(first.X + stepX, first.Z + stepZ, (x, z) => x >= 0 && z >= 0 && x < plan.Level.Width && z < plan.Level.Depth && !walls.Contains((x, z)) && !doors.Contains((x, z)));
    }

    private static List<string> InteriorProblems(HashSet<(int X, int Z)> inside)
    {
        var (width, depth) = (inside.Max(cell => cell.X) - inside.Min(cell => cell.X) + 1, inside.Max(cell => cell.Z) - inside.Min(cell => cell.Z) + 1);
        return width < InteriorSide || depth < InteriorSide ? [$"l'interno è {width} × {depth}"] : [];
    }

    private static HashSet<(int X, int Z)> Inside(int x, int z, Func<int, int, bool> free)
    {
        var found = new HashSet<(int X, int Z)> { (x, z) };
        var queue = new Queue<(int X, int Z)>(found);
        while (queue.TryDequeue(out var cell))
        {
            foreach (var next in new[] { (X: cell.X + 1, cell.Z), (X: cell.X - 1, cell.Z), (cell.X, Z: cell.Z + 1), (cell.X, Z: cell.Z - 1) }.Where(next => free(next.X, next.Z) && found.Add(next)))
            {
                queue.Enqueue(next);
            }
        }

        return found;
    }

    // Dove arriva il mezzo del cerchio, a passi di 10 cm.
    private static List<Vector2> Walked(Vector2 start, Func<Vector2, bool> free) =>
        free(start) ? [.. Inside(0, 0, (x, z) => free(start + (new Vector2(x, z) * Step))).Select(cell => start + (new Vector2(cell.X, cell.Z) * Step))] : [];

    private static List<List<(PlacedPiece Piece, Area Area)>> Groups(IEnumerable<(PlacedPiece Piece, Area Area)> things)
    {
        var groups = new List<List<(PlacedPiece Piece, Area Area)>>();
        foreach (var thing in things)
        {
            var near = groups.Where(group => group.Any(other => other.Area.Gap(thing.Area) < Together)).ToList();
            groups.RemoveAll(near.Contains);
            groups.Add([thing, .. near.SelectMany(group => group)]);
        }

        return groups;
    }

    private static BlockModel ModelOf(string model)
    {
        if (!Models.TryGetValue(model, out var known))
        {
            Models[model] = known = BlockModelReader.Read(model, File.ReadAllText(Path.Combine(RepositoryPaths.Models, model + ".bbmodel"))).Value;
        }

        return known;
    }

    // Le scatole che fermano, girate al quarto più vicino come fa LevelPlanner.
    private static IEnumerable<(Vector3 Low, Vector3 High)> BoxesOf(PlacedPiece placed) =>
        from box in placed.Piece.Boxes ?? [[-0.5, 0.0, -0.5, 0.5, 1.0, 0.5]]
        let place = PlaceOf(placed, 90f * MathF.Round(placed.Degrees / 90f), 1f)
        let one = Vector3.Transform(new Vector3((float)box[0], (float)box[1], (float)box[2]), place)
        let other = Vector3.Transform(new Vector3((float)box[3], (float)box[4], (float)box[5]), place)
        select (Vector3.Min(one, other), Vector3.Max(one, other));

    private static Matrix4x4 PlaceOf(PlacedPiece placed, float degrees, float unit) =>
        Matrix4x4.CreateScale(placed.Scale * unit) * Matrix4x4.CreateRotationY(float.DegreesToRadians(degrees)) * Matrix4x4.CreateTranslation(placed.X, placed.Y, placed.Z);

    /// <summary>Lo spazio dritto attorno a un cubo del pezzo, nel luogo.</summary>
    private static (Vector3 Low, Vector3 High) SpaceOf(PlacedPiece placed, ModelCube cube)
    {
        var turn = Matrix4x4.CreateRotationX(float.DegreesToRadians(cube.Rotation.X)) * Matrix4x4.CreateRotationY(float.DegreesToRadians(cube.Rotation.Y)) * Matrix4x4.CreateRotationZ(float.DegreesToRadians(cube.Rotation.Z));
        var place = PlaceOf(placed, placed.Degrees, 1f / 16f);
        var corners = (from x in new[] { cube.From.X, cube.To.X }
                       from y in new[] { cube.From.Y, cube.To.Y }
                       from z in new[] { cube.From.Z, cube.To.Z }
                       select Vector3.Transform(Vector3.Transform(new Vector3(x, y, z) - cube.Origin, turn) + cube.Origin, place)).ToList();
        return (corners.Aggregate(Vector3.Min), corners.Aggregate(Vector3.Max));
    }

    private readonly record struct Area(float X0, float Z0, float X1, float Z1)
    {
        public float Distance(Vector2 at) => new Vector2(MathF.Max(0f, MathF.Max(X0 - at.X, at.X - X1)), MathF.Max(0f, MathF.Max(Z0 - at.Y, at.Y - Z1))).Length();

        public bool IsSame(LevelBox box) => MathF.Abs(X0 - box.X0) + MathF.Abs(Z0 - box.Z0) + MathF.Abs(X1 - box.X1) + MathF.Abs(Z1 - box.Z1) < 0.01f;

        public float Gap(Area other) => new Vector2(MathF.Max(0f, MathF.Max(X0 - other.X1, other.X0 - X1)), MathF.Max(0f, MathF.Max(Z0 - other.Z1, other.Z0 - Z1))).Length();
    }
}
