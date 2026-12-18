using System.Numerics;
using Sanzen.Core.Levels;

namespace Sanzen.Core.Tests.Levels;

/// <summary>SNZ-334: nel lavoro a mano il corpo va da una postazione all'altra girando attorno a ciò che ferma, mai attraverso.</summary>
public class WalkPathTests
{
    private static readonly WalkPathSize Size = new(0.25f, 0.3f, 1.6f, 4f);

    // La forgia: 3 × 2 m, alta, fra la partenza e l'arrivo.
    private static readonly LevelBox Forge = new(6.5f, 0f, 8.85f, 9.5f, 5f, 11.05f, Walk: true, Camera: true, Breakable: false, SeeThrough: false);

    [Fact]
    public void APath_GoesAroundWhatStops_NeverThrough()
    {
        var path = WalkPath.Find([Forge], 0f, new Vector2(8f, 7f), new Vector2(8f, 13.9f), Size);

        Assert.Equal(new Vector2(8f, 7f), path[0]);
        Assert.Equal(new Vector2(8f, 13.9f), path[^1]);
        Assert.True(path.Count > 2);
        for (var leg = 1; leg < path.Count; leg++)
        {
            for (var step = 0; step <= 50; step++)
            {
                var at = Vector2.Lerp(path[leg - 1], path[leg], step / 50f);
                Assert.False(Forge.Contains(at.X, 0.5f, at.Y), $"il tratto {leg} passa in ({at.X}; {at.Y}), dentro la forgia");
            }
        }
    }

    [Fact]
    public void WithNothingBetween_ItIsTheStraightLine_AndBoxesAboveTheHeadDoNotStop()
    {
        var beam = new LevelBox(0f, 3f, 0f, 20f, 3.5f, 20f, Walk: true, Camera: true, Breakable: false, SeeThrough: false);

        Assert.Equal([new Vector2(2f, 2f), new Vector2(6f, 5f)], WalkPath.Find([beam, Forge], 0f, new Vector2(2f, 2f), new Vector2(6f, 5f), Size));
    }

    [Fact]
    public void TheSamePlace_GivesTheSamePath_OnEveryMachine()
    {
        var anvil = new LevelBox(5.1f, 0f, 7.05f, 5.9f, 0.95f, 7.75f, Walk: true, Camera: false, Breakable: false, SeeThrough: false);
        var first = WalkPath.Find([Forge, anvil], 0f, new Vector2(5.24f, 6.7f), new Vector2(12.7f, 8.3f), Size);
        var again = WalkPath.Find([anvil, Forge], 0f, new Vector2(5.24f, 6.7f), new Vector2(12.7f, 8.3f), Size);

        Assert.Equal(first, again);
    }
}
