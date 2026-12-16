namespace Sanzen.Core.Common.Commands;

/// <summary>Un argomento di un comando della console di prova (SNZ-213).</summary>
/// <param name="Label">Come si chiama nell'aiuto: «luogo», «quanti».</param>
/// <param name="Kind">Che cosa ci si scrive.</param>
/// <param name="Optional">Se si può non scrivere: allora vale il suo valore di base, che decide chi esegue il comando.</param>
public sealed record CommandArgument(string Label, CommandArgumentKind Kind, bool Optional = false)
{
    /// <summary>Come si scrive nell'aiuto: <c>‹luogo›</c>, o <c>[quanti]</c> se si può non scrivere.</summary>
    public string Usage => Optional ? $"[{Label}]" : $"‹{Label}›";
}
