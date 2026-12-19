using System;
using System.Collections.Generic;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Rules.Crafting;

namespace Sanzen.Gameplay;

/// <summary>
/// Il lavoro a mano alla struttura (SNZ-275, MINIGIOCO_FABBRO §6), come lo chiama l'interfaccia del minigioco (SNZ-276). Decide l'ospite (da
/// soli, questo PC), con <c>Rules/Crafting</c>: questo PC giudica i gesti col suo orologio (<see cref="HandworkRules"/>) e li dice, l'ospite
/// calcola il punteggio, il grado e l'esperienza e controlla che ogni fase sia durata almeno il suo minimo. Ogni richiesta ha la sua risposta
/// (<see cref="HandworkAnswered"/>), e la fase dopo si comincia alla risposta, non prima: l'ospite misura da quando ha risposto.
/// <para>Il giro: <see cref="StartHandwork"/> (col seme dei segni nella risposta), la prima fase, <see cref="Pour"/> (la colata: i materiali
/// si tolgono), le altre fasi, <see cref="FinishHandwork"/> (il prodotto col suo grado nel deposito). <see cref="AbortHandwork"/> smette, in
/// ogni momento: prima della colata niente, dopo un Comune. Durante il lavoro i gesti si mostrano agli altri con <see cref="ShowGesture"/>.</para>
/// </summary>
public interface IHandwork
{
    /// <summary>Chiede di cominciare il lavoro a mano della ricetta <paramref name="recipe"/> alla sua struttura.</summary>
    void StartHandwork(RecipeId recipe);

    /// <summary>La prima fase è finita coi gesti di <paramref name="first"/>: è la colata.</summary>
    void Pour(HandworkPhaseReport first);

    /// <summary>Le fasi dopo la colata sono finite, coi gesti di <paramref name="rest"/>, una per fase e in ordine.</summary>
    void FinishHandwork(IReadOnlyList<HandworkPhaseReport> rest);

    /// <summary><i>Smetti</i>, confermato.</summary>
    void AbortHandwork();

    /// <summary>Un gesto di chi lavora su questo PC, da mostrare agli altri nello stesso luogo: non conta per il punteggio.</summary>
    void ShowGesture(HandworkGesture gesture, HandworkHit hit);

    /// <summary>
    /// Il calderone di chi lavora su questo PC è passato allo stadio <paramref name="stage"/>, da 0 (SNZ-283, MINIGIOCO_ALCHIMISTA §7): gli altri
    /// nello stesso luogo vedono il liquido cambiare colore. Non conta per il punteggio.
    /// </summary>
    void ShowStage(int stage);

    /// <summary>Chi lavora a mano alla struttura <paramref name="structure"/>, come lo sa questo PC; <c>null</c> se è libera.</summary>
    HandworkTurn? WorkAt(StructureId structure);

    /// <summary>La risposta di chi decide a una richiesta di questo PC.</summary>
    event Action<HandworkReply>? HandworkAnswered;

    /// <summary>Un gesto di un altro che lavora a mano nello stesso luogo: il peer, il gesto e il suo esito.</summary>
    event Action<int, HandworkGesture, HandworkHit>? GestureSeen;

    /// <summary>
    /// Il calderone di un altro che lavora a mano nello stesso luogo è passato a uno stadio (SNZ-283): il peer, lo stadio, da 0, e il colore
    /// del liquido, <c>#rrggbb</c>, come lo dice chi decide.
    /// </summary>
    event Action<int, int, string>? StageSeen;

    /// <summary>Una struttura è diventata occupata o libera (<see cref="WorkAt"/>).</summary>
    event Action<StructureId>? WorkChanged;
}

/// <summary>Chi lavora a mano a una struttura (SNZ-275): il suo peer, la ricetta e se è il personaggio di questo PC.</summary>
public sealed record HandworkTurn(int Peer, RecipeId Recipe, bool IsOwn);

/// <summary>
/// La risposta di chi decide a una richiesta del lavoro a mano (SNZ-275).
/// </summary>
/// <param name="Step">A quale richiesta risponde.</param>
/// <param name="Refusal">Il codice del no, da tradurre con <c>error.&lt;codice&gt;</c>; <c>null</c> se è andata.</param>
/// <param name="IsOpen">Se il lavoro è ancora aperto: dopo un no di numeri non possibili sì, e si può riprovare o smettere.</param>
/// <param name="Seed">All'inizio, il seme di chi decide: i segni della sequenza (<see cref="HandworkRules.SignsOf"/>), la testa all'alambicco
/// (<see cref="HandworkRules.HeadSecondsOf"/>) e la boccetta in più.</param>
/// <param name="Grade">Il grado del prodotto nel deposito; <c>null</c> se non c'è un prodotto.</param>
/// <param name="Score">Il punteggio del lavoro, da 0 a 100; <c>null</c> se non è finito tutto.</param>
/// <param name="Experience">L'esperienza del job data.</param>
/// <param name="Taken">Alla colata, i materiali tolti.</param>
/// <param name="ExtraProducts">Alla fine di un lavoro che imbottiglia, le boccette in più nel deposito, a sorte dal seme di chi decide (SNZ-283).</param>
public sealed record HandworkReply(HandworkReplyStep Step, string? Refusal, bool IsOpen, long Seed, ItemGrade? Grade, int? Score, int Experience, IReadOnlyList<RecipeItem> Taken, int ExtraProducts = 0);

/// <summary>A quale richiesta del lavoro a mano risponde <see cref="HandworkReply"/>.</summary>
public enum HandworkReplyStep
{
    /// <summary><see cref="IHandwork.StartHandwork"/>.</summary>
    Start,

    /// <summary><see cref="IHandwork.Pour"/>.</summary>
    Pour,

    /// <summary><see cref="IHandwork.FinishHandwork"/>.</summary>
    Finish,

    /// <summary><see cref="IHandwork.AbortHandwork"/>.</summary>
    Abort,
}
