using System;
using System.Collections.Generic;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Net.Protocol;
using Sanzen.Net;

namespace Sanzen.UI;

/// <summary>
/// Il menu in partita (SNZ-93, RF-103, ARCHITETTURA §7.3, A-36): Esc o Start lo apre (<c>Main</c>), se nessun'altra
/// schermata è aperta; Esc, Start, B o «Riprendi» lo chiude. Aperto tiene il focus, quindi <see cref="PointerControl"/> lascia
/// il puntatore, il personaggio sta fermo e non si colpisce. In una partita senza porte aperte ferma il gioco con la
/// pausa del motore; ospitando o da client non ferma niente, anche se non è entrato nessuno. Continua a vivere in
/// pausa (<c>process_mode</c> nella scena), come la camera, il puntatore e il grilletto.
/// Nodo sottile: salvare e uscire toccano a chi lo ospita (<see cref="Save"/>, <see cref="ReturnRequested"/>,
/// <see cref="QuitRequested"/>); qui si chiede conferma se la partita si chiude per altri o se non si è salvata.
/// </summary>
public partial class GameMenu : CanvasLayer
{
    private const string OptionsScene = "res://scenes/ui/options_screen.tscn";
    private const string ErrorKeyPrefix = "error.";
    private static readonly StringName ToggleAction = "menu_toggle";
    private static readonly StringName CancelAction = "ui_cancel";

    private Button? _cameFrom;
    private Action? _confirmed;
    private InviteCode? _shownInvite;

    /// <summary>La sessione di questo PC: dice se il gioco si ferma, e di chi ospita il codice d'invito.</summary>
    public Session? Session { get; set; }

    /// <summary>Salva la partita prima di uscire; restituisce il codice dell'errore, o <c>null</c> se è salvata.</summary>
    public Func<string?>? Save { get; set; }

    /// <summary>Dove va il codice copiato; le prove lo sostituiscono (il motore headless non ha appunti).</summary>
    public Action<string> CopyToClipboard { get; set; } = DisplayServer.ClipboardSet;

    /// <summary>«Torna al menu principale», a partita salvata.</summary>
    public event Action? ReturnRequested;

    /// <summary>«Esci dal gioco», a partita salvata.</summary>
    public event Action? QuitRequested;

    public PanelContainer Panel => GetNode<PanelContainer>("Center/Panel");

    public Control Home => GetNode<Control>("Center/Panel/Home");

    public Button ResumeButton => GetNode<Button>("Center/Panel/Home/Resume");

    public Button OptionsButton => GetNode<Button>("Center/Panel/Home/Options");

    public Button InviteButton => GetNode<Button>("Center/Panel/Home/Invite");

    public Button ReturnButton => GetNode<Button>("Center/Panel/Home/Return");

    public Button QuitButton => GetNode<Button>("Center/Panel/Home/Quit");

    /// <summary>Le Opzioni del menu principale; nascono la prima volta che si aprono.</summary>
    public OptionsScreen? OptionsScreen { get; private set; }

    public Control Invite => GetNode<Control>("Center/Panel/Invite");

    public Label InviteCode => GetNode<Label>("Center/Panel/Invite/Row/Code");

    public Button CopyButton => GetNode<Button>("Center/Panel/Invite/Row/Copy");

    public Label Copied => GetNode<Label>("Center/Panel/Invite/Copied");

    public Control Confirm => GetNode<Control>("Center/Panel/Confirm");

    public Label ConfirmText => GetNode<Label>("Center/Panel/Confirm/Text");

    public Button ConfirmButton => GetNode<Button>("Center/Panel/Confirm/Buttons/Leave");

    public Button StayButton => GetNode<Button>("Center/Panel/Confirm/Buttons/Stay");

    public override void _Ready()
    {
        ResumeButton.Pressed += Close;
        OptionsButton.Pressed += OpenOptions;
        InviteButton.Pressed += () =>
        {
            Show(Invite, InviteButton);
            Copied.Visible = false;
            CopyButton.GrabFocus();
        };
        ReturnButton.Pressed += () => Leave(ReturnButton, () => ReturnRequested?.Invoke());
        QuitButton.Pressed += () => Leave(QuitButton, () => QuitRequested?.Invoke());
        CopyButton.Pressed += Copy;
        GetNode<Button>("Center/Panel/Invite/Back").Pressed += Back;
        StayButton.Pressed += Back;
        ConfirmButton.Pressed += () => _confirmed?.Invoke();
    }

    public override void _ExitTree()
    {
        if (Visible)
        {
            GetTree().Paused = false;
        }
    }

    public override void _Process(double delta)
    {
        // Il codice cambia quando il router o il relay rispondono: quello copiato prima non è più questo.
        if (Visible && Session?.Invite is { } invite && invite != _shownInvite)
        {
            _shownInvite = invite;
            InviteCode.Text = invite.Encode();
            Copied.Visible = false;
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (Visible && (@event.IsActionPressed(ToggleAction) || @event.IsActionPressed(CancelAction)))
        {
            GetViewport().SetInputAsHandled();
            if (Home.Visible)
            {
                Close();
            }
            else
            {
                Back();
            }
        }
    }

    public void Open()
    {
        InviteButton.Visible = Session?.State == SessionState.Hosting;
        Visible = true;
        Show(Home, null);
        ResumeButton.GrabFocus();
        GetTree().Paused = Session is null or { State: SessionState.Idle };
    }

    public void Close()
    {
        if (Visible)
        {
            GetViewport().GuiReleaseFocus();
            Visible = false;
            GetTree().Paused = false;
        }
    }

    private void OpenOptions()
    {
        if (OptionsScreen is null)
        {
            OptionsScreen = GameScenes.Instantiate<OptionsScreen>(OptionsScene);
            OptionsScreen.Closed += Back;
            Panel.AddChild(OptionsScreen);
        }

        Show(OptionsScreen, OptionsButton);
        OptionsScreen.FocusFirst();
    }

    private void Leave(Button from, Action leave)
    {
        if (Session is { State: SessionState.Hosting, JoinedPlayers.Count: > 0 })
        {
            Ask(from, Tr("game_menu.closes_for_all"), () => SaveAndLeave(from, leave));
            return;
        }

        SaveAndLeave(from, leave);
    }

    private void SaveAndLeave(Button from, Action leave)
    {
        if (Save?.Invoke() is { } code)
        {
            Ask(from, TextTemplate.Fill(Tr("game_menu.not_saved"), new Dictionary<string, string> { ["reason"] = Tr(ErrorKeyPrefix + code) }), leave);
            return;
        }

        leave();
    }

    private void Ask(Button from, string text, Action confirmed)
    {
        _confirmed = confirmed;
        ConfirmText.Text = text;
        Show(Confirm, from);
        StayButton.GrabFocus();
    }

    private void Copy()
    {
        if (_shownInvite is { } invite)
        {
            CopyToClipboard(invite.Encode());
            Copied.Visible = true;
        }
    }

    private void Show(Control page, Button? from)
    {
        _cameFrom = from;
        foreach (var each in Panel.GetChildren())
        {
            ((Control)each).Visible = each == page;
        }
    }

    private void Back()
    {
        var from = _cameFrom ?? ResumeButton;
        Show(Home, null);
        from.GrabFocus();
    }
}
