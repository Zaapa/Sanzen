namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// Il livello e l'esperienza di un personaggio (T-014, RF-12): l'esperienza è il totale guadagnato da
/// sempre, il livello quello raggiunto. Stanno nello stato persistente del personaggio (il salvataggio,
/// <c>characters[].level</c> ed <c>experience</c>) e non si toccano alla morte (T-042). L'esperienza del job (SNZ-273) è un'altra cosa: sale
/// lavorando alla Fucina o al Laboratorio e per ora si conta soltanto; i livelli del job non ci sono ancora (MINIGIOCO_FABBRO §4.3, D-3).
/// Le classi (SNZ-345, D-90) stanno qui accanto: per ogni classe i punti non spesi e i nodi sbloccati del suo albero, <see cref="ClassBook"/>;
/// <c>null</c> vale <see cref="ClassBook.Empty"/> (<see cref="Book"/>).
/// </summary>
public readonly record struct CharacterProgress(int Level, int Experience, int JobExperience = 0, ClassBook? Classes = null)
{
    /// <summary>Le classi del personaggio: <see cref="Classes"/>, o il libro vuoto se non ne ha.</summary>
    public ClassBook Book => Classes ?? ClassBook.Empty;

    /// <summary>Il personaggio appena creato: livello 1, nessuna esperienza.</summary>
    public static CharacterProgress Start => new(1, 0);
}
