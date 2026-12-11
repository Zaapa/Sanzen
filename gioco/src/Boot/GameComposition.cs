using Sanzen.Core.Common;
using Sanzen.Core.Data.Loading;
using Sanzen.Core.Sim;

namespace Sanzen.Boot;

/// <summary>
/// Il punto di composizione del gioco in Godot (ARCHITETTURA §11.1 E-5): carica i dati, compone la
/// simulazione di Core e vi aggiunge le registrazioni del lato Godot (interazioni, sottoscrizioni
/// della rete…), che portano le card che le usano. Niente registrazioni sparse, niente riflessione.
/// </summary>
public static class GameComposition
{
    public static Result<Simulation> Compose(IContentSource source)
    {
        var content = ContentLoader.Load(source);
        if (!content.IsSuccess)
        {
            return Result<Simulation>.Failure(content.Errors);
        }

        var builder = SimulationBuilder.CreateStandard(content.Value);
        return Result<Simulation>.Success(builder.Build());
    }
}
