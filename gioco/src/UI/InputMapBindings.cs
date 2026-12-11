using System.Collections.Generic;
using Godot;
using Sanzen.Core.Rules.Characters;

namespace Sanzen.UI;

/// <summary>
/// Le azioni della InputMap (cioè <c>[input]</c> di project.godot) coi loro comandi, tradotte nei tipi
/// di Sanzen.Core per <see cref="ControlScheme"/>: lo schema dei comandi non ha un secondo elenco.
/// </summary>
public static class InputMapBindings
{
    public static IReadOnlyList<ActionBindings> Read()
    {
        var actions = new List<ActionBindings>();
        foreach (var action in InputMap.GetActions())
        {
            var bindings = new List<InputBinding>();
            foreach (var inputEvent in InputMap.ActionGetEvents(action))
            {
                if (ToBinding(inputEvent) is { } binding)
                {
                    bindings.Add(binding);
                }
            }

            actions.Add(new ActionBindings(action.ToString(), bindings));
        }

        return actions;
    }

    private static InputBinding? ToBinding(InputEvent inputEvent) => inputEvent switch
    {
        InputEventKey key => InputBinding.Key(OS.GetKeycodeString(key.PhysicalKeycode != Key.None ? key.PhysicalKeycode : key.Keycode)),
        InputEventMouseButton mouse => InputBinding.MouseButton((int)mouse.ButtonIndex),
        InputEventJoypadButton button => InputBinding.GamepadButton((int)button.ButtonIndex),
        InputEventJoypadMotion motion => InputBinding.GamepadAxis((int)motion.Axis, motion.AxisValue),
        _ => null,
    };
}
