using System.Numerics;
using Sanzen.Core.Common;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.Characters;

/// <summary>SNZ-119: la scivolata di chi corre.</summary>
public sealed class SlideTests
{
    private const float Frame = SlidingPlayer.Frame;
    private const float Crouch = 2.5f;
    private static readonly MovementParameters Parameters = TestMovement.Walking(5f);

    [Theory]
    [InlineData(5f, 8f)]
    [InlineData(4f, 6f)]
    [InlineData(6f, 11f)]
    public void Press_Running_SlidesFromTheRunToSlow_ForTheWholeTime(float walk, float run)
    {
        var parameters = Parameters with { MoveSpeed = walk, RunSpeed = run };
        var player = new SlidingPlayer(parameters);
        player.Run(1f);
        var from = player.Position;
        player.PressCrouch();
        var speeds = new List<float> { run };
        var steps = 0;
        do
        {
            player.Step();
            speeds.Add(player.Speed);
            steps++;
            Assert.True(player.IsLow);
        }
        while (player.IsSliding && steps < 200);

        Assert.Equal(parameters.Slide.Seconds, steps * Frame, 0.02f);
        Assert.InRange(speeds.Max(), run * 1.0f, run * 1.1f);
        Assert.Equal(run * parameters.Slide.EndShare, speeds[^1], 0.1f);
        Assert.Equal(parameters.Slide.Distance(0f, 1f) * run, Vector2.Distance(from, player.Position), 0.1f);
        Assert.All(speeds.Zip(speeds.Skip(1)), pair => Assert.InRange(MathF.Abs(pair.Second - pair.First), 0f, 0.28f)); // mai uno scatto
        var peak = speeds.IndexOf(speeds.Max());
        Assert.All(speeds.Skip(peak).Zip(speeds.Skip(peak + 1)), pair => Assert.True(pair.Second <= pair.First));
    }

    // Il colpo e il comando nello stesso passo: vale il colpo, e non si scivola.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Press_InTheSameStepAsAStrike_DoesNotSlide(bool strikesFirst)
    {
        var player = new SlidingPlayer(Parameters);
        player.Run(1f);
        Action[] commands = strikesFirst ? [player.Strike, player.PressCrouch] : [player.PressCrouch, player.Strike];
        Assert.All(commands, command => command());
        player.Run(0.4f, () => Assert.False(player.IsSliding));
    }

    // Anche col fotogramma più lungo o più corto la strada è quella.
    [Fact]
    public void Step_AtAnyRate_GoesAsFar()
    {
        var ways = new[] { 1f / 30f, 1f / 60f, 1f / 144f }.Select(frame =>
        {
            var impulse = new Impulse();
            Assert.True(impulse.TryStart(ImpulseKind.Slide, Parameters.Slide, Vector2.UnitX, 100f));
            var way = 0f;
            for (var step = 0; step < 1000 && impulse.Kind != ImpulseKind.None; step++)
            {
                way += impulse.Step(Parameters, frame) * frame;
                impulse.Moved(1f, true, frame);
            }

            return way;
        }).ToArray();
        Assert.All(ways, way => Assert.Equal(Parameters.Slide.Distance(0f, 1f) * Parameters.RunSpeed, way, 0.001f));
    }

    [Theory]
    [InlineData(false, true)] // camminando
    [InlineData(true, false)] // da fermi
    public void Press_NotRunning_LowersAndRaises(bool walks, bool holdsRun)
    {
        var player = new SlidingPlayer(Parameters) { HoldsRun = holdsRun && !walks, Input = walks ? new Vector2(0f, -1f) : Vector2.Zero };
        player.Run(0.5f);
        player.PressCrouch();
        player.HoldsCrouch = false;
        player.Run(0.5f, () => Assert.False(player.IsSliding));
        Assert.True(player.IsLow);
        player.PressCrouch();
        player.Step();
        Assert.False(player.IsLow);
    }

    // All'indietro, contro un muro e per aria non si corre davvero: ci si accovaccia.
    [Theory]
    [InlineData("indietro")]
    [InlineData("muro")]
    [InlineData("aria")]
    public void Press_WhoDoesNotReallyRun_OnlyCrouches(string where)
    {
        var player = new SlidingPlayer(Parameters)
        {
            Input = where == "indietro" ? new Vector2(0f, 1f) : new Vector2(0f, -1f),
            Free = where == "muro" ? 0f : 1f,
            IsSupported = where != "aria",
        };
        player.Run(1f);
        player.PressCrouch();
        player.HoldsCrouch = false;
        player.Run(0.2f, () => Assert.False(player.IsSliding));
        Assert.True(player.IsLow);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void End_StandsUp_OrStaysLowHoldingTheCommandOrWithoutRoom(bool holds, bool fits)
    {
        var player = new SlidingPlayer(Parameters);
        player.Run(1f);
        player.PressCrouch();
        player.Step();
        (player.HoldsCrouch, player.Fits) = (holds, fits);
        player.Run(0.7f, () => Assert.True(player.IsSliding && player.IsLow));
        player.Run(0.3f);
        Assert.False(player.IsSliding);
        Assert.Equal(holds || !fits, player.IsLow);
        player.Run(0.5f);
        Assert.Equal(holds || !fits ? Crouch : 8f, player.Speed, 0.05f);

        // Uscito da sotto chi ha lasciato il comando si rialza da sé; chi lo teneva resta basso finché non lo ripreme.
        (player.HoldsCrouch, player.Fits) = (false, true);
        player.Run(0.2f);
        Assert.Equal(holds, player.IsLow);
        player.PressCrouch();
        player.HoldsCrouch = false;
        player.Run(0.1f);
        Assert.Equal(!holds, player.IsSliding); // chi corre di nuovo scivola, chi era basso si rialza
        Assert.Equal(!holds, player.IsLow);
    }

    // Dopo la frenata si riparte da lì, senza scatti, fino alla corsa.
    [Fact]
    public void End_GoesBackToTheRunWithoutJumps()
    {
        var player = new SlidingPlayer(Parameters);
        player.Run(1f);
        player.PressCrouch();
        player.HoldsCrouch = false;
        var before = player.Speed;
        player.Run(2f, () =>
        {
            Assert.InRange(MathF.Abs(player.Speed - before), 0f, 0.3f);
            before = player.Speed;
        });
        Assert.Equal(8f, player.Speed, 0.01f);
    }

    // La direzione è quella della partenza, comunque si giri lo sguardo e qualunque tasto si prema.
    [Fact]
    public void Step_LookingAround_GoesStraight()
    {
        var player = new SlidingPlayer(Parameters);
        player.Run(1f);
        player.PressCrouch();
        player.Step();
        var x = player.Position.X;
        (player.Look, player.Input) = (2f, new Vector2(1f, 1f));
        player.Run(0.7f, () => Assert.Equal(x, player.Position.X, 0.001f));
        Assert.True(player.IsSliding);
    }

    // Ripetendola appena si può, o premendo a raffica, in media si va più piano che correndo; e tenendo giù il comando non si ripete.
    [Theory]
    [InlineData(1)]
    [InlineData(7)]
    [InlineData(0)]
    public void Press_AgainAndAgain_IsSlowerThanRunning(int every)
    {
        var player = new SlidingPlayer(Parameters);
        player.Run(1f);
        var (from, slides, rest, was) = (player.Position, 0, 10f, false);
        if (every == 0)
        {
            player.PressCrouch();
        }

        for (var step = 0; step < 1200; step++)
        {
            if (every > 0 && step % every == 0 && !player.IsLow)
            {
                player.PressCrouch();
                player.HoldsCrouch = false;
            }

            player.Step();
            if (player.IsSliding && !was)
            {
                slides++;
                Assert.True(rest >= Parameters.Slide.RestSeconds - 0.001f, $"si riparte dopo {rest} s");
            }

            rest = player.IsSliding ? 0f : rest + Frame;
            was = player.IsSliding;
        }

        Assert.InRange(slides, every == 0 ? 1 : 10, every == 0 ? 1 : 16);
        Assert.True(Vector2.Distance(from, player.Position) < 20f * 8f * 0.95f, $"{Vector2.Distance(from, player.Position)} m in 20 s");
    }

    // Premuto un attimo prima che si possa di nuovo, e tenuto: parte da sé. Se intanto ci si ferma, ci si accovaccia.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Press_TooSoon_WaitsWhileHeld(bool keepsRunning)
    {
        var player = new SlidingPlayer(Parameters);
        player.Run(1f);
        player.PressCrouch();
        player.HoldsCrouch = false;
        player.Run(1.2f);
        Assert.False(player.IsSliding);
        player.PressCrouch();
        player.Step();
        Assert.False(player.IsSliding || player.IsLow);
        player.HoldsRun = keepsRunning;
        player.Run(0.2f);
        Assert.Equal(keepsRunning, player.IsSliding);
        Assert.True(player.IsLow);
    }

    [Fact]
    public void AWall_EndsIt_AndACornerDoesNot()
    {
        var player = new SlidingPlayer(Parameters);
        player.Run(1f);
        player.PressCrouch();
        player.HoldsCrouch = false;
        player.Run(0.1f);
        player.Free = 0f;
        player.Run(0.05f);
        player.Free = 0.7f;
        player.Run(0.2f, () => Assert.True(player.IsSliding));
        player.Free = 0f;
        player.Run(0.15f);
        Assert.False(player.IsSliding || player.IsLow);
    }

    [Fact]
    public void AnEdge_EndsIt_AndAnUnevenStepDoesNot()
    {
        var player = new SlidingPlayer(Parameters);
        player.Run(1f);
        player.PressCrouch();
        player.HoldsCrouch = false;
        player.Run(0.1f);
        player.IsSupported = false;
        player.Run(Frame * 2f);
        player.IsSupported = true;
        player.Run(0.1f, () => Assert.True(player.IsSliding));
        player.IsSupported = false;
        player.Run(0.1f);
        Assert.False(player.IsSliding || player.IsLow);
    }

    // Morto, o riportato indietro dall'ospite: finisce lì, e l'attesa vale lo stesso.
    [Fact]
    public void Stop_EndsIt_AndTheRestStillCounts()
    {
        var player = new SlidingPlayer(Parameters);
        player.Run(1f);
        player.PressCrouch();
        player.Run(0.1f);
        player.Stop();
        Assert.False(player.IsSliding);
        player.HoldsCrouch = false;
        player.Run(0.3f);
        player.PressCrouch();
        player.HoldsCrouch = false;
        player.Run(0.1f);
        Assert.False(player.IsSliding);
    }
}
