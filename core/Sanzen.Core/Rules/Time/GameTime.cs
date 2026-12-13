namespace Sanzen.Core.Rules.Time;

/// <summary>Che giorno è e che ora fa (SNZ-23): ciò che legge un orologio, uguale sull'ospite e sui client.</summary>
/// <param name="Day">Il giorno della partita, da 1.</param>
/// <param name="Hour">L'ora, da 0 a 23.</param>
/// <param name="Minute">Il minuto, da 0 a 59.</param>
public readonly record struct GameTime(int Day, int Hour, int Minute);
