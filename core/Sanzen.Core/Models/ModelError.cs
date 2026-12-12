using Sanzen.Core.Common;

namespace Sanzen.Core.Models;

/// <summary>
/// Un problema di un modello (ARCHITETTURA §7.4, «Errori»): il file, l'elemento (il nome, o l'uuid se
/// non ne ha; il campo se il problema è del file) e il motivo. Lo legge chi ha fatto il modello,
/// nell'uscita di <c>strumenti/import</c> o dell'editor: non è un testo del gioco.
/// </summary>
public sealed record ModelError(string File, string Element, string Reason) : Error("model_invalid", Reason)
{
    /// <summary>Sempre una riga sola: un a capo in un nome si scrive <c>\u000a</c>.</summary>
    public override string ToString() =>
        string.Concat($"{File}: {Element}: {Reason}".Select(c => char.IsControl(c) ? $"\\u{(int)c:x4}" : c.ToString()));
}
