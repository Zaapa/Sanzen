using System.Globalization;
using System.Text.Json;
using Sanzen.Core.Common;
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
                Report(string.Empty, ContentErrorCodes.InvalidShape, "{ \"time\": { … }, \"dungeon\": { … }, \"player\": { … }, \"inventory\": { … } }");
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
            RequirePositive(parameters.Dungeon.ResetGameMinutes, Path(nameof(GameParameters.Dungeon), nameof(DungeonParameters.ResetGameMinutes)), Report);
            RequirePositive(parameters.Player.MaxHealth, Path(nameof(GameParameters.Player), nameof(PlayerParameters.MaxHealth)), Report);
            RequirePositive(parameters.Inventory.Slots, Path(nameof(GameParameters.Inventory), nameof(InventoryParameters.Slots)), Report);
            RequirePositive(parameters.Inventory.MaxStack, Path(nameof(GameParameters.Inventory), nameof(InventoryParameters.MaxStack)), Report);
            RequirePositive(parameters.Inventory.GiveDistance, Path(nameof(GameParameters.Inventory), nameof(InventoryParameters.GiveDistance)), Report);
            return errors.Count > before ? null : parameters;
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
