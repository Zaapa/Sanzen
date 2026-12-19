namespace Sanzen.Core.Rules.Dialogue;

/// <summary>Una scelta che si vede (SNZ-308): il suo ID e la chiave del suo testo.</summary>
public sealed record DialogueOption(string Id, string TextKey);
