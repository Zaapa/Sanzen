using System.Numerics;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Ai;
using Sanzen.Core.Rules.Combat;
using static Sanzen.Core.Tests.Rules.Combat.CombatTestContent;

namespace Sanzen.Core.Tests.Rules.Ai;

// SNZ-223: la schivata di un nemico. Un colpo che vede arrivare (chi lo tira gli sta nello sguardo) lo schiva con la probabilità della specie,
// all'indietro o di lato; non mentre attacca; e dopo una schivata non ne fa un'altra prima del tempo di recupero: mai di continuo.
public class DodgeReflexTests
{
    internal static readonly EnemyTactics Tactics = new(
        DodgeChance: 0.4, DodgeCooldownSeconds: 3, DodgeMetres: 2, DodgeSeconds: 0.3, DodgeBackShare: 0.5, RingMetres: 3, CircleStepDegrees: 30,
        FlankDegrees: 100, RetreatHealthShare: 0.3, RetreatChance: 1, RetreatSeconds: 5, RetreatPauseSeconds: 20, RetreatMetres: 6, CrowdMetres: 8, SpacingMetres: 1.5);

    private static readonly EnemySenses Senses = new(SightDistance: 10, SightDegrees: 120, Hearing: 1, GiveUpDistance: 20, AlertRadius: 8, GrudgeSeconds: 6);

    // Il nemico sta nell'origine e guarda verso −Z; chi colpisce gli sta davanti, a 1,5 m.
    private static readonly Vector3 Front = new(0, 0, -1.5f);

    private readonly DodgeReflex _reflex = new(Tactics);

    [Theory]
    [InlineData(0.0, 0f, 0f, 1f)] // sotto la parte all'indietro: via da chi colpisce
    [InlineData(0.49, 0f, 0f, 1f)]
    [InlineData(0.6, 1f, 0f, 0f)] // di lato, da una parte
    [InlineData(0.9, -1f, 0f, 0f)] // e dall'altra
    public void ABlowItSeesComing_WithTheRollUnderTheChance_IsDodgedBackOrSideways(double sideRoll, float x, float y, float z)
    {
        var way = _reflex.TryDodge(Senses, Vector3.Zero, 0f, Front, isBusy: false, roll: 0.39, sideRoll);

        Assert.NotNull(way);
        Assert.Equal(new Vector3(x, y, z), way.Value, new Near());
        Assert.Equal(Tactics.DodgeCooldownSeconds, _reflex.CooldownLeft);
    }

    [Fact]
    public void ABlowFromTheSide_IsDodgedAwayFromIt()
    {
        var way = _reflex.TryDodge(Senses, Vector3.Zero, 0f, new Vector3(-1, 0, -1), isBusy: false, roll: 0, sideRoll: 0);

        Assert.Equal(Vector3.Normalize(new Vector3(1, 0, 1)), way!.Value, new Near());
    }

    [Theory]
    [InlineData(0.4, false, 0f)] // il tiro non sta sotto la probabilità
    [InlineData(0.0, true, 0f)] // sta preparando il suo attacco
    [InlineData(0.0, false, 1.6f)] // alle spalle: non lo vede arrivare
    public void ABlowItDoesNotSeeOrWhileBusyOrUnlucky_IsNotDodged(double roll, bool isBusy, float behind)
    {
        var from = behind > 0 ? new Vector3(0, 0, behind) : Front;

        Assert.Null(_reflex.TryDodge(Senses, Vector3.Zero, 0f, from, isBusy, roll, 0));
        Assert.Equal(0, _reflex.CooldownLeft);
    }

    [Fact]
    public void AfterADodge_NoOtherUntilTheCooldownIsOver()
    {
        Assert.NotNull(_reflex.TryDodge(Senses, Vector3.Zero, 0f, Front, false, 0, 0));

        _reflex.Step(Tactics.DodgeCooldownSeconds - 0.1);
        Assert.Null(_reflex.TryDodge(Senses, Vector3.Zero, 0f, Front, false, 0, 0));

        _reflex.Step(0.1);
        Assert.NotNull(_reflex.TryDodge(Senses, Vector3.Zero, 0f, Front, false, 0, 0));
    }

    [Fact]
    public void ABlowOnAnEnemyThatEvades_IsDodged_AndHurtsAgainOnceTheDodgeIsOver()
    {
        var published = new List<IDomainEvent>();
        var (player, enemy) = (Player(Id(1)), Enemy(Id(2)));
        player.MoveTo("prova", Front);
        enemy.Evade = attacker => _reflex.TryDodge(Senses, enemy.Position, 0f, attacker.Position, false, 0, 0) is null ? 0 : Tactics.DodgeSeconds;

        Assert.Equal(0, Damage.Deal(player, enemy, 5, published.Add));
        Assert.Equal(enemy.Health.Max, enemy.Health.Current);
        Assert.Equal(new CombatantDodged(enemy.Id, player.Id), Assert.Single(published));

        // Mentre schiva nessun colpo lo tocca; finita la schivata, e senza il recupero, lo prendono.
        Assert.Equal(0, Damage.Deal(player, enemy, 5, published.Add));
        enemy.Tick(Tactics.DodgeSeconds + 0.01);
        Assert.Equal(5, Damage.Deal(player, enemy, 5, published.Add));
        Assert.IsType<CombatantDamaged>(published[^1]);
    }

    private sealed class Near : IEqualityComparer<Vector3>
    {
        public bool Equals(Vector3 a, Vector3 b) => Vector3.Distance(a, b) < 1e-4f;

        public int GetHashCode(Vector3 obj) => 0;
    }
}
