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
/// caso del tentativo dopo, e dopo l'ultimo è un errore. Il gruppo è quello del tema del piano; nei piani che precedono il cambio di tema
/// alcune stanze normali vengono dal gruppo del tema dopo, quante ne dice <see cref="ThemeMix"/>, scelte dal seme (SNZ-186). La probabilità
/// dei punti <c>nemico</c> è quella della fascia del piano in <c>difficolta_giocatori.json</c>, se il piano ne ha una (SNZ-22,
/// <see cref="PlayerScaling.EnemyChanceOn"/>); non dipende dai giocatori, così ogni PC compone lo stesso piano. Ogni piano ha la sua stanza di riposo
/// (SNZ-171, DG-13), una sola, fuori dal percorso principale: in fondo a un ramo che parte da una stanza del percorso. Viene dal gruppo che
/// <see cref="FloorRules.RestGroup"/> sceglie; se nessun gruppo del bioma ne ha una, il piano non ne ha.
/// </summary>
/// <param name="parameters">I numeri di <c>dungeon.floor</c>.</param>
/// <param name="difficulty">La difficoltà secondo i giocatori; senza, nessuna fascia.</param>
public sealed class RoomGraphComposer(DungeonFloorParameters parameters, PlayerDifficulty? difficulty = null) : IDungeonComposer
{
    /// <summary>Il nome col quale il bioma lo sceglie, nel campo <c>composer</c>.</summary>
    public const string Name = "room_graph";

    /// <summary>Quanti tentativi, ognuno col suo caso, prima di arrendersi: non è un numero del gioco, è il tetto di un ciclo.</summary>
    internal const int Attempts = 32;

    public Result<FloorLayout> Compose(FloorSeed seed, BiomeDef biome, IReadOnlyList<RoomGroup> groups)
    {
        ArgumentNullException.ThrowIfNull(biome);
        ArgumentNullException.ThrowIfNull(groups);
        var mix = seed.Floor < 1 || seed.Floor > biome.Floors ? null : ThemeMix.On(biome, seed.Floor, parameters);
        if (mix is null)
        {
            return Result<FloorLayout>.Failure([new Error(DungeonErrorCodes.FloorOutOfRange, $"piano {seed.Floor}, il bioma {biome.Id.Value} ne ha {biome.Floors}, coi temi {string.Join(", ", biome.Themes.Select(theme => $"{theme.Id} {theme.From}-{theme.To}"))}")]);
        }

        var rooms = groups.FirstOrDefault(group => group.Name == mix.Theme.RoomGroup);
        var next = mix.Next is null ? null : groups.FirstOrDefault(group => group.Name == mix.Next.RoomGroup);
        var missing = new List<string>();
        if (rooms is null)
        {
            missing.Add(mix.Theme.RoomGroup);
        }

        if (mix.Next is not null && next is null)
        {
            missing.Add(mix.Next.RoomGroup);
        }

        if (rooms is null || missing.Count > 0)
        {
            return Result<FloorLayout>.Failure(missing.Select(name => new Error(DungeonErrorCodes.MissingGroup, $"{biome.Id.Value}, piano {seed.Floor}: {name}")).ToList());
        }

        var problems = rooms.Problems(parameters).Concat(next?.Problems(parameters) ?? []).ToList();
        if (problems.Count > 0)
        {
            return Result<FloorLayout>.Failure(problems);
        }

        var rest = FloorRules.RestGroup(biome, mix, groups);
        IReadOnlyList<RoomGroup> used = [.. new[] { rooms, next, rest }.OfType<RoomGroup>().Distinct()];
        var onFloor = difficulty is null ? parameters : parameters with { EnemyChance = PlayerScaling.EnemyChanceOn(difficulty, seed.Floor, parameters.EnemyChance) };

        var last = "nessun tentativo";
        for (var attempt = 0; attempt < Attempts; attempt++)
        {
            var random = new DungeonRandom(seed.Week, seed.Floor, attempt);
            var aside = new DungeonRandom(seed.Week, seed.Floor, Attempts + attempt);
            var layout = new Attempt(onFloor, biome, rooms, next, mix.NextRooms, rest, seed, random, aside).Build(out var reason);
            if (layout is null)
            {
                last = reason;
                continue;
            }

            var broken = FloorRules.Check(layout, used, parameters, biome);
            if (broken.Count == 0)
            {
                return Result<FloorLayout>.Success(layout);
            }

            last = broken[0];
        }

        return Result<FloorLayout>.Failure([new Error(DungeonErrorCodes.NoLayout, $"{rooms.Name}, piano {seed.Floor}: {last}")]);
    }

    /// <summary>
    /// Un tentativo: un caso, i pezzi scelti e i loro confini. <paramref name="next"/> è il gruppo del tema dopo, da cui vengono
    /// <paramref name="nextRooms"/> stanze normali; <paramref name="haven"/> quello da cui viene la stanza di riposo, o <c>null</c> se il piano non ne ha.
    /// La stanza di riposo (SNZ-171) tira i suoi numeri da un caso a parte, <paramref name="aside"/>, e si aggiunge per ultima: il resto del piano è
    /// quello che sarebbe senza di lei, finché una stanza del percorso ha un'uscita libera per il suo ramo.
    /// </summary>
    private sealed class Attempt(DungeonFloorParameters parameters, BiomeDef biome, RoomGroup group, RoomGroup? next, int nextRooms, RoomGroup? haven, FloorSeed seed, DungeonRandom random, DungeonRandom aside)
    {
        // Da dove cominciano i pezzi e i confini del ramo della stanza di riposo.
        private int _restNodes = int.MaxValue;
        private int _restLinks = int.MaxValue;
        private DungeonRandom _aside = aside;

        private readonly List<RoomPiece> _nodes = [];
        private readonly List<RoomGroup> _groups = [];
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

            // Quali stanze normali vengono dal tema dopo: si contano nell'ordine in cui si mettono, prima il percorso e poi le deviazioni.
            // Un piano tutto di un tema non tira nessun numero in più, e resta quello di prima.
            var fromNext = Slots();
            var slot = 0;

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
                var room = Add(RoomRole.Room, exits: 2 + hosted, onPath: true, fight: mayFight ? null : false, fromNext.Contains(slot++) ? next : null);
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
                    var room = Add(RoomRole.Room, exits: 2, onPath: false, fight: null, fromNext.Contains(slot++) ? next : null);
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

            // La stanza di riposo: fuori dal percorso, in fondo al suo ramo, che parte da una stanza del percorso con un'uscita libera (o, se non
            // ce n'è, di una deviazione). Se non c'è dove attaccarla il piano resta senza, ma il resto non cambia: un altro tentativo darebbe un altro piano.
            if (haven is not null)
            {
                AddRest(haven, mainRooms);
            }

            reason = string.Empty;
            return Place();
        }

        /// <summary>La stanza di riposo e il suo ramo, col caso a parte: dopo, il caso torna quello del piano.</summary>
        private void AddRest(RoomGroup from, List<int> mainRooms)
        {
            // Una stanza del percorso con un'uscita libera o, se non ce n'è, una delle deviazioni.
            bool Free(int room) => _nodes[room].Shape.Exits.Count > _links.Count(link => link.From == room || link.To == room);
            var hosts = mainRooms.Where(Free).ToList();
            if (hosts.Count == 0)
            {
                hosts = [.. Enumerable.Range(0, _nodes.Count).Where(room => !_onPath[room] && _nodes[room].Role == RoomRole.Room && Free(room))];
            }

            if (hosts.Count == 0)
            {
                return;
            }

            (_restNodes, _restLinks) = (_nodes.Count, _links.Count);
            var own = _random;
            _random = _aside;
            try
            {
                var host = _random.Pick(hosts);
                var shelter = Add(RoomRole.Rest, exits: 1, onPath: false, fight: false, from);
                if (shelter < 0 || !Join(host, shelter, onPath: false))
                {
                    // Niente ramo: si toglie ciò che si era messo.
                    _nodes.RemoveRange(_restNodes, _nodes.Count - _restNodes);
                    _groups.RemoveRange(_restNodes, _groups.Count - _restNodes);
                    _onPath.RemoveRange(_restNodes, _onPath.Count - _restNodes);
                    _links.RemoveRange(_restLinks, _links.Count - _restLinks);
                    (_restNodes, _restLinks) = (int.MaxValue, int.MaxValue);
                }
            }
            finally
            {
                (_aside, _random) = (_random, own);
            }
        }

        /// <summary>I posti, da 0 a <c>rooms</c> escluso, delle stanze normali che vengono dal tema dopo: <c>nextRooms</c>, diversi.</summary>
        private HashSet<int> Slots()
        {
            var slots = new HashSet<int>();
            if (next is null || nextRooms == 0)
            {
                return slots;
            }

            var all = Enumerable.Range(0, parameters.Rooms).ToList();
            for (var picked = 0; picked < nextRooms; picked++)
            {
                var at = _random.Below(all.Count);
                slots.Add(all[at]);
                all.RemoveAt(at);
            }

            return slots;
        }

        /// <summary>
        /// Un pezzo della parte, con almeno quelle uscite, dal gruppo <paramref name="from"/> o, se manca, da quello del tema del piano:
        /// prima uno non ancora usato. <c>-1</c> se non c'è.
        /// </summary>
        private int Add(RoomRole role, int exits, bool onPath, bool? fight, RoomGroup? from = null)
        {
            var source = from ?? group;
            var fitting = source.Of(role).Where(piece => piece.Shape.Exits.Count >= exits && (fight is null || piece.Fight == fight)).ToList();
            if (fitting.Count == 0)
            {
                return -1;
            }

            var fresh = fitting.Where(piece => !_used.Contains($"{source.Name}/{piece.Name}")).ToList();
            var piece = _random.Pick(fresh.Count > 0 ? fresh : fitting);
            _used.Add($"{source.Name}/{piece.Name}");
            _nodes.Add(piece);
            _groups.Add(source);
            _onPath.Add(onPath);
            return _nodes.Count - 1;
        }

        /// <summary>
        /// Due pezzi uniti: da soli se possono confinare, se no con un corridoio che confini con tutti e due, del tema del pezzo che arriva
        /// o, se quel tema non ne ha uno adatto, di quello da cui parte.
        /// </summary>
        private bool Join(int from, int to, bool onPath)
        {
            if (_nodes[from].CanBorder(_nodes[to]))
            {
                _links.Add((from, to));
                return true;
            }

            List<RoomPiece> Corridors(RoomGroup source) => source.Of(RoomRole.Corridor)
                .Where(corridor => corridor.Shape.Exits.Count >= 2 && corridor.CanBorder(_nodes[from]) && corridor.CanBorder(_nodes[to]))
                .ToList();
            var source = Corridors(_groups[to]).Count > 0 ? _groups[to] : _groups[from];
            var corridors = Corridors(source);
            if (corridors.Count == 0)
            {
                return false;
            }

            _nodes.Add(_random.Pick(corridors));
            _groups.Add(source);
            _onPath.Add(onPath);
            var middle = _nodes.Count - 1;
            _links.Add((from, middle));
            _links.Add((middle, to));
            return true;
        }

        /// <summary>I giri, le uscite di ogni confine, l'arredo e i punti.</summary>
        private FloorLayout? Place()
        {
            // I numeri del ramo della stanza di riposo vengono dal caso a parte, dopo quelli del resto del piano.
            var turns = _nodes.Select((_, index) => index < _restNodes ? _random.Below(4) : -1).ToList();
            for (var index = _restNodes; index < _nodes.Count; index++)
            {
                turns[index] = _aside.Below(4);
            }

            var free = _nodes.Select((piece, index) => piece.Shape.Exits.Select(side => side.Turned(turns[index])).ToList()).ToList();
            var links = new List<RoomLink>();
            for (var index = 0; index < _links.Count; index++)
            {
                var (from, to) = _links[index];
                if (free[from].Count == 0 || free[to].Count == 0)
                {
                    return null;
                }

                var aside = index >= _restLinks;
                var fromExit = Take(free[from], aside);
                var toExit = Take(free[to], aside);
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
                rooms.Add(new PlacedRoom(index, piece.Name, piece.Role, turns[index], variant, _onPath[index], enemies, loot, breakables, _groups[index].Name));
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

        private RoomSide Take(List<RoomSide> free, bool aside)
        {
            var at = aside ? _aside.Below(free.Count) : _random.Below(free.Count);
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
