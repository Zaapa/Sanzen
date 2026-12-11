namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// Il livello e l'esperienza di un personaggio (T-014, RF-12): l'esperienza è il totale guadagnato da
/// sempre, il livello quello raggiunto. Stanno nello stato persistente del personaggio (il salvataggio,
/// <c>characters[].level</c> ed <c>experience</c>) e non si toccano alla morte (T-042).
/// </summary>
public readonly record struct CharacterProgress(int Level, int Experience)
{
    /// <summary>Il personaggio appena creato: livello 1, nessuna esperienza.</summary>
    public static CharacterProgress Start => new(1, 0);
}
