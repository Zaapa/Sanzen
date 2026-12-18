using Sanzen.Core.Net.Protocol;

namespace Sanzen.Core.Tests.Net;

/// <summary>
/// SNZ-367: i messaggi della bacheca in rete. Il client chiede (<see cref="QuestRequest"/>: guardare, prendere, consegnare), l'ospite risponde a
/// presa e consegna (<see cref="QuestAnswer"/>, col motivo se è un no) e manda il diario solo a chi è suo (<see cref="QuestJournalUpdate"/>).
/// </summary>
public sealed class QuestMessagesTests
{
    private static readonly Guid Aiko = Guid.Parse("0c9a7b3e-5d21-4f68-8e4a-1b2c3d4e5f60");

    [Fact]
    public void TheRequest_GoesAndComesBack_AndOneWithoutAnActOrAQuestIsNotRead()
    {
        foreach (var request in new[] { new QuestRequest(QuestActs.Look, string.Empty), new QuestRequest(QuestActs.Take, "hunt_pit_grub"), new QuestRequest(QuestActs.TurnIn, "depth_3") })
        {
            Assert.Equal(request, QuestRequest.FromBytes(request.ToBytes()));
            Assert.Equal(QuestRequest.TypeId, request.ToBytes()[0]);
        }

        Assert.Null(QuestRequest.FromBytes(new QuestRequest(QuestActs.Take, string.Empty).ToBytes()));
        Assert.Null(QuestRequest.FromBytes(new QuestRequest(QuestActs.TurnIn, string.Empty).ToBytes()));
        Assert.Null(QuestRequest.FromBytes(new QuestRequest("abandon", "depth_3").ToBytes()));
        Assert.Null(QuestRequest.FromBytes([QuestRequest.TypeId, .. System.Text.Encoding.UTF8.GetBytes("{\"act\":null,\"quest\":\"depth_3\"}")]));
        Assert.Null(QuestRequest.FromBytes([QuestRequest.TypeId, (byte)'{']));
    }

    [Fact]
    public void TheAnswer_CarriesTheReasonOrTheCoins()
    {
        var no = new QuestAnswer(QuestActs.Take, "depth_3", "quest_too_many_active", 0);
        var paid = new QuestAnswer(QuestActs.TurnIn, "depth_3", null, 25);

        Assert.Equal(no, QuestAnswer.FromBytes(no.ToBytes()));
        Assert.Equal(paid, QuestAnswer.FromBytes(paid.ToBytes()));
        Assert.Null(QuestAnswer.FromBytes(no.ToBytes()[..1]));
    }

    [Fact]
    public void TheJournal_CarriesWhoseItIs_TheBoardTheCountsAndTheDone()
    {
        var update = new QuestJournalUpdate(Aiko, 3, ["hunt_pit_grub", "depth_3"], [new NetActiveQuest("hunt_pit_grub", 5)], ["depth_3"]);

        var read = QuestJournalUpdate.FromBytes(update.ToBytes());

        Assert.Equal((Aiko, 3L), (read!.CharacterId, read.Week));
        Assert.Equal(["hunt_pit_grub", "depth_3"], read.Board);
        Assert.Equal([new NetActiveQuest("hunt_pit_grub", 5)], read.Active);
        Assert.Equal(["depth_3"], read.Done);
        Assert.Null(QuestJournalUpdate.FromBytes([QuestJournalUpdate.TypeId, .. System.Text.Encoding.UTF8.GetBytes($"{{\"characterId\":\"{Aiko}\",\"week\":1,\"board\":null,\"active\":[],\"done\":[]}}")]));
    }

    [Fact]
    public void TheNewTypeNumbers_AreNotUsedByOtherMessages()
    {
        Type[] mine = [typeof(QuestRequest), typeof(QuestAnswer), typeof(QuestJournalUpdate)];
        var others = typeof(NetMessage).Assembly.GetTypes()
            .Where(type => type.Namespace == typeof(NetMessage).Namespace && !mine.Contains(type))
            .Select(type => type.GetField("TypeId"))
            .Where(field => field is { IsLiteral: true } && field.FieldType == typeof(byte))
            .Select(field => (byte)field!.GetRawConstantValue()!)
            .ToList();

        Assert.DoesNotContain(QuestRequest.TypeId, others);
        Assert.DoesNotContain(QuestAnswer.TypeId, others);
        Assert.DoesNotContain(QuestJournalUpdate.TypeId, others);
        Assert.Equal(3, new[] { QuestRequest.TypeId, QuestAnswer.TypeId, QuestJournalUpdate.TypeId }.Distinct().Count());
    }
}
