using System.Text.Json;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Parameters;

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
    public static Result<RoomGroup> Read(string name, string json, Func<string, RoomShape?> shapeOf, DungeonFloorParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(json);
        ArgumentNullException.ThrowIfNull(parameters);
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
        errors.AddRange(group.Problems(parameters));
        return errors.Count > 0 ? Result<RoomGroup>.Failure(errors) : Result<RoomGroup>.Success(group);
    }

    /// <summary>
    /// Ciò che impedisce di comporre un piano con questi pezzi, qualunque seme: un nome ripetuto, una parte che manca, un pezzo con
    /// troppo poche uscite o senza i punti che la sua parte vuole. Vuoto se il gruppo va.
    /// </summary>
    public IReadOnlyList<Error> Problems(DungeonFloorParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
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

            if (piece.Role == RoomRole.Rest && (piece.Fight || piece.Shape.EnemyPoints > 0))
            {
                Report($"{piece.Name}: stanza di riposo con combattimento o punti nemico");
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

        // Le deviazioni che i parametri rendono obbligate: le stanze del percorso che le ospitano vogliono una terza uscita.
        var mustDeviate = parameters.DeviationsMin > 0 || parameters.Rooms > parameters.MainPathMax;
        var mostExits = Of(RoomRole.Room).Select(piece => piece.Shape.Exits.Count).DefaultIfEmpty(0).Max();
        var deviations = Math.Max(parameters.DeviationsMin, mustDeviate ? 1 : 0);
        if (mustDeviate && parameters.MainPathMax * Math.Max(0, mostExits - 2) < deviations)
        {
            Report($"{deviations} deviazioni obbligate dai parametri, e nessuna stanza ha le uscite per ospitarle (al più {mostExits})");
        }

        // Le parti che il compositore unisce: da sole, o con un corridoio che confini con tutte e due.
        var joins = new List<(RoomRole From, RoomRole To)> { (RoomRole.Entrance, RoomRole.Room), (RoomRole.Room, RoomRole.Passage), (RoomRole.Room, RoomRole.Boss) };
        if (parameters.MainPathMin >= 2 || parameters.Rooms > parameters.MainPathMax)
        {
            joins.Add((RoomRole.Room, RoomRole.Room));
        }

        if (mustDeviate || parameters.DeviationsMax > 0)
        {
            joins.Add((RoomRole.Room, RoomRole.Reward));
        }

        if (parameters.SecretZones > 0 && Of(RoomRole.Secret).Count > 0)
        {
            joins.Add((RoomRole.Room, RoomRole.Secret));
        }

        // La stanza di riposo (SNZ-171) parte da una stanza del percorso.
        joins.Add((RoomRole.Room, RoomRole.Rest));

        foreach (var (from, to) in joins.Where(join => Of(join.From).Count > 0 && Of(join.To).Count > 0 && !CanJoin(join.From, join.To)))
        {
            Report($"nessun {from} si unisce a un {to}: né confine diretto né un corridoio che confini con tutti e due");
        }

        return errors;
    }

    /// <summary>Se almeno un pezzo di una parte si unisce a uno dell'altra, come fa il compositore.</summary>
    private bool CanJoin(RoomRole from, RoomRole to)
    {
        var corridors = Of(RoomRole.Corridor).Where(corridor => corridor.Shape.Exits.Count >= 2).ToList();
        return Of(from).Any(one => Of(to).Any(other =>
            one.CanBorder(other) || corridors.Any(corridor => corridor.CanBorder(one) && corridor.CanBorder(other))));
    }
}
