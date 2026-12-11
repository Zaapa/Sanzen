namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// Il testo di un comando nello schema: o il nome del tasto così com'è (<see cref="IsTextKey"/> falso),
/// o una chiave delle traduzioni (levette e pulsanti, che cambiano nome con la lingua).
/// </summary>
public sealed record BindingLabel(string Value, bool IsTextKey)
{
    public static BindingLabel Literal(string value) => new(value, false);

    public static BindingLabel Text(string key) => new(key, true);
}
