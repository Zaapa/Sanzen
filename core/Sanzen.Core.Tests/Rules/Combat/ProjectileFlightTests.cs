using System.Numerics;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Rules.Combat;
using static Sanzen.Core.Tests.Rules.Combat.CombatTestContent;

namespace Sanzen.Core.Tests.Rules.Combat;

// SNZ-20: come vola un proiettile, coi numeri della sua voce di proiettili.json: la carica dà la velocità, la mira la direzione, il peso lo fa
// cadere; all'impatto si pianta, sparisce o rimbalza.
public class ProjectileFlightTests
{
    private static ProjectileDef Arrow => Content.Projectiles.Get(new ProjectileId("test_arrow"));

    private static ProjectileDef Star => Content.Projectiles.Get(new ProjectileId("test_star"));

    [Theory]
    [InlineData(0, 10)]
    [InlineData(0.5, 30)]
    [InlineData(1, 50)]
    [InlineData(-1, 10)]
    [InlineData(3, 50)]
    [InlineData(double.NaN, 10)]
    public void Speed_GoesFromTheLeastToTheMostWithTheCharge(double charge, double speed) =>
        Assert.Equal(speed, ProjectileFlight.Speed(Arrow, charge), 6);

    [Fact]
    public void Launch_GoesWhereTheAimLooks()
    {
        var from = new Vector3(1f, 1.5f, 2f);

        var ahead = ProjectileFlight.Launch(Arrow, from, 0f, 0f, 1);
        var left = ProjectileFlight.Launch(Arrow, from, MathF.PI / 2f, 0f, 0);
        var up = ProjectileFlight.Launch(Arrow, from, 0f, MathF.PI / 6f, 0.5);

        Assert.Equal(from, ahead.Position);
        AssertNear(new Vector3(0f, 0f, -50f), ahead.Velocity);
        AssertNear(new Vector3(-10f, 0f, 0f), left.Velocity);
        AssertNear(new Vector3(0f, 15f, -30f * MathF.Cos(MathF.PI / 6f)), up.Velocity);
    }

    [Fact]
    public void Advance_FallsWithGravityTheSameWhateverTheSteps()
    {
        var start = new ProjectileMotion(new Vector3(0f, 2f, 0f), new Vector3(0f, 10f, -20f));

        var once = ProjectileFlight.Advance(start, 10, 1);
        var steps = start;
        for (var step = 0; step < 60; step++)
        {
            steps = ProjectileFlight.Advance(steps, 10, 1.0 / 60);
        }

        // y = 2 + 10·1 − 10·1²/2 = 7; vy = 10 − 10 = 0; z = −20.
        AssertNear(new Vector3(0f, 7f, -20f), once.Position);
        AssertNear(new Vector3(0f, 0f, -20f), once.Velocity);
        AssertNear(once.Position, steps.Position, 1e-3f);
        AssertNear(once.Velocity, steps.Velocity, 1e-3f);
    }

    [Fact]
    public void Advance_WithoutGravityFliesStraight()
    {
        var landed = ProjectileFlight.Advance(new ProjectileMotion(Vector3.Zero, new Vector3(20f, 0f, 0f)), Star.Gravity, 0.5);

        AssertNear(new Vector3(10f, 0f, 0f), landed.Position);
    }

    [Fact]
    public void Impact_AnArrowSticksAndAStarBouncesBackLosingSpeed()
    {
        var stuck = ProjectileFlight.Impact(Arrow, new Vector3(0f, -3f, -40f), new Vector3(0f, 0f, 1f));
        var bounced = ProjectileFlight.Impact(Star, new Vector3(3f, 0f, -20f), new Vector3(0f, 0f, 2f));
        var inside = ProjectileFlight.Impact(Star, new Vector3(0f, 0f, -20f), Vector3.Zero);

        Assert.Equal(new ProjectileLanding(ProjectileImpact.Stick, Vector3.Zero), stuck);
        Assert.Equal(ProjectileImpact.Bounce, bounced.Kind);
        AssertNear(new Vector3(1.5f, 0f, 10f), bounced.Velocity);
        AssertNear(new Vector3(0f, 0f, 10f), inside.Velocity);
    }

    // Un rimbalzo che riparte più lento di restSpeed (dai dati) non riparte: si ferma lì.
    [Fact]
    public void Impact_ABounceSlowerThanTheRestSpeedStops()
    {
        var resting = Star with { RestSpeed = 12 };

        var stopped = ProjectileFlight.Impact(resting, new Vector3(0f, 0f, -20f), Vector3.UnitZ);
        var going = ProjectileFlight.Impact(resting, new Vector3(0f, 0f, -30f), Vector3.UnitZ);

        Assert.Equal(new ProjectileLanding(ProjectileImpact.Bounce, Vector3.Zero), stopped);
        AssertNear(new Vector3(0f, 0f, 15f), going.Velocity);
    }

    [Fact]
    public void Impact_AVanishingProjectileStops()
    {
        var vanishing = Arrow with { Impact = ProjectileImpact.Vanish, StuckSeconds = 0 };

        Assert.Equal(new ProjectileLanding(ProjectileImpact.Vanish, Vector3.Zero), ProjectileFlight.Impact(vanishing, new Vector3(0f, 0f, -9f), Vector3.UnitZ));
    }

    private static void AssertNear(Vector3 expected, Vector3 actual, float tolerance = 1e-4f) =>
        Assert.True(Vector3.Distance(expected, actual) <= tolerance, $"atteso {expected}, ottenuto {actual}");
}
