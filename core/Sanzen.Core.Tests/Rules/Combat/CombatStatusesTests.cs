using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Combat;
using static Sanzen.Core.Tests.Rules.Combat.CombatTestContent;

namespace Sanzen.Core.Tests.Rules.Combat;

// SNZ-298 (docs/ABILITA_CLASSE.md §1.3; la persona, 18/12/2026, D5 per il boss): gli stati stanno sul combattente, uno per tipo, e non si sommano: si
// rinnovano. Il fuoco e il ghiaccio si annullano; la resistenza dello stadio toglie la sua parte di durata; il boss prende il gelo a cariche e alla
// terza si ferma per poco, poi per un po' il ghiaccio lo rallenta soltanto. Parametri di TestParameters: temprato 6 s, rallentato −40 % per 3 s, gelo
// −20 % a carica per 4 s fino a 3, il boss fermo 1 s e temprato 15 s, la provocazione sul boss a metà.
public class CombatStatusesTests
{
    private const double Step = 1.0 / 60;

    private static readonly StatusParameters Status = Content.Parameters.Status;

    private readonly List<IDomainEvent> _published = [];

    [Fact]
    public void ADeadCombatant_LosesItsStatuses_AlsoWhereTheyAreOnlyShown()
    {
        var (foe, watched, hero) = (Enemy(Id(1)), Enemy(Id(4)), Player(Id(2)));
        Assert.True(foe.Statuses.Burn(hero, 2, 5, 1, _published.Add));
        watched.Statuses.Show(new StatusSnapshot(0, 5, 0, 0, 0, 0, 0, 0, null));
        var version = foe.Statuses.Version;

        foe.Health.Lose(foe.Health.Current);
        watched.Health.Show(0);
        Pass(foe, Step);
        Pass(watched, Step);

        Assert.False(foe.Statuses.IsAny);
        Assert.False(watched.Statuses.IsAny);
        Assert.True(foe.Statuses.Version > version);
    }

    [Fact]
    public void Taunt_RenewsFromTheStart_TowardsWhoeverTauntedLast()
    {
        var (foe, first, second) = (Enemy(Id(1)), Player(Id(2)), Player(Id(3)));

        Assert.True(foe.Statuses.Taunt(first, 5, Status));
        Pass(foe, 3);
        Assert.True(foe.Statuses.Taunt(second, 5, Status));

        Assert.Equal((5.0, second.Id), (foe.Statuses.TauntSeconds, foe.Statuses.TauntedBy));
        Pass(foe, 4.9);
        Assert.True(foe.Statuses.IsTaunted);
        Pass(foe, 0.2);
        Assert.Equal((false, (Guid?)null), (foe.Statuses.IsTaunted, foe.Statuses.TauntedBy));
    }

    [Fact]
    public void Taunt_OnABoss_LastsItsShare_AndTheResistanceShortensIt()
    {
        var boss = Boss(Id(1));
        var hardy = Enemy(Id(2), resist: new StatusResistDef { Taunt = 0.4 });
        var deaf = Enemy(Id(3), resist: new StatusResistDef { Taunt = 1 });
        var warrior = Player(Id(4));

        Assert.True(boss.Statuses.Taunt(warrior, 5, Status));
        Assert.True(hardy.Statuses.Taunt(warrior, 5, Status));
        Assert.False(deaf.Statuses.Taunt(warrior, 5, Status));

        Assert.Equal(2.5, boss.Statuses.TauntSeconds, 6);
        Assert.Equal(3.0, hardy.Statuses.TauntSeconds, 6);
        Assert.False(deaf.Statuses.IsTaunted);
    }

    [Fact]
    public void Burn_HitsOncePerSecond_FiveTimesInFiveSeconds_ThenGoesOut()
    {
        var (foe, archer) = (Enemy(Id(1)), Player(Id(2)));

        foe.Statuses.Burn(archer, 2, 5, 1, _published.Add);
        Pass(foe, 6);

        var burns = _published.OfType<CombatantDamaged>().ToList();
        Assert.Equal(5, burns.Count);
        Assert.All(burns, burn => Assert.Equal((foe.Id, archer.Id, 2, true, GuardOutcome.None), (burn.TargetId, burn.SourceId, burn.Amount, burn.Burn, burn.Guard)));
        Assert.Equal(foe.Health.Max - 10, foe.Health.Current);
        Assert.False(foe.Statuses.IsBurning);
    }

    [Fact]
    public void Burn_Renewed_StartsAgain_KeepsTheHigherDamage_AndDoesNotAddASecondBurn()
    {
        var (foe, archer) = (Enemy(Id(1), maxHealth: 100), Player(Id(2)));

        foe.Statuses.Burn(archer, 3, 5, 1, _published.Add);
        Pass(foe, 2.5);
        foe.Statuses.Burn(archer, 1, 5, 1, _published.Add);

        Assert.Equal((5.0, 3), (foe.Statuses.BurnSeconds, foe.Statuses.BurnDamage));
        Pass(foe, 1);
        Assert.Equal(3, _published.OfType<CombatantDamaged>().Count()); // a 1, 2 e 3 secondi: un colpo al secondo, non due
        Pass(foe, 5);
        Assert.Equal(7, _published.OfType<CombatantDamaged>().Count()); // ancora a 4, 5, 6 e 7: fino a 5 s dal rinnovo
        Assert.All(_published.OfType<CombatantDamaged>(), burn => Assert.Equal(3, burn.Amount));
        Assert.False(foe.Statuses.IsBurning);
    }

    [Fact]
    public void Burn_TheResistanceShortensIt_AndAFireCreatureIsImmune()
    {
        var hardy = Enemy(Id(1), resist: new StatusResistDef { Burn = 0.5 });
        var fiery = Enemy(Id(2), resist: new StatusResistDef { Burn = 1 });
        var archer = Player(Id(3));

        Assert.True(hardy.Statuses.Burn(archer, 2, 5, 1, _published.Add));
        Assert.False(fiery.Statuses.Burn(archer, 2, 5, 1, _published.Add));
        Pass(hardy, 6);
        Pass(fiery, 6);

        Assert.Equal(2, _published.OfType<CombatantDamaged>().Count(burn => burn.TargetId == hardy.Id));
        Assert.DoesNotContain(_published.OfType<CombatantDamaged>(), burn => burn.TargetId == fiery.Id);
    }

    [Fact]
    public void Burn_ThatKills_IsAKillOfWhoeverSetIt()
    {
        var (foe, archer) = (Enemy(Id(1), maxHealth: 3), Player(Id(2)));

        foe.Statuses.Burn(archer, 2, 5, 1, _published.Add);
        Pass(foe, 6);

        Assert.True(foe.Health.IsDead);
        Assert.Equal(archer.Id, Assert.Single(_published.OfType<EnemyKilled>()).KillerId);
        Assert.Equal(2, _published.OfType<CombatantDamaged>().Count());
    }

    [Fact]
    public void Freeze_StopsHimDead_ThenHeIsTempered_AndAnotherArrowOnlySlowsHim()
    {
        var foe = Enemy(Id(1));

        Assert.Equal(FreezeOutcome.Frozen, foe.Statuses.Freeze(3, Status));
        Assert.Equal(0, foe.Statuses.PaceShare);
        Assert.Equal(FreezeOutcome.Unchanged, foe.Statuses.Freeze(3, Status));
        Pass(foe, 1);
        Assert.Equal(2.0, foe.Statuses.FrozenSeconds, 3); // non si rinnova
        Pass(foe, 2.05);

        Assert.False(foe.Statuses.IsFrozen);
        Assert.InRange(foe.Statuses.TemperedSeconds, 5.9, 6);
        Assert.Equal(FreezeOutcome.Slowed, foe.Statuses.Freeze(3, Status));
        Assert.False(foe.Statuses.IsFrozen);
        Assert.Equal(0.6, foe.Statuses.PaceShare, 6);
        Pass(foe, 3.05);
        Assert.Equal(1, foe.Statuses.PaceShare);
        Pass(foe, 3);
        Assert.False(foe.Statuses.IsTempered);
        Assert.Equal(FreezeOutcome.Frozen, foe.Statuses.Freeze(3, Status));
    }

    [Fact]
    public void Freeze_TheResistanceShortensIt_AndAnIceCreatureIsImmune()
    {
        var hardy = Enemy(Id(1), resist: new StatusResistDef { Freeze = 0.5 });
        var icy = Enemy(Id(2), resist: new StatusResistDef { Freeze = 1 });

        Assert.Equal(FreezeOutcome.Frozen, hardy.Statuses.Freeze(3, Status));
        Assert.Equal(FreezeOutcome.Resisted, icy.Statuses.Freeze(3, Status));

        Assert.Equal(1.5, hardy.Statuses.FrozenSeconds, 6);
        Assert.False(icy.Statuses.IsAny);
    }

    [Fact]
    public void FireThawsTheFrozen_AndIcePutsOutTheFire()
    {
        var (foe, archer) = (Enemy(Id(1), maxHealth: 100), Player(Id(2)));

        foe.Statuses.Freeze(3, Status);
        foe.Statuses.Burn(archer, 2, 5, 1, _published.Add);
        Assert.Equal((false, true, true), (foe.Statuses.IsFrozen, foe.Statuses.IsBurning, foe.Statuses.IsTempered));

        var enemy = Enemy(Id(3), maxHealth: 100);
        enemy.Statuses.Burn(archer, 2, 5, 1, _published.Add);
        Pass(enemy, 1.5);
        Assert.Equal(FreezeOutcome.Frozen, enemy.Statuses.Freeze(3, Status));
        Pass(enemy, 2);
        Assert.Equal((true, false), (enemy.Statuses.IsFrozen, enemy.Statuses.IsBurning));
        Assert.Single(_published.OfType<CombatantDamaged>(), burn => burn.TargetId == enemy.Id); // solo quello di prima del ghiaccio
    }

    [Fact]
    public void Boss_IsNotFrozen_ByTheFirstTwoArrows_TheThirdStopsHimForASecond_ThenOnlyChillForFifteen()
    {
        var boss = Boss(Id(1));

        Assert.Equal(FreezeOutcome.Chilled, boss.Statuses.Freeze(3, Status));
        Assert.Equal((1, 0.8), (boss.Statuses.ChillStacks, Math.Round(boss.Statuses.PaceShare, 6)));
        Assert.Equal(FreezeOutcome.Chilled, boss.Statuses.Freeze(3, Status));
        Assert.Equal((2, 0.6), (boss.Statuses.ChillStacks, Math.Round(boss.Statuses.PaceShare, 6)));
        Assert.False(boss.Statuses.IsFrozen);

        Assert.Equal(FreezeOutcome.Frozen, boss.Statuses.Freeze(3, Status));
        Assert.Equal((1.0, 0, 0.0), (boss.Statuses.FrozenSeconds, boss.Statuses.ChillStacks, boss.Statuses.PaceShare));
        Pass(boss, 1.05);
        Assert.False(boss.Statuses.IsFrozen);
        Assert.InRange(boss.Statuses.TemperedSeconds, 14.9, 15);

        // Temprato: tre, quattro frecce lo rallentano soltanto, fino a tre cariche.
        for (var arrow = 0; arrow < 4; arrow++)
        {
            Assert.Equal(FreezeOutcome.Chilled, boss.Statuses.Freeze(3, Status));
        }

        Assert.Equal((false, 3), (boss.Statuses.IsFrozen, boss.Statuses.ChillStacks));
        Assert.Equal(0.4, boss.Statuses.PaceShare, 6);
        Pass(boss, 4.05);
        Assert.Equal((0, 1.0), (boss.Statuses.ChillStacks, boss.Statuses.PaceShare));
    }

    [Fact]
    public void Boss_TakesTheFullBurn()
    {
        var (boss, archer) = (Boss(Id(1)), Player(Id(2)));

        boss.Statuses.Burn(archer, 2, 5, 1, _published.Add);
        Pass(boss, 6);

        Assert.Equal(5, _published.OfType<CombatantDamaged>().Count());
    }

    [Fact]
    public void AFrozenEnemy_CannotAttack()
    {
        var simulation = NewSimulation();
        var foe = new Combatant(Id(1), CombatTeam.Enemies, Player(Id(9)).Stats, [Strike]);
        Assert.Null(simulation.Abilities.WhyNot(foe, Strike));

        foe.Statuses.Freeze(3, Status);

        Assert.Equal(CombatErrorCodes.Frozen, simulation.Abilities.WhyNot(foe, Strike));
    }

    [Fact]
    public void Shelter_RenewsWithWhoeverProtects_AndEnds()
    {
        var (ally, first, second) = (Player(Id(1)), Player(Id(2)), Player(Id(3)));

        ally.Statuses.Shelter(first, 4);
        Pass(ally, 2);
        ally.Statuses.Shelter(second, 4);
        Assert.Equal((4.0, second.Id), (ally.Statuses.ShelterSeconds, ally.Statuses.ShelteredBy));
        ally.Statuses.EndShelter();

        Assert.Equal((false, (Guid?)null), (ally.Statuses.IsSheltered, ally.Statuses.ShelteredBy));
    }

    [Fact]
    public void Covered_SaysTheBlowWasTakenByTheGuardian_WithoutDamage()
    {
        var (ally, foe) = (Player(Id(1)), Enemy(Id(2)));

        Damage.Covered(foe, ally, _published.Add);

        var covered = Assert.Single(_published.OfType<CombatantDamaged>());
        Assert.Equal((ally.Id, foe.Id, 0, ally.Health.Max, GuardOutcome.Covered), (covered.TargetId, covered.SourceId, covered.Amount, covered.HealthLeft, covered.Guard));
        Assert.Equal(ally.Health.Max, ally.Health.Current);
    }

    [Fact]
    public void Version_ChangesWithEveryStatusSetRenewedOrEnded_NotWithTimePassing()
    {
        var (foe, warrior) = (Enemy(Id(1)), Player(Id(2)));
        var start = foe.Statuses.Version;

        foe.Statuses.Taunt(warrior, 1, Status);
        var taunted = foe.Statuses.Version;
        Pass(foe, 0.5);
        Assert.Equal(taunted, foe.Statuses.Version);
        Pass(foe, 0.6);

        Assert.True(taunted > start);
        Assert.True(foe.Statuses.Version > taunted);
    }

    [Fact]
    public void Shown_StatusesCountDownWithoutDamage()
    {
        var (foe, archer) = (Enemy(Id(1)), Player(Id(2)));
        foe.Statuses.Burn(archer, 2, 5, 1, _published.Add);
        foe.Statuses.Shelter(archer, 4);
        var shown = Enemy(Id(1));

        shown.Statuses.Show(foe.Statuses.Snapshot());
        Pass(shown, 3);

        Assert.Equal(new StatusSnapshot(0, 5, 0, 0, 0, 0, 0, 4, archer.Id), foe.Statuses.Snapshot());
        Assert.Equal((true, 2.0, archer.Id), (shown.Statuses.IsBurning, Math.Round(shown.Statuses.BurnSeconds, 3), shown.Statuses.ShelteredBy));
        Assert.Empty(_published);
        Assert.Equal(shown.Health.Max, shown.Health.Current);
        Pass(shown, 2.1);
        Assert.False(shown.Statuses.IsAny);
    }

    [Fact]
    public void DamageNumbers_OfABurn_AndOfACoveredBlow()
    {
        var burn = new CombatantDamaged(Id(1), Id(2), 2, 20) { Burn = true };
        var covered = new CombatantDamaged(Id(3), Id(2), 0, 100) { Guard = GuardOutcome.Covered };

        Assert.Equal(new DamageNumber(DamageNumberKind.Burn, 2), DamageNumber.Of(burn, CombatTeam.Enemies));
        Assert.Equal(new DamageNumber(DamageNumberKind.Covered, 0), DamageNumber.Of(covered, CombatTeam.Players));
        Assert.False(DamageNumber.Of(covered, null).ShowsValue);
        Assert.True(DamageNumber.Of(burn, null).ShowsValue);
    }

    private static Combatant Enemy(Guid id, int maxHealth = 30, StatusResistDef? resist = null) =>
        new(id, CombatTeam.Enemies, CombatTestContent.Enemy(id, maxHealth).Stats) { StatusResist = resist ?? StatusResistDef.None };

    private static Combatant Boss(Guid id) =>
        new(id, CombatTeam.Enemies, CombatTestContent.Enemy(id, 500).Stats) { Rank = StageRank.Boss };

    private static void Pass(Combatant combatant, double seconds)
    {
        for (var left = seconds; left > 1e-9; left -= Step)
        {
            combatant.Tick(Math.Min(Step, left));
        }
    }
}
