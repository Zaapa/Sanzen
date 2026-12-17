namespace Sanzen.Core.Common.Commands;

/// <summary>
/// Un comando della console di prova (SNZ-213): il nome, di una o più parole («vai», «vita piena»), la chiave del testo che lo spiega
/// nell'aiuto e gli argomenti, nell'ordine. Lo esegue chi lo trova nella sua tabella.
/// </summary>
public sealed record CommandSpec(string Name, string HelpKey, IReadOnlyList<CommandArgument> Arguments)
{
    /// <summary>Le parole del nome.</summary>
    public IReadOnlyList<string> Words => Name.Split(' ', StringSplitOptions.RemoveEmptyEntries);

    /// <summary>Come si scrive: <c>nemico ‹specie› [quanti]</c>.</summary>
    public string Usage => Arguments.Count == 0 ? Name : $"{Name} {string.Join(' ', Arguments.Select(argument => argument.Usage))}";
}
