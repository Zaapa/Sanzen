using System.Numerics;
using Sanzen.Core.Rules.Combat;
using static Sanzen.Core.Tests.Rules.Combat.CombatTestContent;

namespace Sanzen.Core.Tests.Rules.Combat;

// SNZ-267: tenendo premuto l'attacco di mischia ci si aggancia al nemico vivo più vicino davanti (combat.lockOnArcDegrees, 120° nei parametri di
// prova) entro combat.lockOnRange (7 m); lo si tiene finché si tiene il tasto, è vivo e sta entro combat.lockOnKeepRange (10 m), anche alle spalle.
// Sciolto perché è morto o lontano, non se ne prende un altro finché non si rilascia e si ripreme.
public class LockOnTests
{
    // Con l'angolo 0 si guarda verso −Z (MeleeArc.Forward).
    private const float Ahead = 0f;

    private static readonly Guid Near = Guid.NewGuid();
    private static readonly Guid Far = Guid.NewGuid();

    private static LockOnCandidate Enemy(Guid id, float x, float z, bool isAlive = true) => new(id, new Vector3(x, 0f, z), isAlive);

    private static LockOn Rule() => new(Content.Parameters.Combat);

    [Fact]
    public void Step_HeldWithEnemiesAhead_LocksTheNearest()
    {
        var rule = Rule();

        var target = rule.Step(isHeld: true, Vector3.Zero, Ahead, [Enemy(Far, 0f, -6f), Enemy(Near, 1f, -3f)]);

        Assert.Equal(Near, target);
        Assert.Equal(Near, rule.Target);
    }

    [Fact]
    public void Step_NotHeld_DoesNotLock()
    {
        var rule = Rule();

        Assert.Null(rule.Step(isHeld: false, Vector3.Zero, Ahead, [Enemy(Near, 0f, -3f)]));
    }

    [Theory]
    [InlineData(0f, 3f)] // alle spalle
    [InlineData(3f, 0f)] // di fianco: fuori dai 120°
    [InlineData(0f, -7.5f)] // oltre lockOnRange
    public void Step_EnemyNotAheadOrTooFar_DoesNotLock(float x, float z)
    {
        var rule = Rule();

        Assert.Null(rule.Step(isHeld: true, Vector3.Zero, Ahead, [Enemy(Near, x, z)]));
    }

    [Fact]
    public void Step_DeadEnemyAhead_IsNotChosen()
    {
        var rule = Rule();

        var target = rule.Step(isHeld: true, Vector3.Zero, Ahead, [Enemy(Near, 0f, -2f, isAlive: false), Enemy(Far, 0f, -5f)]);

        Assert.Equal(Far, target);
    }

    [Fact]
    public void Step_TheYawDecidesWhatIsAhead()
    {
        var rule = Rule();

        // Girati di mezzo giro si guarda verso +Z.
        var target = rule.Step(isHeld: true, Vector3.Zero, MathF.PI, [Enemy(Near, 0f, -2f), Enemy(Far, 0f, 4f)]);

        Assert.Equal(Far, target);
    }

    [Fact]
    public void Step_HeldWhileAnEnemyComesInRange_LocksIt()
    {
        var rule = Rule();
        rule.Step(isHeld: true, Vector3.Zero, Ahead, [Enemy(Near, 0f, -9f)]);

        var target = rule.Step(isHeld: true, Vector3.Zero, Ahead, [Enemy(Near, 0f, -6f)]);

        Assert.Equal(Near, target);
    }

    [Fact]
    public void Step_Released_Unlocks()
    {
        var rule = Rule();
        rule.Step(isHeld: true, Vector3.Zero, Ahead, [Enemy(Near, 0f, -3f)]);

        Assert.Null(rule.Step(isHeld: false, Vector3.Zero, Ahead, [Enemy(Near, 0f, -3f)]));
        Assert.Null(rule.Target);
    }

    [Fact]
    public void Step_TargetGoesBehindWithinKeepRange_StaysLocked()
    {
        var rule = Rule();
        rule.Step(isHeld: true, Vector3.Zero, Ahead, [Enemy(Near, 0f, -3f)]);

        var target = rule.Step(isHeld: true, Vector3.Zero, Ahead, [Enemy(Near, 0f, 9f), Enemy(Far, 0f, -2f)]);

        Assert.Equal(Near, target);
    }

    [Fact]
    public void Step_TargetBeyondKeepRange_UnlocksAndStaysLooseUntilPressedAgain()
    {
        var rule = Rule();
        rule.Step(isHeld: true, Vector3.Zero, Ahead, [Enemy(Near, 0f, -3f)]);

        var gone = rule.Step(isHeld: true, Vector3.Zero, Ahead, [Enemy(Near, 0f, -10.5f), Enemy(Far, 0f, -2f)]);
        var stillHeld = rule.Step(isHeld: true, Vector3.Zero, Ahead, [Enemy(Near, 0f, -10.5f), Enemy(Far, 0f, -2f)]);
        rule.Step(isHeld: false, Vector3.Zero, Ahead, [Enemy(Far, 0f, -2f)]);
        var pressedAgain = rule.Step(isHeld: true, Vector3.Zero, Ahead, [Enemy(Near, 0f, -10.5f), Enemy(Far, 0f, -2f)]);

        Assert.Null(gone);
        Assert.Null(stillHeld);
        Assert.Equal(Far, pressedAgain);
    }

    [Fact]
    public void Step_TargetDiesOrDisappears_Unlocks()
    {
        var dies = Rule();
        dies.Step(isHeld: true, Vector3.Zero, Ahead, [Enemy(Near, 0f, -3f)]);
        var gone = Rule();
        gone.Step(isHeld: true, Vector3.Zero, Ahead, [Enemy(Near, 0f, -3f)]);

        Assert.Null(dies.Step(isHeld: true, Vector3.Zero, Ahead, [Enemy(Near, 0f, -3f, isAlive: false), Enemy(Far, 0f, -4f)]));
        Assert.Null(gone.Step(isHeld: true, Vector3.Zero, Ahead, [Enemy(Far, 0f, -4f)]));
    }

    [Fact]
    public void Step_DistanceCountsTheHeight()
    {
        var rule = Rule();

        // 5 m avanti e 6 m più in alto: oltre i 7 m.
        Assert.Null(rule.Step(isHeld: true, Vector3.Zero, Ahead, [new LockOnCandidate(Near, new Vector3(0f, 6f, -5f), true)]));
    }
}
