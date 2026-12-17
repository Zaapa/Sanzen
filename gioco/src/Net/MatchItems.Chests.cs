using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Rules.World;
using Sanzen.Gameplay;
using Sanzen.Gameplay.Gathering;
using Sanzen.Gameplay.Interactions;

namespace Sanzen.Net;

/// <summary>
/// Le casse che si aprono (SNZ-241, ARCHITETTURA §6.5): decide l'ospite, o da soli questo PC, con le regole di <see cref="Chests"/>. Una
/// cassa è un posto della raccolta (<see cref="GatheringLook"/>) la cui voce ha una griglia: la prima volta che qualcuno la apre l'ospite la
/// riempie dalla tabella del bottino del suo luogo (<see cref="ChestFillOf"/>), e la dice a chi l'ha aperta; quando cambia la dice a tutti
/// (<see cref="ChestContents"/>). Prendere e mettere sono come gli altri scambi: tolto di qua e messo di là nello stesso passo, un
/// salvataggio solo, poi la risposta; la cassa vive nella partita dell'ospite (<c>chests</c>).
/// </summary>
public sealed partial class MatchItems
{
    private readonly Random _chestRandom = new();

    /// <summary>Le casse: su chi decide quelle vere, che si salvano con la partita; sul client come le dice l'ospite. Senza, nessuna cassa si apre.</summary>
    public Chests? Chests { get; set; }

    /// <summary>I posti della raccolta di questo PC: dove stanno le casse dei luoghi costruiti qui.</summary>
    public GatheringBoard? Board { get; set; }

    /// <summary>
    /// Per il luogo di una cassa, la tabella da cui si riempie e la settimana del piano (<c>null</c> fuori dal dungeon, dove non si azzera);
    /// senza, le casse nascono vuote.
    /// </summary>
    public Func<string, (IReadOnlyList<BiomeLootDef> Table, long? Week)>? ChestFillOf { get; set; }

    /// <summary>Da quanti metri si usa una cassa (<c>interaction.reach</c>), e quanto di più si concede a chi è lontano dall'ospite.</summary>
    public (float Reach, float RemoteTolerance) ChestReach { get; set; } = (3f, 0.5f);

    public event Action<string>? ChestChanged;

    // ---------------------------------------------------------------- questo PC: chiede

    public CharacterInventory? ChestOf(string key) => Chests?.Of(key)?.Items;

    public bool CanReachChest(string key) =>
        carried() is { OwnerIsDead: false } && OwnIsDown?.Invoke() != true && ChestLook(key) is { } look && Reaches(match.OwnPeer, look, false);

    public void OpenChest(string key)
    {
        ArgumentException.ThrowIfNullOrEmpty(key);
        match.RequestChest(new ChestRequest(key, ChestAct.Open, 0, string.Empty, 0));
    }

    public void TakeFromChest(string key, int? slot)
    {
        if (ReadyToAsk() is not { } own)
        {
            return;
        }

        if (slot is not { } one)
        {
            own.Settling = match.IsClient;
            match.RequestChest(new ChestRequest(key, ChestAct.TakeAll, 0, string.Empty, 0));
            return;
        }

        // Si chiede ciò che si vede: se per l'ospite la pila è cambiata, la risposta è un no.
        if (ChestOf(key) is not { } items || one < 0 || one >= items.Slots.Count || items.Slots[one] is not { } pile)
        {
            Answered?.Invoke(ChestErrorCodes.Changed);
            return;
        }

        own.Settling = match.IsClient;
        match.RequestChest(new ChestRequest(key, ChestAct.Take, one, pile.ItemId.Value, pile.Quantity));
    }

    public void PutInChest(string key, int slot)
    {
        if (ReadyToAsk() is not { } own)
        {
            return;
        }

        if (slot < 0 || slot >= own.Inventory.Slots.Count || own.Inventory.Slots[slot] is not { } pile)
        {
            Answered?.Invoke(InventoryErrorCodes.SlotEmpty);
            return;
        }

        own.Settling = match.IsClient;
        match.RequestChest(new ChestRequest(key, ChestAct.Put, slot, pile.ItemId.Value, pile.Quantity));
    }

    // ---------------------------------------------------------------- ospite (o da soli): decide

    /// <summary>
    /// Il peer apre una cassa, ne prende una pila o tutto, o vi mette una pila del suo zaino (SNZ-241): da vicino, ciò che c'è ancora, nei
    /// limiti dello zaino e della cassa. Aprirla la riempie se è nuova (o, nel dungeon, di una settimana passata) e gliela dice; il resto ha
    /// sempre la sua risposta, e la cassa cambiata la sanno tutti. Una richiesta illeggibile (<c>null</c>) ha lo stesso il suo no.
    /// </summary>
    public void DecideChest(int peer, ChestRequest? request)
    {
        if (match.IsDead(peer) || match.IsDown(peer) || PartyOf(peer) is not { } party)
        {
            // Da morti, da KO o senza personaggio non si apre niente, senza parole: sul client la schermata è già ferma.
            Answer(peer, null);
            return;
        }

        if (request is null || Chests is null || ChestLook(request.Key) is not { Definition: { IsChest: true } definition } look || !Reaches(peer, look, peer != match.OwnPeer))
        {
            match.LogRefusal(peer, $"{Tag} il peer {peer} non arriva alla cassa {request?.Key}");
            if (request is not { Act: ChestAct.Open })
            {
                Answer(peer, ChestErrorCodes.Unreachable);
            }

            return;
        }

        var chest = OpenedChest(request.Key, definition, look.Place);
        switch (request.Act)
        {
            case ChestAct.Open:
                if (peer != match.OwnPeer)
                {
                    match.SendChest(peer, ContentsOf(chest));
                }

                ChestChanged?.Invoke(chest.Key);
                break;
            case ChestAct.Take:
                TakeOne(party, chest, request);
                break;
            case ChestAct.TakeAll:
                TakeAll(party, chest);
                break;
            case ChestAct.Put:
                Put(party, chest, request);
                break;
        }
    }

    /// <summary>Sul client: una cassa com'è per l'ospite (SNZ-241); illeggibile o che non sta nella sua griglia, si scarta.</summary>
    public void Receive(ChestContents? contents)
    {
        if (contents is null || Chests is null)
        {
            GD.PushError($"{Tag} cassa illeggibile o senza casse: scartata");
            return;
        }

        var placed = contents.Items.Select(entry => CharacterWire.ToPile(entry.Item) is { } pile ? new PlacedPile(entry.X, entry.Y, pile) : null).ToList();
        if (placed.Any(entry => entry is null)
            || !Chests.Load(contents.Key, new GatheringId(contents.GatheringId), null, contents.Width, contents.Height, placed.OfType<PlacedPile>()))
        {
            GD.PushError($"{Tag} la cassa {contents.Key} non sta nella sua griglia: scartata");
            return;
        }

        ChestChanged?.Invoke(contents.Key);
        StoresChanged?.Invoke();
    }

    private void TakeOne(Party to, Chest chest, ChestRequest request)
    {
        var taken = Chests!.Take(chest, request.Slot, new ItemId(request.ItemId), request.Quantity, to.Inventory);
        if (!taken.IsSuccess)
        {
            match.LogRefusal(to.Peer, $"{Tag} il peer {to.Peer} non prende dalla cassa {chest.Key} ({taken.Errors[0]})");
            Answer(to.Peer, taken.Errors[0].Code);
            return;
        }

        var added = to.Member?.Ledger.Added(taken.Value);
        var notSaved = to.Member is { } member ? match.Session!.Characters!.Store([member]) : SaveOwn();
        GD.Print($"{Tag} il peer {to.Peer} prende dalla cassa {chest.Key}: {taken.Value.ItemId.Value} ×{taken.Value.Quantity}");
        AnnounceChest(chest);
        Tell(to.Peer, added, true, OwnError(to, notSaved) ?? (taken.Value.Quantity < request.Quantity ? InventoryErrorCodes.InventoryFull : null));
    }

    private void TakeAll(Party to, Chest chest)
    {
        var taken = Chests!.TakeAll(chest, to.Inventory);
        if (!taken.IsSuccess || taken.Value.Count == 0)
        {
            Answer(to.Peer, taken.IsSuccess ? null : taken.Errors[0].Code);
            return;
        }

        GD.Print($"{Tag} il peer {to.Peer} prende tutto dalla cassa {chest.Key}: {string.Join(", ", taken.Value.Select(pile => $"{pile.ItemId.Value} ×{pile.Quantity}"))}");
        AnnounceChest(chest);
        SettleTaken(to, taken.Value, chest.Items.Slots.Any(pile => pile is not null) ? InventoryErrorCodes.InventoryFull : null);
    }

    private void Put(Party from, Chest chest, ChestRequest request)
    {
        var put = Chests!.Put(from.Inventory, request.Slot, new ItemId(request.ItemId), request.Quantity, chest);
        if (!put.IsSuccess)
        {
            match.LogRefusal(from.Peer, $"{Tag} il peer {from.Peer} non mette nella cassa {chest.Key} ({put.Errors[0]})");
            Answer(from.Peer, put.Errors[0].Code);
            return;
        }

        var took = from.Member?.Ledger.Took(request.Slot, put.Value);
        var notSaved = from.Member is { } member ? match.Session!.Characters!.Store([member]) : SaveOwn();
        GD.Print($"{Tag} il peer {from.Peer} mette nella cassa {chest.Key}: {put.Value.ItemId.Value} ×{put.Value.Quantity}");
        AnnounceChest(chest);
        Tell(from.Peer, took, true, OwnError(from, notSaved) ?? (put.Value.Quantity < request.Quantity ? ChestErrorCodes.Full : null));
    }

    // La cassa com'è: piena dal suo luogo la prima volta (o a una settimana nuova del piano).
    private Chest OpenedChest(string key, GatheringDef definition, string place)
    {
        var (table, week) = ChestFillOf?.Invoke(place) ?? ([], null);
        return Chests!.Open(key, definition, week, () =>
        {
            var rolled = ChestLoot.Roll(definition, table, _chestRandom.Next);
            GD.Print($"{Tag} la cassa {key} si riempie: {string.Join(", ", rolled.Select(loot => $"{loot.Item.Value} ×{loot.Quantity}"))}");
            return LootTable.Piles(rolled, rules.MaxStackOf, Guid.NewGuid);
        });
    }

    // La cassa cambiata: a tutti i client, e alla schermata di questo PC.
    private void AnnounceChest(Chest chest)
    {
        if (match.IsHost && match.Session is { } session)
        {
            var contents = ContentsOf(chest);
            foreach (var peer in session.PeersInWorld)
            {
                match.SendChest(peer, contents);
            }
        }

        ChestChanged?.Invoke(chest.Key);
        // SNZ-254: la grande cassa conta per fucina e laboratorio, che si rinfrescano coi depositi.
        StoresChanged?.Invoke();
    }

    private GatheringLook? ChestLook(string key) => Board?.Looks.GetValueOrDefault(key) is { Definition.IsChest: true } look && look.IsInsideTree() ? look : null;

    // Dal centro del corpo al centro della cassa, come l'invito; a chi è lontano dall'ospite si concede un po' di più.
    private bool Reaches(int peer, GatheringLook look, bool remote) =>
        match.PositionOf(peer) is { } at
        && GatheringSpots.CanReach(ToCore(at + (Vector3.Up * InteractionSpot.CenterHeight)), ToCore(look.GlobalPosition + (Vector3.Up * InteractionSpot.CenterHeight)),
            ChestReach.Reach + (remote ? ChestReach.RemoteTolerance : 0f));

    private static ChestContents ContentsOf(Chest chest) =>
        new(chest.Key, chest.Definition.Value, chest.Items.Width, chest.Items.Height, [.. chest.Items.Placed.Select(placed => new NetPlacedItem(placed.X, placed.Y, CharacterWire.ToNet(placed.Pile)))]);
}
