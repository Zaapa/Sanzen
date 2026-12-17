using Sanzen.Core.Levels;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Levels;

/// <summary>Le misure e le chiusure di ARCHITETTURA §7.5, controllate su ogni <c>.livello</c> del gioco e, una per una, su luoghi sbagliati.</summary>
public class LevelCheckTests
{
    private static readonly string Folder = Path.Combine(RepositoryPaths.Root, "gioco", "livelli");

    internal static IEnumerable<(string File, string Text)> GameFiles =>
        from path in Directory.EnumerateFiles(Folder, "*" + LevelLibrary.Extension, SearchOption.AllDirectories)
        select (Path.GetRelativePath(Folder, path).Replace('\\', '/'), File.ReadAllText(path));

    [Fact]
    public void EveryLevelOfTheGame_FollowsTheRules()
    {
        var library = LevelLibrary.Load(GameFiles, LevelSample.Content);

        Assert.Empty(library.Errors);
        Assert.NotEmpty(library.Value.All);
        var problems = from level in library.Value.All from problem in LevelCheck.Check(library.Value.PlanOf(level.Name)) select $"{level.File}: {problem}";
        Assert.True(!problems.Any(), string.Join('\n', problems));
    }

    [Fact]
    public void AGoodRoom_HasNoProblems() => Assert.Empty(LevelCheck.Check(LevelSample.Plan(LevelSample.Room)));

    [Theory]
    [InlineData("senza un pezzo di soffitto", LevelRuleCodes.NoCeiling)]
    [InlineData("un buco in alto in un muro", LevelRuleCodes.Gap)]
    [InlineData("una porta che nessun marcatore dice", LevelRuleCodes.OpenEdge)]
    [InlineData("senza un pezzo di pavimento", LevelRuleCodes.OpenEdge)]
    [InlineData("il soffitto un metro più giù", LevelRuleCodes.LowCeiling)]
    [InlineData("un muro in mezzo", LevelRuleCodes.SmallRoom)]
    [InlineData("un corridoio stretto", LevelRuleCodes.Narrow)]
    [InlineData("la porta alta due metri", LevelRuleCodes.Door)]
    [InlineData("la porta larga uno", LevelRuleCodes.Door)]
    [InlineData("un nemico nel muro", LevelRuleCodes.Unreachable)]
    [InlineData("senza porte", LevelRuleCodes.NoStart)]
    public void ARoomWithADefect_IsStopped(string defect, string code)
    {
        var rows = LevelSample.Room.ReplaceLineEndings("\n").Split('\n');
        int Row(int layer, int z) => Array.IndexOf(rows, $"strato {layer}") + 1 + z;
        void Put(int layer, int z, int x, char symbol) => rows[Row(layer, z)] = rows[Row(layer, z)].Remove(x, 1).Insert(x, symbol.ToString());
        switch (defect)
        {
            case "senza un pezzo di soffitto":
                Put(5, 4, 4, '.');
                break;
            case "un buco in alto in un muro":
                Put(4, 4, 0, '.');
                break;
            case "una porta che nessun marcatore dice":
                Array.ForEach([1, 2, 3], layer => Put(layer, 4, 0, '.'));
                Put(0, 4, 0, '#');
                break;
            case "senza un pezzo di pavimento":
                Put(0, 4, 4, '.');
                break;
            case "il soffitto un metro più giù":
                for (var z = 1; z < 9; z++)
                {
                    rows[Row(4, z)] = "M########M";
                }

                break;
            case "un muro in mezzo":
                Array.ForEach([1, 2, 3, 4], layer => Put(layer, 1, 4, 'M'));
                break;
            case "un corridoio stretto":
                // Un muro lungo lascia tre celle su un lato.
                for (var layer = 1; layer < 5; layer++)
                {
                    for (var z = 2; z < 9; z++)
                    {
                        Put(layer, z, 6, 'M');
                    }
                }

                break;
            case "la porta alta due metri":
                Put(3, 9, 4, 'M');
                Put(3, 9, 5, 'M');
                break;
            case "la porta larga uno":
                rows = string.Join('\n', rows).Replace("uscita sud 4 1 9", "uscita sud 4 1 9 larga 1").Split('\n');
                Array.ForEach([1, 2, 3], layer => Put(layer, 9, 5, 'M'));
                break;
            case "un nemico nel muro":
                rows = string.Join('\n', rows).Replace("nemico 3 1 3", "nemico 0 1 0").Split('\n');
                break;
            case "senza porte":
                rows = string.Join('\n', rows).Replace("uscita sud 4 1 9", string.Empty).Split('\n');
                break;
        }

        var problems = LevelCheck.Check(LevelSample.Plan(string.Join('\n', rows)));
        Assert.Contains(problems, problem => problem.Code == code);
    }

    // SNZ-38: il pozzo di una discesa (grotta_discesa) è un buco voluto; lo stesso buco senza il pezzo resta un errore.
    private static string RoomWithAShaft(bool withTheDescent)
    {
        var rows = LevelSample.Room.ReplaceLineEndings("\n").Split('\n');
        var ground = Array.IndexOf(rows, "strato 0") + 1;
        for (var z = 3; z < 7; z++)
        {
            rows[ground + z] = rows[ground + z].Remove(4, 2).Insert(4, "..");
        }

        var text = string.Join('\n', rows).Replace("nemico 3 1 3", "nemico 2 1 2\nportale 4 1 3");
        return withTheDescent ? text.Replace("copie\n", "copie\ngrotta_discesa 5 0 5 0\n") : text;
    }

    [Fact]
    public void TheShaftOfADescent_IsNotAHole() => Assert.Empty(LevelCheck.Check(LevelSample.Plan(RoomWithAShaft(true))));

    [Fact]
    public void TheSameHole_WithoutTheDescent_IsStillAnError() =>
        Assert.Contains(LevelCheck.Check(LevelSample.Plan(RoomWithAShaft(false))), problem => problem.Code == LevelRuleCodes.OpenEdge);

    // SNZ-109: in un edificio una parte stretta va bene se è un angolo da cui non si passa; per passare ci vogliono 2 m.
    [Theory]
    [InlineData("una porta larga due", "m..........m", "mmmmm..mmmmm", "m..........m", true)]
    [InlineData("una porta larga uno", "m..........m", "mmmmm.mmmmmm", "m..........m", false)]
    [InlineData("una porta larga uno accanto a un'apertura larga", "m..........m", "mmm.mm....mm", "m..........m", false)]
    [InlineData("un passaggio a gomito largo uno", "mm.mmmmmmmmm", "mm...mmmmmmm", "mmmm.mmmmmmm", false)]
    [InlineData("un passaggio largo due e profondo tre", "mmmmm..mmmmm", "mmmmm..mmmmm", "mmmmm..mmmmm", false)]
    [InlineData("una nicchia larga uno accanto a una porta", "m.mmmmm..mmm", "mmmmmmm..mmm", "m..........m", true)]
    [InlineData("una nicchia profonda due accanto a un'apertura", "m.mmm....mmm", "m.mmm....mmm", "mmmmm....mmm", true)]
    public void BetweenTwoRooms_APassageIsTwoMetresWide(string passage, string first, string second, string third, bool good)
    {
        var problems = LevelCheck.Check(LevelSample.Load(("casa.livello", TwoRooms(first, second, third))).Value.PlanOf("casa"));

        Assert.True((good ? [] : new[] { LevelRuleCodes.Narrow }).SequenceEqual(problems.Select(problem => problem.Code)), $"{passage}: {string.Join(", ", problems)}");
    }

    [Fact]
    public void ABossRoom_IsWiderAndHigher()
    {
        // Le sue misure le dice l'arena di tipologie_stanze.json (SNZ-168): lato 32-40, soffitto 10.
        var problems = LevelCheck.Check(LevelSample.Plan(LevelSample.Room.Replace("tipo stanza prova", "tipo stanza_boss arena")));

        Assert.Equal([LevelRuleCodes.LowCeiling, LevelRuleCodes.SmallRoom], problems.Select(problem => problem.Code).Order());
    }

    [Theory]
    [InlineData("palizzata", 0, null)]
    [InlineData("palizzata", 1, LevelRuleCodes.OpenEdge)] // ne manca una: si cammina fuori
    [InlineData("limite", 0, LevelRuleCodes.LowEdge)] // ferma, ma si vede il vuoto
    public void OutdoorsTheEdge_IsClosedAndHigh(string edge, int missing, string? code)
    {
        var fence = from i in Enumerable.Range(0, 12)
                    from line in new[] { $"{edge} {i}.5 0 0.5 0", $"{edge} {i}.5 0 11.5 0", $"{edge} 0.5 0 {i}.5 90", $"{edge} 11.5 0 {i}.5 90" }
                    select line;
        var text = $"""
            sanzen-livello 1
            nome sala
            tipo regione
            ambiente aperto autunno
            dimensioni 12 2 12
            legenda
            e terreno_erba
            strato 0
            {string.Join('\n', Enumerable.Repeat(new string('e', 12), 12))}
            copie
            {string.Join('\n', fence.Skip(4 * 5 + 0).Concat(fence.Take((4 * 5) - missing)))}
            marcatori
            inizio 5 1 5
            """;

        Assert.Equal(code is null ? [] : [code], LevelCheck.Check(LevelSample.Plan(text)).Select(problem => problem.Code).Where(found => found != LevelRuleCodes.LowEdge || missing == 0));
    }

    // Due stanze di 10 × 8 m, e fra l'una e l'altra tre file di celle da disegnare.
    private static string TwoRooms(params string[] between)
    {
        var (wall, room) = (new string('m', 12), "m..........m");
        var layers = from layer in Enumerable.Range(0, 6)
                     let front = layer < 4 ? "mmmmm..mmmmm" : wall
                     let rows = layer is 0 or 5 ? Enumerable.Repeat(new string('s', 12), 21) : [front, .. Enumerable.Repeat(room, 8), .. between, .. Enumerable.Repeat(room, 8), wall]
                     select $"strato {layer}\n{string.Join('\n', rows)}";
        return $"""
            sanzen-livello 1
            nome casa
            tipo edificio
            dimensioni 12 6 21
            legenda
            m muro_legno
            s solaio_legno
            {string.Join('\n', layers)}
            marcatori
            uscita nord 5 1 0
            """;
    }
}
