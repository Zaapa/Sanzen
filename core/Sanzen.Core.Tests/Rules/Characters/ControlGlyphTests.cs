using Sanzen.Core.Rules.Characters;

namespace Sanzen.Core.Tests.Rules.Characters;

/// <summary>
/// Il simbolo del tasto nell'invito (SNZ-217): viene dalla mappa dei comandi, col dispositivo usato per ultimo. Con tastiera e mouse il
/// primo tasto (o pulsante del mouse) dell'azione, così com'è; col controller il primo suo comando, con una chiave delle traduzioni corta.
/// </summary>
public class ControlGlyphTests
{
    private static readonly ActionBindings Interact = new("interact", [InputBinding.Key("E"), InputBinding.GamepadButton(2)]);

    [Fact]
    public void WithKeyboardAndMouse_TheKey_AsItIs() =>
        Assert.Equal(BindingLabel.Literal("E"), ControlScheme.Glyph(Interact, ControlDevice.KeyboardMouse));

    [Fact]
    public void WithTheController_TheShortNameOfTheButton() =>
        Assert.Equal(BindingLabel.Text("controls.glyph.gamepad.button_2"), ControlScheme.Glyph(Interact, ControlDevice.Gamepad));

    [Fact]
    public void TheFirstCommandOfTheDevice_EvenAfterTheOther()
    {
        var action = new ActionBindings("interact_next", [InputBinding.GamepadButton(12), InputBinding.MouseButton(5), InputBinding.Key("F")]);

        Assert.Equal(BindingLabel.Text("controls.glyph.mouse.button_5"), ControlScheme.Glyph(action, ControlDevice.KeyboardMouse));
        Assert.Equal(BindingLabel.Text("controls.glyph.gamepad.button_12"), ControlScheme.Glyph(action, ControlDevice.Gamepad));
    }

    [Fact]
    public void ALever_HasItsShortName_WithTheDirection() =>
        Assert.Equal(
            BindingLabel.Text("controls.glyph.gamepad.axis_5_plus"),
            ControlScheme.Glyph(new ActionBindings("attack", [InputBinding.GamepadAxis(5, 1f)]), ControlDevice.Gamepad));

    [Fact]
    public void NoCommandForTheDevice_NoSymbol() =>
        Assert.Null(ControlScheme.Glyph(new ActionBindings("aim_up", [InputBinding.GamepadAxis(3, -1f)]), ControlDevice.KeyboardMouse));
}
