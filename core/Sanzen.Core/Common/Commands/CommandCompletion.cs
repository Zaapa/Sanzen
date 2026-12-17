namespace Sanzen.Core.Common.Commands;

/// <summary>Il completamento col Tab: la riga completata fin dove è sicura, e fra che cosa si può ancora scegliere.</summary>
public sealed record CommandCompletion(string Line, IReadOnlyList<string> Choices);
