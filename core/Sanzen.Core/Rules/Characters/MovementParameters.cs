using System.Text.Json;
using Sanzen.Core.Common;

namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// I parametri del movimento (RNF-05). PROVVISORIO: finché T-002 (SNZ-2) non porta
/// <c>gioco/dati/parametri.json</c> e il suo caricamento, la velocità sta nel file unico
/// <see cref="ProvisionalFile"/> di <c>gioco/dati/</c>, con lo stesso percorso
/// (<c>player.moveSpeed</c>); allora il valore passa in <c>parametri.json</c> e questo file sparisce.
/// </summary>
public sealed record MovementParameters(float MoveSpeed)
{
    /// <summary>Il file provvisorio, in <c>gioco/dati/</c>.</summary>
    public const string ProvisionalFile = "parametri_provvisori.json";

    /// <summary>Codice d'errore di un parametro mancante o non valido (la UI: <c>error.parameter_invalid</c>).</summary>
    public const string InvalidParameter = "parameter_invalid";

    private const string MoveSpeedPath = "player.moveSpeed";

    /// <summary>Legge <c>{ "player": { "moveSpeed": n } }</c>, con n maggiore di zero.</summary>
    public static Result<MovementParameters> FromJson(string json)
    {
        ParametersFile? file;
        try
        {
            file = JsonSerializer.Deserialize<ParametersFile>(json, JsonDefaults.Strict);
        }
        catch (JsonException exception)
        {
            return Invalid($"{MoveSpeedPath} non si legge: {exception.Message}");
        }

        var speed = file?.Player.MoveSpeed;
        if (speed is not { } value || !float.IsFinite(value) || value <= 0f)
        {
            return Invalid($"{MoveSpeedPath} deve essere un numero maggiore di zero (letto: {speed?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "niente"})");
        }

        return Result<MovementParameters>.Success(new MovementParameters(value));
    }

    private static Result<MovementParameters> Invalid(string detail) =>
        Result<MovementParameters>.Failure([new Error(InvalidParameter, detail)]);

    private sealed record ParametersFile(PlayerSection Player);

    private sealed record PlayerSection(float MoveSpeed);
}
