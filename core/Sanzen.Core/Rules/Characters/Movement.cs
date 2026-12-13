using System.Numerics;

namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// Il movimento del personaggio (T-004): dall'intenzione del giocatore, in coordinate dello schermo,
/// alla velocità nel mondo. Non conosce né i tasti né il controller: l'intenzione arriva già letta,
/// così la stessa regola servirà all'ospite per controllare il movimento dei client (T-010).
/// Il mondo è il piano orizzontale di Godot: <c>X</c> del vettore è la X del mondo, <c>Y</c> è la Z.
/// </summary>
public static class Movement
{
    private const float SnapMargin = 0.1f;

    /// <summary>
    /// Porta una direzione dello schermo (X a destra, Y in basso) sul piano del mondo, ruotandola
    /// con l'imbardata della camera: «su» va lontano dalla camera, «destra» alla destra della camera.
    /// La lunghezza resta la stessa.
    /// </summary>
    public static Vector2 ScreenToWorld(Vector2 screen, float cameraYaw)
    {
        var (sin, cos) = MathF.SinCos(cameraYaw);
        return new Vector2(
            (screen.X * cos) + (screen.Y * sin),
            (screen.Y * cos) - (screen.X * sin));
    }

    /// <summary>
    /// La velocità nel mondo: ogni intenzione che non è nulla muove alla velocità del parametro,
    /// nella sua direzione (le diagonali della tastiera non sono più veloci, la levetta inclinata
    /// a metà non è più lenta). Senza intenzione il personaggio sta fermo.
    /// </summary>
    public static Vector2 Velocity(Vector2 input, float cameraYaw, float moveSpeed)
    {
        if (input == Vector2.Zero)
        {
            return Vector2.Zero;
        }

        return Vector2.Normalize(ScreenToWorld(input, cameraYaw)) * moveSpeed;
    }

    /// <summary>Quanti gradi ci sono, da 0 a 180, fra dove si guarda e <paramref name="way"/>, una direzione sul piano del mondo.</summary>
    public static float DegreesFromLook(Vector2 way, float lookYaw)
    {
        var ahead = ScreenToWorld(new Vector2(0f, -1f), lookYaw);
        return MathF.Atan2(MathF.Abs((ahead.X * way.Y) - (ahead.Y * way.X)), Vector2.Dot(ahead, way)) * 180f / MathF.PI;
    }

    /// <summary>
    /// L'andatura di chi si muove (SNZ-111). Si corre tenendo il comando, in avanti e di lato fino a
    /// <see cref="MovementParameters.RunMaxDegrees"/> da dove si guarda; all'indietro, da fermi e durante un colpo no.
    /// </summary>
    /// <param name="input">L'intenzione, in coordinate dello schermo: «su» è in avanti.</param>
    /// <param name="wantsToRun">Il comando della corsa è premuto.</param>
    /// <param name="isStriking">C'è un colpo in corso.</param>
    /// <param name="parameters">I parametri del movimento.</param>
    public static Gait GaitOf(Vector2 input, bool wantsToRun, bool isStriking, MovementParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        if (!wantsToRun || isStriking || input == Vector2.Zero)
        {
            return Gait.Walk;
        }

        var fromAhead = MathF.Atan2(MathF.Abs(input.X), -input.Y) * 180f / MathF.PI;
        return fromAhead <= parameters.RunMaxDegrees ? Gait.Run : Gait.Walk;
    }

    /// <summary>
    /// La velocità in verticale dopo <paramref name="seconds"/> secondi (SNZ-110): a terra zero, per aria si cade sempre
    /// più in fretta, al più a <see cref="MovementParameters.MaxFallSpeed"/>. Non si salta: in su non si va mai, neanche
    /// con la spinta di una salita finita di colpo.
    /// </summary>
    public static float FallVelocity(float current, bool onGround, MovementParameters parameters, float seconds)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return onGround ? 0f : MathF.Max(MathF.Min(current, 0f) - (parameters.Gravity * seconds), -parameters.MaxFallSpeed);
    }

    /// <summary>
    /// Quanto sotto i piedi si cerca il pavimento in un passo lungo <paramref name="seconds"/>, per restarci attaccati
    /// scendendo: quanto scende la pendenza massima a quella velocità, più un margine. Vale a ogni velocità.
    /// </summary>
    public static float GroundSnap(float speed, MovementParameters parameters, float seconds)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        return (speed * seconds * parameters.MaxClimb) + SnapMargin;
    }
}
