using Sanzen.Core.Rules.Characters;

namespace Sanzen.Core.Tests.Rules.Characters;

// SNZ-94: un segno non copre il mirino, i riquadri dell'HUD né un altro segno, e si sposta il meno possibile.
public class ScreenBoxTests
{
    private static readonly ScreenBox Area = new(0f, 0f, 1000f, 600f);
    private static readonly ScreenBox Crosshair = new(440f, 240f, 120f, 120f);

    [Fact]
    public void AFreeBox_StaysWhereItIs_EvenTouchingAnother()
    {
        var box = new ScreenBox(400f, 200f, 200f, 40f);

        Assert.Equal(box, box.ClearOf([Crosshair], Area));
        Assert.Equal(box, box.ClearOf([], Area));
    }

    [Fact]
    public void ABoxOnAnother_MovesToTheNearestFreePlace()
    {
        Assert.Equal(new ScreenBox(450f, 200f, 100f, 40f), new ScreenBox(450f, 230f, 100f, 40f).ClearOf([Crosshair], Area));
        Assert.Equal(new ScreenBox(450f, 360f, 100f, 40f), new ScreenBox(450f, 340f, 100f, 40f).ClearOf([Crosshair], Area));
        Assert.Equal(new ScreenBox(560f, 280f, 100f, 40f), new ScreenBox(550f, 280f, 100f, 40f).ClearOf([Crosshair], Area));
    }

    [Fact]
    public void ManyObstacles_AreAllLeftFree()
    {
        ScreenBox[] obstacles = [new(0f, 540f, 400f, 60f), new(0f, 500f, 120f, 40f), new(120f, 500f, 120f, 40f), Crosshair];

        var moved = new ScreenBox(60f, 510f, 120f, 40f).ClearOf(obstacles, Area);

        Assert.DoesNotContain(obstacles, obstacle => obstacle.Overlaps(moved));
        Assert.Equal(new ScreenBox(60f, 460f, 120f, 40f), moved);
    }

    // Accostato a un ostacolo lo tocca, e l'arrotondamento non lo fa sembrare sopra: il posto più vicino resta quello.
    [Fact]
    public void NextToAnObstacle_TheRoundingDoesNotCount()
    {
        for (var left = 300.1f; left < 700f; left += 0.37f)
        {
            var obstacle = new ScreenBox(left, 200f, 90.3f, 300f);
            var moved = new ScreenBox(left - 70f, 300f, 95.7f, 52f).ClearOf([obstacle], Area);

            Assert.Equal(left - 95.7f, moved.Left, 0.001f);
            Assert.Equal(300f, moved.Top);
        }
    }

    [Fact]
    public void ItNeverLeavesTheArea()
    {
        var notice = new ScreenBox(0f, 20f, 1000f, 70f);

        Assert.Equal(new ScreenBox(300f, 90f, 100f, 40f), new ScreenBox(300f, 10f, 100f, 40f).ClearOf([notice], Area));
        Assert.Equal(new ScreenBox(900f, 560f, 100f, 40f), new ScreenBox(970f, 900f, 100f, 40f).Within(Area));
        Assert.Equal(new ScreenBox(0f, 0f, 100f, 40f), new ScreenBox(-30f, -1f, 100f, 40f).Within(Area));
        var everywhere = new ScreenBox(0f, 0f, 1000f, 600f);
        Assert.Equal(new ScreenBox(5f, 5f, 10f, 10f), new ScreenBox(5f, 5f, 10f, 10f).ClearOf([everywhere], Area));
    }
}
