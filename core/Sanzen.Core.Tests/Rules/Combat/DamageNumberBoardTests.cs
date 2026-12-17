using Sanzen.Core.Rules.Combat;
using static Sanzen.Core.Tests.Rules.Combat.CombatTestContent;

namespace Sanzen.Core.Tests.Rules.Combat;

// SNZ-225: i numeri a schermo. Ognuno sale e svanisce entro la sua durata; più colpi ravvicinati sullo stesso bersaglio prendono ognuno la sua
// corsia, e quando le corsie sono tutte prese il più vecchio lascia il posto al nuovo: due numeri dello stesso bersaglio non stanno mai uno
// sull'altro. I posti sono fissi: niente nasce a ogni fotogramma.
public class DamageNumberBoardTests
{
    private static readonly DamageNumber Twelve = new(DamageNumberKind.EnemyDamage, 12);

    [Fact]
    public void ANumber_RisesAndFades_WithinItsSeconds()
    {
        var board = new DamageNumberBoard(capacity: 8, lanes: 3, seconds: 0.8);
        var slot = board.Add(Id(1), Twelve);

        Assert.True(board[slot].IsLive);
        Assert.Equal((0f, 1f), (board[slot].Rise, board[slot].Alpha));

        board.Advance(0.4);
        Assert.InRange(board[slot].Rise, 0.5f, 1f);
        Assert.InRange(board[slot].Alpha, 0.01f, 1f);

        board.Advance(0.4);
        Assert.False(board[slot].IsLive);
        Assert.Equal(0, board.LiveCount);
    }

    [Fact]
    public void CloseHitsOnTheSameTarget_TakeDifferentLanes()
    {
        var board = new DamageNumberBoard(capacity: 8, lanes: 3, seconds: 0.8);

        var lanes = new[] { board.Add(Id(1), Twelve), board.Add(Id(1), Twelve), board.Add(Id(1), Twelve) }.Select(slot => board[slot].Lane).ToList();

        Assert.Equal([0, 1, 2], lanes);
        Assert.Equal(0, board[board.Add(Id(2), Twelve)].Lane);
    }

    [Fact]
    public void WithEveryLaneTaken_TheOldestOfThatTargetMakesRoom()
    {
        var board = new DamageNumberBoard(capacity: 8, lanes: 2, seconds: 0.8);
        var first = board.Add(Id(1), Twelve);
        board.Advance(0.1);
        var second = board.Add(Id(1), Twelve);
        board.Advance(0.1);

        var third = board.Add(Id(1), new DamageNumber(DamageNumberKind.EnemyDamage, 5));

        Assert.Equal(first, third);
        Assert.Equal((0, 5), (board[third].Lane, board[third].Number.Value));
        Assert.True(board[second].IsLive);
        Assert.Equal(2, board.LiveCount);
    }

    [Fact]
    public void AFreedLane_IsTakenAgain()
    {
        var board = new DamageNumberBoard(capacity: 8, lanes: 3, seconds: 0.8);
        board.Add(Id(1), Twelve);
        board.Advance(0.5);
        board.Add(Id(1), Twelve);
        board.Advance(0.4);

        Assert.Equal(0, board[board.Add(Id(1), Twelve)].Lane);
    }

    [Fact]
    public void WithEverySlotTaken_TheOldestNumberMakesRoom()
    {
        var board = new DamageNumberBoard(capacity: 2, lanes: 3, seconds: 0.8);
        var oldest = board.Add(Id(1), Twelve);
        board.Advance(0.1);
        board.Add(Id(2), Twelve);

        Assert.Equal(oldest, board.Add(Id(3), Twelve));
        Assert.Equal(Id(3), board[oldest].Target);
    }

    [Fact]
    public void Clear_TakesEveryNumberAway()
    {
        var board = new DamageNumberBoard(capacity: 4, lanes: 2, seconds: 0.8);
        board.Add(Id(1), Twelve);

        board.Clear();

        Assert.Equal(0, board.LiveCount);
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(1, 1, 1)]
    [InlineData(2, -1, 1)]
    [InlineData(3, 0, 2)]
    [InlineData(4, 1, 3)]
    public void TheLanes_GoUpAndToTheSides(int lane, int column, int row) =>
        Assert.Equal((column, row), DamageNumberBoard.LaneOffset(lane));

    [Fact]
    public void ABoardWithoutRoom_IsADefect()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new DamageNumberBoard(0, 1, 0.8));
        Assert.Throws<ArgumentOutOfRangeException>(() => new DamageNumberBoard(4, 0, 0.8));
        Assert.Throws<ArgumentOutOfRangeException>(() => new DamageNumberBoard(4, 1, 0));
    }
}
