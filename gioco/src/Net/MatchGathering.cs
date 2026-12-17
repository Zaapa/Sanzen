using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Boot;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Events;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Rules.World;
using Sanzen.Core.Save;
using Sanzen.Core.Sim;
using Sanzen.Gameplay;
using Sanzen.Gameplay.Gathering;
using Sanzen.Gameplay.Interactions;
using CoreVector3 = System.Numerics.Vector3;

namespace Sanzen.Net;

/// <summary>
/// La raccolta delle risorse e gli oggetti distruttibili nella partita (SNZ-34, ARCHITETTURA §6.1): decide l'ospite, o da soli questo PC,
/// con le regole di <see cref="GatheringSpots"/>. Per ogni nodo o distruttibile intero dei luoghi costruiti fa nascere per tutti il suo
/// segno (<see cref="GatheringMark"/>), e ogni PC lo vede intero finché il segno c'è: anche chi entra dopo, perché le entità gli
/// arrivano con le altre.
/// <list type="bullet">
/// <item>Usare un nodo è chiedere il suo segno (<see cref="MatchSync.RequestPickup"/>): l'ospite guarda che chi lo chiede sia a portata
/// (<c>interaction.reach</c>), lo dà al primo, toglie il segno per tutti e gli dà la risorsa della voce (<see cref="MatchItems.DecideGift"/>):
/// ciò che non entra nello zaino resta a terra, come le altre pile.</item>
/// <item>Un distruttibile si colpisce: quando la sua vita finisce l'ospite toglie il segno e fa cadere il bottino accanto
/// (<c>enemies.lootSpread</c>).</item>
/// <item>Ciò che è consumato o rotto sta nella partita (<see cref="Campaign.SpentSpots"/>) col giorno in cui torna; dal primo passo di quel
/// giorno di gioco il segno rinasce, anche dopo un salvataggio.</item>
/// </list>
/// Nessuna RPC e nessun messaggio nuovo: i segni sono entità come gli oggetti a terra, e la richiesta è quella della raccolta.
/// </summary>
/// <param name="match">La partita, con le entità.</param>
/// <param name="board">I posti e i segni di questo PC.</param>
/// <param name="simulation">La simulazione: i dati, il giorno di gioco e chi combatte.</param>
/// <param name="events">I fatti: la fine di un distruttibile arriva come un nemico ucciso.</param>
/// <param name="current">La partita di chi decide, com'è adesso; <c>null</c> senza partita (allora niente si salva).</param>
/// <param name="commit">Tiene la partita cambiata e, se chiesto, la salva.</param>
public sealed class MatchGathering(MatchSync match, GatheringBoard board, Simulation simulation, GameEvents events, Func<Campaign?> current, Func<Campaign, bool, Result<Campaign>> commit)
{
    private const string Tag = "[Sanzen] raccolta:";

    private readonly Dictionary<string, int> _marks = new(StringComparer.Ordinal);
    private readonly Dictionary<Guid, string> _fighters = [];
    private readonly Random _random = new();
    private GatheringSpots? _spots;
    private int _day;
    private bool _dirty = true;
    private bool _open;

    /// <summary>Gli oggetti che passano di mano: chi raccoglie riceve da qui. Li mette chi compone la scena.</summary>
    public MatchItems? Items { get; set; }

    /// <summary>Comincia ad ascoltare: la usa la scena di gioco quando è pronta.</summary>
    public void Open()
    {
        if (_open)
        {
            return;
        }

        _open = true;
        board.Changed += OnChanged;
        board.Used += OnUsed;
        events.EnemyKilled += OnEnemyKilled;
    }

    /// <summary>Smette di ascoltare.</summary>
    public void Close()
    {
        if (!_open)
        {
            return;
        }

        _open = false;
        board.Changed -= OnChanged;
        board.Used -= OnUsed;
        events.EnemyKilled -= OnEnemyKilled;
    }

    /// <summary>Un passo di fisica, su chi decide: ciò che torna oggi torna, e ogni posto intero senza segno ne riceve uno.</summary>
    public void Step()
    {
        if (match.IsClient)
        {
            return;
        }

        _spots ??= new GatheringSpots(simulation.Content.Gatherings.All, current()?.SpentSpots?.Select(spot => new SpentSpot(spot.Key, spot.ReadyDay)));
        var today = simulation.State.Calendar.Day;
        if (today != _day)
        {
            _day = today;
            var back = _spots.Regrow(today);
            if (back.Count > 0)
            {
                GD.Print($"{Tag} giorno {today}: tornano {string.Join(", ", back)}");
                Save(true);
                _dirty = true;
            }
        }

        if (_dirty)
        {
            _dirty = false;
            Place();
        }
    }

    /// <summary>
    /// Sull'ospite, o da soli: il peer chiede il segno <paramref name="id"/> del nodo <paramref name="mark"/>. Lo prende se è a portata e
    /// arriva primo; un distruttibile non si raccoglie. Chi non lo prende riceve un no senza parole.
    /// </summary>
    public void Decide(int peer, int id, GatheringMark mark)
    {
        ArgumentNullException.ThrowIfNull(mark);
        if (_spots is null || mark.Kind == GatheringKind.Breakable || match.PositionOf(peer) is not { } at)
        {
            Items?.Answer(peer, null);
            return;
        }

        var parameters = simulation.Content.Parameters;
        var reach = (float)(parameters.Interaction.Reach + (peer == match.OwnPeer ? 0 : parameters.Combat.RemoteReachTolerance));
        var body = ToCore(at + (Vector3.Up * InteractionSpot.CenterHeight));
        var spot = mark.GlobalPosition + (Vector3.Up * InteractionSpot.CenterHeight);
        if (!GatheringSpots.CanReach(body, ToCore(spot), reach))
        {
            match.LogRefusal(peer, $"{Tag} il peer {peer} è troppo lontano da {mark.Key}");
            Items?.Answer(peer, null);
            return;
        }

        if (match.TakeEntity(id, peer) != ClaimResult.Claimed)
        {
            Items?.Answer(peer, null);
            return;
        }

        _marks.Remove(mark.Key);
        var taken = _spots.Take(mark.Key, mark.Kind, simulation.State.Calendar.Day, _random.NextDouble);
        if (!taken.IsSuccess)
        {
            GD.PushError($"{Tag} {mark.Key} raccolto senza niente da dare: {taken.Errors[0]}");
            Items?.Answer(peer, null);
            return;
        }

        GD.Print($"{Tag} il peer {peer} raccoglie {mark.Key}: {string.Join(", ", taken.Value.Select(loot => $"{loot.Item.Value} ×{loot.Quantity}"))}");
        Save(false);
        Items?.DecideGift(peer, [.. taken.Value.Select(loot => new ItemPile(Guid.NewGuid(), loot.Item, loot.Quantity))], mark.GlobalPosition);
        Save(true);
    }

    private void OnChanged(string key) => _dirty = true;

    // Chi gioca su questo PC usa un nodo: chiede il suo segno, a sé stesso o all'ospite.
    private void OnUsed(string key)
    {
        if (board.MarkOf(key) is not { } mark)
        {
            return;
        }

        foreach (var (id, entity) in match.Entities)
        {
            if (ReferenceEquals(entity, mark))
            {
                match.RequestPickup(id);
                return;
            }
        }
    }

    // La vita di un distruttibile è finita: via il segno, giù il bottino.
    private void OnEnemyKilled(EnemyKilled kill)
    {
        if (match.IsClient || _spots is null || kill.EnemyId is not { } fighter || !_fighters.Remove(fighter, out var key)
            || board.MarkOf(key) is not { } mark || !_marks.Remove(key, out var id))
        {
            return;
        }

        var place = mark.GlobalPosition;
        match.RemoveEntity(id);
        var broken = _spots.Take(key, GatheringKind.Breakable, simulation.State.Calendar.Day, _random.NextDouble);
        if (!broken.IsSuccess)
        {
            GD.PushError($"{Tag} {key} rotto senza voce: {broken.Errors[0]}");
            return;
        }

        var spread = (float)simulation.Content.Parameters.Enemies.LootSpread;
        foreach (var (item, quantity) in broken.Value)
        {
            var angle = (float)(_random.NextDouble() * Math.Tau);
            var away = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * (spread * (float)_random.NextDouble());
            var pile = new ItemPile(Guid.NewGuid(), item, quantity);
            match.SpawnEntity(GroundItem.Kind, match.FloorUnder(place + away + Vector3.Up), 0f, true, CharacterWire.PileToText(pile));
        }

        GD.Print($"{Tag} {key} rotto: {broken.Value.Count} pile di bottino");
        Save(true);
    }

    // Un segno per ogni posto intero che non ce l'ha.
    private void Place()
    {
        foreach (var look in board.Looks.Values)
        {
            // Una cassa (SNZ-241) non si rompe: niente segno, è sempre intera.
            if (look.Definition is not { IsChest: false } definition || _spots!.IsSpent(look.Key) || board.IsWhole(look.Key) || _marks.ContainsKey(look.Key))
            {
                continue;
            }

            var breakable = definition.Kind == GatheringKind.Breakable;
            var id = match.SpawnEntity(GatheringMark.EntityKind, look.GlobalPosition, 0f, !breakable, GatheringMark.Detail(look));
            if (id == 0)
            {
                continue;
            }

            _marks[look.Key] = id;
            if (breakable)
            {
                _fighters[GatheringSpots.CombatantIdOf(look.Key)] = look.Key;
            }
        }
    }

    private void Save(bool toDisk)
    {
        if (current() is not { } campaign)
        {
            return;
        }

        var saved = commit(campaign with { SpentSpots = [.. _spots!.Spent.Select(spot => new CampaignSpentSpot(spot.Key, spot.ReadyDay))] }, toDisk);
        if (!saved.IsSuccess)
        {
            GD.PrintErr($"{Tag} partita non salvata: {saved.Errors[0]}");
        }
    }

    private static CoreVector3 ToCore(Vector3 vector) => new(vector.X, vector.Y, vector.Z);
}
