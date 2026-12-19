using Sanzen.Core.Data.Definitions.Effects;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Ai;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Combat.Effects;
using Sanzen.Core.Rules.Dungeon;

namespace Sanzen.Core.Sim;

/// <summary>
/// L'unico punto di composizione di Core (ARCHITETTURA §11.1 E-5, A-21): qui, e solo qui, si
/// registrano strategie, sistemi e sottoscrizioni agli eventi. Niente contenitore di dipendenze,
/// niente classi scoperte per riflessione, niente stato statico. <see cref="Build"/> chiude le
/// registrazioni. In Godot l'equivalente è <c>Boot/GameComposition</c>.
/// </summary>
public sealed class SimulationBuilder(ContentDb content)
{
    private readonly List<ISimSystem> _systems = [];
    private readonly StrategyTable _strategies = new();
    private bool _built;

    /// <summary>
    /// Il compositore del gioco con le registrazioni di Core, nell'ordine in cui girano: qui si
    /// aggiungono i sistemi, le strategie e le sottoscrizioni delle regole, con le card che li portano.
    /// Godot vi aggiunge le sue in <c>Boot/GameComposition</c>.
    /// </summary>
    public static SimulationBuilder CreateStandard(ContentDb content)
    {
        ArgumentNullException.ThrowIfNull(content);
        var builder = new SimulationBuilder(content);
        var state = builder.State;
        var events = builder.Events;

        // T-014: l'esperienza di un nemico ucciso va ai personaggi vicini.
        builder.Subscribe<EnemyKilled>(kill => state.Progression.OnEnemyKilled(kill, content.Parameters.Progression, events.Publish));

        // SNZ-365: l'uccisione in un piano del dungeon e il boss vinto, col piano e con chi c'era, per le quest; dopo l'esperienza.
        var deeds = new DungeonDeeds(content, state.Progression, events.Publish);
        builder.Subscribe<EnemyKilled>(deeds.OnEnemyKilled);

        // SNZ-366: le gesta del dungeon contano per le quest di chi era nel piano (il conto del gruppo, BACHECA_QUEST §1).
        builder.Subscribe<EnemyKilledOnFloor>(kill => state.Quests.OnEnemyKilledOnFloor(kill, content));
        builder.Subscribe<FloorReached>(reached => state.Quests.OnFloorReached(reached, content));
        builder.Subscribe<BossDefeated>(defeated => state.Quests.OnBossDefeated(defeated, content));

        // SNZ-347: le run nel dungeon contano piani, nemici e boss di chi c'era; la morte le chiude, e la fine dà i punti alla classe della run.
        if (content.HasParameters)
        {
            var runs = new DungeonRuns(content, state.Progression, state.Runs, events.Publish);
            builder.Subscribe<FloorReached>(runs.OnFloorReached);
            builder.Subscribe<EnemyKilledOnFloor>(runs.OnEnemyKilledOnFloor);
            builder.Subscribe<BossDefeated>(runs.OnBossDefeated);
            builder.Subscribe<PlayerKilled>(runs.OnPlayerKilled);
            builder.Subscribe<ClassRunEnded>(ended => state.Progression.OnClassRunEnded(ended));
        }

        // SNZ-273: l'esperienza del job di chi ha lavorato una ricetta.
        builder.Subscribe<ItemCrafted>(crafted => state.Progression.OnItemCrafted(crafted, content.Parameters.Crafting));

        // T-018: gli effetti delle abilità, ognuno col nome del suo tipo in abilita.json.
        builder.AddStrategy<IEffectHandler>(DamageEffectDef.Name, new DamageEffectHandler());
        builder.AddStrategy<IEffectHandler>(HealEffectDef.Name, new HealEffectHandler());
        builder.AddStrategy<IEffectHandler>(ModifierEffectDef.Name, new ModifierEffectHandler());
        builder.AddStrategy<IEffectHandler>(KnockbackEffectDef.Name, new KnockbackEffectHandler());
        builder.AddStrategy<IEffectHandler>(GuardAllyEffectDef.Name, new GuardAllyEffectHandler());
        builder.AddStrategy<IEffectHandler>(BurnEffectDef.Name, new BurnEffectHandler()); // SNZ-301: la freccia di fuoco

        // SNZ-21: i cervelli dei nemici, ognuno col nome che lo stadio di specie.json scrive in brain. Senza parametri non ci sono nemici.
        if (content.HasParameters)
        {
            builder.AddStrategy<IEnemyBrain>(ChaserBrain.Name, new ChaserBrain(content.Parameters.Enemies, content.Parameters.Noise));

            // SNZ-300: la provocazione del balzo del protettore, che sul boss vale meno (status in parametri.json).
            builder.AddStrategy<IEffectHandler>(TauntEffectDef.Name, new TauntEffectHandler(content.Parameters.Status));

            // SNZ-301: il ghiaccio della freccia, che dopo tempra e sul boss mette il gelo (status in parametri.json).
            builder.AddStrategy<IEffectHandler>(FreezeEffectDef.Name, new FreezeEffectHandler(content.Parameters.Status));

            // SNZ-39: i compositori dei piani del dungeon, ognuno col nome che il bioma scrive in composer.
            builder.AddStrategy<IDungeonComposer>(RoomGraphComposer.Name, new RoomGraphComposer(content.Parameters.Dungeon.Floor, content.Difficulty));
        }

        // SNZ-23: il tempo, prima di tutto il resto. Ciò che è giornaliero si sottoscrive qui sopra, a DayStarted.
        builder.AddSystem(new TimeSystem(state.Calendar, content, events.Publish));

        // T-018: le ricariche e gli effetti a tempo di chi combatte.
        builder.AddSystem(new CombatSystem(state.Combat));

        // SNZ-171: nella stanza di riposo non si colpisce, e si recuperano vita e ricariche.
        if (content.HasParameters)
        {
            builder.AddSystem(new RestSystem(state.Combat, state.Shelters, new RestRecovery(content.Parameters.Dungeon.Rest)));
        }

        // SNZ-203: chi va KO aspetta un compagno per il tempo del parametro; chi muore non è più KO, e chi è colpito smette di rianimare.
        // Prima della morte: chi muore allo scadere del KO, in questo stesso passo comincia ad aspettare di rinascere.
        if (content.HasParameters)
        {
            builder.Subscribe<PlayerDowned>(down => state.Knockouts.Down(down.CharacterId, down.KillerId, content.Parameters.Knockout.Seconds));
            builder.Subscribe<PlayerKilled>(kill => state.Knockouts.Forget(kill.CharacterId));
            builder.Subscribe<CombatantDamaged>(damaged => state.Knockouts.Interrupt(damaged.TargetId));
            builder.AddSystem(new KnockoutSystem(state.Knockouts, state.Combat, content.Parameters.Knockout, events.Publish));
        }

        // SNZ-42: chi muore aspetta il tempo del parametro, poi rinasce. Solo chi decide vede le morti.
        if (content.HasParameters)
        {
            builder.Subscribe<PlayerKilled>(kill => state.Deaths.Die(kill.CharacterId, content.Parameters.Death.RespawnSeconds));
        }

        builder.AddSystem(new DeathSystem(state.Deaths, events.Publish));
        return builder;
    }

    /// <summary>Il bus della simulazione che si sta componendo: i sistemi lo ricevono per pubblicare.</summary>
    public EventBus Events { get; } = new();

    /// <summary>Lo stato della partita della simulazione che si sta componendo: i gestori vi scrivono.</summary>
    public GameState State { get; } = new();

    /// <summary>Un sistema in coda all'elenco: riceve <c>Tick</c> dopo quelli aggiunti prima.</summary>
    public SimulationBuilder AddSystem(ISimSystem system)
    {
        ArgumentNullException.ThrowIfNull(system);
        EnsureOpen();
        _systems.Add(system);
        return this;
    }

    /// <summary>Un gestore di <typeparamref name="TEvent"/>, chiamato dopo quelli sottoscritti prima.</summary>
    public SimulationBuilder Subscribe<TEvent>(Action<TEvent> handler)
        where TEvent : IDomainEvent
    {
        EnsureOpen();
        Events.Subscribe(handler);
        return this;
    }

    /// <summary>Una strategia scelta dai dati col suo nome (es. il cervello <c>chaser</c>).</summary>
    public SimulationBuilder AddStrategy<TStrategy>(string name, TStrategy strategy)
        where TStrategy : class
    {
        ArgumentException.ThrowIfNullOrEmpty(name);
        EnsureOpen();
        _strategies.Add(name, strategy);
        return this;
    }

    public Simulation Build()
    {
        EnsureOpen();
        _built = true;
        return new Simulation(content, Events, State, _systems.ToList(), _strategies);
    }

    private void EnsureOpen()
    {
        if (_built)
        {
            throw new InvalidOperationException("La simulazione è già composta: le registrazioni si fanno prima di Build.");
        }
    }
}
