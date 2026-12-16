using System.Numerics;
using Sanzen.Core.Net.Protocol;

namespace Sanzen.Core.Tests.Net;

/// <summary>SNZ-130: chi l'ospite porta con sé in un luogo ha il suo posto libero, vicino all'inizio, dove c'è spazio.</summary>
public sealed class GroupSeatsTests
{
    private static readonly Vector3 Start = new(10f, 0f, 20f);

    [Fact]
    public void FourPlayers_HaveFourSeats_AllApart_AndNearTheStart()
    {
        var taken = new List<Vector3> { Start };
        for (var other = 0; other < 3; other++)
        {
            taken.Add(GroupSeats.Pick(Start, taken, _ => true));
        }

        Assert.Equal(4, taken.Distinct().Count());
        foreach (var seat in taken)
        {
            Assert.All(taken.Where(other => other != seat), other => Assert.True(Vector2.Distance(new(seat.X, seat.Z), new(other.X, other.Z)) >= GroupSeats.Spacing - 0.001f));
            Assert.True(Vector3.Distance(seat, Start) <= GroupSeats.Spacing * 1.5f, $"{seat} è lontano dall'inizio");
            Assert.Equal(Start.Y, seat.Y);
        }
    }

    [Fact]
    public void WhereThereIsNoRoom_NoOneIsPut()
    {
        // Un corridoio largo 2 m, lungo l'asse z: i posti a lato dell'inizio sono nel muro.
        bool InTheCorridor(Vector3 seat) => MathF.Abs(seat.X - Start.X) < 1f;
        var taken = new List<Vector3> { Start };
        taken.Add(GroupSeats.Pick(Start, taken, InTheCorridor));
        taken.Add(GroupSeats.Pick(Start, taken, InTheCorridor));

        Assert.All(taken, seat => Assert.True(InTheCorridor(seat), $"{seat} è nel muro"));
        Assert.Equal(3, taken.Distinct().Count());
    }

    [Fact]
    public void TheStartItself_IsTheFirstSeat_IfFree()
    {
        Assert.Equal(Start, GroupSeats.Pick(Start, [], _ => true));
        Assert.NotEqual(Start, GroupSeats.Pick(Start, [Start + new Vector3(0.5f, 0f, 0f)], _ => true));
    }

    [Fact]
    public void WithNoSeatAtAll_TheStartStays()
    {
        Assert.Equal(Start, GroupSeats.Pick(Start, [Start], _ => false));
    }
}
