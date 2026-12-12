using Godot;

namespace Sanzen.UI;

/// <summary>
/// Il solo padrone del puntatore (T-067, ARCHITETTURA §7.3, A-36): nessun altro tocca <see cref="Input.MouseMode"/>.
/// Sta nella scena di gioco, quindi c'è solo in partita: nei menu il puntatore è libero. Lo prende quando la
/// finestra ha il fuoco e nessuna schermata è aperta, cioè nessun controllo dell'interfaccia ha il focus, come
/// per il personaggio e per i colpi. Finché non c'è il menu in partita (T-069) Esc lo lascia e un clic lo riprende.
/// Il clic che lo riprende, o che riporta la finestra in primo piano, si ferma qui: non è un colpo.
/// </summary>
public partial class PointerControl : Node
{
    // Windows dà alla finestra prima il fuoco e subito dopo il clic che l'ha chiesto.
    private const ulong FocusClickMsec = 200;

    private bool _windowFocused = true;
    private bool _releasedByPlayer;
    private bool _asked;
    private ulong? _focusedAt;

    /// <summary>
    /// Se adesso il puntatore è del gioco: c'è il mirino, e mouse e levetta girano la camera. Senza finestra
    /// (nelle prove) il motore non lo cattura davvero: questo è ciò che il gioco chiede.
    /// </summary>
    public bool Captured => IsInsideTree() && _windowFocused && !_releasedByPlayer && !IsScreenOpen;

    private bool IsScreenOpen => GetViewport().GuiGetFocusOwner() is { } focus && focus.IsVisibleInTree();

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
        if (IsScreenOpen || @event is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left or MouseButton.Right or MouseButton.Middle })
        {
            return;
        }

        if (_releasedByPlayer || (_focusedAt is { } at && Time.GetTicksMsec() - at < FocusClickMsec))
        {
            _releasedByPlayer = false;
            Ask(Captured);
            GetViewport().SetInputAsHandled();
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        // Con una schermata aperta Esc è suo: qui arriva solo mentre si gioca.
        if (Captured && @event is InputEventKey { Pressed: true, Keycode: Key.Escape })
        {
            _releasedByPlayer = true;
            Ask(false);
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
