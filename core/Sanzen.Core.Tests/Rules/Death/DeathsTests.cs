using System.Numerics;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Death;
using Sanzen.Core.Sim;
using static Sanzen.Core.Tests.Rules.Combat.CombatTestContent;

namespace Sanzen.Core.Tests.Rules.Death;

// SNZ-42, D-05: chi muore aspetta il tempo del parametro (death.respawnSeconds, 5 nei test) e poi rinasce, a vita piena.
public class DeathsTests
{
    private readonly List<IDomainEvent> _published = [];

    [Fact]
    public void AFallenCharacter_RespawnsOnce_WhenTheSecondsPass()
    {
        var deaths = new Deaths();
        deaths.Die(Id(1), 5);

        deaths.Step(4.9, _published.Add);
        Assert.True(deaths.IsWaiting(Id(1)));
        Assert.Empty(_published);

        deaths.Step(0.2, _published.Add);
        deaths.Step(10, _published.Add);
        Assert.Equal([new RespawnDue(Id(1))], _published);
        Assert.False(deaths.IsWaiting(Id(1)));
    }

    [Fact]
    public void DyingAgainWhileWaiting_DoesNotStartTheCountAgain_AndWhoLeavesWaitsNoMore()
    {
        var deaths = new Deaths();
        deaths.Die(Id(1), 5);
        deaths.Die(Id(2), 5);
        deaths.Step(3, _published.Add);
        deaths.Die(Id(1), 5);
        deaths.Forget(Id(2));

        Assert.Equal(2, deaths.SecondsLeft(Id(1)));
        Assert.Null(deaths.SecondsLeft(Id(2)));
        deaths.Step(2, _published.Add);
        Assert.Equal([new RespawnDue(Id(1))], _published);
    }

    // La simulazione: il colpo che uccide, il tempo, la rinascita; la vita torna piena solo a chi è morto.
    [Fact]
    public void TheSimulation_CountsFromTheKillingBlow_AndTheRespawnedHasFullHealth()
    {
        var simulation = SimulationBuilder.CreateStandard(Content).Subscribe<RespawnDue>(_published.Add).Build();
        var player = Player(Id(1));
        var enemy = Enemy(Id(2));
        simulation.State.Combat.Add(player);
        player.MoveTo("campo", Vector3.Zero);

        Damage.Deal(enemy, player, 1000, simulation.Events.Publish);
        Assert.True(player.Health.IsDead && simulation.State.Deaths.IsWaiting(Id(1)));
        simulation.Tick(new SimTick(1, 4.5));
        Assert.Empty(_published);
        simulation.Tick(new SimTick(2, 0.5));
        Assert.Equal([new RespawnDue(Id(1))], _published);

        player.Health.Revive();
        Assert.Equal(player.Health.Max, player.Health.Current);
        Damage.Deal(enemy, player, 10, simulation.Events.Publish);
        player.Health.Revive();
        Assert.Equal(player.Health.Max - 10, player.Health.Current);
    }
}
