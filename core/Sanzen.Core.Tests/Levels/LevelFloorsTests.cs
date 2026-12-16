using Sanzen.Core.Levels;
using Sanzen.Core.Tests.Support;
using CoreVector3 = System.Numerics.Vector3;

namespace Sanzen.Core.Tests.Levels;

/// <summary>SNZ-114: un punto salvato vale se sotto c'è ancora un pavimento.</summary>
public class LevelFloorsTests
{
    private static readonly LevelPlan Plan = LevelSample.Plan(LevelSample.Room);

    [Theory]
    [InlineData(5.5f, 0f, 5.5f, true)] // in piedi sul pavimento
    [InlineData(5.5f, 2f, 5.5f, true)] // a mezz'aria sopra il pavimento: cade, ma c'è dove atterrare
    [InlineData(-5f, 0f, 5f, false)] // fuori dal luogo: niente sotto
    [InlineData(5.5f, -3f, 5.5f, false)] // sotto il pavimento
    [InlineData(40f, 0f, 40f, false)]
    public void HasUnder_IsTrueOnlyWithAFloorBelow(float x, float y, float z, bool expected) =>
        Assert.Equal(expected, LevelFloors.HasUnder(Plan, new CoreVector3(x, y, z)));

    [Fact]
    public void HasUnder_AFloorThatIsGone_IsNotThere()
    {
        // Lo stesso punto, in un luogo il cui pavimento di quella cella non c'è più (un aggiornamento l'ha tolto).
        var text = LevelSample.Room.ReplaceLineEndings("\n");
        var holed = LevelSample.Plan(text.Replace("M########M", "M###..###M"));

        Assert.False(LevelFloors.HasUnder(holed, new CoreVector3(4.5f, 0f, 5.5f)));
        Assert.True(LevelFloors.HasUnder(holed, new CoreVector3(7.5f, 0f, 5.5f)));
    }
}
