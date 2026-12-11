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
        Assert.True(JoinReply.FromBytes(JoinReply.For(null).ToBytes()).IsAccepted);
        foreach (var rejection in Enum.GetValues<JoinRejection>())
        {
            var reply = JoinReply.FromBytes(JoinReply.For(rejection).ToBytes());
            Assert.False(reply.IsAccepted);
            Assert.Equal(rejection, reply.Reason);
        }
    }

    [Fact]
    public void AnUnreadableReply_IsADifferentVersion()
    {
        var reply = JoinReply.FromBytes("ok"u8.ToArray());

        Assert.False(reply.IsAccepted);
        Assert.Equal(JoinRejection.VersionMismatch, reply.Reason);
    }
}
