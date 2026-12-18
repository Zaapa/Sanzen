using Sanzen.Core.Common;
using Sanzen.Core.Data.Definitions;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Events;
using Sanzen.Core.Rules.Combat;
using Sanzen.Core.Rules.Combat.Effects;
using Sanzen.Core.Rules.Dungeon;

namespace Sanzen.Core.Sim;

/// <summary>
/// Una simulazione composta da <see cref="SimulationBuilder"/>: i contenuti, il suo bus degli eventi, lo stato della partita,
/// i sistemi in ordine e le strategie per nome.
/// </summary>
public sealed class Simulation
{
    private AbilityService? _abilities;
    private DungeonDeeds? _deeds;
    private DungeonRuns? _runs;

    internal Simulation(ContentDb content, EventBus events, GameState state, IReadOnlyList<ISimSystem> systems, StrategyTable strategies)
    {
        Content = content;
        Events = events;
        State = state;
        Systems = systems;
        Strategies = strategies;
    }

    public ContentDb Content { get; }

    public EventBus Events { get; }

    /// <summary>Lo stato della partita (ARCHITETTURA §11.4).</summary>
    public GameState State { get; }

    public IReadOnlyList<ISimSystem> Systems { get; }

    public StrategyTable Strategies { get; }

    /// <summary>
    /// L'uso delle abilità (T-018), coi gestori degli effetti registrati fra le strategie e il bus di questa
    /// simulazione. Con la rete sarà l'ospite a chiamarlo, per le richieste di tutti (ARCHITETTURA §6.1).
    /// </summary>
    public AbilityService Abilities => _abilities ??= new AbilityService(
        Content.Abilities,
        name => Strategies.TryGet<IEffectHandler>(name, out var handler) ? handler : null,
        Events.Publish);

    /// <summary>
    /// Le gesta del dungeon che le quest ascoltano (SNZ-365): qui il gioco dice la discesa dalla scala (<see cref="DungeonDeeds.Descend"/>). Le
    /// uccisioni le ascolta da sé, dal bus (<see cref="SimulationBuilder.CreateStandard"/>). Solo chi decide la usa.
    /// </summary>
    public DungeonDeeds Deeds => _deeds ??= new DungeonDeeds(Content, State.Progression, Events.Publish);

    /// <summary>
    /// Le run nel dungeon e i loro punti di classe (SNZ-347): qui il gioco dice, dopo il posto, con che classe gioca ogni personaggio presente
    /// (<see cref="DungeonRuns.Follow"/>). Le gesta e le morti le ascolta da sé, dal bus (<see cref="SimulationBuilder.CreateStandard"/>). Solo
    /// chi decide la usa.
    /// </summary>
    public DungeonRuns Runs => _runs ??= new DungeonRuns(Content, State.Progression, State.Runs, Events.Publish);

    /// <summary>
    /// Un piano del dungeon del bioma (SNZ-39), col compositore che il bioma sceglie nel campo <c>composer</c> fra quelli registrati.
    /// Un nome che nessuno ha registrato è un errore, non un'eccezione.
    /// </summary>
    public Result<FloorLayout> ComposeFloor(FloorSeed seed, BiomeDef biome, IReadOnlyList<RoomGroup> groups)
    {
        ArgumentNullException.ThrowIfNull(biome);
        return Strategies.TryGet<IDungeonComposer>(biome.Composer, out var composer)
            ? composer.Compose(seed, biome, groups)
            : Result<FloorLayout>.Failure([new Error(DungeonErrorCodes.UnknownComposer, $"{biome.Id.Value}: composer {biome.Composer}")]);
    }

    /// <summary>Un passo: ogni sistema riceve <c>Tick</c>, nell'ordine dell'elenco.</summary>
    public void Tick(SimTick tick)
    {
        for (var system = 0; system < Systems.Count; system++)
        {
            Systems[system].Tick(tick);
        }
    }
}
