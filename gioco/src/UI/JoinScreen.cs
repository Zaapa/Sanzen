using System;
using System.Collections.Generic;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Net.Protocol;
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

    // «Versione diversa» con la versione dell'ospite e la propria (SNZ-342, §12.2).
    private const string VersionMismatchWithKey = "error.join.version_mismatch_with";
    private static readonly StringName CancelAction = "ui_cancel";

    private Session? _session;
    private string? _statusKey;
    private string? _reasonCode;
    private string? _serverVersion;
    private string? _ownVersion;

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
        _serverVersion = code == JoinRejectionCodes.VersionMismatch ? _session?.RejectedServerVersion : null;
        _ownVersion = _session?.Identity?.GameVersion;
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
        if (key != "menu.join.failed")
        {
            _serverVersion = null;
        }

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
                ["reason"] = Reason(),
            });
    }

    private string Reason()
    {
        if (_reasonCode is null)
        {
            return string.Empty;
        }

        return _serverVersion is null
            ? Tr(ErrorKeyPrefix + _reasonCode)
            : TextTemplate.Fill(Tr(VersionMismatchWithKey), new Dictionary<string, string>
            {
                ["server"] = _serverVersion,
                ["own"] = _ownVersion ?? string.Empty,
            });
    }
}
