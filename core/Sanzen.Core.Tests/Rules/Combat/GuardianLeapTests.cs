using System.Numerics;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Effects;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Validation;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Sim;
using Sanzen.Core.Tests.Support;
using static Sanzen.Core.Tests.Rules.Combat.CombatTestContent;

namespace Sanzen.Core.Tests.Rules.Combat;

/// <summary>
/// SNZ-300: il balzo del protettore (docs/ABILITA_CLASSE.md §2, D2). <c>test_leap</c> sceglie il compagno più vicino al mirino entro 12 m, atterra a
/// 1,2 m da lui dalla parte del nemico più vicino (da soli 6 m in avanti), vola 0,5 s e all'atterraggio provoca i nemici entro 8 m per 5 s e protegge
/// per 4 s: lo scudo di chi balza è alzato da solo, e i colpi diretti al compagno entro 4 m li prende lui, parati da qualunque lato e senza stamina.
/// </summary>
public sealed class GuardianLeapTests
{
    private static readonly TargetingDef Ally = Content.Abilities.Get(Leap).Targeting;

    private readonly List<IDomainEvent> _events = [];
    private readonly Simulation _simulation;
    private readonly Combatant _warrior = Player(Id(1));
    private readonly Combatant _friend = Player(Id(2));
    private readonly Combatant _goblin = Enemy(Id(3), maxHealth: 200);
    private readonly Combatant _far = Enemy(Id(4));

    public GuardianLeapTests()
    {
        _simulation = SimulationBuilder.CreateStandard(Content).Subscribe<CombatantDamaged>(_events.Add).Build();
        _warrior.MoveTo("here", Vector3.Zero);
        _friend.MoveTo("here", new Vector3(0, 0, -1.5f));
        _goblin.MoveTo("here", new Vector3(0, 0, -3f));
        _far.MoveTo("here", new Vector3(0, 0, -11f));
    }

    // ---------------------------------------------------------------- i dati

    [Fact]
    public void Load_ReadsTheAllyShape_AndTheTauntAndGuardAllyEffects()
    {
        var leap = Content.Abilities.Get(Leap);

        Assert.Equal((TargetShape.Ally, 12.0, 3.0, 1.2, 6.0, 1.0), (leap.Targeting.Shape, leap.Targeting.Range, leap.Targeting.MaxRise, leap.Targeting.LandGap, leap.Targeting.SoloMetres, leap.Targeting.ArcHeight));
        Assert.Equal(new TauntEffectDef(8, 5), leap.Effects[0]);
        Assert.Equal(new GuardAllyEffectDef(4, 4), leap.Effects[1]);
        Assert.Equal(8, leap.Reach);
        Assert.True(leap.IsPulsed);
    }

    [Theory]
    [InlineData("""{ "shape": "ally", "range": 0, "landGap": 1, "soloMetres": 1 }""", "\"durationSeconds\": 0.5, \"pulses\": [0.5]", """{ "type": "taunt", "radius": 8, "seconds": 5 }""", "targeting.range")]
    [InlineData("""{ "shape": "ally", "range": 12, "landGap": 0, "soloMetres": 6 }""", "\"durationSeconds\": 0.5, \"pulses\": [0.5]", """{ "type": "taunt", "radius": 8, "seconds": 5 }""", "targeting.landGap")]
    [InlineData("""{ "shape": "ally", "range": 12, "landGap": 1, "soloMetres": 13 }""", "\"durationSeconds\": 0.5, \"pulses\": [0.5]", """{ "type": "taunt", "radius": 8, "seconds": 5 }""", "targeting.soloMetres")]
    [InlineData("""{ "shape": "ally", "range": 12, "landGap": 1, "soloMetres": 6, "maxRise": -1 }""", "\"durationSeconds\": 0.5, \"pulses\": [0.5]", """{ "type": "taunt", "radius": 8, "seconds": 5 }""", "targeting.maxRise")]
    [InlineData("""{ "shape": "ally", "range": 12, "landGap": 1, "soloMetres": 6 }""", "\"durationSeconds\": 0.5, \"pulses\": [0.5]", """{ "type": "taunt", "radius": 0, "seconds": 5 }""", "effects[0].radius")]
    [InlineData("""{ "shape": "ally", "range": 12, "landGap": 1, "soloMetres": 6 }""", "\"durationSeconds\": 0.5, \"pulses\": [0.5]", """{ "type": "guard_ally", "seconds": 4, "keepMetres": 0 }""", "effects[0].keepMetres")]
    [InlineData("""{ "shape": "ally", "range": 12, "landGap": 1, "soloMetres": 6 }""", "\"durationSeconds\": 0", """{ "type": "taunt", "radius": 8, "seconds": 5 }""", "pulses")]
    [InlineData("""{ "shape": "self", "landGap": 1 }""", "\"durationSeconds\": 0", """{ "type": "taunt", "radius": 8, "seconds": 5 }""", "targeting")]
    public void Load_AWrongLeap_IsAnErrorNamingTheField(string targeting, string timing, string effect, string field)
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard)
            .Write("abilita.json", $$"""{ "entries": [ { "id": "x_bad", "targeting": {{targeting}}, "cooldownSeconds": 1, {{timing}}, "effects": [ {{effect}} ] } ] }""");

        var result = ContentLoader.Load(data.Source);

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors.Cast<ContentError>(), error => error.EntryId == "x_bad" && error.Field == field);
    }

    // ---------------------------------------------------------------- dove porta

    [Fact]
    public void Plan_ChoosesTheAllyNearestTheCrosshair_WithinRange_InClearView_AndNotTooHigh()
    {
        LeapAlly[] allies =
        [
            new(Id(10), new Vector3(-8, 0, -2), true),   // a sinistra, lontano dalla mira
            new(Id(11), new Vector3(1, 0, -9), true),    // quasi davanti: questo
            new(Id(12), new Vector3(0, 0, -5), false),   // davanti, ma dietro un muro
            new(Id(13), new Vector3(0, 0, -13), true),   // davanti, ma oltre 12 m
            new(Id(14), new Vector3(0.2f, 4, -4), true), // davanti, ma 4 m più in alto
        ];

        var plan = GuardianLeap.Plan(Vector3.Zero, 0f, Ally, allies, []);

        Assert.Equal(Id(11), plan.Ally);
        Assert.Equal(new Vector3(1, 0, -9), plan.AllyAt);
    }

    [Fact]
    public void Plan_LandsAtTheGap_OnTheSideOfTheFoeNearestTheAlly_OrOnTheWayIn()
    {
        LeapAlly[] ally = [new(Id(10), new Vector3(0, 1, -10), true)];

        var towardFoe = GuardianLeap.Plan(Vector3.Zero, 0f, Ally, ally, [new Vector3(5, 1, -10), new Vector3(-30, 1, -10)]);
        var noFoe = GuardianLeap.Plan(Vector3.Zero, 0f, Ally, ally, []);

        AssertNear(new Vector3(1.2f, 1, -10), towardFoe.Landing);
        AssertNear(new Vector3(0, 1, -8.8f), noFoe.Landing);
    }

    [Fact]
    public void Plan_WithoutAllies_LeapsForwardTowardTheAim_D2()
    {
        var plan = GuardianLeap.Plan(new Vector3(1, 0, 1), MathF.PI / 2, Ally, [], []);

        Assert.Null(plan.Ally);
        AssertNear(new Vector3(-5, 0, 1), plan.Landing);
    }

    [Theory]
    [InlineData(0f, 0f, -3f, true)] // a metà strada
    [InlineData(0.6f, 2f, -6f, true)] // all'arrivo, alto nell'arco e un poco di lato: il margine della rete
    [InlineData(0f, 0f, -6.8f, true)] // appena oltre, col margine
    [InlineData(6f, 0f, 0f, false)] // il client che mente: la stessa distanza, un'altra direzione
    [InlineData(0f, 0f, 6f, false)] // all'indietro
    [InlineData(0f, 0f, -12f, false)] // oltre l'arrivo: dietro il muro che l'ha fermato
    [InlineData(0f, 3f, -3f, false)] // più alto dell'arco
    [InlineData(0f, -2f, -3f, false)] // sotto il pavimento
    public void OnTheWay_AcceptsOnlyTheFlightTowardTheLandingTheHostDecided(float x, float y, float z, bool accepted) =>
        Assert.Equal(accepted, GuardianLeap.OnTheWay(Vector3.Zero, new Vector3(0, 0, -6), new Vector3(x, y, z), 1.2, 1));

    [Fact]
    public void Arrived_OnlyAtTheLanding_WithTheMargin()
    {
        Assert.True(GuardianLeap.Arrived(new Vector3(0, 0, -6), new Vector3(0.5f, 0.3f, -5.4f), 1));
        Assert.False(GuardianLeap.Arrived(new Vector3(0, 0, -6), new Vector3(0, 0, -3), 1));
    }

    [Fact]
    public void StopAtWall_LandsTheGapBeforeTheWall_OnTheSameLine_NeverBehindTheStart()
    {
        AssertNear(new Vector3(0, 0, -2.8f), GuardianLeap.StopAtWall(Vector3.Zero, new Vector3(0, 0, -6), new Vector3(0, 1, -4), Ally));
        AssertNear(new Vector3(0, 0.96f, -4.8f), GuardianLeap.StopAtWall(Vector3.Zero, new Vector3(0, 2, -10), new Vector3(0.2f, 3, -6), Ally));
        AssertNear(Vector3.Zero, GuardianLeap.StopAtWall(Vector3.Zero, new Vector3(0, 0, -6), new Vector3(0, 1, -0.5f), Ally));
    }

    [Fact]
    public void Velocity_FliesStraightAcross_AndRisesThenFalls_ArrivingAtTheLanding()
    {
        var (from, to) = (Vector3.Zero, new Vector3(0, 1, -6));
        var at = from;
        const int Steps = 50;
        var top = 0f;
        for (var step = 0; step < Steps; step++)
        {
            at += GuardianLeap.Velocity(from, to, 0.5, 1.2, (step + 0.5) * 0.5 / Steps) * (0.5f / Steps);
            top = MathF.Max(top, at.Y);
        }

        AssertNear(to, at);
        Assert.InRange(top, 1.6f, 2.3f);
    }

    // ---------------------------------------------------------------- il volo e l'atterraggio

    [Fact]
    public void Using_StartsTheFlight_WithNothingElseInTheAir_AndTheEffectsWaitForTheLanding()
    {
        var used = _simulation.Abilities.Use(_warrior, Leap, []);

        Assert.True(used.IsSuccess);
        Assert.True(_warrior.Pulses.IsLeaping);
        Assert.Equal(20, _warrior.Stamina!.Current);
        Assert.False(_goblin.Statuses.IsTaunted);
        Assert.Equal(CombatErrorCodes.Spinning, _simulation.Abilities.WhyNot(_warrior, Burst));
        _warrior.Tick(0.5);
        Assert.True(_warrior.Pulses.TryTake(out var ability, out var pulse, out var pulses));
        Assert.Equal((Leap, 0, 1), (ability, pulse, pulses));
        Assert.False(_warrior.Pulses.IsLeaping);
    }

    [Fact]
    public void TheLanding_TauntsTheFoesWithinTheRadius_AndShieldsTheNearestAlly_AndTheWarrior()
    {
        Land(Vector3.Zero, _friend, _goblin, _far);

        Assert.True(_goblin.Statuses.IsTaunted);
        Assert.Equal(_warrior.Id, _goblin.Statuses.TauntedBy);
        Assert.Equal(5, _goblin.Statuses.TauntSeconds, 3);
        Assert.False(_far.Statuses.IsTaunted);
        Assert.False(_friend.Statuses.IsTaunted);
        Assert.Equal((true, _warrior.Id), (_friend.Statuses.IsSheltered, _friend.Statuses.ShelteredBy));
        Assert.True(_warrior.IsWarding);
        Assert.False(_goblin.Statuses.IsSheltered);
    }

    [Fact]
    public void TheLanding_WithoutAlliesAround_ShieldsOnlyTheWarrior_D2()
    {
        _friend.MoveTo("here", new Vector3(0, 0, 6));

        Land(Vector3.Zero, _friend, _goblin);

        Assert.True(_goblin.Statuses.IsTaunted);
        Assert.False(_friend.Statuses.IsSheltered);
        Assert.True(_warrior.IsWarding);
    }

    [Fact]
    public void WhileWarding_TheShieldIsRaisedByItself_AndLowersWhenItEnds()
    {
        Land(Vector3.Zero, _friend);
        _warrior.HoldGuard(false);
        _warrior.Tick(0.01);

        Assert.True(_warrior.Guard!.IsRaised);
        _warrior.Tick(4);
        Assert.False(_warrior.IsWarding);
        Assert.False(_warrior.Guard.IsRaised);
    }

    // ---------------------------------------------------------------- la protezione

    [Fact]
    public void AHitOnTheShelteredAlly_FromBehind_IsTakenByTheWarrior_Reduced_AndWithoutStamina()
    {
        Land(Vector3.Zero, _friend, _goblin);
        _warrior.Tick(0.01);
        var (stamina, health, friendHealth) = (_warrior.Stamina!.Current, _warrior.Health.Current, _friend.Health.Current);
        _goblin.MoveTo("here", new Vector3(0, 0, 2)); // alle spalle del guerriero, che guarda verso −Z

        var lost = Damage.Deal(_goblin, _friend, 20, _events.Add);

        Assert.Equal(0, lost);
        Assert.Equal(friendHealth, _friend.Health.Current);
        Assert.Equal(health - 5, _warrior.Health.Current);
        Assert.Equal(stamina, _warrior.Stamina.Current);
        Assert.Contains(_events, e => e is CombatantDamaged { Guard: GuardOutcome.Covered } covered && covered.TargetId == _friend.Id);
        Assert.Contains(_events, e => e is CombatantDamaged { Amount: 5 } taken && taken.TargetId == _warrior.Id);
    }

    [Fact]
    public void TheShelter_EndsWhenTheAllyGoesBeyondTheDistance_AndTheWarriorStopsToo()
    {
        Land(Vector3.Zero, _friend, _goblin);
        _friend.MoveTo("here", new Vector3(0, 0, -5));
        _friend.Tick(0.01);

        Assert.False(_friend.Statuses.IsSheltered);
        Assert.False(_warrior.IsWarding);
        var health = _friend.Health.Current;
        Damage.Deal(_goblin, _friend, 20, _events.Add);
        Assert.True(_friend.Health.Current < health);
    }

    [Theory]
    [InlineData("attack")]
    [InlineData("dash")]
    [InlineData("down")]
    public void TheShelter_EndsWhenTheWarriorAttacks_Dashes_OrGoesDown(string how)
    {
        Land(Vector3.Zero, _friend, _goblin);
        switch (how)
        {
            case "attack":
                Assert.True(_simulation.Abilities.Use(_warrior, Strike, [_goblin]).IsSuccess);
                break;
            case "dash":
                _warrior.Dodge(0.3);
                break;
            default:
                _warrior.CanGoDown = true;
                Damage.Deal(_goblin, _warrior, 10_000, _events.Add);
                break;
        }

        _warrior.Tick(0.01);
        _friend.Tick(0.01);

        Assert.False(_warrior.IsWarding);
        Assert.False(_friend.Statuses.IsSheltered);
    }

    [Fact]
    public void AShelterFromOtherRules_WithoutTheLeapsDistance_LastsItsTime_EvenIfNobodyWards()
    {
        // La protezione di SNZ-298, messa senza il balzo: chi protegge non tiene lo scudo, ed è lontano. Non finisce prima, e non sposta i colpi.
        _friend.MoveTo("here", new Vector3(0, 0, -30));
        _friend.Statuses.Shelter(_warrior, 4);

        _friend.Tick(1);

        Assert.True(_friend.Statuses.IsSheltered);
        Assert.Equal(_warrior.Id, _friend.Statuses.ShelteredBy);
    }

    [Fact]
    public void TheTaunt_EndsWhenTheWarriorGoesDown()
    {
        Land(Vector3.Zero, _friend, _goblin);
        _warrior.CanGoDown = true;
        Damage.Deal(_goblin, _warrior, 10_000, _events.Add);

        _goblin.Tick(0.01);

        Assert.False(_goblin.Statuses.IsTaunted);
    }

    // Il balzo verso dove sta il guerriero: usato, il volo, e l'atterraggio in landing coi bersagli dati.
    private void Land(Vector3 landing, params Combatant[] around)
    {
        _warrior.Face(0f);
        Assert.True(_simulation.Abilities.Use(_warrior, Leap, []).IsSuccess);
        _warrior.Tick(0.5);
        Assert.True(_warrior.Pulses.TryTake(out var ability, out var pulse, out var pulses));
        _simulation.Abilities.Pulse(_warrior, ability, pulse, pulses, around, landing);
    }

    private static void AssertNear(Vector3 expected, Vector3 actual) =>
        Assert.True(Vector3.Distance(expected, actual) < 0.02f, $"atteso {expected}, trovato {actual}");
}
