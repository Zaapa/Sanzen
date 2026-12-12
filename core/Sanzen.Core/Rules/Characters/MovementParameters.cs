using System.Globalization;
using System.Text.Json;
using Sanzen.Core.Common;

namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// I parametri del movimento (RNF-05). PROVVISORIO: finché T-002 (SNZ-2) non porta
/// <c>gioco/dati/parametri.json</c> e il suo caricamento, la velocità sta nel file unico
/// <see cref="ProvisionalFile"/> di <c>gioco/dati/</c>, con lo stesso percorso
/// (<c>player.moveSpeed</c>); allora il valore passa in <c>parametri.json</c> e questo file sparisce.
/// </summary>
/// <param name="MoveSpeed">La velocità di chi cammina, in metri al secondo; su una scala è misurata lungo la salita.</param>
/// <param name="Gravity">Quanto accelera chi cade, in metri al secondo per secondo (SNZ-110).</param>
/// <param name="MaxFallSpeed">La velocità massima di chi cade.</param>
/// <param name="MaxSlopeDegrees">Fino a che pendenza si cammina: oltre è un muro. Le scale stanno più basse (ARCHITETTURA §7.5).</param>
public sealed record MovementParameters(float MoveSpeed, float Gravity, float MaxFallSpeed, float MaxSlopeDegrees)
{
    /// <summary>Il file provvisorio, in <c>gioco/dati/</c>.</summary>
    public const string ProvisionalFile = "parametri_provvisori.json";

    /// <summary>Codice d'errore di un parametro mancante o non valido (la UI: <c>error.parameter_invalid</c>).</summary>
    public const string InvalidParameter = "parameter_invalid";

    private const string MoveSpeedPath = "player.moveSpeed";

    /// <summary>La pendenza massima in metri di salita per metro in orizzontale.</summary>
    public float MaxClimb { get; } = MathF.Tan(MaxSlopeDegrees * MathF.PI / 180f);

    /// <summary>Legge la sezione <c>player</c>: numeri maggiori di zero, e la pendenza sotto i 90°.</summary>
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

        var player = file?.Player;
        (string Path, float? Value, float Below)[] read =
        [
            (MoveSpeedPath, player?.MoveSpeed, float.PositiveInfinity),
            ("player.gravity", player?.Gravity, float.PositiveInfinity),
            ("player.maxFallSpeed", player?.MaxFallSpeed, float.PositiveInfinity),
            ("player.maxSlopeDegrees", player?.MaxSlopeDegrees, 90f),
        ];
        foreach (var (path, value, below) in read)
        {
            if (value is not { } number || !(number > 0f && number < below))
            {
                return Invalid($"{path} deve essere un numero maggiore di zero e minore di {below.ToString(CultureInfo.InvariantCulture)} (letto: {value?.ToString(CultureInfo.InvariantCulture) ?? "niente"})");
            }
        }

        return Result<MovementParameters>.Success(new MovementParameters(read[0].Value!.Value, read[1].Value!.Value, read[2].Value!.Value, read[3].Value!.Value));
    }

    private static Result<MovementParameters> Invalid(string detail) =>
        Result<MovementParameters>.Failure([new Error(InvalidParameter, detail)]);

    private sealed record ParametersFile(PlayerSection Player);

    private sealed record PlayerSection(float? MoveSpeed = null, float? Gravity = null, float? MaxFallSpeed = null, float? MaxSlopeDegrees = null);
}
