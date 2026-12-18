using Sanzen.Core.Rules.Characters;

namespace Sanzen.Core.Tests.Rules.Characters;

/// <summary>
/// T-007: lo schema dei comandi delle Opzioni si ricava dalle azioni della InputMap (quelle di
/// <c>[input]</c> in project.godot), non da un secondo elenco: un'azione per riga, nell'ordine dato,
/// con i comandi di tastiera e mouse da una parte e quelli del controller dall'altra.
/// </summary>
public class ControlSchemeTests
{
    private static readonly InputBinding KeyA = InputBinding.Key("A");
    private static readonly InputBinding LeftStickLeft = InputBinding.GamepadAxis(0, -1f);

    [Fact]
    public void EachGameAction_IsARow_InTheGivenOrder_WithItsTextKey()
    {
        var rows = ControlScheme.Build(
        [
            new ActionBindings("move_left", [KeyA, LeftStickLeft]),
            new ActionBindings("aim_up", [InputBinding.GamepadAxis(3, -1f)]),
        ]);

        Assert.Equal(["move_left", "aim_up"], rows.Select(row => row.Action));
        Assert.Equal(["controls.action.move_left", "controls.action.aim_up"], rows.Select(row => row.ActionTextKey));
    }

    [Fact]
    public void TheEngineMenuActions_AreNotPartOfTheScheme_ExceptConfirmAndBack()
    {
        var rows = ControlScheme.Build(
        [
            new ActionBindings("ui_up", [InputBinding.Key("Up")]),
            new ActionBindings("ui_accept", [InputBinding.Key("Enter"), InputBinding.GamepadButton(0)]),
            new ActionBindings("ui_text_newline", [InputBinding.Key("Enter")]),
            new ActionBindings("ui_cancel", [InputBinding.Key("Escape"), InputBinding.GamepadButton(1)]),
            new ActionBindings("move_up", [InputBinding.Key("W")]),
        ]);

        Assert.Equal(["ui_accept", "ui_cancel", "move_up"], rows.Select(row => row.Action));
        Assert.Equal("controls.action.ui_accept", rows[0].ActionTextKey);
        Assert.Equal([BindingLabel.Text("controls.gamepad.button_0")], rows[0].Gamepad);
        Assert.Equal([BindingLabel.Literal("Escape")], rows[1].KeyboardMouse);
    }

    [Fact]
    public void KeysAndMouse_GoToTheKeyboardColumn_StickAndButtons_ToTheControllerColumn()
    {
        var row = Assert.Single(ControlScheme.Build(
        [
            new ActionBindings("attack", [KeyA, InputBinding.MouseButton(1), LeftStickLeft, InputBinding.GamepadButton(0)]),
        ]));

        Assert.Equal([BindingLabel.Literal("A"), BindingLabel.Text("controls.mouse.button_1")], row.KeyboardMouse);
        Assert.Equal([BindingLabel.Text("controls.gamepad.axis_0_minus"), BindingLabel.Text("controls.gamepad.button_0")], row.Gamepad);
    }

    // SNZ-284: la mescolata va con la levetta in cerchio; i suoi quattro versi in una voce sola, se no la colonna esce dalle Opzioni.
    [Fact]
    public void AStickInEveryDirection_IsOneLabel_TheStickRound()
    {
        var row = Assert.Single(ControlScheme.Build(
        [
            new ActionBindings("craft_stir",
            [
                InputBinding.Key("W"), InputBinding.GamepadAxis(3, -1f), InputBinding.GamepadAxis(2, 1f), InputBinding.GamepadAxis(3, 1f),
                InputBinding.GamepadAxis(2, -1f), InputBinding.GamepadAxis(1, 1f), InputBinding.GamepadButton(0),
            ]),
        ]));

        Assert.Equal(
            [BindingLabel.Text("controls.gamepad.stick_1_round"), BindingLabel.Text("controls.gamepad.axis_1_plus"), BindingLabel.Text("controls.gamepad.button_0")],
            row.Gamepad);
    }

    [Theory]
    [InlineData(0, -1f, "controls.gamepad.axis_0_minus")]
    [InlineData(1, 1f, "controls.gamepad.axis_1_plus")]
    [InlineData(3, -0.5f, "controls.gamepad.axis_3_minus")]
    public void AStickDirection_HasTheTextKeyOfItsAxisAndSide(int axis, float value, string expected)
    {
        var row = Assert.Single(ControlScheme.Build([new ActionBindings("move", [InputBinding.GamepadAxis(axis, value)])]));

        Assert.Equal(BindingLabel.Text(expected), Assert.Single(row.Gamepad));
    }

    [Fact]
    public void TheSameCommandTwice_IsShownOnce_AndAnActionWithoutKeys_HasAnEmptyColumn()
    {
        var row = Assert.Single(ControlScheme.Build([new ActionBindings("aim_left", [LeftStickLeft, LeftStickLeft])]));

        Assert.Single(row.Gamepad);
        Assert.Empty(row.KeyboardMouse);
    }

    [Fact]
    public void AKeyWithoutAName_IsLeftOut()
    {
        var row = Assert.Single(ControlScheme.Build([new ActionBindings("move", [InputBinding.Key(" "), KeyA])]));

        Assert.Equal([BindingLabel.Literal("A")], row.KeyboardMouse);
    }
}
