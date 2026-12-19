using System.Globalization;
using System.Text.Json;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Data.Parameters;

/// <summary>
/// La lettura di <c>difficolta_giocatori.json</c> (SNZ-22), severa come quella degli altri dati (<see cref="StrictShape"/>): gli errori
/// nominano il percorso del campo (es. <c>perPlayers[1].healthMultiplier</c>) e si raccolgono tutti, e un errore ferma l'avvio.
/// </summary>
public static class PlayerDifficultyReader
{
    /// <summary>La tabella letta; <c>null</c> se ci sono errori, che stanno in <paramref name="errors"/>.</summary>
    public static PlayerDifficulty? Read(string text, List<ContentError> errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        var before = errors.Count;
        PlayerDifficulty? data = null;
        try
        {
            using var document = JsonDocument.Parse(text ?? string.Empty, StrictJson.DocumentOptions);
            if (document.RootElement.ValueKind != JsonValueKind.Object)
            {
                Report(string.Empty, ContentErrorCodes.InvalidShape, "{ \"perPlayers\": [ … ], \"density\": [ … ], \"spreadMeters\": … }");
                return null;
            }

            StrictShape.Check(document.RootElement, typeof(PlayerDifficulty), string.Empty, Report);
            if (errors.Count > before)
            {
                return null;
            }

            data = document.RootElement.Deserialize<PlayerDifficulty>(JsonDefaults.Strict);
        }
        catch (JsonException exception)
        {
            Report(StrictJson.FieldOf(exception.Path), ContentErrorCodes.InvalidJson, exception.Message);
            return null;
        }

        if (data is null)
        {
            Report(string.Empty, ContentErrorCodes.InvalidShape, "null");
            return null;
        }

        Check(data);
        return errors.Count > before ? null : data;

        void Report(string field, string code, string detail) => errors.Add(new ContentError(PlayerDifficulty.FileName, string.Empty, field, code, detail));

        void Require(bool allowed, string field, string detail)
        {
            if (!allowed)
            {
                Report(field, ContentErrorCodes.OutOfRange, detail);
            }
        }

        void Check(PlayerDifficulty table)
        {
            Require(table.PerPlayers.Count > 0, "perPlayers", "almeno una riga, quella di 1 giocatore");
            for (var index = 0; index < table.PerPlayers.Count; index++)
            {
                var row = table.PerPlayers[index];
                var field = $"perPlayers[{index.ToString(CultureInfo.InvariantCulture)}]";
                if (row is null)
                {
                    Report(field, ContentErrorCodes.InvalidValue, "null");
                    continue;
                }

                // Le righe vanno da 1 senza buchi, così ogni numero di giocatori ha la sua.
                Require(row.Players == index + 1, $"{field}.players", $"{Text(row.Players)} ≠ {Text(index + 1)}: le righe vanno da 1, una per numero di giocatori");
                Require(row.HealthMultiplier is >= 1 and <= PlayerDifficulty.MostMultiplier, $"{field}.healthMultiplier", $"{Text(row.HealthMultiplier)} ∉ [1, {Text(PlayerDifficulty.MostMultiplier)}]");
                Require(row.EnemyCountMultiplier is >= 1 and <= PlayerDifficulty.MostMultiplier, $"{field}.enemyCountMultiplier", $"{Text(row.EnemyCountMultiplier)} ∉ [1, {Text(PlayerDifficulty.MostMultiplier)}]");
            }

            for (var index = 0; index < table.Density.Count; index++)
            {
                var band = table.Density[index];
                var field = $"density[{index.ToString(CultureInfo.InvariantCulture)}]";
                if (band?.Floors is null || band.EnemiesPerPoint is null)
                {
                    Report(band is null ? field : $"{field}.{(band.Floors is null ? "floors" : "enemiesPerPoint")}", ContentErrorCodes.InvalidValue, "null");
                    continue;
                }
                Require(band.Floors.Count == 2 && band.From >= 1 && band.To >= band.From && band.To <= BiomeDef.MostFloors, $"{field}.floors",
                    $"[da, a] con 1 ≤ da ≤ a ≤ {Text(BiomeDef.MostFloors)}");
                Require(band.EnemiesPerPoint.Count == 2 && band.Fewest >= 1 && band.Most >= band.Fewest && band.Most <= PlayerDifficulty.MostEnemiesPerPoint,
                    $"{field}.enemiesPerPoint", $"[min, max] con 1 ≤ min ≤ max ≤ {Text(PlayerDifficulty.MostEnemiesPerPoint)}");
                Require(band.EnemyChance is >= 0 and <= 1, $"{field}.enemyChance", $"{Text(band.EnemyChance)} ∉ [0, 1]");
                for (var other = 0; other < index; other++)
                {
                    if (table.Density[other] is not { Floors: not null } earlier)
                    {
                        continue;
                    }

                    Require(band.To < earlier.From || band.From > earlier.To, $"{field}.floors",
                        $"i piani [{Text(band.From)}, {Text(band.To)}] stanno anche in density[{Text(other)}]");
                }
            }

            Require(table.SpreadMeters is >= 0 and <= PlayerDifficulty.MostSpreadMeters, "spreadMeters", $"{Text(table.SpreadMeters)} ∉ [0, {Text(PlayerDifficulty.MostSpreadMeters)}]");
        }
    }

    private static string Text(double value) => value.ToString(CultureInfo.InvariantCulture);
}
