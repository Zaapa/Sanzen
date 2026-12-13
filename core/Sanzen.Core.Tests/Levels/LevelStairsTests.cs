using Sanzen.Core.Levels;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Levels;

/// <summary>Più quote in un edificio (SNZ-108): le scale sono rampe, e il controllo guarda ogni quota come il pianterreno.</summary>
public class LevelStairsTests
{
    private const string Beam = "muro_legno 8.5 2 2.5 0";

    [Fact]
    public void AHouseWithAMezzanine_HasNoProblems_AndItsChestUpstairsIsReached() =>
        Assert.Empty(LevelCheck.Check(StairsSample.Plan(StairsSample.House)));

    [Theory]
    [InlineData(0, 4f, 4f, 6f, 10f, LevelSide.North)]
    [InlineData(90, 4f, 4f, 10f, 6f, LevelSide.West)]
    [InlineData(180, 4f, 4f, 6f, 10f, LevelSide.South)]
    [InlineData(270, 4f, 4f, 10f, 6f, LevelSide.East)]
    public void AStair_TurnsWithItsPiece(int degrees, float x0, float z0, float x1, float z1, LevelSide up)
    {
        var at = degrees switch { 0 => "5 0 4", 90 => "4 0 5", 180 => "5 0 10", _ => "10 0 5" };
        var ramp = Assert.Single(StairsSample.Plan(StairsSample.House.Replace(StairsSample.Stairs, $"scala_prova {at} {degrees}")).Ramps);

        Assert.Equal((x0, 0f, z0, x1, 5f, z1, up), (ramp.X0, ramp.Y0, ramp.Z0, ramp.X1, ramp.Y1, ramp.Z1, ramp.Up));
        var (middleX, middleZ) = ((x0 + x1) / 2f, (z0 + z1) / 2f);
        Assert.Equal(2.5f, ramp.HeightAt(middleX, middleZ), 4);
        Assert.Equal(5f, up switch
        {
            LevelSide.North => ramp.HeightAt(middleX, z0),
            LevelSide.West => ramp.HeightAt(x0, middleZ),
            LevelSide.South => ramp.HeightAt(middleX, z1),
            _ => ramp.HeightAt(x1, middleZ),
        }, 4);
    }

    [Theory]
    [InlineData("senza la scala", LevelRuleCodes.Unreachable)]
    [InlineData("senza un pezzo di parapetto", LevelRuleCodes.OpenLedge)]
    [InlineData("una trave bassa sulla scala", LevelRuleCodes.Stairs)]
    [InlineData("il soffitto basso sopra il soppalco", LevelRuleCodes.LowCeiling)]
    [InlineData("il soppalco basso sopra il pianterreno", LevelRuleCodes.LowCeiling)]
    [InlineData("il soppalco largo tre", LevelRuleCodes.Narrow)]
    [InlineData("un buco nel muro di sopra", LevelRuleCodes.Gap)]
    public void ADefectAtAnyHeight_IsStopped(string defect, string code)
    {
        var house = StairsSample.House.ReplaceLineEndings("\n");
        var text = defect switch
        {
            "senza la scala" => house.Replace(StairsSample.Stairs + "\n", string.Empty),
            "senza un pezzo di parapetto" => house.Replace("parapetto_prova 4.95 5 8.5 0\n", string.Empty),
            "una trave bassa sulla scala" => house.Replace("marcatori", Beam + "\nmarcatori"),
            "il soffitto basso sopra il soppalco" => house.Replace("marcatori", "muro_legno 2.5 7 8.5 0\nmarcatori"),
            "il soppalco basso sopra il pianterreno" => house.Replace("marcatori", "muro_legno 2.5 3 8.5 0\nmarcatori"),
            "il soppalco largo tre" => house.Replace("Mssss........M", "Msss.........M").Replace("parapetto_prova 4.95", "parapetto_prova 3.95").Replace(StairsSample.Stairs, "scala_prova 4 0 2 90"),
            _ => Changed(house, 8, 7, "M............M", ".............M"),
        };

        Assert.NotEqual(house, text);
        Assert.Contains(LevelCheck.Check(StairsSample.Plan(text)), problem => problem.Code == code);
    }

    [Fact]
    public void TheMeasures_AreParameters()
    {
        var plan = StairsSample.Plan(StairsSample.House);

        Assert.Equal([LevelRuleCodes.Stairs], Codes(new LevelMeasures { StairWidth = 3 }));
        Assert.Equal([LevelRuleCodes.Stairs], Codes(new LevelMeasures { StairSlope = 0.5f }));
        Assert.Equal([LevelRuleCodes.Stairs], Codes(new LevelMeasures { StairLanding = 5 }));
        Assert.Contains(LevelRuleCodes.LowCeiling, Codes(new LevelMeasures { Ceiling = 4.5f }));
        Assert.Contains(LevelRuleCodes.LowCeiling, Codes(new LevelMeasures { UpperCeiling = 5.5f }));
        Assert.Contains(LevelRuleCodes.Narrow, Codes(new LevelMeasures { Corridor = 5 }));

        // Una scala a 45°: di suo è troppo ripida, il massimo è 40°.
        plan = StairsSample.Plan(StairsSample.House.Replace(StairsSample.Stairs, "scala_ripida_prova 5 0 2 90"));
        Assert.Equal([LevelRuleCodes.Stairs], Codes(new LevelMeasures()));
        Assert.Empty(Codes(new LevelMeasures { StairSlope = 1f }));

        IEnumerable<string> Codes(LevelMeasures measures) => LevelCheck.Check(plan, measures).Select(problem => problem.Code);
    }

    [Fact]
    public void AThinDeck_CanBeAtAnyHeight()
    {
        var plan = StairsSample.Plan(StairsSample.ThinDeck);

        Assert.Empty(LevelCheck.Check(plan, new LevelMeasures { Ceiling = 3f }));
        Assert.Equal([LevelRuleCodes.LowCeiling], LevelCheck.Check(plan).Select(problem => problem.Code));

        // Le sue celle sono una scatola sola, senza giunture per chi ci cammina.
        Assert.Equal(new LevelBox(1f, 3f, 1f, 5f, 3.1875f, 13f, true, true, false, false), Assert.Single(plan.Boxes, box => box.Y1 == 3.1875f));
    }

    [Fact]
    public void AWindowYouSeeThrough_StopsEverything_AndClosesABuilding_ButNotADungeon()
    {
        var plan = StairsSample.Plan(StairsSample.House);
        var glass = Assert.Single(plan.Boxes, box => box.SeeThrough);
        Assert.Equal((true, true, 13f, 6f, 14f, 8f), (glass.Walk, glass.Camera, glass.X0, glass.Z0, glass.X1, glass.Z1));

        // Da un edificio si vede la città; da una stanza chiusa si vedrebbe il vuoto.
        var room = LevelSample.Room.ReplaceLineEndings("\n").Replace("M muro_pietra_scura", "M muro_pietra_scura\nv vetrata_prova");
        Assert.Empty(LevelCheck.Check(StairsSample.Plan(room)));
        var problems = LevelCheck.Check(StairsSample.Plan(Changed(room, 2, 4, "M........M", "v........M")));
        Assert.Equal([LevelRuleCodes.Gap], problems.Select(problem => problem.Code));
    }

    [Fact]
    public void TheStart_IsAtTheHeightOfItsLayer() =>
        Assert.Equal((2.5f, 5f, 8.5f), StairsSample.Plan(StairsSample.House.Replace("baule 2 6 10", "inizio 2 6 8")).Start);

    private static string Changed(string text, int layer, int z, string before, string after)
    {
        var rows = text.Split('\n');
        var row = Array.IndexOf(rows, $"strato {layer}") + 1 + z;
        Assert.Equal(before, rows[row]);
        rows[row] = after;
        return string.Join('\n', rows);
    }
}
