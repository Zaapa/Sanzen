using System.Numerics;
using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Events;

/// <summary>
/// Un personaggio di un giocatore è morto (ARCHITETTURA §11.3, T-018): chi è, chi l'ha ucciso, dove. La
/// morte e la rinascita (T-042), la storia del dungeon (T-048) e l'evoluzione (T-045) reagiscono qui. Se l'ha ucciso un nemico
/// l'evento dice anche la sua specie e il suo stadio, e sempre i tags della classe della vittima (SNZ-21).
/// </summary>
/// <param name="CharacterId">Il personaggio morto, come in <c>characters[].characterId</c> del salvataggio.</param>
/// <param name="KillerId">Chi ha dato il colpo, come lo conosce il combattimento.</param>
/// <param name="LocationId">Il luogo della morte.</param>
/// <param name="Position">Il punto della morte, in metri, nelle coordinate del luogo.</param>
public sealed record PlayerKilled(Guid CharacterId, Guid KillerId, string LocationId, Vector3 Position) : IDomainEvent
{
    /// <summary>La specie del nemico che l'ha ucciso; <c>null</c> se non era un nemico.</summary>
    public SpeciesId? KillerSpecies { get; init; }

    /// <summary>Lo stadio di quel nemico; <c>null</c> se non era un nemico.</summary>
    public StageId? KillerStage { get; init; }

    /// <summary>I tags della classe del personaggio ucciso (<c>melee</c>, <c>ranged</c>…); vuoto se la classe non ne ha.</summary>
    public IReadOnlyList<string> VictimTags { get; init; } = [];
}
