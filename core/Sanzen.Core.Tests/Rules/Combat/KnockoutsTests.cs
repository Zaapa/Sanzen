using System.Numerics;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Sim;
using static Sanzen.Core.Tests.Rules.Combat.CombatTestContent;

namespace Sanzen.Core.Tests.Rules.Combat;

// SNZ-203: a vita zero, con un compagno in piedi, si va KO (knockout.seconds, 20 nei test) invece di morire; un compagno entro 1,5 m che tiene
// premuto per 2 secondi rialza con un quarto della vita; il tempo che finisce, un colpo da KO o nessuno più in piedi uccidono come prima (SNZ-42).
public class KnockoutsTests
{
    private readonly List<IDomainEvent> _published = [];
    private readonly Simulation _simulation;
    private readonly Combatant _hero = Player(Id(1));
    private readonly Combatant _friend = Player(Id(2));
    private readonly Combatant _enemy = Enemy(Id(3));

    public KnockoutsTests()
    {
        _simulation = SimulationBuilder.CreateStandard(Content)
            .Subscribe<PlayerDowned>(_published.Add).Subscribe<PlayerRescued>(_published.Add).Subscribe<PlayerKilled>(_published.Add).Build();
        _hero.MoveTo("campo", Vector3.Zero);
        _friend.MoveTo("campo", new Vector3(1f, 0f, 0f));
        _simulation.State.Combat.Add(_hero);
        _simulation.State.Combat.Add(_friend);
        _simulation.State.Combat.Add(_enemy);
        Tick(0.01);
    }

    private Knockouts Knockouts => _simulation.State.Knockouts;

    private static KnockoutParameters Parameters => Content.Parameters.Knockout;

    [Fact]
    public void Alone_TheLethalBlowKills_AsBefore()
    {
        _simulation.State.Combat.Remove(_friend.Id);
        Tick(0.01);

        Damage.Deal(_enemy, _hero, 1000, _simulation.Events.Publish);

        Assert.True(_hero.Health.IsDead && !_hero.Health.IsDown && !Knockouts.IsDown(_hero.Id));
        Assert.IsType<PlayerKilled>(Assert.Single(_published));
        Assert.True(_simulation.State.Deaths.IsWaiting(_hero.Id));
    }

    [Fact]
    public void WithACompanion_TheLethalBlowKnocksDown_AndTheDownedCannotFightNorDrink()
    {
        Damage.Deal(_enemy, _hero, 1000, _simulation.Events.Publish);

        Assert.True(_hero.Health.IsDown && !_hero.Health.IsDead && _hero.Health.Current == 0);
        Assert.Equal([new PlayerDowned(_hero.Id, _enemy.Id, "campo", Vector3.Zero)], _published);
        Assert.Equal(Parameters.Seconds, Knockouts.SecondsLeft(_hero.Id));
        Assert.False(_simulation.State.Deaths.IsWaiting(_hero.Id));
        Assert.Equal(CombatErrorCodes.CasterDown, _simulation.Abilities.WhyNot(_hero, Strike));
        var bag = CharacterInventory.Empty(Content.Items, Content.Parameters.Inventory);
        new ItemRules(Content.Items, Content.Parameters.Inventory, Guid.NewGuid).Add(bag, Potion, 1);
        var potions = new Potions(Content.Items, new ItemRules(Content.Items, Content.Parameters.Inventory, Guid.NewGuid), _simulation.Abilities);
        Assert.False(potions.CanDrink(_hero, bag));
        Assert.Equal(CombatErrorCodes.CasterDown, potions.Drink(_hero, bag).Errors[0].Code);
        Assert.Equal(0, _hero.Health.Restore(50));
    }

    [Fact]
    public void WhenTheTimeRunsOut_TheDownedDies_KilledByWhoKnockedHimDown()
    {
        Damage.Deal(_enemy, _hero, 1000, _simulation.Events.Publish);
        _hero.MoveTo("campo", new Vector3(0f, 0f, 2f)); // strisciando

        Tick(Parameters.Seconds - 0.5);
        Assert.True(_hero.Health.IsDown && Assert.Single(_published) is PlayerDowned);
        Tick(1);

        Assert.True(_hero.Health.IsDead && !Knockouts.IsDown(_hero.Id));
        var killed = Assert.IsType<PlayerKilled>(_published[^1]);
        Assert.Equal((_hero.Id, _enemy.Id, new Vector3(0f, 0f, 2f)), (killed.CharacterId, killed.KillerId, killed.Position));
        Assert.True(_simulation.State.Deaths.IsWaiting(_hero.Id));
    }

    // SNZ-210: due goblin colpiscono insieme chi è dall'altra parte della rete, o ne colpisce uno e il secondo colpo è già partito: il primo mette
    // KO, il secondo arriva a KO fatto. Di base i nemici lasciano stare chi è KO: il colpo non fa niente, e non muore.
    [Fact]
    public void ABlowAlreadyOnItsWay_WhenTheHeroGoesDown_DoesNotKillHim_ByDefault()
    {
        _hero.BlowDelaySeconds = 0.2;
        var second = Enemy(Id(4));
        Damage.Deal(_enemy, _hero, 1000, _simulation.Events.Publish);
        Damage.Deal(second, _hero, 4, _simulation.Events.Publish);

        Tick(0.5);

        Assert.True(_hero.Health.IsDown && !_hero.Health.IsDead && Knockouts.IsDown(_hero.Id));
        Assert.Empty(_published.OfType<PlayerKilled>());
        Assert.False(_simulation.State.Deaths.IsWaiting(_hero.Id));
    }

    [Fact]
    public void ANewBlowFromAnEnemy_OnTheDowned_DoesNothing_ByDefault()
    {
        Damage.Deal(_enemy, _hero, 1000, _simulation.Events.Publish);
        Tick(1);

        Assert.Equal(0, Damage.Deal(_enemy, _hero, 4, _simulation.Events.Publish));

        Assert.True(_hero.Health.IsDown && Knockouts.IsDown(_hero.Id));
        Assert.Empty(_published.OfType<PlayerKilled>());
    }

    [Theory]
    [InlineData("ignore", false)]
    [InlineData("engaged", true)]
    [InlineData("always", true)]
    public void TheEnemiesBlows_OnTheDowned_KillOnlyWhenTheParameterSaysSo(string enemies, bool kills)
    {
        Damage.Deal(_enemy, _hero, 1000, _simulation.Events.Publish);
        Knockouts.Allow(_simulation.State.Combat, Parameters with { Enemies = enemies });

        Damage.Deal(_enemy, _hero, 1, _simulation.Events.Publish);

        Assert.Equal(kills, _hero.Health.IsDead);
        Assert.Equal(!kills, _hero.Health.IsDown);
    }

    [Fact]
    public void AnotherBlowOnTheDowned_KillsAtOnce_WhenTheEnemiesFinishThem()
    {
        Damage.Deal(_enemy, _hero, 1000, _simulation.Events.Publish);
        Knockouts.Allow(_simulation.State.Combat, Parameters with { Enemies = KnockoutParameters.EnemiesAlways });
        _hero.Dodge(1); // da KO non si schiva

        Damage.Deal(_enemy, _hero, 1, _simulation.Events.Publish);

        Assert.True(_hero.Health.IsDead && !Knockouts.IsDown(_hero.Id) && _simulation.State.Deaths.IsWaiting(_hero.Id));
        Assert.IsType<PlayerKilled>(_published[^1]);
        Tick(Parameters.Seconds);
        Assert.Single(_published.OfType<PlayerKilled>());
    }

    [Fact]
    public void ACompanionNearbyWhoHoldsLongEnough_RaisesTheDownedWithTheShareOfHealth()
    {
        Damage.Deal(_enemy, _hero, 1000, _simulation.Events.Publish);

        Assert.Null(Knockouts.RescuerOf(_hero.Id));
        Assert.Null(Knockouts.Hold(_friend, _hero, Parameters));
        Tick(Parameters.RescueSeconds - 0.1);
        Assert.True(_hero.Health.IsDown);
        Assert.Equal(_friend.Id, Knockouts.RescuerOf(_hero.Id));
        Assert.Null(Knockouts.Hold(_friend, _hero, Parameters)); // tenere ancora non ricomincia
        Tick(0.2);

        var health = (int)Math.Round(_hero.Health.Max * Parameters.RescueHealthShare, MidpointRounding.AwayFromZero);
        Assert.True(!_hero.Health.IsDown && !_hero.Health.IsDead && _hero.Health.Current == health);
        Assert.Equal(new PlayerRescued(_hero.Id, _friend.Id, health), _published[^1]);
        Assert.False(Knockouts.IsDown(_hero.Id) || Knockouts.Rescuing(_friend.Id) is not null || Knockouts.RescuerOf(_hero.Id) is not null);
        Tick(Parameters.Seconds);
        Assert.Empty(_published.OfType<PlayerKilled>());
        Assert.True(_simulation.Abilities.WhyNot(_hero, Strike) is null);
    }

    [Fact]
    public void LettingGo_MovingAway_OrBeingHit_InterruptsTheRescue()
    {
        Damage.Deal(_enemy, _hero, 1000, _simulation.Events.Publish);

        Knockouts.Hold(_friend, _hero, Parameters);
        Tick(1.5);
        Knockouts.Release(_friend.Id);
        Knockouts.Hold(_friend, _hero, Parameters);
        Tick(1.5);
        Assert.True(_hero.Health.IsDown, "staccandosi il tempo riparte");

        _friend.MoveTo("campo", new Vector3(Parameters.RescueReach + 1f, 0f, 0f));
        Tick(1);
        Assert.Null(Knockouts.Rescuing(_friend.Id));
        _friend.MoveTo("campo", new Vector3(1f, 0f, 0f));
        Knockouts.Hold(_friend, _hero, Parameters);
        Tick(1.5);
        Damage.Deal(_enemy, _friend, 1, _simulation.Events.Publish);
        Assert.Null(Knockouts.Rescuing(_friend.Id));
        Tick(1);
        Assert.True(_hero.Health.IsDown && Knockouts.IsDown(_hero.Id), "colpito, chi rianima smette");
    }

    [Fact]
    public void NobodyRaisesHimself_TheDownedDoNotRescue_AndTheFarOrTheStandingAreNotRescued()
    {
        Assert.Equal(KnockoutErrorCodes.NotDown, Knockouts.Hold(_friend, _hero, Parameters));
        Damage.Deal(_enemy, _hero, 1000, _simulation.Events.Publish);

        Assert.Equal(KnockoutErrorCodes.Self, Knockouts.Hold(_hero, _hero, Parameters));
        Assert.Equal(KnockoutErrorCodes.RescuerHelpless, Knockouts.Hold(_hero, _friend, Parameters));
        _friend.MoveTo("altrove", new Vector3(1f, 0f, 0f));
        Assert.Equal(KnockoutErrorCodes.TooFar, Knockouts.Hold(_friend, _hero, Parameters));
        _friend.MoveTo("campo", new Vector3(Parameters.RescueReach + 0.1f, 0f, 0f));
        Assert.Equal(KnockoutErrorCodes.TooFar, Knockouts.Hold(_friend, _hero, Parameters));
        Tick(Parameters.RescueSeconds * 2);
        Assert.True(_hero.Health.IsDown);
    }

    // Se sono tutti KO o morti nessuno può più rianimare: muoiono tutti, come prima.
    [Fact]
    public void WhenNobodyIsLeftStanding_EveryoneDies()
    {
        Damage.Deal(_enemy, _hero, 1000, _simulation.Events.Publish);
        Tick(0.1);
        Assert.False(_friend.CanGoDown);

        Damage.Deal(_enemy, _friend, 1000, _simulation.Events.Publish);
        Assert.True(_friend.Health.IsDead && _hero.Health.IsDown);
        Tick(0.1);

        Assert.True(_hero.Health.IsDead && _friend.Health.IsDead);
        Assert.Equal([_friend.Id, _hero.Id], _published.OfType<PlayerKilled>().Select(kill => kill.CharacterId));
    }

    [Fact]
    public void WhoLeavesWhileDown_IsForgotten()
    {
        Damage.Deal(_enemy, _hero, 1000, _simulation.Events.Publish);
        Knockouts.Hold(_friend, _hero, Parameters);

        _simulation.State.Combat.Remove(_hero.Id);
        Knockouts.Forget(_hero.Id);
        Tick(Parameters.Seconds);

        Assert.Equal(0, Knockouts.Count);
        Assert.Null(Knockouts.Rescuing(_friend.Id));
        Assert.Empty(_published.OfType<PlayerKilled>());
    }

    [Theory]
    [InlineData("ignore", false, false, true)]
    [InlineData("ignore", true, true, false)]
    [InlineData("engaged", true, false, false)]
    [InlineData("engaged", true, true, true)]
    [InlineData("always", true, false, true)]
    public void TheEnemies_HuntTheDowned_AsTheParameterSays(string enemies, bool isDown, bool isEngaged, bool hunts) =>
        Assert.Equal(hunts, Knockouts.Hunts(enemies, isDown, isEngaged));

    // Sul client la vita la dice l'ospite, col KO; un KO con della vita non c'è.
    [Fact]
    public void TheHealthShown_CarriesTheKnockout()
    {
        _hero.Health.Show(0, isDown: true);
        Assert.True(_hero.Health.IsDown && !_hero.Health.IsDead);
        _hero.Health.Show(5, isDown: true);
        Assert.False(_hero.Health.IsDown);
        _hero.Health.Show(0);
        Assert.True(_hero.Health.IsDead);
    }

    private void Tick(double seconds) => _simulation.Tick(new SimTick(0, seconds));
}
