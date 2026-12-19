using System.Numerics;
using Sanzen.Core.Rules.Combat;
using static Sanzen.Core.Tests.Rules.Combat.CombatTestContent;

namespace Sanzen.Core.Tests.Rules.Combat;

// SNZ-356: colpendo da vicino ci si volta verso il nemico vivo più vicino davanti (combat.strikeTurnArcDegrees, 140° nei parametri di prova, ±70°) entro
// combat.strikeTurnRange (3 m); senza nemici si colpisce dove si guarda. Al posto dell'aggancio della camera di SNZ-267.
public class StrikeTurnTests
{
    // Con l'angolo 0 si guarda verso −Z (MeleeArc.Forward).
    private const float Ahead = 0f;

    private static StrikeCandidate Enemy(float x, float z, bool isAlive = true, float y = 0f) => new(new Vector3(x, y, z), isAlive);

    private static float? Toward(float yaw, params StrikeCandidate[] candidates) => StrikeTurn.Toward(Content.Parameters.Combat, Vector3.Zero, yaw, candidates);

    // L'angolo che guarda dall'origine verso (x, z).
    private static float YawTo(float x, float z) => MathF.Atan2(-x, -z);

    [Fact]
    public void Toward_EnemyAside_TurnsToIt()
    {
        var yaw = Toward(Ahead, Enemy(-1.1f, -0.8f));

        Assert.NotNull(yaw);
        Assert.Equal(YawTo(-1.1f, -0.8f), yaw!.Value, 4);
    }

    [Fact]
    public void Toward_SeveralEnemiesAhead_TurnsToTheNearest()
    {
        var yaw = Toward(Ahead, Enemy(0f, -2.5f), Enemy(1f, -1f));

        Assert.Equal(YawTo(1f, -1f), yaw!.Value, 4);
    }

    [Fact]
    public void Toward_NoEnemies_StrikesWhereItLooks()
    {
        Assert.Null(Toward(Ahead));
    }

    [Theory]
    [InlineData(0f, 2f)] // alle spalle
    [InlineData(2f, 0.2f)] // di fianco, appena dietro: fuori dai 140°
    [InlineData(0f, -3.5f)] // oltre strikeTurnRange
    public void Toward_EnemyNotAheadOrTooFar_StrikesWhereItLooks(float x, float z)
    {
        Assert.Null(Toward(Ahead, Enemy(x, z)));
    }

    [Fact]
    public void Toward_DeadEnemyNearer_TurnsToTheLivingOne()
    {
        var yaw = Toward(Ahead, Enemy(0f, -1f, isAlive: false), Enemy(-1f, -2f));

        Assert.Equal(YawTo(-1f, -2f), yaw!.Value, 4);
    }

    [Fact]
    public void Toward_LowEnemy_TurnsToIt()
    {
        // La larva bassa più in basso del petto: conta dove sta sul terreno.
        var yaw = Toward(Ahead, Enemy(1f, -1f, y: -0.3f));

        Assert.Equal(YawTo(1f, -1f), yaw!.Value, 4);
    }

    [Fact]
    public void Toward_LookingElsewhere_UsesTheLook()
    {
        // Guardando verso +X (−π/2) il nemico a +X è davanti, quello a −Z è a 90°: fuori.
        var yaw = Toward(-MathF.PI / 2f, Enemy(2f, 0f), Enemy(0f, -1f));

        Assert.Equal(YawTo(2f, 0f), yaw!.Value, 4);
    }

    [Fact]
    public void Toward_EnemyRightOnTop_StrikesWhereItLooks()
    {
        Assert.Null(Toward(Ahead, Enemy(0f, 0f, y: 0.5f)));
    }
}
