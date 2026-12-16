using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Parameters;

namespace Sanzen.Core.Rules.Dungeon;

/// <summary>
/// Il compositore <c>room_graph</c> (SNZ-39, D-69, ARCHITETTURA §7.5 «La composizione di un piano»): dal seme sceglie i pezzi disegnati a
/// mano del gruppo, li mette in un albero (il percorso principale dall'ingresso alla fine, le deviazioni coi loro vicoli), li collega coi
/// corridoi dove due pezzi non possono confinare da soli, li gira, sceglie l'arredo e riempie i punti. Le regole vengono dai dati del
/// gruppo, i numeri da <c>dungeon.floor</c>. Un piano che viola una regola (<see cref="FloorRules"/>) non esce mai: si riprova col
/// caso del tentativo dopo, e dopo l'ultimo è un errore.
/// </summary>
public sealed class RoomGraphComposer(DungeonFloorParameters parameters) : IDungeonComposer
{
    /// <summary>Il nome col quale il bioma lo sceglie, nel campo <c>composer</c>.</summary>
    public const string Name = "room_graph";

    /// <summary>Quanti tentativi, ognuno col suo caso, prima di arrendersi: non è un numero del gioco, è il tetto di un ciclo.</summary>
    internal const int Attempts = 32;

    public Result<FloorLayout> Compose(FloorSeed seed, BiomeDef biome, RoomGroup rooms)
    {
        ArgumentNullException.ThrowIfNull(biome);
        ArgumentNullException.ThrowIfNull(rooms);
        if (seed.Floor < 1 || seed.Floor > biome.Floors)
        {
            return Result<FloorLayout>.Failure([new Error(DungeonErrorCodes.FloorOutOfRange, $"piano {seed.Floor}, il bioma {biome.Id.Value} ne ha {biome.Floors}")]);
        }

        var problems = rooms.Problems(parameters);
        if (problems.Count > 0)
        {
            return Result<FloorLayout>.Failure(problems);
        }

        var last = "nessun tentativo";
        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            var random = new DungeonRandom(seed.Week, seed.Floor, attempt);
            var layout = new Attempt(parameters, biome, rooms, seed, random).Build(out var reason);
            if (layout is null)
            {
                last = reason;
                continue;
            }

            var broken = FloorRules.Check(layout, rooms, parameters, biome);
            if (broken.Count == 0)
            {
                return Result<FloorLayout>.Success(layout);
            }

            last = broken[0];
        }

        return Result<FloorLayout>.Failure([new Error(DungeonErrorCodes.NoLayout, $"{rooms.Name}, piano {seed.Floor}: {last}")]);
    }

    /// <summary>Un tentativo: un caso, i pezzi scelti e i loro confini.</summary>
    private sealed class Attempt(DungeonFloorParameters parameters, BiomeDef biome, RoomGroup group, FloorSeed seed, DungeonRandom random)
    {
        private readonly List<RoomPiece> _nodes = [];
        private readonly List<bool> _onPath = [];
        private readonly List<(int From, int To)> _links = [];
        private readonly HashSet<string> _used = new(StringComparer.Ordinal);
        private DungeonRandom _random = random;

        public FloorLayout? Build(out string reason)
        {
            var goal = seed.Floor == biome.Floors ? RoomRole.Boss : RoomRole.Passage;
            var mainCount = _random.Between(parameters.MainPathMin, Math.Min(parameters.MainPathMax, parameters.Rooms));
            var rest = parameters.Rooms - mainCount;
            var deviations = _random.Between(parameters.DeviationsMin, parameters.DeviationsMax);
            if (rest > 0 && deviations == 0)
            {
                deviations = 1;
            }

            var secrets = group.Of(RoomRole.Secret).Count > 0 ? Math.Min(parameters.SecretZones, deviations) : 0;

            // Dove nasce ogni deviazione, e quante stanze ha: le stanze del percorso che le ospitano vogliono uscite in più.
            var hosts = Enumerable.Range(0, deviations).Select(_ => _random.Below(mainCount)).ToList();
            var lengths = new int[deviations];
            for (var room = 0; room < rest; room++)
            {
                lengths[_random.Below(deviations)]++;
            }

            // Il percorso principale: l'ingresso, le stanze col ritmo, la fine.
            var entrance = Add(RoomRole.Entrance, exits: 1, onPath: true, fight: null);
            if (entrance < 0)
            {
                reason = "nessun ingresso";
                return null;
            }

            var mainRooms = new List<int>();
            var streak = 0;
            var previous = entrance;
            for (var step = 0; step < mainCount; step++)
            {
                var hosted = hosts.Count(host => host == step);
                var mayFight = streak < parameters.FightStreak && !(goal == RoomRole.Boss && step == mainCount - 1);
                var room = Add(RoomRole.Room, exits: 2 + hosted, onPath: true, fight: mayFight ? null : false);
                if (room < 0)
                {
                    reason = $"nessuna stanza con {2 + hosted} uscite per il percorso";
                    return null;
                }

                streak = _nodes[room].Fight ? streak + 1 : 0;
                if (!Join(previous, room, onPath: true))
                {
                    reason = $"nessun confine fra {_nodes[previous].Name} e {_nodes[room].Name}";
                    return null;
                }

                mainRooms.Add(room);
                previous = room;
            }

            var end = Add(goal, exits: 1, onPath: true, fight: null);
            if (end < 0 || !Join(previous, end, onPath: true))
            {
                reason = $"nessun {goal} che confini con {_nodes[previous].Name}";
                return null;
            }

            // Le deviazioni: dalla stanza che le ospita, le loro stanze, poi il vicolo col premio o la zona segreta.
            for (var deviation = 0; deviation < deviations; deviation++)
            {
                var at = mainRooms[hosts[deviation]];
                for (var step = 0; step < lengths[deviation]; step++)
                {
                    var room = Add(RoomRole.Room, exits: 2, onPath: false, fight: null);
                    if (room < 0 || !Join(at, room, onPath: false))
                    {
                        reason = "nessuna stanza per una deviazione";
                        return null;
                    }

                    at = room;
                }

                var prize = Add(deviation < secrets ? RoomRole.Secret : RoomRole.Reward, exits: 1, onPath: false, fight: null);
                if (prize < 0 || !Join(at, prize, onPath: false))
                {
                    reason = "nessun vicolo col premio per una deviazione";
                    return null;
                }
            }

            reason = string.Empty;
            return Place();
        }

        /// <summary>Un pezzo della parte, con almeno quelle uscite: prima uno non ancora usato. <c>-1</c> se non c'è.</summary>
        private int Add(RoomRole role, int exits, bool onPath, bool? fight)
        {
            var fitting = group.Of(role).Where(piece => piece.Shape.Exits.Count >= exits && (fight is null || piece.Fight == fight)).ToList();
            if (fitting.Count == 0)
            {
                return -1;
            }

            var fresh = fitting.Where(piece => !_used.Contains(piece.Name)).ToList();
            var piece = _random.Pick(fresh.Count > 0 ? fresh : fitting);
            _used.Add(piece.Name);
            _nodes.Add(piece);
            _onPath.Add(onPath);
            return _nodes.Count - 1;
        }

        /// <summary>Due pezzi uniti: da soli se possono confinare, se no con un corridoio che confini con tutti e due.</summary>
        private bool Join(int from, int to, bool onPath)
        {
            if (_nodes[from].CanBorder(_nodes[to]))
            {
                _links.Add((from, to));
                return true;
            }

            var corridors = group.Of(RoomRole.Corridor)
                .Where(corridor => corridor.Shape.Exits.Count >= 2 && corridor.CanBorder(_nodes[from]) && corridor.CanBorder(_nodes[to]))
                .ToList();
            if (corridors.Count == 0)
            {
                return false;
            }

            _nodes.Add(_random.Pick(corridors));
            _onPath.Add(onPath);
            var middle = _nodes.Count - 1;
            _links.Add((from, middle));
            _links.Add((middle, to));
            return true;
        }

        /// <summary>I giri, le uscite di ogni confine, l'arredo e i punti.</summary>
        private FloorLayout? Place()
        {
            var turns = _nodes.Select(_ => _random.Below(4)).ToList();
            var free = _nodes.Select((piece, index) => piece.Shape.Exits.Select(side => side.Turned(turns[index])).ToList()).ToList();
            var links = new List<RoomLink>();
            foreach (var (from, to) in _links)
            {
                if (free[from].Count == 0 || free[to].Count == 0)
                {
                    return null;
                }

                var fromExit = Take(free[from]);
                var toExit = Take(free[to]);
                links.Add(new RoomLink(from, fromExit, to, toExit));
            }

            var species = biome.SpeciesOn(seed.Floor).ToList();
            var rooms = new List<PlacedRoom>();
            for (var index = 0; index < _nodes.Count; index++)
            {
                var piece = _nodes[index];
                var variant = _random.Below(piece.Variants);
                var enemies = Enemies(piece, species);
                var prize = piece.Role is RoomRole.Reward or RoomRole.Secret;
                var loot = Enumerable.Range(0, piece.Shape.LootPoints).Select(_ => prize || _random.Chance(parameters.LootChance)).ToList();
                var breakables = Enumerable.Range(0, piece.Shape.BreakablePoints).Select(_ => _random.Chance(parameters.BreakableChance)).ToList();
                rooms.Add(new PlacedRoom(index, piece.Name, piece.Role, turns[index], variant, _onPath[index], enemies, loot, breakables));
            }

            var path = new List<int>();
            for (var index = 0; index < _nodes.Count; index++)
            {
                if (_onPath[index])
                {
                    path.Add(index);
                }
            }

            return new FloorLayout(seed, rooms, links, OrderAlong(path));
        }

        /// <summary>Il percorso nell'ordine dei confini, dall'ingresso alla fine.</summary>
        private List<int> OrderAlong(List<int> path)
        {
            var onPath = path.ToHashSet();
            var ordered = new List<int> { 0 };
            while (true)
            {
                var at = ordered[^1];
                var next = _links
                    .Select(link => link.From == at ? link.To : link.To == at ? link.From : -1)
                    .FirstOrDefault(other => other >= 0 && onPath.Contains(other) && !ordered.Contains(other), -1);
                if (next < 0)
                {
                    return ordered;
                }

                ordered.Add(next);
            }
        }

        private RoomSide Take(List<RoomSide> free)
        {
            var at = _random.Below(free.Count);
            var side = free[at];
            free.RemoveAt(at);
            return side;
        }

        /// <summary>Nemici solo dove si combatte: ogni punto con la probabilità del parametro, almeno uno; la specie secondo i pesi.</summary>
        private List<SpeciesId?> Enemies(RoomPiece piece, List<BiomeSpeciesDef> species)
        {
            var enemies = Enumerable.Repeat<SpeciesId?>(null, piece.Shape.EnemyPoints).ToList();
            if (!piece.Fight || species.Count == 0)
            {
                return enemies;
            }

            for (var point = 0; point < enemies.Count; point++)
            {
                if (_random.Chance(parameters.EnemyChance))
                {
                    enemies[point] = Weighted(species);
                }
            }

            if (enemies.Count > 0 && enemies.All(entry => entry is null))
            {
                enemies[_random.Below(enemies.Count)] = Weighted(species);
            }

            return enemies;
        }

        private SpeciesId Weighted(List<BiomeSpeciesDef> species)
        {
            var roll = _random.Fraction() * species.Sum(entry => entry.Weight);
            foreach (var entry in species)
            {
                roll -= entry.Weight;
                if (roll < 0)
                {
                    return entry.SpeciesId;
                }
            }

            return species[^1].SpeciesId;
        }
    }
}
