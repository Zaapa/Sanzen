using System;
using System.Collections.Generic;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Localization;
using Sanzen.Net;

namespace Sanzen.UI;

/// <summary>
/// «Unisciti» (T-009, RF-02, D-44): un campo per il codice d'invito o l'indirizzo dell'ospite scritto a
/// mano (<c>ip:porta</c>, la rete privata virtuale di ripiego), «Incolla» per chi usa il controller, e
/// «Unisciti». Se l'ospite rifiuta l'ingresso («Versione diversa», «Dati di gioco diversi», «Partita
/// piena») o non risponde, la persona resta qui col messaggio. Nodo sottile: la rete è di
/// <see cref="Session"/>; quando l'ingresso riesce, il menu lo lascia chi lo ospita.
/// </summary>
public partial class JoinScreen : VBoxContainer, IMenuScreen
{
    private const string ErrorKeyPrefix = "error.";
    private static readonly StringName CancelAction = "ui_cancel";

    private Session? _session;
    private string? _statusKey;
    private string? _reasonCode;

    public event Action? Closed;

    /// <summary>Da dove si incolla; le prove lo sostituiscono (il motore headless non ha appunti).</summary>
    public Func<string> ReadClipboard { get; set; } = DisplayServer.ClipboardGet;

    public LineEdit Address => GetNode<LineEdit>("Address");

    public Button PasteButton => GetNode<Button>("Buttons/Paste");

    public Button JoinButton => GetNode<Button>("Buttons/Join");

    public Label Status => GetNode<Label>("Status");

    public Button BackButton => GetNode<Button>("Back");

    public override void _EnterTree() => Localization.LanguageChanged += RefreshStatus;

    public override void _ExitTree()
    {
        Localization.LanguageChanged -= RefreshStatus;
        Attach(null);
    }

    public override void _Ready()
    {
        Address.TextSubmitted += _ => TryJoin();
        JoinButton.Pressed += TryJoin;
        PasteButton.Pressed += Paste;
        BackButton.Pressed += Cancel;
        ShowStatus(null, null);
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (IsVisibleInTree() && @event.IsActionPressed(CancelAction))
        {
            GetViewport().SetInputAsHandled();
            Cancel();
        }
    }

    /// <summary>La sessione con cui entrare; la dà il menu.</summary>
    public void Attach(Session? session)
    {
        if (_session is not null)
        {
            _session.JoinFailed -= OnJoinFailed;
        }

        _session = session;
        if (_session is not null)
        {
            _session.JoinFailed += OnJoinFailed;
        }
    }

    public void FocusFirst() => Address.GrabFocus();

    private void TryJoin()
    {
        if (_session is null || _session.State != SessionState.Idle)
        {
            return;
        }

        var error = _session.Join(Address.Text);
        if (error is not null)
        {
            ShowStatus("menu.join.invalid", error);
            return;
        }

        JoinButton.Disabled = true;
        ShowStatus("menu.join.connecting", null);
    }

    private void OnJoinFailed(string code)
    {
        JoinButton.Disabled = false;
        ShowStatus("menu.join.failed", code);
        if (IsVisibleInTree())
        {
            JoinButton.GrabFocus();
        }
    }

    private void Paste()
    {
        var text = ReadClipboard().Trim();
        if (text.Length > 0)
        {
            Address.Text = text;
            Address.CaretColumn = text.Length;
        }

        JoinButton.GrabFocus();
    }

    private void Cancel()
    {
        if (_session?.State == SessionState.Connecting)
        {
            _session.Leave();
        }

        JoinButton.Disabled = false;
        ShowStatus(null, null);
        Closed?.Invoke();
    }

    private void ShowStatus(string? key, string? reasonCode)
    {
        _statusKey = key;
        _reasonCode = reasonCode;
        RefreshStatus();
    }

    // Il messaggio si compone col motivo tradotto: si rifà cambiando lingua.
    private void RefreshStatus()
    {
        Status.Visible = _statusKey is not null;
        Status.Text = _statusKey is null
            ? string.Empty
            : TextTemplate.Fill(Tr(_statusKey), new Dictionary<string, string>
            {
                ["reason"] = _reasonCode is null ? string.Empty : Tr(ErrorKeyPrefix + _reasonCode),
            });
    }
}
