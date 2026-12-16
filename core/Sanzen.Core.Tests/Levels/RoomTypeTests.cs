using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Validation;
using Sanzen.Core.Levels;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Levels;

/// <summary>
/// Le tipologie delle stanze del dungeon (SNZ-168, ARCHITETTURA §7.5, A-34): ogni stanza dice la sua nella riga <c>tipo</c>, e le misure
/// della tipologia (lato, corridoi, soffitto, passaggi) stanno in <c>gioco/dati/tipologie_stanze.json</c>. Il controllo rifiuta una stanza
/// senza tipologia o fuori dalle sue misure.
/// </summary>
public class RoomTypeTests
{
    private const string File = "sala.livello";

    [Fact]
    public void AMediumRoom_OfTenMetres_IsTooSmall()
    {
        var problems = LevelCheck.Check(LevelSample.Plan(Room(10, "media")));

        var problem = Assert.Single(problems);
        Assert.Equal(LevelRuleCodes.SmallRoom, problem.Code);
        Assert.Equal($"{File} · media · lato 10 m · atteso 16-24 m", problem.Detail);
    }

    [Fact]
    public void AMediumRoom_OfEighteenMetres_Passes() => Assert.Empty(LevelCheck.Check(LevelSample.Plan(Room(18, "media"))));

    [Theory]
    [InlineData(12, "piccola")]
    [InlineData(16, "piccola")]
    [InlineData(24, "grande")]
    [InlineData(32, "grande")]
    public void EachType_TakesItsOwnSides(int side, string type) => Assert.Empty(LevelCheck.Check(LevelSample.Plan(Room(side, type))));

    [Fact]
    public void ARoom_LargerThanItsType_IsRefused()
    {
        var problem = Assert.Single(LevelCheck.Check(LevelSample.Plan(Room(18, "piccola"))));

        Assert.Equal(LevelRuleCodes.LargeRoom, problem.Code);
        Assert.Equal($"{File} · piccola · lato 18 m · atteso 12-16 m", problem.Detail);
    }

    [Fact]
    public void ARoom_WithoutAType_IsRefused()
    {
        var problem = Assert.Single(LevelCheck.Check(LevelSample.Plan(Room(18, null))));

        Assert.Equal(LevelRuleCodes.RoomType, problem.Code);
        Assert.Contains(File, problem.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void TheArena_WantsATenMetreCeiling()
    {
        var codes = LevelCheck.Check(LevelSample.Plan(Room(32, "arena", "stanza_boss"))).Select(problem => problem.Code);

        Assert.Equal([LevelRuleCodes.LowCeiling], codes.Distinct());
        Assert.Empty(LevelCheck.Check(LevelSample.Plan(Room(32, "arena", "stanza_boss", ceiling: 10))));
    }

    [Fact]
    public void AnUnknownType_IsADataError()
    {
        var library = LevelSample.Load((File, Room(18, "salone")));

        var error = Assert.Single(library.Errors);
        Assert.Equal(ContentErrorCodes.UnknownReference, error.Code);
        Assert.Contains("salone", error.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public void AType_IsOnlyForDungeonRooms()
    {
        var library = LevelSample.Load((File, Room(18, "media", "regione")));

        Assert.Contains(library.Errors, error => error.Code == LevelErrorCodes.Line);
    }

    // La stessa stanza, coi dati cambiati e lo stesso codice: le misure le dice il file.
    [Fact]
    public void TheMeasures_ComeFromTheDataFile()
    {
        using var data = new TestDataDirectory();
        foreach (var path in Directory.EnumerateFiles(RepositoryPaths.GameData, "*.json"))
        {
            data.Write(Path.GetFileName(path), System.IO.File.ReadAllText(path));
        }

        data.Write("tipologie_stanze.json", """
            {
              "entries": [
                { "id": "media", "sideMin": 8, "sideMax": 10, "corridorMin": 4, "corridorMax": 6, "ceiling": 4, "passageWidth": 2, "passageHeight": 3 },
                { "id": "salone", "sideMin": 18, "sideMax": 18, "corridorMin": 6, "corridorMax": 8, "ceiling": 6, "passageWidth": 2, "passageHeight": 3 }
              ]
            }
            """);
        var content = ContentLoader.Load(data.Source);
        Assert.True(content.IsSuccess, string.Join('\n', content.Errors));

        Assert.Empty(Check(Room(10, "media")));
        Assert.Equal([LevelRuleCodes.LargeRoom], Check(Room(18, "media")));
        Assert.Empty(Check(Room(18, "salone")));

        IEnumerable<string> Check(string text)
        {
            var library = LevelLibrary.Load([(File, text)], content.Value);
            Assert.Empty(library.Errors);
            return LevelCheck.Check(library.Value.PlanOf("sala")).Select(problem => problem.Code);
        }
    }

    // Una stanza quadrata di lato libero «side», col soffitto a «ceiling» metri e la porta di 2 × 3 a sud.
    private static string Room(int side, string? type, string kind = "stanza", int ceiling = 6)
    {
        var width = side + 2;
        var layers = ceiling + 2;
        var wall = new string('M', width);
        var half = (width - 2) / 2;
        var layerTexts = Enumerable.Range(0, layers).Select(layer =>
        {
            var row = layer is 0 || layer == layers - 1 ? $"M{new string('#', side)}M" : $"M{new string('.', side)}M";
            var door = layer is >= 1 and <= 3 ? $"{new string('M', half)}..{new string('M', width - half - 2)}"
                : layer == 0 ? $"{new string('M', half)}##{new string('M', width - half - 2)}" : wall;
            return $"strato {layer}\n{wall}\n{string.Concat(Enumerable.Repeat(row + "\n", side))}{door}";
        });
        return $"""
            sanzen-livello 1
            nome sala
            tipo {kind}{(type is null ? string.Empty : " " + type)}
            ambiente chiuso cripta
            dimensioni {width} {layers} {side + 2}

            legenda
            # pavimento_pietra_scura
            M muro_pietra_scura

            {string.Join('\n', layerTexts)}

            marcatori
            uscita sud {half} 1 {side + 1}

            """;
    }
}
