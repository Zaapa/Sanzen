using System.Numerics;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Sim;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Sim;

// SNZ-347 (D-90, RF-138): la run nel dungeon e i suoi punti di classe, coi dati veri (primo_dungeon ha 10 piani; classPoints: 1 per piano nuovo,
// 1 ogni 10 nemici, 5 il boss, +2 all'uscita, la metà con la morte). La run comincia in un piano, conta piani, nemici vicini e boss, finisce
// uscendo o morendo, una volta sola, e i punti vanno solo alla classe della run, a ciascuno i suoi.
public class DungeonRunsTests
{
    private const string Town = "citta";

    private static readonly Lazy<ContentDb> Real = new(() => ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData)).Value);

    private static readonly Guid Aiko = Guid.Parse("0c9a7b3e-5d21-4f68-8e4a-1b2c3d4e5f60");
    private static readonly Guid Bruno = Guid.Parse("1d8b6c2f-4e10-4a57-9d3b-2c1d0e9f8a71");
    private static readonly Guid Chiara = Guid.Parse("2e7a5d1c-3f09-4b46-8c2a-3d0e1f2a9b82");

    private static readonly ClassId Warrior = new("warrior");
    private static readonly ClassId Archer = new("archer");

    private static string Floor(int floor) => $"primo_dungeon/piano_{floor}";

    [Fact]
    public void TheParametersOfTheGame_AreTheApprovedRule()
    {
        var points = Real.Value.Parameters.ClassPoints;

        Assert.Equal((1, 10, 5, 2, 0.5), (points.PerFloor, points.KillsPerPoint, points.Boss, points.ExitBonus, points.DeathShare));
    }

    [Fact]
    public void InAFloor_TheRunBegins_WithTheClassItIsPlayedWith_AndOutsideThereIsNone()
    {
        var (simulation, _) = Compose();
        Place(simulation, Aiko, Town, Warrior);
        Assert.Null(simulation.State.Runs.Of(Aiko));

        Place(simulation, Aiko, Floor(1), Warrior);

        Assert.Equal(ClassRun.Begin(Warrior), simulation.State.Runs.Of(Aiko));
    }

    [Fact]
    public void Exiting_EndsTheRun_AndGivesItsPointsToItsClassOnly_Once()
    {
        var (simulation, heard) = Compose();
        Place(simulation, Aiko, Floor(1), Warrior);
        Kill(simulation, Floor(1), 15);
        Descend(simulation, 1);
        Place(simulation, Aiko, Floor(2), Warrior);

        Place(simulation, Aiko, Town, Warrior);
        Place(simulation, Aiko, Town, Warrior);

        var ended = Assert.Single(heard);
        Assert.Equal(new ClassRunEnded(Aiko, Warrior, 1 + 1 + 2, RunEnding.Exit), ended);
        var book = simulation.State.Progression.ProgressOf(Aiko).Book;
        Assert.Equal(4, book.Of(Warrior).Points);
        Assert.Equal(0, book.Of(Archer).Points);
        Assert.Null(simulation.State.Runs.Of(Aiko));
    }

    [Fact]
    public void EnteringAndLeavingAtOnce_GivesNothing()
    {
        var (simulation, heard) = Compose();
        Place(simulation, Aiko, Floor(1), Warrior);

        Place(simulation, Aiko, Town, Warrior);

        Assert.Equal(new ClassRunEnded(Aiko, Warrior, 0, RunEnding.Exit), Assert.Single(heard));
        Assert.Equal(0, simulation.State.Progression.ProgressOf(Aiko).Book.Of(Warrior).Points);
    }

    [Fact]
    public void Dying_GivesHalfRoundedDown_WithoutTheBonus_AndTheBodyInTheFloorBeginsNoRun()
    {
        var (simulation, heard) = Compose();
        Place(simulation, Aiko, Floor(1), Warrior);
        Kill(simulation, Floor(1), 35);
        foreach (var floor in new[] { 1, 2, 3 })
        {
            Descend(simulation, floor);
            Place(simulation, Aiko, Floor(floor + 1), Warrior);
        }

        simulation.Events.Publish(new PlayerKilled(Aiko, Guid.NewGuid(), Floor(4), Vector3.Zero));
        Place(simulation, Aiko, Floor(4), Warrior);

        Assert.Equal(new ClassRunEnded(Aiko, Warrior, (3 + 3) / 2, RunEnding.Death), Assert.Single(heard));
        Assert.Null(simulation.State.Runs.Of(Aiko));
        Assert.Equal(3, simulation.State.Progression.ProgressOf(Aiko).Book.Of(Warrior).Points);

        // Rinato al letto, fuori: la prossima volta nel dungeon è una run nuova.
        Place(simulation, Aiko, Town, Warrior);
        Place(simulation, Aiko, Floor(1), Warrior);
        Assert.Equal(ClassRun.Begin(Warrior), simulation.State.Runs.Of(Aiko));
        Assert.Single(heard);
    }

    [Fact]
    public void DevouredByTheReset_IsLikeDying()
    {
        var (simulation, heard) = Compose();
        Place(simulation, Aiko, Floor(1), Warrior);
        Kill(simulation, Floor(1), 30);

        var ended = simulation.Runs.End(Aiko, RunEnding.Devoured);

        Assert.Equal(new ClassRunEnded(Aiko, Warrior, 1, RunEnding.Devoured), ended);
        Assert.Equal(ended, Assert.Single(heard));
        Assert.Null(simulation.Runs.End(Aiko, RunEnding.Devoured));
    }

    [Fact]
    public void TheBoss_IsWorthItsPoints()
    {
        var (simulation, heard) = Compose();
        Place(simulation, Aiko, Floor(10), Warrior);
        simulation.Events.Publish(new EnemyKilled(Floor(10), Vector3.Zero, 0) { Species = new SpeciesId("goblin_king"), IsBoss = true });

        Place(simulation, Aiko, Town, Warrior);

        Assert.Equal(5 + 2, Assert.Single(heard).Points);
    }

    [Fact]
    public void InAGroup_EveryoneGetsTheirOwn_ToTheClassOfTheirRun()
    {
        var (simulation, heard) = Compose();
        Place(simulation, Aiko, Floor(1), Warrior);
        Place(simulation, Bruno, Floor(1), Archer, new Vector3(5f, 0f, 0f));
        Place(simulation, Chiara, Floor(1), Archer, new Vector3(40f, 0f, 0f)); // nel piano, ma lontana dai nemici abbattuti
        Kill(simulation, Floor(1), 10);

        Place(simulation, Aiko, Town, Warrior);
        Place(simulation, Bruno, Town, Archer);
        Place(simulation, Chiara, Town, Archer);

        Assert.Equal(
            [new ClassRunEnded(Aiko, Warrior, 3, RunEnding.Exit), new ClassRunEnded(Bruno, Archer, 3, RunEnding.Exit), new ClassRunEnded(Chiara, Archer, 0, RunEnding.Exit)],
            heard);
        var progression = simulation.State.Progression;
        Assert.Equal((3, 0), (progression.ProgressOf(Aiko).Book.Of(Warrior).Points, progression.ProgressOf(Aiko).Book.Of(Archer).Points));
        Assert.Equal((0, 3), (progression.ProgressOf(Bruno).Book.Of(Warrior).Points, progression.ProgressOf(Bruno).Book.Of(Archer).Points));
    }

    [Fact]
    public void WhoLeavesTheMatchMidRun_AndComesBack_ContinuesTheSameRun_AndIsPaidOnce()
    {
        var (simulation, heard) = Compose();
        Place(simulation, Aiko, Floor(1), Warrior);
        Kill(simulation, Floor(1), 10);

        // Esce dalla partita: non è più seguito, la run resta (e il salvataggio la porta, Resume).
        simulation.State.Progression.Leave(Aiko);
        var saved = simulation.State.Runs.Of(Aiko);
        Kill(simulation, Floor(1), 10); // il gruppo continua senza di lui

        var (again, heardAgain) = Compose();
        again.State.Progression.Track(Aiko, CharacterProgress.Start);
        again.State.Runs.Resume(Aiko, saved);
        Place(again, Aiko, Floor(1), Warrior);
        Assert.Equal(new ClassRun(Warrior, 0, 10, false), again.State.Runs.Of(Aiko));
        Kill(again, Floor(1), 10);
        Place(again, Aiko, Town, Warrior);
        Place(again, Aiko, Town, Warrior);

        Assert.Empty(heard);
        Assert.Equal(new ClassRunEnded(Aiko, Warrior, 2 + 2, RunEnding.Exit), Assert.Single(heardAgain));
        Assert.Equal(2 + 2, again.State.Progression.ProgressOf(Aiko).Book.Of(Warrior).Points);
        Assert.Null(again.State.Runs.Of(Aiko));
    }

    [Fact]
    public void TheClassOfTheRun_IsTheOneItBeganWith()
    {
        var (simulation, heard) = Compose();
        Place(simulation, Aiko, Floor(1), Warrior);
        Kill(simulation, Floor(1), 10);
        Place(simulation, Aiko, Floor(1), Archer);

        Place(simulation, Aiko, Town, Archer);

        Assert.Equal(Warrior, Assert.Single(heard).Class);
    }

    // Il gioco dice dove sta il personaggio, poi con che classe gioca: così fa chi decide a ogni passo.
    private static void Place(Simulation simulation, Guid characterId, string locationId, ClassId runClass, Vector3 at = default)
    {
        if (!simulation.State.Progression.Characters.Contains(characterId))
        {
            simulation.State.Progression.Track(characterId, CharacterProgress.Start);
        }

        simulation.State.Progression.MoveTo(characterId, new CharacterPlace(locationId, at));
        simulation.Runs.Follow(characterId, runClass);
    }

    // Nemici abbattuti nel piano, nell'origine del luogo.
    private static void Kill(Simulation simulation, string floor, int count)
    {
        for (var kill = 0; kill < count; kill++)
        {
            simulation.Events.Publish(new EnemyKilled(floor, Vector3.Zero, 0) { Species = new SpeciesId("pit_grub"), Stage = new StageId("base") });
        }
    }

    private static void Descend(Simulation simulation, int from) => Assert.True(simulation.Deeds.Descend(Floor(from), Floor(from + 1)));

    private static (Simulation Simulation, List<ClassRunEnded> Heard) Compose()
    {
        var heard = new List<ClassRunEnded>();
        var simulation = SimulationBuilder.CreateStandard(Real.Value).Subscribe<ClassRunEnded>(heard.Add).Build();
        return (simulation, heard);
    }
}
