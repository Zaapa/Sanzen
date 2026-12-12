using System.Numerics;

namespace Sanzen.Core.Events;

/// <summary>
/// Un personaggio di un giocatore è morto (ARCHITETTURA §11.3, T-018): chi è, chi l'ha ucciso, dove. La
/// morte e la rinascita (T-042), la storia del dungeon (T-048) e l'evoluzione (T-045) reagiscono qui; la
/// specie e lo stadio dell'uccisore e i tags della classe della vittima li aggiunge la card del Goblin (T-021).
/// </summary>
/// <param name="CharacterId">Il personaggio morto, come in <c>characters[].characterId</c> del salvataggio.</param>
/// <param name="KillerId">Chi ha dato il colpo, come lo conosce il combattimento.</param>
/// <param name="LocationId">Il luogo della morte.</param>
/// <param name="Position">Il punto della morte, in metri, nelle coordinate del luogo.</param>
public sealed record PlayerKilled(Guid CharacterId, Guid KillerId, string LocationId, Vector3 Position) : IDomainEvent;
