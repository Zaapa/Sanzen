using System.Numerics;

namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// Quanto va veloce chi si muove, passo dopo passo (SNZ-111): da un'andatura all'altra si passa in un attimo, non di
/// colpo. Chi parte parte già alla velocità di chi cammina, e chi lascia i tasti si ferma subito, come prima: qui c'è solo
/// ciò che la velocità ha in più, o in meno. Tiene anche il tempo del colpo, durante il quale non si corre.
/// </summary>
public sealed class Pace
{
    // In metri: meno di così non dice da che parte si va.
    private const float LeastMove = 0.005f;

    // Si corre davvero se si fa almeno questa parte della strada: salendo una scala di 45° se ne fanno sette decimi.
    private const float LeastMovedShare = 0.6f;

    // In gradi: chi preme proprio al limite corre, anche se l'arrotondamento lo porta un filo oltre.
    private const float LookMargin = 1f;

    private float _fromWalking;
    private float _strikeLeft;
    private float _seconds;
    private bool _slidesBack;

    /// <summary>La velocità dell'ultimo passo, in metri al secondo.</summary>
    public float Speed { get; private set; }

    /// <summary>Vero se nell'ultimo passo si è corso davvero (SNZ-119): chi corre contro un muro no, chi sale una scala sì.</summary>
    public bool IsRunning { get; private set; }

    /// <summary>L'andatura dell'ultimo passo.</summary>
    public Gait Gait { get; private set; }

    /// <summary>È partito un colpo: fino alla fine non si corre, e da subito non si scivola. Un altro colpo fa ripartire il tempo.</summary>
    public void Strike(MovementParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        _strikeLeft = parameters.StrikeSeconds;
        IsRunning = false;
    }

    /// <summary>Per <paramref name="seconds"/> si va al più al passo: è appena partito un dash (SNZ-113), e il fiato torna un poco dopo la fine.</summary>
    public void Tire(float seconds) => _strikeLeft = MathF.Max(_strikeLeft, seconds);

    /// <summary>L'ospite l'ha rimesso indietro: si riparte al più dal passo, e non dalla velocità dello slancio che non c'è più.</summary>
    public void PutBack() => _fromWalking = MathF.Min(0f, _fromWalking);

    /// <summary>In questo passo, di <paramref name="seconds"/>, la velocità l'ha data uno slancio (<see cref="Impulse"/>) o un salto (<see cref="Jump"/>): quando finisce si riparte da lì.</summary>
    public void Follow(float speed, MovementParameters parameters, float seconds)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        (Gait, IsRunning, _slidesBack) = (Gait.Crouch, false, false);
        Speed = speed;
        _strikeLeft = MathF.Max(0f, _strikeLeft - seconds);
        _fromWalking = speed - parameters.MoveSpeed;
    }

    /// <summary>
    /// Dove si è andati davvero nel passo appena fatto. Contro un muro si scorre, e chi preme di lato può finire
    /// all'indietro rispetto a dove guarda: lì non si corre, come se l'avesse chiesto, finché il muro lo porta di là.
    /// </summary>
    /// <param name="moved">Lo spostamento, sul piano del mondo.</param>
    /// <param name="lookYaw">Dove si guarda.</param>
    /// <param name="parameters">I parametri del movimento.</param>
    public void Moved(Vector2 moved, float lookYaw, MovementParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        _slidesBack = moved.Length() > LeastMove && Movement.DegreesFromLook(moved, lookYaw) > parameters.RunMaxDegrees + LookMargin;
        IsRunning = Gait == Gait.Run && moved.Length() >= LeastMovedShare * Speed * _seconds;
    }

    /// <summary>
    /// La velocità di questo passo, per <see cref="Movement.Velocity"/>; camminando è proprio
    /// <see cref="MovementParameters.MoveSpeed"/>, al bit.
    /// </summary>
    /// <param name="input">L'intenzione, in coordinate dello schermo; zero da fermi.</param>
    /// <param name="wantsToRun">Il comando della corsa è premuto.</param>
    /// <param name="parameters">I parametri del movimento.</param>
    /// <param name="seconds">Quanto dura il passo.</param>
    /// <param name="isLow">Si è accovacciati (<see cref="Posture.IsLow"/>): si va piano in ogni direzione.</param>
    /// <param name="readsMap">Si tiene in mano la mappa del dungeon (SNZ-243): si va al passo della mappa, e non si corre.</param>
    public float Step(Vector2 input, bool wantsToRun, MovementParameters parameters, float seconds, bool isLow = false, bool readsMap = false)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        Gait = isLow ? Gait.Crouch : readsMap ? Gait.Map : Movement.GaitOf(input, wantsToRun && !_slidesBack, _strikeLeft > 0f, parameters);
        _strikeLeft = MathF.Max(0f, _strikeLeft - seconds);
        var wanted = parameters.SpeedOf(Gait) - parameters.MoveSpeed;
        var most = parameters.GaitAcceleration * seconds;
        // Con la mappa in mano si rallenta subito (SNZ-243): nessuno la legge di corsa.
        _fromWalking = Gait == Gait.Map || MathF.Abs(wanted - _fromWalking) <= most ? wanted : _fromWalking + MathF.CopySign(most, wanted - _fromWalking);
        _seconds = seconds;
        return Speed = parameters.MoveSpeed + _fromWalking;
    }
}
