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

                // Le righe vanno da 1 senza buchi, così ogni numero di giocatori ha la sua.
                Require(row.Players == index + 1, $"{field}.players", $"{Text(row.Players)} ≠ {Text(index + 1)}: le righe vanno da 1, una per numero di giocatori");
                Require(row.HealthMultiplier >= 1, $"{field}.healthMultiplier", $"{Text(row.HealthMultiplier)} ∉ [1, ∞)");
                Require(row.EnemyCountMultiplier >= 1, $"{field}.enemyCountMultiplier", $"{Text(row.EnemyCountMultiplier)} ∉ [1, ∞)");
            }

            for (var index = 0; index < table.Density.Count; index++)
            {
                var band = table.Density[index];
                var field = $"density[{index.ToString(CultureInfo.InvariantCulture)}]";
                Require(band.Floors.Count == 2 && band.From >= 1 && band.To >= band.From && band.To <= BiomeDef.MostFloors, $"{field}.floors",
                    $"[da, a] con 1 ≤ da ≤ a ≤ {Text(BiomeDef.MostFloors)}");
                Require(band.EnemiesPerPoint.Count == 2 && band.Fewest >= 1 && band.Most >= band.Fewest, $"{field}.enemiesPerPoint", "[min, max] con 1 ≤ min ≤ max");
                Require(band.EnemyChance is >= 0 and <= 1, $"{field}.enemyChance", $"{Text(band.EnemyChance)} ∉ [0, 1]");
                for (var other = 0; other < index; other++)
                {
                    var earlier = table.Density[other];
                    Require(band.To < earlier.From || band.From > earlier.To, $"{field}.floors",
                        $"i piani [{Text(band.From)}, {Text(band.To)}] stanno anche in density[{Text(other)}]");
                }
            }

            Require(table.SpreadMeters >= 0, "spreadMeters", $"{Text(table.SpreadMeters)} ∉ [0, ∞)");
        }
    }

    private static string Text(double value) => value.ToString(CultureInfo.InvariantCulture);
}
