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

    // SNZ-22: la difficoltà conta i giocatori collegati, non i posti; sul server dedicato l'ospite non è un giocatore.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheConnectedPlayers_AreTheJoinedClients_AndTheHostIfItPlays(bool hostPlays)
    {
        var roster = new SessionRoster(Guid.Empty, hostPlays);
        var host = hostPlays ? 1 : 0;
        Assert.Equal(host, roster.ConnectedPlayers);

        Assert.Null(roster.Admit(2, Request(), Host));
        Assert.Null(roster.Admit(3, Request(), Host));
        Assert.Equal(host, roster.ConnectedPlayers);

        Assert.True(roster.Confirm(2));
        Assert.True(roster.Confirm(3));
        Assert.Equal(host + 2, roster.ConnectedPlayers);

        Assert.True(roster.Release(2));
        Assert.Equal(host + 1, roster.ConnectedPlayers);
    }

    [Fact]
    public void TheJoinedList_IsTheSameUntilASeatChanges()
    {
        // SNZ-296: l'ospite la legge a ogni passo di fisica; costruirla ogni volta allocava a ogni passo.
        var roster = new SessionRoster();
        var empty = roster.Joined;
        Assert.Same(empty, roster.Joined);
        Assert.Null(roster.Admit(2, Request(), Host));
        Assert.Same(empty, roster.Joined);
        Assert.True(roster.Confirm(2));
        var one = roster.Joined;
        Assert.Equal([2], one.Select(seat => seat.PeerId));
        Assert.Same(one, roster.Joined);
        Assert.True(roster.Release(2));
        Assert.Empty(roster.Joined);
        Assert.NotSame(one, roster.Joined);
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

    [Fact]
    public void AMemberAlreadyInTheGame_CannotEnterAgain_WithTheSameIdentity()
    {
        // T-011, RF-04: chi si presenta col memberId di un altro che è dentro non prende il suo personaggio.
        var member = Guid.Parse("99999999-8888-4777-8666-555555555555");
        var roster = new SessionRoster();
        Assert.Null(roster.Admit(2, new JoinRequest("0.1.0", 1, "aaaa", member, "Luigi"), Host));
        roster.Confirm(2);

        Assert.Equal(JoinRejection.MemberInGame, roster.Admit(3, new JoinRequest("0.1.0", 1, "aaaa", member, "Altro"), Host));
        Assert.Equal(2, roster.PlayerCount);
        Assert.False(roster.Holds(3));

        // Uscito lui, il suo memberId rientra: l'identità del membro non è un'autenticazione (A-09).
        roster.Release(2);
        Assert.Null(roster.Admit(4, new JoinRequest("0.1.0", 1, "aaaa", member, "Luigi"), Host));
    }

    [Fact]
    public void NobodyEnters_WithTheIdentityOfTheHost()
    {
        var hostMember = Guid.Parse("12121212-8888-4777-8666-555555555555");
        var roster = new SessionRoster(hostMember);

        Assert.Equal(JoinRejection.MemberInGame, roster.Admit(2, new JoinRequest("0.1.0", 1, "aaaa", hostMember, null), Host));
        Assert.Equal(1, roster.PlayerCount);
    }

    [Fact]
    public void TheSeatOfAPeer_IsFoundByPeer()
    {
        var member = Guid.Parse("99999999-8888-4777-8666-555555555555");
        var roster = new SessionRoster();
        roster.Admit(5, new JoinRequest("0.1.0", 1, "aaaa", member, "Luigi"), Host);

        Assert.Equal(member, roster.SeatOf(5)?.MemberId);
        Assert.Null(roster.SeatOf(6));
    }

    private static JoinRequest Request(string contentHash = "aaaa") => new("0.1.0", 1, contentHash, Guid.NewGuid(), null);
}
