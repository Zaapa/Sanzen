using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Crafting;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Save;
using Sanzen.Gameplay;
using CoreError = Sanzen.Core.Common.Error;
using CoreVector3 = System.Numerics.Vector3;

namespace Sanzen.Net;

/// <summary>
/// Gli oggetti che passano di mano nella partita (RF-13, ARCHITETTURA §6.5): lasciare a terra, raccogliere, dare
/// a un compagno, e spostare una pila nella griglia del proprio inventario (SNZ-198). Decide l'ospite, con le regole di <see cref="ItemRules"/> sull'inventario che lui tiene di
/// ogni membro; da soli decide questo PC, con lo stesso codice. Una decisione è tutta in un colpo: toglie di
/// qua, mette di là, salva una volta sola, e solo dopo lo dice ai client; un salvataggio, un'uscita o una
/// caduta cadono prima o dopo, mai nel mezzo.
/// <para>Sul client una richiesta non cambia niente: l'oggetto resta dov'è e l'inventario sta fermo
/// (<see cref="CarriedItems.Settling"/>) finché l'ospite risponde; poi il client applica il cambio numerato
/// (<see cref="InventoryInbox"/>) e lo conferma col rapporto sul personaggio. Un rapporto partito prima, l'ospite
/// lo rimette in pari con <see cref="InventoryLedger"/>.</para>
/// Nessuna RPC: le manda <see cref="MatchSync"/>.
/// </summary>
/// <param name="match">La partita: chi c'è, dove, e le entità a terra.</param>
/// <param name="rules">Le regole dei posti, delle pile e delle distanze.</param>
/// <param name="carried">Ciò che ha addosso il personaggio di questo PC; <c>null</c> senza personaggio.</param>
/// <param name="save">Salva la partita (sul client: manda il rapporto all'ospite).</param>
public sealed class MatchItems(MatchSync match, ItemRules rules, Func<CarriedItems?> carried, Func<Result<Campaign>> save) : IItemExchange, IRecipeWork, ICompanionLocator
{
    private const string Tag = "[Sanzen] oggetti:";

    private readonly InventoryInbox _inbox = new(rules);

    public event Action<string?>? Answered;

    public event Action? InventoryChanged;

    /// <summary>Sul client: fin dove ha applicato i cambi dell'ospite, da dire in ogni rapporto.</summary>
    public int Applied => _inbox.Applied;

    /// <summary>Sul client: ciò che non gli è entrato, da dire in ogni rapporto.</summary>
    public IReadOnlyList<NetSpill> Spilled => [.. _inbox.Spilled.Select(spill => new NetSpill(spill.Number, spill.Quantity))];

    /// <summary>Se questo PC ha un personaggio che può ricevere.</summary>
    public bool HasCharacter => carried() is not null;

    /// <summary>La lavorazione delle ricette (SNZ-27); senza, nessuna ricetta si lavora.</summary>
    public CraftingRules? Crafting { get; set; }

    // ---------------------------------------------------------------- chi c'è intorno

    public CompanionsAround Around()
    {
        if (match.PositionOf(match.OwnPeer) is not { } own)
        {
            return CompanionsAround.None;
        }

        var companions = new List<Companion>();
        foreach (var present in match.Present.Where(present => present.Peer != match.OwnPeer))
        {
            if (match.PositionOf(present.Peer) is { } position)
            {
                companions.Add(new Companion(present.CharacterId, present.Name, ToCore(position)));
            }
        }

        return new CompanionsAround(ToCore(own), companions);
    }

    public IReadOnlyList<GroundPile> GroundInReach() => match.PositionOf(match.OwnPeer) is not { } own || carried() is { OwnerIsDead: true }
        ? []
        : [.. match.Entities
            .Where(entity => entity.Value is GroundItem { Pile: not null } item && rules.CanPickUp(ToCore(own), ToCore(item.Position)))
            .OrderBy(entity => entity.Key)
            .Select(entity => new GroundPile(entity.Key, ((GroundItem)entity.Value).Pile!))];

    // ---------------------------------------------------------------- richieste del giocatore di questo PC

    public void Drop(int slot) => Offer(slot, null);

    public void Give(int slot, Guid characterId) => Offer(slot, characterId);

    public void PickUp(int id)
    {
        if (ReadyToAsk() is { } own)
        {
            own.Settling = match.IsClient;
            match.RequestPickup(id);
        }
    }

    /// <summary>
    /// Chiede di spostare la pila del posto <paramref name="slot"/> al posto <paramref name="to"/> della griglia (SNZ-198), per intero
    /// o <paramref name="quantity"/> oggetti; decide l'ospite, e dove non entra la risposta è un no.
    /// </summary>
    public void Arrange(int slot, int to, int? quantity = null)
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
        match.RequestArrange(new ItemArrange(slot, pile.ItemId.Value, quantity ?? pile.Quantity, to));
    }

    /// <summary>
    /// Chiede di lavorare la ricetta <paramref name="recipe"/> coi materiali dell'inventario (SNZ-27). Decide chi tiene gli inventari: da
    /// soli e sull'ospite questo PC, subito; un client manda la richiesta (<see cref="CraftRequest"/>) e il suo inventario sta fermo fino
    /// alla risposta.
    /// </summary>
    public void Craft(RecipeId recipe)
    {
        if (ReadyToAsk() is not { } own)
        {
            return;
        }

        own.Settling = match.IsClient;
        match.RequestCraft(new CraftRequest(recipe.Value));
    }

    private void Offer(int slot, Guid? to)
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
        match.RequestOffer(new ItemOffer(slot, pile.ItemId.Value, pile.Quantity, to));
    }

    /// <summary>Ciò che ha addosso il personaggio di questo PC, se può chiedere adesso; se no lo dice a schermo.</summary>
    private CarriedItems? ReadyToAsk()
    {
        if (carried() is not { } own)
        {
            return null;
        }

        var why = own.HeldBecause ?? (match.IsClient && !match.HostInWorld ? InventoryErrorCodes.HostNotInWorld : null);
        if (why is null)
        {
            return own;
        }

        Answered?.Invoke(why);
        return null;
    }

    // ---------------------------------------------------------------- ospite (o da soli): decide

    /// <summary>Il peer cede una pila a terra o a un compagno; una richiesta illeggibile (<c>null</c>) ha lo stesso il suo no.</summary>
    public void DecideOffer(int peer, ItemOffer? offer)
    {
        if (match.IsDead(peer))
        {
            // Da morti non si cede niente, senza parole: sul client la schermata è già ferma.
            Answer(peer, null);
            return;
        }

        var from = PartyOf(peer);
        var at = match.PositionOf(peer);
        if (offer is null || from is null || at is null
            || offer.Slot < 0 || offer.Slot >= from.Inventory.Slots.Count
            || from.Inventory.Slots[offer.Slot] is not { } pile || pile.ItemId.Value != offer.ItemId)
        {
            Answer(peer, InventoryErrorCodes.SlotEmpty);
        }
        else if (offer.To is { } receiver)
        {
            Give(from, at.Value, offer, pile, receiver);
        }
        else
        {
            Drop(from, at.Value, offer, pile);
        }
    }

    /// <summary>
    /// Il peer sposta una pila nella griglia del suo inventario (SNZ-198), con <see cref="ItemRules.Arrange"/>: dove non entra, o su
    /// celle occupate, la risposta è un no e niente cambia. Una richiesta illeggibile (<c>null</c>) ha lo stesso il suo no.
    /// </summary>
    public void DecideArrange(int peer, ItemArrange? arrange)
    {
        if (match.IsDead(peer))
        {
            Answer(peer, null);
            return;
        }

        var from = PartyOf(peer);
        if (arrange is null || from is null || arrange.Slot < 0 || arrange.Slot >= from.Inventory.Slots.Count
            || from.Inventory.Slots[arrange.Slot] is not { } pile || pile.ItemId.Value != arrange.ItemId)
        {
            Answer(peer, InventoryErrorCodes.SlotEmpty);
            return;
        }

        var moved = rules.Arrange(from.Inventory, arrange.Slot, arrange.Quantity, arrange.To);
        if (!moved.IsSuccess)
        {
            match.LogRefusal(peer, $"{Tag} il peer {peer} non sposta {arrange.ItemId} dal posto {arrange.Slot} al {arrange.To} ({moved.Errors[0]})");
            Answer(peer, moved.Errors[0].Code);
            return;
        }

        GD.Print($"{Tag} il peer {peer} sposta {pile.ItemId.Value} ×{moved.Value} dal posto {arrange.Slot} al {arrange.To}");
        var change = from.Member?.Ledger.Moved(arrange.Slot, arrange.To, pile with { Quantity = moved.Value });
        var notSaved = from.Member is { } member ? match.Session!.Characters!.Store([member]) : SaveOwn();
        Tell(peer, change, true, OwnError(from, notSaved));
    }

    private void Drop(Party from, Vector3 at, ItemOffer offer, ItemPile pile)
    {
        var ground = new LooseItems();
        var dropped = rules.Drop(from.Inventory, offer.Slot, offer.Quantity, ground);
        if (!dropped.IsSuccess)
        {
            Answer(from.Peer, dropped.Errors[0].Code);
            return;
        }

        foreach (var fallen in ground.Piles)
        {
            PlaceOnGround(fallen, at);
        }

        GD.Print($"{Tag} il peer {from.Peer} lascia a terra {pile.ItemId.Value} ×{dropped.Value}");
        Settle(from, null, offer.Slot, pile with { Quantity = dropped.Value }, null);
    }

    private void Give(Party from, Vector3 at, ItemOffer offer, ItemPile pile, Guid receiver)
    {
        // Il compagno può essere uscito mentre la richiesta viaggiava; a sé stessi non si dà.
        var present = match.Present.FirstOrDefault(present => present.CharacterId == receiver && present.Peer != from.Peer);
        if (present is null || PartyOf(present.Peer) is not { } to || match.PositionOf(present.Peer) is not { } there)
        {
            Answer(from.Peer, InventoryErrorCodes.CompanionGone);
            return;
        }

        var given = rules.Give(from.Inventory, offer.Slot, offer.Quantity, to.Inventory, ToCore(at), ToCore(there));
        if (!given.IsSuccess)
        {
            var code = given.Errors[0].Code;
            Answer(from.Peer, code == InventoryErrorCodes.InventoryFull ? InventoryErrorCodes.CompanionFull : code);
            return;
        }

        GD.Print($"{Tag} il peer {from.Peer} dà {pile.ItemId.Value} ×{given.Value} al peer {to.Peer}");
        Settle(from, to, offer.Slot, pile with { Quantity = given.Value }, given.Value < offer.Quantity ? InventoryErrorCodes.CompanionFull : null);
    }

    /// <summary>Il peer raccoglie l'oggetto a terra <paramref name="id"/>: ciò che non gli entra resta a terra, per tutti.</summary>
    public void DecidePickUp(int peer, int id, GroundItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (PartyOf(peer) is not { } to || match.PositionOf(peer) is not { } at || item.Pile is not { } pile)
        {
            Answer(peer, null);
            return;
        }

        var ground = new LooseItems();
        ground.Set(0, pile);
        var place = item.Position;
        var picked = rules.PickUp(ground, 0, pile.Quantity, to.Inventory, ToCore(at), ToCore(place));
        if (!picked.IsSuccess)
        {
            match.LogRefusal(peer, $"{Tag} il peer {peer} non raccoglie {id} ({picked.Errors[0]})");
            Answer(peer, picked.Errors[0].Code);
            return;
        }

        match.TakeEntity(id, peer);
        foreach (var rest in ground.Piles)
        {
            PlaceOnGround(rest, place);
        }

        Settle(null, to, null, pile with { Quantity = picked.Value }, picked.Value < pile.Quantity ? InventoryErrorCodes.InventoryFull : null);
    }

    /// <summary>
    /// Il peer beve la prima pozione del suo inventario, con le regole di <see cref="Potions"/>: cura e pozione tolta nello
    /// stesso passo e un salvataggio solo, poi lo sa il client. <paramref name="drinker"/> è il suo combattente, se combatte.
    /// </summary>
    public void DecideDrink(int peer, Combatant? drinker, Potions potions)
    {
        ArgumentNullException.ThrowIfNull(potions);
        if (drinker is null || PartyOf(peer) is not { } from)
        {
            Answer(peer, null);
            return;
        }

        var slot = potions.FirstSlot(from.Inventory);
        var pile = slot < 0 ? null : from.Inventory.Slots[slot];
        var drunk = potions.Drink(drinker, from.Inventory);
        if (pile is null || !drunk.IsSuccess)
        {
            match.LogRefusal(peer, $"{Tag} il peer {peer} non beve ({string.Join("; ", drunk.Errors)})");
            Answer(peer, null);
            return;
        }

        GD.Print($"{Tag} il peer {peer} beve {pile.ItemId.Value}: vita {drinker.Health.Current}/{drinker.Health.Max}");
        Settle(from, null, slot, pile with { Quantity = 1 }, null);
    }

    /// <summary>
    /// Il peer chiede di lavorare una ricetta (SNZ-27): il job è quello che il suo personaggio ha nella partita, letto qui e non dalla
    /// richiesta. Una richiesta illeggibile (<c>null</c>) ha lo stesso il suo no.
    /// </summary>
    public void DecideCraft(int peer, CraftRequest? request)
    {
        var job = peer == match.OwnPeer ? carried()?.Job
            : match.Session?.JoinedPlayers.FirstOrDefault(seat => seat.PeerId == peer) is { } seat ? match.Session.Characters?.CharacterOf(seat.MemberId)?.Job
            : null;
        if (request is null || job is not { } known)
        {
            Answer(peer, request is null ? CraftingErrorCodes.UnknownRecipe : IRecipeWork.Unavailable);
            return;
        }

        DecideCraft(peer, new RecipeId(request.RecipeId), known);
    }

    /// <summary>
    /// Il peer, che ha il job <paramref name="job"/>, lavora la ricetta <paramref name="recipe"/> con <see cref="CraftingRules"/> sul suo
    /// inventario (SNZ-27): i materiali si tolgono e il prodotto entra nello stesso passo, e ciò che non entra va a terra accanto a lui;
    /// poi si salva una volta sola, e solo dopo lo sa chi ha chiesto: i cambi uno per uno, nell'ordine, e per ultima la risposta. Un
    /// no (job, materiali, morto) non cambia niente, e ha sempre il suo codice: la riuscita è <see cref="IRecipeWork.Crafted"/>.
    /// </summary>
    public void DecideCraft(int peer, RecipeId recipe, JobId job)
    {
        if (match.IsDead(peer))
        {
            Answer(peer, InventoryErrorCodes.Dead);
            return;
        }

        if (Crafting is null || PartyOf(peer) is not { } from || match.PositionOf(peer) is not { } at)
        {
            Answer(peer, IRecipeWork.Unavailable);
            return;
        }

        var crafted = Crafting.Craft(recipe, job, from.Inventory, from.Inventory);
        if (!crafted.IsSuccess)
        {
            match.LogRefusal(peer, $"{Tag} il peer {peer} non lavora {recipe.Value} ({crafted.Errors[0]})");
            Answer(peer, crafted.Errors[0].Code);
            return;
        }

        var made = crafted.Value;
        if (made.Left is { } left)
        {
            PlaceOnGround(left, at);
        }

        var changes = new List<InventoryChange>();
        if (from.Member is { } member)
        {
            changes.AddRange(made.Taken.Select(taken => member.Ledger.Took(taken.Slot, taken.Pile)));
            if (made.Delivered is { } delivered)
            {
                changes.Add(member.Ledger.Added(delivered));
            }
        }

        var notSaved = from.Member is { } changed ? match.Session!.Characters!.Store([changed]) : SaveOwn();
        GD.Print($"{Tag} il peer {peer} lavora {recipe.Value}: {made.Delivered?.Quantity ?? 0} nell'inventario, {made.Left?.Quantity ?? 0} a terra");
        foreach (var change in changes)
        {
            Tell(peer, change, false, null);
        }

        Tell(peer, null, true, OwnError(from, notSaved) ?? (made.Left is null ? IRecipeWork.Crafted : IRecipeWork.CraftedOnGround));
    }

    /// <summary>Una pila che a un membro non è entrata (<see cref="InventoryLedger"/>): a terra accanto a lui, non persa.</summary>
    public void Spill(int peer, ItemPile pile)
    {
        ArgumentNullException.ThrowIfNull(pile);
        if (match.PositionOf(peer) is { } at)
        {
            PlaceOnGround(pile, at);
            GD.Print($"{Tag} al peer {peer} non entra {pile.ItemId.Value} ×{pile.Quantity}: è a terra");
        }
    }

    /// <summary>Chi ha chiesto riceve la risposta con questo codice (o senza parole), e niente cambia.</summary>
    public void Answer(int peer, string? code) => Tell(peer, null, true, code);

    /// <summary>
    /// Lo spostamento è fatto negli inventari dell'ospite: si salvano insieme, poi ognuno sa il suo cambio. Chi
    /// ha chiesto è <paramref name="from"/>, o <paramref name="to"/> se la pila viene da terra.
    /// </summary>
    private void Settle(Party? from, Party? to, int? takenFrom, ItemPile moved, string? code)
    {
        var members = new[] { from, to }.OfType<Party>().Select(party => party.Member).OfType<MemberInventory>().ToList();
        var taken = from?.Member?.Ledger.Took(takenFrom!.Value, moved);
        var added = to?.Member?.Ledger.Added(moved);
        var notSaved = members.Count > 0 ? match.Session!.Characters!.Store(members) : SaveOwn();
        if (from is not null)
        {
            Tell(from.Peer, taken, true, code ?? OwnError(from, notSaved));
        }

        if (to is not null)
        {
            Tell(to.Peer, added, from is null, from is null ? code ?? OwnError(to, notSaved) : null);
        }
    }

    private string? SaveOwn() => save() is { IsSuccess: false } failed ? failed.Errors[0].Code : null;

    /// <summary>Che la partita non si è salvata lo sa chi la salva: il personaggio di questo PC.</summary>
    private static string? OwnError(Party party, string? notSaved) => party.Member is null ? notSaved : null;

    private void Tell(int peer, InventoryChange? change, bool answer, string? code)
    {
        if (peer != match.OwnPeer)
        {
            match.SendUpdate(peer, new InventoryUpdate(change?.Number ?? 0, change?.TakenFrom, change is null ? null : CharacterWire.ToNet(change.Pile), answer, code, change?.PutAt));
            return;
        }

        InventoryChanged?.Invoke();
        if (answer)
        {
            Answered?.Invoke(code);
        }
    }

    private void PlaceOnGround(ItemPile pile, Vector3 at) => match.SpawnEntity(GroundItem.Kind, match.FloorUnder(at), 0f, true, CharacterWire.PileToText(pile));

    private Party? PartyOf(int peer)
    {
        if (peer == match.OwnPeer)
        {
            return carried() is { } own ? new Party(peer, own.Inventory, null) : null;
        }

        return match.Session is { } session && session.IsInWorld(peer)
            && session.JoinedPlayers.FirstOrDefault(seat => seat.PeerId == peer) is { } seat
            && session.Characters?.InventoryOf(seat) is { } member
                ? new Party(peer, member.Inventory, member)
                : null;
    }

    // ---------------------------------------------------------------- client: applica

    /// <summary>Un cambio deciso dall'ospite, o la sua risposta: si applica così com'è e lo si conferma col rapporto.</summary>
    public void Receive(InventoryUpdate? update)
    {
        if (update is null || carried() is not { } own)
        {
            GD.PushError($"{Tag} cambio dell'inventario illeggibile o senza personaggio: scartato");
            return;
        }

        if (update.Item is not null)
        {
            var applied = CharacterWire.ToPile(update.Item) is { } pile
                ? _inbox.Apply(new InventoryChange(update.Number, update.TakenFrom, pile, update.PutAt), own.Inventory)
                : Result<int>.Failure([new CoreError(InventoryErrorCodes.ReportMismatch, $"cambio {update.Number} senza pila")]);
            if (!applied.IsSuccess)
            {
                // L'ospite ha lo stato vero e scarta i rapporti che non tornano: niente si duplica.
                GD.PushError($"{Tag} cambio {update.Number} non applicato: {applied.Errors[0]}");
            }
        }

        own.Settling &= !update.Answer;
        if (update.Item is not null)
        {
            save();
        }

        InventoryChanged?.Invoke();
        if (update.Answer)
        {
            Answered?.Invoke(update.Code);
        }
    }

    private static CoreVector3 ToCore(Vector3 vector) => new(vector.X, vector.Y, vector.Z);

    /// <summary>Chi cede o riceve, dalla parte di chi decide; senza <see cref="Member"/> è il personaggio di questo PC.</summary>
    private sealed record Party(int Peer, IItemContainer Inventory, MemberInventory? Member);
}
