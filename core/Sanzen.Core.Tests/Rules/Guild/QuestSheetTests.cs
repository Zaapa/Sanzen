using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Rules.Guild;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.Guild;

// SNZ-368 (BACHECA_QUEST §7 Q-5): ciò che la schermata della bacheca, il bancone e il diario dell'HUD mostrano di un diario, deciso qui e non nei
// nodi. Coi dati veri: hunt_pit_grub 8 larve per 25 monete, gather_iron 8 iron_ore per 25, depth_6 col premio di 2 pozioni, guild 3 attive e +25%
// per livello di difficoltà.
public class QuestSheetTests
{
    private const long Week = 3;

    private static readonly Lazy<ContentDb> Real = new(() => ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData)).Value);

    private static readonly QuestId PitGrubs = new("hunt_pit_grub");
    private static readonly QuestId Iron = new("gather_iron");
    private static readonly QuestId Depth6 = new("depth_6");
    private static readonly QuestId Depth3 = new("depth_3");
    private static readonly QuestId Spiders = new("hunt_lantern_spider");
    private static readonly QuestId King = new("king_of_lights");
    private static readonly ItemId IronOre = new("iron_ore");

    private static ContentDb Content => Real.Value;

    private static int Nothing(ItemId item) => 0;

    [Fact]
    public void TheBoard_ShowsEveryNotice_InOrder_FreeTakenReadyOrDone()
    {
        var journal = new QuestJournal(Week, [PitGrubs, Iron, Depth6, Spiders], [new ActiveQuest(PitGrubs, 3), new ActiveQuest(Depth6, 1)], [Spiders]);

        var board = QuestSheet.Board(journal, Content, 1, Nothing);

        Assert.Equal([PitGrubs, Iron, Depth6, Spiders], board.Select(notice => notice.Quest.Id));
        Assert.Equal([QuestStanding.Taken, QuestStanding.Free, QuestStanding.Ready, QuestStanding.Done], board.Select(notice => notice.Standing));
        Assert.Equal((3, 8), (board[0].Count, board[0].Goal));
        Assert.Equal((1, 1), (board[2].Count, board[2].Goal));
    }

    [Fact]
    public void AFreeNotice_CanBeTaken_UntilTheActiveQuestsAreFull()
    {
        var two = new QuestJournal(Week, [PitGrubs, Iron, Depth6, Depth3], [new ActiveQuest(PitGrubs, 0), new ActiveQuest(Iron, 0)], []);
        var three = two with { Active = [.. two.Active, new ActiveQuest(Depth6, 0)] };

        Assert.Equal([false, false, true, true], QuestSheet.Board(two, Content, 1, Nothing).Select(notice => notice.CanTake));
        Assert.All(QuestSheet.Board(three, Content, 1, Nothing), notice => Assert.False(notice.CanTake));
    }

    [Fact]
    public void TheCoins_GrowWithTheDifficulty_AsAtTheCounter()
    {
        var journal = new QuestJournal(Week, [PitGrubs], [], []);

        Assert.Equal(25, QuestSheet.Board(journal, Content, 1, Nothing)[0].Coins);
        Assert.Equal(38, QuestSheet.Board(journal, Content, 3, Nothing)[0].Coins);
    }

    [Fact]
    public void AGathering_CountsWhatIsInTheBackpack_AndIsReadyWithEnough()
    {
        var journal = new QuestJournal(Week, [Iron], [new ActiveQuest(Iron, 0)], []);

        var six = Assert.Single(QuestSheet.Active(journal, Content, 1, item => item == IronOre ? 6 : 0));
        var twelve = Assert.Single(QuestSheet.Active(journal, Content, 1, item => item == IronOre ? 12 : 0));

        Assert.Equal((6, 8, QuestStanding.Taken), (six.Count, six.Goal, six.Standing));
        Assert.Equal((8, 8, QuestStanding.Ready), (twelve.Count, twelve.Goal, twelve.Standing));
    }

    [Fact]
    public void TheDiary_IsTheTakenQuests_InTheOrderTheyWereTaken()
    {
        var journal = new QuestJournal(Week, [PitGrubs, Iron, Depth6], [new ActiveQuest(Depth6, 0), new ActiveQuest(PitGrubs, 8)], [Iron]);

        var diary = QuestSheet.Active(journal, Content, 1, Nothing);

        Assert.Equal([Depth6, PitGrubs], diary.Select(notice => notice.Quest.Id));
        Assert.Equal([QuestStanding.Taken, QuestStanding.Ready], diary.Select(notice => notice.Standing));
    }

    [Fact]
    public void ANoticeThatTheDataNoLongerHave_IsNotShown()
    {
        var journal = new QuestJournal(Week, [new QuestId("gone_away"), King], [new ActiveQuest(new QuestId("gone_away"), 2)], []);

        Assert.Equal([King], QuestSheet.Board(journal, Content, 1, Nothing).Select(notice => notice.Quest.Id));
        Assert.Empty(QuestSheet.Active(journal, Content, 1, Nothing));
    }
}
