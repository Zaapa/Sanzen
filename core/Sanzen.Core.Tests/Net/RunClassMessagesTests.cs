using Sanzen.Core.Net.Protocol;

namespace Sanzen.Core.Tests.Net;

/// <summary>
/// SNZ-350: i messaggi della classe della run scelta all'altare. Il client chiede la classe (<see cref="RunClassRequest"/>), l'ospite risponde
/// (<see cref="RunClassAnswer"/>, col motivo se è un no). Una classe che non è un ID non si legge.
/// </summary>
public sealed class RunClassMessagesTests
{
    [Fact]
    public void TheRequest_GoesAndComesBack_AndOneWithoutAClassIdIsNotRead()
    {
        var request = new RunClassRequest("archer");

        Assert.Equal(request, RunClassRequest.FromBytes(request.ToBytes()));
        Assert.Equal(RunClassRequest.TypeId, request.ToBytes()[0]);
        Assert.Null(RunClassRequest.FromBytes(new RunClassRequest(string.Empty).ToBytes()));
        Assert.Null(RunClassRequest.FromBytes(new RunClassRequest("Arc her").ToBytes()));
        Assert.Null(RunClassRequest.FromBytes(new RunClassRequest(new string('a', 200)).ToBytes()));
        Assert.Null(RunClassRequest.FromBytes([RunClassRequest.TypeId, (byte)'{']));
    }

    [Fact]
    public void TheAnswer_CarriesTheClassAndTheReason()
    {
        var no = new RunClassAnswer("berserker", "run_class_locked");
        var yes = new RunClassAnswer("archer", null);

        Assert.Equal(no, RunClassAnswer.FromBytes(no.ToBytes()));
        Assert.Equal(yes, RunClassAnswer.FromBytes(yes.ToBytes()));
        Assert.Null(RunClassAnswer.FromBytes(no.ToBytes()[..1]));
    }

    [Fact]
    public void TheNewTypeNumbers_AreNotUsedByOtherMessages()
    {
        var others = typeof(NetMessage).Assembly.GetTypes()
            .Where(type => type.Namespace == typeof(NetMessage).Namespace && type != typeof(RunClassRequest) && type != typeof(RunClassAnswer))
            .Select(type => type.GetField("TypeId"))
            .Where(field => field is { IsLiteral: true } && field.FieldType == typeof(byte))
            .Select(field => (byte)field!.GetRawConstantValue()!)
            .ToList();

        Assert.DoesNotContain(RunClassRequest.TypeId, others);
        Assert.DoesNotContain(RunClassAnswer.TypeId, others);
        Assert.NotEqual(RunClassRequest.TypeId, RunClassAnswer.TypeId);
    }
}
