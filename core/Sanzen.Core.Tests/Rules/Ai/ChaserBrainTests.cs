using System.Numerics;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Rules.Ai;

namespace Sanzen.Core.Tests.Rules.Ai;

// SNZ-21: il cervello chaser. Fermo o di pattuglia; vede davanti a sé entro la sua vista, e insegue; da vicino attacca; oltre la
// distanza di rinuncia torna al suo posto. Sente i rumori, che un muro attenua: si mette in allerta girato da quella parte, va a
// vedere, cerca intorno, e poi torna; chi si mette in allerta avvisa i vicini. I sensi sono dello stadio, i tempi dei parametri.
public class ChaserBrainTests
{
    private static readonly EnemyParameters Enemies = new(WalkShare: 0.5, ArriveDistance: 0.5, AlertSeconds: 1, SearchSeconds: 4, WindupSeconds: 0.5, CorpseSeconds: 2, LootSpread: 1, AttackReach: 0.9, CorpseDays: 3, FadeSeconds: 0.6, Awareness: new(AlertFill: 0.5, InvestigateFill: 0.9, ShowDistance: 20));
    private static readonly NoiseParameters Sounds = new(Step: 4, Run: 10, Dash: 9, Landing: 8, Blow: 14, Impact: 9, CrouchShare: 0.25, WallShare: 0.5);
    private static readonly EnemySenses Senses = new(SightDistance: 10, SightDegrees: 120, Hearing: 1, GiveUpDistance: 20, AlertRadius: 8, GrudgeSeconds: 6);
    private static readonly Guid Hero = Guid.Parse("00000000-0000-0000-0000-000000000001");
    private static readonly Vector3 Home = Vector3.Zero;

    // Guarda verso −Z, come un nodo di Godot con l'imbardata 0.
    private static readonly Vector3 Ahead = new(0, 0, -1);

    private readonly ChaserBrain _brain = new(Enemies, Sounds);

    [Fact]
    public void Idle_APlayerInFrontWithinSight_IsChasedAndTheNeighboursAreWarned()
    {
        var intent = Decide(Me(), Sees(Ahead * 8));

        Assert.Equal(AiMode.Chase, intent.Memory.Mode);
        Assert.Equal(Hero, intent.Memory.Target);
        Assert.Equal(AiPace.Run, intent.Pace);
        Assert.Equal(Ahead * 8, intent.Destination);
        Assert.True(intent.RaisesAlarm);
    }

    [Theory]
    [InlineData(-11, true)] // oltre la vista
    [InlineData(5, true)] // alle spalle, fuori dallo sguardo
    [InlineData(-5, false)] // davanti, ma dietro un muro
    public void Idle_APlayerItCannotSee_IsNotChased(float z, bool clear)
    {
        var intent = Decide(Me(), new AiPerception([new SensedPlayer(Hero, new Vector3(0, 0, z), clear)], [], 0.1));

        Assert.Equal(AiMode.Idle, intent.Memory.Mode);
        Assert.Null(intent.Attack);
        Assert.False(intent.RaisesAlarm);
    }

    [Fact]
    public void Patrol_WalksToItsPointsInTurn()
    {
        Vector3[] patrol = [new(4, 0, 0), new(4, 0, 4)];

        var first = Decide(Me(patrol: patrol), Nothing());
        Assert.Equal((AiMode.Patrol, AiPace.Walk, patrol[0]), (first.Memory.Mode, first.Pace, first.Destination!.Value));

        var arrived = Decide(Me(at: patrol[0], patrol: patrol, memory: first.Memory), Nothing());
        Assert.Equal((AiMode.Patrol, 1, patrol[1]), (arrived.Memory.Mode, arrived.Memory.PatrolIndex, arrived.Destination!.Value));

        var seen = Decide(Me(at: patrol[0], patrol: patrol, memory: arrived.Memory), Sees(patrol[0] + (Ahead * 6)));
        Assert.Equal(AiMode.Chase, seen.Memory.Mode);
    }

    [Fact]
    public void Chase_WithinReachAttacksAndFacesThePlayer()
    {
        var chasing = new AiMemory(AiMode.Chase, Ahead, Hero);

        var intent = Decide(Me(memory: chasing), Sees(Ahead * 1.5f));

        Assert.Equal(Hero, intent.Attack);
        Assert.Equal(AiPace.Stand, intent.Pace);
        Assert.Equal(Ahead * 1.5f, intent.LookAt);
    }

    [Fact]
    public void Chase_KeepsFollowingBehindItsBackUpToTheGiveUpDistance_ThenReturnsHome()
    {
        var chasing = new AiMemory(AiMode.Chase, Ahead, Hero);
        var behind = new Vector3(0, 0, 15); // alle spalle e oltre la vista, ma entro la rinuncia

        var following = Decide(Me(memory: chasing), Sees(behind));
        Assert.Equal((AiMode.Chase, AiPace.Run), (following.Memory.Mode, following.Pace));

        var away = new Vector3(0, 0, -30);
        var gaveUp = Decide(Me(at: new Vector3(0, 0, -8), memory: following.Memory), Sees(away));
        Assert.Equal((AiMode.Return, AiPace.Walk, Home), (gaveUp.Memory.Mode, gaveUp.Pace, gaveUp.Destination!.Value));
        Assert.Null(gaveUp.Attack);

        var home = Decide(Me(memory: gaveUp.Memory), Nothing());
        Assert.Equal((AiMode.Idle, AiPace.Stand), (home.Memory.Mode, home.Pace));
    }

    [Fact]
    public void Chase_LosingSightSearchesAroundTheLastPointSeen_ThenReturns()
    {
        var last = Ahead * 6;
        var chasing = new AiMemory(AiMode.Chase, last, Hero);

        var lost = Decide(Me(memory: chasing), new AiPerception([new SensedPlayer(Hero, Ahead * 9, IsInClearView: false)], [], 0.1));
        Assert.Equal((AiMode.Search, last), (lost.Memory.Mode, lost.Destination!.Value));

        var looking = Decide(Me(at: last, memory: lost.Memory), Nothing(seconds: 1));
        Assert.Equal((AiMode.Search, AiPace.Stand), (looking.Memory.Mode, looking.Pace));
        Assert.NotNull(looking.LookAt);

        var later = Decide(Me(at: last, memory: looking.Memory), Nothing(seconds: 1.5));
        Assert.NotEqual(looking.LookAt, later.LookAt); // si guarda intorno

        var done = Decide(Me(at: last, memory: later.Memory), Nothing(seconds: 2));
        Assert.Equal((AiMode.Return, Home), (done.Memory.Mode, done.Destination!.Value));
    }

    [Fact]
    public void Hearing_ANoiseInRangeTurnsItTowardsItThenItGoesToSeeAndSearches()
    {
        var behind = new Vector3(0, 0, 6); // alle spalle: non si vede, si sente correre

        var alert = Decide(Me(), Hears(behind, Sounds.Run));
        Assert.Equal((AiMode.Alert, AiPace.Stand, behind), (alert.Memory.Mode, alert.Pace, alert.LookAt!.Value));
        Assert.True(alert.RaisesAlarm);

        var still = Decide(Me(memory: alert.Memory), Nothing(seconds: 0.5));
        Assert.Equal(AiMode.Alert, still.Memory.Mode);
        Assert.False(still.RaisesAlarm);

        var investigate = Decide(Me(memory: still.Memory), Nothing(seconds: 0.6));
        Assert.Equal((AiMode.Investigate, AiPace.Walk, behind), (investigate.Memory.Mode, investigate.Pace, investigate.Destination!.Value));

        var there = Decide(Me(at: behind, memory: investigate.Memory), Nothing());
        Assert.Equal(AiMode.Search, there.Memory.Mode);

        var found = Decide(Me(at: behind, yaw: MathF.PI, memory: there.Memory), Sees(behind + new Vector3(0, 0, 5)));
        Assert.Equal(AiMode.Chase, found.Memory.Mode);
    }

    [Fact]
    public void Investigate_BlockedOnTheWay_SearchesWhereItIsAfterTheSearchTime()
    {
        var far = new Vector3(0, 0, 30);
        var going = new AiMemory(AiMode.Investigate, far, Seconds: Enemies.SearchSeconds);

        var still = Decide(Me(memory: going), Nothing(seconds: Enemies.SearchSeconds - 0.5));
        Assert.Equal((AiMode.Investigate, far), (still.Memory.Mode, still.Destination!.Value));

        var stuck = Decide(Me(memory: still.Memory), Nothing(seconds: 1));
        Assert.Equal((AiMode.Search, Home), (stuck.Memory.Mode, stuck.Memory.Point));
    }

    [Theory]
    [InlineData(3.5f, false, true)] // passi vicini
    [InlineData(5f, false, false)] // passi oltre il loro raggio
    [InlineData(1.5f, true, true)] // dietro un muro, a metà raggio
    [InlineData(2.5f, true, false)] // dietro un muro, più in là
    public void Hearing_StepsAreHeardWithinTheirRadius_AndAWallHalvesIt(float distance, bool wall, bool heard)
    {
        var intent = Decide(Me(), new AiPerception([], [new HeardNoise(new Vector3(0, 0, distance), Sounds.Step, wall)], 0.1));

        Assert.Equal(heard ? AiMode.Alert : AiMode.Idle, intent.Memory.Mode);
    }

    [Fact]
    public void Hearing_ADeafStageHearsNothing()
    {
        var deaf = Me() with { Senses = Senses with { Hearing = 0 } };

        Assert.Equal(AiMode.Idle, Decide(deaf, Hears(new Vector3(0, 0, 1), Sounds.Blow)).Memory.Mode);
    }

    [Fact]
    public void Alarm_AWarnedNeighbourTurnsTowardsThePointWithoutWarningOthers()
    {
        var point = new Vector3(5, 0, 5);

        var intent = Decide(Me(), Nothing() with { Alarm = point });

        Assert.Equal((AiMode.Alert, point), (intent.Memory.Mode, intent.LookAt!.Value));
        Assert.False(intent.RaisesAlarm);
    }

    [Fact]
    public void Hurt_WhoHitsItIsChasedEvenFromBehind()
    {
        var behind = new Vector3(0, 0, 18);

        var intent = Decide(Me(), Sees(behind) with { HurtBy = Hero });

        Assert.Equal((AiMode.Chase, Hero), (intent.Memory.Mode, intent.Memory.Target));
    }

    [Fact]
    public void Hurt_FromBeyondTheGiveUpDistance_ChasesTheAttackerForTheGrudgeSeconds_ThenReturns()
    {
        var far = new Vector3(0, 0, 25); // un arciere oltre la rinuncia (20), alle spalle

        var hit = Decide(Me(), Sees(far) with { HurtBy = Hero });
        Assert.Equal((AiMode.Chase, Hero, AiPace.Run, far), (hit.Memory.Mode, hit.Memory.Target, hit.Pace, hit.Destination!.Value));
        Assert.True(hit.RaisesAlarm);

        var still = Decide(Me(memory: hit.Memory), Seen(far, Senses.GrudgeSeconds - 1));
        Assert.Equal((AiMode.Chase, AiPace.Run), (still.Memory.Mode, still.Pace));

        var hitAgain = Decide(Me(memory: still.Memory), Seen(far, 0.5) with { HurtBy = Hero });
        var longer = Decide(Me(memory: hitAgain.Memory), Seen(far, Senses.GrudgeSeconds - 1));
        Assert.Equal(AiMode.Chase, longer.Memory.Mode); // colpito di nuovo, il tempo ricomincia

        var over = Decide(Me(at: Ahead * 8, memory: longer.Memory), Seen(far, 1.5));
        Assert.Equal((AiMode.Return, AiPace.Walk, Home), (over.Memory.Mode, over.Pace, over.Destination!.Value));
    }

    [Fact]
    public void Hurt_WithoutAGrudge_FromBeyondTheGiveUpDistance_DoesNotChase()
    {
        var forgiving = Me() with { Senses = Senses with { GrudgeSeconds = 0 } };

        var intent = Decide(forgiving, Sees(new Vector3(0, 0, 25)) with { HurtBy = Hero });

        Assert.NotEqual(AiMode.Chase, intent.Memory.Mode);
        Assert.Null(intent.Attack);
    }

    [Fact]
    public void Chase_SeenFromBeyondTheGiveUpDistanceButNeverHurt_GivesUpAsBefore()
    {
        var chasing = new AiMemory(AiMode.Chase, Ahead, Hero);

        var intent = Decide(Me(at: Ahead * 8, memory: chasing), Sees(new Vector3(0, 0, 25)));

        Assert.Equal(AiMode.Return, intent.Memory.Mode);
    }

    [Theory]
    [InlineData(0f, -8f, true)] // davanti, entro la vista
    [InlineData(0f, -11f, false)] // davanti, oltre la vista
    [InlineData(0f, 5f, false)] // alle spalle
    [InlineData(8f, -4.7f, true)] // di lato, dentro i 60° di mezzo sguardo
    [InlineData(8f, -4.4f, false)] // di lato, appena fuori
    [InlineData(0f, 0f, true)] // addosso
    public void Sight_CoversWhatIsInFrontWithinTheDistanceAndTheCone(float x, float z, bool covered)
    {
        Assert.Equal(covered, Sight.Covers(Senses, Home, 0f, new Vector3(x, 0, z)));
    }

    [Fact]
    public void Return_NoticingSomeoneOnTheWayHomeChasesAgain()
    {
        var going = Decide(Me(at: Ahead * -6, yaw: 0, memory: new AiMemory(AiMode.Return)), Nothing());
        Assert.Equal((AiMode.Return, Home), (going.Memory.Mode, going.Destination!.Value));

        var again = Decide(Me(at: Ahead * -6, memory: going.Memory), Sees(Ahead * -1));
        Assert.Equal(AiMode.Chase, again.Memory.Mode);
    }

    private AiIntent Decide(EnemySelf self, AiPerception perception) => _brain.Decide(perception, self);

    private static EnemySelf Me(Vector3? at = null, float yaw = 0, Vector3[]? patrol = null, AiMemory? memory = null) =>
        new(at ?? Home, yaw, Home, patrol ?? [], Senses, AttackRange: 1.7, memory ?? AiMemory.Start);

    private static AiPerception Sees(Vector3 at) => new([new SensedPlayer(Hero, at, IsInClearView: true)], [], 0.1);

    private static AiPerception Seen(Vector3 at, double seconds) => new([new SensedPlayer(Hero, at, IsInClearView: true)], [], seconds);

    private static AiPerception Hears(Vector3 at, double radius) => new([], [new HeardNoise(at, radius, IsBehindWall: false)], 0.1);

    private static AiPerception Nothing(double seconds = 0.1) => new([], [], seconds);
}
