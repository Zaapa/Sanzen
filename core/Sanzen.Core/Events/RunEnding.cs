namespace Sanzen.Core.Events;

/// <summary>Come è finita una run nel dungeon (SNZ-347): uscendo vivi, morendo, o divorati dal reset con dentro (D-82).</summary>
public enum RunEnding
{
    /// <summary>Uscita viva: dall'ingresso del piano 1, dall'uscita dopo il boss o con l'estrazione.</summary>
    Exit,

    /// <summary>Morte nel dungeon.</summary>
    Death,

    /// <summary>Divorati dal reset, rimasti dentro allo scadere (D-73, D-82): conta come la morte.</summary>
    Devoured,
}
