using System.Numerics;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Dungeon;
using Sanzen.Core.Sim;
using static Sanzen.Core.Tests.Rules.Combat.CombatTestContent;

namespace Sanzen.Core.Tests.Rules.Combat;

// SNZ-171 (DG-13): nella stanza di riposo non si colpisce né si è colpiti, i nemici si fermano alla soglia, e vita e ricariche tornano alla
// velocità dei parametri (dungeon.rest: nei dati di prova il 10% della vita al secondo e le ricariche al doppio). L'estrazione vuole la conferma.
public class RestShelterTests
{
    private const string Floor = "primo_dungeon/piano_3";

    private readonly List<IDomainEvent> _published = [];

    // Il riparo: le celle da (10, 20) a (13, 23), con l'angolo del luogo in (-2000, 0).
    private static Simulation WithShelter()
    {
        var simulation = NewSimulation();
        simulation.State.Shelters.Open(Floor, -2000, 0, [.. from x in Enumerable.Range(10, 4) from z in Enumerable.Range(20, 4) select (x, z)]);
        return simulation;
    }

    private static readonly Vector3 Inside = new(-2000 + 11.5f, 0, 21.5f);
    private static readonly Vector3 Outside = new(-2000 + 9.5f, 0, 21.5f);

    [Fact]
    public void TheShelter_HoldsItsCells_InItsPlaceOnly()
    {
        var shelters = WithShelter().State.Shelters;

        Assert.True(shelters.Contains(Floor, Inside));
        Assert.False(shelters.Contains(Floor, Outside));
        Assert.False(shelters.Contains("primo_dungeon/piano_4", Inside));
        Assert.True(shelters.Blocks(Floor, Outside, Inside));
        Assert.False(shelters.Blocks(Floor, Inside, Outside));
        Assert.False(shelters.Blocks(Floor, Outside, Outside with { Z = 30 }));

        shelters.Close(Floor);
        Assert.False(shelters.Contains(Floor, Inside));
    }

    [Fact]
    public void InsideTheShelter_NobodyHitsAndNobodyIsHit()
    {
        var simulation = WithShelter();
        var player = Player(Id(1));
        var enemy = Enemy(Id(2));
        simulation.State.Combat.Add(player);
        simulation.State.Combat.Add(enemy);
        player.MoveTo(Floor, Inside);
        enemy.MoveTo(Floor, Outside);

        simulation.Tick(new SimTick(1, 0.1));

        Assert.True(player.IsSheltered);
        Assert.False(enemy.IsSheltered);
        Assert.False(Damage.CanHurt(enemy, player));
        Assert.False(Damage.CanHurt(player, enemy));
        Assert.Equal(0, Damage.Deal(enemy, player, 10, _published.Add));
        Assert.Equal(player.Health.Max, player.Health.Current);
        Assert.Empty(_published);

        player.MoveTo(Floor, Outside);
        simulation.Tick(new SimTick(2, 0.1));

        Assert.False(player.IsSheltered);
        Assert.True(Damage.CanHurt(enemy, player));
        Assert.Equal(10, Damage.Deal(enemy, player, 10, _published.Add));
    }

    [Fact]
    public void InsideTheShelter_HealthAndCooldownsComeBack_AtTheSpeedOfTheParameters()
    {
        var simulation = WithShelter();
        var player = Player(Id(1));
        simulation.State.Combat.Add(player);
        var ability = player.Abilities.Abilities[0];
        player.MoveTo(Floor, Inside);
        player.Health.Lose(50);
        player.Abilities.StartCooldown(ability, 10);
        var lost = player.Health.Current;

        // Un secondo in passi da un decimo: il 10% della vita massima, e 2 secondi di ricarica.
        for (var step = 0; step < 10; step++)
        {
            simulation.Tick(new SimTick(step + 1, 0.1));
        }

        Assert.Equal(lost + (player.Health.Max / 10), player.Health.Current);
        Assert.Equal(8, player.Abilities.RemainingCooldown(ability), 3);

        // Fuori, la vita non torna, e la ricarica scorre come sempre.
        player.MoveTo(Floor, Outside);
        var before = player.Health.Current;
        simulation.Tick(new SimTick(11, 1));
        Assert.Equal(before, player.Health.Current);
        Assert.Equal(7, player.Abilities.RemainingCooldown(ability), 3);
    }

    [Fact]
    public void TheRecovery_StopsAtFullHealth_AndSkipsTheEnemies()
    {
        var recovery = new RestRecovery(new DungeonRestParameters(0.5, 3, 3));
        var player = Player(Id(1));
        var enemy = Enemy(Id(2));
        player.IsSheltered = true;
        enemy.IsSheltered = true;
        player.Health.Lose(10);
        enemy.Health.Lose(10);

        recovery.Tick(player, 10);
        recovery.Tick(enemy, 10);

        Assert.Equal(player.Health.Max, player.Health.Current);
        Assert.Equal(enemy.Health.Max - 10, enemy.Health.Current);
    }

    [Fact]
    public void TheExtraction_WantsASecondUse_WithinTheConfirmSeconds()
    {
        var confirm = new ExtractionConfirm(3);

        Assert.False(confirm.Use(10));
        Assert.True(confirm.IsAsked(12));
        Assert.True(confirm.Use(12.5));
        Assert.False(confirm.IsAsked(12.6));

        Assert.False(confirm.Use(20));
        Assert.False(confirm.Use(24)); // troppo tardi: la chiede di nuovo
        Assert.True(confirm.Use(25));
    }

    [Fact]
    public void TheExtraction_IsAFloorExtracted_OnlyFromAFloor()
    {
        var heard = new List<IDomainEvent>();
        var simulation = SimulationBuilder.CreateStandard(RealContent).Subscribe<FloorExtracted>(heard.Add).Build();

        Assert.True(simulation.Deeds.Extract(Id(1), "primo_dungeon/piano_7"));
        Assert.False(simulation.Deeds.Extract(Id(1), "region_valley"));

        Assert.Equal(new FloorExtracted(Id(1), "primo_dungeon/piano_7", 7), Assert.Single(heard));
    }

    private static Sanzen.Core.Data.Registries.ContentDb RealContent =>
        Sanzen.Core.Data.Loading.ContentLoader.Load(new Sanzen.Core.Tests.Support.DirectoryContentSource(Sanzen.Core.Tests.Support.RepositoryPaths.GameData)).Value;
}
