using System.Globalization;
using System.Text.Json;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Handwork;
using Sanzen.Core.Data.Graphics;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Parameters;

/// <summary>
/// La lettura di <c>parametri.json</c> (T-002) con la stessa severità dei file di definizioni
/// (<see cref="StrictShape"/>, <see cref="JsonDefaults.Strict"/>): ogni parametro mancante, sconosciuto,
/// del tipo sbagliato o fuori intervallo è un <see cref="ContentError"/> col percorso del parametro
/// nel campo (es. <c>player.maxHealth</c>), e gli errori si raccolgono tutti.
/// </summary>
internal static class ParametersReader
{
    public static GameParameters? Read(string fileName, string text, List<ContentError> errors)
    {
        void Report(string field, string code, string detail) =>
            errors.Add(new ContentError(fileName, string.Empty, field, code, detail));

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(text, StrictJson.DocumentOptions);
        }
        catch (JsonException exception)
        {
            Report(string.Empty, ContentErrorCodes.InvalidJson, exception.Message);
            return null;
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                Report(string.Empty, ContentErrorCodes.InvalidShape, "{ \"time\": { … }, \"dungeon\": { … }, \"player\": { … }, \"combat\": { … }, \"progression\": { … }, \"inventory\": { … }, \"interaction\": { … }, \"relay\": { … }, \"face\": { … }, \"enemies\": { … }, \"noise\": { … }, \"death\": { … }, \"knockout\": { … }, \"toasts\": { … }, \"status\": { … }, \"guild\": { … }, \"classPoints\": { … }, \"aggiornamenti\": { … } }");
                return null;
            }

            var before = errors.Count;
            StrictShape.Check(root, typeof(GameParameters), string.Empty, Report);
            if (errors.Count > before)
            {
                return null;
            }

            GameParameters parameters;
            try
            {
                parameters = root.Deserialize<GameParameters>(JsonDefaults.Strict)!;
            }
            catch (JsonException exception)
            {
                Report(StrictJson.FieldOf(exception.Path), ContentErrorCodes.InvalidValue, exception.Message);
                return null;
            }

            RequirePositive(parameters.Time.DayLengthRealMinutes, Path(nameof(GameParameters.Time), nameof(TimeParameters.DayLengthRealMinutes)), Report);
            if (parameters.Time.MorningHour is < 0 or > 23)
            {
                Report(Path(nameof(GameParameters.Time), nameof(TimeParameters.MorningHour)), ContentErrorCodes.OutOfRange,
                    $"{parameters.Time.MorningHour.ToString(CultureInfo.InvariantCulture)} ∉ [0, 23]");
            }

            RequirePositive(parameters.Dungeon.ResetGameMinutes, Path(nameof(GameParameters.Dungeon), nameof(DungeonParameters.ResetGameMinutes)), Report);
            RequirePositive(parameters.Dungeon.ReturnProtectionSeconds, Path(nameof(GameParameters.Dungeon), nameof(DungeonParameters.ReturnProtectionSeconds)), Report);
            CheckFloor(parameters.Dungeon.Floor, Report);
            CheckRest(parameters.Dungeon.Rest, Report);
            RequirePositive(parameters.Dungeon.AltarWaitSeconds, Path(nameof(GameParameters.Dungeon), nameof(DungeonParameters.AltarWaitSeconds)), Report);
            RequirePositive(parameters.Player.MaxHealth, Path(nameof(GameParameters.Player), nameof(PlayerParameters.MaxHealth)), Report);
            RequirePositive(parameters.Player.Damage, Path(nameof(GameParameters.Player), nameof(PlayerParameters.Damage)), Report);
            if (!(parameters.Combat.RemoteReachTolerance >= 0 && double.IsFinite(parameters.Combat.RemoteReachTolerance)))
            {
                Report(Path(nameof(GameParameters.Combat), nameof(CombatParameters.RemoteReachTolerance)), ContentErrorCodes.OutOfRange,
                    $"{parameters.Combat.RemoteReachTolerance.ToString(CultureInfo.InvariantCulture)} ∉ [0, ∞)");
            }

            RequirePositive(parameters.Combat.SheatheAfterSeconds, Path(nameof(GameParameters.Combat), nameof(CombatParameters.SheatheAfterSeconds)), Report);
            if (parameters.Combat.DrawSeconds is not (> 0 and <= CombatParameters.MostDrawSeconds))
            {
                Report(Path(nameof(GameParameters.Combat), nameof(CombatParameters.DrawSeconds)), ContentErrorCodes.OutOfRange,
                    $"{parameters.Combat.DrawSeconds.ToString(CultureInfo.InvariantCulture)} ∉ (0, {CombatParameters.MostDrawSeconds.ToString(CultureInfo.InvariantCulture)}]");
            }

            RequireWithin(parameters.Combat.DrawClearShare, CombatParameters.MostDrawClearShare, nameof(CombatParameters.DrawClearShare));
            if (!(parameters.Combat.DrawGripShare > 0 && parameters.Combat.DrawGripShare < Math.Min(1, parameters.Combat.DrawClearShare)))
            {
                Report(Path(nameof(GameParameters.Combat), nameof(CombatParameters.DrawGripShare)), ContentErrorCodes.OutOfRange,
                    $"{parameters.Combat.DrawGripShare.ToString(CultureInfo.InvariantCulture)} ∉ (0, drawClearShare)");
            }

            RequireWithin(parameters.Combat.HitStopSeconds, CombatParameters.MostHitStopSeconds, nameof(CombatParameters.HitStopSeconds));
            RequireWithin(parameters.Combat.HeavyHitStopSeconds, CombatParameters.MostHitStopSeconds, nameof(CombatParameters.HeavyHitStopSeconds));
            RequireWithin(parameters.Combat.HitCameraDegrees, CombatParameters.MostHitCameraDegrees, nameof(CombatParameters.HitCameraDegrees));
            if (parameters.Combat.AbilitySlots is < 1 or > ClassDef.AbilitySlotCount)
            {
                Report(Path(nameof(GameParameters.Combat), nameof(CombatParameters.AbilitySlots)), ContentErrorCodes.OutOfRange,
                    $"{parameters.Combat.AbilitySlots.ToString(CultureInfo.InvariantCulture)} ∉ [1, {ClassDef.AbilitySlotCount.ToString(CultureInfo.InvariantCulture)}]");
            }

            if (!(parameters.Combat.AimingPace is > 0 and <= 1))
            {
                Report(Path(nameof(GameParameters.Combat), nameof(CombatParameters.AimingPace)), ContentErrorCodes.OutOfRange, $"{parameters.Combat.AimingPace.ToString(CultureInfo.InvariantCulture)} ∉ (0, 1]");
            }

            if (!(parameters.Combat.ChargeSeconds is > 0 and <= CombatParameters.MostChargeSeconds))
            {
                Report(Path(nameof(GameParameters.Combat), nameof(CombatParameters.ChargeSeconds)), ContentErrorCodes.OutOfRange,
                    $"{parameters.Combat.ChargeSeconds.ToString(CultureInfo.InvariantCulture)} ∉ (0, {CombatParameters.MostChargeSeconds.ToString(CultureInfo.InvariantCulture)}]");
            }

            if (!(parameters.Combat.LeastCharge is >= 0 and < 1))
            {
                Report(Path(nameof(GameParameters.Combat), nameof(CombatParameters.LeastCharge)), ContentErrorCodes.OutOfRange, $"{parameters.Combat.LeastCharge.ToString(CultureInfo.InvariantCulture)} ∉ [0, 1)");
            }

            if (!(parameters.Combat.HeldAttackSeconds is > 0 and <= CombatParameters.MostHeldAttackSeconds))
            {
                Report(Path(nameof(GameParameters.Combat), nameof(CombatParameters.HeldAttackSeconds)), ContentErrorCodes.OutOfRange,
                    $"{parameters.Combat.HeldAttackSeconds.ToString(CultureInfo.InvariantCulture)} ∉ (0, {CombatParameters.MostHeldAttackSeconds.ToString(CultureInfo.InvariantCulture)}]");
            }
            else if (!(parameters.Combat.HeldAttackWindowSeconds >= 0 && parameters.Combat.HeldAttackWindowSeconds <= parameters.Combat.HeldAttackSeconds))
            {
                Report(Path(nameof(GameParameters.Combat), nameof(CombatParameters.HeldAttackWindowSeconds)), ContentErrorCodes.OutOfRange,
                    $"{parameters.Combat.HeldAttackWindowSeconds.ToString(CultureInfo.InvariantCulture)} ∉ [0, heldAttackSeconds]");
            }

            if (!(parameters.Combat.SpentSlowdown is >= 1 and <= CombatParameters.MostSpentSlowdown))
            {
                Report(Path(nameof(GameParameters.Combat), nameof(CombatParameters.SpentSlowdown)), ContentErrorCodes.OutOfRange,
                    $"{parameters.Combat.SpentSlowdown.ToString(CultureInfo.InvariantCulture)} ∉ [1, {CombatParameters.MostSpentSlowdown.ToString(CultureInfo.InvariantCulture)}]");
            }

            RequirePositive(parameters.Combat.StrikeTurnRange, Path(nameof(GameParameters.Combat), nameof(CombatParameters.StrikeTurnRange)), Report);
            if (!(parameters.Combat.StrikeTurnArcDegrees is > 0 and <= 360))
            {
                Report(Path(nameof(GameParameters.Combat), nameof(CombatParameters.StrikeTurnArcDegrees)), ContentErrorCodes.OutOfRange,
                    $"{parameters.Combat.StrikeTurnArcDegrees.ToString(CultureInfo.InvariantCulture)} ∉ (0, 360]");
            }

            RequirePositive(parameters.Combat.StrikeTurnDegreesPerSecond, Path(nameof(GameParameters.Combat), nameof(CombatParameters.StrikeTurnDegreesPerSecond)), Report);
            if (!(parameters.Combat.StrikeTurnHoldSeconds is >= 0 and <= CombatParameters.MostHeldAttackSeconds))
            {
                Report(Path(nameof(GameParameters.Combat), nameof(CombatParameters.StrikeTurnHoldSeconds)), ContentErrorCodes.OutOfRange,
                    $"{parameters.Combat.StrikeTurnHoldSeconds.ToString(CultureInfo.InvariantCulture)} ∉ [0, {CombatParameters.MostHeldAttackSeconds.ToString(CultureInfo.InvariantCulture)}]");
            }

            // SNZ-383: il bere e la cura un po' per volta.
            var combat = parameters.Combat;
            if (!(combat.DrinkSeconds is > 0 and <= CombatParameters.MostDrinkSeconds))
            {
                Report(Path(nameof(GameParameters.Combat), nameof(CombatParameters.DrinkSeconds)), ContentErrorCodes.OutOfRange,
                    $"{combat.DrinkSeconds.ToString(CultureInfo.InvariantCulture)} ∉ (0, {CombatParameters.MostDrinkSeconds.ToString(CultureInfo.InvariantCulture)}]");
            }

            if (!(combat.DrinkPace is > 0 and <= 1))
            {
                Report(Path(nameof(GameParameters.Combat), nameof(CombatParameters.DrinkPace)), ContentErrorCodes.OutOfRange, $"{combat.DrinkPace.ToString(CultureInfo.InvariantCulture)} ∉ (0, 1]");
            }

            if (!(combat.PotionHealSeconds is > 0 and <= CombatParameters.MostPotionHealSeconds))
            {
                Report(Path(nameof(GameParameters.Combat), nameof(CombatParameters.PotionHealSeconds)), ContentErrorCodes.OutOfRange,
                    $"{combat.PotionHealSeconds.ToString(CultureInfo.InvariantCulture)} ∉ (0, {CombatParameters.MostPotionHealSeconds.ToString(CultureInfo.InvariantCulture)}]");
            }
            else if (!(combat.PotionHealTickSeconds > 0 && combat.PotionHealTickSeconds <= combat.PotionHealSeconds))
            {
                Report(Path(nameof(GameParameters.Combat), nameof(CombatParameters.PotionHealTickSeconds)), ContentErrorCodes.OutOfRange,
                    $"{combat.PotionHealTickSeconds.ToString(CultureInfo.InvariantCulture)} ∉ (0, potionHealSeconds]");
            }

            void RequireWithin(double value, double most, string name)
            {
                if (!(value >= 0 && value <= most))
                {
                    Report(Path(nameof(GameParameters.Combat), name), ContentErrorCodes.OutOfRange, $"{value.ToString(CultureInfo.InvariantCulture)} ∉ [0, {most.ToString(CultureInfo.InvariantCulture)}]");
                }
            }

            CheckProgression(parameters.Progression, Report);
            RequirePositive(parameters.Inventory.Width, Path(nameof(GameParameters.Inventory), nameof(InventoryParameters.Width)), Report);
            RequirePositive(parameters.Inventory.Height, Path(nameof(GameParameters.Inventory), nameof(InventoryParameters.Height)), Report);
            RequirePositive(parameters.Inventory.GiveDistance, Path(nameof(GameParameters.Inventory), nameof(InventoryParameters.GiveDistance)), Report);
            RequirePositive(parameters.Inventory.PickUpDistance, Path(nameof(GameParameters.Inventory), nameof(InventoryParameters.PickUpDistance)), Report);
            CheckGrades(parameters.Inventory.Grades, Report);
            RequirePositive(parameters.Interaction.Reach, Path(nameof(GameParameters.Interaction), nameof(InteractionParameters.Reach)), Report);
            RequirePositive(parameters.Interaction.WorkReach, Path(nameof(GameParameters.Interaction), nameof(InteractionParameters.WorkReach)), Report);
            CheckRelay(parameters.Relay, Report);
            CheckFace(parameters.Face, Report);
            CheckEnemies(parameters.Enemies, parameters.Noise, Report);
            RequirePositive(parameters.Death.RespawnSeconds, Path(nameof(GameParameters.Death), nameof(DeathParameters.RespawnSeconds)), Report);
            RequirePositive(parameters.Death.CorpseDays, Path(nameof(GameParameters.Death), nameof(DeathParameters.CorpseDays)), Report);
            RequirePositive(parameters.Death.BedClearance, Path(nameof(GameParameters.Death), nameof(DeathParameters.BedClearance)), Report);
            RequirePositive(parameters.Death.VoidDepth, Path(nameof(GameParameters.Death), nameof(DeathParameters.VoidDepth)), Report);
            CheckKnockout(parameters.Knockout, Report);
            CheckToasts(parameters.Toasts, Report);
            CheckCrafting(parameters.Crafting, Report);
            CheckStatus(parameters.Status, Report);
            CheckGuild(parameters.Guild, Report);
            CheckClassPoints(parameters.ClassPoints, Report);
            CheckUpdates(parameters.Updates, Report);
            return errors.Count > before ? null : parameters;
        }
    }

    /// <summary>SNZ-347: i punti non scendono sotto 0, un punto vuole almeno un nemico, e chi muore tiene una parte da 0 a 1.</summary>
    private static void CheckClassPoints(ClassPointsParameters points, Action<string, string, string> report)
    {
        string Field(string name) => Path(nameof(GameParameters.ClassPoints), name);

        foreach (var (value, least, name) in new[]
        {
            (points.PerFloor, 0, nameof(ClassPointsParameters.PerFloor)),
            (points.KillsPerPoint, 1, nameof(ClassPointsParameters.KillsPerPoint)),
            (points.Boss, 0, nameof(ClassPointsParameters.Boss)),
            (points.ExitBonus, 0, nameof(ClassPointsParameters.ExitBonus)),
        })
        {
            if (value < least)
            {
                report(Field(name), ContentErrorCodes.OutOfRange, $"{value.ToString(CultureInfo.InvariantCulture)} ∉ [{least.ToString(CultureInfo.InvariantCulture)}, ∞)");
            }
        }

        if (!(points.DeathShare >= 0 && points.DeathShare <= 1))
        {
            report(Field(nameof(ClassPointsParameters.DeathShare)), ContentErrorCodes.OutOfRange, $"{points.DeathShare.ToString(CultureInfo.InvariantCulture)} ∉ [0, 1]");
        }
    }

    /// <summary>SNZ-364: la bacheca ha almeno un annuncio normale e si prende almeno una quest; i premi non scendono.</summary>
    private static void CheckGuild(GuildParameters guild, Action<string, string, string> report)
    {
        string Field(string name) => Path(nameof(GameParameters.Guild), name);

        foreach (var (value, least, name) in new[]
        {
            (guild.BoardNotices, 1, nameof(GuildParameters.BoardNotices)),
            (guild.BoardBounties, 0, nameof(GuildParameters.BoardBounties)),
            (guild.BoardContracts, 0, nameof(GuildParameters.BoardContracts)),
            (guild.ActivePerPlayer, 1, nameof(GuildParameters.ActivePerPlayer)),
        })
        {
            if (value < least)
            {
                report(Field(name), ContentErrorCodes.OutOfRange, $"{value.ToString(CultureInfo.InvariantCulture)} ∉ [{least.ToString(CultureInfo.InvariantCulture)}, ∞)");
            }
        }

        foreach (var (value, least, name) in new[]
        {
            (guild.CoinsPerDifficultyLevel, 0.0, nameof(GuildParameters.CoinsPerDifficultyLevel)),
            (guild.DeliverPriceShare, 1.0, nameof(GuildParameters.DeliverPriceShare)),
        })
        {
            if (!(value >= least && double.IsFinite(value)))
            {
                report(Field(name), ContentErrorCodes.OutOfRange, $"{value.ToString(CultureInfo.InvariantCulture)} ∉ [{least.ToString(CultureInfo.InvariantCulture)}, ∞)");
            }
        }

        // SNZ-367: che l'oggetto ci sia lo dice QuestBandCheck, coi dati; qui che sia scritto.
        if (string.IsNullOrWhiteSpace(guild.CoinItem))
        {
            report(Field(nameof(GuildParameters.CoinItem)), ContentErrorCodes.InvalidValue, "vuoto: serve l'ID di un oggetto");
        }
    }

    /// <summary>SNZ-340 (ARCHITETTURA §12.4, M-4): i tetti maggiori di 0, e un file non oltre il totale.</summary>
    private static void CheckUpdates(UpdateParameters updates, Action<string, string, string> report)
    {
        static string Field(string name) => $"{GameParameters.UpdatesGroup}.{JsonNamingPolicy.CamelCase.ConvertName(name)}";

        foreach (var (value, name) in new[]
        {
            (updates.MaxManifestBytes, nameof(UpdateParameters.MaxManifestBytes)),
            (updates.MaxFiles, nameof(UpdateParameters.MaxFiles)),
            (updates.MaxFileBytes, nameof(UpdateParameters.MaxFileBytes)),
            (updates.MaxTotalBytes, nameof(UpdateParameters.MaxTotalBytes)),
            (updates.FreeSpaceFactor, nameof(UpdateParameters.FreeSpaceFactor)),
        })
        {
            if (value <= 0)
            {
                report(Field(name), ContentErrorCodes.OutOfRange, $"{value.ToString(CultureInfo.InvariantCulture)} ∉ [1, ∞)");
            }
        }

        if (updates.MaxTotalBytes > 0 && updates.MaxFileBytes > updates.MaxTotalBytes)
        {
            report(Field(nameof(UpdateParameters.MaxFileBytes)), ContentErrorCodes.OutOfRange,
                $"{updates.MaxFileBytes.ToString(CultureInfo.InvariantCulture)} > {GameParameters.UpdatesGroup}.maxTotalBytes");
        }
    }

    /// <summary>SNZ-298: i tempi maggiori di 0, le parti in (0, 1], almeno una carica del gelo, e le cariche insieme non oltre tutto il passo.</summary>
    private static void CheckStatus(StatusParameters status, Action<string, string, string> report)
    {
        string Field(string name) => Path(nameof(GameParameters.Status), name);

        RequirePositive(status.TemperedSeconds, Field(nameof(StatusParameters.TemperedSeconds)), report);
        RequireShare(status.TemperedSlow, Field(nameof(StatusParameters.TemperedSlow)));
        RequirePositive(status.TemperedSlowSeconds, Field(nameof(StatusParameters.TemperedSlowSeconds)), report);
        RequireShare(status.ChillSlowPerStack, Field(nameof(StatusParameters.ChillSlowPerStack)));
        if (status.ChillMaxStacks < 1)
        {
            report(Field(nameof(StatusParameters.ChillMaxStacks)), ContentErrorCodes.OutOfRange, $"{status.ChillMaxStacks.ToString(CultureInfo.InvariantCulture)} < 1");
        }
        else if (status.ChillSlowPerStack * status.ChillMaxStacks > 1)
        {
            report(Field(nameof(StatusParameters.ChillSlowPerStack)), ContentErrorCodes.OutOfRange,
                $"{status.ChillSlowPerStack.ToString(CultureInfo.InvariantCulture)} · {status.ChillMaxStacks.ToString(CultureInfo.InvariantCulture)} > 1");
        }

        RequirePositive(status.ChillSeconds, Field(nameof(StatusParameters.ChillSeconds)), report);
        RequirePositive(status.BossFreezeSeconds, Field(nameof(StatusParameters.BossFreezeSeconds)), report);
        RequirePositive(status.BossTemperedSeconds, Field(nameof(StatusParameters.BossTemperedSeconds)), report);
        RequireShare(status.BossTauntShare, Field(nameof(StatusParameters.BossTauntShare)));

        void RequireShare(double value, string field)
        {
            if (!(value > 0 && value <= 1))
            {
                report(field, ContentErrorCodes.OutOfRange, $"{value.ToString(CultureInfo.InvariantCulture)} ∉ (0, 1]");
            }
        }
    }

    /// <summary>SNZ-269: almeno una riga, la durata maggiore di 0, la dissolvenza non oltre la durata e il ritardo non negativo.</summary>
    private static void CheckToasts(ToastParameters toasts, Action<string, string, string> report)
    {
        string Field(string name) => Path(nameof(GameParameters.Toasts), name);

        if (toasts.MaxLines < 1)
        {
            report(Field(nameof(ToastParameters.MaxLines)), ContentErrorCodes.OutOfRange, $"{toasts.MaxLines} < 1");
        }

        RequirePositive(toasts.Seconds, Field(nameof(ToastParameters.Seconds)), report);
        if (!(toasts.FadeSeconds >= 0 && toasts.FadeSeconds <= toasts.Seconds))
        {
            report(Field(nameof(ToastParameters.FadeSeconds)), ContentErrorCodes.OutOfRange, $"{toasts.FadeSeconds.ToString(CultureInfo.InvariantCulture)} ∉ [0, {toasts.Seconds.ToString(CultureInfo.InvariantCulture)}]");
        }

        if (!(toasts.StaggerSeconds >= 0))
        {
            report(Field(nameof(ToastParameters.StaggerSeconds)), ContentErrorCodes.OutOfRange, $"{toasts.StaggerSeconds.ToString(CultureInfo.InvariantCulture)} < 0");
        }
    }

    /// <summary>
    /// SNZ-273: l'esperienza del lavoro a mano ha un numero per grado, mai sotto 0 e mai sotto quello del grado prima; quella del clic è maggiore di 0.
    /// SNZ-274: i punteggi dei gradi, il risparmio della fusione e i numeri delle fasi.
    /// </summary>
    private static void CheckCrafting(CraftingParameters crafting, Action<string, string, string> report)
    {
        var field = Path(nameof(GameParameters.Crafting), nameof(CraftingParameters.GradeExperience));
        var count = ItemGrades.All.Count;
        if (crafting.GradeExperience.Count != count)
        {
            report(field, ContentErrorCodes.OutOfRange,
                $"{crafting.GradeExperience.Count.ToString(CultureInfo.InvariantCulture)} numeri: ne serve uno per grado, {count.ToString(CultureInfo.InvariantCulture)} ({string.Join(", ", ItemGrades.All.Select(ItemGrades.Name))})");
        }

        var previous = 0;
        for (var index = 0; index < crafting.GradeExperience.Count; index++)
        {
            if (crafting.GradeExperience[index] < previous)
            {
                report($"{field}[{index.ToString(CultureInfo.InvariantCulture)}]", ContentErrorCodes.OutOfRange,
                    $"{crafting.GradeExperience[index].ToString(CultureInfo.InvariantCulture)} ∉ [{previous.ToString(CultureInfo.InvariantCulture)}, ∞): un grado non dà meno di quello prima");
            }

            previous = Math.Max(previous, crafting.GradeExperience[index]);
        }

        RequirePositive(crafting.QuickCraftExperience, Path(nameof(GameParameters.Crafting), nameof(CraftingParameters.QuickCraftExperience)), report);
        CheckGradeScores(crafting.GradeMinScores, report);
        CheckSavings(crafting.SmeltSavings, nameof(CraftingParameters.SmeltSavings), report);
        CheckSavings(crafting.GrindSavings, nameof(CraftingParameters.GrindSavings), report);
        CheckExtraBottleChance(crafting.ExtraBottleChance, report);
        CheckHandwork(crafting.Handwork, report);
    }

    /// <summary>SNZ-274: un punteggio per grado; il primo 0 (il Comune è il pavimento), poi sempre più alti, fino a 100.</summary>
    private static void CheckGradeScores(IReadOnlyList<int> scores, Action<string, string, string> report)
    {
        var field = Path(nameof(GameParameters.Crafting), nameof(CraftingParameters.GradeMinScores));
        var count = ItemGrades.All.Count;
        if (scores.Count != count)
        {
            report(field, ContentErrorCodes.OutOfRange,
                $"{scores.Count.ToString(CultureInfo.InvariantCulture)} numeri: ne serve uno per grado, {count.ToString(CultureInfo.InvariantCulture)} ({string.Join(", ", ItemGrades.All.Select(ItemGrades.Name))})");
            return;
        }

        for (var index = 0; index < scores.Count; index++)
        {
            var least = index == 0 ? 0 : scores[index - 1] + 1;
            var most = index == 0 ? 0 : 100;
            if (scores[index] < least || scores[index] > most)
            {
                report($"{field}[{index.ToString(CultureInfo.InvariantCulture)}]", ContentErrorCodes.OutOfRange,
                    $"{scores[index].ToString(CultureInfo.InvariantCulture)} ∉ [{least.ToString(CultureInfo.InvariantCulture)}, {most.ToString(CultureInfo.InvariantCulture)}]"
                    + (index == 0 ? ": il Comune comincia da 0" : ": un grado comincia più in alto di quello prima"));
            }
        }
    }

    /// <summary>
    /// SNZ-274: i gradini del risparmio, coi punteggi da 1 a 100 e le parti in (0, 30%], gli uni e le altre sempre più alti. SNZ-281: lo stesso
    /// per quelli del mortaio.
    /// </summary>
    private static void CheckSavings(IReadOnlyList<SmeltSavingParameters> savings, string name, Action<string, string, string> report)
    {
        var field = Path(nameof(GameParameters.Crafting), name);
        for (var index = 0; index < savings.Count; index++)
        {
            var step = $"{field}[{index.ToString(CultureInfo.InvariantCulture)}]";
            if (savings[index] is not { } saving)
            {
                report(step, ContentErrorCodes.InvalidValue, "un gradino, non null");
                continue;
            }

            var least = index > 0 && savings[index - 1] is { } before ? before.MinScore + 1 : 1;
            if (saving.MinScore < least || saving.MinScore > 100)
            {
                report($"{step}.{Path(nameof(SmeltSavingParameters.MinScore))}", ContentErrorCodes.OutOfRange,
                    $"{saving.MinScore.ToString(CultureInfo.InvariantCulture)} ∉ [{least.ToString(CultureInfo.InvariantCulture)}, 100]");
            }

            var leastShare = index > 0 && savings[index - 1] is { } previous ? previous.Share : 0;
            if (!(saving.Share > leastShare && saving.Share <= CraftingParameters.MostSmeltSaving))
            {
                report($"{step}.{Path(nameof(SmeltSavingParameters.Share))}", ContentErrorCodes.OutOfRange,
                    $"{saving.Share.ToString(CultureInfo.InvariantCulture)} ∉ ({leastShare.ToString(CultureInfo.InvariantCulture)}, {CraftingParameters.MostSmeltSaving.ToString(CultureInfo.InvariantCulture)}]");
            }
        }
    }

    /// <summary>SNZ-281: una sorte per grado, fra 0 e 1, mai sotto quella del grado prima.</summary>
    private static void CheckExtraBottleChance(IReadOnlyList<double> chances, Action<string, string, string> report)
    {
        var field = Path(nameof(GameParameters.Crafting), nameof(CraftingParameters.ExtraBottleChance));
        var count = ItemGrades.All.Count;
        if (chances.Count != count)
        {
            report(field, ContentErrorCodes.OutOfRange,
                $"{chances.Count.ToString(CultureInfo.InvariantCulture)} numeri: ne serve uno per grado, {count.ToString(CultureInfo.InvariantCulture)} ({string.Join(", ", ItemGrades.All.Select(ItemGrades.Name))})");
        }

        var previous = 0.0;
        for (var index = 0; index < chances.Count; index++)
        {
            if (!(chances[index] >= previous && chances[index] <= 1))
            {
                report($"{field}[{index.ToString(CultureInfo.InvariantCulture)}]", ContentErrorCodes.OutOfRange,
                    $"{chances[index].ToString(CultureInfo.InvariantCulture)} ∉ [{previous.ToString(CultureInfo.InvariantCulture)}, 1]: un grado non dà meno di quello prima");
            }

            previous = double.IsFinite(chances[index]) ? Math.Max(previous, chances[index]) : previous;
        }
    }

    /// <summary>
    /// SNZ-274: i tempi maggiori di 0, le parti e le fasce dentro i loro intervalli, i pesi da 1 e il punteggio «buono» fra 1 e 99. SNZ-281: lo
    /// stesso per il mortaio, il calderone e l'alambicco, coi colori degli stadi <c>#rrggbb</c>.
    /// </summary>
    private static void CheckHandwork(HandworkParameters handwork, Action<string, string, string> report)
    {
        string Field(params string[] names) => Path([nameof(GameParameters.Crafting), nameof(CraftingParameters.Handwork), .. names]);

        RequirePositive(handwork.StepSeconds, Field(nameof(HandworkParameters.StepSeconds)), report);
        RequirePositive(handwork.NoticeSeconds, Field(nameof(HandworkParameters.NoticeSeconds)), report);
        RequirePositive(handwork.ResultSeconds, Field(nameof(HandworkParameters.ResultSeconds)), report);
        if (handwork.GoodScore is < 1 or > 99)
        {
            report(Field(nameof(HandworkParameters.GoodScore)), ContentErrorCodes.OutOfRange, $"{handwork.GoodScore.ToString(CultureInfo.InvariantCulture)} ∉ [1, 99]");
        }

        var smelt = handwork.Smelt;
        const string Smelt = nameof(HandworkParameters.Smelt);
        RequirePositive(smelt.BellowsSeconds, Field(Smelt, nameof(HandworkSmeltParameters.BellowsSeconds)), report);
        Share(smelt.HeatPerPress, Field(Smelt, nameof(HandworkSmeltParameters.HeatPerPress)), open: true);
        RequirePositive(smelt.HeatLossPerSecond, Field(Smelt, nameof(HandworkSmeltParameters.HeatLossPerSecond)), report);
        Range(smelt.Band, Field(Smelt, nameof(HandworkSmeltParameters.Band)), 0, 1);
        RequirePositive(smelt.PourSeconds, Field(Smelt, nameof(HandworkSmeltParameters.PourSeconds)), report);
        RequirePositive(smelt.PourPerSecond, Field(Smelt, nameof(HandworkSmeltParameters.PourPerSecond)), report);
        if (Range(smelt.PourGood, Field(Smelt, nameof(HandworkSmeltParameters.PourGood)), 0, double.MaxValue))
        {
            Range(smelt.PourPerfect, Field(Smelt, nameof(HandworkSmeltParameters.PourPerfect)), smelt.PourGood[0], smelt.PourGood[1]);
        }

        Share(smelt.BandShare, Field(Smelt, nameof(HandworkSmeltParameters.BandShare)), open: false);
        RequirePositive(smelt.Weight, Field(Smelt, nameof(HandworkSmeltParameters.Weight)), report);

        var hammer = handwork.Hammer;
        const string Hammer = nameof(HandworkParameters.Hammer);
        RequirePositive(hammer.RingSeconds, Field(Hammer, nameof(HandworkHammerParameters.RingSeconds)), report);
        RequirePositive(hammer.PauseSeconds, Field(Hammer, nameof(HandworkHammerParameters.PauseSeconds)), report);
        RequirePositive(hammer.Perfect, Field(Hammer, nameof(HandworkHammerParameters.Perfect)), report);
        if (!(hammer.Good > hammer.Perfect && hammer.Good <= hammer.RingSeconds))
        {
            report(Field(Hammer, nameof(HandworkHammerParameters.Good)), ContentErrorCodes.OutOfRange,
                $"{hammer.Good.ToString(CultureInfo.InvariantCulture)} ∉ (perfect, ringSeconds]");
        }

        RequirePositive(hammer.Weight, Field(Hammer, nameof(HandworkHammerParameters.Weight)), report);

        var quench = handwork.Quench;
        const string Quench = nameof(HandworkParameters.Quench);
        RequirePositive(quench.CoolSeconds, Field(Quench, nameof(HandworkQuenchParameters.CoolSeconds)), report);
        if (!(quench.StrawSeconds > 0 && quench.StrawSeconds < quench.CoolSeconds))
        {
            report(Field(Quench, nameof(HandworkQuenchParameters.StrawSeconds)), ContentErrorCodes.OutOfRange,
                $"{quench.StrawSeconds.ToString(CultureInfo.InvariantCulture)} ∉ (0, coolSeconds)");
        }

        RequirePositive(quench.PerfectSeconds, Field(Quench, nameof(HandworkQuenchParameters.PerfectSeconds)), report);
        RequirePositive(quench.GoodSeconds, Field(Quench, nameof(HandworkQuenchParameters.GoodSeconds)), report);
        RequirePositive(quench.HoldSeconds, Field(Quench, nameof(HandworkQuenchParameters.HoldSeconds)), report);
        Share(quench.TimingShare, Field(Quench, nameof(HandworkQuenchParameters.TimingShare)), open: false);
        RequirePositive(quench.Weight, Field(Quench, nameof(HandworkQuenchParameters.Weight)), report);

        var sequence = handwork.Sequence;
        const string Sequence = nameof(HandworkParameters.Sequence);
        RequirePositive(sequence.PromptSeconds, Field(Sequence, nameof(HandworkSequenceParameters.PromptSeconds)), report);
        RequirePositive(sequence.PauseSeconds, Field(Sequence, nameof(HandworkSequenceParameters.PauseSeconds)), report);
        if (!(sequence.PerfectShare is > 0 and < 1))
        {
            report(Field(Sequence, nameof(HandworkSequenceParameters.PerfectShare)), ContentErrorCodes.OutOfRange,
                $"{sequence.PerfectShare.ToString(CultureInfo.InvariantCulture)} ∉ (0, 1)");
        }

        RequirePositive(sequence.Weight, Field(Sequence, nameof(HandworkSequenceParameters.Weight)), report);

        var grind = handwork.Grind;
        const string Grind = nameof(HandworkParameters.Grind);
        RequirePositive(grind.BeatSeconds, Field(Grind, nameof(HandworkGrindParameters.BeatSeconds)), report);
        RequirePositive(grind.Perfect, Field(Grind, nameof(HandworkGrindParameters.Perfect)), report);
        if (!(grind.Good > grind.Perfect && grind.Good < grind.BeatSeconds / 2))
        {
            report(Field(Grind, nameof(HandworkGrindParameters.Good)), ContentErrorCodes.OutOfRange,
                $"{grind.Good.ToString(CultureInfo.InvariantCulture)} ∉ (perfect, beatSeconds / 2)");
        }

        RequirePositive(grind.PourSeconds, Field(Grind, nameof(HandworkGrindParameters.PourSeconds)), report);
        RequirePositive(grind.Stages, Field(Grind, nameof(HandworkGrindParameters.Stages)), report);
        RequirePositive(grind.Weight, Field(Grind, nameof(HandworkGrindParameters.Weight)), report);

        var brew = handwork.Brew;
        const string Brew = nameof(HandworkParameters.Brew);
        RequirePositive(brew.StageSeconds, Field(Brew, nameof(HandworkBrewParameters.StageSeconds)), report);
        Share(brew.HeatPerPress, Field(Brew, nameof(HandworkBrewParameters.HeatPerPress)), open: true);
        RequirePositive(brew.HeatLossPerSecond, Field(Brew, nameof(HandworkBrewParameters.HeatLossPerSecond)), report);
        if (brew.Bands is not { } bands)
        {
            report(Field(Brew, nameof(HandworkBrewParameters.Bands)), ContentErrorCodes.MissingField, "le tre fasce: low, medium, high");
        }
        else
        {
            Range(bands.Low, Field(Brew, nameof(HandworkBrewParameters.Bands), nameof(HandworkBrewBands.Low)), 0, 1);
            Range(bands.Medium, Field(Brew, nameof(HandworkBrewParameters.Bands), nameof(HandworkBrewBands.Medium)), 0, 1);
            Range(bands.High, Field(Brew, nameof(HandworkBrewParameters.Bands), nameof(HandworkBrewBands.High)), 0, 1);
        }

        if (Range(brew.StirTurnsPerSecond, Field(Brew, nameof(HandworkBrewParameters.StirTurnsPerSecond)), 0, double.MaxValue) && !(brew.StirTurnsPerSecond[0] > 0))
        {
            report(Field(Brew, nameof(HandworkBrewParameters.StirTurnsPerSecond)), ContentErrorCodes.OutOfRange,
                $"{brew.StirTurnsPerSecond[0].ToString(CultureInfo.InvariantCulture)} ≤ 0: la mescolata giusta comincia sopra 0");
        }

        RequirePositive(brew.StirSmoothSeconds, Field(Brew, nameof(HandworkBrewParameters.StirSmoothSeconds)), report);
        Share(brew.HeatShare, Field(Brew, nameof(HandworkBrewParameters.HeatShare)), open: false);
        if (brew.Colors.Count != BrewPhaseDef.MostStages || !brew.Colors.All(Daylight.IsColor))
        {
            report(Field(Brew, nameof(HandworkBrewParameters.Colors)), ContentErrorCodes.InvalidValue,
                $"{BrewPhaseDef.MostStages.ToString(CultureInfo.InvariantCulture)} × #rrggbb, uno per stadio");
        }

        RequirePositive(brew.Weight, Field(Brew, nameof(HandworkBrewParameters.Weight)), report);

        var distill = handwork.Distill;
        const string Distill = nameof(HandworkParameters.Distill);
        if (distill.HeadSeconds.Count != 2 || !(distill.HeadSeconds[0] > 0 && distill.HeadSeconds[0] <= distill.HeadSeconds[1] && double.IsFinite(distill.HeadSeconds[1])))
        {
            var text = string.Join(", ", distill.HeadSeconds.Select(value => value.ToString(CultureInfo.InvariantCulture)));
            report(Field(Distill, nameof(HandworkDistillParameters.HeadSeconds)), ContentErrorCodes.OutOfRange, $"[{text}]: due numeri, 0 < da ≤ a");
        }

        RequirePositive(distill.CutPerfect, Field(Distill, nameof(HandworkDistillParameters.CutPerfect)), report);
        if (!(distill.CutGood > distill.CutPerfect))
        {
            report(Field(Distill, nameof(HandworkDistillParameters.CutGood)), ContentErrorCodes.OutOfRange,
                $"{distill.CutGood.ToString(CultureInfo.InvariantCulture)} ∉ (cutPerfect, ∞)");
        }

        if (!(distill.HeartSeconds > distill.CutGood))
        {
            report(Field(Distill, nameof(HandworkDistillParameters.HeartSeconds)), ContentErrorCodes.OutOfRange,
                $"{distill.HeartSeconds.ToString(CultureInfo.InvariantCulture)} ∉ (cutGood, ∞)");
        }

        if (!(distill.CutTimeout > distill.CutGood))
        {
            report(Field(Distill, nameof(HandworkDistillParameters.CutTimeout)), ContentErrorCodes.OutOfRange,
                $"{distill.CutTimeout.ToString(CultureInfo.InvariantCulture)} ∉ (cutGood, ∞)");
        }

        RequirePositive(distill.FillPerSecond, Field(Distill, nameof(HandworkDistillParameters.FillPerSecond)), report);
        if (Range(distill.FillGood, Field(Distill, nameof(HandworkDistillParameters.FillGood)), 0, double.MaxValue))
        {
            Range(distill.FillPerfect, Field(Distill, nameof(HandworkDistillParameters.FillPerfect)), distill.FillGood[0], distill.FillGood[1]);
        }

        if (!(distill.CutShare is >= 0 and <= 0.5))
        {
            report(Field(Distill, nameof(HandworkDistillParameters.CutShare)), ContentErrorCodes.OutOfRange,
                $"{distill.CutShare.ToString(CultureInfo.InvariantCulture)} ∉ [0, 0.5]: due tagli, e il resto al riempimento");
        }

        RequirePositive(distill.Weight, Field(Distill, nameof(HandworkDistillParameters.Weight)), report);

        // Una parte: in (0, 1] se «open», se no in [0, 1].
        void Share(double value, string field, bool open)
        {
            if (!(open ? value is > 0 and <= 1 : value is >= 0 and <= 1))
            {
                report(field, ContentErrorCodes.OutOfRange, $"{value.ToString(CultureInfo.InvariantCulture)} ∉ {(open ? "(0, 1]" : "[0, 1]")}");
            }
        }

        // Un intervallo [da, a]: due numeri, da < a, dentro [least, most]. Vero se va bene.
        bool Range(IReadOnlyList<double> range, string field, double least, double most)
        {
            if (range.Count != 2 || !(range[0] >= least && range[0] < range[1] && range[1] <= most))
            {
                var text = string.Join(", ", range.Select(value => value.ToString(CultureInfo.InvariantCulture)));
                var bound = most == double.MaxValue ? "∞)" : $"{most.ToString(CultureInfo.InvariantCulture)}]";
                report(field, ContentErrorCodes.OutOfRange, $"[{text}]: due numeri, da < a, dentro [{least.ToString(CultureInfo.InvariantCulture)}, {bound}");
                return false;
            }

            return true;
        }
    }

    /// <summary>SNZ-272: per ogni tipo un bonus per grado, nell'ordine dei gradi, mai sotto 0 e mai sotto quello del grado prima.</summary>
    private static void CheckGrades(ItemGradeParameters grades, Action<string, string, string> report)
    {
        Check(grades.WeaponDamage, nameof(ItemGradeParameters.WeaponDamage));
        Check(grades.ArmorDamageReduction, nameof(ItemGradeParameters.ArmorDamageReduction));
        CheckFactors(grades.PotionPower, nameof(ItemGradeParameters.PotionPower));
        CheckFactors(grades.PotionDuration, nameof(ItemGradeParameters.PotionDuration));

        // SNZ-281: un moltiplicatore per grado, da 1, mai sotto quello del grado prima.
        void CheckFactors(IReadOnlyList<double> factors, string name)
        {
            var field = Path(nameof(GameParameters.Inventory), nameof(InventoryParameters.Grades), name);
            var count = ItemGrades.All.Count;
            if (factors.Count != count)
            {
                report(field, ContentErrorCodes.OutOfRange,
                    $"{factors.Count.ToString(CultureInfo.InvariantCulture)} numeri: ne serve uno per grado, {count.ToString(CultureInfo.InvariantCulture)} ({string.Join(", ", ItemGrades.All.Select(ItemGrades.Name))})");
            }

            var previous = 1.0;
            for (var index = 0; index < factors.Count; index++)
            {
                if (!(factors[index] >= previous && double.IsFinite(factors[index])))
                {
                    report($"{field}[{index.ToString(CultureInfo.InvariantCulture)}]", ContentErrorCodes.OutOfRange,
                        $"{factors[index].ToString(CultureInfo.InvariantCulture)} ∉ [{previous.ToString(CultureInfo.InvariantCulture)}, ∞): da 1, e un grado non dà meno di quello prima");
                }

                previous = double.IsFinite(factors[index]) ? Math.Max(previous, factors[index]) : previous;
            }
        }

        void Check(IReadOnlyList<int> bonuses, string name)
        {
            var field = Path(nameof(GameParameters.Inventory), nameof(InventoryParameters.Grades), name);
            var count = ItemGrades.All.Count;
            if (bonuses.Count != count)
            {
                report(field, ContentErrorCodes.OutOfRange,
                    $"{bonuses.Count.ToString(CultureInfo.InvariantCulture)} numeri: ne serve uno per grado, {count.ToString(CultureInfo.InvariantCulture)} ({string.Join(", ", ItemGrades.All.Select(ItemGrades.Name))})");
            }

            var previous = 0;
            for (var index = 0; index < bonuses.Count; index++)
            {
                if (bonuses[index] < previous)
                {
                    report($"{field}[{index.ToString(CultureInfo.InvariantCulture)}]", ContentErrorCodes.OutOfRange,
                        $"{bonuses[index].ToString(CultureInfo.InvariantCulture)} ∉ [{previous.ToString(CultureInfo.InvariantCulture)}, ∞): un grado non dà meno di quello prima");
                }

                previous = Math.Max(previous, bonuses[index]);
            }
        }
    }

    /// <summary>SNZ-203: tempi e distanza maggiori di 0, le parti della vita e dell'andatura in (0, 1], e i nemici fra le scelte ammesse.</summary>
    private static void CheckKnockout(KnockoutParameters knockout, Action<string, string, string> report)
    {
        string Field(string name) => Path(nameof(GameParameters.Knockout), name);

        RequirePositive(knockout.Seconds, Field(nameof(KnockoutParameters.Seconds)), report);
        RequirePositive(knockout.RescueSeconds, Field(nameof(KnockoutParameters.RescueSeconds)), report);
        RequirePositive(knockout.RescueReach, Field(nameof(KnockoutParameters.RescueReach)), report);
        RequireShare(knockout.RescueHealthShare, Field(nameof(KnockoutParameters.RescueHealthShare)));
        RequireShare(knockout.CrawlShare, Field(nameof(KnockoutParameters.CrawlShare)));
        if (!KnockoutParameters.EnemyChoices.Contains(knockout.Enemies))
        {
            report(Field(nameof(KnockoutParameters.Enemies)), ContentErrorCodes.OutOfRange, $"{knockout.Enemies} ∉ {{{string.Join(", ", KnockoutParameters.EnemyChoices)}}}");
        }

        void RequireShare(double value, string field)
        {
            if (!(value > 0 && value <= 1))
            {
                report(field, ContentErrorCodes.OutOfRange, $"{value.ToString(CultureInfo.InvariantCulture)} ∉ (0, 1]");
            }
        }
    }

    /// <summary>T-014: il raggio maggiore di 0 (SNZ-348: soglie ed esperienza non ci sono più).</summary>
    private static void CheckProgression(ProgressionParameters progression, Action<string, string, string> report)
    {
        if (!double.IsFinite(progression.ShareRadius) || progression.ShareRadius <= 0)
        {
            report(Path(nameof(GameParameters.Progression), nameof(ProgressionParameters.ShareRadius)), ContentErrorCodes.OutOfRange,
                $"{progression.ShareRadius.ToString(CultureInfo.InvariantCulture)} ∉ (0, ∞)");
        }
    }

    /// <summary>R-3: l'indirizzo vuoto o un IPv4 (non 0.0.0.0), le porte da 1 a 65535 e diverse, i tempi maggiori di 0 (anche il tetto del gruppo, SNZ-405).</summary>
    private static void CheckRelay(RelayParameters relay, Action<string, string, string> report)
    {
        string Field(string name) => Path(nameof(GameParameters.Relay), name);

        if (relay.Address.Length > 0
            && (!System.Net.IPAddress.TryParse(relay.Address, out var address)
                || address.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork
                || address.Equals(System.Net.IPAddress.Any)
                || !string.Equals(address.ToString(), relay.Address, StringComparison.Ordinal)))
        {
            report(Field(nameof(RelayParameters.Address)), ContentErrorCodes.InvalidValue, $"«{relay.Address}»: un IPv4 come 203.0.113.7, o vuoto");
        }

        foreach (var (port, name) in new[] { (relay.ClientPort, nameof(RelayParameters.ClientPort)), (relay.ControlPort, nameof(RelayParameters.ControlPort)) })
        {
            if (port is < 1 or > 65535)
            {
                report(Field(name), ContentErrorCodes.OutOfRange, $"{port.ToString(CultureInfo.InvariantCulture)} ∉ [1, 65535]");
            }
        }

        if (relay.ClientPort == relay.ControlPort)
        {
            report(Field(nameof(RelayParameters.ControlPort)), ContentErrorCodes.OutOfRange,
                $"{relay.ControlPort.ToString(CultureInfo.InvariantCulture)}: diversa da relay.clientPort");
        }

        RequirePositive(relay.DirectAttemptSeconds, Field(nameof(RelayParameters.DirectAttemptSeconds)), report);
        RequirePositive(relay.OpenTimeoutSeconds, Field(nameof(RelayParameters.OpenTimeoutSeconds)), report);
        RequirePositive(relay.PollSeconds, Field(nameof(RelayParameters.PollSeconds)), report);
        RequirePositive(relay.GatherSeconds, Field(nameof(RelayParameters.GatherSeconds)), report);
    }

    /// <summary>SNZ-147: tempi e distanza maggiori di 0, il battito più lungo non prima del più corto, almeno due bocche diverse per parlare.</summary>
    /// <summary>SNZ-21: i nemici e i rumori. Le parti fra 0 e 1, i tempi e le distanze maggiori di 0, i raggi dei rumori 0 o più.</summary>
    private static void CheckEnemies(EnemyParameters enemies, NoiseParameters noise, Action<string, string, string> report)
    {
        string Enemy(string name) => Path(nameof(GameParameters.Enemies), name);
        string Sound(string name) => Path(nameof(GameParameters.Noise), name);

        Share(enemies.WalkShare, Enemy(nameof(EnemyParameters.WalkShare)), least: false);
        RequirePositive(enemies.ArriveDistance, Enemy(nameof(EnemyParameters.ArriveDistance)), report);
        RequirePositive(enemies.AlertSeconds, Enemy(nameof(EnemyParameters.AlertSeconds)), report);
        RequirePositive(enemies.SearchSeconds, Enemy(nameof(EnemyParameters.SearchSeconds)), report);
        RequirePositive(enemies.WindupSeconds, Enemy(nameof(EnemyParameters.WindupSeconds)), report);
        RequirePositive(enemies.CorpseSeconds, Enemy(nameof(EnemyParameters.CorpseSeconds)), report);
        Radius(enemies.LootSpread, Enemy(nameof(EnemyParameters.LootSpread)));
        Share(enemies.AttackReach, Enemy(nameof(EnemyParameters.AttackReach)), least: false);
        RequirePositive(enemies.CorpseDays, Enemy(nameof(EnemyParameters.CorpseDays)), report);
        RequirePositive(enemies.FadeSeconds, Enemy(nameof(EnemyParameters.FadeSeconds)), report);
        CheckAwareness(enemies.Awareness, report);
        Radius(noise.Step, Sound(nameof(NoiseParameters.Step)));
        Radius(noise.Run, Sound(nameof(NoiseParameters.Run)));
        Radius(noise.Dash, Sound(nameof(NoiseParameters.Dash)));
        Radius(noise.Landing, Sound(nameof(NoiseParameters.Landing)));
        Radius(noise.Blow, Sound(nameof(NoiseParameters.Blow)));
        Radius(noise.Impact, Sound(nameof(NoiseParameters.Impact)));
        Share(noise.CrouchShare, Sound(nameof(NoiseParameters.CrouchShare)), least: true);
        Share(noise.WallShare, Sound(nameof(NoiseParameters.WallShare)), least: true);

        void Share(double value, string field, bool least)
        {
            if (!(value <= 1 && (least ? value >= 0 : value > 0)))
            {
                report(field, ContentErrorCodes.OutOfRange, $"{value.ToString(CultureInfo.InvariantCulture)} ∉ {(least ? "[0, 1]" : "(0, 1]")}");
            }
        }

        void Radius(double value, string field)
        {
            if (!(value is >= 0 and <= 200))
            {
                report(field, ContentErrorCodes.OutOfRange, $"{value.ToString(CultureInfo.InvariantCulture)} ∉ [0, 200]");
            }
        }
    }

    /// <summary>SNZ-222: l'icona dei nemici. Piena alla fine dell'allerta fra 0 e quella dell'indagine, questa fra 0 e meno di 1, la distanza maggiore di 0.</summary>
    private static void CheckAwareness(EnemyAwarenessParameters awareness, Action<string, string, string> report)
    {
        string Field(string name) => Path(nameof(GameParameters.Enemies), nameof(EnemyParameters.Awareness), name);

        if (!(awareness.AlertFill >= 0 && awareness.AlertFill <= awareness.InvestigateFill))
        {
            report(Field(nameof(EnemyAwarenessParameters.AlertFill)), ContentErrorCodes.OutOfRange, $"{awareness.AlertFill.ToString(CultureInfo.InvariantCulture)} ∉ [0, investigateFill]");
        }

        if (!(awareness.InvestigateFill is >= 0 and < 1))
        {
            report(Field(nameof(EnemyAwarenessParameters.InvestigateFill)), ContentErrorCodes.OutOfRange, $"{awareness.InvestigateFill.ToString(CultureInfo.InvariantCulture)} ∉ [0, 1)");
        }

        RequirePositive(awareness.ShowDistance, Field(nameof(EnemyAwarenessParameters.ShowDistance)), report);
    }

    /// <summary>SNZ-171: la stanza di riposo, coi suoi numeri nei loro intervalli.</summary>
    private static void CheckRest(DungeonRestParameters rest, Action<string, string, string> report)
    {
        void Require(bool isValid, double value, string name, string range)
        {
            if (!isValid)
            {
                report(Path(nameof(GameParameters.Dungeon), nameof(DungeonParameters.Rest), name), ContentErrorCodes.OutOfRange,
                    $"{value.ToString(CultureInfo.InvariantCulture)} ∉ {range}");
            }
        }

        Require(rest.HealthSharePerSecond is > 0 and <= 1, rest.HealthSharePerSecond, nameof(DungeonRestParameters.HealthSharePerSecond), "(0, 1]");
        Require(rest.CooldownRate >= 1 && double.IsFinite(rest.CooldownRate), rest.CooldownRate, nameof(DungeonRestParameters.CooldownRate), "[1, ∞)");
        Require(rest.ConfirmSeconds > 0 && double.IsFinite(rest.ConfirmSeconds), rest.ConfirmSeconds, nameof(DungeonRestParameters.ConfirmSeconds), "(0, ∞)");
    }

    /// <summary>SNZ-39: i conteggi del piano coerenti fra loro, le probabilità fra 0 e 1; SNZ-186: le percentuali fra 0 e 100.</summary>
    private static void CheckFloor(DungeonFloorParameters floor, Action<string, string, string> report)
    {
        string Field(string name) => Path(nameof(GameParameters.Dungeon), nameof(DungeonParameters.Floor), name);

        void Require(bool isValid, int value, string name, string range)
        {
            if (!isValid)
            {
                report(Field(name), ContentErrorCodes.OutOfRange, $"{value.ToString(CultureInfo.InvariantCulture)} ∉ {range}");
            }
        }

        Require(floor.Rooms >= 1, floor.Rooms, nameof(DungeonFloorParameters.Rooms), "[1, ∞)");
        Require(floor.MainPathMin >= 1, floor.MainPathMin, nameof(DungeonFloorParameters.MainPathMin), "[1, ∞)");
        Require(floor.MainPathMax >= floor.MainPathMin && floor.MainPathMax <= floor.Rooms, floor.MainPathMax, nameof(DungeonFloorParameters.MainPathMax), "[mainPathMin, rooms]");
        Require(floor.DeviationsMin >= 0, floor.DeviationsMin, nameof(DungeonFloorParameters.DeviationsMin), "[0, ∞)");
        Require(
            floor.DeviationsMax >= floor.DeviationsMin && (floor.DeviationsMax >= 1 || floor.MainPathMin >= floor.Rooms),
            floor.DeviationsMax,
            nameof(DungeonFloorParameters.DeviationsMax),
            "[deviationsMin, ∞), e almeno 1 se mainPathMin < rooms");
        Require(floor.SecretZones >= 0, floor.SecretZones, nameof(DungeonFloorParameters.SecretZones), "[0, ∞)");
        Require(floor.FightStreak >= 1, floor.FightStreak, nameof(DungeonFloorParameters.FightStreak), "[1, ∞)");
        foreach (var (value, name) in new[]
        {
            (floor.EnemyChance, nameof(DungeonFloorParameters.EnemyChance)),
            (floor.LootChance, nameof(DungeonFloorParameters.LootChance)),
            (floor.BreakableChance, nameof(DungeonFloorParameters.BreakableChance)),
        })
        {
            if (!(value is >= 0.0 and <= 1.0))
            {
                report(Field(name), ContentErrorCodes.OutOfRange, $"{value.ToString(CultureInfo.InvariantCulture)} ∉ [0, 1]");
            }
        }

        // SNZ-186: le percentuali del passaggio graduale fra due temi.
        foreach (var share in floor.ThemeBlend.Where(share => share is < 0 or > 100))
        {
            report(Field(nameof(DungeonFloorParameters.ThemeBlend)), ContentErrorCodes.OutOfRange, $"{share.ToString(CultureInfo.InvariantCulture)} ∉ [0, 100]");
        }
    }

    private static void CheckFace(FaceParameters face, Action<string, string, string> report)
    {
        string Field(string name) => Path(nameof(GameParameters.Face), name);

        foreach (var (value, name) in new[]
        {
            (face.BlinkMinSeconds, nameof(FaceParameters.BlinkMinSeconds)), (face.BlinkSeconds, nameof(FaceParameters.BlinkSeconds)),
            (face.BrowSeconds, nameof(FaceParameters.BrowSeconds)), (face.TalkMouthSeconds, nameof(FaceParameters.TalkMouthSeconds)),
            (face.HurtSeconds, nameof(FaceParameters.HurtSeconds)), (face.VisibleDistance, nameof(FaceParameters.VisibleDistance)),
            (face.MaxSeconds, nameof(FaceParameters.MaxSeconds)), (face.RequestSeconds, nameof(FaceParameters.RequestSeconds)),
            (face.ActionLeastSeconds, nameof(FaceParameters.ActionLeastSeconds)), (face.HighFallMeters, nameof(FaceParameters.HighFallMeters)),
        })
        {
            RequirePositive(value, Field(name), report);
        }

        if (!(face.BlinkMaxSeconds >= face.BlinkMinSeconds && double.IsFinite(face.BlinkMaxSeconds)))
        {
            report(Field(nameof(FaceParameters.BlinkMaxSeconds)), ContentErrorCodes.OutOfRange,
                $"{face.BlinkMaxSeconds.ToString(CultureInfo.InvariantCulture)} ∉ [{face.BlinkMinSeconds.ToString(CultureInfo.InvariantCulture)}, ∞)");
        }

        if (!(face.LowHealthShare is >= 0 and <= 1))
        {
            report(Field(nameof(FaceParameters.LowHealthShare)), ContentErrorCodes.OutOfRange, $"{face.LowHealthShare.ToString(CultureInfo.InvariantCulture)} ∉ [0, 1]");
        }

        if (face.TalkMouths.Count < 2 || face.TalkMouths.Any(string.IsNullOrEmpty) || face.TalkMouths.Distinct(StringComparer.Ordinal).Count() != face.TalkMouths.Count)
        {
            report(Field(nameof(FaceParameters.TalkMouths)), ContentErrorCodes.InvalidValue, "almeno due pose diverse della bocca");
        }
    }

    private static void RequireNotNegative(int value, string field, Action<string, string, string> report)
    {
        if (value < 0)
        {
            report(field, ContentErrorCodes.OutOfRange, $"{value.ToString(CultureInfo.InvariantCulture)} ∉ [0, ∞)");
        }
    }

    private static void RequirePositive(int value, string field, Action<string, string, string> report)
    {
        if (value <= 0)
        {
            report(field, ContentErrorCodes.OutOfRange, $"{value.ToString(CultureInfo.InvariantCulture)} ∉ [1, ∞)");
        }
    }

    private static void RequirePositive(double value, string field, Action<string, string, string> report)
    {
        if (!(value > 0 && double.IsFinite(value)))
        {
            report(field, ContentErrorCodes.OutOfRange, $"{value.ToString(CultureInfo.InvariantCulture)} ∉ (0, ∞)");
        }
    }

    /// <summary>Il percorso JSON di un parametro, coi nomi delle proprietà C# nella forma del file (camelCase).</summary>
    private static string Path(params string[] names) =>
        string.Join('.', names.Select(JsonNamingPolicy.CamelCase.ConvertName));
}
