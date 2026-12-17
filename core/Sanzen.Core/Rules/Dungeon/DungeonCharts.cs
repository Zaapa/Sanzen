namespace Sanzen.Core.Rules.Dungeon;

/// <summary>Le zone scritte nella mappa di un piano: i loro numeri in <see cref="FloorChart.Areas"/>, in ordine.</summary>
public sealed record FloorChartRecord(int Floor, IReadOnlyList<int> Areas);

/// <summary>La mappa del gruppo di un dungeon, nella settimana del suo seme: un piano per voce, in ordine.</summary>
public sealed record DungeonChartRecord(string Dungeon, long Week, IReadOnlyList<FloorChartRecord> Floors);

/// <summary>
/// La mappa del gruppo nei dungeon (SNZ-243, D-63, RF-119): per ogni dungeon e ogni suo piano, le zone (<see cref="FloorChart"/>) in cui
/// qualcuno del gruppo è entrato. La scrive chi decide (da soli questo PC, in gruppo l'ospite), la salva nella partita e la dice a tutti.
/// Vale per la settimana del seme con cui è stata scritta: col seme nuovo del reset (SNZ-41) i piani sono altri e la mappa ricomincia vuota,
/// anche se il reset è successo a partita chiusa. Fra un reset e l'altro resta, uscendo e rientrando.
/// </summary>
public sealed class DungeonCharts
{
    private readonly Dictionary<string, (long Week, Dictionary<int, SortedSet<int>> Floors)> _dungeons = new(StringComparer.Ordinal);

    /// <summary>
    /// Chi decide: qualcuno del gruppo è nella zona <paramref name="area"/> del piano <paramref name="floor"/> di <paramref name="dungeon"/>, nella
    /// settimana <paramref name="week"/>. Vero se la mappa è cambiata: la zona era ancora da scrivere, o la settimana era un'altra.
    /// </summary>
    public bool Reveal(string dungeon, long week, int floor, int area)
    {
        ArgumentException.ThrowIfNullOrEmpty(dungeon);
        if (area < 0)
        {
            return false;
        }

        var floors = FloorsOf(dungeon, week);
        if (!floors.TryGetValue(floor, out var areas))
        {
            floors[floor] = areas = [];
        }

        return areas.Add(area);
    }

    /// <summary>Le zone scritte del piano <paramref name="floor"/> nella settimana <paramref name="week"/>; nessuna se la mappa è di un'altra settimana.</summary>
    public IReadOnlyCollection<int> Known(string dungeon, long week, int floor) =>
        _dungeons.TryGetValue(dungeon, out var known) && known.Week == week && known.Floors.TryGetValue(floor, out var areas) ? areas : [];

    /// <summary>Tutta la mappa, per il salvataggio e per la rete: i dungeon e i piani in ordine, i piani senza zone no.</summary>
    public IReadOnlyList<DungeonChartRecord> All =>
        [.. _dungeons.OrderBy(pair => pair.Key, StringComparer.Ordinal)
            .Select(pair => new DungeonChartRecord(pair.Key, pair.Value.Week, [.. pair.Value.Floors.Where(floor => floor.Value.Count > 0).OrderBy(floor => floor.Key)
                .Select(floor => new FloorChartRecord(floor.Key, [.. floor.Value]))]))];

    /// <summary>
    /// La mappa letta dalla partita o detta dall'ospite, al posto di quella che c'era. Un numero di zona negativo non si prende; un dungeon che
    /// torna due volte vale l'ultima.
    /// </summary>
    public void Replace(IEnumerable<DungeonChartRecord> records)
    {
        ArgumentNullException.ThrowIfNull(records);
        _dungeons.Clear();
        foreach (var record in records.Where(record => !string.IsNullOrEmpty(record.Dungeon)))
        {
            var floors = new Dictionary<int, SortedSet<int>>();
            foreach (var floor in record.Floors ?? [])
            {
                floors[floor.Floor] = [.. (floor.Areas ?? []).Where(area => area >= 0)];
            }

            _dungeons[record.Dungeon] = (record.Week, floors);
        }
    }

    // I piani della settimana: se la mappa era di un'altra, ricomincia vuota.
    private Dictionary<int, SortedSet<int>> FloorsOf(string dungeon, long week)
    {
        if (!_dungeons.TryGetValue(dungeon, out var known) || known.Week != week)
        {
            known = (week, []);
            _dungeons[dungeon] = known;
        }

        return known.Floors;
    }
}
