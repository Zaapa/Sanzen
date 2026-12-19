using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Parameters;

namespace Sanzen.Core.Rules.Dungeon;

/// <summary>
/// Il senso dell'assemblaggio (D-69, SNZ-39), controllato su un piano già composto: il compositore non consegna un piano che le viola,
/// e le prove le guardano su ogni piano che compongono. Ogni regola violata è una riga. <c>groups</c> sono i gruppi di stanze fra cui
/// si trovano quelli dei temi del piano (SNZ-186).
/// </summary>
public static class FloorRules
{
    /// <summary>
    /// Il gruppo da cui viene la stanza di riposo del piano (SNZ-171, DG-13): quello del tema del piano se ne ha una, se no quello del tema dopo,
    /// se no il primo dei temi del bioma, nel loro ordine, che ne ha una (il tema cera, finché non ha le sue, prende quelle di roccia viva).
    /// <c>null</c> se nessun gruppo del bioma ha una stanza di riposo: allora il piano non ne ha.
    /// </summary>
    public static RoomGroup? RestGroup(BiomeDef biome, ThemeMix mix, IReadOnlyList<RoomGroup> groups)
    {
        ArgumentNullException.ThrowIfNull(biome);
        ArgumentNullException.ThrowIfNull(mix);
        ArgumentNullException.ThrowIfNull(groups);
        var names = new[] { mix.Theme.RoomGroup, mix.Next?.RoomGroup }.Concat(biome.Themes.Select(theme => theme.RoomGroup)).OfType<string>();
        return names.Select(name => groups.FirstOrDefault(group => group.Name == name)).FirstOrDefault(group => group is not null && group.Of(RoomRole.Rest).Count > 0);
    }

    public static IReadOnlyList<string> Check(FloorLayout layout, IReadOnlyList<RoomGroup> groups, DungeonFloorParameters parameters, BiomeDef biome)
    {
        ArgumentNullException.ThrowIfNull(layout);
        ArgumentNullException.ThrowIfNull(groups);
        ArgumentNullException.ThrowIfNull(parameters);
        ArgumentNullException.ThrowIfNull(biome);
        var problems = new List<string>();
        var rooms = layout.Rooms;

        // I temi: ogni pezzo dal gruppo del tema del piano o, dove il piano si mescola, da quello del tema dopo, con le sue stanze contate.
        var mix = ThemeMix.On(biome, layout.Seed.Floor, parameters);
        if (mix is null)
        {
            return [$"il piano {layout.Seed.Floor} non ha un tema nel bioma {biome.Id.Value}"];
        }

        var rest = RestGroup(biome, mix, groups);
        var allowed = new[] { mix.Theme.RoomGroup, mix.Next?.RoomGroup, rest?.Name }.OfType<string>().ToHashSet(StringComparer.Ordinal);
        var known = groups.Where(group => allowed.Contains(group.Name)).GroupBy(group => group.Name, StringComparer.Ordinal).ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);
        foreach (var room in rooms.Where(room => !known.TryGetValue(room.Group, out var group) || !group.Pieces.Any(piece => piece.Name == room.Piece)))
        {
            problems.Add($"pezzo {room.Index}: {room.Group}/{room.Piece} non è un pezzo dei temi del piano ({string.Join(", ", allowed)})");
        }

        if (problems.Count > 0)
        {
            return problems;
        }

        var pieces = rooms.Select(room => known[room.Group].Get(room.Piece)).ToList();
        var nextRooms = mix.Next is null ? 0 : rooms.Count(room => room.Role == RoomRole.Room && room.Group == mix.Next.RoomGroup && room.Group != mix.Theme.RoomGroup);
        if (mix.Next is not null && mix.Next.RoomGroup != mix.Theme.RoomGroup && nextRooms != mix.NextRooms)
        {
            problems.Add($"{nextRooms} stanze del tema {mix.Next.Id}, attese {mix.NextRooms}");
        }

        foreach (var room in rooms.Where(room => room.Role is not (RoomRole.Room or RoomRole.Corridor) && room.Group != mix.Theme.RoomGroup
            && !(room.Role == RoomRole.Rest && room.Group == rest?.Name)))
        {
            problems.Add($"pezzo {room.Index} ({room.Role}): del gruppo {room.Group}, non del tema del piano {mix.Theme.Id}");
        }

        var goal = layout.Seed.Floor == biome.Floors ? RoomRole.Boss : RoomRole.Passage;
        var notGoal = goal == RoomRole.Boss ? RoomRole.Passage : RoomRole.Boss;

        // Le parti: un ingresso, una fine giusta per il piano, le stanze normali del parametro.
        CountIs(RoomRole.Entrance, 1);
        CountIs(goal, 1);
        CountIs(notGoal, 0);
        CountIs(RoomRole.Room, parameters.Rooms);
        // La stanza di riposo (SNZ-171): una al più, e nessuna se nessun tema ne ha. Il compositore la mette sempre se una stanza del percorso ha
        // un'uscita libera; se non c'è, il piano resta quello di prima, senza.
        if (rooms.Count(room => room.Role == RoomRole.Rest) > (rest is null ? 0 : 1))
        {
            problems.Add($"{rooms.Count(room => room.Role == RoomRole.Rest)} pezzi Rest, al più {(rest is null ? 0 : 1)}");
        }
        for (var index = 0; index < rooms.Count; index++)
        {
            if (rooms[index].Index != index || rooms[index].Role != pieces[index].Role)
            {
                problems.Add($"pezzo {index}: indice o parte diversi dal pezzo {pieces[index].Name}");
            }
        }

        if (rooms.Count == 0 || rooms[0].Role != RoomRole.Entrance)
        {
            problems.Add("il primo pezzo non è l'ingresso");
        }

        if (problems.Count > 0)
        {
            return problems;
        }

        // Un albero: tutto raggiungibile dall'ingresso, e una via sola fra due pezzi.
        var near = rooms.Select(_ => new List<int>()).ToList();
        foreach (var link in layout.Links)
        {
            if (link.From < 0 || link.From >= rooms.Count || link.To < 0 || link.To >= rooms.Count || link.From == link.To)
            {
                problems.Add($"confine {link.From}-{link.To} fuori dal piano");
                return problems;
            }

            near[link.From].Add(link.To);
            near[link.To].Add(link.From);
        }

        var parent = Enumerable.Repeat(-2, rooms.Count).ToArray();
        parent[0] = -1;
        var queue = new Queue<int>([0]);
        while (queue.Count > 0)
        {
            var at = queue.Dequeue();
            foreach (var next in near[at].Where(next => parent[next] == -2))
            {
                parent[next] = at;
                queue.Enqueue(next);
            }
        }

        if (parent.Contains(-2) || layout.Links.Count != rooms.Count - 1)
        {
            problems.Add("il piano non è un albero raggiungibile tutto dall'ingresso");
            return problems;
        }

        // Il percorso principale: la via sola dall'ingresso alla fine, lunga quanto dice il parametro.
        var end = rooms.First(room => room.Role == goal).Index;
        var path = new List<int>();
        for (var at = end; at != -1; at = parent[at])
        {
            path.Insert(0, at);
        }

        if (!path.SequenceEqual(layout.MainPath))
        {
            problems.Add($"il percorso principale dichiarato ({string.Join(' ', layout.MainPath)}) non è la via dall'ingresso alla fine ({string.Join(' ', path)})");
        }

        var onPath = path.ToHashSet();
        foreach (var room in rooms.Where(room => room.OnMainPath != onPath.Contains(room.Index)))
        {
            problems.Add($"pezzo {room.Index}: OnMainPath sbagliato");
        }

        var mainRooms = path.Where(index => rooms[index].Role == RoomRole.Room).ToList();
        if (mainRooms.Count < parameters.MainPathMin || mainRooms.Count > parameters.MainPathMax)
        {
            problems.Add($"{mainRooms.Count} stanze sul percorso principale, fuori da {parameters.MainPathMin}-{parameters.MainPathMax}");
        }

        // Le deviazioni finiscono in un vicolo col premio, e il premio e le zone segrete stanno solo lì.
        foreach (var room in rooms)
        {
            var isEnd = near[room.Index].Count == 1;
            var isPrize = room.Role is RoomRole.Reward or RoomRole.Secret;
            if (isPrize && (onPath.Contains(room.Index) || !isEnd))
            {
                problems.Add($"pezzo {room.Index} ({room.Role}): sul percorso principale o non in fondo a una deviazione");
            }

            // La stanza di riposo (SNZ-171): fuori dal percorso principale, in fondo al suo ramo.
            if (room.Role == RoomRole.Rest && (onPath.Contains(room.Index) || !isEnd))
            {
                problems.Add($"pezzo {room.Index} (Rest): sul percorso principale o non in fondo al suo ramo");
            }

            if (isEnd && !isPrize && room.Role is not (RoomRole.Entrance or RoomRole.Passage or RoomRole.Boss or RoomRole.Rest))
            {
                problems.Add($"pezzo {room.Index} ({room.Role}): una deviazione che finisce senza premio");
            }

            if (isPrize && !room.Loot.Any(on => on))
            {
                problems.Add($"pezzo {room.Index}: vicolo senza premio");
            }
        }

        // L'adiacenza: ogni confine lo permettono i due pezzi; ciò che un pezzo vuole lontano non gli sta accanto.
        foreach (var link in layout.Links)
        {
            if (!pieces[link.From].CanBorder(pieces[link.To]))
            {
                problems.Add($"confine {link.From}-{link.To}: {pieces[link.From].Name} e {pieces[link.To].Name} non possono confinare");
            }
        }

        for (var index = 0; index < rooms.Count; index++)
        {
            var close = near[index]
                .Concat(near[index].Where(next => rooms[next].Role == RoomRole.Corridor).SelectMany(next => near[next]))
                .Where(other => other != index);
            foreach (var other in close.Where(other => pieces[index].Apart.Contains(rooms[other].Role)))
            {
                problems.Add($"pezzo {index} ({pieces[index].Name}): ha accanto il pezzo {other} ({rooms[other].Role})");
            }
        }

        // Il ritmo: al più le stanze di combattimento di fila del parametro; prima del boss nessun nemico.
        var streak = 0;
        foreach (var index in path.Where(index => rooms[index].Role != RoomRole.Corridor))
        {
            streak = pieces[index].Fight ? streak + 1 : 0;
            if (streak > parameters.FightStreak)
            {
                problems.Add($"pezzo {index}: {streak} stanze di combattimento di fila, al più {parameters.FightStreak}");
            }
        }

        if (goal == RoomRole.Boss)
        {
            var before = path.Take(path.Count - 1).Last(index => rooms[index].Role != RoomRole.Corridor);
            if (pieces[before].Fight || rooms[before].Enemies.Any(species => species is not null))
            {
                problems.Add($"pezzo {before}: la stanza prima del boss ha nemici");
            }
        }

        // Le uscite: ogni confine usa un'uscita del pezzo girato, e un'uscita serve un confine solo.
        var used = rooms.Select(_ => new List<RoomSide>()).ToList();
        foreach (var link in layout.Links)
        {
            used[link.From].Add(link.FromExit);
            used[link.To].Add(link.ToExit);
        }

        for (var index = 0; index < rooms.Count; index++)
        {
            var exits = pieces[index].Shape.Exits.Select(side => side.Turned(rooms[index].Turns)).ToHashSet();
            if (!used[index].All(exits.Contains) || used[index].Distinct().Count() != used[index].Count)
            {
                problems.Add($"pezzo {index} ({pieces[index].Name}): uscite usate {string.Join(',', used[index])}, ha {string.Join(',', exits)}");
            }
        }

        // I punti: tanti quanti ne ha il pezzo, nemici solo dove si combatte e solo delle specie del piano.
        var species = biome.SpeciesOn(layout.Seed.Floor).Select(entry => entry.SpeciesId).ToHashSet();
        for (var index = 0; index < rooms.Count; index++)
        {
            var (room, shape) = (rooms[index], pieces[index].Shape);
            if (room.Enemies.Count != shape.EnemyPoints || room.Loot.Count != shape.LootPoints || room.Breakables.Count != shape.BreakablePoints)
            {
                problems.Add($"pezzo {index}: punti diversi da quelli del .livello");
            }

            if (room.Turns is < 0 or > 3 || room.Variant < 0 || room.Variant >= pieces[index].Variants)
            {
                problems.Add($"pezzo {index}: giri {room.Turns} o variante {room.Variant} fuori misura");
            }

            var placed = room.Enemies.Where(entry => entry is not null).Select(entry => entry!.Value).ToList();
            if (placed.Count > 0 && !pieces[index].Fight)
            {
                problems.Add($"pezzo {index}: nemici in una stanza senza combattimento");
            }

            if (placed.Count == 0 && pieces[index].Fight && species.Count > 0)
            {
                problems.Add($"pezzo {index}: stanza di combattimento senza nemici");
            }

            foreach (var stranger in placed.Where(entry => !species.Contains(entry)))
            {
                problems.Add($"pezzo {index}: {stranger.Value} non compare al piano {layout.Seed.Floor}");
            }
        }

        return problems;

        void CountIs(RoomRole role, int expected)
        {
            var found = rooms.Count(room => room.Role == role);
            if (found != expected)
            {
                problems.Add($"{found} pezzi {role}, attesi {expected}");
            }
        }
    }
}
