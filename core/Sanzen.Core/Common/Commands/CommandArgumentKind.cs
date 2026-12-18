namespace Sanzen.Core.Common.Commands;

/// <summary>Che cosa si scrive in un argomento di un comando della console di prova (SNZ-213).</summary>
public enum CommandArgumentKind
{
    /// <summary>Il nome di un luogo: un <c>.livello</c> del gioco, stanza o edificio.</summary>
    Place,

    /// <summary>Una specie di <c>specie.json</c>.</summary>
    Species,

    /// <summary>Un oggetto di <c>oggetti.json</c>.</summary>
    Item,

    /// <summary>Il grado di un oggetto (SNZ-272): <c>common</c>, <c>good</c>, <c>fine</c> o <c>masterwork</c>.</summary>
    Grade,

    /// <summary>Quanti, da 1 a <see cref="CommandLine.MaxCount"/>.</summary>
    Count,

    /// <summary>Un'ora del giorno, <c>hh:mm</c>.</summary>
    Clock,

    /// <summary>Un giorno della partita, da 1.</summary>
    Day,

    /// <summary>Un annuncio della bacheca, di <c>quest.json</c> (SNZ-367).</summary>
    Quest,
}
