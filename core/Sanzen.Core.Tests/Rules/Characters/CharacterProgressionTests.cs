using System.Numerics;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Sim;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.Characters;

// T-014: la crescita dei personaggi in partita, coi posti in cui stanno. Dalla SNZ-348 (ND-05) un nemico ucciso non dà più esperienza
// (NoCharacterLevelTests): restano l'esperienza del job (SNZ-273) e il registro di chi c'è e dove.
public class CharacterProgressionTests
{
    private const string Valley = "region_valley";

    private static readonly Guid Aiko = Guid.Parse("0c9a7b3e-5d21-4f68-8e4a-1b2c3d4e5f60");
    private static readonly Guid Bruno = Guid.Parse("1d8b6c2f-4e10-4a57-9d3b-2c1d0e9f8a71");
    private static readonly Guid Chiara = Guid.Parse("2e7a5d1c-3f09-4b46-8c2a-3d0e1f2a9b82");

    // SNZ-92: chi è uscito tiene la sua crescita, e non ha più un posto.
    [Fact]
    public void ACharacterWhoLeft_KeepsItsProgress_AndHasNoPlace()
    {
        var progression = new CharacterProgression();
        Enter(progression, Aiko, new CharacterProgress(5), Valley, Vector3.Zero);

        progression.Leave(Aiko);

        Assert.Equal(new CharacterProgress(5), progression.ProgressOf(Aiko));
        Assert.Null(progression.PlaceOf(Aiko));
    }

    // SNZ-273: l'esperienza del job sale con ogni lavoro riuscito, alla Fucina come al Laboratorio, a chi l'ha fatto e a nessun altro; si
    // conta soltanto, e non la toglie la fine di un nemico.
    [Theory]
    [InlineData("forge", "blacksmith")]
    [InlineData("laboratory", "alchemist")]
    public void ACraftedRecipe_GivesTheQuickCraftExperienceToTheCrafterOnly(string structure, string product)
    {
        var simulation = Compose();
        var progression = simulation.State.Progression;
        Enter(progression, Aiko, new CharacterProgress(5), Valley, Vector3.Zero);
        Enter(progression, Bruno, CharacterProgress.Start, Valley, Vector3.Zero);

        simulation.Events.Publish(new ItemCrafted(new RecipeId(product), new StructureId(structure), new ItemId("iron_sword"), 1) { CrafterId = Aiko });
        simulation.Events.Publish(new ItemCrafted(new RecipeId(product), new StructureId(structure), new ItemId("iron_sword"), 1) { CrafterId = Aiko });
        simulation.Events.Publish(new EnemyKilled(Valley, Vector3.Zero));

        Assert.Equal(new CharacterProgress(25), progression.ProgressOf(Aiko));
        Assert.Equal(CharacterProgress.Start, progression.ProgressOf(Bruno));
    }

    [Fact]
    public void ACraftWithoutACrafterOrOfSomeoneNotInTheGame_GivesNothing()
    {
        var simulation = Compose();
        var progression = simulation.State.Progression;
        Enter(progression, Aiko, CharacterProgress.Start, Valley, Vector3.Zero);

        simulation.Events.Publish(new ItemCrafted(new RecipeId("iron_sword"), new StructureId("forge"), new ItemId("iron_sword"), 1));
        simulation.Events.Publish(new ItemCrafted(new RecipeId("iron_sword"), new StructureId("forge"), new ItemId("iron_sword"), 1) { CrafterId = Chiara });

        Assert.Equal(CharacterProgress.Start, progression.ProgressOf(Aiko));
        Assert.DoesNotContain(Chiara, progression.Characters);
    }

    [Fact]
    public void ANegativeJobExperience_IsADefect()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CharacterProgression().Track(Aiko, new CharacterProgress(-1)));
    }

    [Fact]
    public void TheCharacterMoves_AndTheNewPlaceCounts()
    {
        var progression = new CharacterProgression();
        Enter(progression, Aiko, CharacterProgress.Start, Valley, new Vector3(50f, 0f, 0f));

        progression.MoveTo(Aiko, new CharacterPlace(Valley, new Vector3(2f, 0f, 0f)));

        Assert.Equal(new CharacterPlace(Valley, new Vector3(2f, 0f, 0f)), progression.PlaceOf(Aiko));
    }

    [Fact]
    public void TrackingAgain_KeepsTheOrderAndTakesTheNewProgress()
    {
        var progression = new CharacterProgression();
        progression.Track(Aiko, CharacterProgress.Start);
        progression.Track(Bruno, CharacterProgress.Start);
        progression.Track(Aiko, new CharacterProgress(300));

        Assert.Equal([Aiko, Bruno], progression.Characters);
        Assert.Equal(new CharacterProgress(300), progression.ProgressOf(Aiko));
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

    /// <summary>La simulazione standard coi parametri dei test.</summary>
    private static Simulation Compose()
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard);
        var content = ContentLoader.Load(data.Source);
        Assert.True(content.IsSuccess, string.Join("\n", content.Errors));
        return SimulationBuilder.CreateStandard(content.Value).Build();
    }
}
