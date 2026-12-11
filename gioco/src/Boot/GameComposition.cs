using Sanzen.Core.Common;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Events;
using Sanzen.Core.Sim;

namespace Sanzen.Boot;

/// <summary>
/// Il punto di composizione del gioco in Godot (ARCHITETTURA §11.1 E-5): carica i dati, compone la
/// simulazione di Core e vi aggiunge le registrazioni del lato Godot (interazioni, sottoscrizioni
/// della rete…), che portano le card che le usano. Niente registrazioni sparse, niente riflessione.
/// </summary>
public static class GameComposition
{
    /// <param name="source">I dati del gioco.</param>
    /// <param name="gameEvents">Dove arrivano i fatti che la UI mostra (T-014: la salita di livello; T-018: i colpi subiti); senza, non arrivano a nessuno.</param>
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
        }

        return Result<Simulation>.Success(builder.Build());
    }
}
