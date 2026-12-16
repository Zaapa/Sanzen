using Sanzen.Core.Common;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Net;

/// <summary>SNZ-127, ARCHITETTURA §6.1: dove l'ospite vede il corpo dentro un muro o una lastra (<see cref="Footing.FitsBody"/>), chi lo dice è respinto, in qualunque posa.</summary>
public sealed class BodyFitMoveTests
{
    private static readonly MoveLimits Limits = TestMovement.At(8f);
    private static readonly Footing Free = new(true, false);
    private static readonly Footing Blocked = new(true, false, FitsBody: false);

    [Theory]
    [InlineData(ImpulseKind.None, true)]
    [InlineData(ImpulseKind.None, false)]
    [InlineData(ImpulseKind.Slide, true)]
    [InlineData(ImpulseKind.Dash, false)]
    public void Submit_WhoseBodyIsInsideSomething_IsRejected_InEveryPosture(ImpulseKind impulse, bool isLow)
    {
        var authority = new MoveAuthority(new BodyState(0, 0, 0, 0, 0, isLow), Limits);

        Assert.Equal(MoveVerdict.Accepted, authority.Submit(0, new BodyState(1000, 0, 0, -0.05f, 0, isLow, impulse), 1000, true, Free));
        Assert.Equal(MoveVerdict.Rejected, authority.Submit(0, new BodyState(1033, 0, 0, -0.1f, 0, isLow, impulse), 1033, true, Blocked));
        Assert.Equal(1, authority.Epoch);
        Assert.True(authority.LastGood.Z > -0.1f);
    }

    [Fact]
    public void Submit_WhoseBodyIsInsideSomething_WhenDead_IsLeftThere()
    {
        var authority = new MoveAuthority(new BodyState(0, 0, 0, 0, 0, true), Limits);

        Assert.Equal(MoveVerdict.Accepted, authority.Submit(0, new BodyState(1000, 0, 0, 0, 0, true), 1000, false, Blocked));
    }
}
