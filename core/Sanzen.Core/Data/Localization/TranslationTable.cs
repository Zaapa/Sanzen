using System.Text;
using Sanzen.Core.Common;

namespace Sanzen.Core.Data.Localization;

/// <summary>
/// La tabella delle traduzioni (<c>gioco/testi/testi.csv</c>, colonne <c>keys,it,en</c>, ARCHITETTURA §9.4).
/// Un testo senza traduzione si mostra come la sua chiave, mai come uno spazio vuoto.
/// </summary>
public sealed class TranslationTable
{
    public const string ErrorCode = "invalid_translation_table";

    private static readonly string[] Header = ["keys", .. Languages.Supported];

    private readonly Dictionary<string, string[]> _rows;

    private TranslationTable(Dictionary<string, string[]> rows) => _rows = rows;

    public IReadOnlyCollection<string> Keys => _rows.Keys;

    public static Result<TranslationTable> Parse(string csv)
    {
        var records = ReadRecords(csv);
        if (records.Count == 0 || !records[0].SequenceEqual(Header, StringComparer.Ordinal))
        {
            return Fail($"la prima riga deve essere {string.Join(',', Header)}");
        }

        var rows = new Dictionary<string, string[]>(StringComparer.Ordinal);
        for (var index = 1; index < records.Count; index++)
        {
            var record = records[index];
            if (record.Count != Header.Length)
            {
                return Fail($"riga {index + 1}: {record.Count} colonne invece di {Header.Length}");
            }

            if (record[0].Length == 0)
            {
                return Fail($"riga {index + 1}: chiave vuota");
            }

            if (!rows.TryAdd(record[0], [.. record.Skip(1)]))
            {
                return Fail($"riga {index + 1}: la chiave {record[0]} è già nella tabella");
            }
        }

        return Result<TranslationTable>.Success(new TranslationTable(rows));
    }

    /// <summary>C'è un testo non vuoto per la chiave nella lingua.</summary>
    public bool Has(string key, string language)
    {
        var column = Array.IndexOf(Header, language) - 1;
        return column >= 0 && _rows.TryGetValue(key, out var texts) && texts[column].Length > 0;
    }

    /// <summary>Il testo nella lingua; senza traduzione, la chiave.</summary>
    public string Translate(string key, string language) =>
        Has(key, language) ? _rows[key][Array.IndexOf(Header, language) - 1] : key;

    /// <summary>Le coppie chiave-testo di una lingua (le sole con un testo), per chi le registra nel motore.</summary>
    public IEnumerable<KeyValuePair<string, string>> TextsOf(string language) =>
        _rows.Keys.Where(key => Has(key, language)).Select(key => new KeyValuePair<string, string>(key, Translate(key, language)));

    private static Result<TranslationTable> Fail(string detail) =>
        Result<TranslationTable>.Failure([new Error(ErrorCode, detail)]);

    // CSV come lo scrive un foglio di calcolo: virgole, testi fra virgolette (con "" per una virgoletta), a capo anche dentro le celle.
    private static List<List<string>> ReadRecords(string csv)
    {
        var records = new List<List<string>>();
        var record = new List<string>();
        var cell = new StringBuilder();
        var quoted = false;
        for (var index = 0; index < csv.Length; index++)
        {
            var character = csv[index];
            if (quoted)
            {
                if (character == '"' && index + 1 < csv.Length && csv[index + 1] == '"')
                {
                    cell.Append('"');
                    index++;
                }
                else if (character == '"')
                {
                    quoted = false;
                }
                else
                {
                    cell.Append(character);
                }

                continue;
            }

            switch (character)
            {
                case '"' when cell.Length == 0:
                    quoted = true;
                    break;
                case ',':
                    record.Add(cell.ToString());
                    cell.Clear();
                    break;
                case '\r':
                    break;
                case '\n':
                    EndRecord();
                    break;
                default:
                    cell.Append(character);
                    break;
            }
        }

        EndRecord();
        return records;

        void EndRecord()
        {
            if (record.Count > 0 || cell.Length > 0)
            {
                record.Add(cell.ToString());
                records.Add(record);
            }

            record = [];
            cell.Clear();
        }
    }
}
