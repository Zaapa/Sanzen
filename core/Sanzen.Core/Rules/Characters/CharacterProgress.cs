namespace Sanzen.Core.Rules.Characters;

/// <summary>
/// La crescita di un personaggio. Dalla SNZ-348 (ND-05, D-90) non ci sono più livello ed esperienza (T-014): tutta la crescita è per i punti di
/// classe, <see cref="Classes"/> (SNZ-345): per ogni classe i punti non spesi e i nodi sbloccati del suo albero, <see cref="ClassBook"/>; <c>null</c>
/// vale <see cref="ClassBook.Empty"/> (<see cref="Book"/>). L'esperienza del job (SNZ-273) è un'altra cosa: sale lavorando alla Fucina o al
/// Laboratorio e per ora si conta soltanto; i livelli del job non ci sono ancora (MINIGIOCO_FABBRO §4.3, D-3). Sta nello stato persistente del
/// personaggio (il salvataggio) e non si tocca alla morte (T-042).
/// </summary>
public readonly record struct CharacterProgress(int JobExperience = 0, ClassBook? Classes = null)
{
    /// <summary>Le classi del personaggio: <see cref="Classes"/>, o il libro vuoto se non ne ha.</summary>
    public ClassBook Book => Classes ?? ClassBook.Empty;

    /// <summary>
    /// Uguali se hanno gli stessi numeri: esperienza del job e classi confrontate per valore (<see cref="ClassBook"/>), con <c>null</c> uguale al
    /// libro vuoto. Il confronto di un record per riferimento del libro darebbe diversi due progressi uguali.
    /// </summary>
    public bool Equals(CharacterProgress other) => JobExperience == other.JobExperience && Book.Equals(other.Book);

    public override int GetHashCode() => HashCode.Combine(JobExperience, Book);

    /// <summary>Il personaggio appena creato: nessun punto, nessun nodo, nessuna esperienza del job.</summary>
    public static CharacterProgress Start => new(0);
}
