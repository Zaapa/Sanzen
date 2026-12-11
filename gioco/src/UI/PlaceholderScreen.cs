using System;
using Godot;

namespace Sanzen.UI;

/// <summary>
/// Una schermata segnaposto del menu (Ospita, Unisciti): un titolo e un messaggio che dice che la
/// funzione arriva col gioco in rete (T-009); qui non si apre nessuna connessione. Titolo e messaggio
/// sono chiavi delle traduzioni, date dalla scena del menu.
/// </summary>
public partial class PlaceholderScreen : VBoxContainer, IMenuScreen
{
    private static readonly StringName CancelAction = "ui_cancel";

    [Export]
    public string TitleKey { get; set; } = string.Empty;

    [Export]
    public string MessageKey { get; set; } = string.Empty;

    public event Action? Closed;

    public Label Title => GetNode<Label>("Title");

    public Label Message => GetNode<Label>("Message");

    public Button BackButton => GetNode<Button>("Back");

    public override void _Ready()
    {
        // Le etichette si traducono da sole dalla chiave, anche cambiando lingua.
        Title.Text = TitleKey;
        Message.Text = MessageKey;
        BackButton.Pressed += () => Closed?.Invoke();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (IsVisibleInTree() && @event.IsActionPressed(CancelAction))
        {
            GetViewport().SetInputAsHandled();
            Closed?.Invoke();
        }
    }

    public void FocusFirst() => BackButton.GrabFocus();
}
