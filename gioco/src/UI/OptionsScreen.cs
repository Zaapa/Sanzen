using System;
using System.Collections.Generic;
using System.Globalization;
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
/// Le voci della camera (T-067, RF-102), sensibilità, asse verticale e spalla di partenza, cambiano
/// <see cref="CameraOptions"/>: valgono subito, e si scrivono finito il gesto. «Grafica» (SNZ-96) apre la sua pagina,
/// <see cref="GraphicsScreen"/>, al posto di queste voci. Lo schema dei comandi scorre dentro un'altezza fissa (SNZ-118): con la rotella e la
/// barra, oppure, quando ha il focus, con su e giù. I numeri del danno sopra nemici e alleati (SNZ-225) si accendono e si spengono qui
/// (<see cref="DamageNumberOptions"/>), e valgono subito.
/// </summary>
public partial class OptionsScreen : VBoxContainer, IMenuScreen
{
    private const string LanguageNamePrefix = "language.";
    private const string LanguageNameSuffix = ".name";
    private const string UnboundKey = "menu.options.controls.unbound";
    private const string BindingSeparator = " / ";
    private static readonly StringName CancelAction = "ui_cancel";
    private static readonly StringName UpAction = "ui_up";
    private static readonly StringName DownAction = "ui_down";

    private readonly Dictionary<string, Button> _languageButtons = [];
    private readonly List<(ControlSchemeRow Row, Label Action, Label KeyboardMouse, Label Gamepad)> _controlLabels = [];

    public event Action? Closed;

    public Button BackButton => GetNode<Button>("Pages/Back");

    /// <summary>«Grafica»: apre <see cref="GraphicsScreen"/>.</summary>
    public Button GraphicsButton => GetNode<Button>("Pages/Graphics");

    public GraphicsScreen GraphicsScreen => GetNode<GraphicsScreen>("GraphicsScreen");

    public GridContainer Controls => GetNode<GridContainer>("Columns/Scheme/Scroll/Controls");

    /// <summary>Dove scorre lo schema dei comandi, che cresce a ogni comando nuovo: la sua altezza è fissa.</summary>
    public ScrollContainer ControlsScroll => GetNode<ScrollContainer>("Columns/Scheme/Scroll");

    public LineEdit GroupKeyField => GetNode<LineEdit>("Columns/Choices/GroupKeyRow/GroupKey");

    public Button GroupKeySaveButton => GetNode<Button>("Columns/Choices/GroupKeyRow/GroupKeySave");

    public Label GroupKeyStatus => GetNode<Label>("Columns/Choices/GroupKeyStatus");

    public HSlider MouseSensitivity => GetNode<HSlider>("Columns/Choices/Camera/Mouse");

    public HSlider StickSensitivity => GetNode<HSlider>("Columns/Choices/Camera/Stick");

    public CheckButton InvertY => GetNode<CheckButton>("Columns/Choices/InvertY");

    public Button LeftShoulder => GetNode<Button>("Columns/Choices/Shoulder/Left");

    public Button RightShoulder => GetNode<Button>("Columns/Choices/Shoulder/Right");

    /// <summary>Se si vedono i numeri del danno (SNZ-225).</summary>
    public CheckButton DamageNumbers => GetNode<CheckButton>("Columns/Choices/DamageNumbers");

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
        var languages = GetNode<HBoxContainer>("Columns/Choices/Languages");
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

        // Da solo il motore andrebbe al cursore del mouse, che è più vicino e che destra e sinistra se le tiene.
        languages.GetChild<Button>(-1).FocusNeighborRight = languages.GetChild<Button>(-1).GetPathTo(ControlsScroll);

        ConnectCamera();
        ConnectDamageNumbers();
        foreach (var row in ControlScheme.Build(InputMapBindings.Read()))
        {
            var labels = (row, NewCell(), NewCell(), NewCell());
            Controls.AddChild(labels.Item2);
            Controls.AddChild(labels.Item3);
            Controls.AddChild(labels.Item4);
            _controlLabels.Add(labels);
        }

        ControlsScroll.GuiInput += ScrollControls;
        BackButton.Pressed += () => Closed?.Invoke();
        GraphicsButton.Pressed += () =>
        {
            ShowPage(graphics: true);
            GraphicsScreen.FocusFirst();
        };
        GraphicsScreen.Closed += () =>
        {
            ShowPage(graphics: false);
            GraphicsButton.GrabFocus();
        };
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

    public void FocusFirst()
    {
        // Start, nel menu in partita, chiude le Opzioni anche dalla pagina «Grafica»: riaprendole si ricomincia da qui.
        ShowPage(graphics: false);
        (_languageButtons.GetValueOrDefault(Localization.Language) ?? BackButton).GrabFocus();
    }

    // Su e giù scorrono di mezza altezza; arrivati in fondo, o in cima, il motore li usa per portare il focus oltre.
    private void ScrollControls(InputEvent @event)
    {
        var way = IsPressed(@event, DownAction) ? 1 : IsPressed(@event, UpAction) ? -1 : 0;
        var before = ControlsScroll.ScrollVertical;
        ControlsScroll.ScrollVertical += way * (int)(ControlsScroll.Size.Y / 2f);
        if (ControlsScroll.ScrollVertical != before)
        {
            ControlsScroll.AcceptEvent();
        }
    }

    // La levetta inclinata manda molti eventi: vale il primo, come per il motore quando sposta il focus.
    private static bool IsPressed(InputEvent @event, StringName action) =>
        @event.IsActionPressed(action, allowEcho: true) && (@event is not InputEventJoypadMotion || Input.IsActionJustPressed(action));

    private void ShowPage(bool graphics)
    {
        foreach (var each in GetChildren().OfType<Control>())
        {
            each.Visible = each == GraphicsScreen == graphics;
        }
    }

    private void ConnectCamera()
    {
        var camera = CameraOptions.Current;
        ConnectSensitivity(MouseSensitivity, GetNode<Label>("Columns/Choices/Camera/MouseValue"), camera.MouseSensitivity, (now, value) => now with { MouseSensitivity = value });
        ConnectSensitivity(StickSensitivity, GetNode<Label>("Columns/Choices/Camera/StickValue"), camera.StickSensitivity, (now, value) => now with { StickSensitivity = value });
        InvertY.ButtonPressed = camera.InvertY;
        InvertY.Toggled += inverted => Change(CameraOptions.Current with { InvertY = inverted });

        var shoulders = new ButtonGroup();
        LeftShoulder.ButtonGroup = shoulders;
        RightShoulder.ButtonGroup = shoulders;
        (camera.Shoulder == CameraShoulder.Left ? LeftShoulder : RightShoulder).ButtonPressed = true;
        LeftShoulder.Pressed += () => Change(CameraOptions.Current with { Shoulder = CameraShoulder.Left });
        RightShoulder.Pressed += () => Change(CameraOptions.Current with { Shoulder = CameraShoulder.Right });
    }

    private void ConnectDamageNumbers()
    {
        DamageNumbers.ButtonPressed = DamageNumberOptions.Shown;
        DamageNumbers.Toggled += shown =>
        {
            DamageNumberOptions.Use(shown);
            DamageNumberOptions.Save();
        };
    }

    private static void ConnectSensitivity(HSlider slider, Label shown, double start, Func<CameraSettings, double, CameraSettings> with)
    {
        slider.MinValue = CameraSettings.MinSensitivity;
        slider.MaxValue = CameraSettings.MaxSensitivity;
        slider.Value = start;
        shown.Text = Text(start);

        // Trascinando vale subito ma si scrive solo lasciando: coi tasti e col controller ogni passo è un gesto.
        var dragging = false;
        slider.DragStarted += () => dragging = true;
        slider.DragEnded += _ =>
        {
            dragging = false;
            CameraOptions.Save();
        };
        slider.ValueChanged += value =>
        {
            CameraOptions.Use(with(CameraOptions.Current, value));
            shown.Text = Text(value);
            if (!dragging)
            {
                CameraOptions.Save();
            }
        };
    }

    private static void Change(CameraSettings camera)
    {
        CameraOptions.Use(camera);
        CameraOptions.Save();
    }

    private static string Text(double sensitivity) => sensitivity.ToString("0.00", CultureInfo.InvariantCulture);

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
