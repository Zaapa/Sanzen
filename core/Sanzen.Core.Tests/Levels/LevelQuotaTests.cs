using Sanzen.Core.Data.Validation;
using Sanzen.Core.Levels;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Levels;

/// <summary>
/// Gli edifici a quote diverse (SNZ-143, ARCHITETTURA §7.5): la riga di <c>edifici</c> può dire una quota, in metri interi, e
/// tutto l'edificio sale con lui; senza quota, tutto come prima. I controlli valgono anche lassù.
/// </summary>
public class LevelQuotaTests
{
    // Una parete di 4 con una porta, un pavimento, una cassa, una torcia sul muro e una luce: tutto ciò che una quota sposta.
    private const string Hut = """
        sanzen-livello 1
        nome capanna
        tipo edificio
        dimensioni 4 3 2
        legenda
        m muro_legno 0
        f finestra
        s solaio_legno
        strato 0
        ssss
        ssss
        strato 1
        m..f
        ....
        copie
        cassa 3.5 0 1.5 0
        torcia 0.5 1 1.25 180
        marcatori
        uscita nord 1 1 0
        baule 0 1 1
        luce 3 2 1 1.5 6
        """;

    private const string TrialFile = "prova/quote_campione.livello";

    // ---------------------------------------------------------------- la riga

    [Theory]
    [InlineData("capanna 1 1 90", 0)]
    [InlineData("capanna 1 1 90 quota 0", 0)]
    [InlineData("capanna 1 1 90 quota 3", 3)]
    [InlineData("capanna 1 1 90 quota 31", 31)]
    public void ABuildingLine_MaySayAQuota(string line, int quota)
    {
        var errors = new List<ContentError>();
        var level = LevelReader.Read("prova/sala.livello", RoomWith(line), errors);

        Assert.Empty(errors);
        Assert.Equal(new LevelBuilding("capanna", 1, 1, 1, 83) { Quota = quota }, Assert.Single(level!.Buildings));
    }

    [Theory]
    [InlineData("capanna 1 1 90 quota")]
    [InlineData("capanna 1 1 90 quota -1")]
    [InlineData("capanna 1 1 90 quota 2.5")]
    [InlineData("capanna 1 1 90 quota 32")]
    [InlineData("capanna 1 1 90 quota NaN")]
    [InlineData("capanna 1 1 90 3")]
    [InlineData("capanna 1 1 90 altezza 3")]
    [InlineData("capanna 1 1 90 quota 3 quota 3")]
    public void AWrongQuota_NamesFileAndLine(string line)
    {
        var errors = new List<ContentError>();

        Assert.Null(LevelReader.Read("prova/sala.livello", RoomWith(line), errors));
        Assert.Contains(errors, error => error.File == "prova/sala.livello:83" && error.Code == LevelErrorCodes.Line);
    }

    // ---------------------------------------------------------------- il piano

    // Celle, copie, luci, scatole e marcatori salgono tutti della quota; il prato resta dov'era.
    [Theory]
    [InlineData(0)]
    [InlineData(90)]
    [InlineData(180)]
    [InlineData(270)]
    public void EverythingOfABuilding_GoesUpWithIt(int degrees)
    {
        var low = LevelSample.Plan(Meadow($"edifici\ncapanna 2 1 {degrees}"), ("capanna.livello", Hut));
        var high = LevelSample.Plan(Meadow($"edifici\ncapanna 2 1 {degrees} quota 3"), ("capanna.livello", Hut));

        Assert.Equal(Mine(low.Pieces, 0f), Mine(high.Pieces, 3f));
        Assert.Equal(low.Lights.Select(light => light with { Y = light.Y + 3f }), high.Lights);
        Assert.Equal(low.Markers.Select(marker => marker with { Layer = marker.Layer + 3 }), high.Markers);
        Assert.Equal(
            low.Boxes.Where(box => box.Y0 >= -0.5f).Select(box => box with { Y0 = box.Y0 + 3f, Y1 = box.Y1 + 3f }).OrderBy(Key),
            high.Boxes.Where(box => box.Y0 >= 2.5f).OrderBy(Key));

        // Il prato sotto l'edificio c'è ancora: a terra non c'era più, perché il pavimento ne prendeva il posto.
        Assert.Equal(64, high.Pieces.Count(placed => placed.Piece.Id.Value == "terreno_erba"));
        Assert.Equal(56, low.Pieces.Count(placed => placed.Piece.Id.Value == "terreno_erba"));

        static IEnumerable<PlacedPiece> Mine(IEnumerable<PlacedPiece> pieces, float lift) =>
            pieces.Where(placed => placed.InBuilding).Select(placed => placed with { Y = placed.Y - lift });

        static string Key(LevelBox box) => FormattableString.Invariant($"{box.X0} {box.Y0} {box.Z0} {box.X1} {box.Y1} {box.Z1} {box.Walk} {box.Camera}");
    }

    // Una quota 0 scritta è come nessuna quota: lo stesso piano, al bit.
    [Fact]
    public void QuotaZero_IsNoQuota()
    {
        var none = LevelSample.Plan(Meadow("edifici\ncapanna 2 1 90"), ("capanna.livello", Hut));
        var zero = LevelSample.Plan(Meadow("edifici\ncapanna 2 1 90 quota 0"), ("capanna.livello", Hut));

        Assert.Equal(none.Pieces, zero.Pieces);
        Assert.Equal(none.Boxes, zero.Boxes);
        Assert.Equal(none.Guards, zero.Guards);
        Assert.Equal(none.Lights, zero.Lights);
        Assert.Equal(none.Markers, zero.Markers);
    }

    // ---------------------------------------------------------------- i controlli della riga

    [Theory]
    [InlineData("capanna 2 1 0\ncapanna 2 1 0 quota 3", null)]
    [InlineData("capanna 2 1 0\ncapanna 2 1 0 quota 1", LevelErrorCodes.Overlap)]
    [InlineData("capanna 2 1 0 quota 3", null)]
    [InlineData("capanna 2 1 0 quota 4", LevelErrorCodes.Outside)]
    public void ABuildingInQuota_StaysInTheLayersOfThePlace_AndOffTheOthers(string lines, string? code)
    {
        var library = LevelSample.Load(("sala.livello", Meadow($"edifici\n{lines}")), ("capanna.livello", Hut));

        Assert.Equal(code is null ? [] : [code], library.Errors.Select(error => error.Code));
    }

    // ---------------------------------------------------------------- dove saltando non si sale

    // Il piano di un terrapieno a cui porta una scala si cammina: niente scatole sopra, nemmeno sulla parte più sottile accanto.
    [Fact]
    public void ATerraceAtTheTopOfARamp_IsFree()
    {
        LevelBox floor = new(0, -1, 0, 20, 0, 20, false, true, false, false);
        LevelBox terrace = new(0, 0, 0, 20, 3, 6, true, true, false, false), slab = new(0, 2, 6, 6, 3, 9, true, true, false, false);
        LevelBox under = new(0, 0, 6, 6, 2, 9, true, true, false, false), wall = new(12, 0, 10, 13, 3, 12, true, true, false, false);
        var ramp = new LevelRamp(8, 0, 6, 11, 3, 15, LevelSide.North, true, true);

        var guarded = LevelGuards.Of([floor, terrace, slab, under, wall], [ramp], new LevelMeasures());
        var bare = LevelGuards.Of([floor, terrace, slab, under, wall], [], new LevelMeasures());

        Assert.Equal([12f], guarded.Select(guard => guard.X0));
        Assert.Equal([0f, 0f, 12f], bare.Select(guard => guard.X0).Order());
    }

    // ---------------------------------------------------------------- il luogo di prova

    [Fact]
    public void TheTrialPlace_HasTwoBuildingsAtTwoQuotas_JoinedByStairs()
    {
        var library = LevelLibrary.Load(LevelCheckTests.GameFiles, LevelSample.Content).Value;
        var level = library.All.Single(level => level.File == TrialFile);
        var plan = library.PlanOf(level.Name);

        Assert.Equal(2, level.Buildings.Select(building => building.Quota).Where(quota => quota > 0).Distinct().Count());
        Assert.Contains(plan.Ramps, ramp => ramp.Y1 - ramp.Y0 > 2.9f);
        Assert.Empty(LevelCheck.Check(plan));
    }

    [Theory]
    [InlineData("senza un parapetto in alto", LevelRuleCodes.OpenLedge)]
    [InlineData("il bordo basso per chi sta in alto", LevelRuleCodes.LowEdge)]
    [InlineData("la porta in alto chiusa sopra la testa", LevelRuleCodes.Door)]
    [InlineData("senza la scalinata", LevelRuleCodes.Unreachable)]
    public void ADefectInQuota_IsStopped(string defect, string code)
    {
        var files = LevelCheckTests.GameFiles.ToList();
        var index = files.FindIndex(file => file.File == TrialFile);
        var lines = files[index].Text.ReplaceLineEndings("\n").Split('\n').ToList();
        var (name, high) = Trial(lines);
        switch (defect)
        {
            case "senza un parapetto in alto":
                lines.RemoveAt(lines.FindIndex(line => line.StartsWith("parapetto ", StringComparison.Ordinal) && line.Contains($" {high.Quota} ", StringComparison.Ordinal)));
                break;
            case "il bordo basso per chi sta in alto":
                // Il bordo (B) resta alto 4 m da terra, quanto basta a chi sta giù.
                for (var at = lines.IndexOf("strato 5"); at < lines.Count; at++)
                {
                    lines[at] = lines[at].StartsWith("strato", StringComparison.Ordinal) ? lines[at] : lines[at].Replace('B', '.');
                }

                break;
            case "la porta in alto chiusa sopra la testa":
                var door = high.Door;
                var layer = high.Quota + 3;
                var row = lines.IndexOf($"strato {layer}") + 1 + door.Z;
                lines[row] = lines[row].Remove(door.X, 1).Insert(door.X, "C");
                break;
            case "senza la scalinata":
                lines.RemoveAt(lines.FindIndex(line => line.StartsWith("scalinata_larga ", StringComparison.Ordinal)));
                break;
        }

        files[index] = (TrialFile, string.Join('\n', lines));
        var library = LevelLibrary.Load(files, LevelSample.Content);
        Assert.Empty(library.Errors);

        Assert.Contains(code, LevelCheck.Check(library.Value.PlanOf(name)).Select(problem => problem.Code));
    }

    // Il nome del luogo di prova, e il suo edificio più alto con la quota e la prima cella della porta, nel luogo.
    private static (string Name, (int Quota, (int X, int Z) Door) High) Trial(List<string> lines)
    {
        var library = LevelLibrary.Load(LevelCheckTests.GameFiles, LevelSample.Content).Value;
        var level = library.All.Single(level => level.File == TrialFile);
        var plan = library.PlanOf(level.Name);
        var quota = level.Buildings.Max(building => building.Quota);
        var door = plan.Markers.Where(marker => marker.Kind == LevelMarkerKind.Exit && marker.Layer == quota + 1).Except(level.Markers).First();
        Assert.Contains(lines, line => line == $"strato {quota + 3}");
        return (level.Name, (quota, (door.X, door.Z)));
    }

    private static string RoomWith(string building) =>
        LevelSample.Room.ReplaceLineEndings("\n").Replace("marcatori\n", $"edifici\n{building}\nmarcatori\n");

    private static string Meadow(string parts) => $"""
        sanzen-livello 1
        nome sala
        tipo regione
        ambiente aperto autunno
        seme 3
        dimensioni 8 6 8
        legenda
        e terreno_erba
        strato 0
        {string.Join('\n', Enumerable.Repeat("eeeeeeee", 8))}
        {parts}
        """;
}
