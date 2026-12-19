using System;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions.Dialogue;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Events;
using Sanzen.Core.Levels;
using Sanzen.Core.Rules.Dialogue;
using Sanzen.Core.Sim;
using Sanzen.Gameplay;
using Sanzen.Gameplay.Gathering;
using Sanzen.Gameplay.Interactions;
using Sanzen.UI;

namespace Sanzen.Boot;

/// <summary>
/// Il punto di composizione del gioco in Godot (ARCHITETTURA §11.1 E-5): carica i dati, compone la
/// simulazione di Core e vi aggiunge le registrazioni del lato Godot (interazioni, sottoscrizioni
/// della rete…), che portano le card che le usano. Niente registrazioni sparse, niente riflessione.
/// </summary>
public static class GameComposition
{
    /// <param name="source">I dati del gioco.</param>
    /// <param name="gameEvents">Dove arrivano i fatti che la UI mostra (T-014: la salita di livello; T-018: i colpi subiti e i nemici uccisi); senza, non arrivano a nessuno.</param>
    public static Result<Simulation> Compose(IContentSource source, GameEvents? gameEvents = null)
    {
        var content = ContentLoader.Load(source);
        if (!content.IsSuccess)
        {
            return Result<Simulation>.Failure(content.Errors);
        }

        var builder = SimulationBuilder.CreateStandard(content.Value);
        if (gameEvents is not null)
        {
            builder.Subscribe<CharacterLeveledUp>(gameEvents.Raise);
            builder.Subscribe<CombatantDamaged>(gameEvents.Raise);
            builder.Subscribe<CombatantDodged>(gameEvents.Raise);
            builder.Subscribe<CombatantKnockedBack>(gameEvents.Raise);
            builder.Subscribe<CombatantHealed>(gameEvents.Raise);

            // Dopo l'esperienza (sottoscritta in CreateStandard): chi salva trova già i valori nuovi.
            builder.Subscribe<EnemyKilled>(gameEvents.Raise);

            // SNZ-42: dopo chi conta il tempo della morte (in CreateStandard), così chi lascia il corpo trova già chi aspetta.
            builder.Subscribe<PlayerKilled>(gameEvents.Raise);
            builder.Subscribe<RespawnDue>(gameEvents.Raise);

            // SNZ-203: il KO e la rianimazione, per chi li mostra e li scrive nel registro.
            builder.Subscribe<PlayerDowned>(gameEvents.Raise);
            builder.Subscribe<PlayerRescued>(gameEvents.Raise);
            builder.Subscribe<DayStarted>(gameEvents.Raise);

            // SNZ-347: dopo i punti dati alla classe della run (in CreateStandard), così chi salva e chi lo dice trova già i punti nuovi.
            builder.Subscribe<ClassRunEnded>(gameEvents.Raise);
            // SNZ-367: dopo il conto delle quest (in CreateStandard), così chi manda il diario trova già i conti nuovi.
            builder.Subscribe<EnemyKilledOnFloor>(gameEvents.Raise);
            builder.Subscribe<FloorReached>(gameEvents.Raise);
            builder.Subscribe<BossDefeated>(gameEvents.Raise);
        }

        return Result<Simulation>.Success(builder.Build());
    }

    /// <summary>
    /// Le interazioni dei luoghi (ARCHITETTURA §11.3, SNZ-30), una per tipo di marcatore: qui, e solo qui, se ne aggiunge una.
    /// </summary>
    /// <param name="content">I dati del gioco.</param>
    /// <param name="openStructure">Apre la schermata della lavorazione su una struttura (SNZ-27); senza, la struttura invita e non apre niente.</param>
    /// <param name="openPlot">Apre la schermata della costruzione su un lotto (SNZ-26); senza, il lotto invita e non apre niente.</param>
    /// <param name="gathering">I nodi di risorse e i distruttibili di questo PC (SNZ-34); senza, un elenco suo, che nessuno decide.</param>
    /// <param name="talk">Apre il dialogo di un NPC (SNZ-308) e dice se l'ha aperto; senza, parlarci non apre niente.</param>
    /// <param name="openQuests">Apre la schermata della bacheca della gilda (SNZ-368); senza, la bacheca invita e non apre niente. Il bancone apre il
    /// dialogo della segretaria con <paramref name="talk"/>.</param>
    /// <param name="openClassTree">Apre la schermata dell'albero della classe, alla gilda (SNZ-351); senza, il posto invita e non apre niente.</param>
    public static InteractionCatalog Interactions(ContentDb content, Action<StructureId>? openStructure = null, Action<string>? openPlot = null, GatheringBoard? gathering = null, Func<string, bool>? talk = null,
        Action? openQuests = null, Action? openClassTree = null)
    {
        var catalog = new InteractionCatalog((float)content.Parameters.Interaction.Reach)
            .Register(new MerchantInteraction(content, talk))
            .Register(new StructureInteraction(content, openStructure ?? (_ => { })))
            .Register(new PlotInteraction(openPlot ?? (_ => { })))
            .Register(GuildInteraction.Board(() => openQuests?.Invoke()))
            .Register(GuildInteraction.Desk(talk ?? (_ => false)))
            .Register(new ClassTreeInteraction(openClassTree ?? (() => { })));
        foreach (var interaction in GatheringInteraction.All(content, gathering ?? new GatheringBoard()))
        {
            catalog.Register(interaction);
        }

        return catalog;
    }

    /// <summary>
    /// I dialoghi degli NPC (SNZ-308): le regole, con chi giudica ogni condizione dei dati, e qui, e solo qui, il gestore di ogni effetto
    /// sul PC di chi parla.
    /// </summary>
    /// <param name="content">I dati del gioco.</param>
    /// <param name="openShop">Apre il negozio dell'NPC (finché non c'è, un segnaposto).</param>
    public static (DialogueRules Rules, DialogueEffects Effects) Dialogues(ContentDb content, Action<DialogueId> openShop)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(openShop);
        var effects = new DialogueEffects()
            .Register(OpenShopEffectDef.Name, (npc, _) => openShop(npc));
        return (new DialogueRules(content.Dialogues, DialogueConditions.Standard()), effects);
    }
}
