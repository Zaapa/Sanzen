using Godot;

namespace Sanzen.Tests;

/// <summary>
/// Il campionario del tema «Forgia» (SNZ-75), solo per le prove e le catture: ogni tipo di controllo nei suoi stati (tasti
/// normale, acceso, disattivato e col focus; tendina, caselle, scelte, interruttori, campi di testo, schede, cursore, barre),
/// con le chiavi di testi.csv. Così si vede lo stile anche dei controlli che le schermate di oggi non usano ancora.
/// </summary>
public static class SampleSheet
{
    /// <summary>Il tasto che prende il focus per la cattura.</summary>
    public const string FocusedPath = "Frame/Rows/Buttons/Focused";

    public static Control Build()
    {
        var root = new CenterContainer { Name = "SampleSheet" };
        root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        var frame = Add(root, new PanelContainer { Name = "Frame" });

        var rows = Add(frame, new VBoxContainer { Name = "Rows" });
        rows.AddThemeConstantOverride("separation", 18);
        Add(rows, new Label { Name = "Title", Text = "menu.options.title", ThemeTypeVariation = "HeaderLabel" });

        var buttons = Row(rows, "Buttons");
        Add(buttons, new Button { Name = "Normal", Text = "menu.main.new_game" });
        Add(buttons, new Button { Name = "Focused", Text = "menu.main.continue" });
        Add(buttons, new Button { Name = "Pressed", Text = "menu.options.camera.shoulder.left", ToggleMode = true, ButtonPressed = true });
        Add(buttons, new Button { Name = "Disabled", Text = "menu.main.host", Disabled = true });

        var choices = Row(rows, "Choices");
        var option = Add(choices, new OptionButton { Name = "Option" });
        option.AddItem("menu.options.camera.shoulder.left");
        option.AddItem("menu.options.camera.shoulder.right");
        option.Select(0);
        Add(choices, new CheckBox { Name = "Checked", Text = "menu.options.camera.invert_y", ButtonPressed = true });
        Add(choices, new CheckBox { Name = "Unchecked", Text = "menu.options.graphics.v_sync" });

        var radios = Row(rows, "Radios");
        var group = new ButtonGroup();
        Add(radios, new CheckBox { Name = "RadioOn", Text = "menu.options.camera.shoulder.left", ButtonGroup = group, ButtonPressed = true });
        Add(radios, new CheckBox { Name = "RadioOff", Text = "menu.options.camera.shoulder.right", ButtonGroup = group });
        Add(radios, new CheckButton { Name = "SwitchOn", Text = "menu.options.graphics.show_performance", ButtonPressed = true });
        Add(radios, new CheckButton { Name = "SwitchOff", Text = "menu.options.graphics.v_sync" });

        var fields = Row(rows, "Fields");
        Add(fields, new LineEdit { Name = "Written", Text = "SZN-4F7Q-K2M9-RX8T", CustomMinimumSize = new Vector2(340, 0) });
        Add(fields, new LineEdit { Name = "Empty", PlaceholderText = "menu.join.field", CustomMinimumSize = new Vector2(340, 0) });
        Add(fields, new LineEdit { Name = "ReadOnly", Text = "192.168.1.20", Editable = false, CustomMinimumSize = new Vector2(240, 0) });

        var tabs = Add(rows, new TabContainer { Name = "Tabs", CustomMinimumSize = new Vector2(0, 150) });
        Add(tabs, new Label { Name = "Controls", Text = "menu.options.controls.mouse_aim", AutowrapMode = TextServer.AutowrapMode.WordSmart });
        Add(tabs, new Label { Name = "Graphics", Text = "menu.options.graphics.level" });
        Add(tabs, new Label { Name = "Camera", Text = "menu.options.camera.shoulder" });
        tabs.SetTabTitle(0, "menu.options.controls");
        tabs.SetTabTitle(1, "menu.options.graphics");
        tabs.SetTabTitle(2, "menu.options.camera");
        tabs.SetTabDisabled(2, true);
        tabs.CurrentTab = 0;

        var bars = Row(rows, "Bars");
        Add(bars, new HSlider { Name = "Slider", CustomMinimumSize = new Vector2(300, 0), Value = 60, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter });
        Add(bars, new ProgressBar { Name = "Health", ThemeTypeVariation = "HealthBar", CustomMinimumSize = new Vector2(300, 30), Value = 70, ShowPercentage = false, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter });
        Add(bars, new Button { Name = "Slot", Text = "inventory.slot_empty", ThemeTypeVariation = "SlotButton", CustomMinimumSize = new Vector2(120, 0) });
        return root;
    }

    private static HBoxContainer Row(Control parent, string name)
    {
        var row = Add(parent, new HBoxContainer { Name = name });
        row.AddThemeConstantOverride("separation", 18);
        return row;
    }

    private static T Add<T>(Control parent, T child)
        where T : Control
    {
        parent.AddChild(child);
        return child;
    }
}
