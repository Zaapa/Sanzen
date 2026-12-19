using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Characters;

namespace Sanzen.Core.Tests.Rules.Characters;

/// <summary>
/// SNZ-409: la chiamata all'altare. In gruppo chi usa il portale ha già scelto; si aspettano gli altri presenti, finché ognuno conferma la sua classe o
/// passa il tempo massimo. Chi esce dalla partita non si aspetta più; da soli non si aspetta nessuno.
/// </summary>
public sealed class AltarCallTests
{
    private static readonly Guid Aldo = Guid.Parse("00000000-0000-0000-0000-00000000000a");
    private static readonly Guid Bruna = Guid.Parse("00000000-0000-0000-0000-00000000000b");
    private static readonly Guid Carlo = Guid.Parse("00000000-0000-0000-0000-00000000000c");

    [Fact]
    public void Alone_NobodyIsAwaited_AndTheDescentStartsAtOnce()
    {
        var call = new AltarCall();

        Assert.False(call.Open([Aldo], Aldo, 0, 45));
        Assert.False(call.IsOpen);
        Assert.False(call.IsDue(0));
    }

    [Fact]
    public void InAGroup_TheOthersAreAwaited_UntilEachConfirms()
    {
        var call = new AltarCall();

        Assert.True(call.Open([Aldo, Bruna, Carlo], Aldo, 10, 45));
        Assert.Equal([Bruna, Carlo], call.Waiting);
        Assert.False(call.IsDue(11));
        Assert.True(call.Confirm(Bruna));
        Assert.False(call.Confirm(Bruna));
        Assert.False(call.Confirm(Aldo));
        Assert.False(call.IsDue(12));
        Assert.True(call.Confirm(Carlo));
        Assert.True(call.IsDue(12));
    }

    [Fact]
    public void PastTheMaximum_TheDescentStarts_WithWhoeverHasNotChosen()
    {
        var call = new AltarCall();
        call.Open([Aldo, Bruna], Aldo, 10, 45);

        Assert.Equal(45, call.SecondsLeft(10));
        Assert.Equal(1, call.SecondsLeft(54.2));
        Assert.False(call.IsDue(54.9));
        Assert.True(call.IsDue(55));
        Assert.Equal(0, call.SecondsLeft(60));
        Assert.Equal([Bruna], call.Waiting);
    }

    [Fact]
    public void WhoLeavesTheMatch_IsNoLongerAwaited()
    {
        var call = new AltarCall();
        call.Open([Aldo, Bruna, Carlo], Aldo, 0, 45);

        Assert.False(call.Drop(Aldo));
        Assert.True(call.Drop(Carlo));
        Assert.Equal([Bruna], call.Waiting);
        Assert.False(call.IsDue(1));
        Assert.True(call.Drop(Bruna));
        Assert.True(call.IsDue(1));
    }

    [Fact]
    public void AnOpenCall_DoesNotReopen_AndClosedItWaitsForNobody()
    {
        var call = new AltarCall();
        call.Open([Aldo, Bruna], Aldo, 0, 45);

        Assert.False(call.Open([Aldo, Bruna, Carlo], Bruna, 5, 45));
        Assert.Equal([Bruna], call.Waiting);
        call.Close();
        Assert.False(call.IsOpen);
        Assert.Empty(call.Waiting);
        Assert.False(call.Confirm(Bruna));
        Assert.Equal(0, call.SecondsLeft(0));
    }

    [Fact]
    public void TheUpdate_GoesAndComesBack_AndOneWithoutAListOrWithNegativeSecondsIsNotRead()
    {
        var update = new AltarCallUpdate([Bruna, Carlo], 12);

        var read = AltarCallUpdate.FromBytes(update.ToBytes());

        Assert.NotNull(read);
        Assert.Equal(update.Waiting, read!.Waiting);
        Assert.Equal(update.SecondsLeft, read.SecondsLeft);
        Assert.True(read.IsOpen);
        Assert.False(AltarCallUpdate.FromBytes(AltarCallUpdate.Closed.ToBytes())!.IsOpen);
        Assert.Null(AltarCallUpdate.FromBytes([AltarCallUpdate.TypeId, .. "{\"waiting\":null,\"secondsLeft\":3}"u8.ToArray()]));
        Assert.Null(AltarCallUpdate.FromBytes(new AltarCallUpdate([Bruna], -1).ToBytes()));
        Assert.Null(AltarCallUpdate.FromBytes(update.ToBytes()[..1]));
    }

    [Fact]
    public void TheUpdateTypeNumber_IsNotUsedByOtherMessages()
    {
        var others = typeof(NetMessage).Assembly.GetTypes()
            .Where(type => type.Namespace == typeof(NetMessage).Namespace && type != typeof(AltarCallUpdate))
            .Select(type => type.GetField("TypeId"))
            .Where(field => field is { IsLiteral: true } && field.FieldType == typeof(byte))
            .Select(field => (byte)field!.GetRawConstantValue()!)
            .ToList();

        Assert.DoesNotContain(AltarCallUpdate.TypeId, others);
    }
}
