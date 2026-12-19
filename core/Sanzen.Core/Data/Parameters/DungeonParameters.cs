namespace Sanzen.Core.Data.Parameters;

/// <summary>Il dungeon (<c>dungeon</c> in <c>parametri.json</c>).</summary>
/// <param name="ResetGameMinutes">
/// Dopo quanti minuti di gioco, dall'uscita dell'ultimo giocatore, il dungeon si resetta (T-041); maggiore di 0.
/// </param>
/// <param name="ReturnProtectionSeconds">
/// Per quanti secondi non subisce danni chi rientra in partita dentro un dungeon (D-42); maggiore di 0.
/// </param>
/// <param name="Floor">I numeri della composizione di un piano (SNZ-39).</param>
/// <param name="Rest">La stanza di riposo di ogni piano (SNZ-171).</param>
/// <param name="AltarWaitSeconds">
/// In gruppo, per quanti secondi dopo il portale si aspetta che ognuno scelga la sua classe della run (SNZ-409); poi chi non ha scelto entra con
/// quella proposta. Maggiore di 0.
/// </param>
public sealed record DungeonParameters(int ResetGameMinutes, double ReturnProtectionSeconds, DungeonFloorParameters Floor, DungeonRestParameters Rest, double AltarWaitSeconds);
