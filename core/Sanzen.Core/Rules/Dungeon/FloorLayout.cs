using System.Globalization;
using System.Text;
using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Rules.Dungeon;

/// <summary>Un pezzo messo nel piano (SNZ-39): quale, girato come, con quale arredo e che cosa c'è nei suoi punti.</summary>
/// <param name="Index">La sua posizione in <see cref="FloorLayout.Rooms"/>.</param>
/// <param name="Piece">Il nome del pezzo, cioè del suo <c>.livello</c>.</param>
/// <param name="Role">La parte che fa.</param>
/// <param name="Turns">Di quanti quarti è girato, da 0 a 3, come i <c>giri</c> dei <c>.livello</c>.</param>
/// <param name="Variant">La variante di arredo, da 0.</param>
/// <param name="OnMainPath">Se sta sul percorso principale, dall'ingresso al passaggio o al boss.</param>
/// <param name="Enemies">Per ogni punto <c>nemico</c>, nell'ordine del <c>.livello</c>, la specie che vi compare, o <c>null</c>.</param>
/// <param name="Loot">Per ogni punto <c>bottino</c>, se c'è il bottino.</param>
/// <param name="Breakables">Per ogni punto <c>distruttibile</c>, se c'è l'oggetto.</param>
/// <param name="Group">Il gruppo di stanze da cui viene il pezzo, cioè il suo tema (SNZ-186).</param>
public sealed record PlacedRoom(
    int Index,
    string Piece,
    RoomRole Role,
    int Turns,
    int Variant,
    bool OnMainPath,
    IReadOnlyList<SpeciesId?> Enemies,
    IReadOnlyList<bool> Loot,
    IReadOnlyList<bool> Breakables,
    string Group);

/// <summary>Due pezzi che confinano, ognuno con l'uscita che usa (già girata).</summary>
public sealed record RoomLink(int From, RoomSide FromExit, int To, RoomSide ToExit);

/// <summary>
/// Un piano composto (SNZ-39): i pezzi, i loro confini e il percorso principale. Le uscite che nessun confine usa si chiudono (§7.5).
/// </summary>
/// <param name="Seed">Da che cosa è composto.</param>
/// <param name="Rooms">I pezzi; il primo è l'ingresso.</param>
/// <param name="Links">I confini fra i pezzi: il piano è un albero, quindi da un pezzo all'altro c'è una via sola.</param>
/// <param name="MainPath">Il percorso principale, dall'ingresso al passaggio o al boss, corridoi compresi.</param>
public sealed record FloorLayout(FloorSeed Seed, IReadOnlyList<PlacedRoom> Rooms, IReadOnlyList<RoomLink> Links, IReadOnlyList<int> MainPath)
{
    /// <summary>
    /// Il piano scritto per intero, una riga per pezzo e per confine: due composizioni sono la stessa se lo sono i loro testi. Il gruppo
    /// di un pezzo si scrive solo dove non è quello dell'ingresso, cioè del tema del piano (SNZ-186).
    /// </summary>
    /// <summary>La fine del percorso principale: il passaggio al piano dopo, o il boss all'ultimo piano (DG-02).</summary>
    public int Goal => MainPath[^1];

    /// <summary>
    /// La via dall'ingresso al pezzo <paramref name="room"/>, lungo i confini, ingresso e pezzo compresi; vuota se non ci si arriva.
    /// Il piano è un albero: la via è una sola.
    /// </summary>
    public IReadOnlyList<int> WayFromEntrance(int room)
    {
        var before = new int[Rooms.Count];
        Array.Fill(before, -1);
        before[0] = 0;
        var queue = new Queue<int>([0]);
        while (queue.TryDequeue(out var here))
        {
            foreach (var link in Links)
            {
                var other = link.From == here ? link.To : link.To == here ? link.From : -1;
                if (other >= 0 && other < Rooms.Count && before[other] < 0)
                {
                    before[other] = here;
                    queue.Enqueue(other);
                }
            }
        }

        if (room < 0 || room >= Rooms.Count || before[room] < 0)
        {
            return [];
        }

        var way = new List<int> { room };
        while (way[^1] != 0)
        {
            way.Add(before[way[^1]]);
        }

        way.Reverse();
        return way;
    }

    public string Describe()
    {
        var text = new StringBuilder();
        foreach (var room in Rooms)
        {
            text.Append(CultureInfo.InvariantCulture, $"{room.Index} {room.Piece} {room.Role} giri {room.Turns} variante {room.Variant}")
                .Append(room.OnMainPath ? " principale" : string.Empty)
                .Append(" nemici ").Append(string.Join(',', room.Enemies.Select(species => species?.Value ?? "-")))
                .Append(" bottino ").Append(string.Join(',', room.Loot.Select(on => on ? '1' : '0')))
                .Append(" distruttibili ").Append(string.Join(',', room.Breakables.Select(on => on ? '1' : '0')))
                .Append(room.Group == Rooms[0].Group ? string.Empty : $" gruppo {room.Group}")
                .Append('\n');
        }

        foreach (var link in Links)
        {
            text.Append(CultureInfo.InvariantCulture, $"{link.From} {link.FromExit} - {link.To} {link.ToExit}\n");
        }

        return text.Append("percorso ").Append(string.Join(' ', MainPath)).Append('\n').ToString();
    }
}
