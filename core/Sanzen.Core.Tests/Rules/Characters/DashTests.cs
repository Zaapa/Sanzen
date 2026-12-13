using System.Numerics;
using Sanzen.Core.Common;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Tests.Support;
using Xunit.Abstractions;

namespace Sanzen.Core.Tests.Rules.Characters;

/// <summary>SNZ-113: il dash.</summary>
public sealed class DashTests(ITestOutputHelper output)
{
    private const float Frame = SlidingPlayer.Frame;
    private static readonly MovementParameters Parameters = TestMovement.Walking(5f);

    // In proporzione alla corsa di chi lo fa: 4 metri a 8 m/s. Parte forte e frena soltanto, passando per tutta la strada.
    [Theory]
    [InlineData(5f, 8f)]
    [InlineData(4f, 6f)]
    [InlineData(6f, 10f)]
    public void Press_Dashes_FastFirstAndSoftAtTheEnd(float walk, float run)
    {
        var parameters = Parameters with { MoveSpeed = walk, RunSpeed = run };
        foreach (var starts in new[] { 0f, 0.5f })
        {
            var player = new SlidingPlayer(parameters) { HoldsRun = starts > 0f };
            player.Run(starts);
            var from = player.Position;
            player.PressDash();
            var speeds = new List<float>();
            do
            {
                player.Step();
                speeds.Add(player.Speed);
            }
            while (player.IsDashing && speeds.Count < 100);

            Assert.Equal(parameters.Dash.Seconds, speeds.Count * Frame, 0.001f);
            Assert.Equal(run * 0.5025f, Vector2.Distance(from, player.Position), 0.02f);
            Assert.InRange(speeds[0], run * 2.9f, run * 3.05f);
            Assert.All(speeds.Zip(speeds.Skip(1)), pair => Assert.True(pair.Second < pair.First));
            Assert.InRange(speeds[^1], run * 0.3f, run * 0.4f);
        }
    }

    // A ogni ritmo della fisica la strada è la stessa.
    [Theory]
    [InlineData(30f)]
    [InlineData(60f)]
    [InlineData(144f)]
    public void Step_AtAnyRate_TheWayIsTheSame(float rate)
    {
        var impulse = new Impulse();
        Assert.True(impulse.TryStart(ImpulseKind.Dash, Parameters.Dash, Vector2.UnitX, Parameters.Dash.StartShare * 8f));
        var way = 0f;
        while (impulse.Kind != ImpulseKind.None)
        {
            var step = impulse.Step(Parameters, 1f / rate) / rate;
            way += step;
            impulse.Moved(step, true, 1f / rate);
        }

        Assert.Equal(4.02f, way, 0.03f);
    }

    [Theory]
    [InlineData(0f, 0f, 0f, -1f)]
    [InlineData(0f, 1f, 0f, 1f)]
    [InlineData(-1f, 0f, -1f, 0f)]
    [InlineData(1f, -1f, 0.707f, -0.707f)]
    public void Press_GoesWhereThePlayerGoes_OrAheadStandingStill(float x, float y, float wayX, float wayY)
    {
        var player = new SlidingPlayer(Parameters) { Input = new Vector2(x, y) };
        player.PressDash();
        player.Step();
        var way = Vector2.Normalize(player.Position);
        Assert.Equal(wayX, way.X, 0.01f);
        Assert.Equal(wayY, way.Y, 0.01f);
    }

    [Fact]
    public void Press_Again_WaitsForTheRest_AndACommandALittleEarlyCounts()
    {
        var player = new SlidingPlayer(Parameters);
        player.PressDash();
        player.Run(0.3f);
        Assert.False(player.IsDashing);
        player.Run(0.5f, () =>
        {
            player.PressDash();
            player.Step();
            Assert.False(player.IsDashing);
        });
        player = new SlidingPlayer(Parameters);
        player.PressDash();
        player.Run(0.3f + 0.92f);
        player.PressDash();
        player.Run(0.1f);
        Assert.True(player.IsDashing);
    }

    // Da accovacciati ci si rialza, se c'è posto; se no niente, e il comando non resta lì ad aspettare.
    [Fact]
    public void Press_Crouched_RisesIfThereIsRoom()
    {
        var player = new SlidingPlayer(Parameters) { HoldsRun = false, Fits = false };
        player.PressCrouch();
        player.Run(0.2f);
        Assert.True(player.IsLow);
        player.PressDash();
        player.Run(0.3f, () => Assert.False(player.IsDashing));
        player.Fits = true;
        player.Run(0.2f, () => Assert.False(player.IsDashing));
        player.PressDash();
        player.Step();
        Assert.True(player.IsDashing);
        Assert.False(player.IsLow);
    }

    // In volo, salendo, in cima, scendendo e cadendo da un bordo: la stessa strada di sempre, e intanto la quota non cambia. Poi si cade
    // da lì, in fretta come prima di scattare; un altro scatto e un salto solo dopo aver toccato terra, e lì per mezzo secondo si va al passo.
    [Theory]
    [InlineData(0.1f, true)]
    [InlineData(0.38f, true)]
    [InlineData(0.6f, true)]
    [InlineData(0.05f, false)]
    [InlineData(0.4f, false)]
    public void Press_InTheAir_KeepsTheHeight_ThenFalls_OncePerFlight(float after, bool jumps)
    {
        var player = new JumpingPlayer(Parameters, at => jumps || at.Y > -4f ? 0f : -40f) { HoldsRun = true, Input = new(0f, -1f) };
        player.Run(0.3f);
        while (!jumps && player.IsSupported)
        {
            player.Step();
        }

        if (jumps)
        {
            player.PressJump();
            player.Step();
        }

        player.Run(after);
        var from = player.Position;
        player.PressDash();
        player.Step();
        var count = player.Jumps;
        Assert.True(player.IsDashing && player.IsAirborne);
        player.Run(0.3f - Frame, () => Assert.Equal(from.Y, player.Position.Y, 0.0001f));
        Assert.False(player.IsDashing);
        Assert.Equal(4.02f, from.Z - player.Position.Z, 0.05f);

        // Ogni passo li chiede tutti e due.
        var fell = 0f;
        for (var time = Frame; !player.IsSupported && time < 1.2f; time += Frame)
        {
            player.PressDash();
            if (time > 0.1f)
            {
                player.PressJump();
            }

            player.Step();
            Assert.True(player.IsSupported || (!player.IsDashing && player.Jumps == count), $"dopo {time} s scatta o salta ancora");
            Assert.True(player.IsSupported || MathF.Abs(player.Speed - 8f) < 0.3f, $"in aria va a {player.Speed}");
            fell = from.Y - player.Position.Y;
            Assert.True(player.IsSupported || MathF.Abs(fell - (7.5f * time * time)) < 0.15f, $"dopo {time} s è sceso di {fell}");
        }

        Assert.True(fell > 0.3f);
    }

    // Né il salto tardi dal bordo, dopo uno scatto che l'ha passato.
    [Fact]
    public void Press_OverTheEdge_LeavesNoLateJump()
    {
        for (var start = 0; start < 18; start++)
        {
            var player = new JumpingPlayer(Parameters, at => at.Y > -4f ? 0f : -40f) { Input = new(0f, -1f), Position = new(0f, 0f, -0.1f * start) };
            player.PressDash();
            player.Step();
            while (player.IsDashing)
            {
                player.Step();
            }

            var isOver = !player.IsSupported;
            player.PressJump();
            player.Run(0.1f);
            Assert.Equal(isOver ? 0 : 1, player.Jumps);
        }
    }

    // Fermato da un muro a mezz'aria, di quella velocità non resta niente.
    [Fact]
    public void Release_StoppedHalfway_DoesNotKeepTheSpeed()
    {
        var jump = new Jump();
        jump.Start(Vector2.Zero, Parameters);
        jump.Hold(Parameters);
        jump.Release(Vector2.UnitX, 20f);
        Assert.Equal(Parameters.MoveSpeed, jump.Across.Length(), 0.001f);
    }

    [Fact]
    public void Press_InTheAir_TheBreathIsShortFromTheLanding()
    {
        var player = new JumpingPlayer(Parameters, _ => 0f) { HoldsRun = true, Input = new(0f, -1f) };
        player.Run(0.5f);
        player.PressJump();
        player.Run(0.4f);
        player.PressDash();
        player.Step();
        while (!player.IsSupported)
        {
            player.Step();
        }

        player.Run(0.25f);
        player.Run(0.2f, () => Assert.Equal(5f, player.Speed, 0.01f));
        player.Run(0.4f);
        Assert.Equal(8f, player.Speed, 0.01f);
    }

    // Una scivolata finisce lì, anche dall'altra parte, e nemmeno la sua attesa conta; ma dopo un dash la scivolata aspetta.
    [Fact]
    public void Press_Sliding_InterruptsTheSlide()
    {
        var player = new SlidingPlayer(Parameters);
        player.Run(0.5f);
        player.PressCrouch();
        player.Run(0.2f);
        Assert.True(player.IsSliding);
        player.Input = new Vector2(0f, 1f);
        player.PressDash();
        player.Step();
        Assert.True(player.IsDashing);
        Assert.False(player.IsSliding);
        Assert.False(player.IsLow);
        player.HoldsCrouch = false;
        player.Input = new Vector2(0f, -1f);
        player.Run(1.1f);
        player.PressCrouch();
        player.Step();
        Assert.False(player.IsSliding);
    }

    [Fact]
    public void Dash_AgainstAWall_StopsSoon_AndLeavesNoSpeed()
    {
        var player = new SlidingPlayer(Parameters);
        player.PressDash();
        player.Run(0.05f);
        player.Free = 0f;
        player.Run(0.12f);
        Assert.False(player.IsDashing);
        player.Free = 1f;
        player.Run(0.5f, () => Assert.True(player.Speed <= 5.01f, $"va a {player.Speed}"));
    }

    // Sparito il pavimento la strada è quella di chi cammina oltre un bordo: non si interrompe e non si allunga.
    [Fact]
    public void Dash_OverAnEdge_GoesOnToItsEnd()
    {
        var player = new SlidingPlayer(Parameters);
        player.PressDash();
        player.Run(0.1f);
        player.IsSupported = false;
        player.Run(0.2f);
        Assert.False(player.IsDashing);
        Assert.Equal(4.02f, player.Position.Length(), 0.05f);
    }

    // Dash, scivolate e corsa alternate come conviene di più: in media non si va più forte di chi corre e basta.
    [Theory]
    [InlineData(4f, 6f)]
    [InlineData(5f, 8f)]
    [InlineData(6f, 10f)]
    public void DashingAsOftenAsPossible_DoesNotBeatTheRun(float walk, float run)
    {
        var parameters = Parameters with { MoveSpeed = walk, RunSpeed = run };
        foreach (var (name, slides, runs) in new[] { ("dash e corsa", false, true), ("dash e scivolate", true, true), ("dash e passo", false, false) })
        {
            var player = new SlidingPlayer(parameters) { HoldsRun = runs };
            player.Run(0.5f);
            var from = player.Position;
            var dashes = 0;
            var was = false;
            player.Run(30f, () =>
            {
                dashes += player.IsDashing && !was ? 1 : 0;
                was = player.IsDashing;
                player.PressDash();
                player.HoldsCrouch = false;
                if (slides && !player.IsDashing && !player.IsSliding)
                {
                    player.PressCrouch();
                }
            });
            var mean = Vector2.Distance(from, player.Position) / 30f;
            output.WriteLine($"corsa {run}: {name}, {dashes} dash in 30 s, in media {mean:0.00} m/s ({100f * mean / run:0.0} %)");
            Assert.InRange(dashes, 20, 24);
            Assert.True(mean <= run * 1.005f, $"{name}: {mean} m/s");
        }
    }
}
