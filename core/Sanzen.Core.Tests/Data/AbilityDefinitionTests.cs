using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Effects;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Validation;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Data;

// T-018, ARCHITETTURA §11.2, §11.3 e §11.6: un'abilità ha bersaglio, cooldownSeconds ed effects; il tipo di
// un effetto lo sceglie il campo type; la classe nomina il suo attacco base e i suoi modificatori.
public class AbilityDefinitionTests
{
    private const string Strike = """
        { "id": "x_strike", "targeting": { "shape": "melee_arc", "range": 1.5, "arcDegrees": 120 }, "cooldownSeconds": 0.5,
          "effects": [ { "type": "damage", "scale": 1.25 }, { "type": "modifier", "stat": "damage_reduction", "kind": "add", "value": -1, "durationSeconds": 2 } ] }
        """;

    [Fact]
    public void Load_ReadsTargetingCooldownAndEffectsOfEachType()
    {
        var db = Load($$"""{ "entries": [ {{Strike}}, { "id": "x_sip", "targeting": { "shape": "self" }, "cooldownSeconds": 0, "effects": [ { "type": "heal", "amount": 12 } ] } ] }""");

        var strike = db.Abilities.Get(new AbilityId("x_strike"));
        Assert.Equal(new TargetingDef(TargetShape.MeleeArc, 1.5, 120), strike.Targeting);
        Assert.Equal(0.5, strike.CooldownSeconds);
        Assert.Equal(new DamageEffectDef(1.25), strike.Effects[0]);
        Assert.Equal(new ModifierEffectDef(StatId.DamageReduction, ModifierKind.Add, -1, 2), strike.Effects[1]);
        Assert.Equal(new HealEffectDef(12), Assert.Single(db.Abilities.Get(new AbilityId("x_sip")).Effects));
        Assert.Equal(1.0, new DamageEffectDef().Scale);
    }

    [Theory]
    [InlineData("""{ "type": "teleport" }""", "effects[0].type", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "type": 3 }""", "effects[0].type", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "amount": 3 }""", "effects[0].type", ContentErrorCodes.MissingField)]
    [InlineData("""{ "amount": 3, "type": "heal" }""", "effects[0].type", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "type": "heal", "amount": 3, "radius": 2 }""", "effects[0].radius", ContentErrorCodes.UnknownField)]
    [InlineData("""{ "type": "heal" }""", "effects[0].amount", ContentErrorCodes.MissingField)]
    [InlineData("""{ "type": "modifier", "stat": "speed", "kind": "add", "value": 1, "durationSeconds": 1 }""", "effects[0].stat", ContentErrorCodes.InvalidValue)]
    public void Load_AnEffectThatIsNotKnownOrNotWellFormed_IsAnErrorNamingTheField(string effect, string field, string code)
    {
        var error = Assert.Single(LoadErrors($$"""{ "entries": [ { "id": "x_bad", "targeting": { "shape": "self" }, "cooldownSeconds": 0, "effects": [ {{effect}} ] } ] }"""));

        Assert.Equal(("abilita.json", "x_bad", field, code), (error.File, error.EntryId, error.Field, error.Code));
    }

    [Theory]
    [InlineData("""{ "shape": "self" }""", "-1", """{ "type": "heal", "amount": 3 }""", "cooldownSeconds", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "shape": "self" }""", "0", """{ "type": "heal", "amount": 0 }""", "effects[0].amount", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "shape": "self" }""", "0", """{ "type": "damage", "scale": 0 }""", "effects[0].scale", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "shape": "self" }""", "0", """{ "type": "modifier", "stat": "damage", "kind": "add", "value": 1, "durationSeconds": 0 }""", "effects[0].durationSeconds", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "shape": "melee_arc", "range": 0, "arcDegrees": 90 }""", "0", """{ "type": "damage" }""", "targeting.range", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "shape": "melee_arc", "range": 2, "arcDegrees": 400 }""", "0", """{ "type": "damage" }""", "targeting.arcDegrees", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "shape": "self", "range": 2 }""", "0", """{ "type": "heal", "amount": 3 }""", "targeting", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "shape": "cone" }""", "0", """{ "type": "heal", "amount": 3 }""", "targeting.shape", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "shape": "self" }""", "0, \"staminaCost\": -1", """{ "type": "heal", "amount": 3 }""", "staminaCost", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "shape": "circle", "height": 1 }""", "0", """{ "type": "damage" }""", "targeting.radius", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "shape": "circle", "radius": 3 }""", "0", """{ "type": "damage" }""", "targeting.height", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "shape": "melee_arc", "range": 2, "arcDegrees": 90, "radius": 3 }""", "0", """{ "type": "damage" }""", "targeting", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "shape": "self" }""", "0, \"durationSeconds\": 1, \"pulses\": [0.6, 0.3]", """{ "type": "damage" }""", "pulses[1]", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "shape": "self" }""", "0, \"durationSeconds\": 1, \"pulses\": [1.5]", """{ "type": "damage" }""", "pulses[0]", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "shape": "self" }""", "0, \"durationSeconds\": 1", """{ "type": "damage" }""", "pulses", ContentErrorCodes.MissingField)]
    [InlineData("""{ "shape": "self" }""", "0, \"pulses\": [0.2]", """{ "type": "damage" }""", "durationSeconds", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "shape": "self" }""", "0, \"durationSeconds\": 1, \"pulses\": [0.2], \"paceShare\": 0", """{ "type": "damage" }""", "paceShare", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "shape": "self" }""", "0, \"gesture\": \" \"", """{ "type": "damage" }""", "gesture", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "shape": "self" }""", "0", """{ "type": "knockback", "metres": 0, "seconds": 0.2 }""", "effects[0].metres", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "shape": "self" }""", "0", """{ "type": "knockback", "metres": 1, "seconds": 3 }""", "effects[0].seconds", ContentErrorCodes.OutOfRange)]
    public void Load_WrongAbility_IsAnErrorNamingTheField(string targeting, string cooldown, string effect, string field, string code)
    {
        var error = Assert.Single(LoadErrors($$"""{ "entries": [ { "id": "x_bad", "targeting": {{targeting}}, "cooldownSeconds": {{cooldown}}, "effects": [ {{effect}} ] } ] }"""));

        Assert.Equal(("abilita.json", "x_bad", field, code), (error.File, error.EntryId, error.Field, error.Code));
    }

    [Fact]
    public void Load_AnAbilityWithoutEffectsOrFields_NamesThemAll()
    {
        var errors = LoadErrors("""{ "entries": [ { "id": "x_bad", "targeting": { "shape": "self" }, "cooldownSeconds": 0, "effects": [] }, { "id": "x_empty" } ] }""");

        Assert.Equal(
            [("x_bad", "effects", ContentErrorCodes.OutOfRange), ("x_empty", "cooldownSeconds", ContentErrorCodes.MissingField), ("x_empty", "effects", ContentErrorCodes.MissingField), ("x_empty", "targeting", ContentErrorCodes.MissingField)],
            errors.Select(error => (error.EntryId, error.Field, error.Code)).Order());
    }

    [Fact]
    public void Load_ClassBasicAttackAndModifiersAreRead()
    {
        var db = Load(
            $$"""{ "entries": [ {{Strike}} ] }""",
            classes: """{ "entries": [ { "id": "x_class", "basicAttack": "x_strike", "modifiers": [ { "stat": "max_health", "kind": "multiply", "value": 0.2 } ] } ] }""");

        var characterClass = db.Classes.Get(new ClassId("x_class"));
        Assert.Equal(new AbilityId("x_strike"), characterClass.BasicAttack);
        Assert.Equal(new StatModifierDef(StatId.MaxHealth, ModifierKind.Multiply, 0.2), Assert.Single(characterClass.Modifiers));
    }

    [Fact]
    public void Load_ReadsTheCircle_ThePulses_ThePace_TheGesture_AndTheKnockback()
    {
        var db = Load("""
            { "entries": [ { "id": "x_whirl", "targeting": { "shape": "circle", "radius": 3, "height": 1.5 }, "cooldownSeconds": 10, "staminaCost": 40,
              "durationSeconds": 1, "pulses": [0.23, 0.6], "paceShare": 0.5, "gesture": "whirlwind",
              "effects": [ { "type": "damage", "scale": 0.9 }, { "type": "knockback", "metres": 1, "seconds": 0.2, "lastPulse": true } ] } ] }
            """);

        var whirl = db.Abilities.Get(new AbilityId("x_whirl"));
        Assert.Equal((TargetShape.Circle, 3.0, 1.5), (whirl.Targeting.Shape, whirl.Targeting.Radius, whirl.Targeting.Height));
        Assert.Equal((1.0, 0.5, "whirlwind", true), (whirl.DurationSeconds, whirl.PaceShare, whirl.Gesture, whirl.IsPulsed));
        Assert.Equal([0.23, 0.6], whirl.Pulses!);
        Assert.Equal(new KnockbackEffectDef(1, 0.2, LastPulse: true), whirl.Effects[1]);
        var strike = Load($$"""{ "entries": [ {{Strike}} ] }""").Abilities.Get(new AbilityId("x_strike"));
        Assert.Equal((0.0, 1.0, null, false), (strike.DurationSeconds, strike.PaceShare, strike.Gesture, strike.IsPulsed));
    }

    [Fact]
    public void Load_TheAbilitiesOfTheClass_AreReadInTheOrderOfTheirSlots()
    {
        var db = Load(
            $$"""{ "entries": [ {{Strike}}, {{Strike.Replace("x_strike", "x_other", StringComparison.Ordinal)}} ] }""",
            classes: """{ "entries": [ { "id": "x_class", "abilities": ["x_other", "x_strike"] }, { "id": "x_none" } ] }""");

        Assert.Equal([new AbilityId("x_other"), new AbilityId("x_strike")], db.Classes.Get(new ClassId("x_class")).Abilities);
        Assert.Empty(db.Classes.Get(new ClassId("x_none")).Abilities);
    }

    [Fact]
    public void Load_MoreAbilitiesThanTheSlots_IsAnError()
    {
        var abilities = string.Join(", ", new[] { "x_a", "x_b", "x_c", "x_d", "x_e" }.Select(id => Strike.Replace("x_strike", id, StringComparison.Ordinal)));

        var error = Assert.Single(LoadErrors($$"""{ "entries": [ {{abilities}} ] }""", """{ "entries": [ { "id": "x_class", "abilities": ["x_a", "x_b", "x_c", "x_d", "x_e"] } ] }"""));

        Assert.Equal(("classi.json", "abilities", ContentErrorCodes.OutOfRange), (error.File, error.Field, error.Code));
    }

    [Theory]
    [InlineData("""{ "id": "x_class", "basicAttack": "nowhere" }""", "{ \"entries\": [] }", "classi.json", "basicAttack", ContentErrorCodes.UnknownReference)]
    [InlineData("""{ "id": "x_class", "abilities": ["nowhere"] }""", "{ \"entries\": [] }", "classi.json", "abilities[0]", ContentErrorCodes.UnknownReference)]
    [InlineData("""{ "id": "x_class", "abilities": ["x_strike", "x_strike"] }""", "{ \"entries\": [] }", "classi.json", "abilities[1]", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "x_class", "modifiers": [ { "stat": "damage", "kind": "times", "value": 1 } ] }""", "{ \"entries\": [] }", "classi.json", "modifiers[0].kind", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "x_class", "modifiers": [ { "stat": "damage", "value": 1 } ] }""", "{ \"entries\": [] }", "classi.json", "modifiers[0].kind", ContentErrorCodes.MissingField)]
    [InlineData("""{ "id": "x_class" }""", """{ "entries": [ { "id": "x_item", "kind": "weapon", "slot": "weapon", "heal": 5 } ] }""", "oggetti.json", "heal", ContentErrorCodes.InvalidValue)]
    [InlineData("""{ "id": "x_class", "stamina": { "max": 50, "perSecond": 10 }, "guard": { "arcDegrees": 120, "reduction": 1.5, "staminaPerBlock": 20, "paceShare": 0.5, "parrySeconds": 0.2, "parryRearmSeconds": 0.5, "raiseSeconds": 0.2, "staggerSeconds": 1, "riposteSeconds": 1.5, "riposteScale": 2 } }""", "{ \"entries\": [] }", "classi.json", "guard.reduction", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "id": "x_class", "stamina": { "max": 50, "perSecond": 10 }, "guard": { "arcDegrees": 120, "reduction": 0.5, "staminaPerBlock": 60, "paceShare": 0.5, "parrySeconds": 0.2, "parryRearmSeconds": 0.5, "raiseSeconds": 0.2, "staggerSeconds": 1, "riposteSeconds": 1.5, "riposteScale": 2 } }""", "{ \"entries\": [] }", "classi.json", "guard.staminaPerBlock", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "id": "x_class", "stamina": { "max": 50, "perSecond": 10 }, "guard": { "arcDegrees": 120, "reduction": 0.5, "staminaPerBlock": 20, "paceShare": 0, "parrySeconds": 0.2, "parryRearmSeconds": 0.5, "raiseSeconds": 0.2, "staggerSeconds": 1, "riposteSeconds": 1.5, "riposteScale": 2 } }""", "{ \"entries\": [] }", "classi.json", "guard.paceShare", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "id": "x_class", "stamina": { "max": 50, "perSecond": 10 }, "guard": { "arcDegrees": 120, "reduction": 0.5, "staminaPerBlock": 20, "paceShare": 0.5, "parrySeconds": 0.2, "parryRearmSeconds": 0.5, "raiseSeconds": 0.2, "staggerSeconds": 1, "riposteSeconds": 1.5, "riposteScale": 0.5 } }""", "{ \"entries\": [] }", "classi.json", "guard.riposteScale", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "id": "x_class", "stamina": { "max": 50, "perSecond": 10 }, "guard": { "arcDegrees": 120, "reduction": 0.5, "staminaPerBlock": 20, "paceShare": 0.5, "parrySeconds": 0.2, "parryRearmSeconds": 0.5, "raiseSeconds": -1, "staggerSeconds": 1, "riposteSeconds": 1.5, "riposteScale": 2 } }""", "{ \"entries\": [] }", "classi.json", "guard.raiseSeconds", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "id": "x_class", "guard": { "arcDegrees": 120, "reduction": 0.5, "staminaPerBlock": 20, "paceShare": 0.5, "parrySeconds": 0.2, "parryRearmSeconds": 0.5, "raiseSeconds": 0.2, "staggerSeconds": 1, "riposteSeconds": 1.5, "riposteScale": 2 } }""", "{ \"entries\": [] }", "classi.json", "stamina", ContentErrorCodes.MissingField)]
    [InlineData("""{ "id": "x_class", "stamina": { "max": 0, "perSecond": 10 } }""", "{ \"entries\": [] }", "classi.json", "stamina.max", ContentErrorCodes.OutOfRange)]
    [InlineData("""{ "id": "x_class", "stamina": { "max": 50, "perSecond": -1 } }""", "{ \"entries\": [] }", "classi.json", "stamina.perSecond", ContentErrorCodes.OutOfRange)]
    public void Load_WrongReferenceOrModifier_IsAnErrorNamingTheField(string characterClass, string items, string file, string field, string code)
    {
        var errors = LoadErrors($$"""{ "entries": [ {{Strike}} ] }""", $$"""{ "entries": [ {{characterClass}} ] }""", items);

        var error = Assert.Single(errors);
        Assert.Equal((file, field, code), (error.File, error.Field, error.Code));
    }

    // SNZ-374: il balzo si stacca da terra quando si stacca il gesto, e gli effetti a cubetti hanno un nome; il distacco e l'arrivo solo nel balzo.
    private const string Leap = """
        "targeting": { "shape": "ally", "range": 12, "maxRise": 3, "landGap": 1.2, "soloMetres": 6 }, "cooldownSeconds": 16, "durationSeconds": 0.7, "pulses": [0.7]
        """;

    [Fact]
    public void Load_ReadsTheLift_TheFlight_AndTheEffectsOfTheLeap()
    {
        var db = Load($$"""{ "entries": [ { "id": "x_leap", {{Leap}}, "liftSeconds": 0.2, "gestureEffect": "x_gesto", "landingEffect": "x_onda", "effects": [ { "type": "damage" } ] }, {{Strike}} ] }""");

        var leap = db.Abilities.Get(new AbilityId("x_leap"));
        Assert.Equal((0.2, 0.5, "x_gesto", "x_onda"), (leap.LiftSeconds, Math.Round(leap.FlightSeconds, 9), leap.GestureEffect, leap.LandingEffect));
        var strike = db.Abilities.Get(new AbilityId("x_strike"));
        Assert.Equal((0.0, null, null), (strike.LiftSeconds, strike.GestureEffect, strike.LandingEffect));
    }

    [Theory]
    [InlineData("\"liftSeconds\": 0.7", "liftSeconds", ContentErrorCodes.OutOfRange)]
    [InlineData("\"liftSeconds\": -0.1", "liftSeconds", ContentErrorCodes.OutOfRange)]
    [InlineData("\"gestureEffect\": \" \"", "gestureEffect", ContentErrorCodes.InvalidValue)]
    [InlineData("\"landingEffect\": \"\"", "landingEffect", ContentErrorCodes.InvalidValue)]
    public void Load_AWrongLiftOrEffectOfTheLeap_IsAnErrorNamingTheField(string field, string named, string code)
    {
        var error = Assert.Single(LoadErrors($$"""{ "entries": [ { "id": "x_bad", {{Leap}}, {{field}}, "effects": [ { "type": "damage" } ] } ] }"""));

        Assert.Equal(("x_bad", named, code), (error.EntryId, error.Field, error.Code));
    }

    [Theory]
    [InlineData("\"liftSeconds\": 0.2", "liftSeconds")]
    [InlineData("\"landingEffect\": \"x_onda\"", "landingEffect")]
    public void Load_TheLiftOrTheLandingOfWhatIsNotALeap_IsAnError(string field, string named)
    {
        var error = Assert.Single(LoadErrors($$"""{ "entries": [ { "id": "x_bad", "targeting": { "shape": "self" }, "cooldownSeconds": 0, "durationSeconds": 1, "pulses": [0.5], {{field}}, "effects": [ { "type": "damage" } ] } ] }"""));

        Assert.Equal(("x_bad", named, ContentErrorCodes.InvalidValue), (error.EntryId, error.Field, error.Code));
    }

    [Fact]
    public void TheGuardianLeap_LandsWhenItsClipTouchesTheGround()
    {
        // La clip leap_guard (asset/ELENCO.md, prova/genera_abilita.py): si stacca a 0,2 s e tocca terra a 0,7 s. L'arrivo (il colpo della provocazione)
        // cade lì, e lì parte l'onda; col gesto parte niente, la scia del turbine sì.
        var content = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData)).Value;
        var leap = content.Abilities.Get(new AbilityId("guardian_leap"));
        var whirlwind = content.Abilities.Get(new AbilityId("whirlwind"));

        Assert.Equal(("leap_guard", 0.2, 0.7, 0.7), (leap.Gesture, leap.LiftSeconds, leap.DurationSeconds, Assert.Single(leap.Pulses!)));
        Assert.Equal(("abilita_onda", null), (leap.LandingEffect, leap.GestureEffect));
        Assert.Equal(("whirlwind", "abilita_turbine"), (whirlwind.Gesture, whirlwind.GestureEffect));
        Assert.True(File.Exists(Path.Combine(RepositoryPaths.Root, "gioco", "asset", "effetti", leap.LandingEffect + ".tres")));
        Assert.True(File.Exists(Path.Combine(RepositoryPaths.Root, "gioco", "asset", "effetti", whirlwind.GestureEffect + ".tres")));
    }

    private static Sanzen.Core.Data.Registries.ContentDb Load(string abilities, string classes = "{ \"entries\": [] }", string items = "{ \"entries\": [] }")
    {
        var result = Read(abilities, classes, items);
        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
        return result.Value;
    }

    private static IReadOnlyList<ContentError> LoadErrors(string abilities, string classes = "{ \"entries\": [] }", string items = "{ \"entries\": [] }")
    {
        var result = Read(abilities, classes, items);
        Assert.False(result.IsSuccess);
        return result.Errors.Cast<ContentError>().ToList();
    }

    private static Sanzen.Core.Common.Result<Sanzen.Core.Data.Registries.ContentDb> Read(string abilities, string classes, string items)
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard)
            .Write("abilita.json", abilities)
            .Write("classi.json", classes)
            .Write("oggetti.json", items);
        return ContentLoader.Load(data.Source);
    }
}
