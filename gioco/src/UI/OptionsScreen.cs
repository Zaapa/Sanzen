using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Net.Relay;
using Sanzen.Core.Rules.Characters;
using Sanzen.Core.Save;

namespace Sanzen.UI;

/// <summary>
/// Le Opzioni (T-007): la lingua, una per ogni lingua del gioco (<see cref="Languages.Supported"/>), che
/// cambia i testi subito e si salva (<see cref="Localization.SetLanguage"/>); e lo schema dei comandi
/// per tastiera e mouse e per controller, ricavato dalla InputMap con <see cref="ControlScheme"/>.
/// Dalla 1.3 (R-3, ARCHITETTURA §6.2) la chiave del gruppo, per aprire le partite sul relay: si scrive in
/// un campo che non la mostra, si salva nelle impostazioni locali (<see cref="SettingsStore"/>) nella forma
/// normale di <see cref="GroupKey"/>, e salvando il campo vuoto si toglie. La schermata dice solo se la
/// chiave c'è; la chiave non va nei log né a schermo.
/// </summary>
public partial class OptionsScreen : VBoxContainer, IMenuScreen
{
    private const string LanguageNamePrefix = "language.";
    private const string LanguageNameSuffix = ".name";
    private const string UnboundKey = "menu.options.controls.unbound";
    private const string BindingSeparator = " / ";
    private static readonly StringName CancelAction = "ui_cancel";

    private readonly Dictionary<string, Button> _languageButtons = [];
    private readonly List<(ControlSchemeRow Row, Label Action, Label KeyboardMouse, Label Gamepad)> _controlLabels = [];

    public event Action? Closed;

    public Button BackButton => GetNode<Button>("Back");

    public GridContainer Controls => GetNode<GridContainer>("Controls");

    public LineEdit GroupKeyField => GetNode<LineEdit>("GroupKeyRow/GroupKey");

    public Button GroupKeySaveButton => GetNode<Button>("GroupKeyRow/GroupKeySave");

    public Label GroupKeyStatus => GetNode<Label>("GroupKeyStatus");

    private string _groupKeyStatusKey = "menu.options.group_key.none";

    /// <summary>I pulsanti delle lingue, per codice (<c>it</c>, <c>en</c>).</summary>
    public IReadOnlyDictionary<string, Button> LanguageButtons => _languageButtons;

    /// <summary>Lo schema dei comandi come si vede a schermo: azione, tastiera e mouse, controller.</summary>
    public IReadOnlyList<(string Action, string Name, string KeyboardMouse, string Gamepad)> ShownControls =>
        [.. _controlLabels.Select(row => (row.Row.Action, row.Action.Text, row.KeyboardMouse.Text, row.Gamepad.Text))];

    public override void _EnterTree() => Localization.LanguageChanged += RefreshTexts;

    public override void _ExitTree() => Localization.LanguageChanged -= RefreshTexts;

    public override void _Ready()
    {
        var group = new ButtonGroup();
        var languages = GetNode<HBoxContainer>("Languages");
        foreach (var language in Languages.Supported)
        {
            var button = new Button
            {
                // Il nome di ogni lingua è scritto in quella lingua, e si legge anche dalla chiave.
                Text = LanguageNamePrefix + language + LanguageNameSuffix,
                ToggleMode = true,
                ButtonGroup = group,
            };
            button.Pressed += () => Localization.SetLanguage(language);
            languages.AddChild(button);
            _languageButtons[language] = button;
        }

        foreach (var row in ControlScheme.Build(InputMapBindings.Read()))
        {
            var labels = (row, NewCell(), NewCell(), NewCell());
            Controls.AddChild(labels.Item2);
            Controls.AddChild(labels.Item3);
            Controls.AddChild(labels.Item4);
            _controlLabels.Add(labels);
        }

        BackButton.Pressed += () => Closed?.Invoke();
        GroupKeySaveButton.Pressed += SaveGroupKey;
        GroupKeyField.TextSubmitted += _ => SaveGroupKey();
        _groupKeyStatusKey = StoredGroupKey() is null ? "menu.options.group_key.none" : "menu.options.group_key.set";
        RefreshTexts();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (IsVisibleInTree() && @event.IsActionPressed(CancelAction))
        {
            GetViewport().SetInputAsHandled();
            Closed?.Invoke();
        }
    }

    public void FocusFirst() =>
        (_languageButtons.GetValueOrDefault(Localization.Language) ?? BackButton).GrabFocus();

    /// <summary>
    /// Salva la chiave scritta nel campo (vuoto: la toglie) e svuota il campo. Una chiave non valida non si
    /// salva. Un file delle impostazioni che non si legge non si sovrascrive.
    /// </summary>
    private void SaveGroupKey()
    {
        var text = GroupKeyField.Text;
        var normal = GroupKey.Normalize(text);
        if (text.Trim().Length > 0 && normal is null)
        {
            ShowGroupKeyStatus("menu.options.group_key.invalid");
            return;
        }

        var store = new SettingsStore(SaveLocation.OpenStorage());
        var settings = store.LoadOrCreate(Guid.NewGuid);
        var saved = settings.IsSuccess ? store.Save(settings.Value with { GroupKey = normal }) : settings;
        if (!saved.IsSuccess)
        {
            GD.PrintErr($"[Sanzen] chiave del gruppo non salvata: {saved.Errors[0].Code}");
            ShowGroupKeyStatus("menu.options.group_key.unsaved");
            return;
        }

        GroupKeyField.Text = string.Empty;
        GD.Print($"[Sanzen] chiave del gruppo {(normal is null ? "tolta" : "salvata")} nelle impostazioni locali");
        ShowGroupKeyStatus(normal is null ? "menu.options.group_key.removed" : "menu.options.group_key.saved");
    }

    private static string? StoredGroupKey()
    {
        var settings = new SettingsStore(SaveLocation.OpenStorage()).LoadOrCreate(Guid.NewGuid);
        return settings.IsSuccess ? settings.Value.GroupKey : null;
    }

    private void ShowGroupKeyStatus(string key)
    {
        _groupKeyStatusKey = key;
        GroupKeyStatus.Text = Tr(key);
    }

    private static Label NewCell() => new() { AutoTranslateMode = AutoTranslateModeEnum.Disabled };

    private void RefreshTexts()
    {
        foreach (var (language, button) in _languageButtons)
        {
            button.SetPressedNoSignal(language == Localization.Language);
        }

        GroupKeyStatus.Text = Tr(_groupKeyStatusKey);
        foreach (var (row, action, keyboardMouse, gamepad) in _controlLabels)
        {
            action.Text = Tr(row.ActionTextKey);
            keyboardMouse.Text = Join(row.KeyboardMouse);
            gamepad.Text = Join(row.Gamepad);
        }
    }

    private string Join(IReadOnlyList<BindingLabel> labels) => labels.Count == 0
        ? Tr(UnboundKey)
        : string.Join(BindingSeparator, labels.Select(label => label.IsTextKey ? Tr(label.Value) : label.Value));
}
