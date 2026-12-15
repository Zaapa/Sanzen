using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Validation;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Data;

// SNZ-20, ARCHITETTURA §11.2: un tipo di proiettile è una voce di proiettili.json; un'abilità con la forma projectile ne nomina uno, e
// l'altezza da cui parte.
public class ProjectileDefinitionTests
{
    private const string Arrow = """
        { "id": "x_arrow", "visual": "x_arrow", "minSpeed": 18, "maxSpeed": 55, "gravity": 9.8, "length": 1.1, "impact": "stick", "bite": 0.1, "flightSeconds": 8, "stuckSeconds": 10 }
        """;

    private const string Shot = """{ "id": "x_shot", "targeting": { "shape": "projectile", "projectile": "x_arrow", "launchHeight": 1.5 }, "cooldownSeconds": 0.4, "effects": [ { "type": "damage" } ] }""";

    [Fact]
    public void Load_ReadsTheProjectileAndTheAbilityThatShootsIt()
    {
        var db = Load(
            $$"""{ "entries": [ {{Arrow}}, { "id": "x_star", "visual": "x_star", "minSpeed": 20, "maxSpeed": 25, "gravity": 0, "length": 0.2, "radius": 0.15, "impact": "bounce", "bounciness": 0.4, "restSpeed": 1.5, "flightSeconds": 3, "spinDegreesPerSecond": 900, "spinAxis": "up" } ] }""",
            $$"""{ "entries": [ {{Shot}} ] }""");

        var arrow = db.Projectiles.Get(new ProjectileId("x_arrow"));
        var star = db.Projectiles.Get(new ProjectileId("x_star"));
        var shot = db.Abilities.Get(new AbilityId("x_shot")).Targeting;
        Assert.Equal(new ProjectileDef(new ProjectileId("x_arrow"), "x_arrow", 18, 55, 9.8, 1.1, ProjectileImpact.Stick, 8) { StuckSeconds = 10, Bite = 0.1 }, arrow);
        Assert.Equal((0.0, 0.0, ProjectileSpinAxis.Forward), (arrow.Radius, arrow.SpinDegreesPerSecond, arrow.SpinAxis));
        Assert.Equal((ProjectileImpact.Bounce, 0.4, 900.0, ProjectileSpinAxis.Up, 0.15), (star.Impact, star.Bounciness, star.SpinDegreesPerSecond, star.SpinAxis, star.Radius));
        Assert.Equal((1.5, 0.0), (star.RestSpeed, star.Bite));
        Assert.Equal(new TargetingDef(TargetShape.Projectile) { Projectile = new ProjectileId("x_arrow"), LaunchHeight = 1.5 }, shot);
        Assert.Contains(db.VisualReferences, reference => reference.File == "proiettili.json" && reference.Name == "x_arrow");
    }

    [Theory]
    [InlineData("\"minSpeed\": 18", "\"minSpeed\": 0", "minSpeed")]
    [InlineData("\"maxSpeed\": 55", "\"maxSpeed\": 10", "maxSpeed")]
    [InlineData("\"maxSpeed\": 55", "\"maxSpeed\": 500", "maxSpeed")]
    [InlineData("\"gravity\": 9.8", "\"gravity\": -1", "gravity")]
    [InlineData("\"length\": 1.1", "\"length\": 0", "length")]
    [InlineData("\"flightSeconds\": 8", "\"flightSeconds\": 0", "flightSeconds")]
    [InlineData("\"stuckSeconds\": 10", "\"stuckSeconds\": 10, \"bounciness\": 0.5", "bounciness")]
    [InlineData("\"stuckSeconds\": 10", "\"stuckSeconds\": 10, \"radius\": 2", "radius")]
    [InlineData("\"impact\": \"stick\", \"bite\": 0.1", "\"impact\": \"vanish\", \"bite\": 0", "stuckSeconds")]
    [InlineData("\"bite\": 0.1", "\"bite\": 1", "bite")]
    [InlineData("\"bite\": 0.1", "\"bite\": -0.1", "bite")]
    [InlineData("\"impact\": \"stick\"", "\"impact\": \"bounce\"", "bite")]
    [InlineData("\"stuckSeconds\": 10", "\"stuckSeconds\": 10, \"restSpeed\": 1", "restSpeed")]
    public void Load_AWrongNumber_IsAnErrorNamingTheField(string before, string after, string field)
    {
        var error = Assert.Single(LoadErrors($$"""{ "entries": [ {{Arrow.Replace(before, after, StringComparison.Ordinal)}} ] }""", "{ \"entries\": [] }"));

        Assert.Equal(("proiettili.json", "x_arrow", field, ContentErrorCodes.OutOfRange), (error.File, error.EntryId, error.Field, error.Code));
    }

    [Theory]
    [InlineData("\"impact\": \"stick\"", "\"impact\": \"explode\"", "impact", ContentErrorCodes.InvalidValue)]
    [InlineData("\"visual\": \"x_arrow\", ", "", "visual", ContentErrorCodes.MissingField)]
    public void Load_AWrongImpactOrAMissingVisual_IsAnErrorNamingTheField(string before, string after, string field, string code)
    {
        var error = Assert.Single(LoadErrors($$"""{ "entries": [ {{Arrow.Replace(before, after, StringComparison.Ordinal)}} ] }""", "{ \"entries\": [] }"));

        Assert.Equal(("proiettili.json", field, code), (error.File, error.Field, error.Code));
    }

    [Theory]
    [InlineData("""{ "shape": "projectile", "projectile": "nowhere" }""", "targeting.projectile", ContentErrorCodes.UnknownReference)]
    [InlineData("""{ "shape": "projectile", "launchHeight": 1 }""", "targeting.projectile", ContentErrorCodes.MissingField)]
    [InlineData("""{ "shape": "projectile", "projectile": "x_arrow", "launchHeight": 9 }""", "targeting.launchHeight", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "shape": "projectile", "projectile": "x_arrow", "range": 30 }""", "targeting", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "shape": "melee_arc", "range": 2, "arcDegrees": 90, "projectile": "x_arrow" }""", "targeting", ContentErrorCodes.InvalidValue)]
    public void Load_AWrongProjectileTargeting_IsAnErrorNamingTheField(string targeting, string field, string code)
    {
        var error = Assert.Single(LoadErrors(
            $$"""{ "entries": [ {{Arrow}} ] }""",
            $$"""{ "entries": [ { "id": "x_shot", "targeting": {{targeting}}, "cooldownSeconds": 0.4, "effects": [ { "type": "damage" } ] } ] }"""));

        Assert.Equal(("abilita.json", "x_shot", field, code), (error.File, error.EntryId, error.Field, error.Code));
    }

    private static Sanzen.Core.Data.Registries.ContentDb Load(string projectiles, string abilities)
    {
        var result = Read(projectiles, abilities);
        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
        return result.Value;
    }

    private static IReadOnlyList<ContentError> LoadErrors(string projectiles, string abilities)
    {
        var result = Read(projectiles, abilities);
        Assert.False(result.IsSuccess);
        return result.Errors.Cast<ContentError>().ToList();
    }

    private static Sanzen.Core.Common.Result<Sanzen.Core.Data.Registries.ContentDb> Read(string projectiles, string abilities)
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard)
            .Write("proiettili.json", projectiles)
            .Write("abilita.json", abilities);
        return ContentLoader.Load(data.Source);
    }
}
