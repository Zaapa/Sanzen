namespace Sanzen.Core.Common.Commands;

/// <summary>Un comando letto: quale, e il valore di ogni argomento, <c>null</c> per uno facoltativo non scritto.</summary>
public sealed record ParsedCommand(CommandSpec Spec, IReadOnlyList<CommandValue?> Values)
{
    /// <summary>Il testo dell'argomento <paramref name="index"/>.</summary>
    public string Text(int index) => Values[index]?.Text ?? throw new InvalidOperationException($"{Spec.Name}: l'argomento {index} non c'è.");

    /// <summary>Il numero dell'argomento <paramref name="index"/>, o <paramref name="otherwise"/> se non è stato scritto.</summary>
    public int Number(int index, int otherwise = 0) => index < Values.Count && Values[index] is { } value ? value.Number : otherwise;
}
