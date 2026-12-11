namespace Sanzen.Core.Rules.Characters;

/// <summary>Una riga dello schema dei comandi: l'azione, la chiave del suo nome e i comandi per dispositivo.</summary>
public sealed record ControlSchemeRow(
    string Action,
    string ActionTextKey,
    IReadOnlyList<BindingLabel> KeyboardMouse,
    IReadOnlyList<BindingLabel> Gamepad);
