using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Data.Graphics;
using Sanzen.Core.Data.Localization;
using Sanzen.Core.Save;

namespace Sanzen.UI;

/// <summary>
/// La pagina «Grafica» delle Opzioni (SNZ-96, RF-105): il livello e le singole voci, che cambiano
/// <see cref="GraphicsOptions"/>: valgono subito, e si scrivono finito il gesto. Cambiando una voce il livello diventa
/// «Personalizzata»; «Mostra prestazioni» non è una voce del livello. Ogni voce è una riga di pulsanti, così la croce
/// del controller basta per tutto.
/// </summary>
public partial class GraphicsScreen : VBoxContainer, IMenuScreen
{
    private const string TextPrefix = "menu.options.graphics.";
    private const string PercentKey = TextPrefix + "render_scale.percent";
    private static readonly StringName CancelAction = "ui_cancel";

    private readonly Dictionary<string, Button> _choices = [];
    private readonly List<(Button Button, Func<bool> IsChosen)> _buttons = [];

    public event Action? Closed;

    /// <summary>I pulsanti delle scelte, per voce e valore: <c>level.low</c>, <c>max_fps.30</c>, <c>shadows.off</c>.</summary>
    public IReadOnlyDictionary<string, Button> Choices => _choices;

    public Label CustomLabel => GetNode<Label>("Voices/Level/Custom");

    public CheckButton VSync => GetNode<CheckButton>("Voices/VSync");

    public HSlider RenderScale => GetNode<HSlider>("Voices/RenderScale/Slider");

    public Label RenderScaleValue => GetNode<Label>("Voices/RenderScale/Value");

    public CheckButton ShowPerformance => GetNode<CheckButton>("Voices/ShowPerformance");

    public Button BackButton => GetNode<Button>("Back");

    private static GraphicsSettings Settings => GraphicsOptions.Settings;

    private static GraphicsValues? Values => GraphicsOptions.Values;

    public override void _EnterTree()
    {
        GraphicsOptions.Changed += Refresh;
        Localization.LanguageChanged += Refresh;
    }

    public override void _ExitTree()
    {
        GraphicsOptions.Changed -= Refresh;
        Localization.LanguageChanged -= Refresh;
    }

    public override void _Ready()
    {
        AddChoices("Level", "level", Enum.GetValues<GraphicsLevel>(), level => !Settings.Custom && Settings.Level == level, level => Use(Settings.Choose(level)));
        AddChoices("ScreenMode", "screen_mode", Enum.GetValues<ScreenMode>(), mode => Settings.ScreenMode == mode, mode => Change(Settings with { ScreenMode = mode }));
        AddChoices("MaxFps", "max_fps", GraphicsValues.FrameLimits, limit => Values?.MaxFps == limit, limit => Change(Settings with { MaxFps = limit }));
        AddChoices("Shadows", "shadows", Enum.GetValues<ShadowQuality>(), shadows => Values?.Shadows == shadows, shadows => Change(Settings with { Shadows = shadows }));
        AddChoices("Antialiasing", "antialiasing", Enum.GetValues<Antialiasing>(), samples => Values?.Antialiasing == samples, samples => Change(Settings with { Antialiasing = samples }));
        AddChoices("ViewDistance", "view_distance", Enum.GetValues<ViewDistance>(), distance => Values?.ViewDistance == distance, distance => Change(Settings with { ViewDistance = distance }));
        GetNode("Voices/Level").MoveChild(CustomLabel, -1);

        VSync.Toggled += on => Change(Settings with { VSync = on });
        ShowPerformance.Toggled += on => Use(Settings with { ShowPerformance = on });
        ConnectRenderScale();
        BackButton.Pressed += () => Closed?.Invoke();
        LinkRows();
        Refresh();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (IsVisibleInTree() && @event.IsActionPressed(CancelAction))
        {
            GetViewport().SetInputAsHandled();
            Closed?.Invoke();
        }
    }

    public void FocusFirst() => (_buttons.Find(choice => choice.Button.ButtonPressed).Button ?? BackButton).GrabFocus();

    private void AddChoices<T>(string row, string voice, IEnumerable<T> values, Func<T, bool> isChosen, Action<T> choose)
        where T : notnull
    {
        foreach (var value in values)
        {
            var name = $"{voice}.{value.ToString()!.ToLowerInvariant()}";
            var button = new Button { Text = TextPrefix + name, ToggleMode = true };
            button.Pressed += () =>
            {
                if (isChosen(value))
                {
                    // Premuto quello già scelto: il pulsante resta giù e niente cambia.
                    Refresh();
                    return;
                }

                choose(value);
            };
            GetNode($"Voices/{row}").AddChild(button);
            _choices[name] = button;
            _buttons.Add((button, () => isChosen(value)));
        }
    }

    // Con la croce in su e in giù si passa di riga in riga, fino a «Indietro»: le righe hanno larghezze diverse, e il vicino più
    // prossimo che sceglierebbe il motore può saltarne una corta, come quella di un interruttore (SNZ-75).
    private void LinkRows()
    {
        var voices = GetNode("Voices");
        var rows = new List<List<Control>>();
        for (var index = 1; index < voices.GetChildCount(); index += 2)
        {
            var row = voices.GetChild<Control>(index);
            var focusable = row.FocusMode == FocusModeEnum.All ? [row] : row.GetChildren().OfType<Control>().Where(child => child.FocusMode == FocusModeEnum.All).ToList();
            rows.Add(focusable);
        }

        rows.Add([BackButton]);
        for (var index = 0; index < rows.Count; index++)
        {
            foreach (var control in rows[index])
            {
                if (index > 0)
                {
                    control.FocusNeighborTop = control.GetPathTo(rows[index - 1][0]);
                }

                if (index < rows.Count - 1)
                {
                    control.FocusNeighborBottom = control.GetPathTo(rows[index + 1][0]);
                }
            }
        }
    }

    // Trascinando vale subito ma si scrive solo lasciando, come le sensibilità della camera.
    private void ConnectRenderScale()
    {
        RenderScale.MinValue = GraphicsValues.MinRenderScale;
        RenderScale.MaxValue = GraphicsValues.MaxRenderScale;
        var dragging = false;
        RenderScale.DragStarted += () => dragging = true;
        RenderScale.DragEnded += _ =>
        {
            dragging = false;
            GraphicsOptions.Save();
        };
        RenderScale.ValueChanged += percent =>
        {
            GraphicsOptions.Use(Settings with { RenderScale = (int)percent, Custom = true });
            if (!dragging)
            {
                GraphicsOptions.Save();
            }
        };
    }

    /// <summary>Una voce cambiata a mano: il livello diventa «Personalizzata».</summary>
    private static void Change(GraphicsSettings settings) => Use(settings with { Custom = true });

    private static void Use(GraphicsSettings settings)
    {
        GraphicsOptions.Use(settings);
        GraphicsOptions.Save();
    }

    private void Refresh()
    {
        foreach (var (button, isChosen) in _buttons)
        {
            button.SetPressedNoSignal(isChosen());
        }

        CustomLabel.Visible = Settings.Custom;
        ShowPerformance.SetPressedNoSignal(Settings.ShowPerformance);
        if (Values is { } values)
        {
            VSync.SetPressedNoSignal(values.VSync);
            RenderScale.SetValueNoSignal(values.RenderScale);
            RenderScaleValue.Text = TextTemplate.Fill(Tr(PercentKey), new Dictionary<string, string> { ["value"] = values.RenderScale.ToString(CultureInfo.InvariantCulture) });
        }
    }
}
