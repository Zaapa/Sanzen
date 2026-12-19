using System.Globalization;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Validation;

namespace Sanzen.Core.Levels;

/// <summary>
/// Legge un <c>.livello</c> (ARCHITETTURA §7.5). Guarda solo la forma: se i pezzi e gli edifici che nomina ci sono lo dice
/// <see cref="LevelLibrary"/>. Gli errori si raccolgono tutti, ognuno con la sua riga, senza fermarsi al primo.
/// </summary>
public sealed class LevelReader
{
    public const string FirstLine = "sanzen-livello 1";

    /// <summary>La cella vuota, in ogni strato e in ogni griglia dei giri.</summary>
    public const char Empty = '.';

    /// <summary>L'uscita di una porta: due celle (§7.5). Un passaggio più largo lo scrive.</summary>
    public const int DoorWidth = 2;

    private const int MaxSide = 512;
    private const int MaxLayers = 32;
    private const float MaxDegrees = 360f;

    // Il modello più grande, ingrandito al massimo, resta più piccolo di una regione.
    private const float MinScale = 0.1f;
    private const float MaxScale = 10f;

    // Un ciuffo ogni 25 cm: di più non si vede, e costa.
    private const float MinPerCell = 0.001f;
    private const float MaxPerCell = 16f;

    private static readonly Dictionary<string, LevelKind> Kinds = new(StringComparer.Ordinal)
    {
        ["campo_base"] = LevelKind.BaseCamp,
        ["citta"] = LevelKind.Town,
        ["regione"] = LevelKind.Region,
        ["stanza_ingresso"] = LevelKind.EntranceRoom,
        ["stanza"] = LevelKind.Room,
        ["stanza_boss"] = LevelKind.BossRoom,
        ["edificio"] = LevelKind.Building,
    };

    private static readonly Dictionary<string, LevelSide> Sides = new(StringComparer.Ordinal)
    {
        ["nord"] = LevelSide.North,
        ["ovest"] = LevelSide.West,
        ["sud"] = LevelSide.South,
        ["est"] = LevelSide.East,
    };

    private static readonly Dictionary<string, LevelMarkerKind> MarkerKinds = new(StringComparer.Ordinal)
    {
        ["inizio"] = LevelMarkerKind.Start,
        ["uscita"] = LevelMarkerKind.Exit,
        ["portale"] = LevelMarkerKind.Portal,
        ["ingresso_dungeon"] = LevelMarkerKind.DungeonEntrance,
        ["nemico"] = LevelMarkerKind.Enemy,
        ["bottino"] = LevelMarkerKind.Loot,
        ["distruttibile"] = LevelMarkerKind.Breakable,
        ["nodo_minerale"] = LevelMarkerKind.OreNode,
        ["nodo_erba"] = LevelMarkerKind.HerbNode,
        ["lotto"] = LevelMarkerKind.Plot,
        ["letto"] = LevelMarkerKind.Bed,
        ["baule"] = LevelMarkerKind.Chest,
        ["mercante"] = LevelMarkerKind.Merchant,
        ["luce"] = LevelMarkerKind.Light,
        ["struttura"] = LevelMarkerKind.Structure,
        ["grande_cassa"] = LevelMarkerKind.GroupChest,
        ["punto"] = LevelMarkerKind.Point,
        ["albero_classe"] = LevelMarkerKind.ClassTree,
        ["bacheca"] = LevelMarkerKind.QuestBoard,
        ["bancone"] = LevelMarkerKind.QuestDesk,
        [BossPoints.Boss] = LevelMarkerKind.Point,
        [BossPoints.Summon] = LevelMarkerKind.Point,
        [BossPoints.Closure] = LevelMarkerKind.Point,
        [BossPoints.Exit] = LevelMarkerKind.Point,
    };

    private static readonly string[] HeaderWords = ["nome", "tipo", "ambiente", "dimensioni", "seme"];
    private static readonly string[] Parts = ["legenda", "strato", "giri", "copie", "semina", "edifici", "marcatori"];

    private readonly string _file;
    private readonly string[] _lines;
    private readonly List<ContentError> _errors;
    private readonly Dictionary<string, string[]> _header = new(StringComparer.Ordinal);
    private readonly Dictionary<char, (string Piece, int? Quarter)> _legend = [];
    private readonly Dictionary<string, int> _pieceLines = new(StringComparer.Ordinal);
    private readonly Dictionary<int, char[][]> _layers = [];
    private readonly Dictionary<int, (char[][] Rows, int Line)> _turns = [];
    private readonly List<LevelCopy> _copies = [];
    private readonly List<LevelSowing> _sowings = [];
    private readonly List<LevelBuilding> _buildings = [];
    private readonly List<LevelMarker> _markers = [];

    // Quante righe si sono lette: è anche il numero dell'ultima, come lo conta un editor.
    private int _line;
    private LevelKind _kind;
    private LevelRoomType? _roomType;
    private bool _indoor;
    private string _surroundings = string.Empty;
    private (int X, int Layers, int Z) _size;
    private int? _seed;

    private LevelReader(string file, string text, List<ContentError> errors)
    {
        _file = file;
        _lines = text.TrimStart('﻿').ReplaceLineEndings("\n").Split('\n');
        _errors = errors;
    }

    /// <summary>Il tipo di luogo che la parola <paramref name="word"/> dà alla riga <c>tipo</c> (<c>citta</c>, <c>stanza</c>…): falso se non è una di quelle.</summary>
    public static bool TryKind(string word, out LevelKind kind) => Kinds.TryGetValue(word, out kind);

    /// <summary>Il luogo, o <c>null</c> con almeno un errore in più in <paramref name="errors"/>.</summary>
    /// <param name="file">Il file, da <c>gioco/livelli/</c>.</param>
    /// <param name="text">Il suo testo.</param>
    /// <param name="errors">Dove si aggiungono gli errori.</param>
    public static Level? Read(string file, string text, List<ContentError> errors)
    {
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(errors);
        var before = errors.Count;
        var level = new LevelReader(file, text, errors).Read();
        return errors.Count == before ? level : null;
    }

    private Level? Read()
    {
        if (Next() is not { } first || string.Join(' ', first) != FirstLine)
        {
            Report(Math.Max(_line, 1), string.Empty, LevelErrorCodes.Header, FirstLine);
            return null;
        }

        var words = ReadHeader();
        if (_size == default)
        {
            // Senza le dimensioni non si sa dove finisce uno strato.
            return null;
        }

        while (words is not null)
        {
            words = ReadPart(words);
        }

        var name = _header.GetValueOrDefault("nome")?.FirstOrDefault() ?? string.Empty;
        return new Level(_file, name, _kind, _indoor, _surroundings, _size.X, _size.Layers, _size.Z, _seed ?? 0, _pieceLines, Cells(), _copies, _sowings, _buildings, _markers) { RoomType = _roomType };
    }

    // ---------------------------------------------------------------- intestazione

    /// <summary>Le righe prima della prima parte, che restituisce.</summary>
    private string[]? ReadHeader()
    {
        var words = Next();
        for (; words is not null && !IsPart(words); words = Next())
        {
            if (!HeaderWords.Contains(words[0], StringComparer.Ordinal))
            {
                Report(_line, words[0], LevelErrorCodes.Line, string.Join(" | ", HeaderWords.Concat(Parts)));
            }
            else if (!_header.TryAdd(words[0], words[1..]))
            {
                Report(_line, words[0], LevelErrorCodes.Repeated, words[0]);
            }
            else
            {
                ReadHeaderLine(words);
            }
        }

        foreach (var needed in HeaderWords.Where(word => word != "seme" && !_header.ContainsKey(word)))
        {
            if (needed != "ambiente" || _kind != LevelKind.Building)
            {
                Report(_line, needed, LevelErrorCodes.MissingPart, needed);
            }
        }

        if (_kind == LevelKind.Building && _header.ContainsKey("ambiente"))
        {
            // Un edificio prende l'ambiente dal luogo.
            Report(_line, "ambiente", LevelErrorCodes.Line, "tipo edificio");
        }

        return words;
    }

    private void ReadHeaderLine(string[] words)
    {
        switch (words[0])
        {
            case "nome" when words.Length == 2:
                break;
            // La tipologia, dopo il tipo, solo per una stanza del dungeon (SNZ-168): le sue misure sono in tipologie_stanze.json.
            case "tipo" when words.Length is 2 or 3 && Kinds.TryGetValue(words[1], out _kind) && (words.Length == 2 || _kind.IsDungeonRoom()):
                _roomType = words.Length == 3 ? new LevelRoomType(words[2], _line) : null;
                break;
            case "ambiente" when words.Length == 3 && words[1] is "aperto" or "chiuso":
                (_indoor, _surroundings) = (words[1] == "chiuso", words[2]);
                break;
            case "dimensioni" when words.Length == 4 && Whole(words[1], 1, MaxSide) is { } x && Whole(words[2], 1, MaxLayers) is { } layers && Whole(words[3], 1, MaxSide) is { } z:
                _size = (x, layers, z);
                break;
            case "seme" when words.Length == 2 && Whole(words[1], 0, int.MaxValue) is { } seed:
                _seed = seed;
                break;
            default:
                Report(_line, words[0], LevelErrorCodes.Line, words[0] switch
                {
                    "nome" => "nome <nome del file>",
                    "tipo" => $"tipo {string.Join(" | ", Kinds.Keys)}, e dopo stanza_ingresso | stanza | stanza_boss la tipologia",
                    "ambiente" => "ambiente aperto|chiuso <nome>",
                    "dimensioni" => $"dimensioni <x 1-{MaxSide}> <strati 1-{MaxLayers}> <z 1-{MaxSide}>",
                    _ => "seme <numero>",
                });
                break;
        }
    }

    // ---------------------------------------------------------------- parti

    /// <summary>Legge la parte che comincia con <paramref name="words"/> e restituisce la prima riga della parte dopo.</summary>
    private string[]? ReadPart(string[] words)
    {
        var alone = words.Length == 1;
        switch (words[0])
        {
            case "strato":
                return ReadGrid(words, _legend.ContainsKey, LevelErrorCodes.UnknownSymbol, _layers.ContainsKey, (layer, rows, _) => _layers.Add(layer, rows));
            case "giri":
                return ReadGrid(words, symbol => symbol is >= '0' and <= '3', LevelErrorCodes.Line, _turns.ContainsKey, (layer, rows, line) => _turns.Add(layer, (rows, line)));
            case "legenda" when alone:
                return ReadLines(ReadLegend);
            case "copie" when alone:
                return ReadLines(ReadCopy);
            case "marcatori" when alone:
                return ReadLines(ReadMarker);
            case "semina" when alone && _kind != LevelKind.Building:
                if (_seed is null)
                {
                    Report(_line, "semina", LevelErrorCodes.MissingPart, "seme");
                }

                return ReadLines(ReadSowing);
            case "edifici" when alone && _kind != LevelKind.Building:
                return ReadLines(ReadBuilding);
            default:
                // Un edificio non ne contiene altri, e ciò che è sparso lo decide il luogo.
                Report(_line, words[0], LevelErrorCodes.Line, alone ? "tipo edificio" : words[0]);
                return ReadLines(_ => { });
        }
    }

    private string[]? ReadLines(Action<string[]> read)
    {
        var words = Next();
        for (; words is not null && !IsPart(words); words = Next())
        {
            read(words);
        }

        return words;
    }

    private static bool IsPart(string[] words) => words.Length > 0 && Parts.Contains(words[0], StringComparer.Ordinal);

    private string[]? ReadGrid(string[] words, Func<char, bool> known, string unknownCode, Func<int, bool> seen, Action<int, char[][], int> add)
    {
        var field = string.Join(' ', words);
        var header = _line;
        var number = words.Length == 2 ? Whole(words[1], 0, _size.Layers - 1) : null;
        if (number is null)
        {
            Report(header, field, LevelErrorCodes.Line, $"{words[0]} <0-{_size.Layers - 1}>");
        }
        else if (seen(number.Value))
        {
            Report(header, field, LevelErrorCodes.Repeated, field);
            number = null;
        }

        // Le righe di una griglia si prendono come sono: lì «//» è fatto di due simboli.
        var rows = new List<char[]>();
        for (; _line < _lines.Length && rows.Count < _size.Z; _line++)
        {
            var row = _lines[_line].TrimEnd();
            if (row.Length != _size.X)
            {
                if (row.Length == 0 || IsPart(Split(row)))
                {
                    break;
                }

                Report(_line + 1, field, LevelErrorCodes.LayerSize, $"x: {row.Length} ≠ {_size.X}");
            }

            var strange = row.Where(symbol => symbol != Empty && !known(symbol)).Distinct().ToArray();
            if (strange.Length > 0)
            {
                Report(_line + 1, field, unknownCode, string.Join(' ', strange));
            }

            rows.Add(row.PadRight(_size.X, Empty).ToCharArray());
        }

        if (rows.Count != _size.Z)
        {
            Report(header, field, LevelErrorCodes.LayerSize, $"z: {rows.Count} ≠ {_size.Z}");
        }

        if (number is { } layer)
        {
            add(layer, [.. rows], header);
        }

        var next = Next();
        if (next is not null && !IsPart(next))
        {
            Report(_line, field, LevelErrorCodes.LayerSize, $"z > {_size.Z}");
            next = ReadLines(_ => { });
        }

        return next;
    }

    private void ReadLegend(string[] words)
    {
        int? quarter = null;
        if (words[0].Length != 1 || words[0][0] == Empty || words.Length is < 2 or > 3 || (words.Length == 3 && (quarter = Quarter(words[2])) is null))
        {
            Report(_line, "legenda", LevelErrorCodes.Line, "<simbolo> <pezzo> [0|90|180|270]");
        }
        else if (!_legend.TryAdd(words[0][0], (words[1], quarter)))
        {
            Report(_line, "legenda", LevelErrorCodes.Repeated, words[0]);
        }
        else
        {
            _pieceLines.TryAdd(words[1], _line);
        }
    }

    private void ReadCopy(string[] words)
    {
        if (words.Length >= 5 && Number(words[1]) is { } x && Number(words[2]) is { } y && Number(words[3]) is { } z && Number(words[4]) is { } degrees)
        {
            var rest = words.AsSpan(5);
            var (scale, readable) = (1f, true);
            if (rest.Length >= 2 && rest[0] == "scala")
            {
                (scale, readable) = Number(rest[1]) is { } written ? (written, true) : (1f, false);
                rest = rest[2..];
            }

            // In coda, il gruppo (SNZ-40): «gruppo <nome>», col nome come gli identificatori.
            string? group = null;
            if (rest.Length >= 2 && rest[^2] == "gruppo")
            {
                (group, readable) = ContentIdFormat.IsValid(rest[^1]) ? (rest[^1], readable) : (null, false);
                rest = rest[..^2];
            }

            var light = rest.Length > 0 && rest[0] == "luce" ? Light(rest[1..]) : null;
            if (readable && (rest.Length == 0 || light is not null))
            {
                if (!(x >= 0f && z >= 0f && x <= _size.X && z <= _size.Z))
                {
                    Report(_line, "copie", LevelErrorCodes.Outside, $"{words[1]} {words[3]} ∉ {_size.X} × {_size.Z}");
                }
                else if (InRange("copie", "y", y, -1f, MaxLayers) && InRange("copie", "gradi", degrees, -MaxDegrees, MaxDegrees)
                    && InRange("copie", "scala", scale, MinScale, MaxScale) && InRange("copie", light))
                {
                    _copies.Add(new LevelCopy(words[0], x, y, z, degrees, scale, light, _line) { Group = group });
                }

                return;
            }
        }

        Report(_line, "copie", LevelErrorCodes.Line, "<pezzo> <x> <y> <z> <gradi> [scala <n>] [luce <forza> <portata> [ombra]] [gruppo <nome>]");
    }

    private void ReadSowing(string[] words)
    {
        if (words.Length >= 4 && words[2] == "su" && Number(words[1]) is { } perCell)
        {
            if (InRange("semina", words[0], perCell, MinPerCell, MaxPerCell))
            {
                _sowings.Add(new LevelSowing(words[0], perCell, words[3..], _line));
            }

            return;
        }

        Report(_line, "semina", LevelErrorCodes.Line, "<pezzo> <quanti per cella> su <pezzo> [<pezzo>…]");
    }

    private void ReadBuilding(string[] words)
    {
        // La quota (SNZ-143) è facoltativa: senza, l'edificio sta sul terreno come prima.
        var lift = words.Length switch
        {
            4 => 0,
            6 when words[4] == "quota" => Whole(words[5], 0, MaxLayers - 1),
            _ => null,
        };
        if (lift is { } quota && Whole(words[1], 0, MaxSide) is { } x && Whole(words[2], 0, MaxSide) is { } z && Quarter(words[3]) is { } quarter)
        {
            _buildings.Add(new LevelBuilding(words[0], x, z, quarter, _line) { Quota = quota });
            return;
        }

        Report(_line, "edifici", LevelErrorCodes.Line, $"<edificio> <x> <z> 0|90|180|270 [quota <0-{MaxLayers - 1}>]");
    }

    private void ReadMarker(string[] words)
    {
        if (!MarkerKinds.TryGetValue(words[0], out var kind))
        {
            Report(_line, "marcatori", LevelErrorCodes.UnknownMarker, $"{words[0]} ∉ {{ {string.Join(", ", MarkerKinds.Keys)} }}");
            return;
        }

        if (MarkerFrom(kind, words[0], words.AsSpan(1)) is not { } marker)
        {
            Report(_line, "marcatori", LevelErrorCodes.Line, words[0] + kind switch
            {
                LevelMarkerKind.Exit => " nord|sud|est|ovest <x> <strato> <z> [larga <celle>]",
                LevelMarkerKind.Light => " <x> <strato> <z> <forza> <portata> [ombra]",
                LevelMarkerKind.Merchant => " <x> <strato> <z> <mercante>",
                LevelMarkerKind.Structure => " <x> <strato> <z> <struttura>",
                LevelMarkerKind.QuestDesk => " <x> <strato> <z> <dialogo>",
                LevelMarkerKind.Point when words[0] == BossPoints.Boss => " <x> <strato> <z> [0|90|180|270]",
                LevelMarkerKind.Point when words[0] == BossPoints.Closure => " <x> <strato> <z> [larga <celle>], sul bordo della stanza",
                LevelMarkerKind.Point when words[0] != "punto" => " <x> <strato> <z>",
                LevelMarkerKind.Point => " <x> <strato> <z> <nome>",
                LevelMarkerKind.Plot => " <x> <strato> <z> [0|90|180|270]",
                _ => " <x> <strato> <z>",
            });
        }
        else if (marker.Layer >= _size.Layers || marker.Cells.Any(cell => cell.X >= _size.X || cell.Z >= _size.Z))
        {
            Report(_line, "marcatori", LevelErrorCodes.Outside, $"{string.Join(' ', words[1..])} ∉ {_size.X} × {_size.Layers} × {_size.Z}");
        }
        else if (InRange("marcatori", marker.Light))
        {
            _markers.Add(marker);
        }
    }

    private LevelMarker? MarkerFrom(LevelMarkerKind kind, string word, ReadOnlySpan<string> words)
    {
        LevelSide? side = null;
        if (kind == LevelMarkerKind.Exit)
        {
            if (words.Length == 0 || !Sides.TryGetValue(words[0], out var named))
            {
                return null;
            }

            side = named;
            words = words[1..];
        }

        if (words.Length < 3 || Whole(words[0], 0, MaxSide) is not { } x || Whole(words[1], 0, MaxLayers) is not { } layer || Whole(words[2], 0, MaxSide) is not { } z)
        {
            return null;
        }

        var rest = words[3..];
        if (kind == LevelMarkerKind.Light)
        {
            return Light(rest) is { } light ? new LevelMarker(kind, x, layer, z, null, 1, light, _line) : null;
        }

        // I punti della sala del boss (SNZ-40) hanno il nome nella parola: il boss coi suoi gradi, la chiusura con la sua larghezza e il lato
        // del bordo su cui sta.
        if (kind == LevelMarkerKind.Point && word != "punto")
        {
            return word switch
            {
                BossPoints.Boss when rest.Length == 0 => new LevelMarker(kind, x, layer, z, null, 1, null, _line) { Id = word },
                BossPoints.Boss when rest.Length == 1 && Quarter(rest[0]) is { } facing => new LevelMarker(kind, x, layer, z, null, 1, null, _line) { Id = word, Quarter = facing },
                BossPoints.Closure => ClosureAt(x, layer, z, rest),
                _ when rest.Length == 0 && word != BossPoints.Boss => new LevelMarker(kind, x, layer, z, null, 1, null, _line) { Id = word },
                _ => null,
            };
        }

        // Il mercante dice chi è (SNZ-30), la struttura quale (SNZ-27): se c'è in mercanti.json o in strutture.json lo dice LevelLibrary. Il
        // punto dice il suo nome (SNZ-40), con le regole degli identificatori.
        if (kind is LevelMarkerKind.Merchant or LevelMarkerKind.Structure or LevelMarkerKind.Point or LevelMarkerKind.QuestDesk)
        {
            return rest.Length == 1 && ContentIdFormat.IsValid(rest[0]) ? new LevelMarker(kind, x, layer, z, null, 1, null, _line) { Id = rest[0] } : null;
        }

        // Il lotto dice come si gira l'edificio che ci si costruisce (SNZ-26); senza, 0.
        if (kind == LevelMarkerKind.Plot)
        {
            return rest.Length switch
            {
                0 => new LevelMarker(kind, x, layer, z, null, 1, null, _line),
                1 when Quarter(rest[0]) is { } quarter => new LevelMarker(kind, x, layer, z, null, 1, null, _line) { Quarter = quarter },
                _ => null,
            };
        }

        int? width = rest.Length == 0 ? (side is null ? 1 : DoorWidth) : side is not null && rest.Length == 2 && rest[0] == "larga" ? Whole(rest[1], 1, MaxSide) : null;
        return width is { } cells ? new LevelMarker(kind, x, layer, z, side, cells, null, _line) : null;
    }

    // La chiusura (SNZ-40): sul bordo della stanza, larga come un'uscita se non lo dice, lungo il bordo (verso est o verso sud, come l'uscita).
    private LevelMarker? ClosureAt(int x, int layer, int z, ReadOnlySpan<string> rest)
    {
        int? width = rest.Length == 0 ? DoorWidth : rest.Length == 2 && rest[0] == "larga" ? Whole(rest[1], 1, MaxSide) : null;
        LevelSide? side = z == 0 ? LevelSide.North : z == _size.Z - 1 ? LevelSide.South : x == 0 ? LevelSide.West : x == _size.X - 1 ? LevelSide.East : null;
        return width is { } cells && side is { } edge ? new LevelMarker(LevelMarkerKind.Point, x, layer, z, edge, cells, null, _line) { Id = BossPoints.Closure } : null;
    }

    private List<LevelCell> Cells()
    {
        if (_layers.Count == 0)
        {
            Report(_line, "strato", LevelErrorCodes.MissingPart, "strato 0");
        }

        foreach (var (layer, (_, line)) in _turns.Where(pair => !_layers.ContainsKey(pair.Key)))
        {
            Report(line, $"giri {layer}", LevelErrorCodes.MissingPart, $"strato {layer}");
        }

        var cells = new List<LevelCell>();
        foreach (var (layer, rows) in _layers.OrderBy(pair => pair.Key))
        {
            var turns = _turns.TryGetValue(layer, out var written) ? written.Rows : [];
            for (var z = 0; z < rows.Length; z++)
            {
                for (var x = 0; x < rows[z].Length; x++)
                {
                    if (_legend.TryGetValue(rows[z][x], out var entry))
                    {
                        var turn = z < turns.Length && x < turns[z].Length ? turns[z][x] : Empty;
                        cells.Add(new LevelCell(x, layer, z, entry.Piece, turn is >= '0' and <= '3' ? turn - '0' : entry.Quarter));
                    }
                }
            }
        }

        return cells;
    }

    // ---------------------------------------------------------------- righe e numeri

    /// <summary>Le parole della prossima riga che dice qualcosa; <c>null</c> alla fine. Da <c>//</c> in poi è un commento.</summary>
    private string[]? Next()
    {
        while (_line < _lines.Length)
        {
            var words = Split(_lines[_line++]);
            if (words.Length > 0)
            {
                return words;
            }
        }

        return null;
    }

    private static string[] Split(string line)
    {
        var comment = line.IndexOf("//", StringComparison.Ordinal);
        return (comment < 0 ? line : line[..comment]).Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);
    }

    private static int? Whole(string text, int min, int max) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var value) && value >= min && value <= max ? value : null;

    /// <summary>Un numero scritto; <c>NaN</c> e gli infiniti, che .NET legge, li rifiuta <see cref="InRange(string, string, float, float, float)"/>.</summary>
    private static float? Number(string text) =>
        float.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var value) ? value : null;

    private static int? Quarter(string degrees) => degrees switch
    {
        "0" => 0,
        "90" => 1,
        "180" => 2,
        "270" => 3,
        _ => null,
    };

    private static LevelLightSpec? Light(ReadOnlySpan<string> words) =>
        words.Length is 2 or 3 && Number(words[0]) is { } energy && Number(words[1]) is { } range && (words.Length == 2 || words[2] == "ombra")
            ? new LevelLightSpec(energy, range, words.Length == 3)
            : null;

    /// <summary>Se un numero sta fra due; se no l'errore della riga. Il confronto è scritto così perché <c>NaN</c> non lo passi.</summary>
    private bool InRange(string part, string name, float value, float min, float max)
    {
        if (value >= min && value <= max)
        {
            return true;
        }

        Report(_line, part, ContentErrorCodes.OutOfRange, string.Create(CultureInfo.InvariantCulture, $"{name} {value} ∉ [{min}, {max}]"));
        return false;
    }

    private bool InRange(string part, LevelLightSpec? light) => light is not { } spec
        || (InRange(part, "forza", spec.Energy, PieceLightDef.Least, PieceLightDef.MaxEnergy) && InRange(part, "portata", spec.Range, PieceLightDef.Least, PieceLightDef.MaxRange));

    private void Report(int line, string part, string code, string detail) =>
        _errors.Add(LevelErrorCodes.At(_file, line, part, code, detail));
}
