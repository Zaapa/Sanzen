using System;
using Sanzen.Core.Data.Ids;

namespace Sanzen.UI;

/// <summary>
/// Chi decide le scelte dei dialoghi (SNZ-308): da soli questo PC (<see cref="LocalDialogueTalk"/>); in gruppo l'ospite, che rigiudica
/// le condizioni coi fatti del personaggio di chi parla, fa ciò che gli effetti cambiano nella partita e risponde. La finestra la vede
/// solo chi parla: gli altri non sanno niente finché un effetto non cambia la partita.
/// </summary>
public interface IDialogueTalk
{
    /// <summary>
    /// Chiede la scelta <paramref name="choice"/> del nodo <paramref name="node"/> nel dialogo dell'NPC <paramref name="npc"/>;
    /// <paramref name="answered"/> riceve l'esito quando c'è (da soli subito, in gruppo alla risposta dell'ospite).
    /// </summary>
    void Choose(DialogueId npc, string node, string choice, Action<DialogueAnswer> answered);
}
