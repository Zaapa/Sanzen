using System.Numerics;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Rules.Ai;

namespace Sanzen.Core.Tests.Rules.Ai;

// SNZ-300: il cervello chaser provocato dal balzo del protettore (docs/ABILITA_CLASSE.md §2.4). Insegue e attacca solo chi l'ha provocato, chiunque
// altro lo colpisca e anche senza vederlo; non si ritira da ferito né in svantaggio e non gira verso la schiena: mentre si ricarica gli sta davanti.
// Chi era calmo lo insegue subito, senza avvisare i vicini; finita la provocazione gli resta il rancore.
public class ChaserTauntTests
{
    private static readonly EnemyParameters Enemies = new(WalkShare: 0.5, ArriveDistance: 0.5, AlertSeconds: 1, SearchSeconds: 4, WindupSeconds: 0.5, CorpseSeconds: 2, LootSpread: 1, AttackReach: 0.9, CorpseDays: 3, FadeSeconds: 0.6, Awareness: new(AlertFill: 0.5, InvestigateFill: 0.9, ShowDistance: 20));
    private static readonly NoiseParameters Sounds = new(Step: 4, Run: 10, Dash: 9, Landing: 8, Blow: 14, Impact: 9, CrouchShare: 0.25, WallShare: 0.5);
    private static readonly EnemySenses Senses = new(SightDistance: 10, SightDegrees: 120, Hearing: 1, GiveUpDistance: 20, AlertRadius: 8, GrudgeSeconds: 6);
    private static readonly EnemyTactics Tactics = DodgeReflexTests.Tactics;
    private static readonly Guid Warrior = Guid.Parse("00000000-0000-0000-0000-000000000001");
    private static readonly Guid Archer = Guid.Parse("00000000-0000-0000-0000-000000000002");

    private readonly ChaserBrain _brain = new(Enemies, Sounds);

    [Fact]
    public void Taunted_AttacksOnlyTheWarrior_EvenWhenTheArcherHitsIt_AndChasingTheArcher()
    {
        var chasingArcher = new AiMemory(AiMode.Chase, new Vector3(0, 0, -1), Archer);
        var perception = new AiPerception([Player(Archer, new Vector3(0, 0, -2f)), Player(Warrior, new Vector3(1.2f, 0, 0))], [], 0.1) { HurtBy = Archer };

        var intent = Decide(Me(new Vector3(0, 0, -1), memory: chasingArcher, taunted: Warrior), perception);

        Assert.Equal(Warrior, intent.Attack);
        Assert.Equal(Warrior, intent.Memory.Target);
        Assert.Equal(Senses.GrudgeSeconds, intent.Memory.GrudgeSeconds);
        Assert.False(intent.RaisesAlarm);
    }

    [Fact]
    public void Taunted_KnowsWhereTheWarriorIs_WithoutSeeingHim_AndRuns()
    {
        var perception = new AiPerception([Player(Warrior, new Vector3(0, 0, 6), clear: false)], [], 0.1);

        var intent = Decide(Me(Vector3.Zero, memory: AiMemory.Start, taunted: Warrior), perception);

        Assert.Equal(AiMode.Chase, intent.Memory.Mode);
        Assert.Equal(AiPace.Run, intent.Pace);
        Assert.NotNull(intent.Destination);
        Assert.True(intent.Destination!.Value.Z > 4, $"va verso {intent.Destination}");
        Assert.False(intent.RaisesAlarm);
    }

    [Fact]
    public void Taunted_Wounded_DoesNotRetreat()
    {
        var perception = new AiPerception([Player(Warrior, Vector3.Zero)], [], 0.1);
        var at = new Vector3(0, 0, -(float)Tactics.RetreatMetres);

        var intent = Decide(Me(at, health: Tactics.RetreatHealthShare - 0.05, taunted: Warrior), perception);

        Assert.Equal(0, intent.Memory.RetreatSeconds);
        Assert.True(Vector3.Distance(intent.Destination!.Value, Vector3.Zero) < Vector3.Distance(at, Vector3.Zero), $"si allontana verso {intent.Destination}");
    }

    [Fact]
    public void Taunted_Recharging_StandsInFrontOfTheWarrior_NotAtHisBack()
    {
        var perception = new AiPerception([Player(Warrior, Vector3.Zero)], [], 0.1);

        var intent = Decide(Me(new Vector3(0, 0, 2f), ready: false, taunted: Warrior), perception);

        var to = intent.Destination!.Value;
        Assert.True(to.Z < -Tactics.RingMetres + 0.6, $"va a {to}, non davanti al guerriero (−Z)");
        Assert.Null(intent.Attack);
    }

    [Fact]
    public void NotTaunted_TheSameFoe_GoesBackToItsTactics()
    {
        var perception = new AiPerception([Player(Warrior, Vector3.Zero)], [], 0.1);

        var intent = Decide(Me(new Vector3(0, 0, 2f), ready: false, memory: new AiMemory(AiMode.Chase, Vector3.Zero, Warrior)), perception);

        Assert.True(intent.Destination!.Value.Z > 0, $"senza provocazione dovrebbe girare verso la schiena, va a {intent.Destination}");
    }

    private AiIntent Decide(EnemySelf self, AiPerception perception) => _brain.Decide(perception, self);

    private static EnemySelf Me(Vector3 at, bool ready = true, double health = 1, AiMemory? memory = null, Guid? taunted = null) =>
        new EnemySelf(at, 0f, at, [], Senses, AttackRange: 1.7, memory ?? new AiMemory(AiMode.Chase, Vector3.Zero, Warrior))
        {
            Id = Guid.Parse("00000000-0000-0000-0000-000000000011"),
            Tactics = Tactics,
            HealthShare = health,
            Chance = 0,
            IsAttackReady = ready,
            TauntedBy = taunted,
        };

    private static SensedPlayer Player(Guid id, Vector3 at, bool clear = true) => new(id, at, IsInClearView: clear, Yaw: 0f);
}
