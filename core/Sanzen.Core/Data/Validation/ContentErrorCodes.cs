namespace Sanzen.Core.Data.Validation;

/// <summary>
/// I codici degli errori nei dati di gioco: stabili, la UI li traduce con
/// <c>error.content.&lt;codice&gt;</c>.
/// </summary>
public static class ContentErrorCodes
{
    /// <summary>Il file di definizioni manca.</summary>
    public const string MissingFile = "missing_file";

    /// <summary>Il testo non è JSON valido (sintassi, commenti, virgole in coda, chiavi ripetute).</summary>
    public const string InvalidJson = "invalid_json";

    /// <summary>Il file non ha la forma comune: un oggetto col solo campo <c>entries</c>, un array di oggetti.</summary>
    public const string InvalidShape = "invalid_shape";

    /// <summary>La definizione ha <c>id</c>, ma non come primo campo.</summary>
    public const string IdNotFirst = "id_not_first";

    /// <summary>L'ID non rispetta <c>^[a-z][a-z0-9_]{1,39}$</c>.</summary>
    public const string InvalidId = "invalid_id";

    /// <summary>L'ID è già usato da un'altra definizione dello stesso file.</summary>
    public const string DuplicateId = "duplicate_id";

    /// <summary>Un campo che il record non conosce.</summary>
    public const string UnknownField = "unknown_field";

    /// <summary>Manca un campo obbligatorio.</summary>
    public const string MissingField = "missing_field";

    /// <summary>Il valore non è del tipo del campo (o è <c>null</c> dove non è ammesso).</summary>
    public const string InvalidValue = "invalid_value";

    /// <summary>Un ID citato non esiste nel suo registro.</summary>
    public const string UnknownReference = "unknown_reference";

    /// <summary>Un valore fuori dall'intervallo ammesso (per esempio una probabilità fuori da [0, 1]).</summary>
    public const string OutOfRange = "out_of_range";

    /// <summary>Un giro di riferimenti che non finisce, come i prerequisiti di un albero di classe che si richiedono a vicenda (SNZ-345).</summary>
    public const string Cycle = "cycle";
}
