using Godot;

namespace Sanzen.UI;

/// <summary>
/// Il solo padrone del puntatore (T-067, ARCHITETTURA §7.3, A-36): nessun altro tocca <see cref="Input.MouseMode"/>.
/// Sta nella scena di gioco, quindi c'è solo in partita: nei menu il puntatore è libero. Lo prende quando la
/// finestra ha il fuoco e nessuna schermata è aperta, cioè nessun controllo dell'interfaccia ha il focus, come
/// per il personaggio e per i colpi. Mentre si gioca lo restituisce il menu in partita (<see cref="GameMenu"/>).
/// Il clic che riporta la finestra in primo piano si ferma qui: non è un colpo.
/// </summary>
public partial class PointerControl : Node
{
    // Windows dà alla finestra prima il fuoco e subito dopo il clic che l'ha chiesto.
    private const ulong FocusClickMsec = 200;

    private bool _windowFocused = true;
    private bool _asked;
    private ulong? _focusedAt;

    /// <summary>
    /// Se adesso il puntatore è del gioco: c'è il mirino, e mouse e levetta girano la camera. Senza finestra
    /// (nelle prove) il motore non lo cattura davvero: questo è ciò che il gioco chiede.
    /// </summary>
    public bool Captured => IsInsideTree() && _windowFocused && !HoldsPointer;

    /// <summary>
    /// Il gruppo delle schermate che tengono il focus ma lasciano il puntatore al gioco (SNZ-334: i minigiochi in prima persona, dove il mouse
    /// gira lo sguardo): con una di loro il puntatore resta catturato.
    /// </summary>
    public const string CapturedGroup = "pointer_captured";

    /// <summary>
    /// Se una schermata è aperta: un controllo dell'interfaccia ha il focus, anche una del gruppo <see cref="CapturedGroup"/> (SNZ-338: mentre
    /// si lavora a mano non c'è nessun invito, né i numeri dei danni o i segni fuori schermo).
    /// </summary>
    public bool IsScreenOpen => GetViewport().GuiGetFocusOwner() is { } focus && focus.IsVisibleInTree();

    // Se il puntatore è dell'interfaccia: una schermata aperta che non è del gruppo CapturedGroup.
    private bool HoldsPointer => GetViewport().GuiGetFocusOwner() is { } focus && focus.IsVisibleInTree() && !focus.IsInGroup(CapturedGroup);

    public override void _Ready()
    {
        _windowFocused = DisplayServer.GetName() == "headless" || GetWindow().HasFocus();
        Ask(Captured);
    }

    public override void _ExitTree() => Ask(false);

    public override void _Process(double delta) => Ask(Captured);

    public override void _Notification(int what)
    {
        if (what == NotificationApplicationFocusOut)
        {
            _windowFocused = false;
            Ask(false);
        }
        else if (what == NotificationApplicationFocusIn)
        {
            _windowFocused = true;
            _focusedAt = Time.GetTicksMsec();
        }
    }

    public override void _Input(InputEvent @event)
    {
        if (HoldsPointer || @event is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left or MouseButton.Right or MouseButton.Middle })
        {
            return;
        }

        if (_focusedAt is { } at && Time.GetTicksMsec() - at < FocusClickMsec)
        {
            Ask(Captured);
            GetViewport().SetInputAsHandled();
        }
    }

    private void Ask(bool captured)
    {
        if (captured != _asked)
        {
            _asked = captured;
            Input.MouseMode = captured ? Input.MouseModeEnum.Captured : Input.MouseModeEnum.Visible;
        }
    }
}
