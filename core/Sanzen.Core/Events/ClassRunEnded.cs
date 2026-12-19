using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Events;

/// <summary>
/// La run di un personaggio nel dungeon è finita (SNZ-347, D-90, RF-138): coi punti che dà alla classe con cui si è fatta, secondo
/// <c>classPoints</c> di <c>parametri.json</c>. La pubblica <c>Sim/DungeonRuns</c>, una volta sola per run; la crescita del personaggio vi reagisce
/// dando i punti, e il gioco mostra «‹Classe›: +N punti» a chi gioca quel personaggio.
/// </summary>
/// <param name="CharacterId">Il personaggio la cui run è finita.</param>
/// <param name="Class">La classe della run: l'unica che riceve i punti.</param>
/// <param name="Points">I punti dati, da 0.</param>
/// <param name="Ending">Come è finita.</param>
public sealed record ClassRunEnded(Guid CharacterId, ClassId Class, int Points, RunEnding Ending) : IDomainEvent;
