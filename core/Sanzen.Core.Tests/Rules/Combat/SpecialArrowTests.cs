using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Effects;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Validation;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Sim;
using Sanzen.Core.Tests.Support;
using static Sanzen.Core.Tests.Rules.Combat.CombatTestContent;

namespace Sanzen.Core.Tests.Rules.Combat;

/// <summary>
/// SNZ-301: le frecce di fuoco e di ghiaccio dell'arciere (docs/ABILITA_CLASSE.md §4-§6; la persona, 18/12: D3 un tiro solo, D4 senza stamina non
/// partono, D5 il boss). <c>test_fire</c> e <c>test_frost</c> si incoccano col comando del loro posto e partono col tiro seguente al posto di
/// <c>test_shot</c>; la ricarica e la stamina le fa il tiro. Il fuoco brucia per 5 s, un colpo al secondo da 0,4 volte il danno dell'arciere (5 al livello
/// 1: 2 a colpo); il ghiaccio colpisce per 0,8 e congela per 3 s, poi tempra. Il nemico di prova ha 30 di vita e 1 di riduzione.
/// </summary>
public sealed class SpecialArrowTests
{
    private const double Step = 1.0 / 60;

    private readonly List<IDomainEvent> _events = [];
    private readonly Simulation _simulation;
    private readonly Combatant _archer = PlayerCombatants.Create(Id(1), Archer, 1, EquipmentBonus.None, Content.Parameters);
    private readonly Combatant _goblin = Enemy(Id(2));
    private readonly ArrowNock _nock = new();

    public SpecialArrowTests()
    {
        _simulation = SimulationBuilder.CreateStandard(Content).Subscribe<CombatantDamaged>(_events.Add).Build();
    }

    // ---------------------------------------------------------------- i dati

    [Fact]
    public void Load_ReadsTheNockingArrows_TheBurnAndFreezeEffects_AndTheStandInLook()
    {
        var (fire, frost) = (Content.Abilities.Get(Fire), Content.Abilities.Get(Frost));

        Assert.True(fire.Nocks);
        Assert.True(frost.Nocks);
        Assert.False(Content.Abilities.Get(Shot).Nocks);
        Assert.Equal(new BurnEffectDef(5, 0.4, 1), fire.Effects[1]);
        Assert.Equal(new FreezeEffectDef(3), frost.Effects[1]);
        Assert.Equal("test_arrow", Content.Projectiles.Get(new ProjectileId("test_fire_arrow")).StandIn);
        Assert.Null(Content.Projectiles.Get(new ProjectileId("test_arrow")).StandIn);
        Assert.Equal([Fire, Frost], _archer.Abilities.Slotted);
    }

    [Theory]
    [InlineData("""{ "shape": "melee_arc", "range": 2, "arcDegrees": 90 }""", """{ "type": "burn", "seconds": 5, "scalePerTick": 0.4 }""", "nocks")]
    [InlineData("""{ "shape": "projectile", "projectile": "x_arrow" }""", """{ "type": "burn", "seconds": 0, "scalePerTick": 0.4 }""", "effects[0].seconds")]
    [InlineData("""{ "shape": "projectile", "projectile": "x_arrow" }""", """{ "type": "burn", "seconds": 5, "tickSeconds": 6, "scalePerTick": 0.4 }""", "effects[0].tickSeconds")]
    [InlineData("""{ "shape": "projectile", "projectile": "x_arrow" }""", """{ "type": "burn", "seconds": 5, "scalePerTick": 0 }""", "effects[0].scalePerTick")]
    [InlineData("""{ "shape": "projectile", "projectile": "x_arrow" }""", """{ "type": "freeze", "seconds": 0 }""", "effects[0].seconds")]
    public void Load_AWrongSpecialArrow_IsAnErrorNamingTheField(string targeting, string effect, string field)
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard)
            .Write("proiettili.json", """{ "entries": [ { "id": "x_arrow", "visual": "x_arrow", "minSpeed": 10, "maxSpeed": 50, "gravity": 10, "length": 1, "impact": "vanish", "flightSeconds": 8 } ] }""")
            .Write("abilita.json", $$"""{ "entries": [ { "id": "x_bad", "targeting": {{targeting}}, "cooldownSeconds": 1, "nocks": true, "effects": [ {{effect}} ] } ] }""");

        var result = ContentLoader.Load(data.Source);

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors.Cast<ContentError>(), error => error.EntryId == "x_bad" && error.Field == field);
    }

    [Fact]
    public void Load_AnEmptyStandIn_IsAnErrorNamingTheField()
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard)
            .Write("proiettili.json", """{ "entries": [ { "id": "x_arrow", "visual": "x_arrow", "standIn": " ", "minSpeed": 10, "maxSpeed": 50, "gravity": 10, "length": 1, "impact": "vanish", "flightSeconds": 8 } ] }""");

        var result = ContentLoader.Load(data.Source);

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors.Cast<ContentError>(), error => error.EntryId == "x_arrow" && error.Field == "standIn");
    }

    [Fact]
    public void TheRealData_GiveTheArcherTheFireAndFrostArrows_WithTheNumbersOfTheDesign()
    {
        var real = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData)).Value;
        var archer = real.Classes.All.Single(each => each.Parent is null && each.BasicAttack is { } attack && real.Abilities.Get(attack).Targeting.Shape == TargetShape.Projectile);
        var (fire, frost) = (real.Abilities.Get(archer.Abilities[0]), real.Abilities.Get(archer.Abilities[1]));
        var arrow = real.Projectiles.Get(real.Abilities.Get(archer.BasicAttack!.Value).Targeting.Projectile!.Value);

        Assert.True(fire.Nocks && frost.Nocks);
        Assert.Equal((8.0, 35.0), (fire.CooldownSeconds, fire.StaminaCost));
        Assert.Equal((12.0, 40.0), (frost.CooldownSeconds, frost.StaminaCost));
        Assert.Contains(new BurnEffectDef(5, 0.4, 1), fire.Effects);
        Assert.Contains(new FreezeEffectDef(3), frost.Effects);
        foreach (var special in new[] { fire, frost })
        {
            var flies = real.Projectiles.Get(special.Targeting.Projectile!.Value);
            Assert.Equal(special.Id.Value, flies.Visual);
            Assert.Equal(arrow.Visual, flies.StandIn);
            Assert.Equal(arrow with { Id = flies.Id, Visual = flies.Visual, StandIn = flies.StandIn }, flies);
        }
    }

    // ---------------------------------------------------------------- incoccare

    [Fact]
    public void Pressing_NocksTheArrow_PressingAgainPutsItBack_AndTheOtherKeySwitches()
    {
        Assert.Equal(NockPress.Nocked, _nock.Press(Fire, null));
        Assert.Equal(Fire, _nock.Nocked);
        Assert.Equal(NockPress.Nocked, _nock.Press(Frost, null));
        Assert.Equal(Frost, _nock.Nocked);
        Assert.Equal(NockPress.Unnocked, _nock.Press(Frost, null));
        Assert.Null(_nock.Nocked);
    }

    [Fact]
    public void AnArrowThatCannotGoNow_IsNotNocked_AndTheOneOnTheBowStays_D4()
    {
        _nock.Press(Fire, null);

        Assert.Equal(NockPress.Refused, _nock.Press(Frost, CombatErrorCodes.AbilityNotReady));
        Assert.Equal(Fire, _nock.Nocked);
        _archer.Stamina!.Spend(80);
        Assert.Equal(CombatErrorCodes.NotEnoughStamina, _simulation.Abilities.WhyNot(_archer, Frost));
    }

    [Fact]
    public void TheNextShot_IsTheNockedArrow_ForOneShotOnly_ThenTheBowIsNormalAgain_D3()
    {
        _nock.Press(Fire, null);

        var shot = _nock.Choose(Shot, null);
        Assert.Equal(Fire, shot);
        _nock.Shot(Shot);
        Assert.Equal(Fire, _nock.Nocked);
        _nock.Shot(shot);
        Assert.Null(_nock.Nocked);
        Assert.Equal(Shot, _nock.Choose(Shot, null));
    }

    [Fact]
    public void ANockedArrowThatCannotGoAtTheRelease_GoesBack_AndTheNormalArrowLeaves()
    {
        _nock.Press(Fire, null);

        Assert.Equal(Shot, _nock.Choose(Shot, CombatErrorCodes.NotEnoughStamina));
        Assert.Null(_nock.Nocked);
    }

    [Theory]
    [InlineData("stamina")]
    [InlineData("ko")]
    [InlineData("morto")]
    public void ANockedArrow_GoesBackWhenTheStaminaRunsOut_OrTheArcherFalls(string how)
    {
        _nock.Press(Frost, null);
        Assert.False(_nock.Keep(_archer));

        switch (how)
        {
            case "stamina":
                _archer.Stamina!.Spend(_archer.Stamina.Current);
                break;
            case "ko":
                _archer.Health.Lose(_archer.Health.Current);
                _archer.Health.Down();
                break;
            default:
                _archer.Health.Lose(_archer.Health.Current);
                break;
        }

        Assert.True(_nock.Keep(_archer));
        Assert.Null(_nock.Nocked);
        Assert.False(_nock.Keep(_archer));
    }

    [Fact]
    public void PuttingTheBowAway_PutsTheArrowBack()
    {
        _nock.Press(Fire, null);
        _nock.Drop();

        Assert.Null(_nock.Nocked);
    }

    // ---------------------------------------------------------------- il tiro e il colpo

    [Fact]
    public void TheShot_SpendsItsStaminaAndStartsItsCooldown_AndLeavesTheNormalArrowReady()
    {
        var used = _simulation.Abilities.Use(_archer, Fire, []);

        Assert.True(used.IsSuccess);
        Assert.Equal(65, _archer.Stamina!.Current);
        Assert.Equal(8, _archer.Abilities.RemainingCooldown(Fire));
        Assert.True(_archer.Abilities.IsReady(Shot));
        Assert.Equal(CombatErrorCodes.AbilityNotReady, _simulation.Abilities.WhyNot(_archer, Fire));
    }

    [Fact]
    public void TheFireArrow_HitsInFull_ThenBurnsFiveTimesForPointFourOfTheDamage()
    {
        _simulation.Abilities.Use(_archer, Fire, []);
        _simulation.Abilities.Land(_archer, Fire, _goblin);

        Assert.Equal(26, _goblin.Health.Current);
        Assert.True(_goblin.Statuses.IsBurning);
        Assert.Equal((5.0, 2), (_goblin.Statuses.BurnSeconds, _goblin.Statuses.BurnDamage));
        Pass(_goblin, 5.2);
        Assert.False(_goblin.Statuses.IsBurning);
        Assert.Equal(16, _goblin.Health.Current);
        Assert.Equal(5, _events.Count(each => each is CombatantDamaged { Burn: true, Amount: 2 } burn && burn.SourceId == _archer.Id));
    }

    [Fact]
    public void TheFrostArrow_HitsForPointEight_FreezesForThreeSeconds_ThenTheGoblinIsTempered_AndOnlySlowed()
    {
        _simulation.Abilities.Land(_archer, Frost, _goblin);

        Assert.Equal(27, _goblin.Health.Current);
        Assert.Equal((true, 3.0), (_goblin.Statuses.IsFrozen, _goblin.Statuses.FrozenSeconds));
        Pass(_goblin, 3.1);
        Assert.False(_goblin.Statuses.IsFrozen);
        Assert.True(_goblin.Statuses.IsTempered);
        _simulation.Abilities.Land(_archer, Frost, _goblin);
        Assert.False(_goblin.Statuses.IsFrozen);
        Assert.True(_goblin.Statuses.IsSlowed);
    }

    [Fact]
    public void FireAndFrost_CancelEachOther()
    {
        _simulation.Abilities.Land(_archer, Frost, _goblin);
        _simulation.Abilities.Land(_archer, Fire, _goblin);

        Assert.Equal((false, true), (_goblin.Statuses.IsFrozen, _goblin.Statuses.IsBurning));
        var other = Enemy(Id(3));
        _simulation.Abilities.Land(_archer, Fire, other);
        _simulation.Abilities.Land(_archer, Frost, other);
        Assert.Equal((true, false), (other.Statuses.IsFrozen, other.Statuses.IsBurning));
    }

    [Fact]
    public void OnABoss_TheFrostArrowChills_AndTheThirdStopsItForASecond_D5()
    {
        var boss = new Combatant(Id(3), CombatTeam.Enemies, Enemy(Id(3), 500).Stats) { Rank = StageRank.Boss };

        _simulation.Abilities.Land(_archer, Frost, boss);
        _simulation.Abilities.Land(_archer, Frost, boss);
        Assert.Equal((false, 2), (boss.Statuses.IsFrozen, boss.Statuses.ChillStacks));
        _simulation.Abilities.Land(_archer, Frost, boss);
        Assert.Equal((true, 1.0), (boss.Statuses.IsFrozen, boss.Statuses.FrozenSeconds));
    }

    [Fact]
    public void AnArrowDodged_LeavesNoStatus()
    {
        _goblin.Dodge(1);

        _simulation.Abilities.Land(_archer, Fire, _goblin);
        _simulation.Abilities.Land(_archer, Frost, _goblin);

        Assert.Equal(30, _goblin.Health.Current);
        Assert.False(_goblin.Statuses.IsAny);
    }

    [Fact]
    public void NeitherAnAllyNorAnObject_TakesTheStatus()
    {
        var friend = PlayerCombatants.Create(Id(3), Archer, 1, EquipmentBonus.None, Content.Parameters);
        var dummy = new Combatant(Id(4), CombatTeam.Objects, Enemy(Id(4)).Stats) { IsUnbreakable = true };

        foreach (var target in new[] { friend, dummy })
        {
            _simulation.Abilities.Land(_archer, Fire, target);
            _simulation.Abilities.Land(_archer, Frost, target);
            Assert.False(target.Statuses.IsAny);
        }
    }

    // ---------------------------------------------------------------- la carica sull'ospite

    [Fact]
    public void TheChargeOfAnyArrow_CountsFromTheLastShotOfAnyArrow()
    {
        _simulation.Abilities.Use(_archer, Shot, []);
        _archer.Tick(0.1);

        Assert.Equal(0.1, _simulation.Abilities.SinceShot(_archer, Fire), 6);
        Assert.Equal(0.1, _simulation.Abilities.SinceShot(_archer, Shot), 6);
        _archer.Tick(0.4);
        _simulation.Abilities.Use(_archer, Frost, []);
        _archer.Tick(0.2);
        Assert.Equal(0.2, _simulation.Abilities.SinceShot(_archer, Shot), 6);
        Assert.Equal(double.PositiveInfinity, _simulation.Abilities.SinceShot(Player(Id(5)), Strike));
    }

    private static void Pass(Combatant combatant, double seconds)
    {
        for (var left = seconds; left > 1e-9; left -= Step)
        {
            combatant.Tick(Math.Min(Step, left));
        }
    }
}
