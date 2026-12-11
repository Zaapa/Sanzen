using Sanzen.Core.Net.Protocol;

namespace Sanzen.Core.Tests.Net;

/// <summary>
/// T-009, RF-08, D-51: l'ospite controlla l'ingresso nell'ordine del criterio. Versione del gioco o
/// protocolVersion diversi → «Versione diversa»; contentHash diverso → «Dati di gioco diversi»; poi
/// «Partita piena» con 4 giocatori.
/// </summary>
public sealed class JoinPolicyTests
{
    private static readonly HostIdentity Host = new("0.1.0", 1, "aaaa");
    private static readonly Guid Member = Guid.Parse("11111111-2222-4333-8444-555555555555");

    [Fact]
    public void SameVersionsAndData_WithAFreeSeat_IsAccepted()
    {
        Assert.Null(JoinPolicy.Check(Request("0.1.0", 1, "aaaa"), Host, playersInSession: 3));
        Assert.Null(JoinPolicy.Check(Request("0.1.0", 1, "aaaa"), Host, playersInSession: 1));
    }

    [Theory]
    [InlineData("0.2.0", 1, "aaaa")]
    [InlineData("0.1.0", 2, "aaaa")]
    [InlineData("0.2.0", 1, "bbbb")]
    [InlineData("0.1.0", 2, "bbbb")]
    public void ADifferentVersion_IsCheckedFirst(string gameVersion, int protocol, string contentHash)
    {
        Assert.Equal(JoinRejection.VersionMismatch, JoinPolicy.Check(Request(gameVersion, protocol, contentHash), Host, playersInSession: 4));
    }

    [Fact]
    public void AnUnreadableRequest_IsADifferentVersion()
    {
        Assert.Equal(JoinRejection.VersionMismatch, JoinPolicy.Check(null, Host, playersInSession: 1));
    }

    [Fact]
    public void DifferentData_IsCheckedBeforeTheSeats()
    {
        Assert.Equal(JoinRejection.ContentMismatch, JoinPolicy.Check(Request("0.1.0", 1, "bbbb"), Host, playersInSession: 4));
        Assert.Equal(JoinRejection.ContentMismatch, JoinPolicy.Check(Request("0.1.0", 1, "AAAA"), Host, playersInSession: 1));
    }

    [Fact]
    public void WithFourPlayers_TheFifthFindsTheGameFull()
    {
        Assert.Equal(JoinRejection.SessionFull, JoinPolicy.Check(Request("0.1.0", 1, "aaaa"), Host, playersInSession: NetProtocol.MaxPlayers));
    }

    [Fact]
    public void EveryRejection_HasAStableCodeThatReadsBack()
    {
        foreach (var rejection in Enum.GetValues<JoinRejection>())
        {
            Assert.Equal(rejection, JoinRejectionCodes.Parse(rejection.Code()));
        }

        Assert.Equal("join.version_mismatch", JoinRejection.VersionMismatch.Code());
        Assert.Equal("join.content_mismatch", JoinRejection.ContentMismatch.Code());
        Assert.Equal("join.session_full", JoinRejection.SessionFull.Code());
        Assert.Equal(JoinRejection.VersionMismatch, JoinRejectionCodes.Parse("join.from_the_future"));
    }

    private static JoinRequest Request(string gameVersion, int protocol, string contentHash) =>
        new(gameVersion, protocol, contentHash, Member, "Mario");
}
