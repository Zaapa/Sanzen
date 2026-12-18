using System.Numerics;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Sim;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.Characters;

// T-014: un nemico ucciso dà esperienza a tutti i personaggi vicini (entro progression.shareRadius),
// attraverso l'evento di dominio EnemyKilled sottoscritto in SimulationBuilder (E-4, E-5); chi sale di
// livello ha un CharacterLeveledUp, uno solo anche per più livelli insieme.
public class CharacterProgressionTests
{
    private const string Valley = "region_valley";

    private static readonly Guid Aiko = Guid.Parse("0c9a7b3e-5d21-4f68-8e4a-1b2c3d4e5f60");
    private static readonly Guid Bruno = Guid.Parse("1d8b6c2f-4e10-4a57-9d3b-2c1d0e9f8a71");
    private static readonly Guid Chiara = Guid.Parse("2e7a5d1c-3f09-4b46-8c2a-3d0e1f2a9b82");

    [Fact]
    public void AKill_GivesExperienceToEveryNearbyCharacter()
    {
        var (simulation, _) = Compose();
        var progression = simulation.State.Progression;
        Enter(progression, Aiko, CharacterProgress.Start, Valley, new Vector3(1f, 0f, 1f));
        Enter(progression, Bruno, new CharacterProgress(2, 120), Valley, new Vector3(-4f, 0f, 3f));

        simulation.Events.Publish(new EnemyKilled(Valley, Vector3.Zero, 30));

        Assert.Equal(new CharacterProgress(1, 30), progression.ProgressOf(Aiko));
        Assert.Equal(new CharacterProgress(2, 150), progression.ProgressOf(Bruno));
    }

    [Fact]
    public void AKill_GivesNothingToCharactersFarAwayOrInAnotherLocation()
    {
        var (simulation, _) = Compose();
        var progression = simulation.State.Progression;
        Enter(progression, Aiko, CharacterProgress.Start, Valley, Vector3.Zero);
        Enter(progression, Bruno, CharacterProgress.Start, Valley, new Vector3(10.5f, 0f, 0f));
        Enter(progression, Chiara, CharacterProgress.Start, "dungeon_valley", Vector3.Zero);

        simulation.Events.Publish(new EnemyKilled(Valley, Vector3.Zero, 30));

        Assert.Equal(30, progression.ProgressOf(Aiko).Experience);
        Assert.Equal(CharacterProgress.Start, progression.ProgressOf(Bruno));
        Assert.Equal(CharacterProgress.Start, progression.ProgressOf(Chiara));
    }

    // SNZ-92: chi è uscito non riceve l'esperienza dei nemici uccisi dove stava, e tiene la sua.
    [Fact]
    public void ACharacterWhoLeft_GetsNothingMoreAndKeepsTheRest()
    {
        var (simulation, _) = Compose();
        var progression = simulation.State.Progression;
        Enter(progression, Aiko, new CharacterProgress(2, 120), Valley, Vector3.Zero);

        progression.Leave(Aiko);
        simulation.Events.Publish(new EnemyKilled(Valley, Vector3.Zero, 30));

        Assert.Equal(new CharacterProgress(2, 120), progression.ProgressOf(Aiko));
    }

    [Fact]
    public void ACharacterWhosePlaceIsUnknown_GetsNothing()
    {
        var (simulation, _) = Compose();
        simulation.State.Progression.Track(Aiko, CharacterProgress.Start);

        simulation.Events.Publish(new EnemyKilled(Valley, Vector3.Zero, 30));

        Assert.Equal(CharacterProgress.Start, simulation.State.Progression.ProgressOf(Aiko));
    }

    [Fact]
    public void ReachingTheThreshold_PublishesOneLevelUpWithTheLevelReached()
    {
        var (simulation, leveledUp) = Compose();
        var progression = simulation.State.Progression;
        Enter(progression, Aiko, new CharacterProgress(1, 80), Valley, Vector3.Zero);
        Enter(progression, Bruno, new CharacterProgress(1, 0), Valley, Vector3.Zero);

        simulation.Events.Publish(new EnemyKilled(Valley, Vector3.Zero, 30));

        Assert.Equal([new CharacterLeveledUp(Aiko, 1, 2)], leveledUp);
        Assert.Equal(new CharacterProgress(2, 110), progression.ProgressOf(Aiko));
    }

    [Fact]
    public void EnoughExperienceForSeveralLevels_PublishesOneLevelUpWithTheLastLevel()
    {
        var (simulation, leveledUp) = Compose();
        Enter(simulation.State.Progression, Aiko, CharacterProgress.Start, Valley, Vector3.Zero);

        simulation.Events.Publish(new EnemyKilled(Valley, Vector3.Zero, 300));

        Assert.Equal([new CharacterLeveledUp(Aiko, 1, 3)], leveledUp);
    }

    // SNZ-273: l'esperienza del job sale con ogni lavoro riuscito, alla Fucina come al Laboratorio, a chi l'ha fatto e a nessun altro; si
    // conta soltanto, e la tolgono né la fine di un nemico né un'altra lavorazione.
    [Theory]
    [InlineData("forge", "blacksmith")]
    [InlineData("laboratory", "alchemist")]
    public void ACraftedRecipe_GivesTheQuickCraftExperienceToTheCrafterOnly(string structure, string product)
    {
        var (simulation, _) = Compose();
        var progression = simulation.State.Progression;
        Enter(progression, Aiko, new CharacterProgress(2, 120, 5), Valley, Vector3.Zero);
        Enter(progression, Bruno, CharacterProgress.Start, Valley, Vector3.Zero);

        simulation.Events.Publish(new ItemCrafted(new RecipeId(product), new StructureId(structure), new ItemId("iron_sword"), 1) { CrafterId = Aiko });
        simulation.Events.Publish(new ItemCrafted(new RecipeId(product), new StructureId(structure), new ItemId("iron_sword"), 1) { CrafterId = Aiko });

        Assert.Equal(new CharacterProgress(2, 120, 25), progression.ProgressOf(Aiko));
        Assert.Equal(CharacterProgress.Start, progression.ProgressOf(Bruno));
    }

    [Fact]
    public void ACraftWithoutACrafterOrOfSomeoneNotInTheGame_GivesNothing()
    {
        var (simulation, _) = Compose();
        var progression = simulation.State.Progression;
        Enter(progression, Aiko, CharacterProgress.Start, Valley, Vector3.Zero);

        simulation.Events.Publish(new ItemCrafted(new RecipeId("iron_sword"), new StructureId("forge"), new ItemId("iron_sword"), 1));
        simulation.Events.Publish(new ItemCrafted(new RecipeId("iron_sword"), new StructureId("forge"), new ItemId("iron_sword"), 1) { CrafterId = Chiara });

        Assert.Equal(CharacterProgress.Start, progression.ProgressOf(Aiko));
        Assert.DoesNotContain(Chiara, progression.Characters);
    }

    [Fact]
    public void TheJobExperience_SurvivesAKillAndALevelUp()
    {
        var (simulation, leveledUp) = Compose();
        var progression = simulation.State.Progression;
        Enter(progression, Aiko, new CharacterProgress(1, 80, 40), Valley, Vector3.Zero);

        simulation.Events.Publish(new EnemyKilled(Valley, Vector3.Zero, 30));

        Assert.Equal(new CharacterProgress(2, 110, 40), progression.ProgressOf(Aiko));
        Assert.Single(leveledUp);
    }

    [Fact]
    public void ANegativeJobExperience_IsADefect()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CharacterProgression().Track(Aiko, new CharacterProgress(1, 0, -1)));
    }

    [Fact]
    public void TheCharacterMovesAndTheNewPlaceCounts()
    {
        var (simulation, _) = Compose();
        var progression = simulation.State.Progression;
        Enter(progression, Aiko, CharacterProgress.Start, Valley, new Vector3(50f, 0f, 0f));

        progression.MoveTo(Aiko, new CharacterPlace(Valley, new Vector3(2f, 0f, 0f)));
        simulation.Events.Publish(new EnemyKilled(Valley, Vector3.Zero, 30));

        Assert.Equal(30, progression.ProgressOf(Aiko).Experience);
    }

    [Fact]
    public void TrackingAgain_KeepsTheOrderAndTakesTheNewProgress()
    {
        var progression = new CharacterProgression();
        progression.Track(Aiko, CharacterProgress.Start);
        progression.Track(Bruno, CharacterProgress.Start);
        progression.Track(Aiko, new CharacterProgress(3, 300));

        Assert.Equal([Aiko, Bruno], progression.Characters);
        Assert.Equal(new CharacterProgress(3, 300), progression.ProgressOf(Aiko));
    }

    [Fact]
    public void MovingACharacterThatIsNotInTheGame_IsADefect()
    {
        Assert.Throws<KeyNotFoundException>(() => new CharacterProgression().MoveTo(Aiko, new CharacterPlace(Valley, Vector3.Zero)));
    }

    private static void Enter(CharacterProgression progression, Guid characterId, CharacterProgress progress, string locationId, Vector3 position)
    {
        progression.Track(characterId, progress);
        progression.MoveTo(characterId, new CharacterPlace(locationId, position));
    }

    /// <summary>La simulazione standard coi parametri dei test, e l'elenco dei <see cref="CharacterLeveledUp"/> pubblicati.</summary>
    private static (Simulation Simulation, List<CharacterLeveledUp> LeveledUp) Compose()
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard);
        var content = ContentLoader.Load(data.Source);
        Assert.True(content.IsSuccess, string.Join("\n", content.Errors));
        var leveledUp = new List<CharacterLeveledUp>();
        var simulation = SimulationBuilder.CreateStandard(content.Value)
            .Subscribe<CharacterLeveledUp>(leveledUp.Add)
            .Build();
        return (simulation, leveledUp);
    }
}
