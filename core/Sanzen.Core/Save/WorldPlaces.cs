namespace Sanzen.Core.Save;

/// <summary>
/// Ciò che il salvataggio chiede ai luoghi del gioco per far ricominciare un personaggio (T-011, D-42): lo dà
/// chi compone il gioco, e quando i luoghi verranno dai dati lo daranno loro.
/// </summary>
/// <param name="BaseCamp">Il campo base: dove comincia il personaggio nuovo e chi ha un ultimo punto non più valido.</param>
/// <param name="Exists">Se quel punto sta in un luogo che c'è.</param>
/// <param name="IsDungeon">Se quel luogo è un dungeon.</param>
public sealed record WorldPlaces(CharacterLocation BaseCamp, Func<CharacterLocation, bool> Exists, Func<string, bool> IsDungeon);
