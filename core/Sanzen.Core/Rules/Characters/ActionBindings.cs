namespace Sanzen.Core.Rules.Characters;

/// <summary>Un'azione della InputMap coi suoi comandi, nell'ordine in cui li ha il progetto.</summary>
public sealed record ActionBindings(string Action, IReadOnlyList<InputBinding> Bindings);
