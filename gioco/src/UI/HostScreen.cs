using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Save;
using Sanzen.Net;
using Sanzen.Net.Transport;

namespace Sanzen.UI;

/// <summary>
/// «Ospita» (T-009, RF-02, D-44): prima si sceglie la partita, con l'elenco di «Continua»
/// (<see cref="ContinueScreen"/>); poi la partita è aperta e la schermata mostra il codice d'invito da
/// copiare, l'esito dell'apertura della porta sul router (se non riesce, la guida al ripiego con la rete
/// privata virtuale), gli indirizzi di questo PC e i giocatori dentro. «Entra in partita» porta l'ospite
/// a giocare, anche da solo; «Chiudi la partita», «Indietro» o il tasto di annullamento la chiudono.
/// Dalla 1.3 (R-3) dice anche come va il relay: in apertura, aperta (codice di formato 2, e la guida alla
/// rete privata virtuale non serve), o perché no (relay non raggiungibile, chiave mancante o sbagliata,
/// relay pieno o da aggiornare, partita chiusa dal relay), col codice di formato 1.
/// Nodo sottile: la rete è di <see cref="Session"/>, i testi della tabella delle traduzioni.
/// </summary>
public partial class HostScreen : VBoxContainer, IMenuScreen
{
    private const string ErrorKeyPrefix = "error.";
    private static readonly StringName CancelAction = "ui_cancel";

    private readonly Dictionary<Guid, string> _names = [];
    private Session? _session;

    public event Action? Closed;

    /// <summary>La persona vuole entrare in partita mentre la ospita.</summary>
    public event Action? PlayRequested;

    /// <summary>Dove va il codice copiato; le prove lo sostituiscono (il motore headless non ha appunti).</summary>
    public Action<string> CopyToClipboard { get; set; } = DisplayServer.ClipboardSet;

    public ContinueScreen Picker => GetNode<ContinueScreen>("Picker");

    public Label HostError => GetNode<Label>("HostError");

    public Control Lobby => GetNode<Control>("Lobby");

    public Label LobbyTitle => GetNode<Label>("Lobby/Title");

    public Label InviteCode => GetNode<Label>("Lobby/InviteRow/Code");

    public Button CopyButton => GetNode<Button>("Lobby/InviteRow/Copy");

    public Label Copied => GetNode<Label>("Lobby/Copied");

    public Label PortStatus => GetNode<Label>("Lobby/PortStatus");

    public Label RelayStatus => GetNode<Label>("Lobby/RelayStatus");

    public Label Guide => GetNode<Label>("Lobby/Guide");

    public Label Addresses => GetNode<Label>("Lobby/Addresses");

    public Label Players => GetNode<Label>("Lobby/Players");

    public Button PlayButton => GetNode<Button>("Lobby/Play");

    public Button CloseButton => GetNode<Button>("Lobby/Close");

    public override void _EnterTree() => Localization.LanguageChanged += RefreshTexts;

    public override void _ExitTree()
    {
        Localization.LanguageChanged -= RefreshTexts;
        Attach(null);
    }

    public override void _Ready()
    {
        Picker.CampaignChosen += OnCampaignChosen;
        Picker.Closed += () => Closed?.Invoke();
        CopyButton.Pressed += Copy;
        PlayButton.Pressed += () => PlayRequested?.Invoke();
        CloseButton.Pressed += CloseGame;
        ShowPicker();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        // Nel passo della scelta l'annullamento lo gestisce l'elenco; qui solo quello della partita aperta.
        if (Lobby.IsVisibleInTree() && @event.IsActionPressed(CancelAction))
        {
            GetViewport().SetInputAsHandled();
            CloseGame();
        }
    }

    /// <summary>La sessione di cui mostrare la partita; la dà il menu.</summary>
    public void Attach(Session? session)
    {
        if (_session is not null)
        {
            _session.PortOpenFinished -= RefreshTexts;
            _session.PlayersChanged -= RefreshTexts;
            _session.RelayChanged -= RefreshTexts;
        }

        _session = session;
        if (_session is not null)
        {
            _session.PortOpenFinished += RefreshTexts;
            _session.PlayersChanged += RefreshTexts;
            _session.RelayChanged += RefreshTexts;
        }
    }

    /// <summary>Le partite fra cui scegliere: le stesse righe di «Continua».</summary>
    public void ShowEntries(IReadOnlyList<ContinueEntry> entries)
    {
        _names.Clear();
        foreach (var entry in entries)
        {
            if (entry.CampaignId is { } id)
            {
                _names[id] = entry.Name ?? string.Empty;
            }
        }

        Picker.ShowEntries(entries);
    }

    public void FocusFirst()
    {
        if (_session?.State == SessionState.Hosting)
        {
            ShowLobby();
        }
        else
        {
            ShowPicker();
            Picker.FocusFirst();
        }
    }

    private void OnCampaignChosen(Guid campaignId)
    {
        if (_session is null)
        {
            return;
        }

        var error = _session.Host(campaignId);
        if (error is not null)
        {
            HostError.Text = TextTemplate.Fill(Tr(ErrorKeyPrefix + error), new Dictionary<string, string>
            {
                ["port"] = _session.Settings.Port.ToString(CultureInfo.InvariantCulture),
            });
            HostError.Visible = true;
            return;
        }

        ShowLobby();
    }

    private void Copy()
    {
        if (_session?.Invite is { } invite)
        {
            CopyToClipboard(invite.Encode());
            Copied.Visible = true;
        }
    }

    private void CloseGame()
    {
        _session?.Leave();
        ShowPicker();
        Picker.FocusFirst();
    }

    private void ShowPicker()
    {
        Lobby.Visible = false;
        HostError.Visible = false;
        Picker.Visible = true;
    }

    private void ShowLobby()
    {
        Picker.Visible = false;
        HostError.Visible = false;
        Copied.Visible = false;
        Lobby.Visible = true;
        RefreshTexts();
        CopyButton.GrabFocus();
    }

    // Testi composti coi valori della partita: le etichette non si ritraducono da sole, si rifanno qui.
    private void RefreshTexts()
    {
        if (_session is not { State: SessionState.Hosting, Invite: { } invite } session)
        {
            return;
        }

        var port = session.Settings.Port.ToString(CultureInfo.InvariantCulture);
        var name = session.CampaignId is { } id && _names.TryGetValue(id, out var found) ? found : string.Empty;
        LobbyTitle.Text = TextTemplate.Fill(Tr("menu.host.lobby_title"), new Dictionary<string, string> { ["name"] = name });
        var code = invite.Encode();
        if (InviteCode.Text != code)
        {
            // Il codice è cambiato (il relay ha aperto o perso la partita): quello copiato prima non è questo.
            Copied.Visible = false;
            InviteCode.Text = code;
        }

        var result = session.PortResult;
        PortStatus.Text = result switch
        {
            null => TextTemplate.Fill(Tr("menu.host.port_pending"), new Dictionary<string, string> { ["port"] = port }),
            { Success: true } => TextTemplate.Fill(Tr("menu.host.port_open"), new Dictionary<string, string> { ["port"] = port }),
            _ => TextTemplate.Fill(Tr("menu.host.port_failed"), new Dictionary<string, string>
            {
                ["port"] = port,
                ["reason"] = Tr(ErrorKeyPrefix + (result.FailureCode ?? PortOpenFailures.NoGateway)),
            }),
        };
        var relayText = session.RelayStatus switch
        {
            RelayHostStatus.Opening => Tr("menu.host.relay_pending"),
            RelayHostStatus.Open => Tr("menu.host.relay_open"),
            _ => session.RelayFailure is { } failure ? Tr(ErrorKeyPrefix + failure) : string.Empty,
        };
        RelayStatus.Text = relayText;
        RelayStatus.Visible = relayText.Length > 0;
        Guide.Visible = result is { Success: false } && session.RelayStatus != RelayHostStatus.Open;
        Guide.Text = TextTemplate.Fill(Tr("menu.host.vpn_guide"), new Dictionary<string, string> { ["port"] = port });

        var addresses = session.ShareableAddresses;
        Addresses.Text = TextTemplate.Fill(Tr(addresses.Count == 0 ? "menu.host.addresses_none" : "menu.host.addresses"), new Dictionary<string, string>
        {
            ["addresses"] = string.Join(", ", addresses.Select(address => address.ToString())),
            ["port"] = port,
        });
        Players.Text = TextTemplate.Fill(Tr("menu.host.players"), new Dictionary<string, string>
        {
            ["count"] = session.PlayerCount.ToString(CultureInfo.InvariantCulture),
            ["max"] = NetProtocol.MaxPlayers.ToString(CultureInfo.InvariantCulture),
        });
    }
}
