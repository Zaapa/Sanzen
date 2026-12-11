using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Rules.Characters;

namespace Sanzen.UI;

/// <summary>
/// Le Opzioni (T-007): la lingua, una per ogni lingua del gioco (<see cref="Languages.Supported"/>), che
/// cambia i testi subito e si salva (<see cref="Localization.SetLanguage"/>); e lo schema dei comandi
/// per tastiera e mouse e per controller, ricavato dalla InputMap con <see cref="ControlScheme"/>.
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

    private static Label NewCell() => new() { AutoTranslateMode = AutoTranslateModeEnum.Disabled };

    private void RefreshTexts()
    {
        foreach (var (language, button) in _languageButtons)
        {
            button.SetPressedNoSignal(language == Localization.Language);
        }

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
