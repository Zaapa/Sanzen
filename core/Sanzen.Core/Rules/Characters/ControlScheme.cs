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

    /// <summary>
    /// La chiave di una levetta in tutti e quattro i versi, cioè in cerchio (SNZ-284, la mescolata): <c>controls.gamepad.stick_‹levetta›_round</c>,
    /// con la levetta 0 (gli assi 0 e 1) o 1 (gli assi 2 e 3).
    /// </summary>
    public const string GamepadStickKeyPrefix = "controls.gamepad.stick_";

    /// <summary>Le chiavi dei nomi corti dei pulsanti e delle levette, per il simbolo del tasto negli inviti (SNZ-217).</summary>
    public const string MouseGlyphKeyPrefix = "controls.glyph.mouse.button_";
    public const string GamepadButtonGlyphKeyPrefix = "controls.glyph.gamepad.button_";
    public const string GamepadAxisGlyphKeyPrefix = "controls.glyph.gamepad.axis_";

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

    /// <summary>
    /// Il simbolo del tasto di <paramref name="action"/> col dispositivo <paramref name="device"/> (SNZ-217): il suo primo comando per quel
    /// dispositivo; un tasto col suo nome così com'è, un pulsante o una levetta col nome corto (<see cref="GamepadButtonGlyphKeyPrefix"/>…).
    /// <c>null</c> se l'azione non ha comandi per il dispositivo.
    /// </summary>
    public static BindingLabel? Glyph(ActionBindings action, ControlDevice device)
    {
        ArgumentNullException.ThrowIfNull(action);
        foreach (var binding in action.Bindings)
        {
            if (binding.IsKeyboardMouse == (device == ControlDevice.KeyboardMouse) && GlyphOf(binding) is { } glyph)
            {
                return glyph;
            }
        }

        return null;
    }

    private static BindingLabel? GlyphOf(InputBinding binding) => binding.Kind switch
    {
        InputBindingKind.Key => string.IsNullOrWhiteSpace(binding.KeyName) ? null : BindingLabel.Literal(binding.KeyName),
        InputBindingKind.MouseButton => BindingLabel.Text($"{MouseGlyphKeyPrefix}{binding.Code}"),
        InputBindingKind.GamepadButton => BindingLabel.Text($"{GamepadButtonGlyphKeyPrefix}{binding.Code}"),
        InputBindingKind.GamepadAxis => BindingLabel.Text($"{GamepadAxisGlyphKeyPrefix}{binding.Code}_{(binding.Direction < 0 ? "minus" : "plus")}"),
        _ => null,
    };

    // Una levetta coi suoi quattro versi è una voce sola, al posto del primo.
    private static List<BindingLabel> Labels(IEnumerable<InputBinding> bindings)
    {
        var all = bindings.ToList();
        var labels = new List<BindingLabel>();
        foreach (var binding in all)
        {
            var label = binding.Kind == InputBindingKind.GamepadAxis && binding.Code is >= 0 and <= 3 && IsRound(all, binding.Code / 2)
                ? BindingLabel.Text($"{GamepadStickKeyPrefix}{binding.Code / 2}_round")
                : LabelOf(binding);
            if (label is not null && !labels.Contains(label))
            {
                labels.Add(label);
            }
        }

        return labels;
    }

    private static bool IsRound(List<InputBinding> bindings, int stick) =>
        new[] { (stick * 2, -1), (stick * 2, 1), ((stick * 2) + 1, -1), ((stick * 2) + 1, 1) }
            .All(way => bindings.Any(binding => binding.Kind == InputBindingKind.GamepadAxis && binding.Code == way.Item1 && binding.Direction == way.Item2));

    private static BindingLabel? LabelOf(InputBinding binding) => binding.Kind switch
    {
        InputBindingKind.Key => string.IsNullOrWhiteSpace(binding.KeyName) ? null : BindingLabel.Literal(binding.KeyName),
        InputBindingKind.MouseButton => BindingLabel.Text($"{MouseButtonKeyPrefix}{binding.Code}"),
        InputBindingKind.GamepadButton => BindingLabel.Text($"{GamepadButtonKeyPrefix}{binding.Code}"),
        InputBindingKind.GamepadAxis => BindingLabel.Text($"{GamepadAxisKeyPrefix}{binding.Code}_{(binding.Direction < 0 ? "minus" : "plus")}"),
        _ => null,
    };
}
