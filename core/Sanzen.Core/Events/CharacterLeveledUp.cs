namespace Sanzen.Core.Events;

/// <summary>
/// Un personaggio è salito di livello (T-014): uno solo anche quando un'esperienza sola fa salire più
/// livelli, col livello raggiunto. L'avviso «Livello N» lo mostra il gioco; lo sblocco delle abilità
/// (T-019) potrà reagire qui.
/// </summary>
/// <param name="CharacterId">Il personaggio, come in <c>characters[].characterId</c> del salvataggio.</param>
/// <param name="PreviousLevel">Il livello di prima.</param>
/// <param name="Level">Il livello raggiunto.</param>
public sealed record CharacterLeveledUp(Guid CharacterId, int PreviousLevel, int Level) : IDomainEvent;
