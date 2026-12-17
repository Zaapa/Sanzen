using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Dungeon;
using Sanzen.Core.Save;

namespace Sanzen.Net;

/// <summary>
/// La mappa del gruppo nei dungeon (SNZ-243), su ogni PC. La scrive chi decide (l'ospite, o questo PC da soli): la legge dalla partita salvata
/// (<see cref="Load"/>), ci scrive le zone in cui entra qualcuno del gruppo (<see cref="Observe"/>), la mette nella partita, che si salva col
/// prossimo salvataggio, e la dice a chi entra e a tutti quando cambia (<see cref="DungeonMapUpdate"/>); il client tiene quella detta
/// dall'ospite. Le regole sono di <see cref="DungeonCharts"/>: per piano, e fino al reset. A ogni cambio <see cref="Changed"/>. Nessuna RPC:
/// le manda <see cref="MatchSync"/>.
/// </summary>
/// <param name="match">La partita: chi c'è.</param>
/// <param name="campaign">La partita di chi decide.</param>
/// <param name="keep">Tiene la partita cambiata, senza salvarla: la salva il prossimo salvataggio.</param>
public sealed class MatchDungeonMap(MatchSync match, Func<Campaign?> campaign, Action<Campaign> keep)
{
    private const string Tag = "[Sanzen] mappa del dungeon:";

    /// <summary>La mappa del gruppo.</summary>
    public DungeonCharts Charts { get; } = new();

    /// <summary>La mappa è cambiata: una zona nuova, o quella detta dalla partita o dall'ospite.</summary>
    public event Action? Changed;

    /// <summary>Chi decide: la mappa della partita salvata, anche a chi è già entrato.</summary>
    public void Load(Campaign from)
    {
        ArgumentNullException.ThrowIfNull(from);
        Charts.Replace((from.DungeonMaps ?? []).Select(map => new DungeonChartRecord(map.Dungeon, map.Week, [.. map.Floors.Select(floor => new FloorChartRecord(floor.Floor, floor.Areas))])));
        GD.Print($"{Tag} {Charts.All.Sum(map => map.Floors.Sum(floor => floor.Areas.Count))} zone scritte nella partita");
        TellAll();
    }

    /// <summary>
    /// Chi decide: qualcuno del gruppo sta nei punti <paramref name="where"/>, in metri dall'angolo del piano <paramref name="floor"/> di
    /// <paramref name="dungeon"/>, che nella settimana <paramref name="week"/> ha la mappa <paramref name="chart"/>. Le zone nuove si scrivono, si
    /// mettono nella partita e si dicono a tutti. Sul client non fa niente: la mappa la scrive l'ospite.
    /// </summary>
    public void Observe(string dungeon, long week, int floor, FloorChart chart, IEnumerable<Vector3> where)
    {
        ArgumentNullException.ThrowIfNull(chart);
        ArgumentNullException.ThrowIfNull(where);
        if (match.IsClient)
        {
            return;
        }

        var changed = false;
        foreach (var at in where)
        {
            if (chart.AreaAt(at.X, at.Z) is { } area && Charts.Reveal(dungeon, week, floor, area))
            {
                GD.Print($"{Tag} {dungeon} piano {floor}: scritta la zona {area} ({chart.Areas[area].Kind})");
                changed = true;
            }
        }

        if (changed)
        {
            Record();
            TellAll();
        }
    }

    /// <summary>Sull'ospite: il client <paramref name="peer"/> è appena entrato, e sa che cosa è scritto.</summary>
    public void Welcome(int peer) => match.SendDungeonMap(peer, Update());

    /// <summary>Sul client: la mappa detta dall'ospite; <c>null</c>, e resta quella di prima.</summary>
    public void Receive(DungeonMapUpdate? update)
    {
        if (update is null)
        {
            match.LogRefusal(MatchSync.HostPeer, $"{Tag} mappa illeggibile dall'ospite: scartata");
            return;
        }

        Charts.Replace(update.Dungeons.Select(map => new DungeonChartRecord(map.Dungeon, map.Week, [.. map.Floors.Select(floor => new FloorChartRecord(floor.Floor, floor.Areas))])));
        GD.Print($"{Tag} dall'ospite {Charts.All.Sum(map => map.Floors.Sum(floor => floor.Areas.Count))} zone scritte");
        Changed?.Invoke();
    }

    // Nella partita di chi decide, che si salva col prossimo salvataggio.
    private void Record()
    {
        if (campaign() is { } current)
        {
            keep(current with { DungeonMaps = [.. Charts.All.Select(map => new CampaignDungeonMap(map.Dungeon, map.Week, [.. map.Floors.Select(floor => new CampaignFloorMap(floor.Floor, floor.Areas))]))] });
        }
    }

    // A tutti i client nel mondo, e qui a chi la mostra.
    private void TellAll()
    {
        if (match.IsHost)
        {
            var update = Update();
            foreach (var peer in match.Session!.PeersInWorld)
            {
                match.SendDungeonMap(peer, update);
            }
        }

        Changed?.Invoke();
    }

    private DungeonMapUpdate Update() =>
        new([.. Charts.All.Select(map => new NetDungeonMap(map.Dungeon, map.Week, [.. map.Floors.Select(floor => new NetFloorMap(floor.Floor, floor.Areas))]))]);
}
