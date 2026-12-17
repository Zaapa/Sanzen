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
/// <param name="RunSpeed">La velocità di chi corre (SNZ-111), non più piano di chi cammina.</param>
/// <param name="RunMaxDegrees">Fin dove si corre, in gradi da dove si guarda: 90 è di lato, oltre è all'indietro e si cammina.</param>
/// <param name="GaitAcceleration">Quanto in fretta si passa da un'andatura all'altra, in metri al secondo per secondo.</param>
/// <param name="StrikeSeconds">Quanto dura un colpo: per quel tempo non si corre.</param>
/// <param name="StandHeight">Quanto è alto il corpo in piedi, in metri: ciò che urta (SNZ-112).</param>
/// <param name="CrouchHeight">E da accovacciati, per il corpo che urta e per quello che si colpisce, su ogni PC; più basso che in piedi.</param>
/// <param name="CrouchSpeed">La velocità da accovacciati, non più in fretta di chi cammina.</param>
/// <param name="Slide">La scivolata di chi corre (SNZ-119): in media non va più in fretta della corsa.</param>
/// <param name="Dash">Il dash (SNZ-113): in proporzione alla corsa di quel personaggio, come la scivolata.</param>
/// <param name="Jump">Il salto (SNZ-118): quanto in alto, le tolleranze sul comando e quanto si corregge in aria.</param>
/// <param name="Gravity">Quanto accelera chi cade, in metri al secondo per secondo (SNZ-110).</param>
/// <param name="MaxFallSpeed">La velocità massima di chi cade.</param>
/// <param name="MaxSlopeDegrees">Fino a che pendenza si cammina: oltre è un muro. Le scale stanno più basse (ARCHITETTURA §7.5).</param>
/// <param name="MapSpeed">La velocità di chi cammina con la mappa del dungeon in mano (SNZ-243), non più in fretta di chi cammina.</param>
public sealed record MovementParameters(
    float MoveSpeed, float RunSpeed, float RunMaxDegrees, float GaitAcceleration, float StrikeSeconds, float StandHeight, float CrouchHeight, float CrouchSpeed, ImpulseShape Slide, ImpulseShape Dash, JumpShape Jump, float Gravity, float MaxFallSpeed, float MaxSlopeDegrees, float MapSpeed)
{
    /// <summary>Il file provvisorio, in <c>gioco/dati/</c>.</summary>
    public const string ProvisionalFile = "parametri_provvisori.json";

    /// <summary>Codice d'errore di un parametro mancante o non valido (la UI: <c>error.parameter_invalid</c>).</summary>
    public const string InvalidParameter = "parameter_invalid";

    private const string MoveSpeedPath = "player.moveSpeed";

    /// <summary>La pendenza massima in metri di salita per metro in orizzontale.</summary>
    public float MaxClimb { get; } = MathF.Tan(MaxSlopeDegrees * MathF.PI / 180f);

    /// <summary>Quanto è alto il corpo, in piedi o abbassato.</summary>
    public float HeightOf(bool isLow) => isLow ? CrouchHeight : StandHeight;

    /// <summary>La velocità di un'andatura, in metri al secondo.</summary>
    public float SpeedOf(Gait gait) => gait switch
    {
        Gait.Run => RunSpeed,
        Gait.Crouch => CrouchSpeed,
        Gait.Map => MapSpeed,
        _ => MoveSpeed,
    };

    /// <summary>Legge la sezione <c>player</c>: numeri maggiori di zero, la pendenza sotto i 90°, la corsa non più piano del passo, chi si abbassa più basso e non più veloce, chi legge la mappa non più veloce del passo, la scivolata in media non più in fretta della corsa, e il dash che frena e non si schiva oltre la sua fine.</summary>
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
            ("player.runSpeed", player?.RunSpeed, float.PositiveInfinity),
            ("player.runMaxDegrees", player?.RunMaxDegrees, 180f),
            ("player.gaitAcceleration", player?.GaitAcceleration, float.PositiveInfinity),
            ("player.strikeSeconds", player?.StrikeSeconds, float.PositiveInfinity),
            ("player.standHeight", player?.StandHeight, float.PositiveInfinity),
            ("player.crouchHeight", player?.CrouchHeight, float.PositiveInfinity),
            ("player.crouchSpeed", player?.CrouchSpeed, float.PositiveInfinity),
            ("player.slideStartShare", player?.SlideStartShare, float.PositiveInfinity),
            ("player.slideEndShare", player?.SlideEndShare, float.PositiveInfinity),
            ("player.slideSeconds", player?.SlideSeconds, float.PositiveInfinity),
            ("player.slideRestSeconds", player?.SlideRestSeconds, float.PositiveInfinity),
            ("player.dashStartShare", player?.DashStartShare, float.PositiveInfinity),
            ("player.dashEndShare", player?.DashEndShare, float.PositiveInfinity),
            ("player.dashSeconds", player?.DashSeconds, float.PositiveInfinity),
            ("player.dashRestSeconds", player?.DashRestSeconds, float.PositiveInfinity),
            ("player.dashWalkSeconds", player?.DashWalkSeconds, float.PositiveInfinity),
            ("player.dashDodgeSeconds", player?.DashDodgeSeconds, float.PositiveInfinity),
            ("player.jumpHeight", player?.JumpHeight, float.PositiveInfinity),
            ("player.jumpEarlySeconds", player?.JumpEarlySeconds, float.PositiveInfinity),
            ("player.jumpLateSeconds", player?.JumpLateSeconds, float.PositiveInfinity),
            ("player.airAcceleration", player?.AirAcceleration, float.PositiveInfinity),
            ("player.gravity", player?.Gravity, float.PositiveInfinity),
            ("player.maxFallSpeed", player?.MaxFallSpeed, float.PositiveInfinity),
            ("player.maxSlopeDegrees", player?.MaxSlopeDegrees, 90f),
            ("player.mapSpeed", player?.MapSpeed, float.PositiveInfinity),
        ];
        foreach (var (path, value, below) in read)
        {
            if (value is not { } number || !(number > 0f && number < below))
            {
                return Invalid($"{path} deve essere un numero maggiore di zero e minore di {below.ToString(CultureInfo.InvariantCulture)} (letto: {value?.ToString(CultureInfo.InvariantCulture) ?? "niente"})");
            }
        }

        float[] values = [.. read.Select(one => one.Value!.Value)];
        var parameters = new MovementParameters(
            values[0], values[1], values[2], values[3], values[4], values[5], values[6], values[7],
            new ImpulseShape(values[8], values[9], values[10], values[11]),
            new ImpulseShape(values[12], values[13], values[14], values[15], values[16], values[17], Interrupts: true),
            new JumpShape(values[18], values[19], values[20], values[21]), values[22], values[23], values[24], values[25]);
        return parameters.RunSpeed < parameters.MoveSpeed ? Invalid("player.runSpeed non può essere minore di player.moveSpeed")
            : parameters.CrouchHeight >= parameters.StandHeight ? Invalid("player.crouchHeight deve essere minore di player.standHeight")
            : parameters.CrouchSpeed > parameters.MoveSpeed ? Invalid("player.crouchSpeed non può essere maggiore di player.moveSpeed")
            : parameters.MapSpeed > parameters.MoveSpeed ? Invalid("player.mapSpeed non può essere maggiore di player.moveSpeed")
            : parameters.Slide.EndShare > parameters.Slide.StartShare ? Invalid("player.slideEndShare non può essere maggiore di player.slideStartShare")
            : parameters.Slide.StartShare + parameters.Slide.EndShare > 2f ? Invalid("player.slideStartShare e player.slideEndShare insieme non possono passare 2: scivolando si andrebbe più in fretta che correndo")
            : parameters.Dash.EndShare > parameters.Dash.StartShare ? Invalid("player.dashEndShare non può essere maggiore di player.dashStartShare")
            : parameters.Dash.DodgeSeconds > parameters.Dash.Seconds ? Invalid("player.dashDodgeSeconds non può essere maggiore di player.dashSeconds")
            : Result<MovementParameters>.Success(parameters);
    }

    private static Result<MovementParameters> Invalid(string detail) =>
        Result<MovementParameters>.Failure([new Error(InvalidParameter, detail)]);

    private sealed record ParametersFile(PlayerSection Player);

    private sealed record PlayerSection(
        float? MoveSpeed = null,
        float? RunSpeed = null,
        float? RunMaxDegrees = null,
        float? GaitAcceleration = null,
        float? StrikeSeconds = null,
        float? StandHeight = null,
        float? CrouchHeight = null,
        float? CrouchSpeed = null,
        float? SlideStartShare = null,
        float? SlideEndShare = null,
        float? SlideSeconds = null,
        float? SlideRestSeconds = null,
        float? DashStartShare = null,
        float? DashEndShare = null,
        float? DashSeconds = null,
        float? DashRestSeconds = null,
        float? DashWalkSeconds = null,
        float? DashDodgeSeconds = null,
        float? JumpHeight = null,
        float? JumpEarlySeconds = null,
        float? JumpLateSeconds = null,
        float? AirAcceleration = null,
        float? Gravity = null,
        float? MaxFallSpeed = null,
        float? MaxSlopeDegrees = null,
        float? MapSpeed = null);
}
