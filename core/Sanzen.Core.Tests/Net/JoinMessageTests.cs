using System.Text;
using Sanzen.Core.Net.Protocol;

namespace Sanzen.Core.Tests.Net;

/// <summary>
/// T-009, ARCHITETTURA §6.5 e §11.5: il primo messaggio del client e la risposta dell'ospite, col loro
/// numero di tipo stabile; un messaggio che non si legge è di un'altra versione.
/// </summary>
public sealed class JoinMessageTests
{
    private static readonly Guid Member = Guid.Parse("11111111-2222-4333-8444-555555555555");
    private static readonly HostIdentity Host = new("0.2.0", 1, "abc");

    [Fact]
    public void TheRequest_CarriesVersionsDataAndMember()
    {
        var request = JoinRequest.From(new HostIdentity("0.1.0", 1, "abc"), Member, null);

        var bytes = request.ToBytes();

        Assert.Equal(JoinRequest.TypeId, bytes[0]);
        Assert.Equal(request, JoinRequest.FromBytes(bytes));
        Assert.Contains("\"memberId\":\"11111111-2222-4333-8444-555555555555\"", Encoding.UTF8.GetString(bytes), StringComparison.Ordinal);
    }

    [Fact]
    public void AnUnreadableRequest_IsNull()
    {
        var good = new JoinRequest("0.1.0", 1, "abc", Member, "Mario").ToBytes();
        var otherType = (byte[])good.Clone();
        otherType[0] = 9;

        Assert.Null(JoinRequest.FromBytes(null));
        Assert.Null(JoinRequest.FromBytes([]));
        Assert.Null(JoinRequest.FromBytes(otherType));
        Assert.Null(JoinRequest.FromBytes([JoinRequest.TypeId, .. "{ non è json"u8.ToArray()]));
        Assert.Null(JoinRequest.FromBytes([JoinRequest.TypeId, .. "{\"protocolVersion\":1}"u8.ToArray()]));
        Assert.Null(JoinRequest.FromBytes(new byte[NetMessage.MaxLength + 1]));
    }

    [Fact]
    public void TheReply_SaysAcceptedOrTheReason()
    {
        Assert.True(JoinReply.FromBytes(JoinReply.For(null, Host).ToBytes()).IsAccepted);
        foreach (var rejection in Enum.GetValues<JoinRejection>())
        {
            var reply = JoinReply.FromBytes(JoinReply.For(rejection, Host).ToBytes());
            Assert.False(reply.IsAccepted);
            Assert.Equal(rejection, reply.Reason);
        }
    }

    // SNZ-342, §12.2: il rifiuto per versione porta la versione del gioco dell'ospite; gli altri esiti nessuna.
    [Fact]
    public void OnlyTheVersionRejection_CarriesTheHostGameVersion()
    {
        var mismatch = JoinReply.FromBytes(JoinReply.For(JoinRejection.VersionMismatch, Host).ToBytes());

        Assert.Equal("0.2.0", mismatch.ServerGameVersion);
        Assert.Null(JoinReply.FromBytes(JoinReply.For(null, Host).ToBytes()).ServerGameVersion);
        foreach (var rejection in Enum.GetValues<JoinRejection>().Where(r => r != JoinRejection.VersionMismatch))
        {
            Assert.Null(JoinReply.FromBytes(JoinReply.For(rejection, Host).ToBytes()).ServerGameVersion);
        }
    }

    // A-47: la forma, che da qui non cambia più. Un campo null non si scrive: l'accolto e gli altri rifiuti sono i byte di prima.
    [Fact]
    public void TheReply_HasTheFixedShape()
    {
        Assert.Equal("{\"rejection\":\"join.version_mismatch\",\"serverGameVersion\":\"0.2.0\"}",
            Encoding.UTF8.GetString(JoinReply.For(JoinRejection.VersionMismatch, Host).ToBytes().AsSpan(1)));
        Assert.Equal("{\"rejection\":null}", Encoding.UTF8.GetString(JoinReply.For(null, Host).ToBytes().AsSpan(1)));
        Assert.Equal("{\"rejection\":\"join.session_full\"}", Encoding.UTF8.GetString(JoinReply.For(JoinRejection.SessionFull, Host).ToBytes().AsSpan(1)));
    }

    // Un client nuovo davanti a un ospite di prima: il campo manca e vale null, «Versione diversa» come oggi.
    [Fact]
    public void AReplyFromAnOlderHost_HasNoVersion()
    {
        var reply = JoinReply.FromBytes([JoinReply.TypeId, .. "{\"rejection\":\"join.version_mismatch\"}"u8.ToArray()]);

        Assert.Equal(JoinRejection.VersionMismatch, reply.Reason);
        Assert.Null(reply.ServerGameVersion);
        Assert.Null(reply.ShownServerVersion("0.1.0"));
    }

    // Un client di prima (il record con il solo rejection, JsonDefaults.Strict) non legge il campo nuovo e ricade su «Versione
    // diversa»; l'ingresso accolto lo legge come prima.
    [Fact]
    public void AnOlderClient_ReadsVersionMismatchOrAccepted()
    {
        var mismatch = NetMessage.Read<OlderReply>(JoinReply.TypeId, JoinReply.For(JoinRejection.VersionMismatch, Host).ToBytes());
        var accepted = NetMessage.Read<OlderReply>(JoinReply.TypeId, JoinReply.For(null, Host).ToBytes());

        Assert.Null(mismatch);
        Assert.NotNull(accepted);
        Assert.Null(accepted.Rejection);
    }

    [Theory]
    [InlineData("0.2.0", "0.1.0", "0.2.0")]
    [InlineData("0.0.9", "0.1.0", "0.0.9")]
    [InlineData("0.1.0", "0.1.0", null)]
    [InlineData(null, "0.1.0", null)]
    [InlineData("", "0.1.0", null)]
    [InlineData("v0.2.0", "0.1.0", null)]
    [InlineData("0.2.0/../x", "0.1.0", null)]
    [InlineData("0.2.0 ", "0.1.0", null)]
    [InlineData("1234.5678.90123", "0.1.0", null)]
    public void TheShownVersion_IsOnlyAWellFormedDifferentOne(string? serverVersion, string own, string? shown)
    {
        Assert.Equal(shown, new JoinReply(JoinRejectionCodes.VersionMismatch, serverVersion).ShownServerVersion(own));
    }

    [Fact]
    public void OtherRejections_ShowNoVersion()
    {
        Assert.Null(new JoinReply(JoinRejectionCodes.SessionFull, "0.2.0").ShownServerVersion("0.1.0"));
        Assert.Null(JoinReply.Accepted.ShownServerVersion("0.1.0"));
    }

    private sealed record OlderReply(string? Rejection);

    [Fact]
    public void AnUnreadableReply_IsADifferentVersion()
    {
        var reply = JoinReply.FromBytes("ok"u8.ToArray());

        Assert.False(reply.IsAccepted);
        Assert.Equal(JoinRejection.VersionMismatch, reply.Reason);
    }
}
