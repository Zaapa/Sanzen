using Sanzen.Core.Common;
using Sanzen.Core.Net.Protocol;

namespace Sanzen.Core.Tests.Net;

/// <summary>
/// T-010: chi riceve lo stato di un'entità lo tiene in ordine d'istante e lo mostra interpolando fra i
/// due campioni intorno all'istante da mostrare; uno stato vecchio o fuori ordine si scarta.
/// </summary>
public sealed class InterpolationBufferTests
{
    [Fact]
    public void AnEmptyBuffer_HasNothingToShow()
    {
        var buffer = new InterpolationBuffer();

        Assert.Null(buffer.Latest);
        Assert.Null(buffer.Sample(100));
        Assert.Equal(0, buffer.Count);
    }

    [Fact]
    public void AStateOlderOrEqualToTheLatest_IsDiscarded()
    {
        var buffer = new InterpolationBuffer();

        Assert.True(buffer.Add(new BodyState(100, 1, 0, 0, 0)));
        Assert.True(buffer.Add(new BodyState(150, 2, 0, 0, 0)));
        Assert.False(buffer.Add(new BodyState(120, 9, 0, 0, 0)));
        Assert.False(buffer.Add(new BodyState(150, 9, 0, 0, 0)));

        Assert.Equal(2, buffer.Count);
        Assert.Equal(new BodyState(150, 2, 0, 0, 0), buffer.Latest);
    }

    // SNZ-24: chi va in un altro luogo non attraversa ciò che sta in mezzo.
    [Fact]
    public void WhoTravels_IsWhereHeWas_UntilHeIsThere()
    {
        var buffer = new InterpolationBuffer();
        buffer.Add(new BodyState(100, 2040, 0, 78, 0));
        buffer.Add(new BodyState(150, 4030, 0, 32, 0));

        Assert.Equal(2040f, buffer.Sample(149)!.Value.X);
        Assert.Equal(4030f, buffer.Sample(150)!.Value.X);
    }

    [Fact]
    public void ANonFiniteState_IsDiscarded()
    {
        var buffer = new InterpolationBuffer();

        Assert.False(buffer.Add(new BodyState(100, float.NaN, 0, 0, 0)));
        Assert.False(buffer.Add(new BodyState(100, 0, 0, float.PositiveInfinity, 0)));
        Assert.Null(buffer.Latest);
    }

    [Fact]
    public void BetweenTwoStates_ThePositionIsInterpolated()
    {
        var buffer = new InterpolationBuffer();
        buffer.Add(new BodyState(100, 0, 0, 0, 0));
        buffer.Add(new BodyState(200, 10, 2, -4, 0));

        var sample = buffer.Sample(125)!.Value;

        Assert.Equal(125, sample.Stamp);
        Assert.Equal(2.5f, sample.X, 4);
        Assert.Equal(0.5f, sample.Y, 4);
        Assert.Equal(-1f, sample.Z, 4);
    }

    [Fact]
    public void TheYaw_TurnsTheShortWay()
    {
        var buffer = new InterpolationBuffer();
        buffer.Add(new BodyState(0, 0, 0, 0, 3.0f));
        buffer.Add(new BodyState(100, 0, 0, 0, -3.0f));

        var yaw = buffer.Sample(50)!.Value.Yaw;

        // Da 3 a -3 radianti la via corta passa per π, non per 0.
        Assert.True(MathF.Abs(MathF.Abs(yaw) - MathF.PI) < 0.01f, $"imbardata {yaw}");
    }

    [Fact]
    public void BeforeTheFirstAndAfterTheLatest_TheNearestStateHolds()
    {
        var buffer = new InterpolationBuffer();
        buffer.Add(new BodyState(100, 1, 0, 0, 0));
        buffer.Add(new BodyState(200, 5, 0, 0, 0));

        Assert.Equal(1f, buffer.Sample(50)!.Value.X);
        Assert.Equal(5f, buffer.Sample(900)!.Value.X);
    }

    [Fact]
    public void TheLatestAtOrBefore_IsAReceivedState()
    {
        var buffer = new InterpolationBuffer();
        buffer.Add(new BodyState(100, 1, 0, 0, 0));
        buffer.Add(new BodyState(150, 2, 0, 0, 0));
        buffer.Add(new BodyState(200, 3, 0, 0, 0));

        Assert.Equal(new BodyState(150, 2, 0, 0, 0), buffer.LatestAtOrBefore(199));
        Assert.Equal(new BodyState(200, 3, 0, 0, 0), buffer.LatestAtOrBefore(200));
        Assert.Null(buffer.LatestAtOrBefore(99));
        Assert.True(buffer.TryGetExact(150, out var exact));
        Assert.Equal(2f, exact.X);
        Assert.False(buffer.TryGetExact(151, out _));
    }

    [Fact]
    public void OnlyTheRecentPast_IsKept()
    {
        var buffer = new InterpolationBuffer();
        for (var stamp = 0; stamp <= 10_000; stamp += 50)
        {
            buffer.Add(new BodyState(stamp, stamp, 0, 0, 0));
        }

        Assert.False(buffer.TryGetExact(10_000 - NetTiming.HistoryMsec - 50, out _));
        Assert.True(buffer.TryGetExact(10_000 - NetTiming.HistoryMsec, out _));
        Assert.Equal((NetTiming.HistoryMsec / 50) + 1, buffer.Count);
    }

    [Theory]
    [InlineData(ImpulseKind.None, ImpulseKind.Dash, ImpulseKind.Dash)]
    [InlineData(ImpulseKind.Slide, ImpulseKind.Dash, ImpulseKind.Dash)]
    [InlineData(ImpulseKind.Dash, ImpulseKind.None, ImpulseKind.Dash)]
    [InlineData(ImpulseKind.None, ImpulseKind.Slide, ImpulseKind.None)]
    public void ADashShowsFromItsFirstMetre(ImpulseKind before, ImpulseKind after, ImpulseKind shown)
    {
        // SNZ-113: fra uno stato e l'altro un dash fa più di un metro, e senza la posa sembrerebbe scivolare in piedi.
        var buffer = new InterpolationBuffer();
        buffer.Add(new BodyState(1000, 0f, 0f, 0f, 0f, Impulse: before));
        buffer.Add(new BodyState(1050, 1f, 0f, 0f, 0f, Impulse: after));

        Assert.Equal(shown, buffer.Sample(1010)!.Value.Impulse);
    }
}
