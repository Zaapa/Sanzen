using Sanzen.Core.Data.Definitions;

namespace Sanzen.Core.Rules.Guild;

/// <summary>
/// Che cosa dà il bancone per una quest consegnata (SNZ-366, docs/BACHECA_QUEST.md §1 e §1.1): le monete, già cresciute col livello di
/// difficoltà del dungeon (<c>guild.coinsPerDifficultyLevel</c>), i punti di classe (solo taglie e boss), gli oggetti del premio e, per una
/// raccolta, gli oggetti da togliere dallo zaino (<see cref="Taken"/>). Le monete e gli oggetti li dà chi tiene lo zaino; i punti di classe
/// vanno alla classe della run (<c>Sim/QuestDesk</c>).
/// </summary>
public sealed record QuestPayout(QuestDef Quest, int Coins, int ClassPoints, IReadOnlyList<QuestItemDef> Items, QuestItemDef? Taken);
