using System.Globalization;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Levels;

/// <summary>
/// I codici degli errori di un <c>.livello</c>, tradotti come quelli degli altri dati con <c>error.content.&lt;codice&gt;</c>.
/// L'errore è un <see cref="ContentError"/>: il file porta in coda la riga, e al posto del campo c'è la parte.
/// </summary>
public static class LevelErrorCodes
{
    /// <summary>La prima riga non è <c>sanzen-livello 1</c>.</summary>
    public const string Header = "level_header";

    /// <summary>Una riga che non ha la forma attesa: il dettaglio dice quale.</summary>
    public const string Line = "level_line";

    /// <summary>Manca una parte obbligatoria.</summary>
    public const string MissingPart = "level_missing_part";

    /// <summary>Una cosa scritta due volte (una riga dell'intestazione, uno strato, un simbolo, un luogo).</summary>
    public const string Repeated = "level_repeated";

    /// <summary>Uno strato con righe in più, in meno o della lunghezza sbagliata.</summary>
    public const string LayerSize = "level_layer_size";

    /// <summary>Un simbolo che la legenda non ha.</summary>
    public const string UnknownSymbol = "level_unknown_symbol";

    /// <summary>Un edificio che non c'è.</summary>
    public const string UnknownBuilding = "level_unknown_building";

    /// <summary>Un marcatore che il gioco non conosce.</summary>
    public const string UnknownMarker = "level_unknown_marker";

    /// <summary>Una cosa fuori dalle dimensioni del luogo.</summary>
    public const string Outside = "level_outside";

    /// <summary>Due edifici nelle stesse celle.</summary>
    public const string Overlap = "level_overlap";

    /// <summary>Più pezzi di quanti un luogo ne può avere, edifici e cose sparse compresi.</summary>
    public const string TooMany = "level_too_many";

    /// <summary>L'errore di una riga: <c>campo.livello:12</c>, come lo scrive un compilatore.</summary>
    internal static ContentError At(string file, int line, string part, string code, string detail) =>
        new(string.Create(CultureInfo.InvariantCulture, $"{file}:{line}"), string.Empty, part, code, detail);
}
