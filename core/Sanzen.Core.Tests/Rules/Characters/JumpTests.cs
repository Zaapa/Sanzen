using System.Numerics;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.Characters;

/// <summary>SNZ-118: quanto si sale e quanto si va lontano, quando il comando vale, e che cosa si può fare in aria.</summary>
public sealed class JumpTests
{
    private static readonly MovementParameters Parameters = TestMovement.Walking(5f);
    private static readonly Vector2 Ahead = new(0f, -1f);

    private static JumpingPlayer OnTheMeadow(float frame = JumpingPlayer.Frame) => new(Parameters, _ => 0f, frame);

    private static (float Height, float Way, float Seconds) JumpOnce(JumpingPlayer player, float frame = JumpingPlayer.Frame)
    {
        var (from, floor, height, steps) = (player.Position, player.Position.Y, 0f, 0);
        player.PressJump();
        do
        {
            player.Step();
            steps++;
            height = MathF.Max(height, player.Position.Y - floor);
        }
        while (player.IsJumping && steps < 400);

        return (height, Vector2.Distance(new(from.X, from.Z), new(player.Position.X, player.Position.Z)), steps * frame);
    }

    // L'altezza non dipende dal ritmo della fisica né da come ci si muove; la distanza sì, dalla velocità.
    [Theory]
    [InlineData(1f / 30f)]
    [InlineData(1f / 60f)]
    [InlineData(1f / 144f)]
    public void AJump_IsAsHighAtEveryRate_AndGoesAsFarAsItsSpeed(float frame)
    {
        var ways = new List<float>();
        foreach (var (input, runs) in new[] { (Vector2.Zero, false), (Ahead, false), (Ahead, true) })
        {
            var player = OnTheMeadow(frame);
            (player.Input, player.HoldsRun) = (input, runs);
            player.Run(0.5f);
            var (height, way, seconds) = JumpOnce(player, frame);

            Assert.InRange(height, 1.07f, 1.101f);
            Assert.InRange(seconds, 0.76f, 0.81f);
            ways.Add(way);
        }

        Assert.Equal(0f, ways[0]);
        Assert.InRange(ways[1], 3.7f, 4.1f);
        Assert.Equal(8f / 5f, ways[2] / ways[1], 0.02f);
    }

    [Fact]
    public void HoldingTheKey_JumpsOnce_AndPressingAgainInTheAirDoesNothing()
    {
        var player = OnTheMeadow();
        player.PressJump();
        player.Run(0.3f);
        player.PressJump();
        player.Run(3f);

        Assert.Equal(1, player.Jumps);
        Assert.Equal(0f, player.Position.Y);
    }

    // Un attimo prima di toccare terra vale, molto prima no.
    [Theory]
    [InlineData(0.66f, 2)]
    [InlineData(0.6f, 1)]
    public void PressingJustBeforeTheGround_JumpsAgain(float after, int expected)
    {
        var player = OnTheMeadow();
        player.PressJump();
        player.Run(after, () => Assert.True(player.IsJumping));
        player.PressJump();
        player.Run(1.2f);

        Assert.Equal(expected, player.Jumps);
    }

    // E un attimo dopo il bordo: si sale di quanto si sarebbe saliti da lì.
    [Theory]
    [InlineData(4, 1)]
    [InlineData(12, 0)]
    public void PressingJustAfterTheEdge_StillJumps(int steps, int expected)
    {
        var player = new JumpingPlayer(Parameters, at => at.Y > 0f ? 4.5f : 0f) { Position = new(0f, 4.5f, 1f), Input = Ahead };
        while (player.Position.Y >= 4.5f)
        {
            player.Step();
        }

        player.Run((steps - 1) * JumpingPlayer.Frame);
        player.PressJump();
        var top = 0f;
        player.Run(0.5f, () => top = MathF.Max(top, player.Position.Y));

        Assert.Equal(expected, player.Jumps);
        Assert.True(top > 5.4f == (expected == 1), $"fino a {top}");
    }

    // In aria si corregge un poco: chi salta da fermo si sposta di poco, e chi corre non torna indietro né accelera.
    [Fact]
    public void InTheAir_TheWayChangesALittle()
    {
        var still = OnTheMeadow();
        still.PressJump();
        still.Step();
        still.Input = Ahead;
        still.Run(0.8f);
        Assert.InRange(-still.Position.Z, 1.2f, 2.2f);

        var runner = OnTheMeadow();
        (runner.Input, runner.HoldsRun) = (Ahead, true);
        runner.Run(0.5f);
        var (from, fastest) = (runner.Position.Z, 0f);
        runner.PressJump();
        runner.Step();
        runner.Input = -Ahead;
        runner.Run(0.7f, () => fastest = MathF.Max(fastest, runner.Speed));
        Assert.InRange(from - runner.Position.Z, 3.5f, 5f);
        Assert.True(fastest <= 8f);
    }

    [Fact]
    public void UnderACeiling_TheHeadStopsAndOneFalls()
    {
        var player = OnTheMeadow();
        player.Ceiling = 2.3f;
        var (height, _, seconds) = JumpOnce(player);

        Assert.Equal(0.5f, height, 0.001f);
        Assert.InRange(seconds, 0.3f, 0.45f);
    }

    // Da accovacciati ci si rialza e si salta; dove in piedi non ci si sta non succede niente.
    [Theory]
    [InlineData(5f, 1)]
    [InlineData(1.6f, 0)]
    public void FromACrouch_OneStandsUpFirst(float ceiling, int expected)
    {
        var player = OnTheMeadow();
        player.PressCrouch();
        player.Step();
        player.Ceiling = ceiling;
        Assert.True(player.IsLow);
        player.PressJump();
        player.Run(0.3f);

        Assert.Equal((expected, expected == 0), (player.Jumps, player.IsLow));
        player.Ceiling = 5f;
        player.Run(1f);
        Assert.Equal((expected, expected == 0), (player.Jumps, player.IsLow)); // il comando di prima non vale più
    }

    // Dalla scivolata si salta, in piedi e col tasto ancora giù; ma scivolare e saltare a turno non batte chi corre e basta, né chi corre e salta.
    [Fact]
    public void FromASlide_TheSlideEnds_AndItIsNotFasterThanRunning()
    {
        var player = OnTheMeadow();
        (player.Input, player.HoldsRun) = (Ahead, true);
        player.Run(0.5f);
        player.PressCrouch();
        player.Run(0.1f);
        Assert.True(player.IsSliding);
        player.PressJump();
        player.Step();
        Assert.True(player is { IsJumping: true, IsSliding: false, IsLow: false });
        player.Run(1f);
        Assert.False(player.IsLow);

        foreach (var slideFor in new[] { 0.05f, 0.1f, 0.16f, 0.3f, 0.6f })
        {
            var (tricky, plain) = (OnTheMeadow(), OnTheMeadow());
            foreach (var one in new[] { tricky, plain })
            {
                (one.Input, one.HoldsRun) = (Ahead, true);
                one.Run(0.5f);
                one.Position = Vector3.Zero;
            }

            var slid = 0f;
            tricky.Run(20f, () =>
            {
                tricky.HoldsCrouch = false;
                slid = tricky.IsSliding ? slid + JumpingPlayer.Frame : 0f;
                if (!tricky.IsAirborne && !tricky.IsSliding)
                {
                    tricky.PressCrouch();
                }
                else if (slid >= slideFor)
                {
                    tricky.PressJump();
                }
            });
            plain.Run(20f);
            Assert.True(tricky.Jumps > 10, $"solo {tricky.Jumps} salti");
            Assert.True(tricky.Position.Z > plain.Position.Z, $"scivolando per {slideFor} s si fanno {-tricky.Position.Z} m, correndo {-plain.Position.Z}");
        }
    }

    // Atterrando si corre ancora: nessun gradino nella velocità.
    [Fact]
    public void LandingWhileRunning_KeepsTheSpeed()
    {
        var player = OnTheMeadow();
        (player.Input, player.HoldsRun) = (Ahead, true);
        player.Run(0.5f);
        player.PressJump();
        player.Run(1.5f, () => Assert.Equal(8f, player.Speed, 0.01f));
        Assert.Equal(1, player.Jumps);
    }

    // Chi è incastrato fra due spigoli, per aria e fermo, può saltare per uscirne.
    [Fact]
    public void WhoIsStuckInTheAir_CanJump()
    {
        var jump = new Jump();
        for (var step = 0; step < 30; step++)
        {
            jump.Moved(Vector2.Zero, 0f, false, JumpingPlayer.Frame);
        }

        jump.Press(Parameters);
        Assert.True(jump.IsDue(Parameters));
    }

    // Anche a metà di un salto: se sale o scende solo a parole il salto finisce, e se ne può fare un altro.
    [Fact]
    public void AJumpThatStaysWhereItIs_Ends()
    {
        var jump = new Jump();
        jump.Start(new Vector2(0f, -8f), Parameters);
        for (var step = 0; step < 12; step++)
        {
            jump.Rise(Parameters, JumpingPlayer.Frame);
            jump.Moved(Vector2.Zero, 0f, false, JumpingPlayer.Frame);
        }

        Assert.False(jump.IsJumping);
        jump.Press(Parameters);
        Assert.True(jump.IsDue(Parameters));
    }

    // Un urto toglie ciò che andava contro il muro e lascia il resto. La spinta con cui il motore rimette fuori da uno spigolo non
    // diventa velocità: non si torna indietro e non si va più in fretta.
    [Theory]
    [InlineData(0f, 0f, 0f, 0f)] // fermo contro un muro
    [InlineData(4f, 0f, 4f, 0f)] // lungo un muro
    [InlineData(4f, 3.6f, 4f, 0f)] // lungo un muro, e spinto fuori
    [InlineData(-1.2f, 1.2f, 0f, 0f)] // spinto indietro
    [InlineData(6f, -6f, 4f, -4f)] // spinto avanti
    [InlineData(2f, -2f, 2f, -2f)] // frenato
    public void AHit_TakesSpeedAway_AndNeverGivesAny(float x, float z, float expectedX, float expectedZ)
    {
        var jump = new Jump();
        jump.Start(new Vector2(4f, -4f), Parameters);
        var rise = jump.Rise(Parameters, JumpingPlayer.Frame);
        jump.Moved(new Vector2(x, z) * JumpingPlayer.Frame, rise, false, JumpingPlayer.Frame);

        Assert.Equal(expectedX, jump.Across.X, 0.001f);
        Assert.Equal(expectedZ, jump.Across.Y, 0.001f);
    }
}
