using System.Numerics;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Sim;
using static Sanzen.Core.Tests.Rules.Combat.CombatTestContent;

namespace Sanzen.Core.Tests.Rules.Combat;

/// <summary>SNZ-134: il manichino si colpisce, non perde vita, non muore e non è un nemico.</summary>
public sealed class TrainingTargetTests
{
    private readonly List<IDomainEvent> _published = [];
    private readonly Combatant _dummy = TrainingTarget.Create(TrainingTarget.IdOf("campo_base", 0));
    private readonly Combatant _player = Player(Id(1));

    [Fact]
    public void ManyBlows_AreFelt_AndNeverKill()
    {
        Assert.True(Damage.CanHurt(_player, _dummy));
        for (var blow = 0; blow < 100; blow++)
        {
            Assert.Equal(0, Damage.Deal(_player, _dummy, 1000, _published.Add));
        }

        Assert.False(_dummy.Health.IsDead);
        Assert.Equal(_dummy.Health.Max, _dummy.Health.Current);
        Assert.Equal(100, _published.Count);
        // SNZ-252: la vita non scende, ma il colpo porta il danno vero, perché sopra di lui si legga.
        Assert.All(_published, published => Assert.Equal(new CombatantDamaged(_dummy.Id, _player.Id, 1000, 1), published));
        Assert.Equal(new DamageNumber(DamageNumberKind.EnemyDamage, 1000), DamageNumber.Of((CombatantDamaged)_published[0], _dummy.Team));
    }

    [Fact]
    public void ThePlayersAttack_ReachesIt_WithTheRulesOfEveryBlow()
    {
        var events = 0;
        var simulation = SimulationBuilder.CreateStandard(Content).Subscribe<CombatantDamaged>(_ => events++).Build();
        simulation.State.Combat.Add(_player);
        simulation.State.Combat.Add(_dummy);

        var used = simulation.Abilities.Use(_player, Warrior.BasicAttack!.Value, [_dummy]);

        Assert.True(used.IsSuccess);
        Assert.Equal(1, events);
    }

    [Fact]
    public void ItIsNotAnEnemy_AndEnemiesLeaveItAlone()
    {
        Assert.NotEqual(CombatTeam.Enemies, _dummy.Team);
        Assert.Equal(0, _dummy.ExperienceReward);
        Assert.False(Damage.CanHurt(Enemy(Id(2)), _dummy));
    }

    [Fact]
    public void ItsIdentity_IsTheSameOnEveryPc_AndOneForEach()
    {
        Assert.Equal(_dummy.Id, TrainingTarget.IdOf("campo_base", 0));
        Assert.Equal(3, new[] { _dummy.Id, TrainingTarget.IdOf("campo_base", 1), TrainingTarget.IdOf("citta", 0) }.Distinct().Count());
    }

    // Guarda −Z: la sua sinistra è −X, come dice il modello.
    [Theory]
    [InlineData(0, 0, -1, HitSide.Front)]
    [InlineData(0, 0, 1, HitSide.Back)]
    [InlineData(0, -1, 0, HitSide.Left)]
    [InlineData(0, 1, 0, HitSide.Right)]
    [InlineData(0, 0.9f, -1, HitSide.Front)]
    [InlineData(0, 1, 0.9f, HitSide.Right)]
    [InlineData(0, 0, 0, HitSide.Front)]
    [InlineData(270, 1, 0, HitSide.Front)]
    [InlineData(270, -1, 0, HitSide.Back)]
    [InlineData(270, 0, -1, HitSide.Left)]
    [InlineData(270, 0, 1, HitSide.Right)]
    public void TheSide_IsTheOneOfWhoIsHit(float degrees, float x, float z, HitSide expected) =>
        Assert.Equal(expected, TrainingTarget.SideOf(degrees * MathF.PI / 180f, new Vector2(x, z)));
}
