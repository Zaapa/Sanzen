using System;
using Sanzen.Core.Common;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Events;
using Sanzen.Core.Sim;
using Sanzen.Gameplay;
using Sanzen.Gameplay.Gathering;
using Sanzen.Gameplay.Interactions;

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
    public static InteractionCatalog Interactions(ContentDb content, Action<StructureId>? openStructure = null, Action<string>? openPlot = null, GatheringBoard? gathering = null)
    {
        var catalog = new InteractionCatalog((float)content.Parameters.Interaction.Reach)
            .Register(new MerchantInteraction(content))
            .Register(new StructureInteraction(content, openStructure ?? (_ => { })))
            .Register(new PlotInteraction(openPlot ?? (_ => { })));
        foreach (var interaction in GatheringInteraction.All(content, gathering ?? new GatheringBoard()))
        {
            catalog.Register(interaction);
        }

        return catalog;
    }
}
