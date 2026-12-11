namespace Sanzen.Core.Save;

/// <summary>
/// Una voce che la creazione del personaggio offre (una razza, una classe o un job): l'ID del contenuto e
/// le chiavi ricavate del nome e, dove c'è, della descrizione (ARCHITETTURA §11.2).
/// </summary>
/// <param name="DescriptionKey">La chiave della descrizione; <c>null</c> se il tipo non ne ha (le razze).</param>
public sealed record CharacterChoice(string Id, string NameKey, string? DescriptionKey);
