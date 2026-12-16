using Sanzen.Core.Net.Protocol;

namespace Sanzen.Core.Tests.Net;

// SNZ-213: i comandi della console di prova passano dall'ospite, e solo da chi è entrato coi comandi di prova.
public sealed class DebugCommandMessagesTests
{
    private static readonly HostIdentity Host = new("0.1.0", NetProtocol.Version, "aaaa");

    [Fact]
    public void TheRequestAndTheOutcome_GoAndComeBack()
    {
        var request = DebugCommandRequest.FromBytes(new DebugCommandRequest("vai rv_caverna").ToBytes());
        var outcome = DebugCommandOutcome.FromBytes(new DebugCommandOutcome(false, "error.console.unknown_place", new Dictionary<string, string> { ["value"] = "x" }).ToBytes());

        Assert.Equal("vai rv_caverna", request?.Line);
        Assert.NotNull(outcome);
        Assert.False(outcome.Done);
        Assert.Equal("x", outcome.Values["value"]);
        Assert.Null(DebugCommandRequest.FromBytes(outcome.ToBytes()));
    }

    [Fact]
    public void TheJoinRequest_SaysIfTheClientHasTheDebugCommands_AndTheSeatRemembersIt()
    {
        var roster = new SessionRoster();
        var with = JoinRequest.From(Host, Guid.NewGuid(), "Aiko", debugCommands: true);
        var without = JoinRequest.From(Host, Guid.NewGuid(), "Ren");

        Assert.True(JoinRequest.FromBytes(with.ToBytes())?.DebugCommands);
        Assert.Null(roster.Admit(2, JoinRequest.FromBytes(with.ToBytes()), Host));
        Assert.Null(roster.Admit(3, JoinRequest.FromBytes(without.ToBytes()), Host));
        roster.Confirm(2);
        roster.Confirm(3);

        Assert.True(roster.SeatOf(2)?.DebugCommands);
        Assert.False(roster.SeatOf(3)?.DebugCommands);
    }

    [Fact]
    public void TheHost_RunsTheCommandsOnlyOfWhoCameInWithThem_AndOnlyIfItHasThemToo()
    {
        var with = new SessionSeat(2, Guid.NewGuid(), "Aiko", true, DebugCommands: true);
        var without = with with { DebugCommands = false };

        Assert.True(DebugCommandPolicy.Allows(true, with));
        Assert.False(DebugCommandPolicy.Allows(true, without));
        Assert.False(DebugCommandPolicy.Allows(false, with));
        Assert.False(DebugCommandPolicy.Allows(true, with with { Connected = false }));
        Assert.False(DebugCommandPolicy.Allows(true, null));
    }
}
