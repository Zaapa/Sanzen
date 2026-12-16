using System.Numerics;

namespace Sanzen.Core.Events;

/// <summary>
/// Un personaggio di un giocatore è andato KO (SNZ-203): a vita zero, con un compagno in piedi nella partita, non muore ma resta a terra
/// finché un compagno lo rialza (<see cref="PlayerRescued"/>) o muore (<see cref="PlayerKilled"/>). Lo pubblica solo chi decide.
/// </summary>
/// <param name="CharacterId">Il personaggio KO, come in <c>characters[].characterId</c> del salvataggio.</param>
/// <param name="KillerId">Chi ha dato il colpo: se il personaggio muore allo scadere del tempo, l'ha ucciso lui.</param>
/// <param name="LocationId">Il luogo in cui è caduto.</param>
/// <param name="Position">Il punto in cui è caduto, in metri, nelle coordinate del luogo.</param>
public sealed record PlayerDowned(Guid CharacterId, Guid KillerId, string LocationId, Vector3 Position) : IDomainEvent;
