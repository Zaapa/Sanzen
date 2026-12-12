using Sanzen.Core.Events;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Sim;
using static Sanzen.Core.Tests.Rules.Combat.CombatTestContent;

namespace Sanzen.Core.Tests.Rules.Combat;

// T-011, D-42: chi rientra in un dungeon non subisce danni per qualche secondo.
public class ProtectionTests
{
    private readonly List<IDomainEvent> _published = [];

    [Fact]
    public void AProtectedCombatant_TakesNoDamage_UntilTheSecondsPass()
    {
        var simulation = NewSimulation();
        var player = Player(Id(1));
        var enemy = Enemy(Id(2));
        simulation.State.Combat.Add(player);
        player.Protect(3);

        simulation.Tick(new SimTick(1, 2.9));
        Assert.Equal(0, Damage.Deal(enemy, player, 10, _published.Add));
        Assert.Equal(player.Health.Max, player.Health.Current);
        Assert.Empty(_published);

        simulation.Tick(new SimTick(2, 0.2));
        Assert.Equal(0, player.ProtectedSeconds);
        Assert.Equal(10, Damage.Deal(enemy, player, 10, _published.Add));
        Assert.Equal(player.Health.Max - 10, player.Health.Current);
    }

    [Fact]
    public void AProtectedCombatant_CanStillHit_AndAShorterProtectionDoesNotCutTheLongerOne()
    {
        var player = Player(Id(1));
        var enemy = Enemy(Id(2));
        player.Protect(3);
        player.Protect(1);

        Assert.Equal(3, player.ProtectedSeconds);
        Assert.Equal(5, Damage.Deal(player, enemy, 5, _published.Add));
    }
}
