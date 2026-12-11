using Sanzen.Core.Net.Protocol;

namespace Sanzen.Core.Tests.Net;

/// <summary>
/// T-009, RF-02: i posti della partita. L'ospite ne occupa uno, ogni client accolto uno; con 4 giocatori
/// il quinto trova la partita piena, e un rifiutato non cambia il conteggio.
/// </summary>
public sealed class SessionRosterTests
{
    private static readonly HostIdentity Host = new("0.1.0", 1, "aaaa");

    [Fact]
    public void AloneTheHostIsOnePlayer()
    {
        var roster = new SessionRoster();

        Assert.Equal(1, roster.PlayerCount);
        Assert.Empty(roster.Joined);
    }

    [Fact]
    public void ThreeClientsFillTheGame_AndTheFifthPlayerIsRejected()
    {
        var roster = new SessionRoster();
        for (var peer = 2; peer <= 4; peer++)
        {
            Assert.Null(roster.Admit(peer, Request(), Host));
            Assert.True(roster.Confirm(peer));
        }

        Assert.Equal(4, roster.PlayerCount);
        Assert.Equal(JoinRejection.SessionFull, roster.Admit(5, Request(), Host));
        Assert.Equal(4, roster.PlayerCount);
        Assert.Equal([2, 3, 4], roster.Joined.Select(seat => seat.PeerId));
    }

    [Fact]
    public void AnAcceptedClient_TakesItsSeatBeforeTheConnectionIsComplete()
    {
        var roster = new SessionRoster();
        Assert.Null(roster.Admit(2, Request(), Host));
        Assert.Null(roster.Admit(3, Request(), Host));
        Assert.Null(roster.Admit(4, Request(), Host));

        Assert.Equal(JoinRejection.SessionFull, roster.Admit(5, Request(), Host));
        Assert.Empty(roster.Joined);
    }

    [Fact]
    public void ARejectedClient_DoesNotChangeTheGame()
    {
        var roster = new SessionRoster();
        Assert.Null(roster.Admit(2, Request(), Host));
        roster.Confirm(2);

        Assert.Equal(JoinRejection.ContentMismatch, roster.Admit(3, Request(contentHash: "bbbb"), Host));
        Assert.Equal(JoinRejection.VersionMismatch, roster.Admit(4, null, Host));
        Assert.False(roster.Confirm(3));

        Assert.Equal(2, roster.PlayerCount);
        Assert.Equal(2, Assert.Single(roster.Joined).PeerId);
    }

    [Fact]
    public void ALeavingClient_FreesItsSeat()
    {
        var roster = new SessionRoster();
        for (var peer = 2; peer <= 4; peer++)
        {
            roster.Admit(peer, Request(), Host);
            roster.Confirm(peer);
        }

        Assert.True(roster.Release(3));
        Assert.False(roster.Release(3));
        Assert.Null(roster.Admit(6, Request(), Host));
        Assert.Equal(4, roster.PlayerCount);
    }

    [Fact]
    public void AnAcceptedClient_HoldsItsSeat_ARejectedOneDoesNot()
    {
        var roster = new SessionRoster();
        roster.Admit(2, Request(), Host);
        roster.Admit(3, Request(contentHash: "bbbb"), Host);

        Assert.True(roster.Holds(2));
        Assert.False(roster.Holds(3));
        roster.Release(2);
        Assert.False(roster.Holds(2));
    }

    [Fact]
    public void TheSeatRemembersTheMember()
    {
        var member = Guid.Parse("99999999-8888-4777-8666-555555555555");
        var roster = new SessionRoster();
        roster.Admit(7, new JoinRequest("0.1.0", 1, "aaaa", member, "Luigi"), Host);
        roster.Confirm(7);

        var seat = Assert.Single(roster.Joined);
        Assert.Equal(member, seat.MemberId);
        Assert.Equal("Luigi", seat.DisplayName);
    }

    private static JoinRequest Request(string contentHash = "aaaa") => new("0.1.0", 1, contentHash, Guid.NewGuid(), null);
}
