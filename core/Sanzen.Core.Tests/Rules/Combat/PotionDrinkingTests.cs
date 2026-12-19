using Sanzen.Core.Events;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Sim;
using static Sanzen.Core.Tests.Rules.Combat.CombatTestContent;

namespace Sanzen.Core.Tests.Rules.Combat;

// SNZ-383: la pozione si beve in un tempo (drinkSeconds), intanto non si attacca, e la cura arriva poi un po' per volta (potionHealSeconds, un pezzo
// ogni potionHealTickSeconds), in tutto quella della pozione. Un colpo non interrompe né il bere né la cura. Parametri di TestParameters: bere 1 s,
// cura in 4 s, un pezzo ogni 0,5 s; la pozione di prova cura 30.
public class PotionDrinkingTests
{
    private readonly CharacterInventory _inventory = new(4, 1, _ => Sanzen.Core.Common.CellSize.One);
    private readonly ItemRules _rules;
    private readonly Simulation _simulation;
    private readonly Potions _potions;
    private readonly Combatant _player = Player(Id(1));
    private readonly List<CombatantHealed> _published = [];

    public PotionDrinkingTests()
    {
        _simulation = SimulationBuilder.CreateStandard(Content).Subscribe<CombatantHealed>(_published.Add).Build();
        var next = 100;
        _rules = new ItemRules(Content.Items, Content.Parameters.Inventory, () => Id(++next));
        _potions = new Potions(Content.Items, _rules, _simulation.Abilities, Content.Parameters.Combat);
        Damage.Deal(Enemy(Id(2)), _player, 60, _ => { });
        _rules.Add(_inventory, Potion, 2);
    }

    private int Hurt => _player.Health.Max - 60;

    [Fact]
    public void Drink_LeavesHealthAsItIs_ThenItRisesLittleByLittle_UpToTheWholePotion()
    {
        var drunk = _potions.Drink(_player, _inventory);

        Assert.True(drunk.IsSuccess);
        Assert.Equal(Hurt, _player.Health.Current); // subito dopo l'uso, la vita non cambia
        Assert.Equal(1, _potions.Count(_inventory)); // la pozione è tolta subito
        Assert.True(_player.Statuses.IsDrinking);
        Assert.Equal(30, _player.Mending.Pending);

        Pass(_player, 1.0); // il bere
        Assert.Equal(Hurt, _player.Health.Current);
        Assert.False(_player.Statuses.IsDrinking);

        var seen = new List<int>();
        for (var step = 0; step < 8; step++)
        {
            Pass(_player, 0.5);
            seen.Add(_player.Health.Current);
        }

        Assert.Equal(Hurt + 30, seen[^1]); // in tutto, la cura della pozione
        Assert.True(seen.Zip(seen.Skip(1)).All(pair => pair.Second > pair.First), $"la vita sale a ogni passo: {string.Join(", ", seen)}");
        Assert.True(seen[3] > Hurt && seen[3] < Hurt + 30);
        Assert.False(_player.Mending.IsMending);
        Assert.Equal(8, _published.Count());
        Assert.Equal(30, _published.Sum(healed => healed.Amount));
    }

    [Fact]
    public void WhileDrinking_NoAttack_AndNoSecondPotion_ThenBothComeBack()
    {
        Assert.True(_potions.Drink(_player, _inventory).IsSuccess);

        Assert.Equal(CombatErrorCodes.Drinking, _simulation.Abilities.WhyNot(_player, Strike));
        Assert.False(_potions.CanDrink(_player, _inventory));
        var again = _potions.Drink(_player, _inventory);
        Assert.False(again.IsSuccess);
        Assert.Equal(CombatErrorCodes.Drinking, again.Errors[0].Code);
        Assert.Equal(1, _potions.Count(_inventory));

        Pass(_player, 1.0);
        Assert.Null(_simulation.Abilities.WhyNot(_player, Strike));
        Assert.True(_potions.CanDrink(_player, _inventory));
    }

    [Fact]
    public void AHitWhileDrinking_DoesNotStopIt_AndThePotionIsNotLost()
    {
        Assert.True(_potions.Drink(_player, _inventory).IsSuccess);
        Pass(_player, 0.5);

        Damage.Deal(Enemy(Id(3)), _player, 10, _ => { });
        Assert.True(_player.Statuses.IsDrinking);

        Pass(_player, 0.5 + 4.0);
        Assert.Equal(Hurt - 10 + 30, _player.Health.Current);
    }

    [Fact]
    public void Knockout_EndsTheDrinkAndTheHealStillToCome()
    {
        Assert.True(_potions.Drink(_player, _inventory).IsSuccess);
        _player.Health.Show(0, isDown: true);
        Pass(_player, 0.1);

        Assert.False(_player.Statuses.IsDrinking);
        Assert.False(_player.Mending.IsMending);
    }

    [Fact]
    public void TheDrinkTravelsWithTheStatuses_AndWhoWatchesSeesItGoDown()
    {
        Assert.True(_potions.Drink(_player, _inventory).IsSuccess);

        var shown = _player.Statuses.Snapshot();
        Assert.Equal(1.0, shown.Drinking);
        var update = StatusUpdate.FromBytes(new StatusUpdate(_player.Id, 0, 0, 0, 0, 0, 0, 0, 0, null, shown.Drinking).ToBytes());
        Assert.Equal(1.0, update?.Drinking);

        var watched = new CombatStatuses();
        watched.Show(shown);
        Assert.True(watched.IsDrinking);
        watched.Tick(1.0);
        Assert.False(watched.IsDrinking);
    }

    [Fact]
    public void Share_SplitsTheWholeHeal()
    {
        var ticks = PotionMending.TicksOf(4, 0.5);

        Assert.Equal(8, ticks);
        Assert.Equal(30, Enumerable.Range(1, ticks).Sum(tick => PotionMending.Share(30, ticks, tick)));
        Assert.All(Enumerable.Range(1, ticks), tick => Assert.InRange(PotionMending.Share(30, ticks, tick), 3, 4));
    }

    // A passi di un fotogramma, come il gioco.
    private static void Pass(Combatant combatant, double seconds)
    {
        const double step = 1.0 / 60;
        for (var left = seconds; left > 1e-9; left -= step)
        {
            combatant.Tick(Math.Min(step, left));
        }
    }
}
