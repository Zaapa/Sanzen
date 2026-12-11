namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// Lo schema dei comandi delle Opzioni (T-007, RF-01), ricavato dalle azioni della InputMap, cioè da
/// <c>[input]</c> di project.godot: un'azione nuova compare da sola, senza un secondo elenco. Le azioni
/// del motore per i menu (<c>ui_…</c>) non ne fanno parte. Il nome dell'azione è la chiave
/// <c>controls.action.&lt;azione&gt;</c>; levette e pulsanti hanno chiavi ricavate dall'indice, i tasti il
/// nome che dà loro il motore.
/// </summary>
public static class ControlScheme
{
    public const string EngineActionPrefix = "ui_";
    public const string ActionTextKeyPrefix = "controls.action.";
    public const string MouseButtonKeyPrefix = "controls.mouse.button_";
    public const string GamepadButtonKeyPrefix = "controls.gamepad.button_";
    public const string GamepadAxisKeyPrefix = "controls.gamepad.axis_";

    public static IReadOnlyList<ControlSchemeRow> Build(IReadOnlyList<ActionBindings> actions)
    {
        ArgumentNullException.ThrowIfNull(actions);
        return
        [
            .. actions
                .Where(action => !action.Action.StartsWith(EngineActionPrefix, StringComparison.Ordinal))
                .Select(action => new ControlSchemeRow(
                    action.Action,
                    ActionTextKeyPrefix + action.Action,
                    Labels(action.Bindings.Where(binding => binding.IsKeyboardMouse)),
                    Labels(action.Bindings.Where(binding => !binding.IsKeyboardMouse)))),
        ];
    }

    private static List<BindingLabel> Labels(IEnumerable<InputBinding> bindings) =>
        [.. bindings.Select(LabelOf).OfType<BindingLabel>().Distinct()];

    private static BindingLabel? LabelOf(InputBinding binding) => binding.Kind switch
    {
        InputBindingKind.Key => string.IsNullOrWhiteSpace(binding.KeyName) ? null : BindingLabel.Literal(binding.KeyName),
        InputBindingKind.MouseButton => BindingLabel.Text($"{MouseButtonKeyPrefix}{binding.Code}"),
        InputBindingKind.GamepadButton => BindingLabel.Text($"{GamepadButtonKeyPrefix}{binding.Code}"),
        InputBindingKind.GamepadAxis => BindingLabel.Text($"{GamepadAxisKeyPrefix}{binding.Code}_{(binding.Direction < 0 ? "minus" : "plus")}"),
        _ => null,
    };
}
