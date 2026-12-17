using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Validation;
using Sanzen.Core.Levels;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Levels;

/// <summary>
/// SNZ-26: sui lotti del campo base si costruiscono le strutture. Il lotto dice come si gira l'edificio, che va con la porta verso la
/// strada; costruito, del lotto non resta niente (né il marcatore né il segno del lotto vuoto). Ogni struttura di <c>strutture.json</c>
/// ha il suo edificio, e ci sta in ogni lotto.
/// </summary>
public class PlotBuildingTests
{
    private static readonly string Folder = Path.Combine(RepositoryPaths.Root, "gioco", "livelli");

    private static readonly List<(string File, string Text)> Files =
        [.. from path in Directory.EnumerateFiles(Folder, "*" + LevelLibrary.Extension, SearchOption.AllDirectories)
            select (Path.GetRelativePath(Folder, path).Replace('\\', '/'), File.ReadAllText(path))];

    private static readonly LevelLibrary Library = LevelLibrary.Load(Files, LevelSample.Content).Value;

    [Fact]
    public void ALot_SaysHowTheBuildingIsTurned_AndADifferentTurnIsAnError()
    {
        var level = Read(LevelSample.Room.ReplaceLineEndings("\n").Replace("nemico 3 1 3", "lotto 5 1 5 270\nlotto 4 1 4"));
        Assert.Equal([3, 0], level.Markers.Where(marker => marker.Kind == LevelMarkerKind.Plot).Select(marker => marker.Quarter));

        var errors = new List<ContentError>();
        LevelReader.Read("prova/sala.livello", LevelSample.Room.ReplaceLineEndings("\n").Replace("nemico 3 1 3", "lotto 5 1 5 45"), errors);
        Assert.Equal(LevelErrorCodes.Line, Assert.Single(errors).Code);
    }

    [Theory]
    [InlineData("18_38", "fucina", 9, 30, LevelSide.East)]
    [InlineData("18_58", "laboratorio", 10, 50, LevelSide.East)]
    [InlineData("58_38", "fucina", 49, 30, LevelSide.West)]
    [InlineData("58_58", "laboratorio", 49, 50, LevelSide.West)]
    public void OnTheCampLots_TheBuildingFillsTheLot_WithTheDoorTowardsTheRoad(string plot, string building, int x, int z, LevelSide door)
    {
        var camp = Library.Get("campo_base");
        var marker = Assert.Single(Plots.Of(camp.Markers), one => Plots.IdOf(one) == plot);

        var placed = Plots.Placement(marker, Library.Get(building));

        Assert.NotNull(placed);
        Assert.Equal((building, x, z), (placed.Name, placed.X, placed.Z));
        var plan = Library.PlanOf("campo_base", new Dictionary<string, string> { [plot] = building });
        var exits = plan.Markers.Where(one => one.Kind == LevelMarkerKind.Exit && Plots.Covers(marker, one.X, one.Z)).ToList();
        Assert.NotEmpty(exits);
        Assert.All(exits, exit => Assert.Equal(door, exit.Side));
    }

    [Fact]
    public void OnceBuilt_TheLotIsGone_WithItsEmptySign_AndTheStructureIsThere()
    {
        var before = Library.PlanOf("campo_base");
        var after = Library.PlanOf("campo_base", new Dictionary<string, string> { ["18_38"] = "fucina" });

        Assert.Equal(4, Plots.Of(before.Markers).Count);
        Assert.Equal(["18_58", "58_38", "58_58"], Plots.Of(after.Markers).Select(Plots.IdOf));
        Assert.Contains(after.Markers, marker => marker is { Kind: LevelMarkerKind.Structure, Id: "forge" } && marker.X is >= 9 and < 27 && marker.Z is >= 30 and < 46);
        Assert.Contains(before.Pieces, piece => piece is { Piece.Id.Value: "lotto_vuoto", X: 18f, Z: 38f });
        Assert.DoesNotContain(after.Pieces, piece => piece is { Piece.Id.Value: "lotto_vuoto", X: 18f, Z: 38f });
        Assert.Equal(3, after.Pieces.Count(piece => piece.Piece.Id.Value == "lotto_vuoto"));
    }

    [Fact]
    public void ALotOrABuildingThatIsNotThere_ChangesNothing()
    {
        var plain = Library.PlanOf("campo_base");
        var plan = Library.PlanOf("campo_base", new Dictionary<string, string> { ["1_1"] = "fucina", ["18_38"] = "non_c_e" });

        Assert.Equal(plain.Markers, plan.Markers);
        Assert.Equal(plain.Pieces.Count, plan.Pieces.Count);
    }

    [Fact]
    public void EveryStructure_HasABuildingThatFitsEveryLot()
    {
        Assert.NotEmpty(LevelSample.Content.Structures.All);
        var withoutTheLab = LevelLibrary.Load(Files.Where(file => file.File != "edifici/laboratorio.livello"), LevelSample.Content);

        // Uno per lotto del campo, sulla riga del lotto: la struttura non ha dove andare.
        var camp = Library.Get("campo_base");
        Assert.Equal(
            [.. Plots.Of(camp.Markers).Select(plot => $"campo/campo_base.livello:{plot.Line} laboratory: laboratorio → strutture.json")],
            withoutTheLab.Errors.OfType<ContentError>().Where(error => error.Field == "marcatori").Select(error => $"{error.File} {error.Detail}"));
    }

    [Fact]
    public void ABuildingTooBigForALot_IsAnError_OnTheLineOfTheLot()
    {
        // La casa comune, 22 × 14, girata di 90 o di 270 non sta in un lotto di 18 × 16.
        using var data = new TestDataDirectory();
        foreach (var path in Directory.EnumerateFiles(RepositoryPaths.GameData, "*.json"))
        {
            data.Write(Path.GetFileName(path), File.ReadAllText(path));
        }

        data.Write("strutture.json", """
            { "entries": [ { "id": "forge", "job": "blacksmith", "visual": "casa_comune", "cost": [ { "itemId": "coin", "quantity": 1 } ], "categories": [ "weapons", "armor" ] },
              { "id": "laboratory", "job": "alchemist", "visual": "laboratorio", "cost": [ { "itemId": "coin", "quantity": 1 } ], "categories": [ "potions" ] } ] }
            """);
        var content = ContentLoader.Load(data.Source).Value;

        var loaded = LevelLibrary.Load(Files, content);

        var camp = Library.Get("campo_base");
        Assert.Equal(
            [.. Plots.Of(camp.Markers).Select(plot => $"campo/campo_base.livello:{plot.Line} {LevelErrorCodes.Outside}")],
            loaded.Errors.OfType<ContentError>().Select(error => $"{error.File} {error.Code}"));
    }

    [Theory]
    [InlineData(10f, 38f, 8.5f, 38f)]
    [InlineData(26f, 38f, 27.5f, 38f)]
    [InlineData(18f, 31f, 18f, 29.5f)]
    [InlineData(18f, 45f, 18f, 46.5f)]
    [InlineData(30f, 38f, 30f, 38f)]
    public void WhoStoodOnTheLot_WhenTheBuildingAppears_GoesToTheNearestEdge_OutsideIt(float x, float z, float outX, float outZ)
    {
        var plot = Assert.Single(Plots.Of(Library.Get("campo_base").Markers), one => Plots.IdOf(one) == "18_38");

        Assert.Equal((outX, outZ), Plots.Outside(plot, x, z, 0.5f));
    }

    private static Level Read(string text)
    {
        var errors = new List<ContentError>();
        var level = LevelReader.Read("prova/sala.livello", text, errors);
        Assert.Empty(errors);
        return level!;
    }
}
