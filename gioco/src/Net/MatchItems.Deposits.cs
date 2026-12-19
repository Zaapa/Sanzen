using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Rules.World;
using Sanzen.Gameplay.Gathering;

namespace Sanzen.Net;

/// <summary>
/// La grande cassa del gruppo (SNZ-254, ARCHITETTURA §7.5 «La grande cassa»): una cassa della raccolta la cui voce ha un <c>deposit</c>, che si
/// apre come le altre (<see cref="DecideChest"/>). Decide l'ospite, o da soli questo PC: chi arriva nel luogo della cassa da un altro luogo
/// (<see cref="ChestArrivals"/>) vi lascia da solo le cose comuni del suo zaino (<see cref="ChestDeposits"/>), e lo sa con un avviso
/// (<see cref="DepositNotice"/>); i cambi del suo zaino gli arrivano come gli altri, e la cassa com'è a tutti. Fucina e laboratorio contano e
/// consumano anche i materiali della cassa del luogo (<see cref="Reserve"/>).
/// </summary>
public sealed partial class MatchItems
{
    // Ogni quanti passi della fisica chi decide guarda dove sono i giocatori: un arrivo si sa entro un quarto di secondo.
    internal const int ArrivalTicks = 15;

    private readonly ChestArrivals _arrivals = new();
    private int _arrivalTick;

    /// <summary>Le regole del deposito nella grande cassa; senza, nessuno lascia niente arrivando.</summary>
    public ChestDeposits? Deposits { get; set; }

    /// <summary>Su questo PC: arrivato nel luogo della grande cassa, che cosa vi è andato da solo e che cosa non vi è entrato.</summary>
    public event Action<DepositNotice>? Deposited;

    /// <summary>
    /// La grande cassa del luogo in cui è il personaggio di questo PC, come la vede questo PC (sul client come l'ha detta l'ospite): i suoi
    /// materiali contano per fucina e laboratorio. <c>null</c> se lì non c'è, o non si è ancora aperta.
    /// </summary>
    public IItemContainer? Reserve => match.PositionOf(match.OwnPeer) is { } at ? ReserveAt(at) : null;

    /// <summary>
    /// Su chi decide, a ogni passo della fisica: chi è arrivato nel luogo di una grande cassa da un altro luogo vi lascia le cose comuni. La
    /// prima volta che si vede un giocatore (chi entra in partita) non è un arrivo; nemmeno da morti.
    /// </summary>
    public void StepArrivals()
    {
        if (Deposits is null || Chests is null || Board is null || ++_arrivalTick < ArrivalTicks)
        {
            return;
        }

        _arrivalTick = 0;
        Arrive(match.OwnPeer);
        if (match.IsHost && match.Session is { } session)
        {
            foreach (var peer in session.PeersInWorld)
            {
                if (peer != match.OwnPeer)
                {
                    Arrive(peer);
                }
            }
        }
    }

    /// <summary>Su chi decide: il peer è uscito, e se rientra la prima volta non è un arrivo.</summary>
    public void ForgetArrival(int peer) => _arrivals.Forget(peer);

    /// <summary>Sull'ospite: le grandi casse com'è adesso, al client <paramref name="peer"/> appena entrato, perché fucina e laboratorio le contino.</summary>
    public void WelcomeChests(int peer)
    {
        if (Chests is null || Board is null)
        {
            return;
        }

        foreach (var chest in Chests.All)
        {
            if (Board.Looks.GetValueOrDefault(chest.Key) is { Definition.Deposit: not null })
            {
                match.SendChest(peer, ContentsOf(chest));
            }
        }
    }

    /// <summary>Sul client: l'avviso dell'ospite su ciò che è andato nella grande cassa; illeggibile, si scarta.</summary>
    public void Receive(DepositNotice? notice)
    {
        if (notice is null)
        {
            GD.PushError($"{Tag} avviso della grande cassa illeggibile: scartato");
            return;
        }

        Deposited?.Invoke(notice);
    }

    // La grande cassa del luogo in cui sta il punto, se c'è e si è già aperta.
    private CharacterInventory? ReserveAt(Vector3 at) => GroupChestAt(at) is { } look ? Chests?.Of(look.Key)?.Items : null;

    private void Arrive(int peer)
    {
        if (match.PositionOf(peer) is not { } at || PartyOf(peer) is not { } party)
        {
            return;
        }

        var look = GroupChestAt(at);
        if (!_arrivals.Arrives(peer, look?.Key) || look is not { Definition: { Deposit: { } rule } definition } || match.IsDead(peer))
        {
            return;
        }

        Deposit(party, OpenedChest(look.Key, definition, look.Place), rule);
    }

    // Lo zaino lascia nella cassa le cose comuni: tolte e messe nello stesso passo, un salvataggio solo, poi a chi è arrivato i cambi e
    // l'avviso, e a tutti la cassa.
    private void Deposit(Party party, Chest chest, ChestDepositDef rule)
    {
        var done = Deposits!.Put(party.Inventory, chest, rule);
        if (done.IsEmpty)
        {
            return;
        }

        var changes = party.Member is { } member ? done.Taken.Select(taken => member.Ledger.Took(taken.Slot, taken.Pile)).ToList() : [];
        if (done.Taken.Count > 0)
        {
            var notSaved = party.Member is { } changed ? match.Session!.Characters!.Store([changed]) : SaveOwn();
            if (notSaved is not null)
            {
                GD.Print($"{Tag} la grande cassa {chest.Key}: la partita non si è salvata ({notSaved})");
            }

            AnnounceChest(chest);
        }

        GD.Print($"{Tag} il peer {party.Peer} arriva dalla grande cassa {chest.Key}: vi lascia {Describe(done.Deposited)}"
            + (done.Left.Count > 0 ? $"; non entrano {Describe(done.Left)}" : string.Empty));
        foreach (var change in changes)
        {
            Tell(party.Peer, change, false, null);
        }

        var notice = new DepositNotice(chest.Key, [.. done.Deposited.Select(ToNet)], [.. done.Left.Select(ToNet)]);
        if (party.Peer == match.OwnPeer)
        {
            InventoryChanged?.Invoke();
            Deposited?.Invoke(notice);
        }
        else
        {
            match.SendDeposit(party.Peer, notice);
        }
    }

    // La grande cassa (una cassa con deposit) del luogo costruito che contiene il punto, se c'è.
    private GatheringLook? GroupChestAt(Vector3 at)
    {
        if (Board is null)
        {
            return null;
        }

        foreach (var look in Board.Looks.Values)
        {
            if (look is { Definition: { IsChest: true, Deposit: not null }, Level: { } level } && look.IsInsideTree() && Contains(level, at))
            {
                return look;
            }
        }

        return null;
    }

    private static bool Contains(Sanzen.World.LevelPlace level, Vector3 at)
    {
        var local = level.ToLocal(at);
        var size = level.Plan.Level;
        return local.X >= 0f && local.X <= size.Width && local.Z >= 0f && local.Z <= size.Depth;
    }

    private static NetItemCount ToNet(ItemCount count) => new(count.ItemId.Value, count.Quantity);

    private static string Describe(IEnumerable<ItemCount> counts) => string.Join(", ", counts.Select(count => $"{count.ItemId.Value} ×{count.Quantity}"));
}
