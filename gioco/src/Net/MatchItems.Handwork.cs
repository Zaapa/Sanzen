using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Definitions.Handwork;
using Sanzen.Core.Data.Graphics;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Net.Protocol;
using Sanzen.Core.Rules.Crafting;
using Sanzen.Core.Rules.Inventory;
using Sanzen.Core.Save;
using Sanzen.Gameplay;

namespace Sanzen.Net;

/// <summary>
/// Il lavoro a mano in rete (SNZ-275, MINIGIOCO_FABBRO §6): decide l'ospite, o da soli questo PC, con <see cref="HandworkWork"/> e
/// <see cref="CraftingRules"/>. Chi lavora dice i gesti giudicati sul suo PC; l'ospite calcola punteggi, grado ed esperienza, e misura col
/// suo orologio, da quando ha risposto alla richiesta prima, che ogni fase sia durata almeno il suo minimo: un client che bara (fasi saltate,
/// gesti in più o in meno) ha un no, e il lavoro resta com'era. La struttura è di chi ci lavora finché il lavoro non finisce: nessun altro la
/// usa, né il suo deposito (<see cref="CraftingErrorCodes.StructureBusy"/>), e tutti lo sanno (<see cref="HandworkBusy"/>). Il lavoro dopo la
/// colata si salva con la partita (<see cref="OpenHandworkToSave"/>), e chi decide lo chiude come un Comune se chi lavora smette, esce o cade
/// (<see cref="ForgetHandwork"/>) o, al prossimo avvio, dal salvataggio (<see cref="CloseSavedHandwork"/>). I gesti si passano a chi è nello
/// stesso luogo, come due numeri. Nessuna RPC: le manda <see cref="MatchSync"/>.
/// <para>Il Laboratorio (SNZ-283, MINIGIOCO_ALCHIMISTA §7) usa gli stessi messaggi: la colata è il versamento del mortaio nel calderone. Il seme
/// lo tira sempre chi decide, e decide la testa all'alambicco e la boccetta in più; il cambio di stadio del calderone passa agli altri col
/// colore del liquido, che dice chi decide (<see cref="DecideStage"/>).</para>
/// </summary>
public sealed partial class MatchItems : IHandwork
{
    // Il lavoro a mano aperto, struttura per struttura, su chi decide.
    private readonly Dictionary<StructureId, OpenWork> _works = [];

    // Chi lavora a mano a ogni struttura, come lo sa questo PC (su chi decide, gli stessi di _works).
    private readonly Dictionary<StructureId, HandworkTurn> _turns = [];

    // I Comuni dei lavori salvati che alla lettura non sono entrati nel deposito: aspettano un posto, a struttura libera.
    private readonly List<CampaignHandwork> _waiting = [];

    /// <summary>Le regole del lavoro a mano (SNZ-274); senza, nessuno lavora a mano.</summary>
    public HandworkRules? HandworkRules { get; set; }

    /// <summary>Gli oggetti del gioco, per il colore del calderone di una pozione (SNZ-283); senza, quelli dei parametri.</summary>
    public Registry<ItemId, ItemDef>? ItemDefs { get; set; }

    public event Action<HandworkReply>? HandworkAnswered;

    public event Action<int, HandworkGesture, HandworkHit>? GestureSeen;

    public event Action<int, int, string>? StageSeen;

    public event Action<StructureId>? WorkChanged;

    // ---------------------------------------------------------------- chi gioca: chiede

    public void StartHandwork(RecipeId recipe)
    {
        if (CanAskHandwork(HandworkReplyStep.Start))
        {
            match.RequestHandworkStart(new HandworkStart(recipe.Value));
        }
    }

    public void Pour(HandworkPhaseReport first)
    {
        ArgumentNullException.ThrowIfNull(first);
        if (CanAskHandwork(HandworkReplyStep.Pour))
        {
            match.RequestHandworkPour(new HandworkPour(ToNet(first)));
        }
    }

    public void FinishHandwork(IReadOnlyList<HandworkPhaseReport> rest)
    {
        ArgumentNullException.ThrowIfNull(rest);
        if (CanAskHandwork(HandworkReplyStep.Finish))
        {
            match.RequestHandworkFinish(new HandworkFinish([.. rest.Select(ToNet)]));
        }
    }

    public void AbortHandwork()
    {
        if (CanAskHandwork(HandworkReplyStep.Abort))
        {
            match.RequestHandworkAbort(new HandworkAbort());
        }
    }

    public void ShowGesture(HandworkGesture gesture, HandworkHit hit) => match.RequestHandworkGesture((int)gesture, (int)hit);

    public void ShowStage(int stage) => match.RequestHandworkStage(stage);

    public HandworkTurn? WorkAt(StructureId structure) => _turns.GetValueOrDefault(structure);

    // ---------------------------------------------------------------- chi decide

    /// <summary>
    /// Il peer comincia il lavoro a mano (§6, passo 1): il job è quello del suo personaggio nella partita; la ricetta ha il suo
    /// <c>handwork</c>; la struttura è costruita, vicina e libera, e il peer non lavora già altrove; ci sono i materiali (con la grande cassa del
    /// luogo) e il prodotto entra nel deposito. Se sì la struttura è sua, tutti lo sanno, e la risposta porta il seme dei segni. Niente si
    /// toglie ancora, e niente si salva.
    /// </summary>
    public void DecideHandworkStart(int peer, HandworkStart? request)
    {
        if (request is null)
        {
            AnswerHandwork(peer, HandworkStep.Start, CraftingErrorCodes.UnknownRecipe, false);
            return;
        }

        if (match.IsDead(peer))
        {
            AnswerHandwork(peer, HandworkStep.Start, InventoryErrorCodes.Dead, false);
            return;
        }

        var recipeId = new RecipeId(request.RecipeId);
        if (Crafting is null || HandworkRules is null || PartyOf(peer) is not { } from || match.PositionOf(peer) is not { } at || JobOf(peer) is not { } job)
        {
            AnswerHandwork(peer, HandworkStep.Start, IRecipeWork.Unavailable, false);
            return;
        }

        if (Crafting.RecipeOf(recipeId) is not { } recipe)
        {
            AnswerHandwork(peer, HandworkStep.Start, CraftingErrorCodes.UnknownRecipe, false);
            return;
        }

        if (Stores?.Of(recipe.StructureId) is not { } store)
        {
            AnswerHandwork(peer, HandworkStep.Start, IRecipeWork.Unavailable, false);
            return;
        }

        if (Unreachable(peer, recipe.StructureId) is { } far)
        {
            match.LogRefusal(peer, $"{Tag} il peer {peer} non lavora a mano {recipeId.Value}: {recipe.StructureId.Value} non raggiungibile ({far})");
            AnswerHandwork(peer, HandworkStep.Start, far.Code, false);
            return;
        }

        if (_works.ContainsKey(recipe.StructureId) || WorkOf(peer) is not null)
        {
            match.LogRefusal(peer, $"{Tag} il peer {peer} non lavora a mano {recipeId.Value}: {recipe.StructureId.Value} è occupata");
            AnswerHandwork(peer, HandworkStep.Start, CraftingErrorCodes.StructureBusy, false);
            return;
        }

        var reserve = GroupChestAt(at) is { } look ? Chests?.Of(look.Key)?.Items : null;
        if (Crafting.CanStartHandwork(recipeId, job, from.Inventory, store, reserve) is { } refused)
        {
            match.LogRefusal(peer, $"{Tag} il peer {peer} non lavora a mano {recipeId.Value} ({refused})");
            AnswerHandwork(peer, HandworkStep.Start, refused.Code, false);
            return;
        }

        // Il seme lo tira chi decide, e il lavoro lo tiene: i segni, la testa all'alambicco e la boccetta in più (SNZ-283).
        var seed = Random.Shared.NextInt64();
        _works[recipe.StructureId] = new OpenWork(peer, CrafterOf(from), new HandworkWork(recipe, HandworkRules, seed)) { Since = Time.GetTicksMsec() };
        GD.Print($"{Tag} il peer {peer} lavora a mano {recipeId.Value} a {recipe.StructureId.Value}");
        TellTurn(recipe.StructureId);
        AnswerHandwork(peer, HandworkStep.Start, null, true, seed);
    }

    /// <summary>
    /// La colata (§6, passo 2): la prima fase coi gesti del peer, giudicata con le regole e col tempo misurato qui da quando gli si è
    /// risposto. Un no di numeri non possibili lascia il lavoro com'era. Se no si tolgono i materiali meno il risparmio, dallo zaino e poi dalla
    /// grande cassa, nello stesso passo, e si salva una volta sola col lavoro aperto; se i materiali non ci sono più (o il peer si è allontanato)
    /// il lavoro si chiude senza togliere niente.
    /// </summary>
    public void DecideHandworkPour(int peer, HandworkPour? pour)
    {
        if (WorkOf(peer) is not { } open)
        {
            AnswerHandwork(peer, HandworkStep.Pour, CraftingErrorCodes.HandworkNotOpen, false);
            return;
        }

        var (structure, work) = open;
        if (pour is null)
        {
            AnswerHandwork(peer, HandworkStep.Pour, CraftingErrorCodes.HandworkRejected, true);
            return;
        }

        if (work.Work.IsPoured)
        {
            AnswerHandwork(peer, HandworkStep.Pour, CraftingErrorCodes.HandworkNotOpen, true);
            return;
        }

        if (PartyOf(peer) is not { } from || match.PositionOf(peer) is not { } at || Unreachable(peer, structure) is not null || match.IsDead(peer))
        {
            CloseWork(structure, work, "lontano dalla struttura prima della colata");
            AnswerHandwork(peer, HandworkStep.Pour, IRecipeWork.Unavailable, false);
            return;
        }

        var poured = work.Work.Pour(FromNet(pour.Phase), SecondsSince(work.Since));
        if (!poured.IsSuccess)
        {
            match.LogRefusal(peer, $"{Tag} il peer {peer}: colata di {work.Work.Recipe.Id.Value} rifiutata ({poured.Errors[0]})");
            AnswerHandwork(peer, HandworkStep.Pour, poured.Errors[0].Code, true);
            return;
        }

        var reserveLook = GroupChestAt(at);
        var reserve = reserveLook is null ? null : Chests?.Of(reserveLook.Key);
        var taken = Crafting!.TakeMaterials(poured.Value, from.Inventory, reserve?.Items);
        if (!taken.IsSuccess)
        {
            match.LogRefusal(peer, $"{Tag} il peer {peer}: colata di {work.Work.Recipe.Id.Value} senza materiali ({taken.Errors[0]})");
            CloseWork(structure, work, "i materiali non ci sono più");
            AnswerHandwork(peer, HandworkStep.Pour, taken.Errors[0].Code, false);
            return;
        }

        work.Since = Time.GetTicksMsec();
        var changes = from.Member is { } member ? taken.Value.Taken.Select(pile => member.Ledger.Took(pile.Slot, pile.Pile)).ToList() : [];

        // Il lavoro aperto è già in _works: il salvataggio lo scrive insieme ai materiali tolti.
        var notSaved = from.Member is { } changed ? match.Session!.Characters!.Store([changed]) : SaveOwn();
        GD.Print($"{Tag} il peer {peer} cola {work.Work.Recipe.Id.Value}: tolti {string.Join(", ", poured.Value.Select(item => $"{item.ItemId.Value} ×{item.Quantity}"))}"
            + (taken.Value.FromReserve.Count > 0 ? " (anche dalla grande cassa)" : string.Empty));
        if (taken.Value.FromReserve.Count > 0)
        {
            AnnounceChest(reserve!);
        }

        foreach (var change in changes)
        {
            Tell(peer, change, false, null);
        }

        AnswerHandwork(peer, HandworkStep.Pour, OwnError(from, notSaved), true, taken: poured.Value);
    }

    /// <summary>
    /// La fine (§6, passo 3): le fasi dopo la colata coi gesti del peer, giudicate con le regole e col tempo misurato qui dalla colata. Un no di
    /// numeri non possibili lascia il lavoro aperto. Se no il prodotto, col grado calcolato qui, va nel deposito, chi ha lavorato ha
    /// l'esperienza del grado, la struttura si libera e si salva una volta sola.
    /// </summary>
    public void DecideHandworkFinish(int peer, HandworkFinish? finish)
    {
        if (WorkOf(peer) is not { } open)
        {
            AnswerHandwork(peer, HandworkStep.Finish, CraftingErrorCodes.HandworkNotOpen, false);
            return;
        }

        var (structure, work) = open;
        if (finish is null)
        {
            AnswerHandwork(peer, HandworkStep.Finish, CraftingErrorCodes.HandworkRejected, true);
            return;
        }

        var finished = work.Work.Finish([.. finish.Phases.Select(FromNet)], SecondsSince(work.Since));
        if (!finished.IsSuccess)
        {
            match.LogRefusal(peer, $"{Tag} il peer {peer}: fine di {work.Work.Recipe.Id.Value} rifiutata ({finished.Errors[0]})");
            AnswerHandwork(peer, HandworkStep.Finish, finished.Errors[0].Code, true);
            return;
        }

        var outcome = finished.Value;
        var refused = Settle(structure, work, outcome);
        AnswerHandwork(peer, HandworkStep.Finish, refused, refused is not null && _works.ContainsKey(structure), outcome: outcome);
    }

    /// <summary>
    /// <i>Smetti</i> (§6, «Smettere a metà»): prima della colata niente cambia; dopo, il pezzo va nel deposito come un Comune, con
    /// l'esperienza del clic. La struttura si libera.
    /// </summary>
    public void DecideHandworkAbort(int peer, HandworkAbort? abort)
    {
        if (abort is null || WorkOf(peer) is not { } open)
        {
            AnswerHandwork(peer, HandworkStep.Abort, CraftingErrorCodes.HandworkNotOpen, false);
            return;
        }

        var (structure, work) = open;
        var outcome = work.Work.Abandon();
        var refused = Settle(structure, work, outcome);
        AnswerHandwork(peer, HandworkStep.Abort, refused, refused is not null && _works.ContainsKey(structure), outcome: outcome);
    }

    /// <summary>
    /// Il peer è uscito o caduto (§6): il suo lavoro si chiude come per <i>Smetti</i>, prima della colata senza niente, dopo come un Comune.
    /// </summary>
    public void ForgetHandwork(int peer)
    {
        if (WorkOf(peer) is { } open)
        {
            GD.Print($"{Tag} il peer {peer} è uscito mentre lavorava a mano {open.Work.Work.Recipe.Id.Value}: il lavoro si chiude");
            Settle(open.Structure, open.Work, open.Work.Work.Abandon());
        }
    }

    /// <summary>
    /// Un gesto del peer che lavora a mano, per chi è nello stesso luogo: solo da chi ha un lavoro aperto e solo un gesto che esiste. Non
    /// cambia niente.
    /// </summary>
    public void DecideGesture(int peer, int gesture, int hit)
    {
        if (!HandworkGestures.IsValid(gesture, hit) || WorkOf(peer) is null || match.PositionOf(peer) is not { } at)
        {
            return;
        }

        var place = match.Places?.NameAt(at);
        if (peer != match.OwnPeer && SamePlace(match.OwnPeer, place))
        {
            GestureSeen?.Invoke(peer, (HandworkGesture)gesture, (HandworkHit)hit);
        }

        if (match.IsHost && match.Session is { } session)
        {
            foreach (var other in session.PeersInWorld)
            {
                if (other != peer && other != match.OwnPeer && SamePlace(other, place))
                {
                    match.SendHandworkGesture(other, peer, gesture, hit);
                }
            }
        }
    }

    /// <summary>
    /// Il calderone del peer che lavora a mano è allo stadio <paramref name="stage"/> (SNZ-283, MINIGIOCO_ALCHIMISTA §7): solo da chi ha un
    /// lavoro aperto con un calderone, e solo uno stadio che il calderone ha. Il colore del liquido lo dicono le regole, qui; passa a chi è
    /// nello stesso luogo. Non cambia niente.
    /// </summary>
    public void DecideStage(int peer, int stage)
    {
        if (WorkOf(peer) is not { } open || HandworkRules is not { } rules || match.PositionOf(peer) is not { } at)
        {
            return;
        }

        var recipe = open.Work.Work.Recipe;
        if (stage < 0 || stage >= HandworkRules.BrewStagesOf(recipe.Handwork!))
        {
            match.LogRefusal(peer, $"{Tag} il peer {peer}: stadio {stage} del calderone di {recipe.Id.Value} scartato");
            return;
        }

        var product = ItemDefs is { } items && items.TryGet(recipe.Product.ItemId, out var item) ? item : null;
        var color = rules.BrewColorOf(product, stage);
        var place = match.Places?.NameAt(at);
        if (peer != match.OwnPeer && SamePlace(match.OwnPeer, place))
        {
            StageSeen?.Invoke(peer, stage, color);
        }

        if (match.IsHost && match.Session is { } session)
        {
            foreach (var other in session.PeersInWorld)
            {
                if (other != peer && other != match.OwnPeer && SamePlace(other, place))
                {
                    match.SendHandworkStage(other, peer, stage, color);
                }
            }
        }
    }

    /// <summary>Sull'ospite: al client <paramref name="peer"/> appena entrato, chi lavora a mano e dove.</summary>
    public void WelcomeHandwork(int peer)
    {
        foreach (var (structure, turn) in _turns)
        {
            match.SendHandworkBusy(peer, new HandworkBusy(structure.Value, turn.Peer, turn.Recipe.Value));
        }
    }

    /// <summary>
    /// I lavori aperti dopo la colata, per il salvataggio: struttura, ricetta e personaggio. Ci sono anche i Comuni chiusi alla lettura che
    /// aspettano un posto nel deposito (<see cref="CloseSavedHandwork"/>).
    /// </summary>
    public IReadOnlyList<CampaignHandwork> OpenHandworkToSave() =>
        [.. _works.Where(pair => pair.Value.Work.IsPoured && pair.Value.Crafter is not null)
            .Select(pair => new CampaignHandwork(pair.Key, pair.Value.Work.Recipe.Id, pair.Value.Crafter!.Value)),
         .. _waiting];

    /// <summary>
    /// Su chi decide, alla lettura della partita: i lavori rimasti aperti dopo la colata si chiudono come un Comune nel deposito della loro
    /// struttura, con l'esperienza del clic per chi ci lavorava. La struttura resta libera anche se il deposito è pieno: il Comune che non
    /// entra aspetta un posto (e resta nel salvataggio), ed entra, con l'esperienza, appena dal deposito si prende qualcosa
    /// (<see cref="DeliverWaiting"/>).
    /// </summary>
    public void CloseSavedHandwork(IEnumerable<CampaignHandwork> open)
    {
        ArgumentNullException.ThrowIfNull(open);
        foreach (var saved in open)
        {
            if (!TryCloseSaved(saved))
            {
                _waiting.Add(saved);
                GD.Print($"{Tag} il lavoro a mano salvato di {saved.RecipeId.Value} non entra nel deposito di {saved.StructureId.Value}: il Comune aspetta un posto");
            }
        }
    }

    // Su chi decide, quando nel deposito si è liberato un posto: i Comuni che aspettano entrano, nell'ordine in cui aspettano.
    private void DeliverWaiting(StructureId structure)
    {
        for (var index = 0; index < _waiting.Count; index++)
        {
            if (_waiting[index].StructureId == structure && TryCloseSaved(_waiting[index]))
            {
                _waiting.RemoveAt(index--);
            }
        }
    }

    // Il Comune di un lavoro salvato nel deposito, con l'esperienza del clic; falso se non entra. Un lavoro di una ricetta o di una
    // struttura che non c'è più (o senza le regole) si lascia: non c'è dove metterlo.
    private bool TryCloseSaved(CampaignHandwork saved)
    {
        if (Crafting?.RecipeOf(saved.RecipeId) is not { } recipe || HandworkRules is null || Stores?.Of(saved.StructureId) is not { } store)
        {
            return true;
        }

        // Chiuso come un Comune, il lavoro salvato non ha la boccetta in più: il seme non decide niente.
        var work = new HandworkWork(recipe, HandworkRules, seed: 0);
        work.CompletePhase(0);
        var outcome = work.Abandon();
        if (!Crafting.Deliver(saved.RecipeId, outcome.Grade, store, saved.CharacterId, outcome.Experience).IsSuccess)
        {
            return false;
        }

        GD.Print($"{Tag} il lavoro a mano salvato di {saved.RecipeId.Value} è chiuso: un Comune nel deposito di {saved.StructureId.Value}");
        StoresChanged?.Invoke();
        return true;
    }

    // ---------------------------------------------------------------- client: applica

    /// <summary>Sul client: la risposta dell'ospite a una richiesta del lavoro a mano.</summary>
    public void Receive(HandworkAnswer? answer)
    {
        if (answer is null)
        {
            GD.PushError($"{Tag} risposta del lavoro a mano illeggibile: scartata");
            return;
        }

        HandworkAnswered?.Invoke(new HandworkReply(
            (HandworkReplyStep)answer.Step,
            answer.Refusal,
            answer.Open,
            answer.Seed,
            ItemGrades.Parse(answer.Grade),
            answer.Score,
            answer.Experience,
            [.. answer.Taken.Select(count => new RecipeItem(new ItemId(count.ItemId), count.Quantity))],
            answer.ExtraProducts));
    }

    /// <summary>Sul client: chi lavora a mano a una struttura, come lo dice l'ospite.</summary>
    public void Receive(HandworkBusy? busy)
    {
        if (busy is null)
        {
            GD.PushError($"{Tag} stato di una struttura illeggibile: scartato");
            return;
        }

        var structure = new StructureId(busy.StructureId);
        if (busy.RecipeId is { } recipe)
        {
            _turns[structure] = new HandworkTurn(busy.Peer, new RecipeId(recipe), busy.Peer == match.OwnPeer);
        }
        else
        {
            _turns.Remove(structure);
        }

        WorkChanged?.Invoke(structure);
    }

    /// <summary>Sul client: un gesto di chi lavora a mano nello stesso luogo, come lo passa l'ospite.</summary>
    public void SeeGesture(int peer, int gesture, int hit)
    {
        if (HandworkGestures.IsValid(gesture, hit))
        {
            GestureSeen?.Invoke(peer, (HandworkGesture)gesture, (HandworkHit)hit);
        }
    }

    /// <summary>Sul client: lo stadio del calderone di chi lavora a mano nello stesso luogo, col colore che dice l'ospite (SNZ-283).</summary>
    public void SeeStage(int peer, int stage, string? color)
    {
        if (stage is >= 0 and < BrewPhaseDef.MostStages && Daylight.IsColor(color))
        {
            StageSeen?.Invoke(peer, stage, color!);
        }
    }

    // ---------------------------------------------------------------- comuni

    // Chi decide chiude il lavoro con l'esito: il prodotto nel deposito (se c'è), la struttura libera, un salvataggio solo. Il codice del no se
    // il prodotto non entra (il lavoro allora resta aperto); null se è andata.
    private string? Settle(StructureId structure, OpenWork work, HandworkOutcome outcome)
    {
        if (!outcome.HasProduct)
        {
            CloseWork(structure, work, "smesso prima della colata");
            return null;
        }

        if (Stores?.Of(structure) is { } store)
        {
            var delivered = Crafting!.Deliver(work.Work.Recipe.Id, outcome.Grade, store, work.Crafter, outcome.Experience, outcome.ExtraProducts);
            if (!delivered.IsSuccess)
            {
                GD.PushError($"{Tag} il prodotto di {work.Work.Recipe.Id.Value} non entra nel deposito di {structure.Value}: il lavoro resta aperto");
                return delivered.Errors[0].Code;
            }

            GD.Print($"{Tag} il peer {work.Peer} finisce {work.Work.Recipe.Id.Value}: {ItemGrades.Name(outcome.Grade)}"
                + $"{(outcome.Score is { } score ? $", punteggio {score}" : string.Empty)}, esperienza {outcome.Experience}"
                + (outcome.ExtraProducts > 0 ? $", {outcome.ExtraProducts} in più" : string.Empty));
        }

        CloseWork(structure, work, null);
        AnnounceStore(structure);

        // Che la partita non si è salvata lo sa chi la salva: il personaggio di questo PC.
        var notSaved = SaveOwn();
        return work.Peer == match.OwnPeer ? notSaved : null;
    }

    // La struttura torna libera, e lo sanno tutti.
    private void CloseWork(StructureId structure, OpenWork work, string? why)
    {
        _works.Remove(structure);
        if (why is not null)
        {
            GD.Print($"{Tag} il lavoro a mano di {work.Work.Recipe.Id.Value} del peer {work.Peer} si chiude senza prodotto ({why})");
        }

        TellTurn(structure);
    }

    // Chi lavora a una struttura, per questo PC e per tutti i client.
    private void TellTurn(StructureId structure)
    {
        var busy = _works.TryGetValue(structure, out var work) && work.Peer != 0
            ? new HandworkBusy(structure.Value, work.Peer, work.Work.Recipe.Id.Value)
            : new HandworkBusy(structure.Value, 0, null);
        Receive(busy);
        if (match.IsHost && match.Session is { } session)
        {
            foreach (var peer in session.PeersInWorld)
            {
                match.SendHandworkBusy(peer, busy);
            }
        }
    }

    private void AnswerHandwork(int peer, HandworkStep step, string? refusal, bool open, long seed = 0, HandworkOutcome? outcome = null, IReadOnlyList<RecipeItem>? taken = null)
    {
        var answer = new HandworkAnswer(
            step,
            refusal,
            open,
            seed,
            outcome is { HasProduct: true } made ? ItemGrades.Name(made.Grade) : null,
            outcome?.Score,
            outcome?.Experience ?? 0,
            [.. (taken ?? []).Select(item => new NetItemCount(item.ItemId.Value, item.Quantity))],
            outcome is { HasProduct: true } bottled ? bottled.ExtraProducts : 0);
        if (peer == match.OwnPeer)
        {
            Receive(answer);
        }
        else
        {
            match.SendHandworkAnswer(peer, answer);
        }
    }

    private bool CanAskHandwork(HandworkReplyStep step)
    {
        var why = carried() is not { } own ? IRecipeWork.Unavailable
            : own.HeldBecause ?? (match.IsClient && !match.HostInWorld ? InventoryErrorCodes.HostNotInWorld : null);
        if (why is null)
        {
            return true;
        }

        HandworkAnswered?.Invoke(new HandworkReply(step, why, step != HandworkReplyStep.Start, 0, null, null, 0, []));
        return false;
    }

    // Il lavoro aperto del peer, con la sua struttura; un peer ne ha uno alla volta.
    private (StructureId Structure, OpenWork Work)? WorkOf(int peer)
    {
        foreach (var (structure, work) in _works)
        {
            if (work.Peer == peer)
            {
                return (structure, work);
            }
        }

        return null;
    }

    // Il job del personaggio del peer nella partita, non quello che dice la richiesta.
    private JobId? JobOf(int peer) =>
        peer == match.OwnPeer ? carried()?.Job
        : match.Session?.JoinedPlayers.FirstOrDefault(seat => seat.PeerId == peer) is { } seat ? match.Session.Characters?.CharacterOf(seat.MemberId)?.Job
        : null;

    private Guid? CrafterOf(Party party) =>
        party.Member is { } who ? match.Session?.Characters?.CharacterOf(who.Seat.MemberId)?.CharacterId : carried()?.CharacterId;

    private bool SamePlace(int peer, string? place) =>
        match.PositionOf(peer) is { } there && (match.Places is not { } places || places.NameAt(there) == place);

    private static double SecondsSince(ulong msec) => (Time.GetTicksMsec() - msec) / 1000.0;

    private static NetHandworkPhase ToNet(HandworkPhaseReport report) => new([.. report.Hits.Select(hit => (int)hit)], report.Seconds, report.StirSeconds);

    private static HandworkPhaseReport FromNet(NetHandworkPhase phase) => new([.. phase.Hits.Select(hit => (HandworkHit)hit)], phase.Seconds, phase.StirSeconds);

    /// <summary>Un lavoro a mano aperto su chi decide: chi ci lavora (0 se è uscito e il lavoro viene dal salvataggio), il suo personaggio, il lavoro e da quando si misura la fase.</summary>
    private sealed record OpenWork(int Peer, Guid? Crafter, HandworkWork Work)
    {
        public ulong Since { get; set; }
    }
}
