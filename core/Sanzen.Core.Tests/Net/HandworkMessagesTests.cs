using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Crafting;

namespace Sanzen.Core.Tests.Net;

/// <summary>
/// I messaggi del lavoro a mano (SNZ-275, protocollo 40): vanno e tornano, hanno i loro numeri di tipo, e uno storto o di un altro tipo non
/// si legge. I gesti viaggiano come numeri, e le regole giudicano quelli che non esistono.
/// </summary>
public class HandworkMessagesTests
{
    private static readonly NetHandworkPhase Smelt = new([2], 7.5);
    private static readonly NetHandworkPhase Hammer = new([2, 2, 1, 0, 2, 2, 2, 2], 0);

    [Fact]
    public void TheTypeNumbers_AreStableAndDistinct()
    {
        Assert.Equal(
            [HandworkStart.TypeId, HandworkPour.TypeId, HandworkFinish.TypeId, HandworkAbort.TypeId, HandworkAnswer.TypeId, HandworkBusy.TypeId],
            new byte[] { 32, 33, 34, 35, 36, 37 });
    }

    [Fact]
    public void TheRequests_GoAndComeBack()
    {
        var start = new HandworkStart("iron_helmet");
        var pour = new HandworkPour(Smelt);
        var finish = new HandworkFinish([Hammer, new NetHandworkPhase([1], 1.5)]);

        Assert.Equal(start, HandworkStart.FromBytes(start.ToBytes()));
        Assert.Equivalent(pour, HandworkPour.FromBytes(pour.ToBytes()));
        Assert.Equivalent(finish, HandworkFinish.FromBytes(finish.ToBytes()));
        Assert.NotNull(HandworkAbort.FromBytes(new HandworkAbort().ToBytes()));
    }

    // SNZ-283 (protocollo 44): del calderone viaggiano anche i secondi della mescolata; senza, l'ospite darebbe al calderone metà punteggio.
    [Fact]
    public void TheCauldron_CarriesTheStirSeconds()
    {
        var finish = new HandworkFinish([new NetHandworkPhase([], 28.0, 26.5), new NetHandworkPhase([2, 1, 2], 0)]);

        var read = HandworkFinish.FromBytes(finish.ToBytes());

        Assert.NotNull(read);
        Assert.Equal((28.0, 26.5), (read.Phases[0].Seconds, read.Phases[0].StirSeconds));
        Assert.Equal(0, read.Phases[1].StirSeconds);
    }

    // SNZ-283: la boccetta in più che l'ospite ha tirato col suo seme arriva a chi ha lavorato; più di una non si legge.
    [Fact]
    public void TheAnswer_CarriesTheExtraBottle()
    {
        var finished = new HandworkAnswer(HandworkStep.Finish, null, false, 0, "masterwork", 100, 30, [], ExtraProducts: 1);

        Assert.Equal(1, HandworkAnswer.FromBytes(finished.ToBytes())?.ExtraProducts);
        Assert.Null(HandworkAnswer.FromBytes((finished with { ExtraProducts = 2 }).ToBytes()));
        Assert.Null(HandworkAnswer.FromBytes((finished with { ExtraProducts = -1 }).ToBytes()));
    }

    [Fact]
    public void TheAnswersAndTheBusyStructure_GoAndComeBack()
    {
        var started = new HandworkAnswer(HandworkStep.Start, null, true, -1234567890123L, null, null, 0, []);
        var poured = new HandworkAnswer(HandworkStep.Pour, null, true, 0, null, null, 0, [new NetItemCount("iron_ore", 2)]);
        var finished = new HandworkAnswer(HandworkStep.Finish, null, false, 0, "masterwork", 97, 30, []);
        var busy = new HandworkBusy("forge", 1234, "iron_helmet");
        var free = new HandworkBusy("forge", 0, null);

        Assert.Equivalent(started, HandworkAnswer.FromBytes(started.ToBytes()));
        Assert.Equivalent(poured, HandworkAnswer.FromBytes(poured.ToBytes()));
        Assert.Equivalent(finished, HandworkAnswer.FromBytes(finished.ToBytes()));
        Assert.Equal(busy, HandworkBusy.FromBytes(busy.ToBytes()));
        Assert.Equal(free, HandworkBusy.FromBytes(free.ToBytes()));
    }

    [Fact]
    public void ABrokenOrForeignMessage_IsNotRead()
    {
        Assert.Null(HandworkStart.FromBytes(new HandworkStart(string.Empty).ToBytes()));
        Assert.Null(HandworkStart.FromBytes(new CraftRequest("iron_helmet").ToBytes()));
        Assert.Null(HandworkPour.FromBytes(new HandworkPour(new NetHandworkPhase([.. Enumerable.Repeat(2, NetHandworkPhase.MostHits + 1)], 0)).ToBytes()));
        Assert.Null(HandworkFinish.FromBytes(new HandworkFinish([.. Enumerable.Repeat(Hammer, 6)]).ToBytes()));
        Assert.Null(HandworkAbort.FromBytes(new HandworkStart("iron_helmet").ToBytes()));
        Assert.Null(HandworkAnswer.FromBytes(new HandworkAnswer((HandworkStep)9, null, false, 0, null, null, 0, []).ToBytes()));
        Assert.Null(HandworkAnswer.FromBytes(new HandworkAnswer(HandworkStep.Pour, null, true, 0, null, null, 0, [new NetItemCount("iron_ore", 0)]).ToBytes()));
        Assert.Null(HandworkBusy.FromBytes(new HandworkBusy("forge", 0, "iron_helmet").ToBytes()));
        Assert.Null(HandworkBusy.FromBytes(new HandworkBusy("forge", 7, null).ToBytes()));
        Assert.Null(HandworkBusy.FromBytes(new HandworkBusy(string.Empty, 7, "iron_helmet").ToBytes()));
    }

    [Theory]
    [InlineData(0, 0, true)]
    [InlineData(4, 2, true)]
    [InlineData(5, 2, true)]
    [InlineData(7, 0, true)]
    [InlineData(8, 0, false)]
    [InlineData(2, 3, false)]
    [InlineData(-1, 1, false)]
    public void OnlyTheGesturesThatExist_AreShown(int gesture, int hit, bool valid) => Assert.Equal(valid, HandworkGestures.IsValid(gesture, hit));
}
