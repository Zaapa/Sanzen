using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Building;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Crafting;
using Sanzen.Core.Rules.Death;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Save;
using Sanzen.Gameplay;
using CoreError = Sanzen.Core.Common.Error;
using CoreVector3 = System.Numerics.Vector3;

namespace Sanzen.Net;

/// <summary>
/// Gli oggetti che passano di mano nella partita (RF-13, ARCHITETTURA §6.5): lasciare a terra, raccogliere, dare
/// a un compagno, spostare una pila nella griglia del proprio inventario (SNZ-198), prendere dal corpo di chi è morto (SNZ-43, con <see cref="CorpseLoot"/> e i corpi di <see cref="MatchDeaths"/>). Decide l'ospite, con le regole di <see cref="ItemRules"/> sull'inventario che lui tiene di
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
public sealed partial class MatchItems(MatchSync match, ItemRules rules, Func<CarriedItems?> carried, Func<Result<Campaign>> save) : IItemExchange, IChestExchange, IRecipeWork, IStructureBuild, ICompanionLocator
{
    private const string Tag = "[Sanzen] oggetti:";

    /// <summary>Il codice del no di <see cref="DecideGift"/> a chi non ha un personaggio che riceve.</summary>
    public const string NoCharacterCode = "console.no_character";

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

    /// <summary>
    /// I depositi delle strutture (SNZ-216): su chi decide quelli veri, dove va il prodotto e che si salvano con la partita; sul client
    /// come li dice l'ospite (<see cref="Receive(StoreContents?)"/>). Senza, nessuna ricetta si lavora.
    /// </summary>
    public StructureStores? Stores { get; set; }

    public event Action? StoresChanged;

    /// <summary>La costruzione sui lotti (SNZ-26); senza, non si costruisce niente.</summary>
    public BuildingRules? Building { get; set; }

    /// <summary>Le strutture del campo base e i suoi lotti (SNZ-26); senza, non si costruisce niente.</summary>
    public MatchBaseCamp? BaseCamp { get; set; }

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

    /// <summary>Se il personaggio di questo PC è KO (SNZ-203): da KO non si vede niente da raccogliere né da frugare. Senza, mai.</summary>
    public Func<bool>? OwnIsDown { get; set; }

    public IReadOnlyList<GroundPile> GroundInReach() => match.PositionOf(match.OwnPeer) is not { } own || carried() is { OwnerIsDead: true } || OwnIsDown?.Invoke() == true
        ? []
        : [.. match.Entities
            .Where(entity => entity.Value is GroundItem { Pile: not null } item && rules.CanPickUp(ToCore(own), ToCore(item.Position)))
            .OrderBy(entity => entity.Key)
            .Select(entity => new GroundPile(entity.Key, ((GroundItem)entity.Value).Pile!))];

    public IReadOnlyList<CorpseInReach> CorpsesInReach() => match.PositionOf(match.OwnPeer) is not { } own || carried() is null or { OwnerIsDead: true } || OwnIsDown?.Invoke() == true
        ? []
        : [.. match.Entities
            .Where(entity => entity.Value is Corpse corpse && corpse.IsInsideTree() && corpse.Look.Items.Count > 0 && rules.CanPickUp(ToCore(own), ToCore(corpse.GlobalPosition)))
            .OrderBy(entity => entity.Key)
            .Select(entity => (entity.Key, Corpse: (Corpse)entity.Value))
            .Select(entity => new CorpseInReach(entity.Key, entity.Corpse.DeadName, entity.Corpse.Items, entity.Corpse.IsEnemy, entity.Corpse.Look.CorpseId))];

    /// <summary>
    /// Le pile a terra e i corpi con qualcosa che il personaggio di questo PC può prendere adesso, gli stessi di <see cref="GroundInReach"/>
    /// e <see cref="CorpsesInReach"/>, in <paramref name="into"/>, svuotata: per l'invito di <c>interact</c> (SNZ-43), a ogni fotogramma e
    /// senza allocare.
    /// </summary>
    public void InReach(List<(int Id, Node3D Entity)> into)
    {
        ArgumentNullException.ThrowIfNull(into);
        into.Clear();
        if (match.PositionOf(match.OwnPeer) is not { } own || carried() is null or { OwnerIsDead: true } || OwnIsDown?.Invoke() == true)
        {
            return;
        }

        foreach (var (id, entity) in match.EntityTable)
        {
            var reachable = entity switch
            {
                GroundItem { Pile: not null } item => rules.CanPickUp(ToCore(own), ToCore(item.Position)),
                Corpse corpse => corpse.IsInsideTree() && corpse.Look.Items.Count > 0 && rules.CanPickUp(ToCore(own), ToCore(corpse.GlobalPosition)),
                _ => false,
            };
            if (reachable)
            {
                into.Add((id, entity));
            }
        }
    }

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

    /// <summary>
    /// Chiede di mettere nello zaino la pila del posto <paramref name="slot"/> del deposito di <paramref name="structure"/> (SNZ-216), com'è
    /// a schermo; decide l'ospite, e se intanto la pila è cambiata la risposta è un no.
    /// </summary>
    public void TakeFromStore(StructureId structure, int slot)
    {
        if (ReadyToAsk() is not { } own)
        {
            return;
        }

        if (Stores?.Of(structure) is not { } store || slot < 0 || slot >= store.Slots.Count || store.Slots[slot] is not { } pile)
        {
            Answered?.Invoke(CraftingErrorCodes.StoreChanged);
            return;
        }

        own.Settling = match.IsClient;
        match.RequestStoreTake(new StoreTake(structure.Value, slot, pile.ItemId.Value, pile.Quantity));
    }

    /// <summary>
    /// Chiede di costruire <paramref name="structure"/> sul lotto <paramref name="plotId"/> col costo dell'inventario (SNZ-26). Decide chi
    /// tiene gli inventari: da soli e sull'ospite questo PC, subito; un client manda la richiesta (<see cref="BuildRequest"/>) e il suo
    /// inventario sta fermo fino alla risposta.
    /// </summary>
    public void Build(string plotId, StructureId structure)
    {
        if (ReadyToAsk() is not { } own)
        {
            return;
        }

        own.Settling = match.IsClient;
        match.RequestBuild(new BuildRequest(plotId, structure.Value));
    }

    public void TakeFromCorpse(int id, int? slot)
    {
        if (ReadyToAsk() is not { } own)
        {
            return;
        }

        // Si chiede ciò che si vede: se l'ospite ha già un corpo diverso, la richiesta non passa.
        var items = match.Entities.GetValueOrDefault(id) is Corpse corpse ? corpse.Items : [];
        if (slot is { } one && (one < 0 || one >= items.Count))
        {
            Answered?.Invoke(CorpseErrorCodes.Changed);
            return;
        }

        own.Settling = match.IsClient;
        match.RequestCorpseTake(slot is { } seen
            ? new CorpseTake(id, seen, items[seen].ItemId.Value, items[seen].Quantity, false)
            : new CorpseTake(id, 0, string.Empty, 0, true));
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
    /// Il peer riceve dal mondo le pile <paramref name="piles"/> (SNZ-34: la risorsa di un nodo raccolto): entrano nel suo inventario come
    /// una raccolta da terra, e ciò che non entra resta a terra in <paramref name="place"/>, per tutti, come le altre pile. Senza un
    /// personaggio che riceve, tutto resta a terra.
    /// </summary>
    public void DecideGift(int peer, IReadOnlyList<ItemPile> piles, Vector3 place)
    {
        ArgumentNullException.ThrowIfNull(piles);
        var to = PartyOf(peer);
        foreach (var pile in piles)
        {
            if (to is null)
            {
                PlaceOnGround(pile, place);
                continue;
            }

            var ground = new LooseItems();
            ground.Set(0, pile);
            var taken = rules.PickUp(ground, 0, pile.Quantity, to.Inventory);
            foreach (var rest in ground.Piles)
            {
                PlaceOnGround(rest, place);
            }

            if (!taken.IsSuccess)
            {
                GD.Print($"{Tag} al peer {peer} non entra {pile.ItemId.Value} ×{pile.Quantity}: è a terra");
                Answer(peer, taken.Errors[0].Code);
                continue;
            }

            GD.Print($"{Tag} il peer {peer} raccoglie {pile.ItemId.Value} ×{taken.Value}");
            Settle(null, to, null, pile with { Quantity = taken.Value }, taken.Value < pile.Quantity ? InventoryErrorCodes.InventoryFull : null);
        }
    }

    /// <summary>
    /// Il peer prende dal corpo una pila, o tutto (SNZ-43), con le regole di <see cref="CorpseLoot"/>: da vicino, ciò che il corpo porta
    /// ancora, nei limiti del suo inventario, e il proprio corpo solo se il suo luogo è aperto. Tolto dal corpo e messo nell'inventario nello
    /// stesso passo, e un salvataggio solo; poi lo sa il client, una pila alla volta. Una richiesta illeggibile (<c>null</c>) ha il suo no.
    /// </summary>
    public void DecideCorpseTake(int peer, CorpseTake? take)
    {
        if (match.IsDead(peer) || match.IsDown(peer) || PartyOf(peer) is not { } to || match.PositionOf(peer) is not { } at || match.Deaths is not { } deaths
            || deaths.CharacterOf(peer) is not { } looterId)
        {
            // Da morti, da KO (SNZ-203) o senza personaggio, non si prende niente, senza parole: sul client la schermata è già ferma.
            Answer(peer, null);
            return;
        }

        if (take is null || deaths.Find(take.EntityId) is not { } found || (!take.All && string.IsNullOrEmpty(take.ItemId)))
        {
            match.LogRefusal(peer, $"{Tag} il peer {peer} non prende dal corpo {take?.EntityId}: non c'è più");
            Answer(peer, CorpseErrorCodes.Changed);
            return;
        }

        var corpse = new LootableCorpse(found.Corpse.CharacterId, ToCore(found.Position), [.. found.Corpse.Items.Select(CarriedItems.ToPile).OfType<ItemPile>()]);
        var looter = new Looter(looterId, ToCore(at), deaths.IsBarred(looterId, found.Corpse));
        var loot = new CorpseLoot(rules);
        var taken = take.All
            ? loot.TakeAll(corpse, looter, to.Inventory)
            : loot.TakeOne(corpse, take.Slot, new ItemId(take.ItemId), take.Quantity, looter, to.Inventory);
        if (!taken.IsSuccess)
        {
            match.LogRefusal(peer, $"{Tag} il peer {peer} non prende dal corpo {take.EntityId} ({taken.Errors[0]})");
            Answer(peer, taken.Errors[0].Code);
            return;
        }

        deaths.Loot(found.Corpse, [.. taken.Value.Left.Select(CarriedItems.ToStack).OfType<ItemStack>()]);
        GD.Print($"{Tag} il peer {peer} prende dal corpo di {found.Corpse.CharacterId:D}: {string.Join(", ", taken.Value.Taken.Select(pile => $"{pile.ItemId.Value} ×{pile.Quantity}"))}");
        SettleTaken(to, taken.Value.Taken, taken.Value.Partial ? InventoryErrorCodes.InventoryFull : null);
    }

    /// <summary>
    /// Il peer beve una <paramref name="potion"/> del suo inventario (SNZ-220: quella del posto del rombo), con le regole di
    /// <see cref="Potions"/>: cura e pozione tolta nello stesso passo e un salvataggio solo, poi lo sa il client.
    /// <paramref name="drinker"/> è il suo combattente, se combatte.
    /// </summary>
    public void DecideDrink(int peer, Combatant? drinker, Potions potions, ItemId potion)
    {
        ArgumentNullException.ThrowIfNull(potions);
        if (drinker is null || PartyOf(peer) is not { } from)
        {
            Answer(peer, null);
            return;
        }

        var slot = potions.FirstSlot(from.Inventory, potion);
        var pile = slot < 0 ? null : from.Inventory.Slots[slot];
        var drunk = potions.Drink(drinker, from.Inventory, potion);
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
    /// Il comando di prova «dai» (SNZ-213): <paramref name="quantity"/> oggetti nuovi nell'inventario del peer, a pile piene, ognuna messa
    /// con <see cref="ItemRules.Apply"/> come la metterà il client; si salva una volta, e poi il client lo sa una pila alla volta. Quanti
    /// ne sono entrati, o il codice del no. Sono del grado <paramref name="grade"/> (SNZ-272): lo decide l'ospite, e viaggia con la pila.
    /// </summary>
    public Result<int> DecideGift(int peer, ItemId item, int quantity, ItemGrade grade = ItemGrade.Common)
    {
        if (PartyOf(peer) is not { } to)
        {
            return Result<int>.Failure([new CoreError(NoCharacterCode, $"peer {peer}")]);
        }

        var piles = new List<ItemPile>();
        var most = rules.MaxStackOf(item);
        for (var left = quantity; left > 0; left -= most)
        {
            var pile = new ItemPile(Guid.NewGuid(), item, Math.Min(left, most), grade);
            var refused = rules.Apply(new InventoryChange(0, null, pile), to.Inventory);
            var placed = refused.IsSuccess ? pile.Quantity - refused.Value : 0;
            if (placed > 0)
            {
                piles.Add(pile with { Quantity = placed });
            }

            if (placed < pile.Quantity)
            {
                break;
            }
        }

        var given = piles.Sum(pile => pile.Quantity);
        if (given == 0)
        {
            return Result<int>.Failure([new CoreError(InventoryErrorCodes.InventoryFull, item.Value)]);
        }

        GD.Print($"{Tag} comando di prova: al peer {peer} {item.Value} ×{given} {ItemGrades.Name(grade)}");
        SettleTaken(to, piles, given < quantity ? InventoryErrorCodes.InventoryFull : null);
        return Result<int>.Success(given);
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
    /// inventario (SNZ-27): i materiali si tolgono e il prodotto entra nel deposito della struttura (SNZ-216) nello stesso passo, mai a
    /// terra; poi si salva una volta sola, e solo dopo lo sa chi ha chiesto: i cambi uno per uno, nell'ordine, e per ultima la risposta, e
    /// tutti il deposito nuovo. Un no (job, materiali, deposito pieno, morto) non cambia niente, e ha sempre il suo codice: la riuscita è
    /// <see cref="IRecipeWork.Crafted"/>.
    /// </summary>
    public void DecideCraft(int peer, RecipeId recipe, JobId job)
    {
        if (match.IsDead(peer))
        {
            Answer(peer, InventoryErrorCodes.Dead);
            return;
        }

        if (Crafting is null || PartyOf(peer) is not { } from || match.PositionOf(peer) is null)
        {
            Answer(peer, IRecipeWork.Unavailable);
            return;
        }

        // Il prodotto va nel deposito della struttura della ricetta (SNZ-216). Una ricetta che non c'è ha il suo no dalla lavorazione.
        var store = Crafting.RecipeOf(recipe) is { } known ? Stores?.Of(known.StructureId) : null;
        if (store is null && Crafting.RecipeOf(recipe) is not null)
        {
            Answer(peer, IRecipeWork.Unavailable);
            return;
        }

        // SNZ-275: mentre qualcuno ci lavora a mano la struttura è sua.
        if (Crafting.RecipeOf(recipe) is { } busy && _works.ContainsKey(busy.StructureId))
        {
            match.LogRefusal(peer, $"{Tag} il peer {peer} non lavora {recipe.Value}: {busy.StructureId.Value} è occupata");
            Answer(peer, CraftingErrorCodes.StructureBusy);
            return;
        }

        // SNZ-230: la struttura deve essere costruita e chi chiede vicino al suo lotto; lo giudica l'ospite, non la schermata.
        if (Crafting.RecipeOf(recipe) is { } where && Unreachable(peer, where.StructureId) is { } far)
        {
            match.LogRefusal(peer, $"{Tag} il peer {peer} non lavora {recipe.Value}: {where.StructureId.Value} non raggiungibile ({far})");
            Answer(peer, far.Code);
            return;
        }

        // SNZ-254: ciò che manca nello zaino si prende dalla grande cassa del luogo, se c'è.
        var reserveLook = match.PositionOf(peer) is { } at ? GroupChestAt(at) : null;
        var reserve = reserveLook is null ? null : Chests?.Of(reserveLook.Key);
        // SNZ-273: chi lavora è nominato, così l'esperienza del job va a lui (le regole stanno in CharacterProgression).
        var crafter = from.Member is { } who ? match.Session?.Characters?.CharacterOf(who.Seat.MemberId)?.CharacterId : carried()?.CharacterId;
        var crafted = Crafting.Craft(recipe, job, from.Inventory, store ?? from.Inventory, reserve?.Items, crafter);
        if (!crafted.IsSuccess)
        {
            match.LogRefusal(peer, $"{Tag} il peer {peer} non lavora {recipe.Value} ({crafted.Errors[0]})");
            Answer(peer, crafted.Errors[0].Code);
            return;
        }

        var made = crafted.Value;
        var changes = new List<InventoryChange>();
        if (from.Member is { } member)
        {
            changes.AddRange(made.Taken.Select(taken => member.Ledger.Took(taken.Slot, taken.Pile)));
        }

        var notSaved = from.Member is { } changed ? match.Session!.Characters!.Store([changed]) : SaveOwn();
        var structure = Crafting.RecipeOf(recipe)!.StructureId;
        GD.Print($"{Tag} il peer {peer} lavora {recipe.Value}: {made.Delivered.ItemId.Value} ×{made.Delivered.Quantity} nel deposito di {structure.Value}"
            + (made.FromReserve.Count > 0 ? $", coi materiali della grande cassa: {string.Join(", ", made.FromReserve.Select(taken => $"{taken.Pile.ItemId.Value} ×{taken.Pile.Quantity}"))}" : string.Empty));
        AnnounceStore(structure);
        if (made.FromReserve.Count > 0)
        {
            AnnounceChest(reserve!);
        }
        foreach (var change in changes)
        {
            Tell(peer, change, false, null);
        }

        Tell(peer, null, true, OwnError(from, notSaved) ?? IRecipeWork.Crafted);
    }

    /// <summary>
    /// Il peer chiede di mettere nello zaino una pila del deposito di una struttura (SNZ-216), con <see cref="CraftingRules.TakeFromStore"/>:
    /// la pila esce dal deposito ed entra nello zaino nello stesso passo, si salva una volta sola, poi tutti sanno il deposito nuovo e chi ha
    /// chiesto il suo cambio e la risposta. Un no (la pila è cambiata, lo zaino è pieno, morto) non cambia niente.
    /// </summary>
    public void DecideStoreTake(int peer, StoreTake? take)
    {
        if (match.IsDead(peer))
        {
            Answer(peer, InventoryErrorCodes.Dead);
            return;
        }

        if (Crafting is null || PartyOf(peer) is not { } to)
        {
            Answer(peer, IRecipeWork.Unavailable);
            return;
        }

        var structure = take is null ? default : new StructureId(take.StructureId);
        if (take is null || Stores?.Of(structure) is not { } store)
        {
            match.LogRefusal(peer, $"{Tag} il peer {peer} non prende da un deposito che non c'è ({take?.StructureId})");
            Answer(peer, CraftingErrorCodes.StoreChanged);
            return;
        }

        // SNZ-275: mentre qualcuno ci lavora a mano, il deposito è suo.
        if (_works.ContainsKey(structure))
        {
            match.LogRefusal(peer, $"{Tag} il peer {peer} non prende dal deposito di {take.StructureId}: è occupato");
            Answer(peer, CraftingErrorCodes.StructureBusy);
            return;
        }

        if (Unreachable(peer, structure) is { } far)
        {
            match.LogRefusal(peer, $"{Tag} il peer {peer} non prende dal deposito di {take.StructureId}: non raggiungibile ({far})");
            Answer(peer, far.Code);
            return;
        }

        var taken = Crafting.TakeFromStore(store, take.Slot, new ItemId(take.ItemId), take.Quantity, to.Inventory);
        if (!taken.IsSuccess)
        {
            match.LogRefusal(peer, $"{Tag} il peer {peer} non prende dal deposito di {take.StructureId} ({taken.Errors[0]})");
            Answer(peer, taken.Errors[0].Code);
            return;
        }

        var added = to.Member?.Ledger.Added(taken.Value);

        // SNZ-275: un Comune di un lavoro salvato che aspettava un posto entra ora, e si salva insieme.
        DeliverWaiting(structure);
        var notSaved = to.Member is { } member ? match.Session!.Characters!.Store([member]) : SaveOwn();
        GD.Print($"{Tag} il peer {peer} prende dal deposito di {take.StructureId}: {taken.Value.ItemId.Value} ×{taken.Value.Quantity}");
        AnnounceStore(structure);
        Tell(peer, added, true, OwnError(to, notSaved) ?? IRecipeWork.Taken);
    }

    // SNZ-230: l'errore se il peer non può usare la struttura da dove sta (non costruita, lontana); senza il campo base o la posizione, no.
    private CoreError? Unreachable(int peer, StructureId structure) =>
        BaseCamp is not null && match.PositionOf(peer) is { } at ? BaseCamp.CanUse(structure, at) : new CoreError(BuildingErrorCodes.StructureNotBuilt, structure.Value);

    /// <summary>Sull'ospite: i depositi di tutte le strutture che ne hanno uno, al client <paramref name="peer"/> appena entrato (SNZ-216).</summary>
    public void WelcomeStores(int peer, IEnumerable<StructureId> structures)
    {
        ArgumentNullException.ThrowIfNull(structures);
        foreach (var structure in structures)
        {
            if (Stores?.Of(structure) is { } store)
            {
                match.SendStore(peer, ContentsOf(structure, store));
            }
        }
    }

    /// <summary>Sul client: un deposito com'è per l'ospite (SNZ-216); illeggibile o che non sta nella griglia, si scarta.</summary>
    public void Receive(StoreContents? contents)
    {
        if (contents is null || Stores is null)
        {
            GD.PushError($"{Tag} deposito illeggibile o senza depositi: scartato");
            return;
        }

        var placed = contents.Items.Select(entry => CharacterWire.ToPile(entry.Item) is { } pile ? new PlacedPile(entry.X, entry.Y, pile) : null).ToList();
        if (placed.Any(entry => entry is null) || !Stores.Load(new StructureId(contents.StructureId), placed.OfType<PlacedPile>()))
        {
            GD.PushError($"{Tag} il deposito di {contents.StructureId} non sta nella sua griglia: scartato");
            return;
        }

        StoresChanged?.Invoke();
    }

    // Il deposito cambiato: a tutti i client, e alla schermata di questo PC.
    private void AnnounceStore(StructureId structure)
    {
        if (Stores?.Of(structure) is { } store && match.Session is { } session && match.IsHost)
        {
            var contents = ContentsOf(structure, store);
            foreach (var peer in session.PeersInWorld)
            {
                match.SendStore(peer, contents);
            }
        }

        StoresChanged?.Invoke();
    }

    private static StoreContents ContentsOf(StructureId structure, CharacterInventory store) =>
        new(structure.Value, [.. store.Placed.Select(placed => new NetPlacedItem(placed.X, placed.Y, CharacterWire.ToNet(placed.Pile)))]);

    /// <summary>
    /// Il peer costruisce una struttura su un lotto del campo base (SNZ-26), con <see cref="BuildingRules"/> sul suo inventario: il costo
    /// si toglie e la struttura è sul lotto nello stesso passo, e la partita la tiene; poi si salva una volta sola, inventario e campo
    /// insieme, e solo dopo lo sa chi ha chiesto (i cambi uno per uno e per ultima la risposta) e lo sanno tutti (le strutture). Un no
    /// (lotto, struttura già costruita, costo, morto) non cambia niente, e ha sempre il suo codice: la riuscita è
    /// <see cref="IStructureBuild.Built"/>. Una richiesta illeggibile (<c>null</c>) ha lo stesso il suo no.
    /// </summary>
    public void DecideBuild(int peer, BuildRequest? request)
    {
        if (request is null)
        {
            Answer(peer, BuildingErrorCodes.UnknownStructure);
            return;
        }

        if (match.IsDead(peer))
        {
            Answer(peer, InventoryErrorCodes.Dead);
            return;
        }

        if (Building is null || BaseCamp is null || PartyOf(peer) is not { } from)
        {
            Answer(peer, IStructureBuild.Unavailable);
            return;
        }

        var built = Building.Build(new StructureId(request.StructureId), request.PlotId, BaseCamp.Plots, from.Inventory, BaseCamp.Built);
        if (!built.IsSuccess)
        {
            match.LogRefusal(peer, $"{Tag} il peer {peer} non costruisce {request.StructureId} sul lotto {request.PlotId} ({built.Errors[0]})");
            Answer(peer, built.Errors[0].Code);
            return;
        }

        var changes = from.Member is { } member ? built.Value.Paid.Select(paid => member.Ledger.Took(paid.Slot, paid.Pile)).ToList() : [];
        BaseCamp.Record();
        var notSaved = from.Member is { } changed ? match.Session!.Characters!.Store([changed]) : SaveOwn();
        GD.Print($"{Tag} il peer {peer} costruisce {request.StructureId} sul lotto {request.PlotId}: pagate {built.Value.Paid.Count} pile");
        foreach (var change in changes)
        {
            Tell(peer, change, false, null);
        }

        Tell(peer, null, true, OwnError(from, notSaved) ?? IStructureBuild.Built);
        BaseCamp.TellAll();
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

    /// <summary>Le pile prese da un corpo sono nell'inventario dell'ospite: si salva una volta, poi chi ha preso sa un cambio per pila.</summary>
    private void SettleTaken(Party to, IReadOnlyList<ItemPile> piles, string? code)
    {
        var added = piles.Select(pile => to.Member?.Ledger.Added(pile)).ToList();
        var notSaved = to.Member is { } member ? match.Session!.Characters!.Store([member]) : SaveOwn();
        for (var index = 0; index < piles.Count; index++)
        {
            var last = index == piles.Count - 1;
            Tell(to.Peer, added[index], last, last ? code ?? OwnError(to, notSaved) : null);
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
