using System.Text.Json.Nodes;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Parameters;
using Sanzen.Core.Data.Validation;
using Sanzen.Core.Tests.Support;

namespace Sanzen.Core.Tests.Data;

// T-002, ARCHITETTURA §8.1 e §11.1 E-3: i numeri globali stanno in gioco/dati/parametri.json, letto
// all'avvio insieme ai contenuti; un parametro mancante o non valido è un errore che nomina il suo
// percorso (es. player.maxHealth).
public class GameParametersTests
{
    private const string Parameters = "parametri.json";

    [Fact]
    public void Load_ReadsTheGlobalParameters()
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard)
            .Write(Parameters, TestParameters.With(dayLengthRealMinutes: 25, resetGameMinutes: 480, maxHealth: 90));

        var result = ContentLoader.Load(data.Source);

        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
        var parameters = result.Value.Parameters;
        Assert.Equal(25, parameters.Time.DayLengthRealMinutes);
        Assert.Equal(480, parameters.Dungeon.ResetGameMinutes);
        Assert.Equal(90, parameters.Player.MaxHealth);
    }

    [Fact]
    public void Load_ChangedPlayerHealthInTheFile_IsTheNewValue()
    {
        Assert.Equal(100, LoadParameters(TestParameters.With(maxHealth: 100)).Player.MaxHealth);
        Assert.Equal(135, LoadParameters(TestParameters.With(maxHealth: 135)).Player.MaxHealth);
    }

    [Fact]
    public void Load_RealRepositoryParameters_HaveTheRequiredValues()
    {
        var result = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData));

        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
        var parameters = result.Value.Parameters;
        Assert.True(parameters.Time.DayLengthRealMinutes > 0);
        Assert.True(parameters.Dungeon.ResetGameMinutes > 0);
        Assert.Equal(3, parameters.Dungeon.ReturnProtectionSeconds);
        Assert.True(parameters.Player.MaxHealth > 0);
        Assert.Equal(KnockoutParameters.EnemiesIgnore, parameters.Knockout.Enemies); // SNZ-210: di base i nemici lasciano stare chi è KO
        Assert.True(parameters.Toasts is { MaxLines: >= 2, Seconds: > 0 }, "SNZ-269: gli avvisi piccoli hanno una pila e una durata");
    }

    [Fact]
    public void Load_MissingParameter_IsAnErrorNamingItsPath()
    {
        var text = Edit(TestParameters.Valid, root => root["player"]!.AsObject().Remove("maxHealth"));

        var error = Assert.Single(LoadErrors(text));

        Assert.Equal((Parameters, string.Empty, "player.maxHealth", ContentErrorCodes.MissingField),
            (error.File, error.EntryId, error.Field, error.Code));
    }

    [Fact]
    public void Load_AThemeBlendOutside0To100_IsAnError()
    {
        var text = TestParameters.Valid.Replace("\"themeBlend\": [20, 40, 60, 80]", "\"themeBlend\": [20, 140]", StringComparison.Ordinal);

        var error = Assert.Single(LoadErrors(text));

        Assert.Equal(("dungeon.floor.themeBlend", ContentErrorCodes.OutOfRange), (error.Field, error.Code));
    }

    [Fact]
    public void Load_MissingSection_IsAnErrorNamingTheSection()
    {
        var text = Edit(TestParameters.Valid, root => root.Remove("dungeon"));

        var error = Assert.Single(LoadErrors(text));

        Assert.Equal(("dungeon", ContentErrorCodes.MissingField), (error.Field, error.Code));
    }

    [Fact]
    public void Load_SeveralMissingParameters_AreAllReported()
    {
        var text = Edit(TestParameters.Valid, root =>
        {
            root["time"]!.AsObject().Remove("dayLengthRealMinutes");
            root["player"]!.AsObject().Remove("maxHealth");
        });

        var errors = LoadErrors(text);

        Assert.Equal(["player.maxHealth", "time.dayLengthRealMinutes"], errors.Select(error => error.Field).Order(StringComparer.Ordinal));
        Assert.All(errors, error => Assert.Equal(ContentErrorCodes.MissingField, error.Code));
    }

    [Fact]
    public void Load_MisspelledParameter_IsAnUnknownFieldAndAMissingOne()
    {
        var text = Edit(TestParameters.Valid, root =>
        {
            var player = root["player"]!.AsObject();
            player.Remove("maxHealth");
            player["maxHelth"] = 100;
        });

        var errors = LoadErrors(text);

        Assert.Equal(
            [("player.maxHealth", ContentErrorCodes.MissingField), ("player.maxHelth", ContentErrorCodes.UnknownField)],
            errors.Select(error => (error.Field, error.Code)).Order());
    }

    [Theory]
    [InlineData("\"cento\"")]
    [InlineData("100.5")]
    [InlineData("null")]
    public void Load_ParameterOfTheWrongType_IsAnInvalidValueNamingItsPath(string value)
    {
        var text = TestParameters.Valid.Replace("\"maxHealth\": 100", $"\"maxHealth\": {value}", StringComparison.Ordinal);

        var error = Assert.Single(LoadErrors(text));

        Assert.Equal((Parameters, "player.maxHealth", ContentErrorCodes.InvalidValue), (error.File, error.Field, error.Code));
    }

    [Theory]
    [InlineData(0, 600, 100, "time.dayLengthRealMinutes")]
    [InlineData(20, -5, 100, "dungeon.resetGameMinutes")]
    [InlineData(20, 600, 0, "player.maxHealth")]
    public void Load_ParameterNotPositive_IsOutOfRangeNamingItsPath(int dayLength, int reset, int maxHealth, string field)
    {
        var error = Assert.Single(LoadErrors(TestParameters.With(dayLength, reset, maxHealth)));

        Assert.Equal((Parameters, field, ContentErrorCodes.OutOfRange), (error.File, error.Field, error.Code));
    }

    // SNZ-23: l'ora del mattino.
    [Theory]
    [InlineData(-1)]
    [InlineData(24)]
    public void Load_MorningHourOutsideTheDay_IsOutOfRangeNamingItsPath(int hour)
    {
        Assert.Equal(7, LoadParameters(TestParameters.Valid).Time.MorningHour);

        var error = Assert.Single(LoadErrors(TestParameters.With(morningHour: hour)));

        Assert.Equal((Parameters, "time.morningHour", ContentErrorCodes.OutOfRange), (error.File, error.Field, error.Code));
    }

    // T-011, D-42: la protezione di chi rientra in un dungeon.
    [Theory]
    [InlineData("0")]
    [InlineData("-3")]
    public void Load_ReturnProtectionNotPositive_IsOutOfRangeNamingItsPath(string value)
    {
        Assert.Equal(4, LoadParameters(TestParameters.Valid).Dungeon.ReturnProtectionSeconds);
        var text = TestParameters.Valid.Replace("\"returnProtectionSeconds\": 4.0", $"\"returnProtectionSeconds\": {value}", StringComparison.Ordinal);

        var error = Assert.Single(LoadErrors(text));

        Assert.Equal((Parameters, "dungeon.returnProtectionSeconds", ContentErrorCodes.OutOfRange), (error.File, error.Field, error.Code));
    }

    // SNZ-39: i numeri della composizione di un piano, coerenti fra loro.
    [Theory]
    [InlineData("\"mainPathMax\": 6", "\"mainPathMax\": 9", "dungeon.floor.mainPathMax")]
    [InlineData("\"mainPathMin\": 4", "\"mainPathMin\": 0", "dungeon.floor.mainPathMin")]
    [InlineData("\"fightStreak\": 2", "\"fightStreak\": 0", "dungeon.floor.fightStreak")]
    [InlineData("\"lootChance\": 0.3", "\"lootChance\": 1.5", "dungeon.floor.lootChance")]
    public void Load_AFloorNumberOutOfRange_IsOutOfRangeNamingItsPath(string valid, string wrong, string field)
    {
        Assert.Equal(8, LoadParameters(TestParameters.Valid).Dungeon.Floor.Rooms);
        var text = TestParameters.Valid.Replace(valid, wrong, StringComparison.Ordinal);

        var error = Assert.Single(LoadErrors(text));

        Assert.Equal((Parameters, field, ContentErrorCodes.OutOfRange), (error.File, error.Field, error.Code));
    }

    // SNZ-171: la stanza di riposo, coi suoi numeri letti e controllati.
    [Fact]
    public void Load_ReadsTheRestRoom() =>
        Assert.Equal(new DungeonRestParameters(0.1, 2.0, 3.0), LoadParameters(TestParameters.Valid).Dungeon.Rest);

    [Theory]
    [InlineData("\"healthSharePerSecond\": 0.1", "\"healthSharePerSecond\": 0", "dungeon.rest.healthSharePerSecond")]
    [InlineData("\"healthSharePerSecond\": 0.1", "\"healthSharePerSecond\": 1.5", "dungeon.rest.healthSharePerSecond")]
    [InlineData("\"cooldownRate\": 2.0", "\"cooldownRate\": 0.5", "dungeon.rest.cooldownRate")]
    [InlineData("\"confirmSeconds\": 3.0", "\"confirmSeconds\": 0", "dungeon.rest.confirmSeconds")]
    public void Load_ARestNumberOutOfRange_IsOutOfRangeNamingItsPath(string valid, string wrong, string field)
    {
        var text = TestParameters.Valid.Replace(valid, wrong, StringComparison.Ordinal);

        var error = Assert.Single(LoadErrors(text));

        Assert.Equal((Parameters, field, ContentErrorCodes.OutOfRange), (error.File, error.Field, error.Code));
    }

    // SNZ-30: la portata dell'invito di un'interazione (un mercante, poi il baule, il letto, il portale).
    [Fact]
    public void Load_ReadsTheInteractionReach() => Assert.Equal(2.0, LoadParameters(TestParameters.Valid).Interaction.Reach);

    [Theory]
    [InlineData("0")]
    [InlineData("-1.5")]
    public void Load_AnInteractionReachNotPositive_IsOutOfRangeNamingItsPath(string value)
    {
        var text = TestParameters.Valid.Replace("\"reach\": 2.0", $"\"reach\": {value}", StringComparison.Ordinal);
        Assert.NotEqual(TestParameters.Valid, text);

        var error = Assert.Single(LoadErrors(text));

        Assert.Equal((Parameters, "interaction.reach", ContentErrorCodes.OutOfRange), (error.File, error.Field, error.Code));
    }

    [Fact]
    public void Load_ReadsTheInteractionWorkReach() => Assert.Equal(4.0, LoadParameters(TestParameters.Valid).Interaction.WorkReach);

    [Theory]
    [InlineData("0")]
    [InlineData("-1.5")]
    public void Load_AnInteractionWorkReachNotPositive_IsOutOfRangeNamingItsPath(string value)
    {
        var text = TestParameters.Valid.Replace("\"workReach\": 4.0", $"\"workReach\": {value}", StringComparison.Ordinal);
        Assert.NotEqual(TestParameters.Valid, text);

        var error = Assert.Single(LoadErrors(text));

        Assert.Equal((Parameters, "interaction.workReach", ContentErrorCodes.OutOfRange), (error.File, error.Field, error.Code));
    }

    // SNZ-147: i tempi delle facce.
    [Theory]
    [InlineData("\"hurtSeconds\": 0.5", "\"hurtSeconds\": 0", "face.hurtSeconds", ContentErrorCodes.OutOfRange)]
    [InlineData("\"blinkMaxSeconds\": 4.0", "\"blinkMaxSeconds\": 1.0", "face.blinkMaxSeconds", ContentErrorCodes.OutOfRange)]
    [InlineData("\"highFallMeters\": 2.0", "\"highFallMeters\": 0", "face.highFallMeters", ContentErrorCodes.OutOfRange)]
    [InlineData("\"sheatheAfterSeconds\": 6.0", "\"sheatheAfterSeconds\": 0", "combat.sheatheAfterSeconds", ContentErrorCodes.OutOfRange)]
    [InlineData("\"drawSeconds\": 0.25", "\"drawSeconds\": 0.9", "combat.drawSeconds", ContentErrorCodes.OutOfRange)]
    [InlineData("\"drawGripShare\": 0.4", "\"drawGripShare\": 1", "combat.drawGripShare", ContentErrorCodes.OutOfRange)]
    [InlineData("\"drawClearShare\": 0.6", "\"drawClearShare\": 0.3", "combat.drawGripShare", ContentErrorCodes.OutOfRange)]
    [InlineData("\"hitStopSeconds\": 0.04", "\"hitStopSeconds\": 0.5", "combat.hitStopSeconds", ContentErrorCodes.OutOfRange)]
    [InlineData("\"heavyHitStopSeconds\": 0.06", "\"heavyHitStopSeconds\": -1", "combat.heavyHitStopSeconds", ContentErrorCodes.OutOfRange)]
    [InlineData("\"hitCameraDegrees\": 1.0", "\"hitCameraDegrees\": 20", "combat.hitCameraDegrees", ContentErrorCodes.OutOfRange)]
    [InlineData("\"aimingPace\": 0.5", "\"aimingPace\": 0", "combat.aimingPace", ContentErrorCodes.OutOfRange)]
    [InlineData("\"chargeSeconds\": 1.0", "\"chargeSeconds\": 9", "combat.chargeSeconds", ContentErrorCodes.OutOfRange)]
    [InlineData("\"leastCharge\": 0.25", "\"leastCharge\": 1", "combat.leastCharge", ContentErrorCodes.OutOfRange)]
    [InlineData("\"heldAttackSeconds\": 0.7", "\"heldAttackSeconds\": 0", "combat.heldAttackSeconds", ContentErrorCodes.OutOfRange)]
    [InlineData("\"heldAttackSeconds\": 0.7", "\"heldAttackSeconds\": 3", "combat.heldAttackSeconds", ContentErrorCodes.OutOfRange)]
    [InlineData("\"heldAttackWindowSeconds\": 0.2", "\"heldAttackWindowSeconds\": -0.1", "combat.heldAttackWindowSeconds", ContentErrorCodes.OutOfRange)]
    [InlineData("\"heldAttackWindowSeconds\": 0.2", "\"heldAttackWindowSeconds\": 0.8", "combat.heldAttackWindowSeconds", ContentErrorCodes.OutOfRange)]
    [InlineData("\"spentSlowdown\": 3.0", "\"spentSlowdown\": 0.5", "combat.spentSlowdown", ContentErrorCodes.OutOfRange)]
    [InlineData("\"spentSlowdown\": 3.0", "\"spentSlowdown\": 6", "combat.spentSlowdown", ContentErrorCodes.OutOfRange)]
    [InlineData("\"strikeTurnRange\": 3.0", "\"strikeTurnRange\": 0", "combat.strikeTurnRange", ContentErrorCodes.OutOfRange)]
    [InlineData("\"strikeTurnArcDegrees\": 140.0", "\"strikeTurnArcDegrees\": 0", "combat.strikeTurnArcDegrees", ContentErrorCodes.OutOfRange)]
    [InlineData("\"strikeTurnArcDegrees\": 140.0", "\"strikeTurnArcDegrees\": 400", "combat.strikeTurnArcDegrees", ContentErrorCodes.OutOfRange)]
    [InlineData("\"strikeTurnDegreesPerSecond\": 720.0", "\"strikeTurnDegreesPerSecond\": 0", "combat.strikeTurnDegreesPerSecond", ContentErrorCodes.OutOfRange)]
    [InlineData("\"strikeTurnHoldSeconds\": 0.7", "\"strikeTurnHoldSeconds\": -0.1", "combat.strikeTurnHoldSeconds", ContentErrorCodes.OutOfRange)]
    [InlineData("\"strikeTurnHoldSeconds\": 0.7", "\"strikeTurnHoldSeconds\": 3", "combat.strikeTurnHoldSeconds", ContentErrorCodes.OutOfRange)]
    [InlineData("\"lowHealthShare\": 0.25", "\"lowHealthShare\": 25", "face.lowHealthShare", ContentErrorCodes.OutOfRange)]
    [InlineData("[\"neutral\", \"ajar\", \"open\"]", "[\"open\"]", "face.talkMouths", ContentErrorCodes.InvalidValue)]
    [InlineData("\"walkShare\": 0.5", "\"walkShare\": 0", "enemies.walkShare", ContentErrorCodes.OutOfRange)]
    [InlineData("\"windupSeconds\": 0.5", "\"windupSeconds\": 0", "enemies.windupSeconds", ContentErrorCodes.OutOfRange)]
    [InlineData("\"lootSpread\": 1.0", "\"lootSpread\": -1", "enemies.lootSpread", ContentErrorCodes.OutOfRange)]
    [InlineData("\"attackReach\": 0.9", "\"attackReach\": 1.2", "enemies.attackReach", ContentErrorCodes.OutOfRange)]
    [InlineData("\"corpseDays\": 3", "\"corpseDays\": 0", "enemies.corpseDays", ContentErrorCodes.OutOfRange)]
    [InlineData("\"fadeSeconds\": 0.6", "\"fadeSeconds\": 0", "enemies.fadeSeconds", ContentErrorCodes.OutOfRange)]
    [InlineData("\"alertFill\": 0.5", "\"alertFill\": 0.95", "enemies.awareness.alertFill", ContentErrorCodes.OutOfRange)]
    [InlineData("\"investigateFill\": 0.9", "\"investigateFill\": 1", "enemies.awareness.investigateFill", ContentErrorCodes.OutOfRange)]
    [InlineData("\"showDistance\": 20.0", "\"showDistance\": 0", "enemies.awareness.showDistance", ContentErrorCodes.OutOfRange)]
    [InlineData("\"run\": 10.0", "\"run\": -2", "noise.run", ContentErrorCodes.OutOfRange)]
    [InlineData("\"wallShare\": 0.5", "\"wallShare\": 1.5", "noise.wallShare", ContentErrorCodes.OutOfRange)]
    [InlineData("\"respawnSeconds\": 5.0", "\"respawnSeconds\": 0", "death.respawnSeconds", ContentErrorCodes.OutOfRange)]
    [InlineData("\"corpseDays\": 2", "\"corpseDays\": 0", "death.corpseDays", ContentErrorCodes.OutOfRange)]
    [InlineData("\"bedClearance\": 0.4", "\"bedClearance\": -0.1", "death.bedClearance", ContentErrorCodes.OutOfRange)]
    [InlineData("\"voidDepth\": 25.0", "\"voidDepth\": 0", "death.voidDepth", ContentErrorCodes.OutOfRange)]
    [InlineData("\"seconds\": 20.0", "\"seconds\": 0", "knockout.seconds", ContentErrorCodes.OutOfRange)]
    [InlineData("\"rescueSeconds\": 2.0", "\"rescueSeconds\": -1", "knockout.rescueSeconds", ContentErrorCodes.OutOfRange)]
    [InlineData("\"rescueReach\": 1.5", "\"rescueReach\": 0", "knockout.rescueReach", ContentErrorCodes.OutOfRange)]
    [InlineData("\"rescueHealthShare\": 0.25", "\"rescueHealthShare\": 1.5", "knockout.rescueHealthShare", ContentErrorCodes.OutOfRange)]
    [InlineData("\"crawlShare\": 0.3", "\"crawlShare\": 0", "knockout.crawlShare", ContentErrorCodes.OutOfRange)]
    [InlineData("\"enemies\": \"ignore\"", "\"enemies\": \"sometimes\"", "knockout.enemies", ContentErrorCodes.OutOfRange)]
    public void Load_AWrongFaceParameter_IsNamed(string before, string after, string field, string code)
    {
        var text = TestParameters.Valid.Replace(before, after, StringComparison.Ordinal);
        Assert.NotEqual(TestParameters.Valid, text);

        var error = Assert.Single(LoadErrors(text));

        Assert.Equal((Parameters, field, code), (error.File, error.Field, error.Code));
    }

    // SNZ-42: quanto si resta morti, quanti giorni resta il corpo, quanto spazio serve accanto al letto; SNZ-114: quanto sotto il luogo è il vuoto.
    [Fact]
    public void Load_ReadsTheDeathParameters()
    {
        var death = LoadParameters(TestParameters.Valid).Death;

        Assert.Equal((5.0, 2, 0.4f, 25f), (death.RespawnSeconds, death.CorpseDays, death.BedClearance, death.VoidDepth));
    }

    // SNZ-214: quanti giorni resta nella regione il corpo di un nemico non frugato, e in quanto sparisce quello svuotato.
    [Fact]
    public void Load_ReadsTheEnemyCorpseParameters()
    {
        var enemies = LoadParameters(TestParameters.Valid).Enemies;

        Assert.Equal((2.0, 3, 0.6), (enemies.CorpseSeconds, enemies.CorpseDays, enemies.FadeSeconds));
    }

    // SNZ-203: quanto si resta KO, quanto si tiene premuto per rianimare, da che distanza, con quanta vita ci si rialza, come si striscia e i nemici.
    [Fact]
    public void Load_ReadsTheKnockoutParameters()
    {
        var knockout = LoadParameters(TestParameters.Valid).Knockout;

        Assert.Equal((20.0, 2.0, 1.5f, 0.25, 0.3f, "ignore"), (knockout.Seconds, knockout.RescueSeconds, knockout.RescueReach, knockout.RescueHealthShare, knockout.CrawlShare, knockout.Enemies));
    }

    // T-015: i posti dell'inventario, la pila massima e la distanza per dare un oggetto a un compagno.
    [Fact]
    public void Load_ReadsTheInventoryParameters()
    {
        var inventory = LoadParameters(TestParameters.Valid).Inventory;

        Assert.Equal((4, 3, 2.5, 1.5), (inventory.Width, inventory.Height, inventory.GiveDistance, inventory.PickUpDistance));
    }

    [Theory]
    [InlineData("\"width\": 4", "\"width\": 0", "inventory.width")]
    [InlineData("\"height\": 3", "\"height\": -1", "inventory.height")]
    [InlineData("\"giveDistance\": 2.5", "\"giveDistance\": 0", "inventory.giveDistance")]
    [InlineData("\"pickUpDistance\": 1.5", "\"pickUpDistance\": 0", "inventory.pickUpDistance")]
    public void Load_InventoryParameterNotPositive_IsOutOfRangeNamingItsPath(string valid, string wrong, string field)
    {
        var text = TestParameters.Valid.Replace(valid, wrong, StringComparison.Ordinal);
        Assert.NotEqual(TestParameters.Valid, text);

        var error = Assert.Single(LoadErrors(text));

        Assert.Equal((Parameters, field, ContentErrorCodes.OutOfRange), (error.File, error.Field, error.Code));
    }

    // SNZ-272: i bonus dei gradi, uno per grado per le armi e per le armature.
    [Fact]
    public void Load_ReadsTheGradeBonuses()
    {
        var grades = LoadParameters(TestParameters.Valid).Inventory.Grades;

        Assert.Equal([0, 1, 2, 4], grades.WeaponDamage);
        Assert.Equal([0, 1, 2, 3], grades.ArmorDamageReduction);
    }

    [Theory]
    [InlineData("\"weaponDamage\": [0, 1, 2, 4]", "\"weaponDamage\": [0, 1, 2]", "inventory.grades.weaponDamage")]
    [InlineData("\"weaponDamage\": [0, 1, 2, 4]", "\"weaponDamage\": [0, 1, 2, 4, 6]", "inventory.grades.weaponDamage")]
    [InlineData("\"weaponDamage\": [0, 1, 2, 4]", "\"weaponDamage\": [-1, 1, 2, 4]", "inventory.grades.weaponDamage[0]")]
    [InlineData("\"armorDamageReduction\": [0, 1, 2, 3]", "\"armorDamageReduction\": [0, 2, 1, 3]", "inventory.grades.armorDamageReduction[2]")]
    public void Load_GradeBonusesNotOnePerGradeOrDecreasing_AreOutOfRangeNamingTheirPath(string valid, string wrong, string field)
    {
        var text = TestParameters.Valid.Replace(valid, wrong, StringComparison.Ordinal);
        Assert.NotEqual(TestParameters.Valid, text);

        var error = Assert.Single(LoadErrors(text));

        Assert.Equal((Parameters, field, ContentErrorCodes.OutOfRange), (error.File, error.Field, error.Code));
    }

    // SNZ-273: l'esperienza del job, uno per grado per il lavoro a mano e uno per il lavoro col clic.
    [Fact]
    public void Load_ReadsTheCraftingExperience()
    {
        var crafting = LoadParameters(TestParameters.Valid).Crafting;

        Assert.Equal([10, 15, 20, 30], crafting.GradeExperience);
        Assert.Equal(10, crafting.QuickCraftExperience);
        Assert.Equal(20, crafting.ExperienceOf(Sanzen.Core.Data.Definitions.ItemGrade.Fine));
    }

    [Fact]
    public void Load_RealRepositoryCrafting_HasTheNumbersOfTheDesign()
    {
        var result = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData));

        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
        Assert.Equal([10, 15, 20, 30], result.Value.Parameters.Crafting.GradeExperience);
        Assert.Equal(10, result.Value.Parameters.Crafting.QuickCraftExperience);
    }

    [Theory]
    [InlineData("\"gradeExperience\": [10, 15, 20, 30]", "\"gradeExperience\": [10, 15, 20]", "crafting.gradeExperience")]
    [InlineData("\"gradeExperience\": [10, 15, 20, 30]", "\"gradeExperience\": [-1, 15, 20, 30]", "crafting.gradeExperience[0]")]
    [InlineData("\"gradeExperience\": [10, 15, 20, 30]", "\"gradeExperience\": [10, 15, 12, 30]", "crafting.gradeExperience[2]")]
    [InlineData("\"quickCraftExperience\": 10", "\"quickCraftExperience\": 0", "crafting.quickCraftExperience")]
    public void Load_CraftingExperienceNotValid_IsOutOfRangeNamingItsPath(string valid, string wrong, string field)
    {
        var text = TestParameters.Valid.Replace(valid, wrong, StringComparison.Ordinal);
        Assert.NotEqual(TestParameters.Valid, text);

        var error = Assert.Single(LoadErrors(text));

        Assert.Equal((Parameters, field, ContentErrorCodes.OutOfRange), (error.File, error.Field, error.Code));
    }

    // SNZ-274: i numeri del lavoro a mano (MINIGIOCO_FABBRO §3, §4, §5.3).
    [Fact]
    public void Load_RealRepositoryCrafting_HasTheHandworkNumbersOfTheDesign()
    {
        var result = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData));

        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
        var crafting = result.Value.Parameters.Crafting;
        Assert.Equal([0, 50, 75, 92], crafting.GradeMinScores);
        Assert.Equal([new SmeltSavingParameters(75, 0.15), new SmeltSavingParameters(95, 0.30)], crafting.SmeltSavings);
        var handwork = crafting.Handwork;
        Assert.Equal((1.0, 1.5, 2.0, 60), (handwork.StepSeconds, handwork.NoticeSeconds, handwork.ResultSeconds, handwork.GoodScore));
        Assert.Equal((8.0, 0.12, 0.18, 0.40, 0.7, 1), (handwork.Smelt.BellowsSeconds, handwork.Smelt.HeatPerPress, handwork.Smelt.HeatLossPerSecond, handwork.Smelt.PourPerSecond, handwork.Smelt.BandShare, handwork.Smelt.Weight));
        Assert.Equal([0.55, 0.75], handwork.Smelt.Band);
        Assert.Equal([0.85, 1.0], handwork.Smelt.PourGood);
        Assert.Equal([0.92, 1.0], handwork.Smelt.PourPerfect);
        Assert.Equal(new HandworkHammerParameters(1.0, 0.5, 0.08, 0.18, 2), handwork.Hammer);
        Assert.Equal((4.0, 0.4, 0.5, 1.5, 0.7, 1), (handwork.Quench.CoolSeconds, handwork.Quench.PerfectSeconds, handwork.Quench.GoodSeconds, handwork.Quench.HoldSeconds, handwork.Quench.TimingShare, handwork.Quench.Weight));
        Assert.Equal(new HandworkSequenceParameters(1.0, 0.3, 0.5, 1), handwork.Sequence);
    }

    // SNZ-281: i numeri dell'alchimista (MINIGIOCO_ALCHIMISTA §6.3) e quelli dei gradi delle pozioni (§5.1).
    [Fact]
    public void Load_RealRepositoryCrafting_HasTheAlchemistNumbersOfTheDesign()
    {
        var result = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData));

        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
        var crafting = result.Value.Parameters.Crafting;
        Assert.Equal([new SmeltSavingParameters(75, 0.15), new SmeltSavingParameters(95, 0.30)], crafting.GrindSavings);
        Assert.Equal([0.0, 0.0, 0.5, 1.0], crafting.ExtraBottleChance);
        var handwork = crafting.Handwork;
        Assert.Equal(new HandworkGrindParameters(0.8, 0.08, 0.18, 1.0, 3, 1), handwork.Grind);
        var brew = handwork.Brew;
        Assert.Equal((14.0, 0.10, 0.12, 0.0, 2), (brew.StageSeconds, brew.HeatPerPress, brew.HeatLossPerSecond, brew.HeatShare, brew.Weight));
        Assert.Equal([0.30, 0.50], brew.Bands.Low);
        Assert.Equal([0.50, 0.70], brew.Bands.Medium);
        Assert.Equal([0.70, 0.90], brew.Bands.High);
        Assert.Equal([0.8, 1.4], brew.StirTurnsPerSecond);
        Assert.Equal(0.75, brew.StirSmoothSeconds);
        Assert.Equal(3, brew.Colors.Count);
        var distill = handwork.Distill;
        Assert.Equal([2.0, 4.0], distill.HeadSeconds);
        Assert.Equal((5.0, 0.4, 1.0, 3.0, 0.40, 0.35, 1), (distill.HeartSeconds, distill.CutPerfect, distill.CutGood, distill.CutTimeout, distill.FillPerSecond, distill.CutShare, distill.Weight));
        Assert.Equal([0.85, 1.0], distill.FillGood);
        Assert.Equal([0.92, 1.0], distill.FillPerfect);
        var grades = result.Value.Parameters.Inventory.Grades;
        Assert.Equal([1.0, 1.2, 1.4, 1.6], grades.PotionPower);
        Assert.Equal([1.0, 1.25, 1.5, 2.0], grades.PotionDuration);
    }

    [Theory]
    [InlineData("\"extraBottleChance\": [0.0, 0.0, 0.5, 1.0]", "\"extraBottleChance\": [0.0, 0.5, 1.0]", "crafting.extraBottleChance")]
    [InlineData("\"extraBottleChance\": [0.0, 0.0, 0.5, 1.0]", "\"extraBottleChance\": [0.0, 0.0, 0.5, 1.5]", "crafting.extraBottleChance[3]")]
    [InlineData("\"extraBottleChance\": [0.0, 0.0, 0.5, 1.0]", "\"extraBottleChance\": [0.0, 0.6, 0.5, 1.0]", "crafting.extraBottleChance[2]")]
    [InlineData("{\"minScore\": 95, \"share\": 0.30}", "{\"minScore\": 95, \"share\": 0.40}", "crafting.grindSavings[1].share")]
    [InlineData("{\"minScore\": 75, \"share\": 0.15}", "{\"minScore\": 0, \"share\": 0.15}", "crafting.grindSavings[0].minScore")]
    [InlineData("\"good\": 0.18, \"pourSeconds\"", "\"good\": 0.5, \"pourSeconds\"", "crafting.handwork.grind.good")]
    [InlineData("\"pourSeconds\": 1.0", "\"pourSeconds\": 0", "crafting.handwork.grind.pourSeconds")]
    [InlineData("\"stages\": 3", "\"stages\": 0", "crafting.handwork.grind.stages")]
    [InlineData("\"medium\": [0.50, 0.70]", "\"medium\": [0.70, 0.50]", "crafting.handwork.brew.bands.medium")]
    [InlineData("\"high\": [0.70, 0.90]", "\"high\": [0.70, 1.10]", "crafting.handwork.brew.bands.high")]
    [InlineData("\"stirTurnsPerSecond\": [0.8, 1.4]", "\"stirTurnsPerSecond\": [0, 1.4]", "crafting.handwork.brew.stirTurnsPerSecond")]
    [InlineData("\"stirSmoothSeconds\": 0.65", "\"stirSmoothSeconds\": 0", "crafting.handwork.brew.stirSmoothSeconds")]
    [InlineData("\"heatShare\": 0.5", "\"heatShare\": 1.5", "crafting.handwork.brew.heatShare")]
    [InlineData("\"stageSeconds\": 14.0", "\"stageSeconds\": -1", "crafting.handwork.brew.stageSeconds")]
    [InlineData("\"headSeconds\": [2.0, 4.0]", "\"headSeconds\": [4.0, 2.0]", "crafting.handwork.distill.headSeconds")]
    [InlineData("\"cutGood\": 1.0", "\"cutGood\": 0.3", "crafting.handwork.distill.cutGood")]
    [InlineData("\"cutTimeout\": 3.0", "\"cutTimeout\": 1.0", "crafting.handwork.distill.cutTimeout")]
    [InlineData("\"heartSeconds\": 5.0", "\"heartSeconds\": 0.5", "crafting.handwork.distill.heartSeconds")]
    [InlineData("\"fillPerfect\": [0.92, 1.0]", "\"fillPerfect\": [0.80, 1.0]", "crafting.handwork.distill.fillPerfect")]
    [InlineData("\"cutShare\": 0.35", "\"cutShare\": 0.6", "crafting.handwork.distill.cutShare")]
    [InlineData("\"potionPower\": [1.0, 1.2, 1.4, 1.6]", "\"potionPower\": [0.9, 1.2, 1.4, 1.6]", "inventory.grades.potionPower[0]")]
    [InlineData("\"potionDuration\": [1.0, 1.25, 1.5, 2.0]", "\"potionDuration\": [1.0, 1.25, 1.5]", "inventory.grades.potionDuration")]
    [InlineData("\"potionDuration\": [1.0, 1.25, 1.5, 2.0]", "\"potionDuration\": [1.0, 1.5, 1.25, 2.0]", "inventory.grades.potionDuration[2]")]
    public void Load_AlchemistNumbersNotValid_AreOutOfRangeNamingTheirPath(string valid, string wrong, string field)
    {
        var text = TestParameters.Valid.Replace(valid, wrong, StringComparison.Ordinal);
        Assert.NotEqual(TestParameters.Valid, text);

        var error = Assert.Single(LoadErrors(text));

        Assert.Equal((Parameters, field, ContentErrorCodes.OutOfRange), (error.File, error.Field, error.Code));
    }

    [Theory]
    [InlineData("\"colors\": [\"#5a8a3a\", \"#a0702e\", \"#c8402e\"]", "\"colors\": [\"#5a8a3a\", \"#a0702e\"]")]
    [InlineData("\"colors\": [\"#5a8a3a\", \"#a0702e\", \"#c8402e\"]", "\"colors\": [\"#5a8a3a\", \"#a0702e\", \"rosso\"]")]
    public void Load_BrewColorsNotThreeColors_AreInvalid(string valid, string wrong)
    {
        var text = TestParameters.Valid.Replace(valid, wrong, StringComparison.Ordinal);
        Assert.NotEqual(TestParameters.Valid, text);

        var error = Assert.Single(LoadErrors(text));

        Assert.Equal((Parameters, "crafting.handwork.brew.colors", ContentErrorCodes.InvalidValue), (error.File, error.Field, error.Code));
    }

    [Theory]
    [InlineData("\"gradeMinScores\": [0, 50, 75, 92]", "\"gradeMinScores\": [0, 50, 75]", "crafting.gradeMinScores")]
    [InlineData("\"gradeMinScores\": [0, 50, 75, 92]", "\"gradeMinScores\": [10, 50, 75, 92]", "crafting.gradeMinScores[0]")]
    [InlineData("\"gradeMinScores\": [0, 50, 75, 92]", "\"gradeMinScores\": [0, 50, 50, 92]", "crafting.gradeMinScores[2]")]
    [InlineData("\"gradeMinScores\": [0, 50, 75, 92]", "\"gradeMinScores\": [0, 50, 75, 101]", "crafting.gradeMinScores[3]")]
    [InlineData("{ \"minScore\": 95, \"share\": 0.30 }", "{ \"minScore\": 95, \"share\": 0.35 }", "crafting.smeltSavings[1].share")]
    [InlineData("{ \"minScore\": 95, \"share\": 0.30 }", "{ \"minScore\": 95, \"share\": 0.10 }", "crafting.smeltSavings[1].share")]
    [InlineData("{ \"minScore\": 95, \"share\": 0.30 }", "{ \"minScore\": 70, \"share\": 0.30 }", "crafting.smeltSavings[1].minScore")]
    [InlineData("{ \"minScore\": 75, \"share\": 0.15 }", "{ \"minScore\": 0, \"share\": 0.15 }", "crafting.smeltSavings[0].minScore")]
    [InlineData("\"goodScore\": 60", "\"goodScore\": 100", "crafting.handwork.goodScore")]
    [InlineData("\"stepSeconds\": 1.0", "\"stepSeconds\": 0", "crafting.handwork.stepSeconds")]
    [InlineData("\"noticeSeconds\": 1.5", "\"noticeSeconds\": 0", "crafting.handwork.noticeSeconds")]
    [InlineData("\"band\": [0.55, 0.8]", "\"band\": [0.8, 0.55]", "crafting.handwork.smelt.band")]
    [InlineData("\"band\": [0.55, 0.8]", "\"band\": [0.55, 1.2]", "crafting.handwork.smelt.band")]
    [InlineData("\"heatPerPress\": 0.12", "\"heatPerPress\": 0", "crafting.handwork.smelt.heatPerPress")]
    [InlineData("\"pourPerfect\": [0.92, 1.0]", "\"pourPerfect\": [0.80, 1.0]", "crafting.handwork.smelt.pourPerfect")]
    [InlineData("\"pourGood\": [0.85, 1.0]", "\"pourGood\": [0.85]", "crafting.handwork.smelt.pourGood")]
    [InlineData("\"bandShare\": 0.7", "\"bandShare\": 1.5", "crafting.handwork.smelt.bandShare")]
    [InlineData("\"good\": 0.18, \"weight\": 2", "\"good\": 0.18, \"weight\": 0", "crafting.handwork.hammer.weight")]
    [InlineData("\"good\": 0.18, \"weight\": 2", "\"good\": 0.05, \"weight\": 2", "crafting.handwork.hammer.good")]
    [InlineData("\"strawSeconds\": 2.5", "\"strawSeconds\": 4.0", "crafting.handwork.quench.strawSeconds")]
    [InlineData("\"timingShare\": 0.7", "\"timingShare\": -0.1", "crafting.handwork.quench.timingShare")]
    [InlineData("\"perfectShare\": 0.5", "\"perfectShare\": 1.0", "crafting.handwork.sequence.perfectShare")]
    public void Load_HandworkNumbersNotValid_AreOutOfRangeNamingTheirPath(string valid, string wrong, string field)
    {
        var text = TestParameters.Valid.Replace(valid, wrong, StringComparison.Ordinal);
        Assert.NotEqual(TestParameters.Valid, text);

        var error = Assert.Single(LoadErrors(text));

        Assert.Equal((Parameters, field, ContentErrorCodes.OutOfRange), (error.File, error.Field, error.Code));
    }

    // T-014: la crescita del personaggio.
    [Fact]
    public void Load_ReadsTheProgressionParameters()
    {
        var progression = LoadParameters(TestParameters.Valid).Progression;

        Assert.Equal(10.0, progression.ShareRadius);
        Assert.Equal(30, progression.ExperiencePerKill);
        Assert.Equal([100, 250, 450], progression.LevelThresholds);
        Assert.Equal((12, 3), (progression.MaxHealthPerLevel, progression.DamagePerLevel));
    }

    [Fact]
    public void Load_RealRepositoryProgression_IsValid()
    {
        var result = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData));

        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
        var progression = result.Value.Parameters.Progression;
        Assert.True(progression.ShareRadius > 0);
        Assert.True(progression.ExperiencePerKill > 0);
        Assert.NotEmpty(progression.LevelThresholds);
    }

    [Theory]
    [InlineData("0.0", 30, "[100, 250]", 12, 3, "progression.shareRadius")]
    [InlineData("-2.5", 30, "[100, 250]", 12, 3, "progression.shareRadius")]
    [InlineData("10.0", 0, "[100, 250]", 12, 3, "progression.experiencePerKill")]
    [InlineData("10.0", 30, "[]", 12, 3, "progression.levelThresholds")]
    [InlineData("10.0", 30, "[0, 250]", 12, 3, "progression.levelThresholds[0]")]
    [InlineData("10.0", 30, "[100, 100]", 12, 3, "progression.levelThresholds[1]")]
    [InlineData("10.0", 30, "[100, 250, 200]", 12, 3, "progression.levelThresholds[2]")]
    [InlineData("10.0", 30, "[100, 250]", -1, 3, "progression.maxHealthPerLevel")]
    [InlineData("10.0", 30, "[100, 250]", 12, -1, "progression.damagePerLevel")]
    public void Load_ProgressionOutOfRange_IsAnErrorNamingItsPath(string radius, int perKill, string thresholds, int healthPerLevel, int damagePerLevel, string field)
    {
        var progression = $$"""
            "progression": { "shareRadius": {{radius}}, "experiencePerKill": {{perKill}}, "levelThresholds": {{thresholds}}, "maxHealthPerLevel": {{healthPerLevel}}, "damagePerLevel": {{damagePerLevel}} }
            """;

        var error = Assert.Single(LoadErrors(TestParameters.With(progression: progression)));

        Assert.Equal((Parameters, field, ContentErrorCodes.OutOfRange), (error.File, error.Field, error.Code));
    }

    [Fact]
    public void Load_ZeroPerLevel_IsAllowed()
    {
        var progression = """
            "progression": { "shareRadius": 10.0, "experiencePerKill": 30, "levelThresholds": [100], "maxHealthPerLevel": 0, "damagePerLevel": 0 }
            """;

        Assert.Equal(0, LoadParameters(TestParameters.With(progression: progression)).Progression.DamagePerLevel);
    }

    [Fact]
    public void Load_MissingProgressionParameter_IsAnErrorNamingItsPath()
    {
        var text = Edit(TestParameters.Valid, root => root["progression"]!.AsObject().Remove("levelThresholds"));

        var error = Assert.Single(LoadErrors(text));

        Assert.Equal(("progression.levelThresholds", ContentErrorCodes.MissingField), (error.Field, error.Code));
    }

    [Fact]
    public void Load_MissingParametersFile_IsAnErrorNamingTheFile()
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard).Delete(Parameters);

        var result = ContentLoader.Load(data.Source);

        var error = Assert.IsType<ContentError>(Assert.Single(result.Errors));
        Assert.Equal((Parameters, ContentErrorCodes.MissingFile), (error.File, error.Code));
    }

    [Theory]
    [InlineData("{ \"time\": { \"dayLengthRealMinutes\": 20 }, }")]
    [InlineData("[]")]
    public void Load_ParametersFileNotAnObject_IsAnError(string text)
    {
        var error = Assert.Single(LoadErrors(text));

        Assert.Equal(Parameters, error.File);
        Assert.Contains(error.Code, new[] { ContentErrorCodes.InvalidJson, ContentErrorCodes.InvalidShape });
    }

    [Fact]
    public void Load_ParameterErrors_AreReportedTogetherWithDefinitionErrors()
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard)
            .Write("oggetti.json", """{ "entries": [ { "id": "sword", "kind": "weapon", "slot": "weapon", "sharpness": 3 } ] }""")
            .Write(Parameters, TestParameters.With(maxHealth: 0));

        var result = ContentLoader.Load(data.Source);

        Assert.Equal(
            ["oggetti.json · sharpness", "parametri.json · player.maxHealth"],
            result.Errors.OfType<ContentError>().Select(error => $"{error.File} · {error.Field}").Order(StringComparer.Ordinal));
    }

    private static GameParameters LoadParameters(string text)
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard).Write(Parameters, text);

        var result = ContentLoader.Load(data.Source);

        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
        return result.Value.Parameters;
    }

    private static IReadOnlyList<ContentError> LoadErrors(string parameters)
    {
        using var data = new TestDataDirectory().WriteEmptyFiles(ContentCatalog.Standard).Write(Parameters, parameters);

        var result = ContentLoader.Load(data.Source);

        Assert.False(result.IsSuccess);
        Assert.All(result.Errors, error => Assert.IsType<ContentError>(error));
        return result.Errors.OfType<ContentError>().ToList();
    }

    private static string Edit(string json, Action<JsonObject> change)
    {
        var root = JsonNode.Parse(json)!.AsObject();
        change(root);
        return root.ToJsonString();
    }

    // SNZ-298: il gruppo degli stati (docs/ABILITA_CLASSE.md §8), con i valori proposti nei dati veri.
    [Fact]
    public void Load_ReadsTheStatusParameters_AndTheRealOnesAreTheProposedOnes()
    {
        Assert.Equal(new StatusParameters(6, 0.4, 3, 0.2, 3, 4, 1, 15, 0.5), LoadParameters(TestParameters.Valid).Status);

        var real = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData));
        Assert.True(real.IsSuccess, string.Join("\n", real.Errors));
        Assert.Equal(new StatusParameters(6, 0.4, 3, 0.2, 3, 4, 1, 15, 0.5), real.Value.Parameters.Status);
    }

    [Theory]
    [InlineData("temperedSeconds", "0", "status.temperedSeconds")]
    [InlineData("temperedSlow", "1.5", "status.temperedSlow")]
    [InlineData("temperedSlowSeconds", "-1", "status.temperedSlowSeconds")]
    [InlineData("chillSlowPerStack", "0", "status.chillSlowPerStack")]
    [InlineData("chillSlowPerStack", "0.5", "status.chillSlowPerStack")]
    [InlineData("chillMaxStacks", "0", "status.chillMaxStacks")]
    [InlineData("chillSeconds", "0", "status.chillSeconds")]
    [InlineData("bossFreezeSeconds", "0", "status.bossFreezeSeconds")]
    [InlineData("bossTemperedSeconds", "0", "status.bossTemperedSeconds")]
    [InlineData("bossTauntShare", "0", "status.bossTauntShare")]
    public void Load_AStatusParameterOutOfRange_IsAnErrorNamingIt(string name, string value, string field)
    {
        var text = Edit(TestParameters.Valid, root => root["status"]![name] = JsonNode.Parse(value));

        var error = Assert.Single(LoadErrors(text));

        Assert.Equal((field, ContentErrorCodes.OutOfRange), (error.Field, error.Code));
    }

    // R-3: il relay (indirizzo vuoto finché non c'è, porte, tempi di Ospita e Unisciti).
    [Fact]
    public void Load_ReadsTheRelayParameters()
    {
        var relay = LoadParameters(TestParameters.Valid).Relay;

        Assert.Equal(new RelayParameters("203.0.113.9", 37450, 37451, 2.0, 5.0, 1.0), relay);
    }

    [Fact]
    public void Load_RealRepositoryRelay_HasTheTimesOfArchitecture62()
    {
        var result = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData));

        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
        var relay = result.Value.Parameters.Relay;
        Assert.Equal((2.0, 5.0), (relay.DirectAttemptSeconds, relay.OpenTimeoutSeconds));
        Assert.Equal((27450, 27451), (relay.ClientPort, relay.ControlPort));
    }

    [Fact]
    public void Load_AnEmptyRelayAddress_IsAllowed()
    {
        var text = TestParameters.Valid.Replace("\"address\": \"203.0.113.9\"", "\"address\": \"\"", StringComparison.Ordinal);
        Assert.NotEqual(TestParameters.Valid, text);

        Assert.Equal(string.Empty, LoadParameters(text).Relay.Address);
    }

    [Theory]
    [InlineData("\"address\": \"203.0.113.9\"", "\"address\": \"relay.example\"", "relay.address", ContentErrorCodes.InvalidValue)]
    [InlineData("\"address\": \"203.0.113.9\"", "\"address\": \"0.0.0.0\"", "relay.address", ContentErrorCodes.InvalidValue)]
    [InlineData("\"address\": \"203.0.113.9\"", "\"address\": \"::1\"", "relay.address", ContentErrorCodes.InvalidValue)]
    [InlineData("\"clientPort\": 37450", "\"clientPort\": 0", "relay.clientPort", ContentErrorCodes.OutOfRange)]
    [InlineData("\"controlPort\": 37451", "\"controlPort\": 70000", "relay.controlPort", ContentErrorCodes.OutOfRange)]
    [InlineData("\"controlPort\": 37451", "\"controlPort\": 37450", "relay.controlPort", ContentErrorCodes.OutOfRange)]
    [InlineData("\"directAttemptSeconds\": 2.0", "\"directAttemptSeconds\": 0", "relay.directAttemptSeconds", ContentErrorCodes.OutOfRange)]
    [InlineData("\"openTimeoutSeconds\": 5.0", "\"openTimeoutSeconds\": -1", "relay.openTimeoutSeconds", ContentErrorCodes.OutOfRange)]
    [InlineData("\"pollSeconds\": 1.0", "\"pollSeconds\": 0", "relay.pollSeconds", ContentErrorCodes.OutOfRange)]
    public void Load_RelayParameterNotValid_IsAnErrorNamingItsPath(string valid, string wrong, string field, string code)
    {
        var text = TestParameters.Valid.Replace(valid, wrong, StringComparison.Ordinal);
        Assert.NotEqual(TestParameters.Valid, text);

        var error = Assert.Single(LoadErrors(text));

        Assert.Equal((Parameters, field, code), (error.File, error.Field, error.Code));
    }

    // SNZ-340 (ARCHITETTURA §12.4, M-4): i tetti degli aggiornamenti.
    [Fact]
    public void Load_ReadsTheUpdateLimits()
    {
        var updates = LoadParameters(TestParameters.Valid).Updates;

        Assert.Equal(new UpdateParameters(524_288, 100, 1_000_000, 3_000_000_000, 3), updates);
    }

    [Fact]
    public void Load_RealRepositoryUpdateLimits_AreThoseOfArchitecture124()
    {
        var result = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData));

        Assert.True(result.IsSuccess, string.Join("\n", result.Errors));
        Assert.Equal(new UpdateParameters(1_048_576, 4096, 1_073_741_824, 2_147_483_648, 2), result.Value.Parameters.Updates);
    }

    [Theory]
    [InlineData("\"maxManifestBytes\": 524288", "\"maxManifestBytes\": 0", "aggiornamenti.maxManifestBytes")]
    [InlineData("\"maxFiles\": 100", "\"maxFiles\": -1", "aggiornamenti.maxFiles")]
    [InlineData("\"maxFileBytes\": 1000000", "\"maxFileBytes\": 0", "aggiornamenti.maxFileBytes")]
    [InlineData("\"maxFileBytes\": 1000000", "\"maxFileBytes\": 3000000001", "aggiornamenti.maxFileBytes")]
    [InlineData("\"maxTotalBytes\": 3000000000", "\"maxTotalBytes\": 0", "aggiornamenti.maxTotalBytes")]
    [InlineData("\"freeSpaceFactor\": 3", "\"freeSpaceFactor\": 0", "aggiornamenti.freeSpaceFactor")]
    public void Load_UpdateLimitNotValid_IsAnErrorNamingItsPath(string valid, string wrong, string field)
    {
        var text = TestParameters.Valid.Replace(valid, wrong, StringComparison.Ordinal);
        Assert.NotEqual(TestParameters.Valid, text);

        var error = Assert.Single(LoadErrors(text));

        Assert.Equal((Parameters, field, ContentErrorCodes.OutOfRange), (error.File, error.Field, error.Code));
    }

    // SNZ-364: la bacheca della gilda, personale (D1 di SNZ-359): i numeri sono per giocatore.
    [Fact]
    public void Load_ReadsTheGuildBoard()
    {
        Assert.Equal(new GuildParameters(4, 1, 1, 3, 0.25, 1.5, "coin"), LoadParameters(TestParameters.Valid).Guild);

        var real = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData));
        Assert.True(real.IsSuccess, string.Join("\n", real.Errors));
        Assert.Equal(new GuildParameters(4, 1, 1, 3, 0.25, 1.5, "coin"), real.Value.Parameters.Guild);
    }

    [Theory]
    [InlineData("\"boardNotices\": 4", "\"boardNotices\": 0", "guild.boardNotices")]
    [InlineData("\"boardBounties\": 1", "\"boardBounties\": -1", "guild.boardBounties")]
    [InlineData("\"boardContracts\": 1", "\"boardContracts\": -1", "guild.boardContracts")]
    [InlineData("\"activePerPlayer\": 3", "\"activePerPlayer\": 0", "guild.activePerPlayer")]
    [InlineData("\"coinsPerDifficultyLevel\": 0.25", "\"coinsPerDifficultyLevel\": -0.1", "guild.coinsPerDifficultyLevel")]
    [InlineData("\"deliverPriceShare\": 1.5", "\"deliverPriceShare\": 0.9", "guild.deliverPriceShare")]
    public void Load_GuildParameterNotValid_IsAnErrorNamingItsPath(string valid, string wrong, string field)
    {
        var text = TestParameters.Valid.Replace(valid, wrong, StringComparison.Ordinal);
        Assert.NotEqual(TestParameters.Valid, text);

        var error = Assert.Single(LoadErrors(text));

        Assert.Equal((Parameters, field, ContentErrorCodes.OutOfRange), (error.File, error.Field, error.Code));
    }

    // SNZ-347: i punti di classe a fine run, con la regola approvata dalla persona (SNZ-346, commenti 2682 e 2688).
    [Fact]
    public void Load_ReadsTheClassPoints()
    {
        Assert.Equal(new ClassPointsParameters(1, 10, 5, 2, 0.5), LoadParameters(TestParameters.Valid).ClassPoints);

        var real = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData));
        Assert.True(real.IsSuccess, string.Join("\n", real.Errors));
        Assert.Equal(new ClassPointsParameters(1, 10, 5, 2, 0.5), real.Value.Parameters.ClassPoints);
    }

    [Theory]
    [InlineData("\"perFloor\": 1", "\"perFloor\": -1", "classPoints.perFloor")]
    [InlineData("\"killsPerPoint\": 10", "\"killsPerPoint\": 0", "classPoints.killsPerPoint")]
    [InlineData("\"boss\": 5", "\"boss\": -5", "classPoints.boss")]
    [InlineData("\"exitBonus\": 2", "\"exitBonus\": -2", "classPoints.exitBonus")]
    [InlineData("\"deathShare\": 0.5", "\"deathShare\": 1.5", "classPoints.deathShare")]
    [InlineData("\"deathShare\": 0.5", "\"deathShare\": -0.1", "classPoints.deathShare")]
    public void Load_ClassPointsParameterNotValid_IsAnErrorNamingItsPath(string valid, string wrong, string field)
    {
        var text = TestParameters.Valid.Replace(valid, wrong, StringComparison.Ordinal);
        Assert.NotEqual(TestParameters.Valid, text);

        var error = Assert.Single(LoadErrors(text));

        Assert.Equal((Parameters, field, ContentErrorCodes.OutOfRange), (error.File, error.Field, error.Code));
    }

    // SNZ-92: la portata in più della mischia per chi non è l'ospite, provvisoria a mezzo metro.
    [Fact]
    public void Load_ReadsTheRemoteReachTolerance()
    {
        Assert.Equal(0.75, LoadParameters(TestParameters.Valid).Combat.RemoteReachTolerance);

        var real = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData));
        Assert.True(real.IsSuccess, string.Join("\n", real.Errors));
        Assert.Equal(0.5, real.Value.Parameters.Combat.RemoteReachTolerance);
    }

    [Fact]
    public void Load_ANegativeRemoteReachTolerance_IsAnErrorNamingItsPath()
    {
        var error = Assert.Single(LoadErrors(TestParameters.Valid.Replace("0.75", "-0.1", StringComparison.Ordinal)));

        Assert.Equal((Parameters, "combat.remoteReachTolerance", ContentErrorCodes.OutOfRange), (error.File, error.Field, error.Code));
    }

    // SNZ-351: i posti delle abilità della run, nei dati finché la persona non conferma la proposta E1 di SNZ-381; al più quanti sono i comandi.
    [Fact]
    public void Load_ReadsTheAbilitySlots()
    {
        Assert.Equal(4, LoadParameters(TestParameters.Valid).Combat.AbilitySlots);

        var real = ContentLoader.Load(new DirectoryContentSource(RepositoryPaths.GameData));
        Assert.True(real.IsSuccess, string.Join("\n", real.Errors));
        Assert.Equal(4, real.Value.Parameters.Combat.AbilitySlots);
    }

    [Theory]
    [InlineData("\"abilitySlots\": 0")]
    [InlineData("\"abilitySlots\": 5")]
    public void Load_AbilitySlotsOutsideTheCommands_IsAnErrorNamingItsPath(string wrong)
    {
        var error = Assert.Single(LoadErrors(TestParameters.Valid.Replace("\"abilitySlots\": 4", wrong, StringComparison.Ordinal)));

        Assert.Equal((Parameters, "combat.abilitySlots", ContentErrorCodes.OutOfRange), (error.File, error.Field, error.Code));
    }
}
