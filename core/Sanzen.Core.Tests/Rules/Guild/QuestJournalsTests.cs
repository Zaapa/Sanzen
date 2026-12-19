using System.Numerics;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Rules.Guild;
using Sanzen.Core.Sim;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.Guild;

// SNZ-366 (BACHECA_QUEST §7 Q-3, decisioni della persona nel commento 2727 di SNZ-359): la bacheca personale. Gli annunci di ogni giocatore escono
// dal seme del giocatore e della settimana; se ne prendono al più 3; caccia, profondità e boss contano per chi era nel piano con la stessa quest; le
// raccolte si chiudono al bancone con lo zaino; al reset gli annunci cambiano e le quest prese scadono. Coi dati veri: guild 4/1/1, 3 attive, +25%
// per livello di difficoltà; hunt_pit_grub 8 larve nei piani 1-4 per 25 monete, gather_iron 8 iron_ore, depth_5, king_of_lights, le due taglie.
public class QuestJournalsTests
{
    private const long Week = 3;

    private static readonly Lazy<ContentDb> Real = new(() => ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData)).Value);

    private static readonly Guid Aiko = Guid.Parse("0c9a7b3e-5d21-4f68-8e4a-1b2c3d4e5f60");
    private static readonly Guid Bruno = Guid.Parse("1d8b6c2f-4e10-4a57-9d3b-2c1d0e9f8a71");
    private static readonly Guid Chiara = Guid.Parse("2e7a5d1c-3f09-4b46-8c2a-3d0e1f2a9b82");
    private static readonly Guid Dario = Guid.Parse("3f6b4e0d-2a18-4c35-9b1a-4e0f1a2b3c93");

    private static readonly QuestId PitGrubs = new("hunt_pit_grub");
    private static readonly QuestId Goblins = new("hunt_goblin");
    private static readonly QuestId Iron = new("gather_iron");
    private static readonly QuestId Depth5 = new("depth_5");
    private static readonly QuestId King = new("king_of_lights");
    private static readonly QuestId Clan = new("bounty_goblin_clan");

    private static ContentDb Content => Real.Value;

    [Fact]
    public void TheBoard_HasTheNoticesOfEveryBand_InOrder_AllDifferent()
    {
        var board = QuestBoard.Draw(Content.Quests.All, Content.Parameters.Guild, Aiko, Week);

        var bands = board.Select(id => Content.Quests.Get(id).Band).ToList();
        Assert.Equal([QuestBand.Notice, QuestBand.Notice, QuestBand.Notice, QuestBand.Notice, QuestBand.Bounty, QuestBand.Contract], bands);
        Assert.Equal(board.Count, board.Distinct().Count());
    }

    [Fact]
    public void TheBoard_IsTheSameForTheSamePlayerAndWeek_WhateverTheOrderOfTheFile()
    {
        var once = QuestBoard.Draw(Content.Quests.All, Content.Parameters.Guild, Aiko, Week);
        var again = QuestBoard.Draw(Content.Quests.All.Reverse(), Content.Parameters.Guild, Aiko, Week);

        Assert.Equal(once, again);
    }

    [Fact]
    public void TheBoard_IsPersonal_AndChangesWithTheWeek()
    {
        var weeks = Enumerable.Range(1, 8).Select(week => string.Join(",", QuestBoard.Draw(Content.Quests.All, Content.Parameters.Guild, Aiko, week))).Distinct();
        var players = new[] { Aiko, Bruno, Chiara, Dario }.Select(player => string.Join(",", QuestBoard.Draw(Content.Quests.All, Content.Parameters.Guild, player, Week))).Distinct();

        Assert.True(weeks.Count() > 1, "otto settimane con gli stessi annunci");
        Assert.True(players.Count() > 1, "quattro giocatori con gli stessi annunci");
    }

    [Fact]
    public void OpeningTheBoard_GivesTheNoticesOfTheWeek_WithNothingTaken()
    {
        var journals = new QuestJournals();

        var journal = journals.Open(Aiko, Week, Content);

        Assert.Equal(Week, journal.Week);
        Assert.Equal(QuestBoard.Draw(Content.Quests.All, Content.Parameters.Guild, Aiko, Week), journal.Board);
        Assert.Empty(journal.Active);
        Assert.Empty(journal.Done);
        Assert.Same(journal, journals.JournalOf(Aiko));
    }

    [Fact]
    public void ANoticeOfTheBoard_IsTaken_WithTheCountAtZero()
    {
        var journals = Board(Aiko, PitGrubs, Iron);

        var taken = journals.Take(Aiko, PitGrubs, Week, Content);

        Assert.True(taken.IsSuccess, string.Join("; ", taken.Errors));
        Assert.Equal([new ActiveQuest(PitGrubs, 0)], taken.Value.Active);
        Assert.Equal(taken.Value, journals.JournalOf(Aiko));
    }

    [Fact]
    public void ANoticeNotOnTheBoard_OrAlreadyTaken_IsRefused()
    {
        var journals = With(Aiko, PitGrubs);

        Assert.Equal(GuildErrorCodes.NotOnBoard, Assert.Single(journals.Take(Aiko, Iron, Week, Content).Errors).Code);
        Assert.Equal(GuildErrorCodes.AlreadyActive, Assert.Single(journals.Take(Aiko, PitGrubs, Week, Content).Errors).Code);
    }

    [Fact]
    public void TheFourthQuest_IsRefused()
    {
        var journals = Board(Aiko, PitGrubs, Iron, Depth5, King);
        foreach (var quest in new[] { PitGrubs, Iron, Depth5 })
        {
            Assert.True(journals.Take(Aiko, quest, Week, Content).IsSuccess);
        }

        var fourth = journals.Take(Aiko, King, Week, Content);

        Assert.Equal((GuildErrorCodes.TooManyActive, King.Value), (Assert.Single(fourth.Errors).Code, fourth.Errors[0].Detail));
        Assert.Equal(3, journals.JournalOf(Aiko)!.Active.Count);
    }

    [Fact]
    public void AKill_CountsForEveryoneOnTheFloorWithTheSameHunt_AndForNobodyElse()
    {
        var journals = With(Aiko, PitGrubs);
        Taken(journals, Bruno, PitGrubs);
        Taken(journals, Dario, PitGrubs);
        Taken(journals, Chiara, Goblins);

        journals.OnEnemyKilledOnFloor(Kill(2, "pit_grub", Aiko, Bruno, Chiara), Content);

        Assert.Equal(1, Count(journals, Aiko, PitGrubs));
        Assert.Equal(1, Count(journals, Bruno, PitGrubs));
        Assert.Equal(0, Count(journals, Dario, PitGrubs)); // in un altro piano
        Assert.Equal(0, Count(journals, Chiara, Goblins)); // un'altra specie
    }

    [Fact]
    public void AKillOfAnotherSpecies_OrOutsideTheFloorsOfTheHunt_DoesNotCount()
    {
        var journals = With(Aiko, PitGrubs);

        journals.OnEnemyKilledOnFloor(Kill(2, "lantern_spider", Aiko), Content);
        journals.OnEnemyKilledOnFloor(Kill(5, "pit_grub", Aiko), Content);
        journals.OnEnemyKilledOnFloor(Kill(2, null, Aiko), Content);

        Assert.Equal(0, Count(journals, Aiko, PitGrubs));
    }

    [Fact]
    public void TheCount_StopsAtTheGoal_AndTheHuntIsReady()
    {
        var journals = With(Aiko, PitGrubs);
        var hunt = Content.Quests.Get(PitGrubs);

        for (var kill = 0; kill < 7; kill++)
        {
            journals.OnEnemyKilledOnFloor(Kill(1, "pit_grub", Aiko), Content);
        }

        Assert.False(QuestJournals.IsReady(hunt, journals.JournalOf(Aiko)!.ActiveOf(PitGrubs)!));
        journals.OnEnemyKilledOnFloor(Kill(4, "pit_grub", Aiko), Content);
        journals.OnEnemyKilledOnFloor(Kill(4, "pit_grub", Aiko), Content);

        Assert.Equal(8, Count(journals, Aiko, PitGrubs));
        Assert.True(QuestJournals.IsReady(hunt, journals.JournalOf(Aiko)!.ActiveOf(PitGrubs)!));
    }

    [Fact]
    public void AFloorReached_FinishesTheDepthUpToIt_ForWhoCameDown()
    {
        var journals = With(Aiko, Depth5);
        Taken(journals, Bruno, Depth5);
        var depth = Content.Quests.Get(Depth5);

        journals.OnFloorReached(new FloorReached("primo_dungeon/piano_4", 4, [Aiko, Bruno]), Content);
        Assert.False(QuestJournals.IsReady(depth, journals.JournalOf(Aiko)!.ActiveOf(Depth5)!));

        journals.OnFloorReached(new FloorReached("primo_dungeon/piano_5", 5, [Aiko]), Content);

        Assert.True(QuestJournals.IsReady(depth, journals.JournalOf(Aiko)!.ActiveOf(Depth5)!));
        Assert.False(QuestJournals.IsReady(depth, journals.JournalOf(Bruno)!.ActiveOf(Depth5)!));
    }

    [Fact]
    public void TheBossDefeated_FinishesTheBossQuest_ForEveryoneOnTheFloor()
    {
        var journals = With(Aiko, King);
        Taken(journals, Bruno, King);
        Taken(journals, Chiara, King);
        var king = Content.Quests.Get(King);

        journals.OnBossDefeated(new BossDefeated("primo_dungeon/piano_10", 10, new SpeciesId("goblin_king"), new StageId("base"), [Aiko, Bruno]) { ClearsDungeon = true }, Content);

        Assert.True(QuestJournals.IsReady(king, journals.JournalOf(Aiko)!.ActiveOf(King)!));
        Assert.True(QuestJournals.IsReady(king, journals.JournalOf(Bruno)!.ActiveOf(King)!));
        Assert.False(QuestJournals.IsReady(king, journals.JournalOf(Chiara)!.ActiveOf(King)!));
    }

    [Fact]
    public void AHuntNotFinished_IsNotPaid()
    {
        var journals = With(Aiko, PitGrubs);

        var paid = journals.TurnIn(Aiko, PitGrubs, Week, 1, _ => 0, Content);

        Assert.Equal((GuildErrorCodes.NotReady, PitGrubs.Value), (Assert.Single(paid.Errors).Code, paid.Errors[0].Detail));
    }

    [Theory]
    [InlineData(1, 25)]
    [InlineData(2, 31)] // 25 × 1,25 = 31,25
    [InlineData(3, 38)] // 25 × 1,5 = 37,5, arrotondato via dallo zero
    public void AFinishedHunt_IsPaidAtTheCounter_WithTheCoinsOfTheDifficulty_OnceAWeek(int difficulty, int coins)
    {
        var journals = With(Aiko, PitGrubs);
        for (var kill = 0; kill < 8; kill++)
        {
            journals.OnEnemyKilledOnFloor(Kill(1, "pit_grub", Aiko), Content);
        }

        var paid = journals.TurnIn(Aiko, PitGrubs, Week, difficulty, _ => 0, Content);

        Assert.True(paid.IsSuccess, string.Join("; ", paid.Errors));
        Assert.Equal((PitGrubs, coins, 0, null), (paid.Value.Quest.Id, paid.Value.Coins, paid.Value.ClassPoints, paid.Value.Taken));
        Assert.Empty(journals.JournalOf(Aiko)!.Active);
        Assert.Equal([PitGrubs], journals.JournalOf(Aiko)!.Done);
        Assert.Equal(GuildErrorCodes.AlreadyDone, Assert.Single(journals.Take(Aiko, PitGrubs, Week, Content).Errors).Code);
        Assert.Equal(GuildErrorCodes.NotActive, Assert.Single(journals.TurnIn(Aiko, PitGrubs, Week, difficulty, _ => 0, Content).Errors).Code);
    }

    [Fact]
    public void ADelivery_NeedsTheItemsInTheBackpack_AndTakesThem()
    {
        var journals = With(Aiko, Iron);
        var ore = new ItemId("iron_ore");

        var short_ = journals.TurnIn(Aiko, Iron, Week, 1, item => item == ore ? 6 : 99, Content);
        var paid = journals.TurnIn(Aiko, Iron, Week, 1, item => item == ore ? 8 : 0, Content);

        Assert.Equal((GuildErrorCodes.MissingItems, Iron.Value), (Assert.Single(short_.Errors).Code, short_.Errors[0].Detail));
        Assert.True(paid.IsSuccess, string.Join("; ", paid.Errors));
        Assert.Equal((25, new QuestItemDef(ore, 8)), (paid.Value.Coins, paid.Value.Taken));
    }

    [Fact]
    public void TheRewardItems_AndTheClassPointOfABounty_AreInThePayout()
    {
        var journals = With(Aiko, Clan);
        for (var kill = 0; kill < 15; kill++)
        {
            journals.OnEnemyKilledOnFloor(Kill(6, "goblin", Aiko), Content);
        }

        var paid = journals.TurnIn(Aiko, Clan, Week, 1, _ => 0, Content).Value;

        Assert.Equal((100, 1), (paid.Coins, paid.ClassPoints));
        Assert.Equal([new QuestItemDef(new ItemId("iron_bracers"), 1)], paid.Items);
    }

    [Fact]
    public void AtTheReset_TheNoticesChange_AndTheQuestsTakenExpire()
    {
        var journals = With(Aiko, PitGrubs, Iron);
        journals.OnEnemyKilledOnFloor(Kill(1, "pit_grub", Aiko), Content);
        Taken(journals, Bruno, Depth5, Week + 1);

        journals.ResetTo(Week + 1, Content);

        var aiko = journals.JournalOf(Aiko)!;
        Assert.Equal(Week + 1, aiko.Week);
        Assert.Equal(QuestBoard.Draw(Content.Quests.All, Content.Parameters.Guild, Aiko, Week + 1), aiko.Board);
        Assert.Empty(aiko.Active);
        Assert.Empty(aiko.Done);
        Assert.Equal([new ActiveQuest(Depth5, 0)], journals.JournalOf(Bruno)!.Active); // già nella settimana nuova: resta
    }

    [Fact]
    public void AQuestOfLastWeek_CannotBeTurnedIn_AfterTheReset()
    {
        var journals = With(Aiko, PitGrubs);
        for (var kill = 0; kill < 8; kill++)
        {
            journals.OnEnemyKilledOnFloor(Kill(1, "pit_grub", Aiko), Content);
        }

        var paid = journals.TurnIn(Aiko, PitGrubs, Week + 1, 1, _ => 0, Content);

        Assert.Equal(GuildErrorCodes.NotActive, Assert.Single(paid.Errors).Code);
        Assert.Equal(Week + 1, journals.JournalOf(Aiko)!.Week);
    }

    [Fact]
    public void TheJournalOfASave_IsKeptAsItIs()
    {
        var journals = new QuestJournals();
        var saved = new QuestJournal(Week, [PitGrubs, Iron], [new ActiveQuest(PitGrubs, 5)], [Iron]);

        journals.Load(Aiko, saved);

        Assert.Same(saved, journals.Open(Aiko, Week, Content));
        Assert.Equal([Aiko], journals.Characters);
    }

    [Fact]
    public void InTheSimulation_TheDeedsOfTheDungeon_CountForTheQuests()
    {
        var simulation = SimulationBuilder.CreateStandard(Content).Build();
        simulation.State.Quests.Load(Aiko, new QuestJournal(Week, [PitGrubs, Depth5], [new ActiveQuest(PitGrubs, 0), new ActiveQuest(Depth5, 0)], []));
        simulation.State.Progression.Track(Aiko, CharacterProgress.Start);
        simulation.State.Progression.MoveTo(Aiko, new CharacterPlace("primo_dungeon/piano_4", Vector3.Zero));

        simulation.Events.Publish(new EnemyKilled("primo_dungeon/piano_4", Vector3.Zero, 10) { Species = new SpeciesId("pit_grub"), Stage = new StageId("base") });
        simulation.Deeds.Descend("primo_dungeon/piano_4", "primo_dungeon/piano_5");

        Assert.Equal(1, Count(simulation.State.Quests, Aiko, PitGrubs));
        Assert.True(QuestJournals.IsReady(Content.Quests.Get(Depth5), simulation.State.Quests.JournalOf(Aiko)!.ActiveOf(Depth5)!));
    }

    [Fact]
    public void AtTheCounter_TheClassPointGoesToTheClassOfTheRun()
    {
        var simulation = SimulationBuilder.CreateStandard(Content).Build();
        var archer = new ClassId("archer");
        simulation.State.Progression.Track(Aiko, CharacterProgress.Start);
        simulation.State.Quests.Load(Aiko, new QuestJournal(Week, [Clan], [new ActiveQuest(Clan, 15)], []));

        var paid = QuestDesk.TurnIn(simulation.State, Content, Aiko, archer, Clan, Week, 1, _ => 0);

        Assert.True(paid.IsSuccess, string.Join("; ", paid.Errors));
        Assert.Equal(1, simulation.State.Progression.ProgressOf(Aiko).Book.Of(archer).Points);
        Assert.Equal(0, simulation.State.Progression.ProgressOf(Aiko).Book.Of(new ClassId("warrior")).Points);
    }

    [Fact]
    public void EveryRefusal_IsTranslatedInBothLanguages()
    {
        var table = TranslationTable.Parse(File.ReadAllText(Path.Combine(RepositoryPaths.Root, "gioco", "testi", "testi.csv"))).Value;
        var codes = typeof(GuildErrorCodes).GetFields().Select(field => (string)field.GetValue(null)!).ToList();

        Assert.NotEmpty(codes);
        foreach (var language in Languages.Supported)
        {
            Assert.All(codes, code => Assert.NotEqual($"error.{code}", table.Translate($"error.{code}", language)));
        }
    }

    // Un diario della settimana di prova con gli annunci dati e niente di preso.
    private static QuestJournals Board(Guid characterId, params QuestId[] board)
    {
        var journals = new QuestJournals();
        journals.Load(characterId, new QuestJournal(Week, board, [], []));
        return journals;
    }

    // Come Board, col primo annuncio già preso.
    private static QuestJournals With(Guid characterId, params QuestId[] board)
    {
        var journals = Board(characterId, board);
        Assert.True(journals.Take(characterId, board[0], Week, Content).IsSuccess);
        return journals;
    }

    // Un altro diario con la quest già presa, col conto a zero.

    private static void Taken(QuestJournals journals, Guid characterId, QuestId quest, long week = Week)
    {
        journals.Load(characterId, new QuestJournal(week, [quest], [new ActiveQuest(quest, 0)], []));
    }

    private static int Count(QuestJournals journals, Guid characterId, QuestId quest) => journals.JournalOf(characterId)!.ActiveOf(quest)!.Count;

    private static EnemyKilledOnFloor Kill(int floor, string? species, params Guid[] present) =>
        new($"primo_dungeon/piano_{floor}", floor, species is null ? null : new SpeciesId(species), new StageId("base"), present);
}
