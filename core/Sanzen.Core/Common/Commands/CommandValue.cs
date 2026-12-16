namespace Sanzen.Core.Common.Commands;

/// <summary>
/// Il valore letto per un argomento: il testo (il nome come lo conoscono i dati, o la parola scritta) e il numero, per quanti, per il
/// giorno e per l'ora (il minuto del giorno).
/// </summary>
public sealed record CommandValue(string Text, int Number);
