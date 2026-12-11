namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// Lo schema dei comandi delle Opzioni (T-007, RF-01), ricavato dalle azioni della InputMap, cioè da
/// <c>[input]</c> di project.godot: un'azione nuova compare da sola, senza un secondo elenco. Delle azioni
/// del motore per i menu (<c>ui_…</c>, decine) ci sono solo Conferma e Indietro (<see cref="ShownEngineActions"/>),
/// coi comandi che dà loro la InputMap. Il nome dell'azione è la chiave
/// <c>controls.action.&lt;azione&gt;</c>; levette e pulsanti hanno chiavi ricavate dall'indice, i tasti il
/// nome che dà loro il motore.
/// </summary>
public static class ControlScheme
{
    public const string EngineActionPrefix = "ui_";

    /// <summary>Le azioni del motore che lo schema mostra: confermare e tornare indietro nei menu.</summary>
    public static IReadOnlyList<string> ShownEngineActions { get; } = ["ui_accept", "ui_cancel"];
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
                .Where(action => IsShown(action.Action))
                .Select(action => new ControlSchemeRow(
                    action.Action,
                    ActionTextKeyPrefix + action.Action,
                    Labels(action.Bindings.Where(binding => binding.IsKeyboardMouse)),
                    Labels(action.Bindings.Where(binding => !binding.IsKeyboardMouse)))),
        ];
    }

    /// <summary>Vero per le azioni del gioco e per quelle del motore in <see cref="ShownEngineActions"/>.</summary>
    public static bool IsShown(string action) =>
        !action.StartsWith(EngineActionPrefix, StringComparison.Ordinal) || ShownEngineActions.Contains(action);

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
