using System.Text.Json;
using Sanzen.Core.Common;

namespace Sanzen.Core.Rules.Dungeon;

/// <summary>
/// Il gruppo di stanze che un bioma nomina (SNZ-39, ARCHITETTURA §7.5): i pezzi di <c>gioco/livelli/stanze/&lt;gruppo&gt;/</c>, ognuno
/// coi suoi <c>.livello</c> e con le sue regole in <c>gruppo.json</c>. Nessun elenco di stanze sta nel codice: sono tutte qui.
/// </summary>
public sealed class RoomGroup
{
    private readonly Dictionary<string, RoomPiece> _byName;

    public RoomGroup(string name, IEnumerable<RoomPiece> pieces)
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        ArgumentNullException.ThrowIfNull(pieces);
        Name = name;
        Pieces = pieces.ToList();
        _byName = Pieces.GroupBy(piece => piece.Name, StringComparer.Ordinal).ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);
    }

    /// <summary>Il nome del gruppo, quello della cartella e del campo <c>roomGroup</c> del bioma.</summary>
    public string Name { get; }

    /// <summary>I pezzi, nell'ordine del file.</summary>
    public IReadOnlyList<RoomPiece> Pieces { get; }

    public RoomPiece Get(string name) => _byName[name];

    /// <summary>I pezzi che fanno la parte <paramref name="role"/>, nell'ordine del file.</summary>
    public IReadOnlyList<RoomPiece> Of(RoomRole role) => Pieces.Where(piece => piece.Role == role).ToList();

    /// <summary>
    /// Il gruppo dal testo di <c>gruppo.json</c> e dai <c>.livello</c> della sua cartella: <paramref name="shapeOf"/> dà la forma del
    /// <c>.livello</c> che ha quel nome, o <c>null</c> se nella cartella non c'è.
    /// </summary>
    public static Result<RoomGroup> Read(string name, string json, Func<string, RoomShape?> shapeOf)
    {
        ArgumentNullException.ThrowIfNull(json);
        ArgumentNullException.ThrowIfNull(shapeOf);
        RoomGroupFile? file;
        try
        {
            file = JsonSerializer.Deserialize<RoomGroupFile>(json, JsonDefaults.Strict);
        }
        catch (JsonException exception)
        {
            return Result<RoomGroup>.Failure([new Error(DungeonErrorCodes.InvalidGroup, $"{name}/gruppo.json: {exception.Message}")]);
        }

        if (file is null)
        {
            return Result<RoomGroup>.Failure([new Error(DungeonErrorCodes.InvalidGroup, $"{name}/gruppo.json: {{ \"entries\": [ … ] }}")]);
        }

        var errors = new List<Error>();
        var pieces = new List<RoomPiece>();
        foreach (var entry in file.Entries)
        {
            var shape = shapeOf(entry.Id);
            if (shape is null)
            {
                errors.Add(new Error(DungeonErrorCodes.UnknownRoom, $"{name}/{entry.Id}.livello"));
                continue;
            }

            pieces.Add(new RoomPiece(entry.Id, entry.Role, entry.Fight, entry.Neighbors, entry.Apart ?? [], entry.Variants, shape));
        }

        var group = new RoomGroup(name, pieces);
        errors.AddRange(group.Problems());
        return errors.Count > 0 ? Result<RoomGroup>.Failure(errors) : Result<RoomGroup>.Success(group);
    }

    /// <summary>
    /// Ciò che impedisce di comporre un piano con questi pezzi, qualunque seme: un nome ripetuto, una parte che manca, un pezzo con
    /// troppo poche uscite o senza i punti che la sua parte vuole. Vuoto se il gruppo va.
    /// </summary>
    public IReadOnlyList<Error> Problems()
    {
        var errors = new List<Error>();
        void Report(string detail) => errors.Add(new Error(DungeonErrorCodes.InvalidPiece, $"{Name}: {detail}"));

        foreach (var repeated in Pieces.GroupBy(piece => piece.Name, StringComparer.Ordinal).Where(group => group.Count() > 1))
        {
            Report($"{repeated.Key} compare due volte");
        }

        foreach (var role in (RoomRole[])[RoomRole.Entrance, RoomRole.Room, RoomRole.Passage, RoomRole.Boss, RoomRole.Reward])
        {
            if (Of(role).Count == 0)
            {
                Report($"nessun pezzo {role}");
            }
        }

        if (!Of(RoomRole.Room).Any(piece => !piece.Fight))
        {
            Report("nessuna stanza senza combattimento, per il ritmo e per la stanza prima del boss");
        }

        foreach (var piece in Pieces)
        {
            var least = piece.Role is RoomRole.Room or RoomRole.Corridor ? 2 : 1;
            if (piece.Shape.Exits.Count < least)
            {
                Report($"{piece.Name}: {piece.Shape.Exits.Count} uscite, ne servono almeno {least}");
            }

            if (piece.Shape.Exits.Distinct().Count() != piece.Shape.Exits.Count)
            {
                Report($"{piece.Name}: due uscite sullo stesso lato");
            }

            if (piece.Fight && piece.Shape.EnemyPoints < 1)
            {
                Report($"{piece.Name}: stanza di combattimento senza punti nemico");
            }

            if (piece.Role is RoomRole.Reward or RoomRole.Secret && piece.Shape.LootPoints < 1)
            {
                Report($"{piece.Name}: vicolo senza punti bottino per il premio");
            }

            if (piece.Variants < 1)
            {
                Report($"{piece.Name}: variants {piece.Variants}, almeno 1");
            }

            if (piece.Shape.EnemyPoints < 0 || piece.Shape.LootPoints < 0 || piece.Shape.BreakablePoints < 0)
            {
                Report($"{piece.Name}: punti negativi");
            }
        }

        return errors;
    }
}
