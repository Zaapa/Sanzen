using Sanzen.Core.Levels;
using Sanzen.Core.Tests.Support;
using CoreVector3 = System.Numerics.Vector3;

namespace Sanzen.Core.Tests.Levels;

/// <summary>SNZ-42: si rinasce accanto al letto, in piedi sul pavimento e dove il corpo ci sta, anche se il letto è di un edificio.</summary>
public class BedSpotsTests
{
    [Fact]
    public void TheSpot_IsBesideTheBed_NeverInsideItOrAWall()
    {
        // Il letto (1 × 2 m) copre la cella del marcatore e quella a nord; a ovest c'è il muro: si rinasce a est.
        var text = LevelSample.Room.ReplaceLineEndings("\n").Replace("copie\n", "copie\nletto 1.5 0 4.5 180\n").Replace("marcatori\n", "marcatori\nletto 1 1 4\n");
        var plan = LevelSample.Plan(text);

        var spot = Assert.Single(BedSpots.Of(plan, 0.4f, 1.8f));

        Assert.Equal(new CoreVector3(2.5f, 0f, 4.5f), spot);
        Assert.DoesNotContain(plan.Boxes, box => box.Walk && box.Contains(spot.X, spot.Y + 0.5f, spot.Z));
    }

    [Fact]
    public void AFreeBed_IsItsOwnCell_AndAPlaceWithoutBedsHasNone()
    {
        var text = LevelSample.Room.ReplaceLineEndings("\n").Replace("marcatori\n", "marcatori\nletto 5 1 5\n");

        Assert.Equal([new CoreVector3(5.5f, 0f, 5.5f)], BedSpots.Of(LevelSample.Plan(text), 0.4f, 1.8f));
        Assert.Empty(BedSpots.Of(LevelSample.Plan(LevelSample.Room), 0.4f, 1.8f));
    }
}
