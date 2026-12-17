using System.Numerics;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Rules.Ai;

namespace Sanzen.Core.Tests.Rules.Ai;

// SNZ-223: il cervello chaser che combatte con le tattiche dello stadio. Col suo attacco carico va addosso al bersaglio e lo attacca; mentre si
// ricarica non sta fermo davanti a lui ma gli gira attorno, verso il fianco e la schiena; ferito, o in svantaggio, si tiene lontano e attacca solo chi
// gli arriva a tiro; e in gruppo non si ammassa sullo stesso punto: due nemici vicini si dividono attorno al bersaglio.
public class ChaserTacticsTests
{
    private static readonly EnemyParameters Enemies = new(WalkShare: 0.5, ArriveDistance: 0.5, AlertSeconds: 1, SearchSeconds: 4, WindupSeconds: 0.5, CorpseSeconds: 2, LootSpread: 1, AttackReach: 0.9, CorpseDays: 3, FadeSeconds: 0.6, Awareness: new(AlertFill: 0.5, InvestigateFill: 0.9, ShowDistance: 20));
    private static readonly NoiseParameters Sounds = new(Step: 4, Run: 10, Dash: 9, Landing: 8, Blow: 14, Impact: 9, CrouchShare: 0.25, WallShare: 0.5);
    private static readonly EnemySenses Senses = new(SightDistance: 10, SightDegrees: 120, Hearing: 1, GiveUpDistance: 20, AlertRadius: 8, GrudgeSeconds: 6);
    private static readonly EnemyTactics Tactics = DodgeReflexTests.Tactics;
    private static readonly Guid Hero = Guid.Parse("00000000-0000-0000-0000-000000000001");
    private static readonly Guid Other = Guid.Parse("00000000-0000-0000-0000-000000000002");
    private static readonly Guid First = Guid.Parse("00000000-0000-0000-0000-000000000011");
    private static readonly Guid Second = Guid.Parse("00000000-0000-0000-0000-000000000012");

    // Il bersaglio sta nell'origine e guarda verso −Z (imbardata 0): davanti a lui è −Z, alle sue spalle +Z.
    private static readonly AiMemory Chasing = new(AiMode.Chase, Vector3.Zero, Hero);

    private readonly ChaserBrain _brain = new(Enemies, Sounds);

    [Fact]
    public void Ready_WithinReach_Attacks()
    {
        var intent = Decide(Me(new Vector3(0, 0, -1.5f)), Sees());

        Assert.Equal(Hero, intent.Attack);
        Assert.Equal(AiPace.Stand, intent.Pace);
    }

    [Fact]
    public void Recharging_DoesNotStandInFrontButCirclesTheTarget_FacingIt()
    {
        var intent = Decide(Me(new Vector3(0, 0, -1.5f), ready: false), Sees());

        Assert.Null(intent.Attack);
        Assert.NotEqual(AiPace.Stand, intent.Pace);
        Assert.Equal(Vector3.Zero, intent.LookAt);
        Assert.InRange(Flat(intent.Destination!.Value), Tactics.RingMetres - 0.01, Tactics.RingMetres + 0.01);
        Assert.InRange(Degrees(intent.Destination.Value), Tactics.CircleStepDegrees - 0.5, Tactics.CircleStepDegrees + 0.5);
        Assert.NotEqual(0, intent.Memory.Orbit);
    }

    [Theory]
    [InlineData(-1f)]
    [InlineData(1f)]
    public void Recharging_CirclesTowardsTheFlankAndTheBack(float side)
    {
        var at = new Vector3(side, 0, -2.8f);

        var intent = Decide(Me(at, ready: false), Sees());

        Assert.True(Degrees(intent.Destination!.Value) > Degrees(at) + 1, $"da {Degrees(at):0}° dalla faccia va a {Degrees(intent.Destination.Value):0}°");
        Assert.Equal(MathF.Sign(at.X), MathF.Sign(intent.Destination.Value.X));
    }

    [Fact]
    public void Recharging_AtTheBackOfTheTarget_HoldsThere()
    {
        var at = new Vector3(0.3f, 0, (float)Tactics.RingMetres);

        var intent = Decide(Me(at, ready: false), Sees());

        Assert.True(Degrees(intent.Destination!.Value) >= Tactics.FlankDegrees, $"lascia la schiena: {Degrees(intent.Destination.Value):0}°");
        Assert.True(Vector3.Distance(intent.Destination.Value, at) < 0.5f, $"da {at} va a {intent.Destination}");
        Assert.Equal(Vector3.Zero, intent.LookAt);
    }

    [Fact]
    public void Wounded_KeepsAwayAtTheRetreatDistance_AndAttacksOnlyWhoComesWithinReach()
    {
        var away = Decide(Me(new Vector3(0, 0, -2.5f), health: Tactics.RetreatHealthShare - 0.05), Sees());

        Assert.Null(away.Attack);
        Assert.Equal(AiPace.Run, away.Pace);
        Assert.InRange(Flat(away.Destination!.Value), Tactics.RetreatMetres - 0.01, Tactics.RetreatMetres + 0.01);
        Assert.Equal(Vector3.Zero, away.LookAt);

        var close = Decide(Me(new Vector3(0, 0, -1.5f), health: Tactics.RetreatHealthShare - 0.05), Sees());
        Assert.Equal(Hero, close.Attack);
    }

    // SNZ-239: la ritirata del ferito è breve: finito il tempo torna a farsi avanti, e per un po' non sceglie di nuovo.
    [Fact]
    public void Wounded_RetreatsOnlyForAWhile_ThenComesBackToAttack()
    {
        var hurt = Tactics.RetreatHealthShare - 0.05;
        var at = new Vector3(0, 0, -(float)Tactics.RetreatMetres);
        var intent = Decide(Me(at, health: hurt), Sees());
        Assert.Equal(Tactics.RetreatSeconds, intent.Memory.RetreatSeconds, 3);

        var memory = intent.Memory;
        var steps = 0;
        while (memory.RetreatSeconds > 0 && steps++ < 1000)
        {
            memory = Decide(Me(at, health: hurt, memory: memory), Sees()).Memory;
        }

        Assert.InRange(steps * 0.1, Tactics.RetreatSeconds - 0.3, Tactics.RetreatSeconds + 0.3);
        var back = Decide(Me(at, health: hurt, memory: memory), Sees());
        Assert.Equal(AiPace.Run, back.Pace);
        Assert.True(Flat(back.Destination!.Value) < 2, $"va verso di lui: {back.Destination}");
        Assert.Equal(0, back.Memory.RetreatSeconds);
        Assert.True(back.Memory.PauseSeconds > 0);
    }

    [Fact]
    public void Wounded_WhoRollsHigh_DoesNotRetreatAtAll_AndWaitsBeforeRolling()
    {
        var hurt = Tactics.RetreatHealthShare - 0.05;
        var at = new Vector3(0, 0, -(float)Tactics.RetreatMetres);

        var lucky = Decide(Me(at, health: hurt, chance: 0.99 * Tactics.RetreatChance + 0.01), Sees());

        Assert.Equal(0, lucky.Memory.RetreatSeconds);
        Assert.True(lucky.Memory.PauseSeconds > 0);
        Assert.True(Flat(lucky.Destination!.Value) < 2);
        Assert.Equal(0, Decide(Me(at, health: hurt, memory: lucky.Memory), Sees()).Memory.RetreatSeconds);
    }

    [Fact]
    public void Wounded_ReachedByTheTarget_StopsRetreatingAndAttacks()
    {
        var hurt = Tactics.RetreatHealthShare - 0.05;
        var memory = Chasing with { RetreatSeconds = 4 };

        var reached = Decide(Me(new Vector3(0, 0, -1.5f), health: hurt, memory: memory), Sees());

        Assert.Equal(Hero, reached.Attack);
        Assert.Equal(0, reached.Memory.RetreatSeconds);
        Assert.True(reached.Memory.PauseSeconds > 0);
    }

    [Fact]
    public void Outnumbered_KeepsAway_ButNotWithAnAllyAtItsSide()
    {
        var at = new Vector3(0, 0, -2.5f);
        var two = new AiPerception([Player(Hero, Vector3.Zero), Player(Other, new Vector3(2, 0, 0))], [], 0.1);

        var alone = Decide(Me(at), two);
        Assert.InRange(Flat(alone.Destination!.Value), Tactics.RetreatMetres - 0.01, Tactics.RetreatMetres + 0.01);
        Assert.Null(alone.Attack);

        var helped = Decide(Me(at), two with { Allies = [new SensedAlly(Second, new Vector3(-3, 0, -2))] });
        Assert.Equal(AiPace.Run, helped.Pace);
        Assert.Equal(Vector3.Zero, helped.Destination!.Value, new Near(0.3f));
    }

    [Fact]
    public void Ready_ButOutOfReach_RunsInKeepingClearOfAnAlly()
    {
        var intent = Decide(Me(new Vector3(0, 0, -4)), Sees() with { Allies = [new SensedAlly(Second, new Vector3(0.6f, 0, -3.6f))] });

        Assert.Equal(AiPace.Run, intent.Pace);
        Assert.True(intent.Destination!.Value.X < -0.1f, $"va addosso all'altro: {intent.Destination}");
    }

    [Theory]
    [InlineData(0f, -2.5f, 0.6f, -2.5f)] // affiancati davanti al bersaglio
    [InlineData(0f, -2.5f, 0f, -3.3f)] // uno dietro l'altro, sulla stessa linea
    [InlineData(-2.5f, -0.3f, -2.5f, 0.3f)] // tutti e due dallo stesso fianco
    public void TwoEnemiesTogether_SplitAroundTheTarget(float x1, float z1, float x2, float z2)
    {
        var (a, b) = (new Vector3(x1, 0, z1), new Vector3(x2, 0, z2));
        var (memoryA, memoryB) = (Chasing, Chasing);
        for (var step = 0; step < 60; step++)
        {
            var intentA = Decide(Me(a, ready: false, memory: memoryA, id: First), Sees() with { Allies = [new SensedAlly(Second, b)] });
            var intentB = Decide(Me(b, ready: false, memory: memoryB, id: Second), Sees() with { Allies = [new SensedAlly(First, a)] });
            (memoryA, memoryB) = (intentA.Memory, intentB.Memory);
            (a, b) = (Toward(a, intentA.Destination), Toward(b, intentB.Destination));
        }

        var apart = Math.Abs(Wrapped(Bearing(a) - Bearing(b)));
        Assert.True(apart >= 90, $"restano insieme: a {a} e {b}, {apart:0}° l'uno dall'altro attorno al bersaglio");
        Assert.True(Vector3.Distance(a, b) >= Tactics.SpacingMetres, $"troppo vicini: {Vector3.Distance(a, b):0.00} m");
    }

    private AiIntent Decide(EnemySelf self, AiPerception perception) => _brain.Decide(perception, self);

    private static EnemySelf Me(Vector3 at, bool ready = true, double health = 1, AiMemory? memory = null, Guid? id = null, double chance = 0) =>
        new EnemySelf(at, YawOf(-at), at, [], Senses, AttackRange: 1.7, memory ?? Chasing)
        {
            Id = id ?? First,
            Tactics = Tactics,
            HealthShare = health,
            Chance = chance,
            IsAttackReady = ready,
        };

    private static AiPerception Sees() => new([Player(Hero, Vector3.Zero)], [], 0.1);

    private static SensedPlayer Player(Guid id, Vector3 at) => new(id, at, IsInClearView: true, Yaw: 0f);

    // Un passo di 0,2 m verso la meta.
    private static Vector3 Toward(Vector3 from, Vector3? to)
    {
        if (to is not { } goal || Vector3.Distance(from, goal) < 1e-4f)
        {
            return from;
        }

        var way = goal - from;
        return way.Length() <= 0.2f ? goal : from + (Vector3.Normalize(way) * 0.2f);
    }

    private static double Flat(Vector3 at) => new Vector2(at.X, at.Z).Length();

    // Quanti gradi dalla faccia del bersaglio: 0 davanti, 90 di fianco, 180 alle spalle.
    private static double Degrees(Vector3 at) => Math.Abs(Wrapped(Bearing(at)));

    private static double Bearing(Vector3 at) => YawOf(at) * 180 / Math.PI;

    private static float YawOf(Vector3 way) => MathF.Atan2(-way.X, -way.Z);

    private static double Wrapped(double degrees) => ((((degrees + 180) % 360) + 360) % 360) - 180;

    private sealed class Near(float within) : IEqualityComparer<Vector3>
    {
        public bool Equals(Vector3 a, Vector3 b) => Vector3.Distance(a, b) < within;

        public int GetHashCode(Vector3 obj) => 0;
    }
}
