using System.Collections.Generic;
using Sanzen.Core.Data.Definitions.Dialogue;
using Sanzen.Core.Rules.Dialogue;

namespace Sanzen.UI;

/// <summary>
/// La risposta a una scelta di un dialogo (SNZ-308): o un errore atteso (<see cref="ErrorCode"/>, tradotto con <c>error.&lt;codice&gt;</c>),
/// o gli effetti da mostrare sul PC di chi parla (aprire il negozio) e il nodo che segue, <c>null</c> se il dialogo finisce.
/// </summary>
public sealed record DialogueAnswer(string? ErrorCode, IReadOnlyList<DialogueEffectDef> Effects, DialogueView? Next)
{
    /// <summary>Una scelta rifiutata col codice <paramref name="code"/>.</summary>
    public static DialogueAnswer Refused(string code) => new(code, [], null);

    /// <summary>L'esito di una scelta accettata.</summary>
    public static DialogueAnswer Of(DialogueStep step) => new(null, step.Effects, step.Next);
}
