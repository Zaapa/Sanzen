using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Save;

namespace Sanzen.UI;

/// <summary>
/// «Continua» (T-007): una riga per partita, col nome e il giorno raggiunto, che si sceglie col mouse
/// o col controller; un file che non si legge è una riga di solo testo che dice quale file e perché,
/// e non toglie le altre. Le righe le dà <see cref="ContinueList"/>; i testi si rifanno cambiando lingua.
/// Lo stesso elenco serve a «Ospita» per scegliere la partita da aprire (T-009), col suo titolo e, senza
/// partite, una riga che lo dice (<see cref="EmptyKey"/>).
/// </summary>
public partial class ContinueScreen : VBoxContainer, IMenuScreen
{
    private const string EntryKey = "menu.continue.entry";
    private const string BrokenKey = "menu.continue.broken";
    private static readonly StringName CancelAction = "ui_cancel";

    private IReadOnlyList<ContinueEntry> _entries = [];

    /// <summary>La chiave del testo da mostrare quando non ci sono partite; vuota, nessuna riga.</summary>
    [Export]
    public string EmptyKey { get; set; } = string.Empty;

    public event Action? Closed;

    public event Action<Guid>? CampaignChosen;

    public VBoxContainer List => GetNode<VBoxContainer>("Scroll/List");

    public Button BackButton => GetNode<Button>("Back");

    /// <summary>I pulsanti delle partite che si possono caricare, nell'ordine dell'elenco.</summary>
    public IReadOnlyList<Button> CampaignButtons => [.. List.GetChildren().OfType<Button>()];

    /// <summary>Il testo di ogni riga, come si vede a schermo.</summary>
    public IReadOnlyList<string> RowTexts =>
        [.. List.GetChildren().Select(child => child switch { Button button => button.Text, Label label => label.Text, _ => string.Empty })];

    public override void _EnterTree() => Localization.LanguageChanged += RefreshTexts;

    public override void _ExitTree() => Localization.LanguageChanged -= RefreshTexts;

    public override void _Ready() => BackButton.Pressed += () => Closed?.Invoke();

    public override void _UnhandledInput(InputEvent @event)
    {
        if (IsVisibleInTree() && @event.IsActionPressed(CancelAction))
        {
            GetViewport().SetInputAsHandled();
            Closed?.Invoke();
        }
    }

    public void ShowEntries(IReadOnlyList<ContinueEntry> entries)
    {
        _entries = entries;
        Rebuild();
    }

    public void FocusFirst()
    {
        var first = CampaignButtons.FirstOrDefault();
        (first ?? BackButton).GrabFocus();
    }

    private void Rebuild()
    {
        foreach (var child in List.GetChildren())
        {
            List.RemoveChild(child);
            child.QueueFree();
        }

        foreach (var entry in _entries)
        {
            if (entry.CampaignId is { } campaignId)
            {
                var button = new Button { Alignment = HorizontalAlignment.Left };
                button.Pressed += () => CampaignChosen?.Invoke(campaignId);
                List.AddChild(button);
            }
            else
            {
                List.AddChild(new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart });
            }
        }

        if (_entries.Count == 0 && EmptyKey.Length > 0)
        {
            // Una riga di sola chiave: si traduce da sola, anche cambiando lingua.
            List.AddChild(new Label { Text = EmptyKey, AutowrapMode = TextServer.AutowrapMode.WordSmart });
        }

        RefreshTexts();
    }

    // Le righe restano le stesse (e il focus pure): cambiano solo i testi.
    private void RefreshTexts()
    {
        var rows = List.GetChildren();
        for (var index = 0; index < rows.Count && index < _entries.Count; index++)
        {
            var row = (Control)rows[index];

            // Il nome della partita lo ha scelto la persona: le righe non si ritraducono da sole.
            row.AutoTranslateMode = AutoTranslateModeEnum.Disabled;
            var text = RowText(_entries[index]);
            switch (row)
            {
                case Button button:
                    button.Text = text;
                    break;
                case Label label:
                    label.Text = text;
                    break;
            }
        }
    }

    // Un passaggio solo (TextTemplate): il nome della partita e il percorso compaiono così come sono.
    private string RowText(ContinueEntry entry) => entry.CanLoad
        ? TextTemplate.Fill(Tr(EntryKey), new Dictionary<string, string>
        {
            ["name"] = entry.Name ?? string.Empty,
            ["day"] = entry.GameDay?.ToString(CultureInfo.InvariantCulture) ?? string.Empty,
        })
        : TextTemplate.Fill(Tr(BrokenKey), new Dictionary<string, string>
        {
            ["file"] = entry.FilePath,
            ["reason"] = Tr(entry.ErrorTextKey ?? string.Empty),
        });
}
