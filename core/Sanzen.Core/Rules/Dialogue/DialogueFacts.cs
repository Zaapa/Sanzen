using Sanzen.Core.Data.Ids;

namespace Sanzen.Core.Rules.Dialogue;

/// <summary>
/// Ciò che le condizioni dei dialoghi sanno di chi parla e del mondo (SNZ-308). Lo scrive chi decide (l'ospite, per il personaggio di
/// chi parla; da soli, questo PC). Una condizione che chiede un fatto nuovo (la reputazione presso un mercante, i punti di una classe,
/// le missioni della gilda) aggiunge qui il suo campo, col valore di chi non lo ha ancora.
/// </summary>
/// <param name="Hour">L'ora del giorno di gioco, da 0 a 23.</param>
/// <param name="Job">Il job del personaggio.</param>
/// <param name="CharacterClass">La classe del personaggio.</param>
/// <param name="Race">La razza del personaggio.</param>
/// <param name="ReadyQuests">Quanti incarichi della gilda chi parla ha pronti da consegnare (SNZ-368); 0 se nessuno.</param>
public sealed record DialogueFacts(int Hour, JobId Job, ClassId CharacterClass, RaceId Race, int ReadyQuests = 0);
