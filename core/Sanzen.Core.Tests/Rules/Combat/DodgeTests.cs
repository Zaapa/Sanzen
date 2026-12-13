using Sanzen.Core.Events;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Sim;
using static Sanzen.Core.Tests.Rules.Combat.CombatTestContent;

namespace Sanzen.Core.Tests.Rules.Combat;

/// <summary>SNZ-113: all'inizio del dash i colpi non fanno danno; su chi è collegato si decidono quando li ha visti.</summary>
public sealed class DodgeTests
{
    private readonly List<IDomainEvent> _published = [];
    private readonly Simulation _simulation = NewSimulation();
    private readonly Combatant _player = Player(Id(1));
    private readonly Combatant _enemy = Enemy(Id(2));
    private long _tick;

    public DodgeTests()
    {
        _simulation.State.Combat.Add(_player);
        _simulation.State.Combat.Add(_enemy);
    }

    private int Lost => _player.Health.Max - _player.Health.Current;

    [Fact]
    public void ABlow_AtTheStartOfADash_IsDodged_AndLaterItHurts()
    {
        _player.Dodge(0.15);
        Pass(0.14);
        Assert.Equal(0, Damage.Deal(_enemy, _player, 10, _published.Add));
        Assert.Equal(0, Lost);
        Assert.Equal(new CombatantDodged(_player.Id, _enemy.Id), Assert.Single(_published));

        Pass(0.02);
        Assert.Equal(10, Damage.Deal(_enemy, _player, 10, _published.Add));
        Assert.Equal(10, Lost);
        Assert.IsType<CombatantDamaged>(_published[^1]);
    }

    // Di un giocatore contro un nemico che schivasse, o di un compagno: la regola è di chi è colpito.
    [Fact]
    public void Anyone_CanDodge_AndOnlyTheOneWhoDoes()
    {
        _enemy.Dodge(0.15);
        Assert.Equal(0, Damage.Deal(_player, _enemy, 5, _published.Add));
        Assert.Equal(5, Damage.Deal(_enemy, _player, 5, _published.Add));
    }

    // Il colpo parte adesso, lui lo vede fra un poco: se scatta quando lo vede, schiva come chi ospita.
    [Theory]
    [InlineData(0.17, false)]
    [InlineData(0.13, true)]
    [InlineData(0.03, true)]
    [InlineData(-0.03, false)]
    [InlineData(0.25, false)]
    public void ABlowOnARemotePlayer_IsDecidedWhenHeSeesIt(double before, bool isDodged)
    {
        const double delay = 0.2;
        _player.BlowDelaySeconds = delay;
        // Il dash arriva all'ospite tanto prima dell'istante in cui il colpo si decide: non conta quando il colpo è partito.
        Run(1, 0.3 + delay - before, 0.3);
        Assert.Equal(isDodged ? 0 : 10, Lost);
        Assert.Single(_published);
    }

    [Fact]
    public void PendingBlows_ArriveInOrder_AndStopAtDeath()
    {
        _player.BlowDelaySeconds = 0.2;
        Damage.Deal(_enemy, _player, 1000, _published.Add);
        Pass(0.1);
        Damage.Deal(_enemy, _player, 10, _published.Add);
        Assert.Empty(_published);
        Pass(0.11);
        Assert.True(_player.Health.IsDead);
        var told = _published.Count;
        Pass(0.5);
        Assert.Equal(told, _published.Count);
    }

    [Fact]
    public void ABlow_OnTheProtected_IsNotDodgedNorPending()
    {
        _player.BlowDelaySeconds = 0.2;
        _player.Protect(3);
        Damage.Deal(_enemy, _player, 10, _published.Add);
        Pass(1);
        Assert.Empty(_published);
        Assert.Equal(0, Lost);
    }

    private void Run(double seconds, double dashAt, double blowAt)
    {
        var (dashed, struck) = (false, false);
        for (var time = 0.0; time < seconds; time += 0.01)
        {
            if (!dashed && time >= dashAt - 1e-9)
            {
                _player.Dodge(0.15);
                dashed = true;
            }

            if (!struck && time >= blowAt - 1e-9)
            {
                Damage.Deal(_enemy, _player, 10, _published.Add);
                struck = true;
            }

            Pass(0.01);
        }
    }

    private void Pass(double seconds) => _simulation.Tick(new SimTick(++_tick, seconds));
}
