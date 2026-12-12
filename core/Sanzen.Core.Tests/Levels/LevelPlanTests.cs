using Sanzen.Core.Levels;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Levels;

/// <summary>Da un luogo scritto a uno pronto da costruire (SNZ-108): giri, edifici, scatole e ciò che è sparso.</summary>
public class LevelPlanTests
{
    // Una scatola grande resta sola: spezzarla in celle per riunirla costerebbe tempo e memoria.
    [Fact]
    public void ABigWholeBox_StaysOne()
    {
        var text = LevelSample.Room.ReplaceLineEndings("\n").Replace("copie\n", "copie\nmuro_legno 5 0 5 0 scala 10\n");

        Assert.Contains(new LevelBox(0f, 0f, 0f, 10f, 10f, 10f, true, true, false, false), LevelSample.Plan(text).Boxes);
    }

    // Una parete di 4 con una porta, un pavimento, una cassa, una torcia sul muro e una luce: tutto ciò che un giro sposta.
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

    [Fact]
    public void WallsThatTouch_BecomeFewBoxes()
    {
        var plan = LevelSample.Plan(LevelSample.Room);

        // Il pavimento coi muri attorno, i due lati e il nord, le due spalle della porta, l'architrave, il soffitto.
        Assert.InRange(plan.Boxes.Count, 1, 12);
        var volume = plan.Boxes.Sum(box => (box.X1 - box.X0) * (box.Y1 - box.Y0) * (box.Z1 - box.Z0));
        Assert.Equal(plan.Pieces.Count(placed => placed.Piece.Id.Value != "torcia"), volume, 3);

        // Le scatole coprono le celle piene e nessun'altra, e il pavimento non ferma chi cammina.
        foreach (var (x, y, z) in from x in Enumerable.Range(0, 10) from y in Enumerable.Range(-1, 6) from z in Enumerable.Range(0, 10) select (x, y, z))
        {
            var cell = plan.Level.Cells.Where(cell => (cell.X, cell.Layer - 1, cell.Z) == (x, y, z)).Select(cell => cell.Piece).SingleOrDefault();
            var inside = plan.Boxes.Where(box => box.Contains(x + 0.5f, y + 0.5f, z + 0.5f)).ToList();
            Assert.Equal(cell is null ? 0 : 1, inside.Count);
            Assert.All(inside, box => Assert.Equal((cell == "muro_pietra_scura", true), (box.Walk, box.Camera)));
        }
    }

    [Theory]
    [InlineData(0, 2, 1, "North", "2.5 1.5", "5.5 2.5", "2.5 2.25 180")]
    [InlineData(90, 2, 1, "West", "2.5 4.5", "3.5 1.5", "3.25 4.5 270")]
    [InlineData(180, 2, 1, "South", "5.5 2.5", "2.5 1.5", "5.5 1.75 0")]
    [InlineData(270, 2, 1, "East", "3.5 1.5", "2.5 4.5", "2.75 1.5 90")]
    public void ABuilding_TurnsWithEverythingInIt(int degrees, int x, int z, string exitSide, string wall, string crate, string torch)
    {
        var plan = LevelSample.Plan(Meadow($"edifici\ncapanna {x} {z} {degrees}"), ("capanna.livello", Hut));
        var building = plan.Pieces.Where(placed => placed.InBuilding).ToList();

        Assert.Equal(wall, At(building.Single(placed => placed.Piece.Id.Value == "muro_legno")));
        Assert.Equal(crate, At(building.Single(placed => placed.Piece.Id.Value == "cassa")));
        var light = building.Single(placed => placed.Piece.Id.Value == "torcia");
        Assert.Equal(torch, FormattableString.Invariant($"{At(light)} {light.Degrees % 360}"));
        Assert.Equal(new LevelLightSpec(2.2f, 8f, false), light.Light);
        var exit = plan.Markers.Single(marker => marker.Kind == LevelMarkerKind.Exit);
        Assert.Equal((exitSide, 2), (exit.Side.ToString(), exit.Width));

        // La scatola del muro sta dov'è il muro, quella della cassa dov'è la cassa; la porta è libera.
        Assert.Contains(plan.Boxes, box => box.Walk && box.Contains(building[0].X, 0.5f, building[0].Z));
        Assert.Single(plan.Boxes, box => box.Breakable);
        Assert.All(exit.Cells, cell => Assert.DoesNotContain(plan.Boxes, box => box.Contains(cell.X + 0.5f, 0.5f, cell.Z + 0.5f)));
        var lamp = Assert.Single(plan.Lights);
        Assert.Contains(plan.Markers, marker => marker.Kind == LevelMarkerKind.Light && (marker.X + 0.5f, marker.Z + 0.5f) == (lamp.X, lamp.Z));

        // Il pavimento dell'edificio prende il posto del prato, senza due pezzi nella stessa cella.
        var floor = plan.Pieces.Where(placed => placed.Y == -1f).ToList();
        Assert.Equal(64, floor.Select(At).Distinct().Count());
        Assert.Equal((64, 8), (floor.Count, floor.Count(placed => placed.Piece.Id.Value == "solaio_legno")));

        static string At(PlacedPiece placed) => FormattableString.Invariant($"{placed.X} {placed.Z}");
    }

    [Fact]
    public void ABoxFollowsItsPieceToTheNearestQuarter()
    {
        var plan = LevelSample.Plan(Meadow("copie\nroccia 4 0 4 100 scala 0.5"));

        var rock = Assert.Single(plan.Boxes, box => box.Walk);
        Assert.Equal((3.65f, 3.6f, 4.35f, 4.4f, 0.65f), (rock.X0, rock.Z0, rock.X1, rock.Z1, rock.Y1));
    }

    [Fact]
    public void WhatIsSown_IsTheSameEveryTime_AndStaysOnItsGround()
    {
        var text = Meadow("copie\nroccia 4 0 4 0\nsemina\nerba_alta 2.5 su terreno_erba\nfiore_rosso 0.2 su terreno_erba");
        var plan = LevelSample.Plan(text);
        var grass = plan.Pieces.Where(placed => placed.Piece.Id.Value == "erba_alta").ToList();

        Assert.Equal(plan.Pieces, LevelSample.Plan(text).Pieces);
        Assert.Equal(plan.Boxes, LevelSample.Plan(text).Boxes);
        Assert.NotEqual(grass, LevelSample.Plan(text.Replace("seme 3", "seme 4")).Pieces.Where(placed => placed.Piece.Id.Value == "erba_alta"));

        // 64 celle meno quelle del sasso; il resto non dipende dal PC: gli stessi numeri per sempre.
        Assert.InRange(grass.Count, 120, 170);
        Assert.DoesNotContain(grass, one => one.X is > 3.2f and < 4.8f && one.Z is > 3.3f and < 4.7f);
        Assert.Equal((2.48364258f, 5.09033203f, 121f), (grass[0].X, grass[0].Z, grass[0].Degrees));

        // L'ordine è sparso: la prima metà, quella che resta in Bassa, copre tutto il prato.
        var half = grass.Take(grass.Count / 2).ToList();
        Assert.All([(0, 0), (4, 0), (0, 4), (4, 4)], corner => Assert.True(half.Count(one => one.X >= corner.Item1 && one.X < corner.Item1 + 4 && one.Z >= corner.Item2 && one.Z < corner.Item2 + 4) > 8));
    }

    [Fact]
    public void ACellWithoutAWrittenTurn_TurnsByTheSeed()
    {
        var plan = LevelSample.Plan(Meadow(string.Empty));

        Assert.Equal([0f, 90f, 180f, 270f], plan.Pieces.Select(placed => placed.Degrees).Distinct().Order());
        Assert.Equal(plan.Pieces, LevelSample.Plan(Meadow(string.Empty)).Pieces);
    }

    private static string Meadow(string parts) => $"""
        sanzen-livello 1
        nome sala
        tipo regione
        ambiente aperto autunno
        seme 3
        dimensioni 8 3 8
        legenda
        e terreno_erba
        strato 0
        {string.Join('\n', Enumerable.Repeat("eeeeeeee", 8))}
        {parts}
        """;
}
