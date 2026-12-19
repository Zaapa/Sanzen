using System;
using Sanzen.Core.Data.Ids;
using Sanzen.Core.Rules.Dialogue;

namespace Sanzen.UI;

/// <summary>
/// Le scelte dei dialoghi decise da questo PC (SNZ-308): da soli, o sull'ospite per il suo personaggio. Chiede la regola a
/// <see cref="DialogueRules"/> coi fatti di chi parla e risponde subito.
/// </summary>
public sealed class LocalDialogueTalk(DialogueRules rules, Func<DialogueFacts> facts) : IDialogueTalk
{
    public void Choose(DialogueId npc, string node, string choice, Action<DialogueAnswer> answered)
    {
        ArgumentNullException.ThrowIfNull(answered);
        var step = rules.Choose(npc, node, choice, facts());
        answered(step.IsSuccess ? DialogueAnswer.Of(step.Value) : DialogueAnswer.Refused(step.Errors[0].Code));
    }
}
