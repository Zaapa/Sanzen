using Sanzen.Core.Common;

namespace Sanzen.Core.Data.Validation;

/// <summary>
/// Un errore nei dati di gioco (ARCHITETTURA §11.2): il file, l'ID della definizione (o
/// <c>entries[i]</c> se non ha un ID leggibile; vuoto se l'errore è del file), il campo (con il
/// percorso dentro la definizione, come <c>loot[0].chance</c>), il codice del motivo e il dettaglio
/// coi valori del caso (solo valori: il motivo a schermo è la traduzione del codice).
/// </summary>
public sealed record ContentError(string File, string EntryId, string Field, string Code, string Detail)
    : Error(Code, Detail)
{
    /// <summary>Dove: il file, l'ID e il campo, senza quelli vuoti.</summary>
    public string Place => string.Join(" · ", new[] { File, EntryId, Field }.Where(part => part.Length > 0));

    public override string ToString() => $"{Place} · {Code}: {Detail}";
}
