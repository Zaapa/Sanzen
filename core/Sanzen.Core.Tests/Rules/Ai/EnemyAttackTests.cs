using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Effects;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Data.Validation;
using Sanzen.Core.Rules.Ai;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Rules.Ai;

// SNZ-175: l'attacco di un nemico con i suoi tempi e lo spostamento (lunge), dati dell'abilità e non casi di una specie. Il colpo
// arriva all'istante dell'animazione; chi balza porta la radice in avanti con la strada che la clip presuppone, a tratti a velocità
// costante, e la accorcia se il bersaglio è più vicino, così il colpo cade poco prima di lui; la portata conta la strada.
public class EnemyAttackTests
{
    private static readonly EnemyParameters Enemies = new(WalkShare: 0.5, ArriveDistance: 0.5, AlertSeconds: 1, SearchSeconds: 4, WindupSeconds: 0.45, CorpseSeconds: 2, LootSpread: 1, AttackReach: 0.9, CorpseDays: 3, FadeSeconds: 0.6, Awareness: new(AlertFill: 0.5, InvestigateFill: 0.9, ShowDistance: 20));

    // La strada della clip del balzo (asset/ELENCO.md): 2,5 m da 0,3 a 0,467 s, 0,5 m da 0,467 a 0,8 s; morde a 0,467 s.
    private static readonly LungeDef Leap = new([new LungeStep(0.3, 0.467, 2.5), new LungeStep(0.467, 0.8, 0.5)], StopShort: 0.5);
    private static readonly AbilityDef Bite = new(new AbilityId("x_bite"), new TargetingDef(TargetShape.MeleeArc, 1.2, 60), 2, [new DamageEffectDef()])
    {
        WindupSeconds = 0.467,
        Lunge = Leap,
    };

    private static readonly AbilityDef Slash = new(new AbilityId("x_slash"), new TargetingDef(TargetShape.MeleeArc, 1.7, 90), 1.4, [new DamageEffectDef()]);

    [Theory]
    [InlineData(0.0, 0.0)]
    [InlineData(0.3, 0.0)]
    [InlineData(0.3835, 1.25)]
    [InlineData(0.467, 2.5)]
    [InlineData(0.8, 3.0)]
    [InlineData(2.0, 3.0)]
    public void Lunge_GoesStepByStepAtAConstantSpeed(double seconds, double metres)
    {
        Assert.Equal(metres, Leap.MetresAt(seconds), 6);
        Assert.Equal((0.3, 0.8), (Leap.TakeoffSeconds, Leap.EndSeconds));
    }

    [Fact]
    public void Strike_ComesAtTheInstantOfTheAbility_OrAtTheParameter()
    {
        Assert.Equal(0.467, EnemyAttack.StrikeSeconds(Bite, Enemies));
        Assert.Equal(Enemies.WindupSeconds, EnemyAttack.StrikeSeconds(Slash, Enemies));
        Assert.Equal(0.8, EnemyAttack.BusySeconds(Bite, Enemies));
        Assert.Equal(Enemies.WindupSeconds, EnemyAttack.BusySeconds(Slash, Enemies));
    }

    [Fact]
    public void Reach_CountsTheWayBeforeTheStrike()
    {
        Assert.Equal(1.2 + 2.5, EnemyAttack.Reach(Bite, Enemies), 6);
        Assert.Equal(1.7, EnemyAttack.Reach(Slash, Enemies), 6);
    }

    [Theory]
    [InlineData(3.0, 1.0)]
    [InlineData(10.0, 1.0)]
    [InlineData(1.5, 0.4)]
    [InlineData(0.5, 0.0)]
    [InlineData(0.2, 0.0)]
    public void LungeShare_ShortensTheWaySoTheStrikeLandsJustBeforeTheTarget(double distance, double share)
    {
        Assert.Equal(share, EnemyAttack.LungeShare(Leap, 0.467, distance), 6);
    }

    [Fact]
    public void LungeMetres_FrameByFrame_AddUpToTheWholeWayTimesTheShare()
    {
        var (metres, before, step) = (0.0, 0.0, 1.0 / 60);
        for (var frame = 1; frame <= 60; frame++)
        {
            var now = frame * step;
            metres += EnemyAttack.LungeMetres(Leap, 0.4, before, now);
            before = now;
        }

        Assert.Equal(3.0 * 0.4, metres, 6);
        Assert.Equal(2.5, EnemyAttack.LungeMetres(Leap, 1, 0.3, 0.467), 6);
    }

    // SNZ-204: il colpo di ogni attacco dei dati veri cade all'istante in cui la sua clip colpisce (gioco/asset/ELENCO.md), entro un fotogramma;
    // prima, i goblin colpivano a 0,45 s (enemies.windupSeconds) e la preparazione della clip durava di più.
    [Theory]
    [InlineData("goblin", "base", 0.567)]
    [InlineData("goblin", "veteran", 0.833)]
    [InlineData("lantern_spider", "base", 0.5)]
    [InlineData("pit_grub", "base", 0.467)]
    public void RealData_TheStrikeFallsWhereTheClipStrikes(string species, string stage, double clipStrike)
    {
        var content = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData)).Value;
        var def = content.Species.Get(new SpeciesId(species)).Stages.Single(each => each.Id.Value == stage);

        foreach (var ability in def.Abilities)
        {
            var strike = EnemyAttack.StrikeSeconds(content.Abilities.Get(ability), content.Parameters.Enemies);
            Assert.InRange(strike, clipStrike - (1.0 / 60), clipStrike + (1.0 / 60));
        }
    }

    [Fact]
    public void Load_ReadsWindupLungeAndBody()
    {
        var db = Load(
            """{ "id": "x_bite", "targeting": { "shape": "melee_arc", "range": 1.2, "arcDegrees": 60 }, "cooldownSeconds": 2, "windupSeconds": 0.467, "lunge": { "steps": [ { "fromSeconds": 0.3, "toSeconds": 0.467, "metres": 2.5 }, { "fromSeconds": 0.467, "toSeconds": 0.8, "metres": 0.5 } ], "stopShort": 0.5 }, "effects": [ { "type": "damage" } ] }""",
            """, "body": { "radius": 0.25, "height": 0.6, "eyeHeight": 0.4 }""");

        var bite = db.Abilities.Get(new AbilityId("x_bite"));
        Assert.Equal(0.467, bite.WindupSeconds);
        Assert.Equal(Leap.Steps, bite.Lunge!.Steps);
        Assert.Equal(0.5, bite.Lunge.StopShort);
        Assert.Equal(new EnemyBody(0.25, 0.6, 0.4), db.Species.Get(new SpeciesId("x_grub")).Stages[0].Body);
    }

    [Theory]
    [InlineData(""", "lunge": { "steps": [ { "fromSeconds": 0.3, "toSeconds": 0.5, "metres": 1 } ], "stopShort": 0 }""", "windupSeconds", ContentErrorCodes.MissingField)]
    [InlineData(""", "windupSeconds": 0""", "windupSeconds", ContentErrorCodes.OutOfRange)]
    [InlineData(""", "windupSeconds": 0.5, "lunge": { "steps": [], "stopShort": 0 }""", "lunge.steps", ContentErrorCodes.OutOfRange)]
    [InlineData(""", "windupSeconds": 0.5, "lunge": { "steps": [ { "fromSeconds": 0.3, "toSeconds": 0.5, "metres": 0 } ], "stopShort": 0 }""", "lunge.steps[0].metres", ContentErrorCodes.OutOfRange)]
    [InlineData(""", "windupSeconds": 0.5, "lunge": { "steps": [ { "fromSeconds": 0.3, "toSeconds": 0.6, "metres": 1 }, { "fromSeconds": 0.5, "toSeconds": 0.8, "metres": 1 } ], "stopShort": 0 }""", "lunge.steps[1]", ContentErrorCodes.OutOfRange)]
    [InlineData(""", "windupSeconds": 0.5, "lunge": { "steps": [ { "fromSeconds": 0.5, "toSeconds": 0.3, "metres": 1 } ], "stopShort": 0 }""", "lunge.steps[0]", ContentErrorCodes.OutOfRange)]
    [InlineData(""", "windupSeconds": 0.5, "lunge": { "steps": [ { "fromSeconds": 0.3, "toSeconds": 0.5, "metres": 1 } ], "stopShort": -1 }""", "lunge.stopShort", ContentErrorCodes.OutOfRange)]
    public void Load_AWrongWindupOrLunge_IsAnErrorNamingTheField(string fields, string field, string code)
    {
        var error = Assert.Single(LoadErrors($$"""{ "id": "x_bite", "targeting": { "shape": "melee_arc", "range": 1.2, "arcDegrees": 60 }, "cooldownSeconds": 2{{fields}}, "effects": [ { "type": "damage" } ] }""", string.Empty));

        Assert.Equal(("abilita.json", field, code), (error.File, error.Field, error.Code));
    }

    [Theory]
    [InlineData("""{ "radius": 0, "height": 1, "eyeHeight": 0.5 }""", "stages[0].body.radius")]
    [InlineData("""{ "radius": 0.4, "height": 0.6, "eyeHeight": 0.5 }""", "stages[0].body.height")]
    [InlineData("""{ "radius": 0.2, "height": 0.6, "eyeHeight": 0.9 }""", "stages[0].body.eyeHeight")]
    public void Load_AWrongBody_IsAnErrorNamingTheField(string body, string field)
    {
        var error = Assert.Single(LoadErrors(Plain, $$""", "body": {{body}}"""));

        Assert.Equal(("specie.json", field, ContentErrorCodes.OutOfRange), (error.File, error.Field, error.Code));
    }

    [Fact]
    public void RealData_EveryLungeLeavesAfterTheGestureBeginsAndStrikesWhileItMoves()
    {
        var real = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData)).Value;

        foreach (var ability in real.Abilities.All.Where(ability => ability.Lunge is not null))
        {
            var strike = EnemyAttack.StrikeSeconds(ability, real.Parameters.Enemies);
            Assert.True(ability.Lunge!.TakeoffSeconds < strike && strike <= ability.Lunge.EndSeconds, $"{ability.Id}: si stacca a {ability.Lunge.TakeoffSeconds} s, colpisce a {strike} s");
            Assert.True(EnemyAttack.Reach(ability, real.Parameters.Enemies) > ability.Targeting.Range, ability.Id.Value);
        }
    }

    private const string Plain = """{ "id": "x_bite", "targeting": { "shape": "melee_arc", "range": 1.2, "arcDegrees": 60 }, "cooldownSeconds": 2, "effects": [ { "type": "damage" } ] }""";

    private static ContentDb Load(string ability, string stageFields)
    {
        var result = Read(ability, stageFields);
        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
        return result.Value;
    }

    private static IReadOnlyList<ContentError> LoadErrors(string ability, string stageFields)
    {
        var result = Read(ability, stageFields);
        Assert.False(result.IsSuccess);
        return result.Errors.Cast<ContentError>().ToList();
    }

    private static Sanzen.Core.Common.Result<ContentDb> Read(string ability, string stageFields)
    {
        var species = $$"""
            { "entries": [ { "id": "x_grub", "stages": [ { "id": "base", "visual": "x_grub", "brain": "chaser",
              "baseStats": { "maxHealth": 12, "damage": 3, "moveSpeed": 2 },
              "senses": { "sightDistance": 8, "sightDegrees": 120, "hearing": 1, "giveUpDistance": 16, "alertRadius": 6, "grudgeSeconds": 0 },
              "abilities": ["x_bite"]{{stageFields}} } ] } ] }
            """;
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard)
            .Write("abilita.json", $$"""{ "entries": [ {{ability}} ] }""")
            .Write("specie.json", species);
        return ContentLoader.Load(data.Source);
    }
}
