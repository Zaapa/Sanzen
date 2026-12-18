using Sanzen.Core.Common;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Data.Registries;
using Sanzen.Core.Rules.Guild;

namespace Sanzen.Core.Sim;

/// <summary>
/// Il bancone della gilda (SNZ-366, docs/BACHECA_QUEST.md §1): la consegna di una quest (<see cref="QuestJournals.TurnIn"/>) e i suoi punti di
/// classe alla classe della run in cui la quest si chiude (D2, §1.1), nella crescita del personaggio. Sta in Sim perché unisce le quest
/// (<c>Rules/Guild</c>) e le classi (<c>Rules/Characters</c>). Le monete e gli oggetti del premio, e quelli presi dallo zaino per una raccolta, li
/// muove chi tiene lo zaino, col <see cref="QuestPayout"/>. Solo chi decide lo usa.
/// </summary>
public static class QuestDesk
{
    /// <summary>
    /// <paramref name="characterId"/> consegna <paramref name="quest"/>: come <see cref="QuestJournals.TurnIn"/>, e se riesce i punti di classe del
    /// premio vanno a <paramref name="runClass"/>.
    /// </summary>
    public static Result<QuestPayout> TurnIn(GameState state, ContentDb content, Guid characterId, ClassId runClass, QuestId quest, long week, int difficulty, Func<ItemId, int> held)
    {
        ArgumentNullException.ThrowIfNull(state);
        var paid = state.Quests.TurnIn(characterId, quest, week, difficulty, held, content);
        if (paid.IsSuccess && paid.Value.ClassPoints > 0)
        {
            state.Progression.AddClassPoints(characterId, runClass, paid.Value.ClassPoints);
        }

        return paid;
    }
}
