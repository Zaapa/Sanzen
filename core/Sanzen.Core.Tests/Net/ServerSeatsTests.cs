using Sanzen.Core.Net.Protocol;

namespace Sanzen.Core.Tests.Net;

/// <summary>
/// SNZ-292 (A-46, ARCHITETTURA §6.5): sul server dedicato i 4 posti sono di 4 client, perché il server non è un giocatore; con le
/// iscrizioni chiuse chi non è membro della partita trova «Questa partita non accoglie nuovi giocatori», dopo versione, dati e posti.
/// L'ospite di oggi resta com'era (SessionRosterTests).
/// </summary>
public sealed class ServerSeatsTests
{
    private static readonly HostIdentity Host = new("0.1.0", 1, "aaaa");

    [Fact]
    public void OnTheServer_FourClientsFillTheGame_AndTheFifthIsRejected()
    {
        var roster = new SessionRoster(Guid.Empty, hostPlays: false);
        Assert.Equal(0, roster.PlayerCount);
        for (var peer = 2; peer <= 5; peer++)
        {
            Assert.Null(roster.Admit(peer, Request(), Host));
            Assert.True(roster.Confirm(peer));
        }

        Assert.Equal(4, roster.PlayerCount);
        Assert.Equal(JoinRejection.SessionFull, roster.Admit(6, Request(), Host));
        Assert.Equal([2, 3, 4, 5], roster.Joined.Select(seat => seat.PeerId));
    }

    [Fact]
    public void WithClosedEnrolment_AMemberEnters_AndANewcomerIsRejected()
    {
        var member = Guid.NewGuid();
        var roster = new SessionRoster(Guid.Empty, false, id => id == member);

        Assert.Equal(JoinRejection.ClosedToNewMembers, roster.Admit(2, Request(), Host));
        Assert.Equal(0, roster.PlayerCount);
        Assert.Null(roster.Admit(3, Request(memberId: member), Host));
        Assert.Equal(1, roster.PlayerCount);
    }

    [Fact]
    public void ClosedEnrolment_ComesAfterVersionDataAndSeats()
    {
        var roster = new SessionRoster(Guid.Empty, false, _ => false);

        Assert.Equal(JoinRejection.VersionMismatch, roster.Admit(2, Request() with { ProtocolVersion = 2 }, Host));
        Assert.Equal(JoinRejection.ContentMismatch, roster.Admit(3, Request(contentHash: "bbbb"), Host));

        var full = new SessionRoster(Guid.Empty, false, id => id != Guid.Empty);
        for (var peer = 2; peer <= 5; peer++)
        {
            Assert.Null(full.Admit(peer, Request(), Host));
        }

        Assert.Equal(JoinRejection.SessionFull, full.Admit(6, Request(memberId: Guid.Empty), Host));
    }

    [Fact]
    public void AMemberAlreadyIn_IsStillRejectedAsInGame()
    {
        var member = Guid.NewGuid();
        var roster = new SessionRoster(Guid.Empty, false, id => id == member);
        Assert.Null(roster.Admit(2, Request(memberId: member), Host));

        Assert.Equal(JoinRejection.MemberInGame, roster.Admit(3, Request(memberId: member), Host));
    }

    [Fact]
    public void TheHostOfToday_StillTakesASeat()
    {
        var roster = new SessionRoster(Guid.NewGuid());

        Assert.Equal(1, roster.PlayerCount);
    }

    [Fact]
    public void TheNewRejection_HasAStableCode()
    {
        Assert.Equal("join.closed_to_new", JoinRejection.ClosedToNewMembers.Code());
        Assert.Equal(JoinRejection.ClosedToNewMembers, JoinRejectionCodes.Parse("join.closed_to_new"));
        Assert.Equal(JoinRejection.ClosedToNewMembers, JoinReply.FromBytes(JoinReply.For(JoinRejection.ClosedToNewMembers, Host).ToBytes()).Reason);
    }

    [Fact]
    public void AMemberTag_HasOnlyTheFirstEightDigits()
    {
        var member = Guid.Parse("0f8e7d6c-5b4a-3928-1706-f5e4d3c2b1a0");

        Assert.Equal("0f8e7d6c…", MemberTag.Of(member));
        Assert.DoesNotContain("5b4a", MemberTag.Of(member), StringComparison.Ordinal);
    }

    private static JoinRequest Request(string contentHash = "aaaa", Guid? memberId = null) =>
        new("0.1.0", 1, contentHash, memberId ?? Guid.NewGuid(), null);
}
